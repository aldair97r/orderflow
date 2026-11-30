using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace OrderFlow.Api.Auth;

public static class AuthEndpoints
{
    private const string RefreshCookie = "of_refresh";
    private const string CookiePath = "/api/v1/auth";

    public sealed record LoginRequest(string Email, string Password);
    public sealed record TokenResponse(string AccessToken, int ExpiresIn);

    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/auth").WithTags("Auth");
        group.MapPost("/login", Login).RequireRateLimiting("login");
        group.MapPost("/refresh", Refresh);
        group.MapPost("/logout", Logout);
        return app;
    }

    private static async Task<IResult> Login(
        LoginRequest request, AuthDbContext db, TokenService tokens, IPasswordHasher<User> hasher,
        HttpContext http, CancellationToken ct)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await db.Users.SingleOrDefaultAsync(u => u.Email == email, ct);

        // Mismo mensaje si no existe el usuario o si la contraseña es incorrecta: así no se puede enumerar usuarios.
        if (user is null || hasher.VerifyHashedPassword(user, user.PasswordHash, request.Password) == PasswordVerificationResult.Failed)
            return InvalidCredentials();

        return await IssueTokensAsync(user, Guid.CreateVersion7(), null, db, tokens, http, ct);
    }

    private static async Task<IResult> Refresh(
        AuthDbContext db, TokenService tokens, TimeProvider clock, HttpContext http, CancellationToken ct)
    {
        if (!http.Request.Cookies.TryGetValue(RefreshCookie, out var raw))
            return InvalidCredentials();

        var hash = TokenService.Hash(raw);
        var current = await db.RefreshTokens.SingleOrDefaultAsync(t => t.TokenHash == hash, ct);
        var now = clock.GetUtcNow();

        if (current is null || current.ExpiresAt <= now)
            return InvalidCredentials();

        if (current.RevokedAt is not null)
        {
            // Reutilización de un token ya rotado: probablemente lo robaron. Se revoca toda la sesión.
            await RevokeFamilyAsync(db, current.FamilyId, now, ct);
            return InvalidCredentials();
        }

        var user = await db.Users.SingleAsync(u => u.Id == current.UserId, ct);
        current.RevokedAt = now;

        return await IssueTokensAsync(user, current.FamilyId, current, db, tokens, http, ct);
    }

    private static async Task<IResult> Logout(AuthDbContext db, TimeProvider clock, HttpContext http, CancellationToken ct)
    {
        if (http.Request.Cookies.TryGetValue(RefreshCookie, out var raw))
        {
            var hash = TokenService.Hash(raw);
            var familyId = await db.RefreshTokens
                .Where(t => t.TokenHash == hash)
                .Select(t => (Guid?)t.FamilyId)
                .SingleOrDefaultAsync(ct);

            if (familyId is { } id)
                await RevokeFamilyAsync(db, id, clock.GetUtcNow(), ct);
        }

        http.Response.Cookies.Delete(RefreshCookie, new CookieOptions { Path = CookiePath });
        return Results.NoContent();
    }

    private static async Task<IResult> IssueTokensAsync(
        User user, Guid familyId, RefreshToken? replaced,
        AuthDbContext db, TokenService tokens, HttpContext http, CancellationToken ct)
    {
        var (accessToken, expiresIn) = tokens.CreateAccessToken(user);
        var (refreshToken, entity) = tokens.CreateRefreshToken(user.Id, familyId);

        db.RefreshTokens.Add(entity);
        if (replaced is not null)
            replaced.ReplacedById = entity.Id;
        await db.SaveChangesAsync(ct);

        http.Response.Cookies.Append(RefreshCookie, refreshToken, new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Path = CookiePath,
            Expires = entity.ExpiresAt,
        });

        return Results.Ok(new TokenResponse(accessToken, expiresIn));
    }

    private static Task RevokeFamilyAsync(AuthDbContext db, Guid familyId, DateTimeOffset now, CancellationToken ct) =>
        db.RefreshTokens
            .Where(t => t.FamilyId == familyId && t.RevokedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, (DateTimeOffset?)now), ct);

    private static IResult InvalidCredentials() =>
        Results.Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Credenciales inválidas");
}
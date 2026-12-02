using System.Security.Claims;

namespace OrderFlow.Api.Auth;

internal static class ClaimsPrincipalExtensions
{
    public static Guid GetUserId(this ClaimsPrincipal user) =>
        Guid.Parse(user.FindFirstValue(AuthClaims.Subject) ?? throw new InvalidOperationException("Falta el claim 'sub'."));

    public static Guid GetStoreId(this ClaimsPrincipal user) =>
        Guid.Parse(user.FindFirstValue(AuthClaims.StoreId) ?? throw new InvalidOperationException("Falta el claim 'store_id'."));
}
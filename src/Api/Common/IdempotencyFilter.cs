using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using OrderFlow.Api.Auth;
using StackExchange.Redis;
using HttpJsonOptions = Microsoft.AspNetCore.Http.Json.JsonOptions;

namespace OrderFlow.Api.Common;

internal sealed record IdempotencyRecord(string Fingerprint, int? StatusCode, string? Body, string? ContentType, string? Location);

internal sealed class IdempotencyFilter<TRequest>(IConnectionMultiplexer redis, IOptions<HttpJsonOptions> jsonOptions)
    : IEndpointFilter where TRequest : notnull
{
    private const string HeaderName = "Idempotency-Key";
    private static readonly TimeSpan Ttl = TimeSpan.FromHours(24);
    private readonly JsonSerializerOptions _json = jsonOptions.Value.SerializerOptions;

    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var http = context.HttpContext;

        if (!Guid.TryParse(http.Request.Headers[HeaderName].ToString(), out var idempotencyKey))
            return Results.Problem(statusCode: StatusCodes.Status400BadRequest, title: "Bad Request",
                detail: $"La cabecera {HeaderName} es obligatoria y debe ser un GUID.");

        var request = context.Arguments.OfType<TRequest>().Single();
        var fingerprint = Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(request, _json)));

        // La clave va por usuario: dos clientes distintos nunca colisionan.
        var key = $"idempotency:{http.User.GetUserId()}:{idempotencyKey}";
        var db = redis.GetDatabase();

        var inProgress = JsonSerializer.Serialize(new IdempotencyRecord(fingerprint, null, null, null, null));
        if (!await db.StringSetAsync(key, inProgress, Ttl, When.NotExists))
            return await ReplayAsync(db, key, fingerprint, http);

        try
        {
            var result = await next(context);

            if (result is IStatusCodeHttpResult { StatusCode: < 500 } statusResult)
                await db.StringSetAsync(key, Completed(fingerprint, statusResult.StatusCode!.Value, result), Ttl);
            else
                await db.KeyDeleteAsync(key); // un 5xx se puede reintentar

            return result;
        }
        catch
        {
            await db.KeyDeleteAsync(key);
            throw;
        }
    }

    private string Completed(string fingerprint, int statusCode, object? result)
    {
        var value = (result as IValueHttpResult)?.Value;
        var body = value is null ? null : JsonSerializer.Serialize(value, value.GetType(), _json);
        var contentType = value is ProblemDetails ? "application/problem+json" : "application/json";
        // Created expone Location; lo guardamos para que la repetición sea idéntica.
        var location = result?.GetType().GetProperty("Location")?.GetValue(result) as string;

        return JsonSerializer.Serialize(new IdempotencyRecord(fingerprint, statusCode, body, contentType, location));
    }

    private static async Task<object?> ReplayAsync(IDatabase db, string key, string fingerprint, HttpContext http)
    {
        var raw = await db.StringGetAsync(key);
        var record = raw.IsNullOrEmpty ? null : JsonSerializer.Deserialize<IdempotencyRecord>(raw.ToString());

        if (record?.StatusCode is null)
            return Results.Problem(statusCode: StatusCodes.Status409Conflict, title: "Conflict",
                detail: "Ya hay una petición en curso con esta Idempotency-Key.");

        if (record.Fingerprint != fingerprint)
            return Results.Problem(statusCode: StatusCodes.Status422UnprocessableEntity, title: "Unprocessable Entity",
                detail: "Esta Idempotency-Key ya se usó con un cuerpo distinto.");

        if (record.Location is not null)
            http.Response.Headers.Location = record.Location;
        http.Response.Headers["Idempotent-Replayed"] = "true";

        return Results.Content(record.Body, record.ContentType, statusCode: record.StatusCode);
    }
}
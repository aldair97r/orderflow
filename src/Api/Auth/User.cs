namespace OrderFlow.Api.Auth;

public sealed class User
{
    public Guid Id { get; init; }
    public required string Email { get; init; }
    public string PasswordHash { get; set; } = string.Empty;
    public required string Role { get; init; }
    public Guid? StoreId { get; init; }
}
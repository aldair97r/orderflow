namespace OrderFlow.Api.Auth;

public static class Roles
{
    public const string Customer = "Customer";
    public const string StoreManager = "StoreManager";
}

public static class AuthClaims
{
    public const string Subject = "sub";
    public const string Role = "role";
    public const string StoreId = "store_id";
}
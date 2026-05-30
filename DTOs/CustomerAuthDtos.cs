namespace TaxiBackend.DTOs
{
    public record CustomerRegisterRequest(string Name, string Phone, string Password, string? Email);

    /// <summary>User ID is the registered mobile number (10 digits).</summary>
    public record CustomerLoginRequest(string UserId, string Password);

    public record CustomerAuthResponse(
        string AccessToken,
        string RefreshToken,
        DateTime ExpiresAt,
        Guid CustomerId,
        string Name,
        string Phone,
        string? Email);
}

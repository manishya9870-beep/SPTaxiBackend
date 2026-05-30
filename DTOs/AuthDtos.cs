namespace TaxiBackend.DTOs
{
    public record LoginRequest(string Email, string Password);
    public record LoginResponse(string AccessToken, string RefreshToken, string Role, DateTime ExpiresAt);
    public record RegisterRequest(string Email, string Password, string Name, string Role);
}
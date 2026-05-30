namespace TaxiBackend.DTOs
{
    public record RefreshTokenRequest(string RefreshToken);
    public record TokenRefreshResponse(
        string AccessToken,
        string RefreshToken,
        string Role,
        DateTime ExpiresAt);
}

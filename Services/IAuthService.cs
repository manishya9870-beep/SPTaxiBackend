using TaxiBackend.DTOs;
using TaxiBackend.Models;

namespace TaxiBackend.Services
{
    public interface IAuthService
    {
        Task<LoginResponse?> LoginAsync(LoginRequest request);
        Task<bool> RegisterAdminAsync(RegisterRequest request);
        Task<CustomerAuthResponse?> RegisterCustomerAsync(CustomerRegisterRequest request);
        Task<CustomerAuthResponse?> LoginCustomerAsync(CustomerLoginRequest request);
        Task<DriverAuthResponse?> LoginDriverAsync(DriverLoginRequest request);
        Task<TokenRefreshResponse?> RefreshAsync(string refreshToken);
        Task RevokeRefreshTokenAsync(string refreshToken);
    }
}

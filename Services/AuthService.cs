using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using TaxiBackend.Data;
using TaxiBackend.DTOs;
using TaxiBackend.Models;

namespace TaxiBackend.Services
{
    public class AuthService : IAuthService
    {
        private readonly AppDbContext _db;
        private readonly IConfiguration _cfg;

        public AuthService(AppDbContext db, IConfiguration cfg)
        {
            _db = db;
            _cfg = cfg;
        }

        public async Task<LoginResponse?> LoginAsync(LoginRequest request)
        {
            var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == request.Email);
            if (user == null) return null;
            if (!VerifyPasswordHash(request.Password, user.PasswordHash, user.PasswordSalt)) return null;

            var (token, expiresAt) = CreateTokenForSubject(user.Id, user.Email, user.Role);
            var refresh = await IssueRefreshTokenAsync("Admin", user.Id);
            return new LoginResponse(token, refresh, user.Role, expiresAt);
        }

        public async Task<bool> RegisterAdminAsync(RegisterRequest request)
        {
            if (await _db.Users.AnyAsync(u => u.Email == request.Email)) return false;
            CreatePasswordHash(request.Password, out byte[] hash, out byte[] salt);
            var user = new User
            {
                Id = Guid.NewGuid(),
                Email = request.Email,
                PasswordHash = hash,
                PasswordSalt = salt,
                Role = "Admin"
            };
            _db.Users.Add(user);
            await _db.SaveChangesAsync();
            return true;
        }

        public async Task<CustomerAuthResponse?> RegisterCustomerAsync(CustomerRegisterRequest request)
        {
            var phone = NormalizePhone(request.Phone);
            if (phone == null || request.Password.Length < 6) return null;
            if (await _db.Customers.AnyAsync(c => c.Phone == phone)) return null;

            var email = string.IsNullOrWhiteSpace(request.Email)
                ? $"{phone}@customer.local"
                : request.Email.Trim();
            if (await _db.Customers.AnyAsync(c => c.Email == email)) return null;

            CreatePasswordHash(request.Password, out byte[] hash, out byte[] salt);
            var customer = new Customer
            {
                Id = Guid.NewGuid(),
                Name = request.Name.Trim(),
                Phone = phone,
                Email = email,
                PasswordHash = hash,
                PasswordSalt = salt,
                CreatedAt = DateTime.UtcNow
            };

            _db.Customers.Add(customer);
            await _db.SaveChangesAsync();
            return await BuildCustomerAuthResponseAsync(customer);
        }

        public async Task<CustomerAuthResponse?> LoginCustomerAsync(CustomerLoginRequest request)
        {
            var phone = NormalizePhone(request.UserId);
            if (phone == null) return null;

            var customer = await _db.Customers.FirstOrDefaultAsync(c => c.Phone == phone);
            if (customer?.PasswordHash == null || customer.PasswordSalt == null) return null;
            if (!VerifyPasswordHash(request.Password, customer.PasswordHash, customer.PasswordSalt)) return null;

            return await BuildCustomerAuthResponseAsync(customer);
        }

        public async Task<DriverAuthResponse?> LoginDriverAsync(DriverLoginRequest request)
        {
            var phone = NormalizePhone(request.Phone);
            if (phone == null) return null;

            var driver = await _db.Drivers.FirstOrDefaultAsync(d => d.Phone == phone);
            if (driver?.PasswordHash == null || driver.PasswordSalt == null) return null;
            if (!PasswordHasher.Verify(request.Password, driver.PasswordHash, driver.PasswordSalt)) return null;

            Vehicle? vehicle = null;
            if (driver.VehicleId.HasValue)
            {
                vehicle = await _db.Vehicles.FindAsync(driver.VehicleId.Value);
            }

            if (driver.RegistrationStatus == DriverRegistrationStatus.Rejected)
            {
                return null;
            }

            string? accessToken = null;
            string? refreshToken = null;
            DateTime? expiresAt = null;

            if (driver.RegistrationStatus == DriverRegistrationStatus.Approved)
            {
                (accessToken, expiresAt) = CreateTokenForSubject(driver.Id, driver.Phone, "Driver");
                refreshToken = await IssueRefreshTokenAsync("Driver", driver.Id);
            }

            var message = driver.RegistrationStatus == DriverRegistrationStatus.UnderReview
                ? "Account under admin review."
                : "Login successful.";

            return new DriverAuthResponse(
                driver.Id,
                driver.Name,
                driver.Phone,
                vehicle?.PlateNumber,
                vehicle?.Model,
                driver.RegistrationStatus,
                message,
                accessToken,
                refreshToken,
                expiresAt,
                driver.Earnings);
        }

        public async Task<TokenRefreshResponse?> RefreshAsync(string refreshToken)
        {
            if (string.IsNullOrWhiteSpace(refreshToken)) return null;

            var hash = HashRefreshToken(refreshToken);
            var stored = await _db.RefreshTokens
                .FirstOrDefaultAsync(t => t.TokenHash == hash && t.ExpiresAt > DateTime.UtcNow);
            if (stored == null) return null;

            _db.RefreshTokens.Remove(stored);

            string accessToken;
            DateTime expiresAt;
            string role = stored.SubjectType;

            switch (stored.SubjectType)
            {
                case "Admin":
                {
                    var user = await _db.Users.FindAsync(stored.SubjectId);
                    if (user == null) return null;
                    (accessToken, expiresAt) = CreateTokenForSubject(user.Id, user.Email, user.Role);
                    role = user.Role;
                    break;
                }
                case "Customer":
                {
                    var customer = await _db.Customers.FindAsync(stored.SubjectId);
                    if (customer == null) return null;
                    (accessToken, expiresAt) = CreateTokenForSubject(customer.Id, customer.Email, "Customer", customer);
                    break;
                }
                case "Driver":
                {
                    var driver = await _db.Drivers.FindAsync(stored.SubjectId);
                    if (driver == null || driver.RegistrationStatus != DriverRegistrationStatus.Approved) return null;
                    (accessToken, expiresAt) = CreateTokenForSubject(driver.Id, driver.Phone, "Driver");
                    break;
                }
                default:
                    return null;
            }

            var newRefresh = await IssueRefreshTokenAsync(stored.SubjectType, stored.SubjectId);
            await _db.SaveChangesAsync();
            return new TokenRefreshResponse(accessToken, newRefresh, role, expiresAt);
        }

        public async Task RevokeRefreshTokenAsync(string refreshToken)
        {
            if (string.IsNullOrWhiteSpace(refreshToken)) return;
            var hash = HashRefreshToken(refreshToken);
            var stored = await _db.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == hash);
            if (stored != null)
            {
                _db.RefreshTokens.Remove(stored);
                await _db.SaveChangesAsync();
            }
        }

        private async Task<CustomerAuthResponse> BuildCustomerAuthResponseAsync(Customer customer)
        {
            var (token, expiresAt) = CreateTokenForSubject(customer.Id, customer.Email, "Customer", customer);
            var refresh = await IssueRefreshTokenAsync("Customer", customer.Id);
            return new CustomerAuthResponse(
                token,
                refresh,
                expiresAt,
                customer.Id,
                customer.Name,
                customer.Phone ?? string.Empty,
                customer.Email);
        }

        private async Task<string> IssueRefreshTokenAsync(string subjectType, Guid subjectId)
        {
            var raw = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
            var days = _cfg.GetValue<int>("Jwt:RefreshExpiryDays", 7);
            _db.RefreshTokens.Add(new RefreshToken
            {
                Id = Guid.NewGuid(),
                TokenHash = HashRefreshToken(raw),
                SubjectType = subjectType,
                SubjectId = subjectId,
                ExpiresAt = DateTime.UtcNow.AddDays(days),
                CreatedAt = DateTime.UtcNow
            });
            await _db.SaveChangesAsync();
            return raw;
        }

        private static string HashRefreshToken(string token)
        {
            var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(token));
            return Convert.ToBase64String(bytes);
        }

        private (string Token, DateTime ExpiresAt) CreateTokenForSubject(
            Guid subjectId,
            string identity,
            string role,
            Customer? customer = null)
        {
            var jwtKey = _cfg.GetValue<string>("Jwt:Key")!;
            var issuer = _cfg.GetValue<string>("Jwt:Issuer");
            var audience = _cfg.GetValue<string>("Jwt:Audience");
            var expiryMinutes = _cfg.GetValue<int>("Jwt:ExpiryMinutes");
            var expiresAt = DateTime.UtcNow.AddMinutes(expiryMinutes);

            var claims = new List<Claim>
            {
                new(JwtRegisteredClaimNames.Sub, subjectId.ToString()),
                new(ClaimTypes.Role, role),
            };

            if (role == "Admin")
            {
                claims.Add(new Claim(JwtRegisteredClaimNames.Email, identity));
            }
            else if (role == "Driver")
            {
                claims.Add(new Claim("phone", identity));
            }
            else if (customer != null)
            {
                claims.Add(new Claim("phone", customer.Phone ?? string.Empty));
                claims.Add(new Claim("name", customer.Name));
                if (!string.IsNullOrWhiteSpace(customer.Email))
                {
                    claims.Add(new Claim(JwtRegisteredClaimNames.Email, customer.Email));
                }
            }

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256Signature);
            var token = new JwtSecurityToken(
                issuer: issuer,
                audience: audience,
                claims: claims,
                expires: expiresAt,
                signingCredentials: creds);
            return (new JwtSecurityTokenHandler().WriteToken(token), expiresAt);
        }

        private static string? NormalizePhone(string? raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return null;
            var digits = new string(raw.Where(char.IsDigit).ToArray());
            if (digits.Length > 10) digits = digits[^10..];
            return digits.Length == 10 ? digits : null;
        }

        private static void CreatePasswordHash(string password, out byte[] passwordHash, out byte[] passwordSalt)
        {
            using var hmac = new HMACSHA512();
            passwordSalt = hmac.Key;
            passwordHash = hmac.ComputeHash(Encoding.UTF8.GetBytes(password));
        }

        private static bool VerifyPasswordHash(string password, byte[] storedHash, byte[] storedSalt)
        {
            using var hmac = new HMACSHA512(storedSalt);
            var computed = hmac.ComputeHash(Encoding.UTF8.GetBytes(password));
            return computed.SequenceEqual(storedHash);
        }
    }
}

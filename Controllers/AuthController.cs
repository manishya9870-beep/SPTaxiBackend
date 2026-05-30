using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaxiBackend.DTOs;
using TaxiBackend.Services;

namespace TaxiBackend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _auth;
        public AuthController(IAuthService auth) => _auth = auth;

        [HttpPost("login")]
        public async Task<IActionResult> Login(LoginRequest request)
        {
            var res = await _auth.LoginAsync(request);
            if (res == null) return Unauthorized(new { error = "Invalid credentials" });
            return Ok(res);
        }

        [Authorize(Roles = "Admin")]
        [HttpPost("register-admin")]
        public async Task<IActionResult> RegisterAdmin(RegisterRequest request)
        {
            var ok = await _auth.RegisterAdminAsync(request);
            if (!ok) return BadRequest(new { error = "Email already exists" });
            return Ok(new { message = "Admin created" });
        }

        [HttpPost("refresh")]
        public async Task<IActionResult> Refresh([FromBody] RefreshTokenRequest request)
        {
            var res = await _auth.RefreshAsync(request.RefreshToken);
            if (res == null) return Unauthorized(new { error = "Invalid or expired refresh token" });
            return Ok(res);
        }

        [HttpPost("customer/register")]
        public async Task<IActionResult> RegisterCustomer([FromBody] CustomerRegisterRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Name))
            {
                return BadRequest(new { error = "Name is required" });
            }

            if (request.Password.Length < 6)
            {
                return BadRequest(new { error = "Password must be at least 6 characters" });
            }

            var res = await _auth.RegisterCustomerAsync(request);
            if (res == null)
            {
                return BadRequest(new { error = "Phone or email already registered, or invalid phone number" });
            }

            return Ok(res);
        }

        [HttpPost("customer/login")]
        public async Task<IActionResult> LoginCustomer([FromBody] CustomerLoginRequest request)
        {
            var res = await _auth.LoginCustomerAsync(request);
            if (res == null)
            {
                return Unauthorized(new { error = "Invalid user ID or password" });
            }

            return Ok(res);
        }

        [HttpPost("driver/login")]
        public async Task<IActionResult> LoginDriver([FromBody] DriverLoginRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Phone) || string.IsNullOrWhiteSpace(request.Password))
            {
                return BadRequest(new { error = "Phone and password are required" });
            }

            var res = await _auth.LoginDriverAsync(request);
            if (res == null)
            {
                return Unauthorized(new { error = "Invalid phone or password" });
            }

            if (res.RegistrationStatus == Models.DriverRegistrationStatus.Rejected)
            {
                return BadRequest(new { error = "Registration rejected. Contact support." });
            }

            return Ok(res);
        }
    }
}

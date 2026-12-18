
using JuniperBank.Core.Contracts;
using JuniperBank.Core.Dtos;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace JuniperBank.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly IUserService _userService;
        private readonly UserManager<BankUser> _userManager;
        private readonly JwtService _jwtService;

        public AuthController(
            IUserService userService,
            UserManager<BankUser> userManager,
            JwtService jwtService)
        {
            _userService = userService;
            _userManager = userManager;
            _jwtService = jwtService;
        }

        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] BankUser user, [FromQuery] string password)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var result = await _userService.CreateAsync(user, password);

            if (!result.Succeeded)
                return BadRequest(result.Errors);

            return Ok(new
            {
                Message = "Registration successful.",
                UserId = user.Id
            });
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromForm] string email, [FromForm] string password)
        {
            var users = await _userService.GetByEmailAsync(email);
            var user = users.FirstOrDefault();

            if (user == null || user.IsDeleted)
                return Unauthorized("Invalid email or password.");

            var passwordValid = await _userManager.CheckPasswordAsync(user, password);

            if (!passwordValid)
                return Unauthorized("Invalid email or password.");

            var roles = await _userService.GetRolesAsync(user.Id);

            var role = roles.FirstOrDefault();

            if (role == null)
                return Unauthorized("User has no assigned role.");

            var token = _jwtService.GenerateToken(user.Id, user.Email!, role);

            return Ok(new
            {
                Token = token,
                User = new
                {
                    user.Id,
                    user.UserName,
                    user.Email,
                    user.FirstName,
                    user.LastName,
                    user.ProfileImageUrl,
                    Role = role
                }
            });
        }
    }
}
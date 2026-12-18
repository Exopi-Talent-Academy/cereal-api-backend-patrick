using CerealApi.Models;
using CerealApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace CerealApi.Controllers
{
    [ApiController]
    [Route("api/")]
    public class CerealController(CerealService cerealService, IConfiguration configuration) : ControllerBase
    {


        [HttpGet("cereal")]
        public async Task<IActionResult> GetCereal([FromQuery] Guid? id)
        {
            return Ok(await cerealService.GetCereal(id ?? null));
        }

        //[Authorize]
        [HttpPost("cereal/filter")]
        public async Task<IActionResult> GetCerealFromFilter([FromBody] CerealFilterRequest request)
        {
            return Ok(await cerealService.GetCerealFromFilter(request));
        }

        [Authorize]
        [HttpPost("cereal/add")]
        public async Task<IActionResult> AddCereal([FromBody] Cereal cereal)
        {
            bool result = await cerealService.AddCereal(cereal);
            if (result)
            {
                return Ok("Cereal added successfully.");
            }
            else
            {
                return BadRequest("Failed to add or update cereal.");
            }
        }

        [Authorize]
        [HttpDelete("cereal/delete")]
        public async Task<IActionResult> DeleteCereal([FromQuery] Guid id)
        {
            bool result = await cerealService.DeleteCereal(id);
            if (result)
            {
                return Ok("Cereal deleted successfully.");
            }
            else
            {
                return BadRequest("Failed to delete cereal.");
            }
        }

        [HttpPost("register")]
        public async Task<IActionResult> Register(RegisterRequest request)
        {

            User? user = await cerealService.RegisterUserAsync(request);

            if (user == null)
            {
                return BadRequest("User registration failed.");
            }

            return StatusCode(StatusCodes.Status201Created, user);


        }


        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequest request)
        {
            // Find user by email
            User? user = await cerealService.GetUserByEmailAsync(request.Email);

            if (user == null)
            {
                return Unauthorized("Invalid email or password.");
            }

            // Verify password
            bool passwordValid = BCrypt.Net.BCrypt.Verify(
                request.Password,
                user.PasswordHash);

            if (!passwordValid)
            {
                return Unauthorized("Invalid email or password.");
            }

            // Generate JWT
            string token = GenerateJwtToken(user);

            return Ok(new
            {
                token,
                user = new
                {
                    user.Id,
                    user.Username,
                    user.Email
                }
            });
        }

        [HttpPost("cereal/{id}/image")]
        public async Task<IActionResult> UploadImage(Guid id, IFormFile image)
        {
            using var memoryStream = new MemoryStream();

            await image.CopyToAsync(memoryStream);

            byte[] imageData = memoryStream.ToArray();

            await cerealService.SaveImageAsync(id, imageData);

            return Ok();
        }

        [HttpGet("cereal/{id}/image")]
        public async Task<IActionResult> GetImage(Guid id)
        {
            byte[]? image = await cerealService.GetImageAsync(id);

            if (image == null)
                return NotFound();

            return File(image, "image/jpeg");
        }


        private string GenerateJwtToken(User user)
        {
            string secret = configuration["Jwt:Secret"]
                ?? throw new InvalidOperationException("JWT secret is missing.");

            byte[] key = Convert.FromBase64String(secret);

            var claims = new List<Claim>
            {
                new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
                new Claim(JwtRegisteredClaimNames.Email, user.Email),
                new Claim(JwtRegisteredClaimNames.Name, user.Username)
            };

            var securityKey = new SymmetricSecurityKey(key);

            var credentials = new SigningCredentials(
                securityKey,
                SecurityAlgorithms.HmacSha256
            );

            var token = new JwtSecurityToken(
                issuer: configuration["Jwt:Issuer"],
                audience: configuration["Jwt:Audience"],
                claims: claims,
                expires: DateTime.UtcNow.AddHours(1),
                signingCredentials: credentials
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}

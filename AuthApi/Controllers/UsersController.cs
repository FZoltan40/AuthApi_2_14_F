using AuthApi.Models;
using AuthApi.Models.DTOs;
using AuthApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AuthApi.Controllers
{
    [Route("users")]
    [ApiController]

    public class UsersController : ControllerBase
    {
        private readonly AuthuserContext _context;
        private readonly PasswordHasher _passwordHasher;
        private readonly GenerateToken _generateToken;

        public UsersController(AuthuserContext context, PasswordHasher passwordHasher, GenerateToken generateToken)
        {
            _context = context;
            _passwordHasher = passwordHasher;
            _generateToken = generateToken;
        }

        [HttpPost("new")]
        public async Task<IActionResult> NewUser([FromBody] NewUserDto newUserDto)
        {
            (string hash, string salt) = _passwordHasher.HashPassword(newUserDto.Password!);

            var user = new User
            {
                Id = Guid.NewGuid(),
                Name = newUserDto.Name,
                Email = newUserDto.Email,
                Password = hash,
                Salt = salt,
                RegTime = DateTime.Now
            };

            if (user is null)
            {
                return NotFound(new { message = "Nincs user" });
            }

            await _context.Users.AddAsync(user);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Felvéve" });
        }

        [Authorize(Roles = "admin, teacher")]
        [HttpGet("all")]
        public async Task<IActionResult> AllUser()
        {
            var users = await _context.Users.ToListAsync();

            if (users is null)
            {
                return NotFound(new { message = "Nincs találat" });
            }

            return Ok(users);
        }

        [HttpGet("byId")]
        public async Task<IActionResult> ById(Guid id)
        {
            var user = await _context.Users.FindAsync(id);

            if (user is null)
            {
                return NotFound(new { message = "Nincs találat" });
            }

            return Ok(new { message = "Lekérdezve" });
        }

        [HttpPut("update")]
        public async Task<IActionResult> Update([FromBody] UpdateUserDto updateUserDto)
        {
            var existingUser = await _context.Users.SingleOrDefaultAsync(u => u.Id == updateUserDto.Id);

            if (existingUser is null)
            {
                return NotFound(new { message = "Nincs találat" });
            }

            existingUser.Name = updateUserDto.Name;
            existingUser.Email = updateUserDto.Email;
            existingUser.Password = updateUserDto.Password;

            _context.Users.Update(existingUser);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Frissítve" });
        }

        [HttpDelete("delete")]
        public async Task<IActionResult> Delete([FromQuery] Guid id)
        {
            var user = await _context.Users.SingleOrDefaultAsync(u => u.Id == id);

            if (user is null)
            {
                return NotFound(new { message = "Nincs találat" });
            }

            _context.Users.Remove(user);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Törölve" });
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginUserDto loginUserDto)
        {
            try
            {
                var user = await _context.Users.Include(u => u.Roles)
                    .SingleOrDefaultAsync(u => u.Email == loginUserDto.Email);

                if (user is null)
                {
                    return StatusCode(404, new { message = "Hibás email cím vagy jelszó" });
                }

                var isValid = _passwordHasher.Verify(loginUserDto.Password!, user.Password!, user.Salt!);

                if (isValid)
                {
                    var newToken = _generateToken.Token(user.Id, user.Email!, user.Roles);
                    return StatusCode(200, new { message = "Sikeres belépés", token = newToken });
                }

                return StatusCode(404, new { message = "Hibás email cím vagy jelszó" });
            }
            catch (Exception ex)
            {
                return StatusCode(400, new { message = ex.Message });
            }
        }
    }
}

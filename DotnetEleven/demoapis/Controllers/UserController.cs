using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace demoapis.Controllers;

[ApiController]
[Route("[controller]")]
public class UserController : ControllerBase
{
    int uid = 3;
    private readonly AppDbContext _context;

    // Constructor Injection
    public UserController(AppDbContext context)
    {
        _context = context;
    }

    [HttpPost("AddUser")]
    public async Task<ActionResult<int>> AddUser(User user)
    {
        // Todo - generate new ID
        user.Id = uid++;
        user.NewPassword = HashHelper.HashPassword(user.NewPassword);
        _context.Users.Add(user);
        _context.SaveChanges();
        return Ok(user.Id);
    }

    [HttpPatch("UpdatePassword")]
    public async Task<ActionResult<bool>> UpdatePassword(string password, int id, string newPassword)
    {
        try{
            var existingUser = await _context.Users.FindAsync(id);
            if (existingUser == null)
            {
                return NotFound();
            }
            if (!HashHelper.VerifyPassword(password, existingUser.NewPassword))
            {
                return Unauthorized();
            }
            existingUser.OldPassword = existingUser.NewPassword;
            existingUser.NewPassword = HashHelper.HashPassword(newPassword);
            _context.Users.Update(existingUser);
            await _context.SaveChangesAsync();
            return Ok(true);
        }
        catch(Exception ex)
        {
            return BadRequest(ex.Message); // Todo - hide any sensitive information in the exception message before returning it to the client
        }
    }
   

    [HttpGet()]
    [ProducesResponseType(typeof(List<User>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<User>>> GetUsers()
    {
        var users = await _context.Users.ToListAsync<User>();
        users.ForEach(u =>
        {
            u.NewPassword = null!;
            u.OldPassword = null!;
        });
        return Ok(users);
    }

    [HttpGet("{id}",
        Name = "GetUserById")]
    public async Task<ActionResult<User>> GetUser(int id)
    {
        var user = await _context.Users.FindAsync(id);
        if (user == null)
        {
            return NotFound();
        }
        user.NewPassword = null!;
        user.OldPassword = null!;
        return Ok(user);
    }

    [HttpDelete("{id}", Name = "DeleteUser")]
    public async Task<ActionResult<bool>> DeleteUser(int id)
    {
        var user = await _context.Users.FindAsync(id);
        if (user == null)
        {
            return NotFound();
        }
        // To do - check password and if it matches, only then delete the user
        _context.Users.Remove(user);
        await _context.SaveChangesAsync();
        return Ok(true);
    }
}
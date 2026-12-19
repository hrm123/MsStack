using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using demoapis.repositories;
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
        IUnitOfWork unitOfWork = new UnitOfWork(_context);
        user.Id = uid++;
        user.NewPassword = HashHelper.HashPassword(user.NewPassword);
        await unitOfWork.Users.AddAsync(user);
        await unitOfWork.CompleteAsync();
        return Ok(user.Id);
    }

    [HttpPatch("UpdatePassword")]
    public async Task<ActionResult<bool>> UpdatePassword(string password, int id, string newPassword)
    {
        try{
            IUnitOfWork unitOfWork = new UnitOfWork(_context);
            var existingUser = await unitOfWork.Users.GetByIdAsync(id);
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
            unitOfWork.Users.Update(existingUser);
            await unitOfWork.CompleteAsync();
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
        IUnitOfWork unitOfWork = new UnitOfWork(_context);
        var users = await unitOfWork.Users.GetAllAsync();
        users.ToList().ForEach(u =>
        {
            u.NewPassword = null!;
            u.OldPassword = null!;
        });
        return Ok(users);
    }

    [HttpGet("GetUserById")]
    public async Task<ActionResult<User>> GetUser(int id)
    {
        IUnitOfWork unitOfWork = new UnitOfWork(_context);
        var user = await unitOfWork.Users.GetByIdAsync(id);
        if (user == null)
        {
            return NotFound();
        }
        user.NewPassword = null!;
        user.OldPassword = null!;
        return Ok(user);
    }

    [HttpDelete("DeleteUser")]
    public async Task<ActionResult<bool>> DeleteUser(int id)
    {
        IUnitOfWork unitOfWork = new UnitOfWork(_context);
        var user = await unitOfWork.Users.GetByIdAsync(id);
        if (user == null)
        {
            return NotFound();
        }
        // To do - check password and if it matches, only then delete the user
        unitOfWork.Users.Delete(user);
        await unitOfWork.CompleteAsync();
        return Ok(true);
    }
}
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using demoapis.repositories;
using demoapis.Data;
namespace demoapis.Controllers;

[ApiController]
[Route("[controller]")]
public class UserController : ControllerBase
{
    int uid = 3;
    private readonly AppDbContext _context;
    private readonly IUnitOfWork _unitOfWork;

    // Constructor Injection
    public UserController(AppDbContext context, IUnitOfWork unitOfWork)
    {
        _context = context;
        _unitOfWork = unitOfWork;
    }

    [HttpPost("AddUser")]
    public async Task<ActionResult<int>> AddUser([FromBody] UserDTO userDTO, [FromQuery] string password)
    {
        IUnitOfWork unitOfWork = _unitOfWork ?? new UnitOfWork(_context);
        User user = userDTO.FromDTO();
        if(userDTO.Id != -1)
        {
            return BadRequest("User Id should be -1 for new users.");
        }
        user.Id = uid++;
        user.NewPassword = HashHelper.HashPassword(password);
        await unitOfWork.Users.AddAsync(user);
        await unitOfWork.CompleteAsync();
        return Ok(user.Id);
    }

    [HttpPatch("UpdatePassword")]
    public async Task<ActionResult<bool>> UpdatePassword(string password, int id, string newPassword)
    {
        try{
            IUnitOfWork unitOfWork = _unitOfWork ?? new UnitOfWork(_context);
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
    [ProducesResponseType(typeof(List<OrderProductDTO>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<OrderProductDTO>>> GetUsers()
    {
        IUnitOfWork unitOfWork = _unitOfWork ?? new UnitOfWork(_context);
        var users = await unitOfWork.Users.GetAllAsync();
        var userDTOs = users.Select(u => u.ToDTO()).ToList();
        return Ok(userDTOs);
    }

    [HttpGet("GetUserById")]
    public async Task<ActionResult<OrderProductDTO>> GetUser(int id)
    {
        IUnitOfWork unitOfWork = _unitOfWork ?? new UnitOfWork(_context);
        var user = await unitOfWork.Users.GetByIdAsync(id);
        if (user == null)
        {
            return NotFound();
        }
        user.NewPassword = null!;
        user.OldPassword = null!;
        return Ok(user.ToDTO());
    }

    [HttpDelete("DeleteUser")]
    public async Task<ActionResult<bool>> DeleteUser(int id)
    {
        IUnitOfWork unitOfWork = _unitOfWork ?? new UnitOfWork(_context);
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
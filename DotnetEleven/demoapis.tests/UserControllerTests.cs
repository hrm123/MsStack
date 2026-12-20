using demoapis.Controllers;
using demoapis.Data;
using demoapis.repositories;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace demoapis.tests;

public class UserControllerTests
{
    
    

    [Fact]
    public async Task Test1()
    {
         // Arrange
        Mock<IUnitOfWork> _mockUOW = new Mock<IUnitOfWork>();
        DbContextOptions<AppDbContext> options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString()) // Unique DB per test
            .Options;
        UserController _userController = new UserController(new AppDbContext(options), _mockUOW.Object);
    
        var fakeUser = new User { Id = 1, FirstName = "John", LastName = "Doe", NewPassword ="abc123" };
        _mockUOW.Setup(uow => uow.Users.GetByIdAsync(1))
                    .ReturnsAsync(fakeUser);

        // Act
        var result = await _userController.GetUser(1);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result); // || Assert.IsType<OkResultObject>(result);
        var returnedUser = okResult.Value as UserDTO;
        Assert.False(returnedUser==null);
        Assert.Equal(1, returnedUser.Id);
        Assert.Equal("John Doe", returnedUser.FirstName + " " + returnedUser.LastName);
    }
}

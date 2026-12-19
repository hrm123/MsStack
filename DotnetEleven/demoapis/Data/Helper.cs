
using demoapis.repositories;
public class Helper
{
    public static void AddUserData(WebApplication app)
    {
        var scope =app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Database.EnsureDeleted();
        db.Database.EnsureCreated();
        var User1 = new User
        {
            FirstName = "John",
            LastName = "Doe",
            UserName = "johndoe",
            OldPassword = HashHelper.HashPassword("password123"),
            NewPassword = HashHelper.HashPassword("newpassword456")
        };
        var user2 = new User
        {
            FirstName = "Jane",
            LastName = "Smith",
            UserName = "janesmith",
            OldPassword = HashHelper.HashPassword("password789"),
            NewPassword = HashHelper.HashPassword("newpassword012")
        };
        db.Users.Add(User1);
        db.Users.Add(user2);
        db.SaveChanges();
        return;
    }
}
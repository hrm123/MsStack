
using Microsoft.AspNetCore.Identity;

public class HashHelper
{
    public static string HashPassword(string password)
    {
        var hasher = new PasswordHasher<object>();
        return hasher.HashPassword(null!, password);
    }

    public static bool VerifyPassword(string password, string hashedPassword)
    {
        var hasher = new PasswordHasher<object>();
        return hasher.VerifyHashedPassword(null!, hashedPassword, password) == PasswordVerificationResult.Success;
    }
}
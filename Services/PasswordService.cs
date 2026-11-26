using System.Security.Cryptography;
namespace AutoDrive.Services;
public static class PasswordService
{
    private const int Iterations = 600_000;
    public static string Hash(string password)
    {
        byte[] salt = RandomNumberGenerator.GetBytes(16);
        byte[] hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, 32);
        return Convert.ToBase64String(salt) + ":" + Convert.ToBase64String(hash);
    }
    public static bool Verify(string password, string stored)
    {
        try { var parts=stored.Split(':'); var salt=Convert.FromBase64String(parts[0]); var expected=Convert.FromBase64String(parts[1]);
            return CryptographicOperations.FixedTimeEquals(expected,Rfc2898DeriveBytes.Pbkdf2(password,salt,Iterations,HashAlgorithmName.SHA256,32)); }
        catch { return false; }
    }
}

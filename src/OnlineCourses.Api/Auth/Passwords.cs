using System.Security.Cryptography;

namespace OnlineCourses.Api.Auth;

public interface IPasswordService
{
    string Hash(string password);
    bool Check(string password, string storedHash);
}

/// <summary>
/// PBKDF2-SHA512 со случайной солью. Хранится строка "pbkdf2$итерации$соль$хеш".
/// </summary>
public class PasswordService : IPasswordService
{
    private const int Iterations = 120_000;

    public string Hash(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(16);
        var key = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA512, 32);
        return $"pbkdf2${Iterations}${Convert.ToBase64String(salt)}${Convert.ToBase64String(key)}";
    }

    public bool Check(string password, string storedHash)
    {
        var p = storedHash.Split('$');
        if (p is not ["pbkdf2", var iterations, var salt, var key])
            return false;
        var expected = Convert.FromBase64String(key);
        var actual = Rfc2898DeriveBytes.Pbkdf2(password, Convert.FromBase64String(salt), int.Parse(iterations), HashAlgorithmName.SHA512, expected.Length);
        return CryptographicOperations.FixedTimeEquals(expected, actual);
    }
}

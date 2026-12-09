using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using OnlineCourses.Data.Entities;

namespace OnlineCourses.Api.Auth;

public interface IJwtIssuer
{
    (string Token, DateTime Expires) Issue(Account account, string displayName);
}

public class JwtIssuer(IOptions<AuthSettings> settings) : IJwtIssuer
{
    public (string Token, DateTime Expires) Issue(Account account, string displayName)
    {
        var s = settings.Value;
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, account.Id.ToString()),
            new(JwtRegisteredClaimNames.Email, account.Email),
            new(AppClaims.Name, displayName),
            new(AppClaims.Role, account.Role.ToString())
        };
        if (account.TeacherId is { } t) claims.Add(new Claim(AppClaims.TeacherId, t.ToString()));
        if (account.StudentId is { } st) claims.Add(new Claim(AppClaims.StudentId, st.ToString()));

        var expires = DateTime.UtcNow.AddMinutes(s.TokenLifetimeMinutes);
        var token = new JwtSecurityToken(
            issuer: s.Issuer, audience: s.Audience, claims: claims, expires: expires,
            signingCredentials: new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(s.SigningKey)), SecurityAlgorithms.HmacSha256));
        return (new JwtSecurityTokenHandler().WriteToken(token), expires);
    }
}

public static class AppClaims
{
    public const string Name = "name";
    public const string Role = "role";
    public const string TeacherId = "teacher_id";
    public const string StudentId = "student_id";

    public static int GetTeacherId(this ClaimsPrincipal user) => int.Parse(user.FindFirstValue(TeacherId)!);
    public static int GetStudentId(this ClaimsPrincipal user) => int.Parse(user.FindFirstValue(StudentId)!);
}

public static class AppPolicies
{
    public const string Teacher = "Teacher";
    public const string Student = "Student";
}

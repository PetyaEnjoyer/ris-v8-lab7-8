using OnlineCourses.Api.Auth;
using OnlineCourses.Api.Contracts;
using OnlineCourses.Api.Data;
using OnlineCourses.Data.Entities;

namespace OnlineCourses.Api.Domain;

public class AccountService(IAccountStore accounts, IPasswordService passwords, IJwtIssuer jwt, ILogger<AccountService> log)
{
    public async Task<AuthResultDto?> LoginAsync(LoginDto dto)
    {
        var account = await accounts.FindByEmailAsync(dto.Email);
        if (account is null || !passwords.Check(dto.Password, account.PasswordHash))
        {
            log.LogWarning("Отказ во входе: {Email}", dto.Email);
            return null;
        }
        var name = account.Teacher?.FullName ?? account.Student?.FullName ?? account.Email;
        var (token, expires) = jwt.Issue(account, name);
        log.LogInformation("Вход {Email} ({Role})", account.Email, account.Role);
        return new AuthResultDto(token, expires, account.Role.ToString(), name);
    }

    public async Task<AuthResultDto> SignUpStudentAsync(StudentSignUpDto dto)
    {
        if (await accounts.EmailTakenAsync(dto.Email))
            throw DomainException.Conflict($"E-mail {dto.Email} уже зарегистрирован");
        var account = new Account
        {
            Email = dto.Email.ToLowerInvariant(),
            PasswordHash = passwords.Hash(dto.Password),
            Role = AccountRole.Student,
            Student = new Student
            {
                FullName = dto.FullName, Email = dto.Email.ToLowerInvariant(), RegisteredAt = DateTime.Now,
                Profile = dto.City is null ? null : new StudentProfile { City = dto.City }
            }
        };
        accounts.Add(account);
        await accounts.SaveAsync();
        log.LogInformation("Новый студент {Email}, StudentId={Id}", account.Email, account.StudentId);
        var (token, expires) = jwt.Issue(account, dto.FullName);
        return new AuthResultDto(token, expires, account.Role.ToString(), dto.FullName);
    }
}

using OnlineCourses.Api.Auth;
using OnlineCourses.Data;
using OnlineCourses.Data.Entities;

namespace OnlineCourses.Api.Web;

/// <summary>
/// Учётные записи для демонстрации: у всех преподавателей пароль Teacher123!, у студентов — Student123!.
/// </summary>
public static class AccountsSeed
{
    public static void Run(CoursesDbContext db, IPasswordService passwords)
    {
        if (db.Accounts.Any())
            return;
        var teacherLogins = new Dictionary<string, string>
        {
            ["Иванов Сергей Николаевич"] = "ivanov@courses.by",
            ["Петрова Ольга Викторовна"] = "petrova@courses.by",
            ["Климов Артём Олегович"] = "klimov@courses.by"
        };
        var teacherHash = passwords.Hash("Teacher123!");
        var studentHash = passwords.Hash("Student123!");
        foreach (var t in db.Teachers.ToList())
            db.Accounts.Add(new Account { Email = teacherLogins.GetValueOrDefault(t.FullName, $"teacher{t.Id}@courses.by"), PasswordHash = teacherHash, Role = AccountRole.Teacher, TeacherId = t.Id });
        foreach (var s in db.Students.ToList())
            db.Accounts.Add(new Account { Email = s.Email, PasswordHash = studentHash, Role = AccountRole.Student, StudentId = s.Id });
        db.SaveChanges();
    }
}

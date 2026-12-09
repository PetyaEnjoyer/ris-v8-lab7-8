using System.ComponentModel.DataAnnotations;

namespace OnlineCourses.Data.Entities;

public enum AccountRole
{
    Teacher,
    Student
}

/// <summary>
/// Учётная запись для входа. Связана либо с преподавателем, либо со студентом.
/// </summary>
public class Account
{
    public int Id { get; set; }

    [Required, MaxLength(120)]
    public string Email { get; set; } = null!;

    [Required, MaxLength(200)]
    public string PasswordHash { get; set; } = null!;

    public AccountRole Role { get; set; }

    public int? TeacherId { get; set; }
    public Teacher? Teacher { get; set; }

    public int? StudentId { get; set; }
    public Student? Student { get; set; }
}

using System.ComponentModel.DataAnnotations;

namespace OnlineCourses.Data.Entities;

/// <summary>
/// Студент платформы.
/// </summary>
public class Student
{
    public int Id { get; set; }

    [Required, MaxLength(100)]
    public string FullName { get; set; } = null!;

    [Required, MaxLength(120), EmailAddress]
    public string Email { get; set; } = null!;

    public DateTime RegisteredAt { get; set; }

    // Один-к-одному: расширенный профиль хранится в отдельной таблице
    public StudentProfile? Profile { get; set; }

    public List<Enrollment> Enrollments { get; set; } = new();
    public List<LessonProgress> Progress { get; set; } = new();
}

public class StudentProfile
{
    public int Id { get; set; }

    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;

    [MaxLength(60)]
    public string? City { get; set; }

    public DateOnly? BirthDate { get; set; }

    [MaxLength(500)]
    public string? About { get; set; }
}

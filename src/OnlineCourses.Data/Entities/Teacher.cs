using System.ComponentModel.DataAnnotations;

namespace OnlineCourses.Data.Entities;

/// <summary>
/// Преподаватель — автор курсов (один-ко-многим с Course).
/// </summary>
public class Teacher
{
    public int Id { get; set; }

    [Required, MaxLength(100)]
    public string FullName { get; set; } = null!;

    [MaxLength(200)]
    public string? Specialization { get; set; }

    public List<Course> Courses { get; set; } = new();
}

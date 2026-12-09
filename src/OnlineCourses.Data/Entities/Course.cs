using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OnlineCourses.Data.Entities;

public enum CourseLevel
{
    Beginner,
    Intermediate,
    Advanced
}

/// <summary>
/// Онлайн-курс.
/// </summary>
[Table("Courses")]
public class Course
{
    [Key]
    public int Id { get; set; }

    [Required, MaxLength(120)]
    public string Title { get; set; } = null!;

    [MaxLength(1000)]
    public string? Description { get; set; }

    public CourseLevel Level { get; set; }

    [Column(TypeName = "decimal(8,2)")]
    public decimal Price { get; set; }

    // null — черновик, ещё не опубликован
    public DateTime? PublishedAt { get; set; }

    public int TeacherId { get; set; }
    public Teacher Teacher { get; set; } = null!;

    public List<Lesson> Lessons { get; set; } = new();
    public List<Enrollment> Enrollments { get; set; } = new();

    // Многие-ко-многим без промежуточного класса (skip navigation)
    public List<Tag> Tags { get; set; } = new();
}

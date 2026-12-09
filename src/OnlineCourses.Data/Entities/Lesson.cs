using System.ComponentModel.DataAnnotations;

namespace OnlineCourses.Data.Entities;

/// <summary>
/// Урок курса. Position задаёт порядок уроков внутри курса.
/// </summary>
public class Lesson
{
    public int Id { get; set; }

    public int CourseId { get; set; }
    public Course Course { get; set; } = null!;

    public int Position { get; set; }

    [Required, MaxLength(150)]
    public string Title { get; set; } = null!;

    public int DurationMinutes { get; set; }

    // Добавлено второй миграцией: урок доступен без покупки курса
    public bool IsFreePreview { get; set; }

    public List<LessonProgress> Progress { get; set; } = new();
}

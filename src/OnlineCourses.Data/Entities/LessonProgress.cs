namespace OnlineCourses.Data.Entities;

/// <summary>
/// Прогресс: студент прошёл урок (и, возможно, получил оценку за тест).
/// </summary>
public class LessonProgress
{
    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;

    public int LessonId { get; set; }
    public Lesson Lesson { get; set; } = null!;

    public DateTime CompletedAt { get; set; }

    // Балл за тест к уроку (0–100), если тест есть
    public int? Score { get; set; }
}

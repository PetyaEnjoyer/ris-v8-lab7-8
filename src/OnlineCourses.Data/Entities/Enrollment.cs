namespace OnlineCourses.Data.Entities;

/// <summary>
/// Запись студента на курс — явная сущность связи многие-ко-многим (Student ↔ Course)
/// с дополнительными данными. Составной первичный ключ (StudentId, CourseId).
/// </summary>
public class Enrollment
{
    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;

    public int CourseId { get; set; }
    public Course Course { get; set; } = null!;

    public DateTime EnrolledAt { get; set; }

    public decimal PricePaid { get; set; }

    // Заполняется, когда пройдены все уроки
    public DateTime? CompletedAt { get; set; }
}

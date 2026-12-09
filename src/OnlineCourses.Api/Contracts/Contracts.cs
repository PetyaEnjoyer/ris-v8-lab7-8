using System.ComponentModel.DataAnnotations;
using OnlineCourses.Data.Entities;

namespace OnlineCourses.Api.Contracts;

// ---------- Общее ----------
public record Page<T>(IReadOnlyList<T> Items, int PageNumber, int PageSize, int Total)
{
    public int Pages => (int)Math.Ceiling(Total / (double)PageSize);
}

// ---------- Аутентификация ----------
public record LoginDto(
    [property: Required(ErrorMessage = "Укажите e-mail"), EmailAddress(ErrorMessage = "Некорректный e-mail")] string Email,
    [property: Required(ErrorMessage = "Укажите пароль")] string Password);

public record StudentSignUpDto(
    [property: Required(ErrorMessage = "Укажите имя"), StringLength(100, MinimumLength = 3, ErrorMessage = "Имя от {2} до {1} символов")] string FullName,
    [property: Required(ErrorMessage = "Укажите e-mail"), EmailAddress(ErrorMessage = "Некорректный e-mail")] string Email,
    [property: Required(ErrorMessage = "Укажите пароль"), MinLength(8, ErrorMessage = "Пароль не короче 8 символов")] string Password,
    [property: StringLength(60, ErrorMessage = "Город не длиннее {1} символов")] string? City);

public record AuthResultDto(string Token, DateTime ExpiresUtc, string Role, string Name);

// ---------- Курсы ----------
public record CourseListItemDto(int Id, string Title, string Level, decimal Price, string Teacher, int Lessons,
                                int TotalMinutes, int Students, bool Published, IReadOnlyList<string> Tags);

public record LessonDto(int Id, int Position, string Title, int DurationMinutes, bool IsFreePreview);

public record CourseDetailsDto(int Id, string Title, string? Description, string Level, decimal Price, int TeacherId,
                               string Teacher, DateTime? PublishedAt, IReadOnlyList<string> Tags, IReadOnlyList<LessonDto> Lessons);

public record CourseFilter(CourseLevel? Level, string? Tag, int? TeacherId, decimal? MaxPrice, string? Search,
                           string? Sort, int Page = 1, int Size = 10);

public record CourseEditDto(
    [property: Required(ErrorMessage = "Укажите название"), StringLength(120, MinimumLength = 3, ErrorMessage = "Название от {2} до {1} символов")] string Title,
    [property: StringLength(1000, ErrorMessage = "Описание не длиннее {1} символов")] string? Description,
    CourseLevel Level,
    [property: Range(0, 5000, ErrorMessage = "Цена от {1} до {2} BYN")] decimal Price,
    IReadOnlyList<string>? Tags);

public record LessonEditDto(
    [property: Required(ErrorMessage = "Укажите название урока"), StringLength(150, MinimumLength = 3, ErrorMessage = "Название от {2} до {1} символов")] string Title,
    [property: Range(1, 600, ErrorMessage = "Длительность от {1} до {2} минут")] int DurationMinutes,
    bool IsFreePreview);

// ---------- Обучение ----------
public record CompleteLessonDto([property: Range(0, 100, ErrorMessage = "Балл от {1} до {2}")] int? Score);

public record MyCourseDto(int CourseId, string Title, int LessonsDone, int LessonsTotal, int Percent, double? AverageScore,
                          DateTime EnrolledAt, DateTime? CompletedAt, int? NextLessonId, string? NextLesson);

public record CourseStudentDto(int StudentId, string FullName, string Email, int LessonsDone, int Percent, double? AverageScore, DateTime? CompletedAt);

public record TeacherStatsDto(int CourseId, string Title, bool Published, int Students, int Completed, decimal Revenue, double? AverageScore);

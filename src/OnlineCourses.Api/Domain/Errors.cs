namespace OnlineCourses.Api.Domain;

/// <summary>
/// Ошибки предметной области с HTTP-статусом, в который их переводит обработчик исключений.
/// </summary>
public class DomainException(int status, string title, string message) : Exception(message)
{
    public int Status { get; } = status;
    public string Title { get; } = title;

    public static DomainException NotFound(string message) => new(404, "Не найдено", message);
    public static DomainException Forbidden(string message) => new(403, "Доступ запрещён", message);
    public static DomainException Conflict(string message) => new(409, "Конфликт", message);
    public static DomainException Rule(string message) => new(422, "Нарушено правило платформы", message);
}

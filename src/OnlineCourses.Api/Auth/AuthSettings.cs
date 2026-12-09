namespace OnlineCourses.Api.Auth;

/// <summary>
/// Параметры JWT (секция "Auth"). Секрет SigningKey в файлы конфигурации не пишется —
/// только user-secrets или переменная окружения Auth__SigningKey.
/// </summary>
public class AuthSettings
{
    public string Issuer { get; set; } = "";
    public string Audience { get; set; } = "";
    public int TokenLifetimeMinutes { get; set; } = 60;
    public string SigningKey { get; set; } = "";
}

/// <summary>
/// Правила платформы (секция "Platform").
/// </summary>
public class PlatformSettings
{
    public int PassingScore { get; set; } = 60;
    public int MaxDraftsPerTeacher { get; set; } = 3;
}

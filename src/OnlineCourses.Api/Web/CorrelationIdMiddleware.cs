namespace OnlineCourses.Api.Web;

/// <summary>
/// Middleware: присваивает каждому запросу идентификатор (или берёт присланный клиентом X-Correlation-Id),
/// возвращает его в ответе и добавляет в область журналирования, чтобы все записи запроса можно было связать.
/// </summary>
public class CorrelationIdMiddleware(RequestDelegate next, ILogger<CorrelationIdMiddleware> log)
{
    private const string Header = "X-Correlation-Id";

    public async Task InvokeAsync(HttpContext context)
    {
        var id = context.Request.Headers.TryGetValue(Header, out var incoming) && !string.IsNullOrWhiteSpace(incoming)
            ? incoming.ToString()
            : Guid.NewGuid().ToString("N")[..12];
        context.TraceIdentifier = id;
        // Заголовок добавляется в момент отправки ответа, чтобы его не стёр обработчик исключений
        context.Response.OnStarting(() =>
        {
            context.Response.Headers[Header] = id;
            return Task.CompletedTask;
        });

        using (log.BeginScope(new Dictionary<string, object> { ["CorrelationId"] = id }))
        {
            var started = DateTime.UtcNow;
            await next(context);
            log.LogInformation("[{CorrelationId}] {Method} {Path} -> {Status} ({Ms} мс, {User})", id,
                context.Request.Method, context.Request.Path + context.Request.QueryString, context.Response.StatusCode,
                (int)(DateTime.UtcNow - started).TotalMilliseconds, context.User.FindFirst("email")?.Value ?? "аноним");
        }
    }
}

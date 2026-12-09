using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using OnlineCourses.Api.Domain;

namespace OnlineCourses.Api.Web;

/// <summary>
/// Переводит исключения в ответы ProblemDetails; неожиданные ошибки — 500 без подробностей наружу.
/// </summary>
public class DomainExceptionHandler(IProblemDetailsService problems, ILogger<DomainExceptionHandler> log) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        var details = exception switch
        {
            DomainException d => new ProblemDetails { Status = d.Status, Title = d.Title, Detail = d.Message },
            BadHttpRequestException b => new ProblemDetails { Status = 400, Title = "Некорректный запрос", Detail = b.Message },
            _ => new ProblemDetails { Status = 500, Title = "Внутренняя ошибка", Detail = "Подробности записаны в журнал сервера" }
        };
        if (details.Status == 500)
            log.LogError(exception, "Ошибка обработки {Path}", context.Request.Path);
        details.Extensions["correlationId"] = context.TraceIdentifier;
        context.Response.StatusCode = details.Status!.Value;
        return await problems.TryWriteAsync(new ProblemDetailsContext { HttpContext = context, ProblemDetails = details, Exception = exception });
    }
}

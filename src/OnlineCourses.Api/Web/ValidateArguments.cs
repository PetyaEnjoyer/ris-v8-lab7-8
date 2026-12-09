using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace OnlineCourses.Api.Web;

/// <summary>
/// Фильтр для группы конечных точек: проверяет по DataAnnotations каждый аргумент-объект
/// из пространства имён Contracts. Ошибки возвращаются как ValidationProblem (400).
/// </summary>
public class ValidateArguments : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var errors = new Dictionary<string, string[]>();
        foreach (var argument in context.Arguments)
        {
            if (argument is null || argument.GetType().Namespace != "OnlineCourses.Api.Contracts")
                continue;
            var results = new List<ValidationResult>();
            if (Validator.TryValidateObject(argument, new ValidationContext(argument), results, true))
                continue;
            foreach (var r in results)
                foreach (var member in r.MemberNames.DefaultIfEmpty("body"))
                    errors[JsonName(member)] = errors.GetValueOrDefault(JsonName(member), []).Append(r.ErrorMessage ?? "Ошибка").ToArray();
        }
        return errors.Count > 0 ? TypedResults.ValidationProblem(errors, title: "Данные не прошли проверку") : await next(context);
    }

    private static string JsonName(string member) => member.Length == 0 ? member : char.ToLowerInvariant(member[0]) + member[1..];
}

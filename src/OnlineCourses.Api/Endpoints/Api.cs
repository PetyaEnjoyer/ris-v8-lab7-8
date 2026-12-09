using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using OnlineCourses.Api.Auth;
using OnlineCourses.Api.Contracts;
using OnlineCourses.Api.Domain;
using OnlineCourses.Api.Web;

namespace OnlineCourses.Api.Endpoints;

public static class Api
{
    public static void MapPlatformApi(this WebApplication app)
    {
        var api = app.MapGroup("/api").AddEndpointFilter<ValidateArguments>();

        // ---------- Вход и регистрация ----------
        var auth = api.MapGroup("/auth").WithTags("Auth").AllowAnonymous();
        auth.MapPost("/login", async Task<Results<Ok<AuthResultDto>, ProblemHttpResult>> (LoginDto dto, AccountService accounts) =>
            await accounts.LoginAsync(dto) is { } ok
                ? TypedResults.Ok(ok)
                : TypedResults.Problem("Неверный e-mail или пароль", statusCode: 401, title: "Вход не выполнен"));
        auth.MapPost("/signup", async (StudentSignUpDto dto, AccountService accounts) =>
            TypedResults.Created("/api/me/courses", await accounts.SignUpStudentAsync(dto)))
            .WithSummary("Регистрация студента");

        // ---------- Каталог курсов (просмотр доступен всем) ----------
        var courses = api.MapGroup("/courses").WithTags("Courses");
        courses.MapGet("/", async ([AsParameters] CourseFilter filter, ClaimsPrincipal user, CourseCatalog catalog) =>
                TypedResults.Ok(await catalog.SearchAsync(filter, OptionalTeacher(user))))
            .AllowAnonymous()
            .WithSummary("Фильтры: level, tag, teacherId, maxPrice, search; сортировка sort=title|price|-price|popular|new; пагинация page, size");
        courses.MapGet("/{id:int}", async (int id, ClaimsPrincipal user, CourseCatalog catalog) =>
                TypedResults.Ok(await catalog.GetAsync(id, OptionalTeacher(user))))
            .AllowAnonymous();

        // ---------- Авторские операции преподавателя ----------
        var teacher = courses.MapGroup("").RequireAuthorization(AppPolicies.Teacher);
        teacher.MapPost("/", async (CourseEditDto dto, ClaimsPrincipal user, CourseCatalog catalog) =>
        {
            var created = await catalog.CreateAsync(user.GetTeacherId(), dto);
            return TypedResults.Created($"/api/courses/{created.Id}", created);
        });
        teacher.MapPut("/{id:int}", async (int id, CourseEditDto dto, ClaimsPrincipal user, CourseCatalog catalog) =>
            TypedResults.Ok(await catalog.UpdateAsync(user.GetTeacherId(), id, dto)));
        teacher.MapPost("/{id:int}/publish", async (int id, ClaimsPrincipal user, CourseCatalog catalog) =>
            TypedResults.Ok(await catalog.PublishAsync(user.GetTeacherId(), id)));
        teacher.MapDelete("/{id:int}", async (int id, ClaimsPrincipal user, CourseCatalog catalog) =>
        {
            await catalog.DeleteAsync(user.GetTeacherId(), id);
            return TypedResults.NoContent();
        });
        teacher.MapPost("/{id:int}/lessons", async (int id, LessonEditDto dto, ClaimsPrincipal user, CourseCatalog catalog) =>
            TypedResults.Created($"/api/courses/{id}", await catalog.AddLessonAsync(user.GetTeacherId(), id, dto)));
        teacher.MapPut("/{id:int}/lessons/{lessonId:int}", async (int id, int lessonId, LessonEditDto dto, ClaimsPrincipal user, CourseCatalog catalog) =>
            TypedResults.Ok(await catalog.UpdateLessonAsync(user.GetTeacherId(), id, lessonId, dto)));
        teacher.MapDelete("/{id:int}/lessons/{lessonId:int}", async (int id, int lessonId, ClaimsPrincipal user, CourseCatalog catalog) =>
        {
            await catalog.DeleteLessonAsync(user.GetTeacherId(), id, lessonId);
            return TypedResults.NoContent();
        });
        teacher.MapGet("/{id:int}/students", async (int id, ClaimsPrincipal user, LearningService learning) =>
            TypedResults.Ok(await learning.StudentsOfCourseAsync(user.GetTeacherId(), id)));
        api.MapGet("/teacher/stats", async (ClaimsPrincipal user, LearningService learning) =>
                TypedResults.Ok(await learning.TeacherStatsAsync(user.GetTeacherId())))
            .WithTags("Teacher").RequireAuthorization(AppPolicies.Teacher);

        // ---------- Обучение студента ----------
        var student = api.MapGroup("").WithTags("Learning").RequireAuthorization(AppPolicies.Student);
        student.MapPost("/courses/{id:int}/enroll", async (int id, ClaimsPrincipal user, LearningService learning) =>
            TypedResults.Ok(await learning.EnrollAsync(user.GetStudentId(), id)));
        student.MapPost("/lessons/{lessonId:int}/complete", async (int lessonId, CompleteLessonDto dto, ClaimsPrincipal user, LearningService learning) =>
            TypedResults.Ok(await learning.CompleteLessonAsync(user.GetStudentId(), lessonId, dto.Score)));
        student.MapGet("/me/courses", async (ClaimsPrincipal user, LearningService learning) =>
            TypedResults.Ok(await learning.MyCoursesAsync(user.GetStudentId())));

        // ---------- Служебное ----------
        api.MapGet("/ping", (HttpContext ctx) => TypedResults.Ok(new { status = "ok", correlationId = ctx.TraceIdentifier }))
            .WithTags("Service").AllowAnonymous();
    }

    private static int? OptionalTeacher(ClaimsPrincipal user) =>
        user.FindFirst(AppClaims.TeacherId) is { } claim ? int.Parse(claim.Value) : null;
}

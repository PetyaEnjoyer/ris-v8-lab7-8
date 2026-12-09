using Microsoft.Extensions.Options;
using OnlineCourses.Api.Auth;
using OnlineCourses.Api.Contracts;
using OnlineCourses.Api.Data;
using OnlineCourses.Data.Entities;

namespace OnlineCourses.Api.Domain;

/// <summary>
/// Каталог курсов и авторские операции преподавателя. Преподаватель может менять только свои курсы.
/// </summary>
public class CourseCatalog(ICourseStore store, IOptions<PlatformSettings> platform, ILogger<CourseCatalog> log)
{
    public async Task<Page<CourseListItemDto>> SearchAsync(CourseFilter filter, int? teacherId)
    {
        var f = filter with { Page = Math.Max(1, filter.Page), Size = Math.Clamp(filter.Size, 1, 50) };
        // Черновики видит только их автор
        var ownDrafts = teacherId is not null && f.TeacherId == teacherId;
        var (items, total) = await store.SearchAsync(f, ownDrafts);
        return new Page<CourseListItemDto>(items, f.Page, f.Size, total);
    }

    public async Task<CourseDetailsDto> GetAsync(int id, int? teacherId)
    {
        var course = await store.LoadAsync(id) ?? throw DomainException.NotFound($"Курс {id} не найден");
        if (course.PublishedAt is null && course.TeacherId != teacherId)
            throw DomainException.NotFound($"Курс {id} не найден");
        return ToDetails(course);
    }

    public async Task<CourseDetailsDto> CreateAsync(int teacherId, CourseEditDto dto)
    {
        if (await store.DraftsCountAsync(teacherId) >= platform.Value.MaxDraftsPerTeacher)
            throw DomainException.Rule($"Нельзя иметь больше {platform.Value.MaxDraftsPerTeacher} неопубликованных курсов");
        if (await store.TitleTakenAsync(dto.Title, null))
            throw DomainException.Conflict($"Курс «{dto.Title}» уже существует");
        var course = new Course
        {
            Title = dto.Title, Description = dto.Description, Level = dto.Level, Price = dto.Price, TeacherId = teacherId,
            Tags = await store.ResolveTagsAsync(dto.Tags ?? [])
        };
        store.Add(course);
        await store.SaveAsync();
        log.LogInformation("Преподаватель {Teacher} создал черновик курса {Id} «{Title}»", teacherId, course.Id, course.Title);
        return ToDetails((await store.LoadAsync(course.Id))!);
    }

    public async Task<CourseDetailsDto> UpdateAsync(int teacherId, int id, CourseEditDto dto)
    {
        var course = await OwnedAsync(teacherId, id);
        if (await store.TitleTakenAsync(dto.Title, id))
            throw DomainException.Conflict($"Курс «{dto.Title}» уже существует");
        course.Title = dto.Title;
        course.Description = dto.Description;
        course.Level = dto.Level;
        course.Price = dto.Price;
        if (dto.Tags is not null)
            course.Tags = await store.ResolveTagsAsync(dto.Tags);
        await store.SaveAsync();
        return ToDetails(course);
    }

    public async Task<CourseDetailsDto> PublishAsync(int teacherId, int id)
    {
        var course = await OwnedAsync(teacherId, id);
        if (course.PublishedAt is not null)
            throw DomainException.Conflict("Курс уже опубликован");
        if (course.Lessons.Count == 0)
            throw DomainException.Rule("Нельзя опубликовать курс без уроков");
        course.PublishedAt = DateTime.Now;
        await store.SaveAsync();
        log.LogInformation("Курс {Id} опубликован", id);
        return ToDetails(course);
    }

    public async Task DeleteAsync(int teacherId, int id)
    {
        var course = await OwnedAsync(teacherId, id);
        if (await store.HasEnrollmentsAsync(id))
            throw DomainException.Conflict("На курс уже записаны студенты — удалить его нельзя");
        store.Remove(course);
        await store.SaveAsync();
    }

    public async Task<LessonDto> AddLessonAsync(int teacherId, int courseId, LessonEditDto dto)
    {
        var course = await OwnedAsync(teacherId, courseId);
        var lesson = new Lesson
        {
            Title = dto.Title, DurationMinutes = dto.DurationMinutes, IsFreePreview = dto.IsFreePreview,
            Position = course.Lessons.Select(l => l.Position).DefaultIfEmpty(0).Max() + 1
        };
        course.Lessons.Add(lesson);
        await store.SaveAsync();
        return ToDto(lesson);
    }

    public async Task<LessonDto> UpdateLessonAsync(int teacherId, int courseId, int lessonId, LessonEditDto dto)
    {
        var course = await OwnedAsync(teacherId, courseId);
        var lesson = course.Lessons.FirstOrDefault(l => l.Id == lessonId) ?? throw DomainException.NotFound($"Урок {lessonId} не найден в курсе");
        lesson.Title = dto.Title;
        lesson.DurationMinutes = dto.DurationMinutes;
        lesson.IsFreePreview = dto.IsFreePreview;
        await store.SaveAsync();
        return ToDto(lesson);
    }

    public async Task DeleteLessonAsync(int teacherId, int courseId, int lessonId)
    {
        var course = await OwnedAsync(teacherId, courseId);
        if (course.PublishedAt is not null)
            throw DomainException.Rule("Из опубликованного курса уроки не удаляются — это сломает прогресс студентов");
        var lesson = course.Lessons.FirstOrDefault(l => l.Id == lessonId) ?? throw DomainException.NotFound($"Урок {lessonId} не найден в курсе");
        course.Lessons.Remove(lesson);
        await store.SaveAsync();
    }

    // Проверка владения ресурсом: курс должен принадлежать преподавателю из токена
    private async Task<Course> OwnedAsync(int teacherId, int courseId)
    {
        var course = await store.LoadAsync(courseId) ?? throw DomainException.NotFound($"Курс {courseId} не найден");
        if (course.TeacherId != teacherId)
            throw DomainException.Forbidden("Изменять курс может только его автор");
        return course;
    }

    private static CourseDetailsDto ToDetails(Course c) =>
        new(c.Id, c.Title, c.Description, c.Level.ToString(), c.Price, c.TeacherId, c.Teacher.FullName, c.PublishedAt,
            c.Tags.Select(t => t.Name).OrderBy(n => n).ToList(), c.Lessons.OrderBy(l => l.Position).Select(ToDto).ToList());

    private static LessonDto ToDto(Lesson l) => new(l.Id, l.Position, l.Title, l.DurationMinutes, l.IsFreePreview);
}

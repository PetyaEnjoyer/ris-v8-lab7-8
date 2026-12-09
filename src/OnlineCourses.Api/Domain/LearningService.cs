using Microsoft.Extensions.Options;
using OnlineCourses.Api.Auth;
using OnlineCourses.Api.Contracts;
using OnlineCourses.Api.Data;
using OnlineCourses.Data.Entities;

namespace OnlineCourses.Api.Domain;

/// <summary>
/// Обучение: запись на курс, прохождение уроков, прогресс для студента и преподавателя.
/// </summary>
public class LearningService(ILearningStore learning, ICourseStore courses, IOptions<PlatformSettings> platform,
                             ILogger<LearningService> log)
{
    public async Task<MyCourseDto> EnrollAsync(int studentId, int courseId)
    {
        var course = await courses.LoadAsync(courseId) ?? throw DomainException.NotFound($"Курс {courseId} не найден");
        if (course.PublishedAt is null)
            throw DomainException.NotFound($"Курс {courseId} не найден");
        if (await learning.FindEnrollmentAsync(studentId, courseId) is not null)
            throw DomainException.Conflict("Вы уже записаны на этот курс");
        learning.Add(new Enrollment { StudentId = studentId, CourseId = courseId, EnrolledAt = DateTime.Now, PricePaid = course.Price });
        await learning.SaveAsync();
        log.LogInformation("Студент {Student} записан на курс {Course}", studentId, courseId);
        return (await learning.MyCoursesAsync(studentId)).First(c => c.CourseId == courseId);
    }

    public async Task<MyCourseDto> CompleteLessonAsync(int studentId, int lessonId, int? score)
    {
        var lesson = await learning.LoadLessonAsync(lessonId) ?? throw DomainException.NotFound($"Урок {lessonId} не найден");
        var enrollment = await learning.FindEnrollmentAsync(studentId, lesson.CourseId)
                         ?? throw DomainException.Forbidden("Сначала запишитесь на курс");
        if (score is { } s && s < platform.Value.PassingScore)
            throw DomainException.Rule($"Тест не сдан: {s} баллов при проходном {platform.Value.PassingScore}");

        var progress = await learning.FindProgressAsync(studentId, lessonId);
        if (progress is null)
            learning.Add(new LessonProgress { StudentId = studentId, LessonId = lessonId, CompletedAt = DateTime.Now, Score = score });
        else if (score > (progress.Score ?? 0))
            progress.Score = score; // засчитывается лучшая попытка
        await learning.SaveAsync();

        var done = await learning.DoneInCourseAsync(studentId, lesson.CourseId);
        if (done == lesson.Course.Lessons.Count && enrollment.CompletedAt is null)
        {
            enrollment.CompletedAt = DateTime.Now;
            await learning.SaveAsync();
            log.LogInformation("Студент {Student} завершил курс {Course}", studentId, lesson.CourseId);
        }
        return (await learning.MyCoursesAsync(studentId)).First(c => c.CourseId == lesson.CourseId);
    }

    public Task<List<MyCourseDto>> MyCoursesAsync(int studentId) => learning.MyCoursesAsync(studentId);

    public async Task<List<CourseStudentDto>> StudentsOfCourseAsync(int teacherId, int courseId)
    {
        var course = await courses.LoadAsync(courseId) ?? throw DomainException.NotFound($"Курс {courseId} не найден");
        if (course.TeacherId != teacherId)
            throw DomainException.Forbidden("Список студентов доступен только автору курса");
        return await learning.CourseStudentsAsync(courseId);
    }

    public Task<List<TeacherStatsDto>> TeacherStatsAsync(int teacherId) => learning.TeacherStatsAsync(teacherId);
}

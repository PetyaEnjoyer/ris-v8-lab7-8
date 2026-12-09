using Microsoft.EntityFrameworkCore;
using OnlineCourses.Api.Contracts;
using OnlineCourses.Data;
using OnlineCourses.Data.Entities;

namespace OnlineCourses.Api.Data;

// Слой доступа к данным: запросы EF Core собраны здесь, сервисы работают с интерфейсами.

public interface ICourseStore
{
    Task<(List<CourseListItemDto> Items, int Total)> SearchAsync(CourseFilter filter, bool includeDrafts);
    Task<Course?> LoadAsync(int id);                 // с уроками и тегами, отслеживается
    Task<int> DraftsCountAsync(int teacherId);
    Task<bool> TitleTakenAsync(string title, int? exceptId);
    Task<bool> HasEnrollmentsAsync(int courseId);
    Task<List<Tag>> ResolveTagsAsync(IEnumerable<string> names);
    void Add(Course course);
    void Remove(Course course);
    Task SaveAsync();
}

public class CourseStore(CoursesDbContext db) : ICourseStore
{
    public async Task<(List<CourseListItemDto>, int)> SearchAsync(CourseFilter f, bool includeDrafts)
    {
        var q = db.Courses.AsNoTracking();
        if (!includeDrafts) q = q.Where(c => c.PublishedAt != null);
        if (f.Level is { } level) q = q.Where(c => c.Level == level);
        if (f.TeacherId is { } teacher) q = q.Where(c => c.TeacherId == teacher);
        if (f.MaxPrice is { } max) q = q.Where(c => (double)c.Price <= (double)max);
        if (!string.IsNullOrWhiteSpace(f.Tag)) q = q.Where(c => c.Tags.Any(t => t.Name == f.Tag));
        if (!string.IsNullOrWhiteSpace(f.Search))
            q = q.Where(c => EF.Functions.Like(c.Title, $"%{f.Search}%") || EF.Functions.Like(c.Description!, $"%{f.Search}%"));

        var total = await q.CountAsync();
        q = f.Sort switch
        {
            "price" => q.OrderBy(c => (double)c.Price),
            "-price" => q.OrderByDescending(c => (double)c.Price),
            "popular" => q.OrderByDescending(c => c.Enrollments.Count).ThenBy(c => c.Title),
            "new" => q.OrderByDescending(c => c.PublishedAt),
            _ => q.OrderBy(c => c.Title)
        };
        // Проекция сразу в DTO: СУБД возвращает только нужные поля и агрегаты
        var items = await q.Skip((f.Page - 1) * f.Size).Take(f.Size)
            .Select(c => new CourseListItemDto(c.Id, c.Title, c.Level.ToString(), c.Price, c.Teacher.FullName,
                c.Lessons.Count, c.Lessons.Sum(l => l.DurationMinutes), c.Enrollments.Count, c.PublishedAt != null,
                c.Tags.Select(t => t.Name).ToList()))
            .ToListAsync();
        return (items, total);
    }

    public Task<Course?> LoadAsync(int id) =>
        db.Courses.Include(c => c.Teacher).Include(c => c.Tags).Include(c => c.Lessons).FirstOrDefaultAsync(c => c.Id == id);

    public Task<int> DraftsCountAsync(int teacherId) => db.Courses.CountAsync(c => c.TeacherId == teacherId && c.PublishedAt == null);
    public Task<bool> TitleTakenAsync(string title, int? exceptId) => db.Courses.AnyAsync(c => c.Title == title && c.Id != exceptId);
    public Task<bool> HasEnrollmentsAsync(int courseId) => db.Enrollments.AnyAsync(e => e.CourseId == courseId);

    public async Task<List<Tag>> ResolveTagsAsync(IEnumerable<string> names)
    {
        var wanted = names.Select(n => n.Trim()).Where(n => n.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var existing = await db.Tags.Where(t => wanted.Contains(t.Name)).ToListAsync();
        // Недостающие теги создаются
        existing.AddRange(wanted.Where(w => existing.All(e => !e.Name.Equals(w, StringComparison.OrdinalIgnoreCase))).Select(w => new Tag { Name = w }));
        return existing;
    }

    public void Add(Course course) => db.Courses.Add(course);
    public void Remove(Course course) => db.Courses.Remove(course);
    public Task SaveAsync() => db.SaveChangesAsync();
}

public interface ILearningStore
{
    Task<Enrollment?> FindEnrollmentAsync(int studentId, int courseId);
    Task<Lesson?> LoadLessonAsync(int lessonId);
    Task<LessonProgress?> FindProgressAsync(int studentId, int lessonId);
    Task<int> DoneInCourseAsync(int studentId, int courseId);
    Task<List<MyCourseDto>> MyCoursesAsync(int studentId);
    Task<List<CourseStudentDto>> CourseStudentsAsync(int courseId);
    Task<List<TeacherStatsDto>> TeacherStatsAsync(int teacherId);
    void Add(Enrollment enrollment);
    void Add(LessonProgress progress);
    Task SaveAsync();
}

public class LearningStore(CoursesDbContext db) : ILearningStore
{
    public Task<Enrollment?> FindEnrollmentAsync(int studentId, int courseId) => db.Enrollments.FindAsync(studentId, courseId).AsTask();
    public Task<Lesson?> LoadLessonAsync(int lessonId) => db.Lessons.Include(l => l.Course).ThenInclude(c => c.Lessons).FirstOrDefaultAsync(l => l.Id == lessonId);
    public Task<LessonProgress?> FindProgressAsync(int studentId, int lessonId) => db.LessonProgress.FindAsync(studentId, lessonId).AsTask();
    public Task<int> DoneInCourseAsync(int studentId, int courseId) => db.LessonProgress.CountAsync(p => p.StudentId == studentId && p.Lesson.CourseId == courseId);

    public async Task<List<MyCourseDto>> MyCoursesAsync(int studentId)
    {
        var rows = await db.Enrollments.AsNoTracking()
            .Where(e => e.StudentId == studentId)
            .Select(e => new
            {
                e.CourseId, e.Course.Title, e.EnrolledAt, e.CompletedAt,
                Total = e.Course.Lessons.Count,
                Done = e.Course.Lessons.Count(l => l.Progress.Any(p => p.StudentId == studentId)),
                Avg = e.Course.Lessons.SelectMany(l => l.Progress).Where(p => p.StudentId == studentId && p.Score != null).Average(p => (double?)p.Score),
                Next = e.Course.Lessons.Where(l => !l.Progress.Any(p => p.StudentId == studentId)).OrderBy(l => l.Position)
                    .Select(l => new { l.Id, l.Title }).FirstOrDefault()
            })
            .OrderBy(x => x.Title)
            .ToListAsync();
        return rows.Select(r => new MyCourseDto(r.CourseId, r.Title, r.Done, r.Total, r.Total == 0 ? 0 : r.Done * 100 / r.Total,
            r.Avg is null ? null : Math.Round(r.Avg.Value, 1), r.EnrolledAt, r.CompletedAt, r.Next?.Id, r.Next?.Title)).ToList();
    }

    public async Task<List<CourseStudentDto>> CourseStudentsAsync(int courseId)
    {
        var total = await db.Lessons.CountAsync(l => l.CourseId == courseId);
        var rows = await db.Enrollments.AsNoTracking()
            .Where(e => e.CourseId == courseId)
            .Select(e => new
            {
                e.StudentId, e.Student.FullName, e.Student.Email, e.CompletedAt,
                Done = e.Student.Progress.Count(p => p.Lesson.CourseId == courseId),
                Avg = e.Student.Progress.Where(p => p.Lesson.CourseId == courseId && p.Score != null).Average(p => (double?)p.Score)
            })
            .OrderByDescending(x => x.Done).ThenBy(x => x.FullName)
            .ToListAsync();
        return rows.Select(r => new CourseStudentDto(r.StudentId, r.FullName, r.Email, r.Done, total == 0 ? 0 : r.Done * 100 / total,
            r.Avg is null ? null : Math.Round(r.Avg.Value, 1), r.CompletedAt)).ToList();
    }

    public async Task<List<TeacherStatsDto>> TeacherStatsAsync(int teacherId)
    {
        var rows = await db.Courses.AsNoTracking()
            .Where(c => c.TeacherId == teacherId)
            .Select(c => new
            {
                c.Id, c.Title, Published = c.PublishedAt != null,
                Students = c.Enrollments.Count,
                Completed = c.Enrollments.Count(e => e.CompletedAt != null),
                Revenue = c.Enrollments.Sum(e => (double)e.PricePaid),
                Avg = c.Lessons.SelectMany(l => l.Progress).Where(p => p.Score != null).Average(p => (double?)p.Score)
            })
            .OrderByDescending(x => x.Revenue)
            .ToListAsync();
        return rows.Select(r => new TeacherStatsDto(r.Id, r.Title, r.Published, r.Students, r.Completed, (decimal)r.Revenue,
            r.Avg is null ? null : Math.Round(r.Avg.Value, 1))).ToList();
    }

    public void Add(Enrollment enrollment) => db.Enrollments.Add(enrollment);
    public void Add(LessonProgress progress) => db.LessonProgress.Add(progress);
    public Task SaveAsync() => db.SaveChangesAsync();
}

public interface IAccountStore
{
    Task<Account?> FindByEmailAsync(string email);
    Task<bool> EmailTakenAsync(string email);
    void Add(Account account);
    Task SaveAsync();
}

public class AccountStore(CoursesDbContext db) : IAccountStore
{
    public Task<Account?> FindByEmailAsync(string email) =>
        db.Accounts.Include(a => a.Teacher).Include(a => a.Student).FirstOrDefaultAsync(a => a.Email == email.ToLower());

    public async Task<bool> EmailTakenAsync(string email)
    {
        var normalized = email.ToLower();
        return await db.Accounts.AnyAsync(a => a.Email == normalized) || await db.Students.AnyAsync(s => s.Email == normalized);
    }

    public void Add(Account account) => db.Accounts.Add(account);
    public Task SaveAsync() => db.SaveChangesAsync();
}

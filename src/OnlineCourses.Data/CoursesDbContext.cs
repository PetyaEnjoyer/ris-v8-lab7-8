using Microsoft.EntityFrameworkCore;
using OnlineCourses.Data.Entities;

namespace OnlineCourses.Data;

/// <summary>
/// Контекст БД онлайн-курсов. Атрибуты в сущностях задают простые ограничения,
/// Fluent API — ключи, связи и поведение при удалении.
/// </summary>
public class CoursesDbContext(DbContextOptions<CoursesDbContext> options) : DbContext(options)
{
    public DbSet<Teacher> Teachers => Set<Teacher>();
    public DbSet<Course> Courses => Set<Course>();
    public DbSet<Lesson> Lessons => Set<Lesson>();
    public DbSet<Student> Students => Set<Student>();
    public DbSet<StudentProfile> StudentProfiles => Set<StudentProfile>();
    public DbSet<Enrollment> Enrollments => Set<Enrollment>();
    public DbSet<LessonProgress> LessonProgress => Set<LessonProgress>();
    public DbSet<Tag> Tags => Set<Tag>();
    public DbSet<Account> Accounts => Set<Account>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Teacher>()
            .HasMany(t => t.Courses).WithOne(c => c.Teacher).HasForeignKey(c => c.TeacherId)
            .OnDelete(DeleteBehavior.Restrict); // нельзя удалить преподавателя, пока у него есть курсы

        b.Entity<Course>(c =>
        {
            c.Property(x => x.Level).HasConversion<string>().HasMaxLength(15);
            c.HasIndex(x => x.Title).IsUnique();
            c.HasMany(x => x.Lessons).WithOne(l => l.Course).HasForeignKey(l => l.CourseId)
             .OnDelete(DeleteBehavior.Cascade); // уроки удаляются вместе с курсом
            c.HasMany(x => x.Tags).WithMany(t => t.Courses).UsingEntity(j => j.ToTable("CourseTags"));
        });

        b.Entity<Lesson>(l =>
        {
            l.HasIndex(x => new { x.CourseId, x.Position }).IsUnique();
            l.ToTable(t => t.HasCheckConstraint("CK_Lessons_Duration", "DurationMinutes > 0"));
        });

        b.Entity<Student>(s =>
        {
            s.HasIndex(x => x.Email).IsUnique();
            s.HasOne(x => x.Profile).WithOne(p => p.Student).HasForeignKey<StudentProfile>(p => p.StudentId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<Enrollment>(e =>
        {
            e.HasKey(x => new { x.StudentId, x.CourseId }); // составной ключ
            e.Property(x => x.PricePaid).HasColumnType("decimal(8,2)");
            e.HasOne(x => x.Student).WithMany(s => s.Enrollments).HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Cascade);
            // Курс с записанными студентами удалить нельзя
            e.HasOne(x => x.Course).WithMany(c => c.Enrollments).HasForeignKey(x => x.CourseId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<LessonProgress>(p =>
        {
            p.HasKey(x => new { x.StudentId, x.LessonId });
            p.ToTable(t => t.HasCheckConstraint("CK_Progress_Score", "Score IS NULL OR (Score BETWEEN 0 AND 100)"));
            p.HasOne(x => x.Student).WithMany(s => s.Progress).HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Cascade);
            p.HasOne(x => x.Lesson).WithMany(l => l.Progress).HasForeignKey(x => x.LessonId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<Tag>().HasIndex(t => t.Name).IsUnique();

        b.Entity<Account>(a =>
        {
            a.HasIndex(x => x.Email).IsUnique();
            a.Property(x => x.Role).HasConversion<string>().HasMaxLength(10);
            a.HasOne(x => x.Teacher).WithOne().HasForeignKey<Account>(x => x.TeacherId).OnDelete(DeleteBehavior.Cascade);
            a.HasOne(x => x.Student).WithOne().HasForeignKey<Account>(x => x.StudentId).OnDelete(DeleteBehavior.Cascade);
            // Ровно одна из ссылок должна быть заполнена — в зависимости от роли
            a.ToTable(t => t.HasCheckConstraint("CK_Accounts_Owner",
                "(Role = 'Teacher' AND TeacherId IS NOT NULL AND StudentId IS NULL) OR (Role = 'Student' AND StudentId IS NOT NULL AND TeacherId IS NULL)"));
        });
    }
}

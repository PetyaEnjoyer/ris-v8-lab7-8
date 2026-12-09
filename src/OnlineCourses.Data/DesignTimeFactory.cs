using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace OnlineCourses.Data;

/// <summary>
/// Фабрика для утилиты dotnet ef (миграции).
/// </summary>
public class DesignTimeFactory : IDesignTimeDbContextFactory<CoursesDbContext>
{
    public CoursesDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<CoursesDbContext>().UseSqlite("Data Source=courses.db").Options);
}

using OnlineCourses.Data.Entities;

namespace OnlineCourses.Data;

/// <summary>
/// Начальные данные для пустой базы.
/// </summary>
public static class Seed
{
    public static void Run(CoursesDbContext db)
    {
        if (db.Courses.Any())
            return;

        var tags = new[] { "C#", ".NET", "Веб", "SQL", "Инструменты", "DevOps" }.ToDictionary(n => n, n => new Tag { Name = n });
        var ivanov = new Teacher { FullName = "Иванов Сергей Николаевич", Specialization = "Backend-разработка на .NET" };
        var petrova = new Teacher { FullName = "Петрова Ольга Викторовна", Specialization = "Базы данных" };
        var klimov = new Teacher { FullName = "Климов Артём Олегович", Specialization = "DevOps и инструменты" };

        Course MakeCourse(string title, CourseLevel level, decimal price, Teacher teacher, DateTime? published,
                          string[] tagNames, params (string Title, int Minutes)[] lessons) => new()
        {
            Title = title, Level = level, Price = price, Teacher = teacher, PublishedAt = published,
            Description = $"Курс «{title}»: теория и практические задания",
            Tags = tagNames.Select(t => tags[t]).ToList(),
            Lessons = lessons.Select((l, i) => new Lesson { Position = i + 1, Title = l.Title, DurationMinutes = l.Minutes, IsFreePreview = i == 0 }).ToList()
        };

        var courses = new List<Course>
        {
            MakeCourse("C# для начинающих", CourseLevel.Beginner, 120, ivanov, new DateTime(2025, 9, 1), ["C#", ".NET"],
                ("Установка .NET и первая программа", 25), ("Типы и переменные", 40), ("Условия и циклы", 45), ("Классы и объекты", 55), ("Коллекции и LINQ", 60)),
            MakeCourse("ASP.NET Core Web API", CourseLevel.Intermediate, 190, ivanov, new DateTime(2025, 11, 10), ["C#", ".NET", "Веб"],
                ("Minimal API", 35), ("Внедрение зависимостей", 40), ("EF Core в API", 60), ("JWT-аутентификация", 50)),
            MakeCourse("SQL и проектирование БД", CourseLevel.Beginner, 95, petrova, new DateTime(2025, 10, 5), ["SQL"],
                ("Реляционная модель", 30), ("SELECT и фильтрация", 45), ("JOIN и группировки", 50), ("Нормализация", 40)),
            MakeCourse("Git за один день", CourseLevel.Beginner, 0, klimov, new DateTime(2026, 1, 15), ["Инструменты"],
                ("Коммиты и история", 30), ("Ветки и слияние", 35), ("Работа с GitHub", 30)),
            MakeCourse("Docker для разработчиков", CourseLevel.Advanced, 150, klimov, null, ["DevOps", "Инструменты"],
                ("Образы и контейнеры", 40), ("Dockerfile", 45))
        };

        var students = new List<Student>
        {
            new() { FullName = "Андреев Максим", Email = "andreev@study.by", RegisteredAt = new DateTime(2025, 9, 3), Profile = new() { City = "Минск", BirthDate = new DateOnly(2005, 3, 14) } },
            new() { FullName = "Борисова Алина", Email = "borisova@study.by", RegisteredAt = new DateTime(2025, 9, 20), Profile = new() { City = "Гомель", About = "Хочу стать backend-разработчиком" } },
            new() { FullName = "Власов Егор", Email = "vlasov@study.by", RegisteredAt = new DateTime(2025, 10, 7), Profile = new() { City = "Минск" } },
            new() { FullName = "Григорьева Дарья", Email = "grigoreva@study.by", RegisteredAt = new DateTime(2025, 11, 12) },
            new() { FullName = "Денисов Кирилл", Email = "denisov@study.by", RegisteredAt = new DateTime(2026, 1, 20), Profile = new() { City = "Брест", BirthDate = new DateOnly(2004, 11, 2) } },
            new() { FullName = "Ефимова Полина", Email = "efimova@study.by", RegisteredAt = new DateTime(2026, 3, 2), Profile = new() { City = "Витебск" } }
        };

        db.AddRange(courses);
        db.AddRange(students);
        db.SaveChanges();

        // Записи на курсы и пройденные уроки: (студент, курс, сколько уроков пройдено)
        (int S, int C, int Done)[] plan = [(0, 0, 5), (0, 1, 2), (1, 0, 5), (1, 1, 4), (1, 2, 1), (2, 2, 4), (2, 3, 3), (3, 0, 3), (4, 3, 1), (4, 1, 0), (5, 0, 1), (5, 2, 2)];
        var random = new Random(8);
        foreach (var (s, c, done) in plan)
        {
            var student = students[s];
            var course = courses[c];
            var enrolled = (course.PublishedAt ?? DateTime.Today) > student.RegisteredAt ? course.PublishedAt!.Value.AddDays(random.Next(1, 30)) : student.RegisteredAt.AddDays(random.Next(1, 30));
            var enrollment = new Enrollment { Student = student, Course = course, EnrolledAt = enrolled, PricePaid = course.Price };
            var lessons = course.Lessons.OrderBy(l => l.Position).Take(done).ToList();
            var date = enrolled;
            foreach (var lesson in lessons)
            {
                date = date.AddDays(random.Next(1, 6));
                db.LessonProgress.Add(new LessonProgress { Student = student, Lesson = lesson, CompletedAt = date, Score = random.Next(3) == 0 ? null : random.Next(55, 101) });
            }
            if (done == course.Lessons.Count)
                enrollment.CompletedAt = date;
            db.Enrollments.Add(enrollment);
        }
        db.SaveChanges();
    }
}

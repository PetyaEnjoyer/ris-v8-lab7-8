using System.ComponentModel.DataAnnotations;

namespace OnlineCourses.Data.Entities;

public class Tag
{
    public int Id { get; set; }

    [Required, MaxLength(30)]
    public string Name { get; set; } = null!;

    public List<Course> Courses { get; set; } = new();
}

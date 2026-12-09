using System.Text;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using OnlineCourses.Api.Auth;
using OnlineCourses.Api.Data;
using OnlineCourses.Api.Domain;
using OnlineCourses.Api.Endpoints;
using OnlineCourses.Api.Web;
using OnlineCourses.Data;

var builder = WebApplication.CreateBuilder(args);
var config = builder.Configuration;

// Настройки через IOptions<T>; секрет подписи проверяется при старте
builder.Services.AddOptions<AuthSettings>().Bind(config.GetSection("Auth"))
    .Validate(s => Encoding.UTF8.GetByteCount(s.SigningKey) >= 32,
              "Секрет Auth:SigningKey не задан или короче 32 байт. Используйте dotnet user-secrets или переменную окружения Auth__SigningKey")
    .ValidateOnStart();
builder.Services.Configure<PlatformSettings>(config.GetSection("Platform"));
var auth = config.GetSection("Auth").Get<AuthSettings>()!;

// Внедрение зависимостей
builder.Services.AddDbContext<CoursesDbContext>(o => o.UseSqlite(config.GetConnectionString("Courses")));
builder.Services.AddScoped<ICourseStore, CourseStore>();
builder.Services.AddScoped<ILearningStore, LearningStore>();
builder.Services.AddScoped<IAccountStore, AccountStore>();
builder.Services.AddScoped<CourseCatalog>();
builder.Services.AddScoped<LearningService>();
builder.Services.AddScoped<AccountService>();
builder.Services.AddSingleton<IJwtIssuer, JwtIssuer>();
builder.Services.AddSingleton<IPasswordService, PasswordService>();

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<DomainExceptionHandler>();
builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// JWT-аутентификация, роли и политики
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o =>
{
    o.MapInboundClaims = false;
    o.TokenValidationParameters = new TokenValidationParameters
    {
        ValidIssuer = auth.Issuer,
        ValidAudience = auth.Audience,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(auth.SigningKey ?? "")),
        RoleClaimType = AppClaims.Role,
        NameClaimType = AppClaims.Name,
        ClockSkew = TimeSpan.FromSeconds(30)
    };
});
builder.Services.AddAuthorizationBuilder()
    .AddPolicy(AppPolicies.Teacher, p => p.RequireRole("Teacher").RequireClaim(AppClaims.TeacherId))
    .AddPolicy(AppPolicies.Student, p => p.RequireRole("Student").RequireClaim(AppClaims.StudentId));

builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
    p.WithOrigins(config.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? []).AllowAnyHeader().AllowAnyMethod()
     .WithExposedHeaders("X-Correlation-Id")));

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(o =>
{
    o.SwaggerDoc("v1", new OpenApiInfo { Title = "Online Courses API", Version = "v1", Description = "Платформа онлайн-курсов (ЛР 7–8)" });
    o.AddSecurityDefinition("jwt", new OpenApiSecurityScheme { Type = SecuritySchemeType.Http, Scheme = "bearer", BearerFormat = "JWT" });
    o.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        [new OpenApiSecurityScheme { Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "jwt" } }] = []
    });
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<CoursesDbContext>();
    db.Database.Migrate();
    Seed.Run(db);
    AccountsSeed.Run(db, scope.ServiceProvider.GetRequiredService<IPasswordService>());
}

// Конвейер обработки запроса
app.UseMiddleware<CorrelationIdMiddleware>(); // идентификатор запроса нужен уже в обработчике ошибок
app.UseExceptionHandler();
app.UseStatusCodePages();
if (!app.Environment.IsProduction())
{
    app.UseSwagger();
    app.UseSwaggerUI(o => o.DocumentTitle = "Online Courses API");
}
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/", () => Results.Redirect("/swagger")).ExcludeFromDescription();
app.MapPlatformApi();

app.Run();

public partial class Program;

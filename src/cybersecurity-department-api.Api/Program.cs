using CybersecurityDepartment.Api.Data;
using CybersecurityDepartment.Api.Middleware;
using CybersecurityDepartment.Api.Repositories;
using CybersecurityDepartment.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.Configure<ApiBehaviorOptions>(options =>
{
    options.InvalidModelStateResponseFactory = context =>
    {
        var errors = context.ModelState
            .Where(item => item.Value != null && item.Value.Errors.Count > 0)
            .SelectMany(item => item.Value!.Errors)
            .Select(error => string.IsNullOrWhiteSpace(error.ErrorMessage)
                ? "Некорректные данные"
                : error.ErrorMessage);

        var problem = new ProblemDetails
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "Ошибка валидации",
            Detail = string.Join("; ", errors),
            Instance = context.HttpContext.Request.Path
        };

        return new BadRequestObjectResult(problem);
    };
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "IT-отдел кибербезопасности",
        Version = "v1"
    });
});

builder.Services.AddScoped<Database>();
builder.Services.AddScoped<EmployeeRepository>();
builder.Services.AddScoped<AssetRepository>();
builder.Services.AddScoped<VulnerabilityRepository>();
builder.Services.AddScoped<IncidentRepository>();
builder.Services.AddScoped<MeasureRepository>();
builder.Services.AddScoped<AccessRequestRepository>();
builder.Services.AddScoped<SecurityAuditRepository>();
builder.Services.AddScoped<ReportRepository>();
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddSingleton<SessionService>();

builder.Services.AddScoped<EmployeeService>();
builder.Services.AddScoped<AssetService>();
builder.Services.AddScoped<VulnerabilityService>();
builder.Services.AddScoped<IncidentService>();
builder.Services.AddScoped<MeasureService>();
builder.Services.AddScoped<AccessRequestService>();
builder.Services.AddScoped<SecurityAuditService>();
builder.Services.AddScoped<ReportService>();
builder.Services.AddScoped<AuthService>();

var app = builder.Build();

app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseDefaultFiles();
app.UseStaticFiles();

app.UseStatusCodePages(async context =>
{
    var http = context.HttpContext;
    var status = http.Response.StatusCode;
    if (status < 400)
    {
        return;
    }

    var (title, detail) = status switch
    {
        StatusCodes.Status404NotFound => ("Ресурс не найден", "Запрошенный ресурс не найден"),
        StatusCodes.Status405MethodNotAllowed => ("Метод не поддерживается", "HTTP-метод не поддерживается для этого ресурса"),
        StatusCodes.Status415UnsupportedMediaType => ("Неподдерживаемый тип содержимого", "Отправьте JSON в теле запроса"),
        _ => ("Ошибка запроса", "Не удалось обработать запрос")
    };

    await Results.Problem(
        statusCode: status,
        title: title,
        detail: detail,
        instance: http.Request.Path).ExecuteAsync(http);
});

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseSwagger();
app.UseSwaggerUI();

app.MapControllers();

app.Run();

public partial class Program { }

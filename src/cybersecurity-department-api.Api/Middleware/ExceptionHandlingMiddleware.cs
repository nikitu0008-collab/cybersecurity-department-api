using CybersecurityDepartment.Api.Exceptions;
using Npgsql;

namespace CybersecurityDepartment.Api.Middleware;

public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            var (status, title, detail) = ex switch
            {
                NotFoundException => (StatusCodes.Status404NotFound, "Ресурс не найден", ex.Message),
                ValidationException => (StatusCodes.Status400BadRequest, "Ошибка валидации", ex.Message),
                ConflictException => (StatusCodes.Status409Conflict, "Конфликт", ex.Message),
                UnauthorizedException => (StatusCodes.Status401Unauthorized, "Ошибка авторизации", ex.Message),
                ForbiddenException => (StatusCodes.Status403Forbidden, "Доступ запрещен", ex.Message),
                PostgresException pg => FromPostgres(pg),
                BadHttpRequestException => (StatusCodes.Status400BadRequest, "Некорректный запрос", "Проверьте формат запроса"),
                _ => (StatusCodes.Status500InternalServerError, "Внутренняя ошибка сервера", "Произошла непредвиденная ошибка")
            };

            if (status >= StatusCodes.Status500InternalServerError)
            {
                _logger.LogError(ex, "Ошибка при обработке запроса {Method} {Path}", context.Request.Method, context.Request.Path);
            }
            else
            {
                _logger.LogWarning("Запрос {Method} {Path} завершился с кодом {Status}: {Detail}",
                    context.Request.Method, context.Request.Path, status, detail);
            }

            if (context.Response.HasStarted)
            {
                throw;
            }

            context.Response.Clear();
            await Results.Problem(
                statusCode: status,
                title: title,
                detail: detail,
                instance: context.Request.Path).ExecuteAsync(context);
        }
    }

    private static (int Status, string Title, string Detail) FromPostgres(PostgresException ex)
    {
        return ex.SqlState switch
        {
            PostgresErrorCodes.UniqueViolation => (StatusCodes.Status409Conflict, "Конфликт", "Запись с такими значениями уже существует"),
            PostgresErrorCodes.ForeignKeyViolation => (StatusCodes.Status409Conflict, "Конфликт", "Нарушена ссылка на связанную запись"),
            PostgresErrorCodes.CheckViolation => (StatusCodes.Status409Conflict, "Конфликт", "Данные не соответствуют ограничениям базы данных"),
            PostgresErrorCodes.InvalidTextRepresentation => (StatusCodes.Status400BadRequest, "Ошибка валидации", "Некорректное значение параметра"),
            _ => (StatusCodes.Status500InternalServerError, "Внутренняя ошибка сервера", "Произошла ошибка базы данных")
        };
    }
}

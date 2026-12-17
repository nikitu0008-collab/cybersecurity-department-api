using CybersecurityDepartment.Api.Exceptions;
using CybersecurityDepartment.Api.Models;
using CybersecurityDepartment.Api.Repositories;
using Npgsql;

namespace CybersecurityDepartment.Api.Services;

public class EmployeeService
{
    private readonly EmployeeRepository _employees;

    public EmployeeService(EmployeeRepository employees)
    {
        _employees = employees;
    }

    public async Task<List<Employee>> GetAllAsync(string? search)
    {
        return await _employees.GetAllAsync(search);
    }

    public async Task<Employee> GetByIdAsync(long id)
    {
        var employee = await _employees.GetByIdAsync(id);
        if (employee == null)
        {
            throw new NotFoundException($"Сотрудник с id={id} не найден");
        }

        return employee;
    }

    public async Task<Employee> CreateAsync(Employee employee)
    {
        Prepare(employee);

        if (await _employees.EmailExistsAsync(employee.Email, null))
        {
            throw new ConflictException("Сотрудник с таким email уже существует");
        }

        try
        {
            return await _employees.CreateAsync(employee);
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            throw new ConflictException("Сотрудник с таким email уже существует");
        }
    }

    public async Task<Employee> UpdateAsync(long id, Employee employee)
    {
        await GetByIdAsync(id);
        Prepare(employee);

        if (await _employees.EmailExistsAsync(employee.Email, id))
        {
            throw new ConflictException("Сотрудник с таким email уже существует");
        }

        employee.Id = id;

        try
        {
            var updated = await _employees.UpdateAsync(employee);
            if (updated == null)
            {
                throw new NotFoundException($"Сотрудник с id={id} не найден");
            }

            return updated;
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            throw new ConflictException("Сотрудник с таким email уже существует");
        }
    }

    public async Task DeleteAsync(long id)
    {
        var deleted = await _employees.DeleteAsync(id);
        if (!deleted)
        {
            throw new NotFoundException($"Сотрудник с id={id} не найден");
        }
    }

    private static void Prepare(Employee employee)
    {
        employee.FullName = employee.FullName.Trim();
        employee.Position = employee.Position.Trim();
        employee.Email = employee.Email.Trim();
        employee.Phone = string.IsNullOrWhiteSpace(employee.Phone) ? null : employee.Phone.Trim();
    }
}

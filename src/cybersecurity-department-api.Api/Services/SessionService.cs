using System.Collections.Concurrent;
using CybersecurityDepartment.Api.Models;

namespace CybersecurityDepartment.Api.Services;

public class SessionService
{
    private readonly ConcurrentDictionary<string, UserResponse> _sessions = new();

    public string Create(UserResponse user)
    {
        var token = Guid.NewGuid().ToString("N");
        _sessions[token] = user;
        return token;
    }

    public UserResponse? GetUser(string? token)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return null;
        }

        return _sessions.TryGetValue(token, out var user) ? user : null;
    }

    public void Remove(string? token)
    {
        if (!string.IsNullOrWhiteSpace(token))
        {
            _sessions.TryRemove(token, out _);
        }
    }
}

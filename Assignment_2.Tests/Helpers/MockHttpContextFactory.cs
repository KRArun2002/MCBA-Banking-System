using Microsoft.AspNetCore.Http;
using Moq;
using System.Collections.Generic;

namespace Assignment_2.Tests.Helpers;

public static class MockHttpContextFactory
{
    public static DefaultHttpContext CreateMockHttpContext()
    {
        var httpContext = new DefaultHttpContext();
        var sessionMock = new MockHttpSession();
        httpContext.Session = sessionMock;
        return httpContext;
    }
}

public class MockHttpSession : ISession
{
    private readonly Dictionary<string, byte[]> _sessionStorage = new();

    public bool IsAvailable => true;
    public string Id => "test-session-id";
    public IEnumerable<string> Keys => _sessionStorage.Keys;

    public void Clear() => _sessionStorage.Clear();

    public Task CommitAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

    public Task LoadAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

    public void Remove(string key) => _sessionStorage.Remove(key);

    public void Set(string key, byte[] value) => _sessionStorage[key] = value;

    public bool TryGetValue(string key, out byte[] value) => _sessionStorage.TryGetValue(key, out value);
}
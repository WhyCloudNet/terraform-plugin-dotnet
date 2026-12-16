using System;
using Microsoft.Extensions.Logging;

namespace StudioWhy.Terraform.Plugin.Test.Schemas;

internal sealed class TypedLogger<T> : ILogger<T>
{
    private readonly ListLogger _inner;

    public TypedLogger(ListLogger inner)
    {
        _inner = inner;
    }

    public IDisposable BeginScope<TState>(TState state)
        where TState : notnull
    {
        return new NoScope();
    }

    public bool IsEnabled(LogLevel logLevel)
    {
        return true;
    }

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception exception, Func<TState, Exception, string> formatter)
    {
        if (logLevel == LogLevel.Warning)
        {
            _inner.Warnings.Add(formatter(state, exception));
        }
    }

    private sealed class NoScope : IDisposable
    {
        public void Dispose()
        {
        }
    }
}

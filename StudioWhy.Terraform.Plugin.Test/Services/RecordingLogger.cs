using System;
using System.Collections.Generic;
using Microsoft.Extensions.Logging;

namespace StudioWhy.Terraform.Plugin.Test.Services;

/// <summary>
/// A logger that keeps the formatted messages, so a test can read what the host printed.
/// </summary>
internal sealed class RecordingLogger : ILogger
{
    public List<string> Messages { get; } = new List<string>();

    public IDisposable BeginScope<TState>(TState state)
        where TState : notnull => NullScope.Instance;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception exception, Func<TState, Exception, string> formatter)
    {
        Messages.Add(formatter(state, exception));
    }

    private sealed class NullScope : IDisposable
    {
        public static readonly NullScope Instance = new NullScope();

        public void Dispose()
        {
        }
    }
}

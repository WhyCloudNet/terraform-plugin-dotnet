using Microsoft.Extensions.Logging;
using StudioWhy.Terraform.Plugin.Test.Services;

namespace StudioWhy.Terraform.Plugin.Test;

/// <summary>
/// Hands one recording logger to every category, so a test reads what the code under test logged.
/// </summary>
internal sealed class RecordingLoggerProvider : ILoggerProvider
{
    private readonly RecordingLogger _logger;

    public RecordingLoggerProvider(RecordingLogger logger)
    {
        _logger = logger;
    }

    public ILogger CreateLogger(string categoryName) => _logger;

    public void Dispose()
    {
    }
}

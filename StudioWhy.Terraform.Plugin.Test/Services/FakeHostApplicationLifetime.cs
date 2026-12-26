using System.Threading;
using Microsoft.Extensions.Hosting;

namespace StudioWhy.Terraform.Plugin.Test.Services;

/// <summary>
/// A lifetime that is already stopped, so a service waiting for the application to stop returns at once.
/// The started token fires when a test calls <see cref="NotifyStarted"/>.
/// </summary>
internal sealed class FakeHostApplicationLifetime : IHostApplicationLifetime
{
    private readonly CancellationTokenSource _started = new CancellationTokenSource();

    public CancellationToken ApplicationStarted => _started.Token;

    public CancellationToken ApplicationStopping => new CancellationToken(true);

    public CancellationToken ApplicationStopped => new CancellationToken(true);

    public int StopRequests { get; private set; }

    public void NotifyStarted()
    {
        _started.Cancel();
    }

    public void StopApplication()
    {
        StopRequests++;
    }
}

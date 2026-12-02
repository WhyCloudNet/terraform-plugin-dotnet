using System.Threading;
using Microsoft.Extensions.Hosting;

namespace StudioWhy.Terraform.Plugin.Test.Services;

/// <summary>
/// A lifetime that is already stopped, so a service waiting for the application to stop returns at once.
/// </summary>
internal sealed class FakeHostApplicationLifetime : IHostApplicationLifetime
{
    public CancellationToken ApplicationStarted => CancellationToken.None;

    public CancellationToken ApplicationStopping => new CancellationToken(true);

    public CancellationToken ApplicationStopped => new CancellationToken(true);

    public int StopRequests { get; private set; }

    public void StopApplication()
    {
        StopRequests++;
    }
}

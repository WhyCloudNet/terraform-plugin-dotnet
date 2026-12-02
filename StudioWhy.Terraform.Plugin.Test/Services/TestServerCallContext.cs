using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Grpc.Core;

namespace StudioWhy.Terraform.Plugin.Test.Services;

/// <summary>
/// A call context for services that never read it.
/// </summary>
internal sealed class TestServerCallContext : ServerCallContext
{
    public static readonly TestServerCallContext Instance = new TestServerCallContext();

    protected override string MethodCore => string.Empty;

    protected override string HostCore => string.Empty;

    protected override string PeerCore => string.Empty;

    protected override DateTime DeadlineCore => DateTime.MaxValue;

    protected override Metadata RequestHeadersCore => new Metadata();

    protected override CancellationToken CancellationTokenCore => CancellationToken.None;

    protected override Metadata ResponseTrailersCore => new Metadata();

    protected override Status StatusCore { get; set; }

    protected override WriteOptions WriteOptionsCore { get; set; }

    protected override AuthContext AuthContextCore => new AuthContext(null, new Dictionary<string, List<AuthProperty>>());

    protected override ContextPropagationToken CreatePropagationTokenCore(ContextPropagationOptions options)
    {
        throw new NotSupportedException();
    }

    protected override Task WriteResponseHeadersAsyncCore(Metadata responseHeaders)
    {
        return Task.CompletedTask;
    }
}

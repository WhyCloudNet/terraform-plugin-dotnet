using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace StudioWhy.Terraform.Plugin;

public static class HostApplicationLifetimeExtensions
{
    public static IHostApplicationLifetime InitializeTerraformPlugin(this IHostApplicationLifetime lifetime, ILogger logger, IApplicationBuilder app, IOptions<TerraformPluginHostOptions> pluginHostOptions)
    {
        lifetime.ApplicationStarted.Register(() =>
        {
            string serverAddress = app.ServerFeatures.Get<IServerAddressesFeature>()?.Addresses.First() ?? throw new InvalidOperationException($"{nameof(IServerAddressesFeature)} not found in {nameof(app.ServerFeatures)}");
            Uri serverUri = new Uri(serverAddress);
            string host = serverUri.Host == "localhost" ? "127.0.0.1" : serverUri.Host;
            if (pluginHostOptions.Value.DebugMode)
            {
                logger.LogInformation("Debug mode enabled (no certificate). Run Terraform with the following environment variable set:");
                logger.LogInformation($@"TF_REATTACH_PROVIDERS={{""{pluginHostOptions.Value.FullProviderName}"":{{""Protocol"":""grpc"",""Pid"":{Environment.ProcessId},""Test"":true,""Addr"":{{""Network"":""tcp"",""String"":""{host}:{serverUri.Port}""}}}}}}");
            }
            else
            {
                PluginHostCertificate pluginHostCertificate = app.ApplicationServices.GetRequiredService<PluginHostCertificate>();

                // Terraform seems not to like Base64 padding, so we trim
                string base64EncodedCertificate = Convert.ToBase64String(pluginHostCertificate.Certificate.RawData).TrimEnd('=');
                logger.LogInformation($"1|5|tcp|{host}:{serverUri.Port}|grpc|{base64EncodedCertificate}");
            }
        });

        return lifetime;
    }
}

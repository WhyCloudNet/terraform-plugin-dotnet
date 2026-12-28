using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using StudioWhy.Terraform.Plugin.ResourceProvider;

namespace StudioWhy.Terraform.Plugin;

public static class WebHostBuilderExtensions
{
    public const int DefaultPort = 5344;

    public static IWebHostBuilder ConfigureTerraformPlugin(this IWebHostBuilder webBuilder, Action<IServiceCollection, IResourceRegistryContext> configureRegistry, int port = DefaultPort)
    {
        webBuilder.ConfigureKestrel(kestrel =>
        {
            bool debugMode = kestrel.ApplicationServices.GetRequiredService<IOptions<TerraformPluginHostOptions>>().Value.DebugMode;

            if (debugMode)
            {
                kestrel.ListenLocalhost(port, x => x.Protocols = HttpProtocols.Http2);
            }
            else
            {
                kestrel.ListenLocalhost(port, x => x.UseHttps(x =>
                {
                    PluginHostCertificate? certificate = kestrel.ApplicationServices.GetService<PluginHostCertificate>();
                    if (certificate is null)
                    {
                        throw new InvalidOperationException("Debug mode is not enabled, but no certificate was found.");
                    }

                    x.ServerCertificate = certificate.Certificate;
                    x.AllowAnyClientCertificate();
                }));
            }
        });

        webBuilder.UseStartup<Startup>();

        webBuilder.ConfigureServices(services =>
        {
            IResourceRegistryContext registryContext = services.AddTerraformResourceRegistry();
            configureRegistry(services, registryContext);
        });

        return webBuilder;
    }
}

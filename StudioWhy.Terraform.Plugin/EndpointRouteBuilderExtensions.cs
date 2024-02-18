using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using StudioWhy.Terraform.Plugin.Services;

namespace StudioWhy.Terraform.Plugin;

public static class EndpointRouteBuilderExtensions
{
    public static IEndpointRouteBuilder MapTerraformPlugin(this IEndpointRouteBuilder endpointRouteBuilder)
    {
        endpointRouteBuilder.MapGrpcService<Terraform5ProviderService>();
        return endpointRouteBuilder;
    }
}

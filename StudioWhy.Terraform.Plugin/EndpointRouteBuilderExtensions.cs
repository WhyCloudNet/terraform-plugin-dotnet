using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using StudioWhy.Terraform.Plugin.Services.Tfplugin5;

namespace StudioWhy.Terraform.Plugin;

public static class EndpointRouteBuilderExtensions
{
    public static IEndpointRouteBuilder MapTerraformPlugin(this IEndpointRouteBuilder endpointRouteBuilder)
    {
        endpointRouteBuilder.MapGrpcService<TerraformProviderService>();
        return endpointRouteBuilder;
    }
}

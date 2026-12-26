using System.Security.Cryptography.X509Certificates;

namespace StudioWhy.Terraform.Plugin;

public record PluginHostCertificate(X509Certificate2 Certificate);

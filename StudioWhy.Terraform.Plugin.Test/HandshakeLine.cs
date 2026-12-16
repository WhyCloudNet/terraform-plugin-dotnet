using NUnit.Framework;

namespace StudioWhy.Terraform.Plugin.Test;

/// <summary>
/// The line Terraform reads from stdout to connect to the plugin, split into the five fields of the go-plugin handshake.
/// </summary>
internal sealed record HandshakeLine(string CoreProtocolVersion, string AppProtocolVersion, string Network, string Address, string Protocol, string Certificate)
{
    private const char Separator = '|';
    private const int FieldCount = 6;

    public static HandshakeLine Parse(string line)
    {
        string[] fields = line.Split(Separator);
        Assert.That(fields, Has.Length.EqualTo(FieldCount), "The handshake line must have six fields: " + line);
        return new HandshakeLine(fields[0], fields[1], fields[2], fields[3], fields[4], fields[5]);
    }
}

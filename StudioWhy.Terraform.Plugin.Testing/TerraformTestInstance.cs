using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace StudioWhy.Terraform.Plugin.Testing;

public sealed class TerraformTestInstance : ITerraformTestInstance
{
    private readonly string _terraformBin;
    private readonly string _providerName;
    private readonly int _port;

    public TerraformTestInstance(string terraformBin, string providerName, int port, string workDir)
    {
        _terraformBin = terraformBin;
        _providerName = providerName;
        _port = port;
        WorkDir = workDir;
    }

    public string WorkDir { get; private set; }

    public TimeSpan DefaultCommandTimeout { get; set; } = TimeSpan.FromMinutes(1);

    public async Task<string> RunCommandAsync(string command, TimeSpan? timeout = null)
    {
        timeout ??= DefaultCommandTimeout;

        ProcessStartInfo startInfo = new(_terraformBin, command)
        {
            WorkingDirectory = WorkDir,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };

        startInfo.EnvironmentVariables.Add("TF_REATTACH_PROVIDERS", $@"{{""example.com/example/{_providerName}"":{{""Protocol"":""grpc"",""ProtocolVersion"":6,""Pid"":{Environment.ProcessId},""Test"":true,""Addr"":{{""Network"":""tcp"",""String"":""127.0.0.1:{_port}""}}}}}}");

        Process p = Process.Start(startInfo);

        // Standard output and standard error arrive on different threads, so both write through one synchronized writer.
        // The inner writer is read only after WaitForExitAsync returns, which also waits for both streams to reach EOF.
        StringWriter output = new();
        TextWriter synchronizedOutput = TextWriter.Synchronized(output);
        p.OutputDataReceived += (sender, e) => synchronizedOutput.WriteLine(e.Data);
        p.ErrorDataReceived += (sender, e) => synchronizedOutput.WriteLine(e.Data);
        p.BeginOutputReadLine();
        p.BeginErrorReadLine();

        using CancellationTokenSource timeoutCts = new();
        timeoutCts.CancelAfter(timeout.Value);

        try
        {
            await p.WaitForExitAsync(timeoutCts.Token);
        }
        catch (TaskCanceledException)
        {
            p.Kill();
            await p.WaitForExitAsync();
            throw new TerraformCommandException(command, timeout, output.ToString());
        }

        if (p.ExitCode != 0)
        {
            throw new TerraformCommandException(command, p.ExitCode, output.ToString());
        }

        return output.ToString();
    }

    public void Dispose()
    {
        Directory.Delete(WorkDir, true);
    }
}

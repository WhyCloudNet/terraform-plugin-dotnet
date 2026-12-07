using System.Text;

namespace StudioWhy.Terraform.Plugin.Testing;

/// <summary>
/// Collects the lines a process writes to standard output and standard error. The process raises its output and error
/// events on different threads at the same time, and <see cref="StringBuilder"/> is not thread-safe, so every append and
/// read takes the same lock.
/// </summary>
internal sealed class ProcessOutputBuffer
{
    private readonly object _gate = new();
    private readonly StringBuilder _output = new();

    /// <summary>
    /// Appends one line of output, followed by a line break.
    /// </summary>
    /// <param name="line">The line, or <see langword="null"/> at the end of a stream, which appends only a line break.</param>
    public void AppendLine(string line)
    {
        lock (_gate)
        {
            _output.AppendLine(line);
        }
    }

    /// <summary>
    /// Returns all output appended so far.
    /// </summary>
    /// <returns>The output, one line per appended line.</returns>
    public override string ToString()
    {
        lock (_gate)
        {
            return _output.ToString();
        }
    }
}

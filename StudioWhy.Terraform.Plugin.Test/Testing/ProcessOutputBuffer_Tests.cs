using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using StudioWhy.Terraform.Plugin.Testing;

namespace StudioWhy.Terraform.Plugin.Test.Testing;

/// <summary>
/// <see cref="TerraformTestInstance"/> writes standard output and standard error into one <see cref="ProcessOutputBuffer"/>
/// from two threads at once, so the buffer must keep every line and never fail when it is read.
/// </summary>
[TestFixture(TestOf = typeof(ProcessOutputBuffer), Category = TestCategory.Unit)]
internal class ProcessOutputBuffer_Tests
{
    private const int WriterCount = 2;
    private const int LinesPerWriter = 20000;
    private const string OutputPrefix = "out";
    private const string ErrorPrefix = "err";
    private const string FirstLine = "Planning failed.";
    private const string SecondLine = "Error: the endpoint must use https.";

    [Test]
    public void ToString_AfterLinesAreAppended_ReturnsThemInOrder()
    {
        ProcessOutputBuffer buffer = new();

        buffer.AppendLine(FirstLine);
        buffer.AppendLine(SecondLine);

        Assert.That(buffer.ToString(), Is.EqualTo(FirstLine + Environment.NewLine + SecondLine + Environment.NewLine));
    }

    [Test]
    public void AppendLine_WithNull_AppendsOnlyALineBreak()
    {
        ProcessOutputBuffer buffer = new();

        buffer.AppendLine(null);

        Assert.That(buffer.ToString(), Is.EqualTo(Environment.NewLine));
    }

    [Test]
    public void ToString_WithNothingAppended_ReturnsAnEmptyString()
    {
        ProcessOutputBuffer buffer = new();

        Assert.That(buffer.ToString(), Is.Empty);
    }

    [Test]
    public async Task AppendLine_FromTwoThreadsAtOnce_KeepsEveryLine()
    {
        ProcessOutputBuffer buffer = new();
        using Barrier start = new(WriterCount);

        await Task.WhenAll(
            Task.Run(() => WriteLines(buffer, start, OutputPrefix)),
            Task.Run(() => WriteLines(buffer, start, ErrorPrefix)));

        string[] lines = buffer.ToString().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        Assert.That(lines.Count(line => line.StartsWith(OutputPrefix, StringComparison.Ordinal)), Is.EqualTo(LinesPerWriter));
        Assert.That(lines.Count(line => line.StartsWith(ErrorPrefix, StringComparison.Ordinal)), Is.EqualTo(LinesPerWriter));
        Assert.That(lines, Has.Length.EqualTo(WriterCount * LinesPerWriter));
    }

    [Test]
    public async Task ToString_WhileTwoThreadsAppend_DoesNotThrow()
    {
        ProcessOutputBuffer buffer = new();
        using Barrier start = new(WriterCount);
        Task writers = Task.WhenAll(
            Task.Run(() => WriteLines(buffer, start, OutputPrefix)),
            Task.Run(() => WriteLines(buffer, start, ErrorPrefix)));

        while (writers.IsCompleted is false)
        {
            Assert.That(() => buffer.ToString(), Throws.Nothing);
        }

        await writers;
        Assert.That(() => buffer.ToString(), Throws.Nothing);
    }

    private static void WriteLines(ProcessOutputBuffer buffer, Barrier start, string prefix)
    {
        start.SignalAndWait();
        for (int index = 0; index < LinesPerWriter; index++)
        {
            buffer.AppendLine($"{prefix} {index}");
        }
    }
}

using System;
using System.Collections.Generic;
using NUnit.Framework;
using StudioWhy.Terraform.Plugin.Testing;

namespace StudioWhy.Terraform.Plugin.Test;

[TestFixture(TestOf = typeof(LabEnvironment), Category = TestCategory.Unit)]
[NonParallelizable]
internal class LabEnvironment_Tests
{
    private const string HostValue = "lab.example.invalid";
    private const string PortValue = "22";
    private const string UserValue = "labuser";
    private const string KeyValue = "not-a-real-key";

    private static readonly string[] AllNames = new string[]
    {
        LabEnvironment.Host,
        LabEnvironment.Port,
        LabEnvironment.User,
        LabEnvironment.Key,
        LabEnvironment.Required,
    };

    private Dictionary<string, string> _original;

    [SetUp]
    public void SetUp()
    {
        _original = new Dictionary<string, string>();
        foreach (string name in AllNames)
        {
            _original[name] = Environment.GetEnvironmentVariable(name);
            Environment.SetEnvironmentVariable(name, null);
        }
    }

    [TearDown]
    public void TearDown()
    {
        foreach (string name in AllNames)
        {
            Environment.SetEnvironmentVariable(name, _original[name]);
        }
    }

    private static void SetAll()
    {
        Environment.SetEnvironmentVariable(LabEnvironment.Host, HostValue);
        Environment.SetEnvironmentVariable(LabEnvironment.Port, PortValue);
        Environment.SetEnvironmentVariable(LabEnvironment.User, UserValue);
        Environment.SetEnvironmentVariable(LabEnvironment.Key, KeyValue);
    }

    [Test]
    public void IgnoreUnlessConfigured_WhenEveryVariableIsSet_DoesNotThrow()
    {
        SetAll();

        Assert.DoesNotThrow(LabEnvironment.IgnoreUnlessConfigured);
    }

    [Test]
    public void IgnoreUnlessConfigured_WhenEveryVariableIsSetAndTheLabIsRequired_DoesNotThrow()
    {
        SetAll();
        Environment.SetEnvironmentVariable(LabEnvironment.Required, "1");

        Assert.DoesNotThrow(LabEnvironment.IgnoreUnlessConfigured);
    }

    [TestCase(LabEnvironment.Host, "WHYCLOUD_LAB_SSH_HOST is not set, so the lab SSH tests are skipped.")]
    [TestCase(LabEnvironment.Port, "WHYCLOUD_LAB_SSH_PORT is not set, so the lab SSH tests are skipped.")]
    [TestCase(LabEnvironment.User, "WHYCLOUD_LAB_SSH_USER is not set, so the lab SSH tests are skipped.")]
    [TestCase(LabEnvironment.Key, "WHYCLOUD_LAB_SSH_KEY is not set, so the lab SSH tests are skipped.")]
    public void IgnoreUnlessConfigured_WhenOneVariableIsUnset_SkipsWithAMessageNamingIt(string name, string expectedMessage)
    {
        SetAll();
        Environment.SetEnvironmentVariable(name, null);

        IgnoreException exception = Assert.Throws<IgnoreException>(LabEnvironment.IgnoreUnlessConfigured);

        Assert.That(exception.Message, Is.EqualTo(expectedMessage));
    }

    [Test]
    public void IgnoreUnlessConfigured_WhenAVariableIsEmpty_SkipsWithAMessageNamingIt()
    {
        SetAll();
        Environment.SetEnvironmentVariable(LabEnvironment.User, string.Empty);

        IgnoreException exception = Assert.Throws<IgnoreException>(LabEnvironment.IgnoreUnlessConfigured);

        Assert.That(exception.Message, Is.EqualTo("WHYCLOUD_LAB_SSH_USER is not set, so the lab SSH tests are skipped."));
    }

    [Test]
    public void IgnoreUnlessConfigured_WhenSeveralVariablesAreUnset_SkipsNamingTheHost()
    {
        Environment.SetEnvironmentVariable(LabEnvironment.Key, KeyValue);

        IgnoreException exception = Assert.Throws<IgnoreException>(LabEnvironment.IgnoreUnlessConfigured);

        Assert.That(exception.Message, Is.EqualTo("WHYCLOUD_LAB_SSH_HOST is not set, so the lab SSH tests are skipped."));
    }

    [Test]
    public void IgnoreUnlessConfigured_WhenAVariableIsUnsetAndRequiredIsNotOne_Skips()
    {
        SetAll();
        Environment.SetEnvironmentVariable(LabEnvironment.Port, null);
        Environment.SetEnvironmentVariable(LabEnvironment.Required, "0");

        IgnoreException exception = Assert.Throws<IgnoreException>(LabEnvironment.IgnoreUnlessConfigured);

        Assert.That(exception.Message, Is.EqualTo("WHYCLOUD_LAB_SSH_PORT is not set, so the lab SSH tests are skipped."));
    }

    [TestCase(LabEnvironment.Host, "WHYCLOUD_LAB_SSH_HOST is not set, but WHYCLOUD_LAB_REQUIRED=1 requires the lab SSH tests to run.")]
    [TestCase(LabEnvironment.Port, "WHYCLOUD_LAB_SSH_PORT is not set, but WHYCLOUD_LAB_REQUIRED=1 requires the lab SSH tests to run.")]
    [TestCase(LabEnvironment.User, "WHYCLOUD_LAB_SSH_USER is not set, but WHYCLOUD_LAB_REQUIRED=1 requires the lab SSH tests to run.")]
    [TestCase(LabEnvironment.Key, "WHYCLOUD_LAB_SSH_KEY is not set, but WHYCLOUD_LAB_REQUIRED=1 requires the lab SSH tests to run.")]
    public void IgnoreUnlessConfigured_WhenOneVariableIsUnsetAndTheLabIsRequired_FailsWithAMessageNamingIt(string name, string expectedMessage)
    {
        SetAll();
        Environment.SetEnvironmentVariable(name, null);
        Environment.SetEnvironmentVariable(LabEnvironment.Required, "1");

        AssertionException exception = Assert.Throws<AssertionException>(LabEnvironment.IgnoreUnlessConfigured);

        Assert.That(exception.Message, Is.EqualTo(expectedMessage));
    }

    [Test]
    public void Require_WhenTheVariableIsSet_ReturnsItsValue()
    {
        Environment.SetEnvironmentVariable(LabEnvironment.Host, HostValue);

        Assert.That(LabEnvironment.Require(LabEnvironment.Host), Is.EqualTo(HostValue));
    }

    [Test]
    public void Require_WhenTheVariableIsUnset_SkipsWithAMessageNamingIt()
    {
        IgnoreException exception = Assert.Throws<IgnoreException>(() => LabEnvironment.Require(LabEnvironment.Port));

        Assert.That(exception.Message, Is.EqualTo("WHYCLOUD_LAB_SSH_PORT is not set, so the lab SSH tests are skipped."));
    }

    [Test]
    public void Require_WhenTheVariableIsUnsetAndTheLabIsRequired_FailsWithAMessageNamingIt()
    {
        Environment.SetEnvironmentVariable(LabEnvironment.Required, "1");

        AssertionException exception = Assert.Throws<AssertionException>(() => LabEnvironment.Require(LabEnvironment.Key));

        Assert.That(exception.Message, Is.EqualTo("WHYCLOUD_LAB_SSH_KEY is not set, but WHYCLOUD_LAB_REQUIRED=1 requires the lab SSH tests to run."));
    }
}

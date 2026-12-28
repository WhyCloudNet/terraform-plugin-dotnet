using System;
using System.Linq;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using NUnit.Framework;
using Org.BouncyCastle.Crypto;
using Org.BouncyCastle.Crypto.Parameters;
using StudioWhy.Terraform.Plugin.Testing;

namespace StudioWhy.Terraform.Plugin.Test;

[TestFixture(Category = TestCategory.Unit)]
internal class CertificateGenerator_Tests
{
    private const string SubjectName = "CN=127.0.0.1";
    private const string IssuerName = "CN=root ca";
    private const int ExpectedKeySize = 2048;
    private const int ValidityYears = 2;
    private const string Sha256WithRsaOid = "1.2.840.113549.1.1.11";
    private const string SubjectAlternativeNameOid = "2.5.29.17";
    private const string ExpectedDnsName = "localhost";
    private const string SignedText = "plugin handshake";

    private DateTime _generatedFrom;
    private DateTime _generatedTo;
    private AsymmetricKeyParameter _issuerKey;
    private X509Certificate2 _certificate;

    [OneTimeSetUp]
    public void OneTimeSetUp()
    {
        _issuerKey = CertificateGenerator.GeneratePrivateKey();
        _generatedFrom = DateTime.UtcNow.Date;
        _certificate = CertificateGenerator.GenerateSelfSignedCertificate(SubjectName, IssuerName, _issuerKey);
        _generatedTo = DateTime.UtcNow.Date;
    }

    [OneTimeTearDown]
    public void OneTimeTearDown()
    {
        _certificate.Dispose();
    }

    [Test]
    public void GeneratePrivateKey_WhenCalled_ReturnsAnRsaPrivateKeyOf2048Bits()
    {
        RsaPrivateCrtKeyParameters key = CertificateGenerator.GeneratePrivateKey() as RsaPrivateCrtKeyParameters;

        Assert.That(key, Is.Not.Null);
        Assert.That(key.IsPrivate, Is.True);
        Assert.That(key.Modulus.BitLength, Is.EqualTo(ExpectedKeySize));
    }

    [Test]
    public void GeneratePrivateKey_CalledTwice_ReturnsDifferentKeys()
    {
        RsaPrivateCrtKeyParameters first = (RsaPrivateCrtKeyParameters)CertificateGenerator.GeneratePrivateKey();
        RsaPrivateCrtKeyParameters second = (RsaPrivateCrtKeyParameters)CertificateGenerator.GeneratePrivateKey();

        Assert.That(first.Modulus, Is.Not.EqualTo(second.Modulus));
    }

    [Test]
    public void GenerateSelfSignedCertificate_WhenCalled_SetsTheSubjectAndTheIssuerFromTheArguments()
    {
        Assert.That(_certificate.Subject, Is.EqualTo(SubjectName));
        Assert.That(_certificate.Issuer, Is.EqualTo(IssuerName));
    }

    [Test]
    public void GenerateSelfSignedCertificate_WhenCalled_IsValidFromMidnightUtcTodayForTwoYears()
    {
        DateTime notBefore = _certificate.NotBefore.ToUniversalTime();
        DateTime notAfter = _certificate.NotAfter.ToUniversalTime();

        Assert.That(notBefore, Is.InRange(_generatedFrom, _generatedTo));
        Assert.That(notAfter, Is.EqualTo(notBefore.AddYears(ValidityYears)));
    }

    [Test]
    public void GenerateSelfSignedCertificate_WhenCalled_HasAPrivateKeyThatMatchesThePublicKey()
    {
        Assert.That(_certificate.HasPrivateKey, Is.True);
        using RSA privateKey = _certificate.GetRSAPrivateKey();
        using RSA publicKey = _certificate.GetRSAPublicKey();
        byte[] data = Encoding.UTF8.GetBytes(SignedText);

        byte[] signature = privateKey.SignData(data, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);

        Assert.That(publicKey.VerifyData(data, signature, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1), Is.True);
    }

    [Test]
    public void GenerateSelfSignedCertificate_WhenCalled_UsesAnRsaKeyOf2048Bits()
    {
        using RSA publicKey = _certificate.GetRSAPublicKey();

        Assert.That(publicKey.KeySize, Is.EqualTo(ExpectedKeySize));
    }

    [Test]
    public void GenerateSelfSignedCertificate_WhenCalled_IsSignedWithSha256AndRsa()
    {
        Assert.That(_certificate.SignatureAlgorithm.Value, Is.EqualTo(Sha256WithRsaOid));
    }

    [Test]
    public void GenerateSelfSignedCertificate_WhenCalled_HasLocalhostAsItsOnlySubjectAlternativeName()
    {
        X509Extension extension = _certificate.Extensions.Cast<X509Extension>().Single(candidate => candidate.Oid.Value == SubjectAlternativeNameOid);
        X509SubjectAlternativeNameExtension alternativeNames = new X509SubjectAlternativeNameExtension(extension.RawData, extension.Critical);

        Assert.That(alternativeNames.EnumerateDnsNames(), Is.EqualTo(new[] { ExpectedDnsName }));
        Assert.That(alternativeNames.EnumerateIPAddresses(), Is.Empty);
    }

    [Test]
    public void GenerateSelfSignedCertificate_CalledTwice_UsesADifferentSerialNumberAndKeyEachTime()
    {
        using X509Certificate2 other = CertificateGenerator.GenerateSelfSignedCertificate(SubjectName, IssuerName, _issuerKey);

        Assert.That(other.SerialNumber, Is.Not.EqualTo(_certificate.SerialNumber));
        Assert.That(other.GetPublicKeyString(), Is.Not.EqualTo(_certificate.GetPublicKeyString()));
    }

    [Test]
    public void GenerateSelfSignedCertificate_ForAnotherSubjectAndIssuer_UsesThem()
    {
        using X509Certificate2 other = CertificateGenerator.GenerateSelfSignedCertificate("CN=other subject", "CN=other issuer", _issuerKey);

        Assert.That((other.Subject, other.Issuer), Is.EqualTo(("CN=other subject", "CN=other issuer")));
    }

    [Test]
    public void GenerateSelfSignedCertificate_WithAPublicKeyAsTheIssuerKey_Throws()
    {
        RsaPrivateCrtKeyParameters privateKey = (RsaPrivateCrtKeyParameters)_issuerKey;
        RsaKeyParameters publicKey = new RsaKeyParameters(false, privateKey.Modulus, privateKey.PublicExponent);

        Assert.That(() => CertificateGenerator.GenerateSelfSignedCertificate(SubjectName, IssuerName, publicKey), Throws.Exception);
    }

    [Test]
    public void GenerateSelfSignedCertificate_WithANullIssuerKey_Throws()
    {
        Assert.That(() => CertificateGenerator.GenerateSelfSignedCertificate(SubjectName, IssuerName, null), Throws.Exception);
    }

    [Test]
    public void GenerateSelfSignedCertificate_WithADistinguishedNameThatDoesNotParse_Throws()
    {
        Assert.That(() => CertificateGenerator.GenerateSelfSignedCertificate("not a distinguished name", IssuerName, _issuerKey), Throws.Exception);
    }
}

using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Org.BouncyCastle.Asn1;
using Org.BouncyCastle.Asn1.Pkcs;
using Org.BouncyCastle.Asn1.X509;
using Org.BouncyCastle.Crypto;
using Org.BouncyCastle.Crypto.Generators;
using Org.BouncyCastle.Crypto.Operators;
using Org.BouncyCastle.Crypto.Parameters;
using Org.BouncyCastle.Crypto.Prng;
using Org.BouncyCastle.Math;
using Org.BouncyCastle.OpenSsl;
using Org.BouncyCastle.Pkcs;
using Org.BouncyCastle.Security;
using Org.BouncyCastle.Utilities;
using Org.BouncyCastle.X509;

namespace StudioWhy.Terraform.Plugin;

public static class CertificateGenerator
{
    private const int KeyStrength = 2048;

    public static AsymmetricKeyParameter GeneratePrivateKey()
    {
        CryptoApiRandomGenerator randomGenerator = new();
        SecureRandom random = new(randomGenerator);

        // Generate Key
        KeyGenerationParameters keyGenerationParameters = new(random, KeyStrength);
        RsaKeyPairGenerator keyPairGenerator = new();
        keyPairGenerator.Init(keyGenerationParameters);
        return keyPairGenerator.GenerateKeyPair().Private;
    }

    public static X509Certificate2 GenerateSelfSignedCertificate(string subjectName, string issuerName, AsymmetricKeyParameter issuerPrivKey)
    {
        CryptoApiRandomGenerator randomGenerator = new();
        SecureRandom random = new(randomGenerator);
        X509V3CertificateGenerator certificateGenerator = new();

        // Serial Number
        BigInteger serialNumber = BigIntegers.CreateRandomInRange(BigInteger.One, BigInteger.ValueOf(long.MaxValue), random);
        certificateGenerator.SetSerialNumber(serialNumber);

        // Issuer and SN
        X509Name subjectDN = new(subjectName);
        X509Name issuerDN = new(issuerName);
        certificateGenerator.SetIssuerDN(issuerDN);
        certificateGenerator.SetSubjectDN(subjectDN);

        // SAN
        GeneralNames subjectAltName = new(new GeneralName(GeneralName.DnsName, "localhost"));
        certificateGenerator.AddExtension(X509Extensions.SubjectAlternativeName, false, subjectAltName);

        // Validity
        DateTime notBefore = DateTime.UtcNow.Date;
        DateTime notAfter = notBefore.AddYears(2);
        certificateGenerator.SetNotBefore(notBefore);
        certificateGenerator.SetNotAfter(notAfter);

        // Public Key
        KeyGenerationParameters keyGenerationParameters = new(random, KeyStrength);
        RsaKeyPairGenerator keyPairGenerator = new();
        keyPairGenerator.Init(keyGenerationParameters);
        AsymmetricCipherKeyPair subjectKeyPair = keyPairGenerator.GenerateKeyPair();
        certificateGenerator.SetPublicKey(subjectKeyPair.Public);

        // Sign certificate
        Asn1SignatureFactory signatureFactory = new("SHA256WithRSA", issuerPrivKey, random);
        Org.BouncyCastle.X509.X509Certificate certificate = certificateGenerator.Generate(signatureFactory);
        X509Certificate2 x509 = X509CertificateLoader.LoadPkcs12(certificate.GetEncoded(), null, X509KeyStorageFlags.Exportable);

        // Private key
        PrivateKeyInfo privateKeyInfo = PrivateKeyInfoFactory.CreatePrivateKeyInfo(subjectKeyPair.Private);

        Asn1Sequence seq = (Asn1Sequence)Asn1Object.FromByteArray(privateKeyInfo.ParsePrivateKey().GetDerEncoded());
        if (seq.Count != 9)
        {
            throw new PemException("Invalid RSA private key");
        }

        RsaPrivateKeyStructure rsa = RsaPrivateKeyStructure.GetInstance(seq);
        RsaPrivateCrtKeyParameters rsaparams = new(rsa.Modulus, rsa.PublicExponent, rsa.PrivateExponent, rsa.Prime1, rsa.Prime2, rsa.Exponent1, rsa.Exponent2, rsa.Coefficient);

        RSAParameters parms = DotNetUtilities.ToRSAParameters(rsaparams);
        RSA rsa1 = RSA.Create();
        rsa1.ImportParameters(parms);

        // https://github.com/dotnet/runtime/issues/23749
        X509Certificate2 cert = x509.CopyWithPrivateKey(rsa1);

        return X509CertificateLoader.LoadCertificate(cert.Export(X509ContentType.Pkcs12));
    }
}

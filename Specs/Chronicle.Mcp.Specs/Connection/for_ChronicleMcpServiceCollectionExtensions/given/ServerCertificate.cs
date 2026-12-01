// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Net;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace Cratis.Chronicle.Mcp.Connection.for_ChronicleMcpServiceCollectionExtensions.given;

/// <summary>
/// A synthetic loopback server certificate, either self-signed or issued by a spec-generated authority.
/// </summary>
public sealed class ServerCertificate : IDisposable
{
    readonly string? _authorityPath;

    /// <summary>Initializes a new instance of the <see cref="ServerCertificate"/> class.</summary>
    /// <param name="issuedByAuthority">Whether the certificate is issued by a generated authority rather than self-signed.</param>
    public ServerCertificate(bool issuedByAuthority)
    {
        var now = DateTimeOffset.UtcNow;
        using var key = RSA.Create(2048);
        if (!issuedByAuthority)
        {
            var selfSigned = new CertificateRequest("CN=localhost", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            using var self = selfSigned.CreateSelfSigned(now.AddMinutes(-1), now.AddMinutes(5));
            Certificate = X509CertificateLoader.LoadPkcs12(self.Export(X509ContentType.Pfx), null);
            return;
        }

        using var authorityKey = RSA.Create(2048);
        var authorityRequest = new CertificateRequest("CN=Spec Authority", authorityKey, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        authorityRequest.CertificateExtensions.Add(new X509BasicConstraintsExtension(true, false, 0, true));
        authorityRequest.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.KeyCertSign, true));
        using var authority = authorityRequest.CreateSelfSigned(now.AddMinutes(-1), now.AddMinutes(5));
        var leafRequest = new CertificateRequest("CN=localhost", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        var names = new SubjectAlternativeNameBuilder();
        names.AddDnsName("localhost");
        names.AddIpAddress(IPAddress.Loopback);
        leafRequest.CertificateExtensions.Add(names.Build());
        using var issued = leafRequest.Create(authority, now.AddMinutes(-1), now.AddMinutes(4), RandomNumberGenerator.GetBytes(8));
        using var withKey = issued.CopyWithPrivateKey(key);
        Certificate = X509CertificateLoader.LoadPkcs12(withKey.Export(X509ContentType.Pfx), null);
        _authorityPath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.pem");
        File.WriteAllText(_authorityPath, authority.ExportCertificatePem());
    }

    /// <summary>Gets the server certificate with its private key.</summary>
    public X509Certificate2 Certificate { get; }

    /// <summary>Gets the path of the file holding the issuing authority certificate.</summary>
    /// <exception cref="InvalidOperationException">Thrown when the certificate is self-signed.</exception>
    public string AuthorityPath => _authorityPath ?? throw new InvalidOperationException("The certificate has no issuing authority.");

    /// <inheritdoc/>
    public void Dispose()
    {
        Certificate.Dispose();
        if (_authorityPath is not null)
        {
            File.Delete(_authorityPath);
        }
    }
}

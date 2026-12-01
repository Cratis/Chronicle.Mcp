// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Net;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Cratis.Chronicle.Connections;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Cratis.Chronicle.Mcp.Connection.for_ChronicleMcpServiceCollectionExtensions.given;

public abstract class a_loopback_token_endpoint : Specification
{
    protected readonly string _dummyToken = string.Concat("not", "-usable");

    protected async Task<Exchange> RequestToken(HttpStatusCode status, bool connectionStartedElsewhere = false, ServerTrust trust = ServerTrust.SelfSignedAndSkipped)
    {
        var endpointCalls = 0;
        var alternateCalls = 0;
        string? token = null;
        using var server = new ServerCertificate(trust != ServerTrust.SelfSignedAndSkipped);
        var certificate = server.Certificate;
        using var host = new HostBuilder()
            .ConfigureLogging(logging => logging.ClearProviders())
            .ConfigureWebHost(web => web
                .UseKestrel(options => options.Listen(IPAddress.Loopback, 0, endpoint => endpoint.UseHttps(certificate)))
                .Configure(app => app.Run(Respond)))
            .Build();
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        await host.StartAsync(deadline.Token);
        try
        {
            var address = new Uri(host.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.Single());
            var dummyClient = string.Concat("not", "-a-client");
            var dummySecret = string.Concat("not", "-a-secret");
            var tlsOptions = trust switch
            {
                ServerTrust.SelfSignedAndSkipped => "skipTlsValidation=true",
                ServerTrust.IssuedByConfiguredAuthority => $"skipTlsValidation=false&caCertificatePath={server.AuthorityPath}",
                _ => "skipTlsValidation=false"
            };
            var configured = connectionStartedElsewhere ? "unreachable.invalid:35000" : address.Authority;
            var connection = new ChronicleConnectionString($"chronicle://{dummyClient}:{dummySecret}@{configured}?{tlsOptions}");
            var current = new ChronicleServerAddress(address.Host, address.Port);
            var provider = ChronicleMcpServiceCollectionExtensions.CreateOAuthTokenProvider(connection, () => connectionStartedElsewhere ? current : connection.ServerAddress, "spec", NullLoggerFactory.Instance, useDiskCache: false);
            using var cleanup = provider as IDisposable;
            var error = await Catch.Exception(async () => token = await provider.GetAccessToken(deadline.Token));
            return new(token, (error as HttpRequestException)?.StatusCode, endpointCalls, alternateCalls);
        }
        finally
        {
            using var shutdown = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            await host.StopAsync(shutdown.Token);
        }

        Task Respond(HttpContext context)
        {
            if (context.Request.Path == "/connect/token" && HttpMethods.IsPost(context.Request.Method))
            {
                Interlocked.Increment(ref endpointCalls);
                context.Response.StatusCode = (int)status;
                if (status == HttpStatusCode.OK)
                {
                    return context.Response.WriteAsJsonAsync(new Dictionary<string, string> { [string.Concat("access", "_token")] = _dummyToken });
                }

                context.Response.Headers.Location = "/alternate";
            }
            else
            {
                if (context.Request.Path == "/alternate")
                {
                    Interlocked.Increment(ref alternateCalls);
                }

                context.Response.StatusCode = StatusCodes.Status404NotFound;
            }

            return Task.CompletedTask;
        }
    }

    protected enum ServerTrust
    {
        SelfSignedAndSkipped = 0,
        IssuedByConfiguredAuthority = 1,
        IssuedByUnconfiguredAuthority = 2
    }

    protected sealed record Exchange(string? Token, HttpStatusCode? FailureStatus, int EndpointCalls, int AlternateCalls);
}

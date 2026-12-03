using System.Net;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Provisioning;
using Hostpanel.Sdk.Plugins.VirtualServers;
using Innovayse.Hostpanel.Plugins.UpCloud.Domain.Enums;
using Innovayse.Hostpanel.Plugins.UpCloud.Domain.Exceptions;
using Innovayse.Hostpanel.Plugins.UpCloud.Infrastructure;
using Innovayse.Hostpanel.Plugins.UpCloud.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.UpCloud.Tests.Infrastructure;

/// <summary>
/// The client as the provider uses it: where requests go, how they are signed, and what a failure reveals.
/// </summary>
public sealed class UpCloudApiClientTests
{
    /// <summary>
    /// Gets the harness the test runs on.
    /// </summary>
    private ProviderHarness Harness { get; } = new();

    /// <summary>
    /// Every request goes to the API's host over HTTPS on port 443, below <c>/1.3/</c>, signed with the token.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Requests_GoOnlyToTheApiSignedWithTheToken()
    {
        await Harness.Provider.CreateServerAsync(ProviderHarness.Create(), CancellationToken.None);

        Assert.NotEmpty(Harness.Cloud.Requests);
        Assert.All(Harness.Cloud.Requests, request =>
        {
            Assert.Equal("https", request.Scheme);
            Assert.Equal("api.upcloud.com", request.Host);
            Assert.Equal(443, request.Port);
            Assert.StartsWith("/1.3/", request.Path, StringComparison.Ordinal);
            Assert.Equal("Bearer " + FakeUpCloud.Token, request.Authorization);
            Assert.DoesNotContain(FakeUpCloud.Token, request.RawQuery, StringComparison.Ordinal);
        });
    }

    /// <summary>
    /// A sub account is accepted through HTTP Basic.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task TestConnection_WithASubAccount_Connects()
    {
        var result = await Harness.Provider.TestServerConnectionAsync(
            new PanelTestConnectionContext(ProviderHarness.SubAccount()),
            CancellationToken.None);

        Assert.Equal(PanelConnectionOutcome.Connected, result.Outcome);
        Assert.StartsWith("Basic ", Harness.Cloud.Requests.Single().Authorization, StringComparison.Ordinal);
    }

    /// <summary>
    /// A platform that cannot be reached is thrown as Unreachable, and the message names neither host nor port.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Unreachable_IsThrownWithoutTheAddress()
    {
        var server = Harness.Cloud.AddServer("web.example.test");
        Harness.Cloud.Unreachable = true;

        var exception = await Assert.ThrowsAsync<UpCloudApiException>(
            () => Harness.Provider.StartServerAsync(ProviderHarness.On(server), CancellationToken.None));

        Assert.Equal(UpCloudApiFailureKind.Unreachable, exception.Kind);
        Assert.Null(exception.InnerException);
        Assert.DoesNotContain("api.upcloud.com", exception.Message, StringComparison.Ordinal);
    }

    /// <summary>
    /// A rate limit and a state conflict are thrown with their kind, never turned into an outcome.
    /// </summary>
    /// <param name="status">The HTTP status.</param>
    /// <param name="code">The error code.</param>
    /// <param name="kind">The kind expected.</param>
    /// <returns>A task that completes when the test is done.</returns>
    [Theory]
    [InlineData(HttpStatusCode.TooManyRequests, "TOO_MANY_REQUESTS", UpCloudApiFailureKind.RateLimited)]
    [InlineData(HttpStatusCode.Conflict, "SERVER_STATE_ILLEGAL", UpCloudApiFailureKind.Unsettled)]
    [InlineData(HttpStatusCode.ServiceUnavailable, "SERVICE_UNAVAILABLE", UpCloudApiFailureKind.ServerError)]
    public async Task TransientAnswers_AreThrown(HttpStatusCode status, string code, UpCloudApiFailureKind kind)
    {
        var server = Harness.Cloud.AddServer("web.example.test");
        Harness.Cloud.Override = _ => FakeUpCloud.Error(status, code, "message naming web.example.test");

        var exception = await Assert.ThrowsAsync<UpCloudApiException>(
            () => Harness.Provider.StopServerAsync(ProviderHarness.On(server), CancellationToken.None));

        Assert.Equal(kind, exception.Kind);
        Assert.DoesNotContain("web.example.test", exception.Message, StringComparison.Ordinal);
    }

    /// <summary>
    /// A refusal is logged with the call and the status only, never with the platform's message.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Refusal_IsLoggedWithoutThePlatformText()
    {
        Harness.Cloud.CreateRefusal = (HttpStatusCode.Forbidden, "SERVER_CORE_LIMIT_REACHED");

        await Harness.Provider.CreateServerAsync(ProviderHarness.Create(), CancellationToken.None);

        Assert.Contains(Harness.Log.Lines, line => line.Contains("HTTP 403", StringComparison.Ordinal));
        Assert.DoesNotContain(Harness.Log.Lines, line => line.Contains("Synthetic", StringComparison.Ordinal));
    }

    /// <summary>
    /// The text of an answer, which carries the root password of a create or the VNC password of a server, is never
    /// printed with the answer.
    /// </summary>
    [Fact]
    public void Reply_ToString_DoesNotPrintTheBody()
    {
        var reply = new UpCloudReply(HttpStatusCode.OK, "{\"password\":\"" + FakeUpCloud.GeneratedPassword + "\"}");

        Assert.DoesNotContain(FakeUpCloud.GeneratedPassword, reply.ToString(), StringComparison.Ordinal);
    }

    /// <summary>
    /// A hard power off sends the hard stop, and a repeat sends it once.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task PowerOff_SendsAHardStopOnce()
    {
        var server = Harness.Cloud.AddServer("web-0142.example.test");

        var first = await VirtualServerContract.AssertPowerOffIsIdempotentAsync(
            Harness.Provider,
            ProviderHarness.On(server),
            3,
            CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, first.Outcome);
        var stop = Assert.Single(Harness.Cloud.Requests, request => request.Path.EndsWith("/stop", StringComparison.Ordinal));
        Assert.Contains("\"stop_type\":\"hard\"", stop.Body, StringComparison.Ordinal);
    }
}

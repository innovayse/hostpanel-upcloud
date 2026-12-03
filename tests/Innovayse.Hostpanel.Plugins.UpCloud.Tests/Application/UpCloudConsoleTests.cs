using System.Net;
using System.Text.Json.Nodes;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.VirtualServers;
using Innovayse.Hostpanel.Plugins.UpCloud.Domain;
using Innovayse.Hostpanel.Plugins.UpCloud.Domain.Enums;
using Innovayse.Hostpanel.Plugins.UpCloud.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.UpCloud.Tests.Application;

/// <summary>
/// The console: the VNC remote access of a server, answered as an endpoint (host, port, password) and never as an
/// address, turned on with a generated password only when it is off.
/// </summary>
public sealed class UpCloudConsoleTests
{
    /// <summary>
    /// Gets the harness the test runs on.
    /// </summary>
    private ProviderHarness Harness { get; } = new();

    /// <summary>
    /// Remote access that is already on is answered as the platform shows it, and nothing is changed.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Console_WhenRemoteAccessIsOn_AnswersTheEndpointWithoutChangingAnything()
    {
        var server = Harness.Cloud.AddServer("web.example.test");
        server.RemoteAccessEnabled = true;

        var result = await Harness.Provider.CreateConsoleSessionAsync(ProviderHarness.On(server), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        var console = result.Value!;
        VirtualServerContract.AssertConsoleIsWellFormed(console);
        Assert.Equal(string.Empty, console.Url);
        Assert.Null(console.ExpiresAt);
        Assert.Equal(
            new VirtualServerConsoleEndpoint(VirtualServerConsoleProtocol.Vnc, server.RemoteAccessHost, 3000, server.RemoteAccessPassword),
            console.Endpoint);
        Assert.Equal(0, Harness.Cloud.Count(HttpMethod.Put, $"server/{server.Id}"));
    }

    /// <summary>
    /// Remote access that is off is turned on with a generated password the platform accepts, on a running server and
    /// without a stop, and the answer carries that password.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Console_WhenRemoteAccessIsOff_TurnsItOnWithAGeneratedPassword()
    {
        var server = Harness.Cloud.AddServer("web.example.test");

        var result = await Harness.Provider.CreateConsoleSessionAsync(ProviderHarness.On(server), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        var console = result.Value!;
        VirtualServerContract.AssertConsoleIsWellFormed(console);
        var put = Assert.Single(Harness.Cloud.Requests, request => request.Method == HttpMethod.Put);
        var sent = JsonNode.Parse(put.Body)!["server"]!.AsObject();
        Assert.Equal(["remote_access_enabled", "remote_access_password"], sent.Select(pair => pair.Key).Order().ToArray());
        Assert.Equal("yes", (string?)sent["remote_access_enabled"]);
        var password = (string?)sent["remote_access_password"];
        Assert.Matches("^[a-zA-Z0-9]{8}$", password!);
        Assert.Equal(password, console.Endpoint!.Password);
        Assert.True(server.RemoteAccessEnabled);
        Assert.Empty(server.Stops);
        Assert.Equal("started", server.State);
    }

    /// <summary>
    /// A password the generator makes is always one the platform accepts, and they are not all the same.
    /// </summary>
    [Fact]
    public void GeneratedPassword_IsEightAllowedCharactersAndNotRepeated()
    {
        var passwords = Enumerable.Range(0, 50).Select(_ => UpCloudRemoteAccessPasswords.Generate()).ToArray();

        Assert.All(passwords, password => Assert.Matches("^[a-zA-Z0-9]{8}$", password));
        Assert.All(passwords, password => Assert.True(UpCloudRemoteAccessPasswords.IsValid(password)));
        Assert.True(passwords.Distinct().Count() > 1);
        Assert.False(UpCloudRemoteAccessPasswords.IsValid("short"));
        Assert.False(UpCloudRemoteAccessPasswords.IsValid("with-dash"));
    }

    /// <summary>
    /// A server the account does not hold is NotFound and nothing is changed.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Console_OfAnUnknownServer_IsNotFound()
    {
        var result = await Harness.Provider.CreateConsoleSessionAsync(ProviderHarness.OnUnknown(), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.NotFound, result.Outcome);
        Assert.DoesNotContain(Harness.Cloud.Requests, request => request.Method == HttpMethod.Put);
    }

    /// <summary>
    /// A suspended server gets no console: whoever opens it controls the server.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Console_OfASuspendedServer_IsRefusedWithAccessDenied()
    {
        var server = Harness.Cloud.AddServer("web.example.test", "stopped");
        await Harness.MarkAsync(server, UpCloudMark.Suspended);

        var result = await Harness.Provider.CreateConsoleSessionAsync(ProviderHarness.On(server), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Refused, result.Outcome);
        Assert.Equal(PanelRefusalReason.AccessDenied, result.Reason);
        Assert.DoesNotContain(Harness.Cloud.Requests, request => request.Method == HttpMethod.Put);
    }

    /// <summary>
    /// A remote access of a kind other than VNC is NotSupported and is not changed, because changing the kind needs a
    /// stopped server.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Console_OfANonVncKind_IsNotSupported()
    {
        var server = Harness.Cloud.AddServer("web.example.test");
        server.RemoteAccessType = "spice";

        var result = await Harness.Provider.CreateConsoleSessionAsync(ProviderHarness.On(server), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.NotSupported, result.Outcome);
        Assert.DoesNotContain(Harness.Cloud.Requests, request => request.Method == HttpMethod.Put);
    }

    /// <summary>
    /// A clear refusal of the platform for the change is a refusal outcome with no console.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Console_WhenThePlatformRefusesTheChange_IsRefused()
    {
        var server = Harness.Cloud.AddServer("web.example.test");
        Harness.Cloud.Override = request => request.Method == HttpMethod.Put
            ? FakeUpCloud.Error(HttpStatusCode.Forbidden, "SERVER_FORBIDDEN")
            : null;

        var result = await Harness.Provider.CreateConsoleSessionAsync(ProviderHarness.On(server), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Refused, result.Outcome);
        Assert.Null(result.Value);
    }

    /// <summary>
    /// The password is in the field made for it only: not in the printed console and not in the logs.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Console_HidesThePasswordEverywhereButItsField()
    {
        var server = Harness.Cloud.AddServer("web.example.test");

        var result = await Harness.Provider.CreateConsoleSessionAsync(ProviderHarness.On(server), CancellationToken.None);

        var password = result.Value!.Endpoint!.Password!;
        VirtualServerContract.AssertHidesSecrets(result.Value, password);
        Assert.DoesNotContain(password, result.Value.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain(Harness.Log.Lines, line => line.Contains(password, StringComparison.Ordinal));
    }
}

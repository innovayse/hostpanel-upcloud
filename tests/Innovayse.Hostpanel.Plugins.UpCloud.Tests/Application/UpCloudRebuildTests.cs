using System.Net;
using System.Text.Json.Nodes;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Provisioning;
using Hostpanel.Sdk.Plugins.VirtualServers;
using Innovayse.Hostpanel.Plugins.UpCloud.Domain.Enums;
using Innovayse.Hostpanel.Plugins.UpCloud.Domain.Exceptions;
using Innovayse.Hostpanel.Plugins.UpCloud.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.UpCloud.Tests.Application;

/// <summary>
/// The rebuild: the documented call, the SSH key only access, and that a repeated rebuild never wipes a disk twice.
/// </summary>
public sealed class UpCloudRebuildTests
{
    /// <summary>
    /// The end of the path of every rebuild call.
    /// </summary>
    private const string RebuildSuffix = "/rebuild";

    /// <summary>
    /// Gets the harness the test runs on.
    /// </summary>
    private ProviderHarness Harness { get; } = new();

    /// <summary>
    /// A rebuild of a running server stops it hard, then sends the documented body with the key and no password, and
    /// answers no generated password.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Rebuild_ARunningServerWithAKey_StopsHardAndSendsTheDocumentedBody()
    {
        var server = Harness.Cloud.AddServer("web.example.test");

        var result = await Harness.Provider.RebuildServerAsync(Rebuild(server), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        Assert.Null(Assert.IsType<VirtualServerRootPassword>(result.Value).GeneratedPassword);
        Assert.True(result.Value!.SshKeyOnly);
        Assert.Equal(new[] { "hard" }, server.Stops);
        var sent = JsonNode.Parse(Assert.Single(server.Rebuilds))!["server_rebuild"]!;
        Assert.Equal(FakeUpCloud.DebianTemplate, (string?)sent["clone_source"]);
        Assert.Equal(FakeServer.FirstDisk.ToString("D"), (string?)sent["detach_disk"]);
        Assert.Equal("yes", (string?)sent["delete_detached_disk"]);
        Assert.Equal("none", (string?)sent["password_delivery"]);
        Assert.Equal("root", (string?)sent["login_user"]!["username"]);
        Assert.Equal("no", (string?)sent["login_user"]!["create_password"]);
        Assert.Equal(ProviderHarness.SshKey, (string?)sent["login_user"]!["ssh_keys"]!["ssh_key"]![0]);
        Assert.DoesNotContain(ProviderHarness.SamplePassword, server.Rebuilds[0], StringComparison.Ordinal);
        Assert.Equal(
            FakeServer.FirstDisk.ToString("D"),
            await Harness.MarkValueAsync(server, UpCloudMark.Rebuilding));
    }

    /// <summary>
    /// A stopped server is rebuilt without a stop.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Rebuild_AStoppedServer_SendsNoStop()
    {
        var server = Harness.Cloud.AddServer("web.example.test", "stopped");

        var result = await Harness.Provider.RebuildServerAsync(Rebuild(server), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        Assert.Empty(server.Stops);
        Assert.Single(server.Rebuilds);
    }

    /// <summary>
    /// A rebuild repeated while the platform still rebuilds is thrown, so the host asks again, and sends nothing.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Rebuild_RepeatedWhileInMaintenance_ThrowsAndDoesNotWipeTwice()
    {
        Harness.Cloud.ActionPolls = 0;
        var server = Harness.Cloud.AddServer("web.example.test", "stopped");
        _ = await Harness.Provider.RebuildServerAsync(Rebuild(server), CancellationToken.None);
        server.State = "maintenance";

        await Assert.ThrowsAsync<UpCloudApiException>(
            () => Harness.Provider.RebuildServerAsync(Rebuild(server), CancellationToken.None));

        Assert.Single(server.Rebuilds);
        Assert.True(await Harness.IsMarkedAsync(server, UpCloudMark.Rebuilding));
    }

    /// <summary>
    /// A rebuild repeated after the platform finished is AlreadyApplied, wipes nothing and clears the mark, so the next
    /// request rebuilds again.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Rebuild_RepeatedAfterItFinished_IsAlreadyAppliedAndClearsTheMark()
    {
        Harness.Cloud.ActionPolls = 0;
        var server = Harness.Cloud.AddServer("web.example.test", "stopped");
        _ = await Harness.Provider.RebuildServerAsync(Rebuild(server), CancellationToken.None);

        var retry = await Harness.Provider.RebuildServerAsync(Rebuild(server), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.AlreadyApplied, retry.Outcome);
        Assert.Null(retry.Value!.GeneratedPassword);
        Assert.True(retry.Value!.SshKeyOnly);
        Assert.Single(server.Rebuilds);
        Assert.False(await Harness.IsMarkedAsync(server, UpCloudMark.Rebuilding));

        var next = await Harness.Provider.RebuildServerAsync(Rebuild(server), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, next.Outcome);
        Assert.Equal(2, server.Rebuilds.Count);
    }

    /// <summary>
    /// A mark whose disk is still attached is an earlier call that never took effect, so the rebuild is sent.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Rebuild_WithAMarkWhoseDiskIsStillAttached_IsSentAgain()
    {
        var server = Harness.Cloud.AddServer("web.example.test", "stopped");
        await Harness.MarkAsync(server, UpCloudMark.Rebuilding, FakeServer.FirstDisk.ToString("D"));

        var result = await Harness.Provider.RebuildServerAsync(Rebuild(server), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        Assert.Single(server.Rebuilds);
    }

    /// <summary>
    /// A mark whose disk is gone is a rebuild whose answer was lost: AlreadyApplied, with no stop and no rebuild.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Rebuild_WithAMarkWhoseDiskIsGone_IsAlreadyAppliedAndSendsNothing()
    {
        var server = Harness.Cloud.AddServer("web.example.test");
        await Harness.MarkAsync(server, UpCloudMark.Rebuilding, "03000000-0000-4000-8000-000000000001");

        var result = await Harness.Provider.RebuildServerAsync(Rebuild(server), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.AlreadyApplied, result.Outcome);
        Assert.Empty(server.Stops);
        Assert.Empty(server.Rebuilds);
        Assert.False(await Harness.IsMarkedAsync(server, UpCloudMark.Rebuilding));
    }

    /// <summary>
    /// A mark that holds no disk id is never guessed at: the rebuild is thrown and nothing is sent.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Rebuild_WithAnUnreadableMark_ThrowsAndSendsNothing()
    {
        var server = Harness.Cloud.AddServer("web.example.test", "stopped");
        await Harness.MarkAsync(server, UpCloudMark.Rebuilding);

        await Assert.ThrowsAsync<UpCloudApiException>(
            () => Harness.Provider.RebuildServerAsync(Rebuild(server), CancellationToken.None));

        Assert.Empty(server.Rebuilds);
    }

    /// <summary>
    /// Without a key, or with a malformed one, there would be no way into the server: refused with Other, nothing sent.
    /// </summary>
    /// <param name="key">The key of the request.</param>
    /// <returns>A task that completes when the test is done.</returns>
    [Theory]
    [InlineData(null)]
    [InlineData("not a key")]
    [InlineData("ssh-ed25519 AAAA\nssh-rsa AAAA")]
    public async Task Rebuild_WithoutAUsableKey_IsRefusedAndSendsNothing(string? key)
    {
        var server = Harness.Cloud.AddServer("web.example.test");

        var result = await Harness.Provider.RebuildServerAsync(Rebuild(server, sshKey: key), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Refused, result.Outcome);
        Assert.Equal(PanelRefusalReason.Other, result.Reason);
        AssertNothingChanged(server);
    }

    /// <summary>
    /// An image that is not an online public template is refused with ImageUnknown, nothing sent.
    /// </summary>
    /// <param name="image">The image id of the request.</param>
    /// <returns>A task that completes when the test is done.</returns>
    [Theory]
    [InlineData("debian-12")]
    [InlineData("01000000-0000-4000-8000-000099990100")]
    [InlineData("01000000-0000-4000-8000-000099990200")]
    public async Task Rebuild_WithAnUnknownImage_IsRefusedAndSendsNothing(string image)
    {
        var server = Harness.Cloud.AddServer("web.example.test");

        var result = await Harness.Provider.RebuildServerAsync(Rebuild(server, image), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Refused, result.Outcome);
        Assert.Equal(PanelRefusalReason.ImageUnknown, result.Reason);
        AssertNothingChanged(server);
    }

    /// <summary>
    /// A server with more than one disk is refused: the plugin cannot tell for sure which one to wipe.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Rebuild_AServerWithTwoDisks_IsRefusedAndSendsNothing()
    {
        var server = Harness.Cloud.AddServer("web.example.test");
        server.DiskIds.Add(new Guid("01d4fcd4-e446-433b-8a9c-551a12849530"));

        var result = await Harness.Provider.RebuildServerAsync(Rebuild(server), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Refused, result.Outcome);
        Assert.Equal(PanelRefusalReason.Other, result.Reason);
        AssertNothingChanged(server);
    }

    /// <summary>
    /// A server with no disk is refused as well.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Rebuild_AServerWithoutADisk_IsRefusedAndSendsNothing()
    {
        var server = Harness.Cloud.AddServer("web.example.test");
        server.DiskIds.Clear();

        var result = await Harness.Provider.RebuildServerAsync(Rebuild(server), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Refused, result.Outcome);
        Assert.Equal(PanelRefusalReason.Other, result.Reason);
        AssertNothingChanged(server);
    }

    /// <summary>
    /// A suspended server is refused with AccessDenied.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Rebuild_ASuspendedServer_IsRefused()
    {
        var server = Harness.Cloud.AddServer("web.example.test", "stopped");
        await Harness.MarkAsync(server, UpCloudMark.Suspended);

        var result = await Harness.Provider.RebuildServerAsync(Rebuild(server), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Refused, result.Outcome);
        Assert.Equal(PanelRefusalReason.AccessDenied, result.Reason);
        Assert.Empty(server.Rebuilds);
    }

    /// <summary>
    /// A server the account does not hold is NotFound.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Rebuild_AnUnknownServer_IsNotFound()
    {
        var context = new VirtualServerRebuildContext(
            ProviderHarness.Server(),
            ProviderHarness.OnUnknown().Service,
            FakeUpCloud.DebianTemplate,
            ProviderHarness.SamplePassword)
        {
            SshPublicKey = ProviderHarness.SshKey,
        };

        var result = await Harness.Provider.RebuildServerAsync(context, CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.NotFound, result.Outcome);
    }

    /// <summary>
    /// A clear refusal of the rebuild call is final, so the mark is cleared and the next request starts over.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Rebuild_RefusedByThePlatform_IsRefusedAndClearsTheMark()
    {
        var server = Harness.Cloud.AddServer("web.example.test", "stopped");
        Harness.Cloud.RebuildRefusal = (HttpStatusCode.Forbidden, "SERVER_FORBIDDEN");

        var result = await Harness.Provider.RebuildServerAsync(Rebuild(server), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Refused, result.Outcome);
        Assert.Equal(PanelRefusalReason.AccessDenied, result.Reason);
        Assert.False(await Harness.IsMarkedAsync(server, UpCloudMark.Rebuilding));
    }

    /// <summary>
    /// An answer that leaves the outcome unknown is thrown and keeps the mark, so a retry checks the disk before it
    /// sends anything.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Rebuild_WithAnUnknownOutcome_ThrowsAndKeepsTheMark()
    {
        var server = Harness.Cloud.AddServer("web.example.test", "stopped");
        Harness.Cloud.RebuildRefusal = (HttpStatusCode.Conflict, "CLONE_STORAGE_TOO_LARGE");

        await Assert.ThrowsAsync<UpCloudApiException>(
            () => Harness.Provider.RebuildServerAsync(Rebuild(server), CancellationToken.None));

        Assert.Equal(
            FakeServer.FirstDisk.ToString("D"),
            await Harness.MarkValueAsync(server, UpCloudMark.Rebuilding));
    }

    /// <summary>
    /// A stop that does not show within the wait is thrown before anything is wiped.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Rebuild_WhoseStopDoesNotShowInTime_ThrowsAndSendsNoRebuild()
    {
        var server = Harness.Cloud.AddServer("web.example.test");
        Harness.Cloud.StopHangs = true;

        await Assert.ThrowsAsync<UpCloudApiException>(
            () => Harness.Provider.RebuildServerAsync(Rebuild(server), CancellationToken.None));

        Assert.Empty(server.Rebuilds);
        Assert.False(await Harness.IsMarkedAsync(server, UpCloudMark.Rebuilding));
    }

    /// <summary>
    /// A server in maintenance without a mark is thrown: the plugin acts on a settled server only.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Rebuild_AServerInMaintenance_Throws()
    {
        var server = Harness.Cloud.AddServer("web.example.test", "maintenance");

        await Assert.ThrowsAsync<UpCloudApiException>(
            () => Harness.Provider.RebuildServerAsync(Rebuild(server), CancellationToken.None));

        Assert.Empty(server.Rebuilds);
    }

    /// <summary>
    /// A terminate clears the rebuilding mark with the others.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Terminate_ClearsTheRebuildingMark()
    {
        var server = Harness.Cloud.AddServer("web.example.test", "stopped");
        await Harness.MarkAsync(server, UpCloudMark.Rebuilding, FakeServer.FirstDisk.ToString("D"));

        _ = await Harness.Provider.TerminateServerAsync(
            new PanelTerminateContext(
                ProviderHarness.Server(),
                ProviderHarness.Service(ProviderHarness.Reference(server)),
                "cancelled"),
            CancellationToken.None);

        Assert.False(await Harness.IsMarkedAsync(server, UpCloudMark.Rebuilding));
    }

    /// <summary>
    /// Builds a rebuild of a server for the sample client.
    /// </summary>
    /// <param name="server">The server.</param>
    /// <param name="image">The template UUID.</param>
    /// <param name="sshKey">The SSH key, or <see langword="null"/> for none.</param>
    /// <returns>The context.</returns>
    private static VirtualServerRebuildContext Rebuild(
        FakeServer server,
        string image = FakeUpCloud.DebianTemplate,
        string? sshKey = ProviderHarness.SshKey)
    {
        return new VirtualServerRebuildContext(
            ProviderHarness.Server(),
            ProviderHarness.Service(ProviderHarness.Reference(server)),
            image,
            ProviderHarness.SamplePassword)
        {
            SshPublicKey = sshKey,
        };
    }

    /// <summary>
    /// Asserts that a refused rebuild stopped nothing, rebuilt nothing and left no mark.
    /// </summary>
    /// <param name="server">The server.</param>
    private void AssertNothingChanged(FakeServer server)
    {
        Assert.Empty(server.Stops);
        Assert.Empty(server.Rebuilds);
        Assert.DoesNotContain(Harness.Cloud.Requests, request => request.Path.EndsWith(RebuildSuffix, StringComparison.Ordinal));
    }
}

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
/// Power, terminate, root password reset, plan change and the reads of one server; rebuild is in UpCloudRebuildTests.
/// </summary>
public sealed class UpCloudLifecycleTests
{
    /// <summary>
    /// Gets the harness the test runs on.
    /// </summary>
    private ProviderHarness Harness { get; } = new();

    /// <summary>
    /// A stop is a soft stop with the timeout, and waits until the server shows stopped.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Stop_ARunningServer_SendsASoftStopAndWaits()
    {
        var server = Harness.Cloud.AddServer("web.example.test");

        var result = await Harness.Provider.StopServerAsync(ProviderHarness.On(server), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        var body = JsonNode.Parse(Harness.Cloud.Requests.Single(r => r.Path.EndsWith("/stop", StringComparison.Ordinal)).Body)!;
        Assert.Equal("soft", (string?)body["stop_server"]!["stop_type"]);
        Assert.Equal("60", (string?)body["stop_server"]!["timeout"]);
        Assert.True(Harness.Clock.Pauses >= 1);
    }

    /// <summary>
    /// A stop the platform accepted and did not carry out within the wait is Pending, so the host repeats it.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Stop_ThatDoesNotShowInTime_IsPending()
    {
        var server = Harness.Cloud.AddServer("web.example.test");
        Harness.Cloud.StopHangs = true;

        var result = await Harness.Provider.StopServerAsync(ProviderHarness.On(server), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Pending, result.Outcome);
        Assert.True(Harness.Clock.Elapsed >= TimeSpan.FromSeconds(90));
    }

    /// <summary>
    /// A restart of a running server is sent with a soft stop that cuts the power when it runs out.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Reboot_ARunningServer_RestartsIt()
    {
        var server = Harness.Cloud.AddServer("web.example.test");

        var result = await Harness.Provider.RebootServerAsync(ProviderHarness.On(server), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        var body = JsonNode.Parse(Harness.Cloud.Requests.Single(r => r.Path.EndsWith("/restart", StringComparison.Ordinal)).Body)!;
        Assert.Equal("destroy", (string?)body["restart_server"]!["timeout_action"]);
    }

    /// <summary>
    /// A restart of a stopped server is refused: it is started, not restarted.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Reboot_AStoppedServer_IsRefused()
    {
        var server = Harness.Cloud.AddServer("web.example.test", "stopped");

        var result = await Harness.Provider.RebootServerAsync(ProviderHarness.On(server), CancellationToken.None);

        Assert.Equal(PanelRefusalReason.Other, result.Reason);
        Assert.Equal(0, Harness.Cloud.Count(HttpMethod.Post, $"server/{server.Id}/restart"));
    }

    /// <summary>
    /// Any power action on a server in maintenance is thrown, so the host retries when the platform has finished.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Start_AServerInMaintenance_Throws()
    {
        var server = Harness.Cloud.AddServer("web.example.test", "maintenance");

        var exception = await Assert.ThrowsAsync<UpCloudApiException>(
            () => Harness.Provider.StartServerAsync(ProviderHarness.On(server), CancellationToken.None));

        Assert.Equal(UpCloudApiFailureKind.Unsettled, exception.Kind);
    }

    /// <summary>
    /// A terminate of a running server cuts its power, then deletes it with its storages and backups.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Terminate_ARunningServer_StopsHardThenDeletesWithStorages()
    {
        var server = Harness.Cloud.AddServer("web.example.test");

        var result = await Harness.Provider.TerminateServerAsync(Terminate(server), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        Assert.Equal(new[] { "hard" }, server.Stops);
        var delete = Harness.Cloud.Requests.Single(r => r.Method == HttpMethod.Delete);
        Assert.Equal("1", delete.Query["storages"]);
        Assert.Equal("delete", delete.Query["backups"]);
        Assert.Empty(Harness.Cloud.Servers);
    }

    /// <summary>
    /// A terminate of a server the platform does not hold is AlreadyApplied and deletes nothing.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Terminate_AMissingServer_IsAlreadyApplied()
    {
        var context = new PanelTerminateContext(ProviderHarness.Server(), ProviderHarness.OnUnknown().Service, "cancelled");

        var result = await Harness.Provider.TerminateServerAsync(context, CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.AlreadyApplied, result.Outcome);
        Assert.Equal(0, Harness.Cloud.Count(HttpMethod.Delete, "server/00798b85-efdc-41ca-8021-999999999999"));
    }

    /// <summary>
    /// A 404 that is not the platform's own (no error code) is not taken for a missing server, so nothing is wrongly
    /// marked as deleted.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Terminate_WhenAProxyAnswers404_Throws()
    {
        var server = Harness.Cloud.AddServer("web.example.test");
        Harness.Cloud.Override = _ => new HttpResponseMessage(HttpStatusCode.NotFound)
        {
            Content = new StringContent("<html>Not Found</html>"),
        };

        await Assert.ThrowsAsync<UpCloudApiException>(
            () => Harness.Provider.TerminateServerAsync(Terminate(server), CancellationToken.None));

        Assert.Single(Harness.Cloud.Servers);
    }

    /// <summary>
    /// A root password reset of a known server is NotSupported: UpCloud API 1.3 has no call for it.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task ResetRootPassword_AKnownServer_IsNotSupported()
    {
        var server = Harness.Cloud.AddServer("web.example.test");
        var context = new PanelChangePasswordContext(
            ProviderHarness.Server(),
            ProviderHarness.Service(ProviderHarness.Reference(server)),
            ProviderHarness.SamplePassword);

        var result = await Harness.Provider.ResetRootPasswordAsync(context, CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.NotSupported, result.Outcome);
    }

    /// <summary>
    /// A smaller plan for a running server is refused, because UpCloud lowers cores and memory of a stopped server only.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task ChangePlan_ToASmallerPlanWhileRunning_IsRefused()
    {
        var server = Harness.Cloud.AddServer("web.example.test");
        var context = new PanelChangePackageContext(
            ProviderHarness.Server(),
            ProviderHarness.Service(ProviderHarness.Reference(server)),
            new PanelPackage("1xCPU-1GB"));

        var result = await Harness.Provider.ChangePlanAsync(context, CancellationToken.None);

        Assert.Equal(PanelRefusalReason.Other, result.Reason);
        Assert.Equal(0, Harness.Cloud.Count(HttpMethod.Put, $"server/{server.Id}"));
    }

    /// <summary>
    /// The usage reports the state, the memory and the disk in bytes, and no figure the platform does not have.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Usage_OfAKnownServer_ReportsStateMemoryAndDisk()
    {
        var server = Harness.Cloud.AddServer("web.example.test");

        var result = await Harness.Provider.GetServerUsageAsync(ProviderHarness.On(server), CancellationToken.None);

        var usage = Assert.IsType<VirtualServerUsage>(result.Value);
        Assert.Equal(VirtualServerPowerState.Running, usage.State);
        Assert.Equal(2048L * 1024 * 1024, usage.MemoryLimitBytes);
        Assert.Equal(50L * 1024 * 1024 * 1024, usage.DiskLimitBytes);
        Assert.Null(usage.CpuPercent);
        Assert.Null(usage.BandwidthUsedBytes);
        Assert.Equal(ProviderHarness.Now, usage.ReadAt);
    }

    /// <summary>
    /// Builds the terminate of a server.
    /// </summary>
    /// <param name="server">The server.</param>
    /// <returns>The context.</returns>
    private static PanelTerminateContext Terminate(FakeServer server)
    {
        return new PanelTerminateContext(
            ProviderHarness.Server(),
            ProviderHarness.Service(ProviderHarness.Reference(server)),
            "cancelled");
    }
}

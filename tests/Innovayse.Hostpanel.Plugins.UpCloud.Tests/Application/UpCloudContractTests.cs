using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Provisioning;
using Hostpanel.Sdk.Plugins.VirtualServers;
using Innovayse.Hostpanel.Plugins.UpCloud.Domain.Enums;
using Innovayse.Hostpanel.Plugins.UpCloud.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.UpCloud.Tests.Application;

/// <summary>
/// The promises of <see cref="IVirtualServerPlugin"/> that the compiler cannot see, checked with the SDK's own
/// <see cref="VirtualServerContract"/> against the fake UpCloud.
/// </summary>
public sealed class UpCloudContractTests
{
    /// <summary>
    /// Gets the harness the test runs on.
    /// </summary>
    private ProviderHarness Harness { get; } = new();

    /// <summary>
    /// A repeated create creates one server and answers the same reference every time.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Create_Repeated_CreatesOnceAndKeepsTheReference()
    {
        var first = await VirtualServerContract.AssertCreateIsIdempotentAsync(
            Harness.Provider,
            ProviderHarness.Create(),
            3,
            CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, first.Outcome);
        Assert.Equal(1, Harness.Cloud.Count(HttpMethod.Post, "server"));
        Assert.Single(Harness.Cloud.Servers);
        Assert.Equal(ProviderHarness.Reference(Harness.Cloud.Find("web-0142.example.test")!), first.Value!.ProvisioningRef);
    }

    /// <summary>
    /// A create whose generated password was lost is answered AlreadyApplied with PasswordUnknown and no password.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Create_ForAServerWhosePasswordWasLost_ReportsPasswordUnknown()
    {
        Harness.Cloud.AddServer("web-0142.example.test", serviceId: 42);

        var instance = await VirtualServerContract.AssertLostPasswordIsReportedAsync(
            Harness.Provider,
            ProviderHarness.Create(),
            CancellationToken.None);

        Assert.Null(instance.GeneratedPassword);
        Assert.Equal(0, Harness.Cloud.Count(HttpMethod.Post, "server"));
    }

    /// <summary>
    /// A repeated start starts once.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Start_Repeated_StartsOnce()
    {
        var server = Harness.Cloud.AddServer("web-0142.example.test", "stopped");

        var first = await VirtualServerContract.AssertStartIsIdempotentAsync(
            Harness.Provider,
            ProviderHarness.On(server),
            3,
            CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, first.Outcome);
        Assert.Equal(1, Harness.Cloud.Count(HttpMethod.Post, $"server/{server.Id}/start"));
    }

    /// <summary>
    /// A repeated stop stops once.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Stop_Repeated_StopsOnce()
    {
        var server = Harness.Cloud.AddServer("web-0142.example.test");

        var first = await VirtualServerContract.AssertStopIsIdempotentAsync(
            Harness.Provider,
            ProviderHarness.On(server),
            3,
            CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, first.Outcome);
        Assert.Equal(1, Harness.Cloud.Count(HttpMethod.Post, $"server/{server.Id}/stop"));
    }

    /// <summary>
    /// A repeated suspend marks and stops once.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Suspend_Repeated_SuspendsOnce()
    {
        var server = Harness.Cloud.AddServer("web-0142.example.test");

        var first = await VirtualServerContract.AssertSuspendIsIdempotentAsync(
            Harness.Provider,
            new PanelSuspendContext(ProviderHarness.Server(), ProviderHarness.Service(ProviderHarness.Reference(server)), "overdue"),
            3,
            CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, first.Outcome);
        Assert.True(await Harness.IsMarkedAsync(server, UpCloudMark.Suspended));
        Assert.Equal(1, Harness.Cloud.Count(HttpMethod.Post, $"server/{server.Id}/stop"));
    }

    /// <summary>
    /// A repeated unsuspend lifts the suspension once.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Unsuspend_Repeated_UnsuspendsOnce()
    {
        var server = Harness.Cloud.AddServer("web-0142.example.test", "stopped");
        await Harness.MarkAsync(server, UpCloudMark.Suspended);

        var first = await VirtualServerContract.AssertUnsuspendIsIdempotentAsync(
            Harness.Provider,
            ProviderHarness.On(server),
            3,
            CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, first.Outcome);
        Assert.False(await Harness.IsMarkedAsync(server, UpCloudMark.Suspended));
    }

    /// <summary>
    /// A repeated terminate deletes once and then answers that the server is already gone.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Terminate_Repeated_DeletesOnce()
    {
        var server = Harness.Cloud.AddServer("web-0142.example.test");

        var first = await VirtualServerContract.AssertTerminateIsIdempotentAsync(
            Harness.Provider,
            new PanelTerminateContext(ProviderHarness.Server(), ProviderHarness.Service(ProviderHarness.Reference(server)), "cancelled"),
            3,
            CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, first.Outcome);
        Assert.Empty(Harness.Cloud.Servers);
        Assert.Equal(1, Harness.Cloud.Count(HttpMethod.Delete, $"server/{server.Id}"));
    }

    /// <summary>
    /// A repeated plan change moves the server once.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task ChangePlan_Repeated_MovesOnce()
    {
        var server = Harness.Cloud.AddServer("web-0142.example.test");

        var first = await VirtualServerContract.AssertChangePlanIsIdempotentAsync(
            Harness.Provider,
            new PanelChangePackageContext(
                ProviderHarness.Server(),
                ProviderHarness.Service(ProviderHarness.Reference(server)),
                new PanelPackage("2xCPU-4GB")),
            3,
            CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, first.Outcome);
        Assert.Equal("2xCPU-4GB", server.Plan);
        Assert.Equal(1, Harness.Cloud.Count(HttpMethod.Put, $"server/{server.Id}"));
    }

    /// <summary>
    /// Every operation answers NotFound for a server the platform does not hold, and the terminate answers
    /// AlreadyApplied.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task UnknownServer_IsNotFound()
    {
        await VirtualServerContract.AssertUnknownServerIsNotFoundAsync(
            Harness.Provider,
            ProviderHarness.OnUnknown(),
            new PanelPackage("2xCPU-4GB"),
            FakeUpCloud.DebianTemplate,
            CancellationToken.None);

        Assert.Equal(0, Harness.Cloud.Count(HttpMethod.Post, "server"));
        Assert.Empty(Harness.Cloud.Servers);
    }

    /// <summary>
    /// The plan and image lists are well formed: no entry without an id or a name, none twice.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Catalogue_IsWellFormed()
    {
        await VirtualServerContract.AssertCatalogIsWellFormedAsync(
            Harness.Provider,
            new VirtualServerCatalogContext(ProviderHarness.Server()),
            CancellationToken.None);
    }

    /// <summary>
    /// A suspended server is not started.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Start_SuspendedServer_IsRefusedWithAccessDenied()
    {
        var server = Harness.Cloud.AddServer("web-0142.example.test", "stopped");
        await Harness.MarkAsync(server, UpCloudMark.Suspended);

        await VirtualServerContract.AssertSuspendedServerIsNotStartedAsync(
            Harness.Provider,
            ProviderHarness.On(server),
            CancellationToken.None);

        Assert.Equal("stopped", server.State);
        Assert.Equal(0, Harness.Cloud.Count(HttpMethod.Post, $"server/{server.Id}/start"));
    }

    /// <summary>
    /// The usage answers a value, and the console answers a VNC endpoint.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Reads_OfAKnownServer_AnswerValuesOrNotSupported()
    {
        var server = Harness.Cloud.AddServer("web-0142.example.test");

        await VirtualServerContract.AssertReadsAnswerValuesAsync(
            Harness.Provider,
            ProviderHarness.On(server),
            CancellationToken.None);
    }

    /// <summary>
    /// The listing, followed page by page, returns every server exactly once.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task ListServers_FollowedToTheEnd_ReturnsEveryServerOnce()
    {
        const int total = 230;
        for (var index = 0; index < total; index++)
        {
            Harness.Cloud.AddServer($"srv-{index}.example.test");
        }

        var all = await VirtualServerContract.AssertListServersIsCompleteAsync(
            Harness.Provider,
            ProviderHarness.Server(),
            5,
            CancellationToken.None);

        Assert.Equal(total, all.Count);
    }

    /// <summary>
    /// The connection test answers an outcome instead of throwing, whatever the platform does.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task TestConnection_AnswersInsteadOfThrowing()
    {
        var connected = await VirtualServerContract.AssertTestConnectionAnswersAsync(
            Harness.Provider,
            new PanelTestConnectionContext(ProviderHarness.Server()),
            CancellationToken.None);
        var refused = await VirtualServerContract.AssertTestConnectionAnswersAsync(
            Harness.Provider,
            new PanelTestConnectionContext(ProviderHarness.Server("wrong-token")),
            CancellationToken.None);
        Harness.Cloud.Unreachable = true;
        var unreachable = await VirtualServerContract.AssertTestConnectionAnswersAsync(
            Harness.Provider,
            new PanelTestConnectionContext(ProviderHarness.Server()),
            CancellationToken.None);

        Assert.Equal(PanelConnectionOutcome.Connected, connected.Outcome);
        Assert.Equal(PanelConnectionOutcome.AuthenticationFailed, refused.Outcome);
        Assert.Equal(PanelConnectionOutcome.Unreachable, unreachable.Outcome);
    }
}

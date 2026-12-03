using Hostpanel.Sdk.Plugins.Provisioning;
using Hostpanel.Sdk.Plugins.Store;
using Hostpanel.Sdk.Plugins.VirtualServers;
using Innovayse.Hostpanel.Plugins.UpCloud.Application;
using Innovayse.Hostpanel.Plugins.UpCloud.Domain;
using Innovayse.Hostpanel.Plugins.UpCloud.Domain.Enums;
using Microsoft.Extensions.Configuration;

namespace Innovayse.Hostpanel.Plugins.UpCloud.Tests.Support;

/// <summary>
/// The provider wired the way the host wires it, with the real classes and only the outside faked: a fake UpCloud
/// behind a fake transport, a recording logger and a clock whose pauses take no time. It is the one place a provider is
/// built in the tests, and it also builds the contexts the tests send. The host name is the real one of the API, as the
/// plugin sends nothing anywhere else; the fake platform answers in its place.
/// </summary>
internal sealed class ProviderHarness
{
    /// <summary>
    /// The root password every sample create asks for; synthetic. UpCloud cannot set it and the plugin never sends it.
    /// </summary>
    public const string SamplePassword = "Sample-pass-9154";

    /// <summary>
    /// The host name of the saved server: the API's own, which the fake platform answers.
    /// </summary>
    public const string Host = "api.upcloud.com";

    /// <summary>
    /// The zone the plugin settings name.
    /// </summary>
    public const string Zone = "de-fra1";

    /// <summary>
    /// A synthetic SSH public key.
    /// </summary>
    public const string SshKey = "ssh-ed25519 AAAAC3NzaC1lZDI1NTE5AAAAISAMPLEKEYSAMPLEKEYSAMPLEKEY owner@example.test";

    /// <summary>
    /// The moment the clock starts at.
    /// </summary>
    public static readonly DateTimeOffset Now = new(2026, 12, 2, 9, 30, 0, TimeSpan.Zero);

    /// <summary>
    /// Initializes the harness with an empty account and the zone set.
    /// </summary>
    public ProviderHarness()
        : this(Zone)
    {
    }

    /// <summary>
    /// Initializes the harness with an empty account.
    /// </summary>
    /// <param name="zone">The value of the zone setting, or <see langword="null"/> to leave the setting out.</param>
    public ProviderHarness(string? zone)
    {
        Cloud = new FakeUpCloud();
        Transport = new FakePanelTransport(Cloud);
        Log = new RecordingLogger<UpCloudProvisioningProvider>();
        Clock = new SteppingClock(Now);
        Store = new InMemoryPluginStore();
        var settings = new Dictionary<string, string?>();
        if (zone is not null)
        {
            settings["integration:upcloud:zone"] = zone;
        }

        Provider = new UpCloudProvisioningProvider(
            new ConfigurationBuilder().AddInMemoryCollection(settings).Build(),
            Log,
            Transport,
            Store,
            Clock);
    }

    /// <summary>
    /// Gets the fake UpCloud.
    /// </summary>
    public FakeUpCloud Cloud { get; }

    /// <summary>
    /// Gets the fake transport.
    /// </summary>
    public FakePanelTransport Transport { get; }

    /// <summary>
    /// Gets the logger the provider writes to.
    /// </summary>
    public RecordingLogger<UpCloudProvisioningProvider> Log { get; }

    /// <summary>
    /// Gets the plugin store the provider keeps its marks in.
    /// </summary>
    public InMemoryPluginStore Store { get; }

    /// <summary>
    /// Gets the clock, which counts the pauses and shows how long the plugin waited.
    /// </summary>
    public SteppingClock Clock { get; }

    /// <summary>
    /// Gets the provider under test.
    /// </summary>
    public UpCloudProvisioningProvider Provider { get; }

    /// <summary>
    /// Builds the saved server of the fake with the API token, reached over HTTPS on the default port.
    /// </summary>
    /// <param name="token">The token to use; the fake accepts <see cref="FakeUpCloud.Token"/>.</param>
    /// <param name="useSsl">The server's SSL setting.</param>
    /// <returns>The server.</returns>
    public static PanelServerConnection Server(string? token = FakeUpCloud.Token, bool useSsl = true)
    {
        return new PanelServerConnection(7, "cloud-one", Host, null, null, useSsl, null, null, token);
    }

    /// <summary>
    /// Builds the saved server of the fake with a sub account user name and password.
    /// </summary>
    /// <param name="username">The user name.</param>
    /// <param name="password">The password.</param>
    /// <returns>The server.</returns>
    public static PanelServerConnection SubAccount(
        string username = FakeUpCloud.Username,
        string password = FakeUpCloud.Password)
    {
        return new PanelServerConnection(7, "cloud-one", Host, null, null, true, username, null, null, null, password);
    }

    /// <summary>
    /// Builds the service of a reference.
    /// </summary>
    /// <param name="reference">The server's reference, or <see langword="null"/> for a create.</param>
    /// <returns>The service.</returns>
    public static PanelService Service(string? reference)
    {
        return new PanelService(42, reference);
    }

    /// <summary>
    /// Builds the context of an operation on one server.
    /// </summary>
    /// <param name="server">The server the context is for.</param>
    /// <returns>The context.</returns>
    public static PanelAccountContext On(FakeServer server)
    {
        return new PanelAccountContext(Server(), Service(Reference(server)));
    }

    /// <summary>
    /// Builds the context of an operation on a reference the platform does not hold.
    /// </summary>
    /// <returns>The context.</returns>
    public static PanelAccountContext OnUnknown()
    {
        return new PanelAccountContext(Server(), Service("00798b85-efdc-41ca-8021-999999999999"));
    }

    /// <summary>
    /// Writes the reference of a server as the host keeps it.
    /// </summary>
    /// <param name="server">The server.</param>
    /// <returns>The reference.</returns>
    public static string Reference(FakeServer server)
    {
        return server.Id.ToString("D");
    }

    /// <summary>
    /// Builds a create for the sample client.
    /// </summary>
    /// <param name="name">The server name the host chose.</param>
    /// <param name="plan">The plan name.</param>
    /// <param name="image">The template UUID.</param>
    /// <param name="sshKey">An SSH public key, or <see langword="null"/> for none.</param>
    /// <param name="options">The product options, or <see langword="null"/> for none.</param>
    /// <param name="locationId">The location the host chose, or <see langword="null"/> for none.</param>
    /// <returns>The context.</returns>
    public static VirtualServerCreateContext Create(
        string name = "web-0142.example.test",
        string plan = "1xCPU-2GB",
        string image = FakeUpCloud.DebianTemplate,
        string? sshKey = null,
        IReadOnlyDictionary<string, string>? options = null,
        string? locationId = null)
    {
        return new VirtualServerCreateContext(
            Server(),
            Service(null),
            new PanelClientRef("client-1", "owner@example.test", "Sample Client"),
            new PanelPackage(plan),
            image,
            name,
            SamplePassword,
            sshKey)
        {
            ProductOptions = options,
            LocationId = locationId,
        };
    }

    /// <summary>
    /// Tells whether the provider has a mark set on a server, by reading the store the way the provider does.
    /// </summary>
    /// <param name="server">The server.</param>
    /// <param name="mark">The mark.</param>
    /// <returns><see langword="true"/> when the mark is set.</returns>
    public async Task<bool> IsMarkedAsync(FakeServer server, UpCloudMark mark)
    {
        return await Store.GetAsync(UpCloudMarkKeys.For(server.Id, mark), CancellationToken.None) is not null;
    }

    /// <summary>
    /// Reads the value of a mark on a server, the way the provider does.
    /// </summary>
    /// <param name="server">The server.</param>
    /// <param name="mark">The mark.</param>
    /// <returns>The value, or <see langword="null"/> when the mark is not set.</returns>
    public Task<string?> MarkValueAsync(FakeServer server, UpCloudMark mark)
    {
        return Store.GetAsync(UpCloudMarkKeys.For(server.Id, mark), CancellationToken.None);
    }

    /// <summary>
    /// Sets a mark on a server with a value, as if the provider had written it earlier.
    /// </summary>
    /// <param name="server">The server.</param>
    /// <param name="mark">The mark.</param>
    /// <param name="value">The value.</param>
    /// <returns>A task that completes when the mark is in the store.</returns>
    public Task MarkAsync(FakeServer server, UpCloudMark mark, string value)
    {
        return Store.SetAsync(UpCloudMarkKeys.For(server.Id, mark), value, CancellationToken.None);
    }

    /// <summary>
    /// Sets a mark on a server, as if the provider had set it earlier.
    /// </summary>
    /// <param name="server">The server.</param>
    /// <param name="mark">The mark.</param>
    /// <returns>A task that completes when the mark is in the store.</returns>
    public Task MarkAsync(FakeServer server, UpCloudMark mark)
    {
        return Store.SetAsync(UpCloudMarkKeys.For(server.Id, mark), UpCloudMarkKeys.SetValue, CancellationToken.None);
    }
}

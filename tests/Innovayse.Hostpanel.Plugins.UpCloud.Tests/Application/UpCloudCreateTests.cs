using System.Net;
using System.Text.Json.Nodes;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.VirtualServers;
using Innovayse.Hostpanel.Plugins.UpCloud.Domain.Exceptions;
using Innovayse.Hostpanel.Plugins.UpCloud.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.UpCloud.Tests.Application;

/// <summary>
/// The create: what is sent, what comes back, the refusals, and that a retry never pays for a second server.
/// </summary>
public sealed class UpCloudCreateTests
{
    /// <summary>
    /// Gets the harness the test runs on.
    /// </summary>
    private ProviderHarness Harness { get; } = new();

    /// <summary>
    /// A create clones the template to the plan's disk in the zone of the settings, labels the server with the service,
    /// asks for no password delivery, and answers the address and the password the platform generated.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Create_FromAPlanAndATemplate_AnswersTheAddressAndThePassword()
    {
        var result = await Harness.Provider.CreateServerAsync(ProviderHarness.Create(), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        var instance = Assert.IsType<VirtualServerInstance>(result.Value);
        Assert.Equal(FakeUpCloud.GeneratedPassword, instance.GeneratedPassword);
        Assert.Equal("192.0.2.2", instance.IpAddress);
        Assert.Equal("2001:db8::10", instance.Ipv6Address);
        var sent = JsonNode.Parse(Harness.Cloud.Requests.Single(request => request.Method == HttpMethod.Post).Body)!["server"]!;
        Assert.Equal("de-fra1", (string?)sent["zone"]);
        Assert.Equal("1xCPU-2GB", (string?)sent["plan"]);
        Assert.Equal("none", (string?)sent["password_delivery"]);
        Assert.Equal("hostpanel_service", (string?)sent["labels"]!["label"]![0]!["key"]);
        Assert.Equal("42", (string?)sent["labels"]!["label"]![0]!["value"]);
        var disk = sent["storage_devices"]!["storage_device"]![0]!;
        Assert.Equal("clone", (string?)disk["action"]);
        Assert.Equal(FakeUpCloud.DebianTemplate, (string?)disk["storage"]);
        Assert.Equal(50, (long?)disk["size"]);
        Assert.Equal("maxiops", (string?)disk["tier"]);
        Assert.DoesNotContain(ProviderHarness.SamplePassword, Harness.Cloud.Requests.Select(request => request.Body));
    }

    /// <summary>
    /// The zone of a product option replaces the zone of the settings.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Create_WithAZoneOption_UsesTheZoneOfTheProduct()
    {
        var options = new Dictionary<string, string> { ["zone"] = "fi-hel1" };

        var result = await Harness.Provider.CreateServerAsync(ProviderHarness.Create(options: options), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        Assert.Equal("fi-hel1", Harness.Cloud.Find("web-0142.example.test")!.Zone);
    }

    /// <summary>
    /// A retry after an answer that was lost finds the server by its label and creates nothing.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Create_RetriedAfterALostAnswer_DoesNotCreateTwice()
    {
        // The platform carries out the first create; its answer is what the host never receives.
        _ = await Harness.Provider.CreateServerAsync(ProviderHarness.Create(), CancellationToken.None);

        var retry = await Harness.Provider.CreateServerAsync(ProviderHarness.Create(), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.AlreadyApplied, retry.Outcome);
        Assert.True(retry.Value!.PasswordUnknown);
        Assert.Null(retry.Value.GeneratedPassword);
        Assert.Equal(1, Harness.Cloud.Count(HttpMethod.Post, "server"));
        Assert.Single(Harness.Cloud.Servers);
    }

    /// <summary>
    /// A retry whose platform does not apply the label filter still only takes a server that carries the label of the
    /// same service.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Create_WhenTheFilterIsIgnored_OnlyTakesTheServerOfTheService()
    {
        Harness.Cloud.IgnoreLabelFilter = true;
        Harness.Cloud.AddServer("other.example.test", serviceId: 7);

        var result = await Harness.Provider.CreateServerAsync(ProviderHarness.Create(), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        Assert.Equal(2, Harness.Cloud.Servers.Count);
    }

    /// <summary>
    /// A create the platform refuses at an account limit or for a lack of credit answers LimitReached.
    /// </summary>
    /// <param name="status">The HTTP status of the refusal.</param>
    /// <param name="code">The error code of the refusal.</param>
    /// <returns>A task that completes when the test is done.</returns>
    [Theory]
    [InlineData(HttpStatusCode.Forbidden, "SERVER_CORE_LIMIT_REACHED")]
    [InlineData(HttpStatusCode.Forbidden, "MAXIOPS_STORAGE_LIMIT_REACHED")]
    [InlineData(HttpStatusCode.PaymentRequired, "INSUFFICIENT_CREDITS")]
    public async Task Create_AtAQuotaOrWithoutCredit_IsRefusedWithLimitReached(HttpStatusCode status, string code)
    {
        Harness.Cloud.CreateRefusal = (status, code);

        var result = await Harness.Provider.CreateServerAsync(ProviderHarness.Create(), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Refused, result.Outcome);
        Assert.Equal(PanelRefusalReason.LimitReached, result.Reason);
        Assert.Empty(Harness.Cloud.Servers);
    }

    /// <summary>
    /// A plan, a template or a zone the platform does not list is refused before a server is created.
    /// </summary>
    /// <param name="plan">The plan name.</param>
    /// <param name="image">The template UUID.</param>
    /// <param name="zone">The zone option.</param>
    /// <param name="reason">The reason expected.</param>
    /// <returns>A task that completes when the test is done.</returns>
    [Theory]
    [InlineData("9xCPU-99GB", FakeUpCloud.DebianTemplate, "de-fra1", PanelRefusalReason.PackageUnknown)]
    [InlineData("GPU-8xCPU-64GB-1xL40S", FakeUpCloud.DebianTemplate, "de-fra1", PanelRefusalReason.PackageUnknown)]
    [InlineData("1xCPU-2GB", "01000000-0000-4000-8000-000099990100", "de-fra1", PanelRefusalReason.ImageUnknown)]
    [InlineData("1xCPU-2GB", "not-a-uuid", "de-fra1", PanelRefusalReason.ImageUnknown)]
    [InlineData("1xCPU-2GB", FakeUpCloud.DebianTemplate, "xx-none1", PanelRefusalReason.Other)]
    public async Task Create_WithAnUnknownCatalogueEntry_IsRefusedAndCreatesNothing(
        string plan,
        string image,
        string zone,
        PanelRefusalReason reason)
    {
        var context = ProviderHarness.Create(
            plan: plan,
            image: image,
            options: new Dictionary<string, string> { ["zone"] = zone });

        var result = await Harness.Provider.CreateServerAsync(context, CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Refused, result.Outcome);
        Assert.Equal(reason, result.Reason);
        Assert.Equal(0, Harness.Cloud.Count(HttpMethod.Post, "server"));
    }

    /// <summary>
    /// A name that is not a host name is refused before anything is sent.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Create_WithANameThatIsNoHostName_IsRefusedWithNameInvalid()
    {
        var result = await Harness.Provider.CreateServerAsync(ProviderHarness.Create(name: "Web Server"), CancellationToken.None);

        Assert.Equal(PanelRefusalReason.NameInvalid, result.Reason);
        Assert.Empty(Harness.Cloud.Requests);
    }

    /// <summary>
    /// A cloud-init template is created with the SSH key and the metadata service, and asks for no password.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Create_FromACloudInitTemplateWithAKey_SendsTheKeyAndNoPassword()
    {
        var context = ProviderHarness.Create(image: FakeUpCloud.UbuntuTemplate, sshKey: ProviderHarness.SshKey);

        var result = await Harness.Provider.CreateServerAsync(context, CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        Assert.Null(result.Value!.GeneratedPassword);
        var sent = JsonNode.Parse(Harness.Cloud.Requests.Single(request => request.Method == HttpMethod.Post).Body)!["server"]!;
        Assert.Equal("yes", (string?)sent["metadata"]);
        Assert.Equal("no", (string?)sent["login_user"]!["create_password"]);
        Assert.Equal(ProviderHarness.SshKey, (string?)sent["login_user"]!["ssh_keys"]!["ssh_key"]![0]);
    }

    /// <summary>
    /// A cloud-init template without an SSH key is refused, because the server could not be reached.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Create_FromACloudInitTemplateWithoutAKey_IsRefused()
    {
        var result = await Harness.Provider.CreateServerAsync(
            ProviderHarness.Create(image: FakeUpCloud.UbuntuTemplate),
            CancellationToken.None);

        Assert.Equal(PanelRefusalReason.Other, result.Reason);
        Assert.Equal(0, Harness.Cloud.Count(HttpMethod.Post, "server"));
    }

    /// <summary>
    /// A create the platform answers with a server error is thrown, so the service stays pending and is retried, and the
    /// retry finds nothing to duplicate.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Create_WhenThePlatformFails_ThrowsAndNeverReportsActive()
    {
        Harness.Cloud.Override = request => request.Method == HttpMethod.Post
            ? FakeUpCloud.Error(HttpStatusCode.InternalServerError, "INTERNAL_ERROR")
            : null;

        var exception = await Assert.ThrowsAsync<UpCloudApiException>(
            () => Harness.Provider.CreateServerAsync(ProviderHarness.Create(), CancellationToken.None));

        Assert.Empty(Harness.Cloud.Servers);
        Assert.DoesNotContain("Synthetic", exception.Message, StringComparison.Ordinal);
    }

    /// <summary>
    /// Neither the token nor the generated password reaches a log line.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Create_NeverLogsASecret()
    {
        await Harness.Provider.CreateServerAsync(ProviderHarness.Create(), CancellationToken.None);

        Assert.All(Harness.Log.Lines, line =>
        {
            Assert.DoesNotContain(FakeUpCloud.Token, line, StringComparison.Ordinal);
            Assert.DoesNotContain(FakeUpCloud.GeneratedPassword, line, StringComparison.Ordinal);
        });
    }

    /// <summary>
    /// A create with an SSH key on a template that is not cloud-init asks the platform for no root password, answers
    /// SshKeyOnly with no password, and never passes on a password the platform might still return.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Create_WithAKey_AsksForNoPasswordAndAnswersSshKeyOnly()
    {
        var instance = await VirtualServerContract.AssertSshKeyOnlyIsReportedAsync(
            Harness.Provider,
            ProviderHarness.Create(sshKey: ProviderHarness.SshKey),
            CancellationToken.None);

        Assert.Null(instance.GeneratedPassword);
        var sent = JsonNode.Parse(Harness.Cloud.Requests.Single(request => request.Method == HttpMethod.Post).Body)!["server"]!;
        Assert.Equal("no", (string?)sent["login_user"]!["create_password"]);
        Assert.Equal("none", (string?)sent["password_delivery"]);
        Assert.DoesNotContain(ProviderHarness.SamplePassword, Harness.Cloud.Requests.Select(request => request.Body));
    }

    /// <summary>
    /// A retry of a create with a key finds the server and answers SshKeyOnly, not a lost password.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Create_WithAKeyRetried_AnswersSshKeyOnlyAndCreatesNothing()
    {
        _ = await Harness.Provider.CreateServerAsync(ProviderHarness.Create(sshKey: ProviderHarness.SshKey), CancellationToken.None);

        var retry = await Harness.Provider.CreateServerAsync(
            ProviderHarness.Create(sshKey: ProviderHarness.SshKey),
            CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.AlreadyApplied, retry.Outcome);
        Assert.True(retry.Value!.SshKeyOnly);
        Assert.False(retry.Value.PasswordUnknown);
        Assert.Null(retry.Value.GeneratedPassword);
        Assert.Equal(1, Harness.Cloud.Count(HttpMethod.Post, "server"));
    }

    /// <summary>
    /// A create whose answer is lost after the platform carried it out is thrown, and the retry finds the server by the
    /// label the first call carried and creates no second one.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Create_WhoseAnswerIsLost_IsFoundByItsLabelOnRetry()
    {
        Harness.Cloud.LoseCreateAnswer = true;
        _ = await Assert.ThrowsAsync<UpCloudApiException>(
            () => Harness.Provider.CreateServerAsync(ProviderHarness.Create(sshKey: ProviderHarness.SshKey), CancellationToken.None));
        Harness.Cloud.LoseCreateAnswer = false;

        var retry = await Harness.Provider.CreateServerAsync(
            ProviderHarness.Create(sshKey: ProviderHarness.SshKey),
            CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.AlreadyApplied, retry.Outcome);
        Assert.Equal(1, Harness.Cloud.Count(HttpMethod.Post, "server"));
        Assert.Single(Harness.Cloud.Servers);
        var first = JsonNode.Parse(Harness.Cloud.Requests.First(request => request.Method == HttpMethod.Post).Body)!["server"]!;
        Assert.Equal("42", (string?)first["labels"]!["label"]![0]!["value"]);
    }

    /// <summary>
    /// The location the host chose is the zone of the create, over the product option and the setting, and a location
    /// the platform does not list is refused before anything is created.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Create_WithALocation_UsesItAndRefusesAnUnknownOne()
    {
        var options = new Dictionary<string, string> { ["zone"] = "de-fra1" };

        // The refusal comes first: a service that already has a server answers that server, whatever the location.
        var refused = await Harness.Provider.CreateServerAsync(
            ProviderHarness.Create(name: "web-0143.example.test", locationId: "xx-none1"),
            CancellationToken.None);
        var created = await Harness.Provider.CreateServerAsync(
            ProviderHarness.Create(options: options, locationId: "us-nyc1"),
            CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, created.Outcome);
        Assert.Equal("us-nyc1", Harness.Cloud.Find("web-0142.example.test")!.Zone);
        Assert.Equal(PanelRefusalReason.Other, refused.Reason);
    }

    /// <summary>
    /// The locations are the zones of the platform, once each and well formed.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Locations_AreTheZonesOfThePlatform()
    {
        var context = new VirtualServerCatalogContext(ProviderHarness.Server());

        await VirtualServerContract.AssertLocationsAreWellFormedAsync(Harness.Provider, context, CancellationToken.None);

        var result = await Harness.Provider.ListLocationsAsync(context, CancellationToken.None);
        Assert.Equal(new[] { "de-fra1", "fi-hel1", "us-nyc1" }, result.Value!.Select(location => location.Id).ToArray());
    }

    /// <summary>
    /// The generated password of a create without a key reaches no log line and is not printed with the
    /// result.
    /// </summary>
    /// <returns>A task that completes when the test is done.</returns>
    [Fact]
    public async Task Create_WithoutAKey_NeverPrintsThePasswordOutsideTheResult()
    {
        var result = await Harness.Provider.CreateServerAsync(ProviderHarness.Create(), CancellationToken.None);

        Assert.Equal(FakeUpCloud.GeneratedPassword, result.Value!.GeneratedPassword);
        Assert.DoesNotContain(FakeUpCloud.GeneratedPassword, result.Value.ToString(), StringComparison.Ordinal);
        Assert.All(Harness.Log.Lines, line => Assert.DoesNotContain(FakeUpCloud.GeneratedPassword, line, StringComparison.Ordinal));
    }
}

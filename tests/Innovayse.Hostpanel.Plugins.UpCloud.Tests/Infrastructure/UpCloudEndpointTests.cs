using System.Text;
using Hostpanel.Sdk.Plugins.Provisioning;
using Innovayse.Hostpanel.Plugins.UpCloud.Infrastructure.Configuration;
using Innovayse.Hostpanel.Plugins.UpCloud.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.UpCloud.Tests.Infrastructure;

/// <summary>
/// The endpoint: which server records may be called, with which credentials, and that nothing prints them.
/// </summary>
public sealed class UpCloudEndpointTests
{
    /// <summary>
    /// A token is sent as a bearer token.
    /// </summary>
    [Fact]
    public void TryCreate_WithAToken_SignsWithBearer()
    {
        var endpoint = UpCloudEndpoint.TryCreate(ProviderHarness.Server());

        Assert.NotNull(endpoint);
        Assert.True(endpoint.UsesToken);
        Assert.Equal("Bearer " + FakeUpCloud.Token, endpoint.Authorization().ToString());
    }

    /// <summary>
    /// A sub account is sent with HTTP Basic.
    /// </summary>
    [Fact]
    public void TryCreate_WithASubAccount_SignsWithBasic()
    {
        var endpoint = UpCloudEndpoint.TryCreate(ProviderHarness.SubAccount());

        Assert.NotNull(endpoint);
        Assert.False(endpoint.UsesToken);
        var expected = Convert.ToBase64String(Encoding.UTF8.GetBytes(FakeUpCloud.Username + ":" + FakeUpCloud.Password));
        Assert.Equal("Basic " + expected, endpoint.Authorization().ToString());
    }

    /// <summary>
    /// A record that would send the credentials elsewhere, in clear text, or without credentials gets no endpoint.
    /// </summary>
    [Fact]
    public void TryCreate_WithAnUnsafeRecord_GivesNoEndpoint()
    {
        Assert.Null(UpCloudEndpoint.TryCreate(ProviderHarness.Server(useSsl: false)));
        Assert.Null(UpCloudEndpoint.TryCreate(ProviderHarness.Server(token: null)));
        Assert.Null(UpCloudEndpoint.TryCreate(ProviderHarness.Server(token: "two words")));
        Assert.Null(UpCloudEndpoint.TryCreate(ProviderHarness.SubAccount(username: "user:name")));
        Assert.Null(UpCloudEndpoint.TryCreate(
            new PanelServerConnection(7, "x", "api.upcloud.com.example.test", null, null, true, null, null, FakeUpCloud.Token)));
        Assert.Null(UpCloudEndpoint.TryCreate(
            new PanelServerConnection(7, "x", "api.upcloud.com", null, 8443, true, null, null, FakeUpCloud.Token)));
    }

    /// <summary>
    /// The printed endpoint names neither the token nor the password.
    /// </summary>
    [Fact]
    public void ToString_HidesTheCredentials()
    {
        var token = UpCloudEndpoint.TryCreate(ProviderHarness.Server())!.ToString();
        var basic = UpCloudEndpoint.TryCreate(ProviderHarness.SubAccount())!.ToString();

        Assert.DoesNotContain(FakeUpCloud.Token, token, StringComparison.Ordinal);
        Assert.DoesNotContain(FakeUpCloud.Password, basic, StringComparison.Ordinal);
        Assert.DoesNotContain(
            Convert.ToBase64String(Encoding.UTF8.GetBytes(FakeUpCloud.Username + ":" + FakeUpCloud.Password)),
            basic,
            StringComparison.Ordinal);
    }

    /// <summary>
    /// An address is built on the API's host, over HTTPS, with the arguments escaped.
    /// </summary>
    [Fact]
    public void Resolve_BuildsAnEscapedHttpsAddress()
    {
        var address = UpCloudEndpoint.TryCreate(ProviderHarness.Server())!
            .Resolve("1.3/server", [new("label", "hostpanel_service=42")]);

        Assert.Equal("https://api.upcloud.com/1.3/server?label=hostpanel_service%3D42", address.AbsoluteUri);
    }
}

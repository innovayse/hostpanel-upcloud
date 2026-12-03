using Innovayse.Hostpanel.Plugins.UpCloud.Domain;
using Innovayse.Hostpanel.Plugins.UpCloud.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.UpCloud.Tests.Domain;

/// <summary>
/// The checks the plugin makes before it sends a value: names, zones, plans, keys, labels, state words, paging and
/// units.
/// </summary>
public sealed class UpCloudValueRulesTests
{
    /// <summary>
    /// Host names are accepted and anything else is refused.
    /// </summary>
    /// <param name="name">The name.</param>
    /// <param name="valid">Whether it is accepted.</param>
    [Theory]
    [InlineData("web-0142.example.test", true)]
    [InlineData("a", true)]
    [InlineData("", false)]
    [InlineData("Web.example.test", false)]
    [InlineData("web..example", false)]
    [InlineData("-web.example", false)]
    [InlineData("web server", false)]
    public void Names_IsValid_AcceptsHostNamesOnly(string name, bool valid)
    {
        Assert.Equal(valid, UpCloudNames.IsValid(name));
    }

    /// <summary>
    /// A name longer than 128 characters is refused.
    /// </summary>
    [Fact]
    public void Names_IsValid_RefusesALongName()
    {
        Assert.False(UpCloudNames.IsValid(string.Join('.', Enumerable.Repeat(new string('a', 40), 4))));
    }

    /// <summary>
    /// The zone of the product wins over the setting, and an empty one falls back to it.
    /// </summary>
    [Fact]
    public void Zones_Choose_PrefersTheProductOption()
    {
        Assert.Equal("fi-hel1", UpCloudZones.Choose(null, new Dictionary<string, string> { ["zone"] = " fi-hel1 " }, "de-fra1"));
        Assert.Equal("de-fra1", UpCloudZones.Choose(null, new Dictionary<string, string> { ["zone"] = " " }, "de-fra1"));
        Assert.Null(UpCloudZones.Choose(null, null, null));
        Assert.Equal("us-nyc1", UpCloudZones.Choose(" us-nyc1 ", new Dictionary<string, string> { ["zone"] = "fi-hel1" }, "de-fra1"));
        Assert.True(UpCloudZones.IsValid("us-nyc1"));
        Assert.False(UpCloudZones.IsValid("US-NYC1"));
        Assert.False(UpCloudZones.IsValid("de/fra1"));
    }

    /// <summary>
    /// Plan names are ASCII letters, digits and hyphens.
    /// </summary>
    [Fact]
    public void PlanNames_IsValid_AcceptsThePlanShape()
    {
        Assert.True(UpCloudPlanNames.IsValid("1xCPU-2GB"));
        Assert.False(UpCloudPlanNames.IsValid("1xCPU 2GB"));
        Assert.False(UpCloudPlanNames.IsValid("../plan"));
    }

    /// <summary>
    /// SSH keys are one line of a known key type.
    /// </summary>
    [Fact]
    public void SshKeys_IsValid_AcceptsOneLineOfAKnownType()
    {
        Assert.True(UpCloudSshKeys.IsValid("ssh-ed25519 AAAAC3Nza owner@example.test"));
        Assert.False(UpCloudSshKeys.IsValid("ssh-ed25519 AAAA\nssh-rsa BBBB"));
        Assert.False(UpCloudSshKeys.IsValid("not a key"));
    }

    /// <summary>
    /// The service label is exact: another service or another key does not match.
    /// </summary>
    [Fact]
    public void Labels_IsOwnedBy_MatchesTheServiceExactly()
    {
        Assert.Equal("hostpanel_service=42", UpCloudLabels.FilterFor(42));
        Assert.True(UpCloudLabels.IsOwnedBy([new UpCloudLabel("hostpanel_service", "42")], 42));
        Assert.False(UpCloudLabels.IsOwnedBy([new UpCloudLabel("hostpanel_service", "420")], 42));
        Assert.False(UpCloudLabels.IsOwnedBy([new UpCloudLabel("service", "42")], 42));
    }

    /// <summary>
    /// State words are read by their exact name only.
    /// </summary>
    [Fact]
    public void ServerStates_Parse_ReadsExactWordsOnly()
    {
        Assert.Equal(UpCloudServerState.Started, UpCloudServerStates.Parse("started"));
        Assert.Equal(UpCloudServerState.Stopped, UpCloudServerStates.Parse("stopped"));
        Assert.Equal(UpCloudServerState.Maintenance, UpCloudServerStates.Parse("maintenance"));
        Assert.Equal(UpCloudServerState.Error, UpCloudServerStates.Parse("error"));
        Assert.Equal(UpCloudServerState.Unknown, UpCloudServerStates.Parse("Started"));
        Assert.Equal(UpCloudServerState.Unknown, UpCloudServerStates.Parse("1"));
        Assert.Equal(UpCloudServerState.Unknown, UpCloudServerStates.Parse(null));
    }

    /// <summary>
    /// A cursor is a multiple of the page size, and a full page is followed by one more.
    /// </summary>
    [Fact]
    public void Paging_ReadsAndWritesCursors()
    {
        Assert.True(UpCloudPaging.TryReadCursor(null, out var first));
        Assert.Equal(0, first);
        Assert.True(UpCloudPaging.TryReadCursor("200", out var third));
        Assert.Equal(200, third);
        Assert.False(UpCloudPaging.TryReadCursor("150", out _));
        Assert.False(UpCloudPaging.TryReadCursor("0", out _));
        Assert.False(UpCloudPaging.TryReadCursor("-100", out _));
        Assert.False(UpCloudPaging.TryReadCursor("0100", out _));
        Assert.Equal("100", UpCloudPaging.NextCursor(0, UpCloudPaging.PageSize));
        Assert.Null(UpCloudPaging.NextCursor(0, UpCloudPaging.PageSize - 1));
    }

    /// <summary>
    /// MiB and GiB turn into bytes.
    /// </summary>
    [Fact]
    public void Units_TurnSizesIntoBytes()
    {
        Assert.Equal(2_147_483_648L, UpCloudUnits.FromMebibytes(2048));
        Assert.Equal(53_687_091_200L, UpCloudUnits.FromGibibytes(50));
    }

    /// <summary>
    /// A server reference is a UUID and nothing else.
    /// </summary>
    [Fact]
    public void References_TryParse_AcceptsAUuidOnly()
    {
        Assert.True(UpCloudReferences.TryParse("00798b85-efdc-41ca-8021-f6ef457b8531", out _));
        Assert.False(UpCloudReferences.TryParse("00798b85-efdc-41ca-8021-f6ef457b8531/stop", out _));
        Assert.False(UpCloudReferences.TryParse("00000000-0000-0000-0000-000000000000", out _));
        Assert.False(UpCloudReferences.TryParse(null, out _));
    }

    /// <summary>
    /// A mark key names the server and the mark and keeps to the characters of the store.
    /// </summary>
    [Fact]
    public void MarkKeys_For_NamesTheServerAndTheMark()
    {
        var key = UpCloudMarkKeys.For(new Guid("00798b85-efdc-41ca-8021-f6ef457b8531"), UpCloudMark.Suspended);

        Assert.Equal("server:00798b85-efdc-41ca-8021-f6ef457b8531:suspended", key);
    }
}

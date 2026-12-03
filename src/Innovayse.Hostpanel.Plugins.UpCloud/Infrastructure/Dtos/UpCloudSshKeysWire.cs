using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.UpCloud.Infrastructure.Dtos;

/// <summary>
/// The SSH keys of a login user.
/// </summary>
/// <param name="SshKey">The public keys.</param>
internal sealed record UpCloudSshKeysWire(
    [property: JsonPropertyName("ssh_key")] IReadOnlyList<string> SshKey);

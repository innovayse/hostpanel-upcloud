using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.UpCloud.Infrastructure.Dtos;

/// <summary>
/// The login user of a create.
/// </summary>
/// <param name="Username">The user name.</param>
/// <param name="CreatePassword"><c>yes</c> or <c>no</c>.</param>
/// <param name="SshKeys">The keys, or <see langword="null"/> for none.</param>
internal sealed record UpCloudLoginUserWire(
    [property: JsonPropertyName("username")] string Username,
    [property: JsonPropertyName("create_password")] string CreatePassword,
    [property: JsonPropertyName("ssh_keys"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] UpCloudSshKeysWire? SshKeys);

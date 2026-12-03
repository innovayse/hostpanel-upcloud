namespace Innovayse.Hostpanel.Plugins.UpCloud.Domain;

/// <summary>
/// What a create asks the platform for, after every value has been checked.
/// </summary>
/// <param name="Name">The host name and title of the server.</param>
/// <param name="Zone">The zone id.</param>
/// <param name="Plan">The plan, whose disk size and tier the template is cloned to.</param>
/// <param name="Template">The template to clone.</param>
/// <param name="ServiceId">The host's id of the service, written as the service label.</param>
/// <param name="SshPublicKey">A public key to authorize for the login user, or <see langword="null"/>.</param>
public sealed record UpCloudNewServer(
    string Name,
    string Zone,
    UpCloudPlan Plan,
    UpCloudTemplate Template,
    int ServiceId,
    string? SshPublicKey);

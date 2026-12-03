namespace Innovayse.Hostpanel.Plugins.UpCloud.Domain;

/// <summary>
/// What a rebuild asks the platform for, after every value has been checked: the disk of a stopped server is replaced by
/// a fresh clone of a public template, the old disk is deleted, and the login user gets an SSH key and no password.
/// </summary>
/// <param name="ServerId">The platform's UUID of the server.</param>
/// <param name="TemplateId">The UUID of the public template to clone.</param>
/// <param name="DiskId">The UUID of the storage to detach and delete: the one disk of the server.</param>
/// <param name="SshPublicKey">The public key to authorize for the root user; checked by <see cref="UpCloudSshKeys"/>.</param>
public sealed record UpCloudRebuild(Guid ServerId, Guid TemplateId, Guid DiskId, string SshPublicKey);

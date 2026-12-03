namespace Innovayse.Hostpanel.Plugins.UpCloud.Domain;

/// <summary>
/// A template storage of <c>GET /1.3/storage/template</c>, an operating system a server is created from.
/// </summary>
/// <param name="Id">The UUID of the template storage.</param>
/// <param name="Title">The display name.</param>
/// <param name="IsCloudInit">
/// Whether the template is a cloud-init template (<c>template_type</c> <c>cloud-init</c>), which the plugin only creates
/// with an SSH key, because it does not rely on a password being generated for it.
/// </param>
public sealed record UpCloudTemplate(Guid Id, string Title, bool IsCloudInit)
{
    /// <summary>
    /// Gets the image id the host stores, the UUID as text.
    /// </summary>
    public string Reference => UpCloudReferences.Format(Id);
}

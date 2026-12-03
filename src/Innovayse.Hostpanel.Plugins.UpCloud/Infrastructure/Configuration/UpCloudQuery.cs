namespace Innovayse.Hostpanel.Plugins.UpCloud.Infrastructure.Configuration;

/// <summary>
/// The names and fixed values of the query arguments and request words the plugin sends.
/// </summary>
internal static class UpCloudQuery
{
    /// <summary>
    /// The label filter of the server listing, <c>key=value</c>.
    /// </summary>
    public const string Label = "label";

    /// <summary>
    /// The page size of the server listing.
    /// </summary>
    public const string Limit = "limit";

    /// <summary>
    /// The offset of the server listing.
    /// </summary>
    public const string Offset = "offset";

    /// <summary>
    /// Whether a delete takes the storages of the server with it.
    /// </summary>
    public const string Storages = "storages";

    /// <summary>
    /// What a delete does with the backups of the storages.
    /// </summary>
    public const string Backups = "backups";

    /// <summary>
    /// The value that deletes the storages with the server, which UpCloud would otherwise go on billing.
    /// </summary>
    public const string Yes = "1";

    /// <summary>
    /// The value that deletes the backups of the storages too.
    /// </summary>
    public const string DeleteBackups = "delete";

    /// <summary>
    /// A soft stop: the operating system is asked to shut down.
    /// </summary>
    public const string SoftStop = "soft";

    /// <summary>
    /// A hard stop: the power is cut.
    /// </summary>
    public const string HardStop = "hard";

    /// <summary>
    /// What a restart does when the soft stop runs out: cut the power, so the restart always happens.
    /// </summary>
    public const string DestroyOnTimeout = "destroy";

    /// <summary>
    /// The storage device action that clones a template.
    /// </summary>
    public const string Clone = "clone";

    /// <summary>
    /// The password delivery that returns the password in the answer and sends it nowhere else.
    /// </summary>
    public const string NoDelivery = "none";

    /// <summary>
    /// The word for yes in a request body.
    /// </summary>
    public const string YesWord = "yes";

    /// <summary>
    /// The remote access kind VNC, the only one API 1.3 documents.
    /// </summary>
    public const string Vnc = "vnc";

    /// <summary>
    /// The word for no in a request body.
    /// </summary>
    public const string NoWord = "no";

    /// <summary>
    /// The login user of a new server.
    /// </summary>
    public const string RootUser = "root";

    /// <summary>
    /// The <c>type</c> of a template storage.
    /// </summary>
    public const string TemplateType = "template";

    /// <summary>
    /// The <c>state</c> of a storage that can be cloned.
    /// </summary>
    public const string Online = "online";

    /// <summary>
    /// The <c>template_type</c> of a cloud-init template.
    /// </summary>
    public const string CloudInit = "cloud-init";

    /// <summary>
    /// The <c>access</c> of a public address.
    /// </summary>
    public const string PublicAccess = "public";

    /// <summary>
    /// The <c>family</c> of an IPv4 address.
    /// </summary>
    public const string Ipv4 = "IPv4";

    /// <summary>
    /// The <c>family</c> of an IPv6 address.
    /// </summary>
    public const string Ipv6 = "IPv6";

    /// <summary>
    /// The <c>type</c> of a disk among the storage devices.
    /// </summary>
    public const string Disk = "disk";
}

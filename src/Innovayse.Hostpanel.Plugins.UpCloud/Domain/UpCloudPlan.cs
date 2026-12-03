namespace Innovayse.Hostpanel.Plugins.UpCloud.Domain;

/// <summary>
/// A plan of <c>GET /1.3/plan</c>.
/// </summary>
/// <param name="Name">The plan name, such as <c>1xCPU-2GB</c>.</param>
/// <param name="CoreNumber">The number of processor cores.</param>
/// <param name="MemoryMebibytes">The memory in MiB.</param>
/// <param name="StorageGibibytes">The size of the disk the plan includes, in GiB; 0 for a plan without one.</param>
/// <param name="StorageTier">The storage tier of the disk the plan includes, such as <c>maxiops</c>, or <see langword="null"/>.</param>
public sealed record UpCloudPlan(
    string Name,
    int CoreNumber,
    long MemoryMebibytes,
    long StorageGibibytes,
    string? StorageTier)
{
    /// <summary>
    /// Gets a value indicating whether a server can be created on the plan from a template: the plan includes a disk
    /// and names its tier, which the clone of the template is made on.
    /// </summary>
    public bool HasDisk => StorageGibibytes > 0 && !string.IsNullOrWhiteSpace(StorageTier);
}

using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.UpCloud.Infrastructure.Dtos;

/// <summary>
/// One plan.
/// </summary>
/// <param name="Name">The plan name.</param>
/// <param name="CoreNumber">The cores.</param>
/// <param name="MemoryAmount">The memory in MiB.</param>
/// <param name="StorageSize">The disk in GiB.</param>
/// <param name="StorageTier">The storage tier of the disk.</param>
internal sealed record UpCloudPlanWire(
    [property: JsonPropertyName("name")] string? Name,
    [property: JsonPropertyName("core_number")] int? CoreNumber,
    [property: JsonPropertyName("memory_amount")] long? MemoryAmount,
    [property: JsonPropertyName("storage_size")] long? StorageSize,
    [property: JsonPropertyName("storage_tier")] string? StorageTier);

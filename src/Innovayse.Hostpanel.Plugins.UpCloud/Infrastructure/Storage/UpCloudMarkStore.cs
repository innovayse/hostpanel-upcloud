using Hostpanel.Sdk.Plugins.Store;
using Innovayse.Hostpanel.Plugins.UpCloud.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.UpCloud.Domain;
using Innovayse.Hostpanel.Plugins.UpCloud.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.UpCloud.Infrastructure.Storage;

/// <summary>
/// Keeps the marks of the servers in the host's plugin store. A mark is a key that is present or absent, named by
/// <see cref="UpCloudMarkKeys"/>.
/// </summary>
internal sealed class UpCloudMarkStore : IUpCloudMarks
{
    /// <summary>
    /// The plugin-wide store the host provides, scoped to this plugin alone.
    /// </summary>
    private readonly IPluginStore _store;

    /// <summary>
    /// Initializes the store of marks.
    /// </summary>
    /// <param name="store">The plugin-wide store the host provides.</param>
    public UpCloudMarkStore(IPluginStore store)
    {
        _store = store;
    }

    /// <inheritdoc/>
    public async Task<bool> IsSetAsync(Guid id, UpCloudMark mark, CancellationToken ct)
    {
        return await _store.GetAsync(UpCloudMarkKeys.For(id, mark), ct) is not null;
    }

    /// <inheritdoc/>
    public async Task SetAsync(Guid id, UpCloudMark mark, bool present, CancellationToken ct)
    {
        var key = UpCloudMarkKeys.For(id, mark);
        if (present)
        {
            await _store.SetAsync(key, UpCloudMarkKeys.SetValue, ct);
        }
        else
        {
            _ = await _store.RemoveAsync(key, ct);
        }
    }

    /// <inheritdoc/>
    public Task<string?> ReadAsync(Guid id, UpCloudMark mark, CancellationToken ct)
    {
        return _store.GetAsync(UpCloudMarkKeys.For(id, mark), ct);
    }

    /// <inheritdoc/>
    public Task WriteAsync(Guid id, UpCloudMark mark, string value, CancellationToken ct)
    {
        ArgumentException.ThrowIfNullOrEmpty(value);
        return _store.SetAsync(UpCloudMarkKeys.For(id, mark), value, ct);
    }

    /// <inheritdoc/>
    public async Task ClearAsync(Guid id, CancellationToken ct)
    {
        foreach (var mark in Enum.GetValues<UpCloudMark>())
        {
            _ = await _store.RemoveAsync(UpCloudMarkKeys.For(id, mark), ct);
        }
    }
}

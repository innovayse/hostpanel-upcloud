namespace Innovayse.Hostpanel.Plugins.UpCloud.Domain;

/// <summary>
/// Turns the sizes UpCloud reports into bytes. The documentation gives no unit; the plugin reads <c>memory_amount</c> as
/// MiB (a plan named <c>1xCPU-2GB</c> lists 2048) and <c>storage_size</c> as GiB, which the README lists under the
/// assumptions to verify.
/// </summary>
public static class UpCloudUnits
{
    /// <summary>
    /// The bytes of one MiB.
    /// </summary>
    public const long BytesPerMebibyte = 1024L * 1024L;

    /// <summary>
    /// The bytes of one GiB.
    /// </summary>
    public const long BytesPerGibibyte = 1024L * BytesPerMebibyte;

    /// <summary>
    /// Turns MiB into bytes.
    /// </summary>
    /// <param name="mebibytes">The size in MiB, not negative.</param>
    /// <returns>The size in bytes.</returns>
    public static long FromMebibytes(long mebibytes)
    {
        return checked(mebibytes * BytesPerMebibyte);
    }

    /// <summary>
    /// Turns GiB into bytes.
    /// </summary>
    /// <param name="gibibytes">The size in GiB, not negative.</param>
    /// <returns>The size in bytes.</returns>
    public static long FromGibibytes(long gibibytes)
    {
        return checked(gibibytes * BytesPerGibibyte);
    }
}

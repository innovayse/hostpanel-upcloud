using Innovayse.Hostpanel.Plugins.UpCloud.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.UpCloud.Domain;

/// <summary>
/// How UpCloud answered a call that returns nothing: it did it, or it gave a clear, final refusal.
/// </summary>
/// <param name="Failure">Why the platform refused, or <see langword="null"/> when the call succeeded.</param>
public sealed record UpCloudResult(UpCloudFailure? Failure)
{
    /// <summary>
    /// Builds the answer for a call that succeeded.
    /// </summary>
    /// <returns>A result without a failure.</returns>
    public static UpCloudResult Accept()
    {
        return new UpCloudResult((UpCloudFailure?)null);
    }

    /// <summary>
    /// Builds the answer for a refused call.
    /// </summary>
    /// <param name="failure">Why the platform refused.</param>
    /// <returns>A result carrying the failure.</returns>
    public static UpCloudResult Fail(UpCloudFailure failure)
    {
        return new UpCloudResult(failure);
    }
}

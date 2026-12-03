namespace Innovayse.Hostpanel.Plugins.UpCloud.Domain.Enums;

/// <summary>
/// The final answers of UpCloud, and the one unfinished change, that the plugin turns into an outcome instead of an
/// exception. Every other answer leaves the result unknown and is thrown. The values start at 1.
/// </summary>
public enum UpCloudFailure
{
    /// <summary>
    /// The platform has no such resource: HTTP 404 with an error code that ends in <c>_NOT_FOUND</c>.
    /// </summary>
    NotFound = 1,

    /// <summary>
    /// The credentials are refused or may not do this: HTTP 401 with an error code, or HTTP 403 with an error code that
    /// ends in <c>_FORBIDDEN</c>.
    /// </summary>
    AccessDenied = 2,

    /// <summary>
    /// The account is out of credit or at one of its resource limits: HTTP 402 <c>INSUFFICIENT_CREDITS</c>, or HTTP 403
    /// with an error code that ends in <c>_LIMIT_REACHED</c>.
    /// </summary>
    LimitReached = 3,

    /// <summary>
    /// The platform accepted a power change or a plan change and had not shown it when the bounded wait ended. The host
    /// repeats the same call, which finds the state the platform has reached by then.
    /// </summary>
    Unfinished = 4,
}

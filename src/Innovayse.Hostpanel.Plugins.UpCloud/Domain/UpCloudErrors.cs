using System.Net;
using Hostpanel.Sdk.Plugins.Enums;
using Innovayse.Hostpanel.Plugins.UpCloud.Domain.Enums;
using Innovayse.Hostpanel.Plugins.UpCloud.Domain.Exceptions;

namespace Innovayse.Hostpanel.Plugins.UpCloud.Domain;

/// <summary>
/// Decides what an error answer of UpCloud means. UpCloud answers an error with
/// <c>{"error": {"error_code": "...", "error_message": "..."}}</c>. The decision uses the HTTP status and the
/// machine readable <c>error_code</c> only, never the message, which is not even read. A body without a well formed code
/// is not the platform's (a proxy, a gateway), so it is never a refusal. An answer that is not one of the clear, final
/// refusals below is not classified, and the caller throws, so the host retries.
/// </summary>
public static class UpCloudErrors
{
    /// <summary>
    /// The code of a payment refusal: the account has too little credit to create or start a server.
    /// </summary>
    public const string InsufficientCredits = "INSUFFICIENT_CREDITS";

    /// <summary>
    /// The end of every code that says a resource does not exist, such as <c>SERVER_NOT_FOUND</c>.
    /// </summary>
    public const string NotFoundSuffix = "_NOT_FOUND";

    /// <summary>
    /// The end of every code that says the credentials may not touch a resource, such as <c>SERVER_FORBIDDEN</c>.
    /// </summary>
    public const string ForbiddenSuffix = "_FORBIDDEN";

    /// <summary>
    /// The end of every code that says an account limit is reached, such as <c>SERVER_CORE_LIMIT_REACHED</c>.
    /// </summary>
    public const string LimitSuffix = "_LIMIT_REACHED";

    /// <summary>
    /// The longest error code the plugin reads, in characters.
    /// </summary>
    private const int MaxCodeLength = 64;

    /// <summary>
    /// Tells whether a text is a well formed error code: upper case ASCII letters, digits and underscores.
    /// </summary>
    /// <param name="code">The text, or <see langword="null"/>.</param>
    /// <returns><see langword="true"/> for a well formed code.</returns>
    public static bool IsCode(string? code)
    {
        return code is { Length: > 0 and <= MaxCodeLength }
            && code.All(character => character is (>= 'A' and <= 'Z') or (>= '0' and <= '9') or '_');
    }

    /// <summary>
    /// Decides whether an error answer is one of the clear, final refusals.
    /// </summary>
    /// <param name="httpStatus">The HTTP status of the answer.</param>
    /// <param name="code">The <c>error_code</c> of the body, or <see langword="null"/> when the body has none.</param>
    /// <returns>The failure, or <see langword="null"/> when the caller must throw.</returns>
    public static UpCloudFailure? Classify(HttpStatusCode httpStatus, string? code)
    {
        if (!IsCode(code) || code is null)
        {
            return null;
        }

        return httpStatus switch
        {
            HttpStatusCode.NotFound when code.EndsWith(NotFoundSuffix, StringComparison.Ordinal) => UpCloudFailure.NotFound,
            HttpStatusCode.Unauthorized => UpCloudFailure.AccessDenied,
            HttpStatusCode.Forbidden when code.EndsWith(ForbiddenSuffix, StringComparison.Ordinal) => UpCloudFailure.AccessDenied,
            HttpStatusCode.Forbidden when code.EndsWith(LimitSuffix, StringComparison.Ordinal) => UpCloudFailure.LimitReached,
            HttpStatusCode.PaymentRequired when code == InsufficientCredits => UpCloudFailure.LimitReached,
            _ => null,
        };
    }

    /// <summary>
    /// Turns a failure into the reason the host shows.
    /// </summary>
    /// <param name="failure">The failure.</param>
    /// <returns>The refusal reason.</returns>
    /// <exception cref="UpCloudApiException">
    /// <paramref name="failure"/> is <see cref="UpCloudFailure.NotFound"/> or <see cref="UpCloudFailure.Unfinished"/>:
    /// each is an outcome of its own where it is expected, and anywhere else it is an answer the plugin cannot act on.
    /// </exception>
    public static PanelRefusalReason ToRefusal(UpCloudFailure failure)
    {
        return failure switch
        {
            UpCloudFailure.AccessDenied => PanelRefusalReason.AccessDenied,
            UpCloudFailure.LimitReached => PanelRefusalReason.LimitReached,
            _ => throw new UpCloudApiException(
                UpCloudApiFailureKind.Unexpected,
                "the platform answered something that is no refusal where a refusal was expected"),
        };
    }

    /// <summary>
    /// Decides why an error answer that is not a clear refusal leaves the outcome unknown.
    /// </summary>
    /// <param name="httpStatus">The HTTP status of the answer.</param>
    /// <returns>
    /// <see cref="UpCloudApiFailureKind.RateLimited"/> for 429, <see cref="UpCloudApiFailureKind.ServerError"/> for 500
    /// and above, <see cref="UpCloudApiFailureKind.Unsettled"/> for 409 (the server or a storage is in a state that does
    /// not allow the call, such as <c>SERVER_STATE_ILLEGAL</c>), otherwise <see cref="UpCloudApiFailureKind.Unexpected"/>.
    /// </returns>
    public static UpCloudApiFailureKind KindOf(HttpStatusCode httpStatus)
    {
        return httpStatus switch
        {
            HttpStatusCode.TooManyRequests => UpCloudApiFailureKind.RateLimited,
            HttpStatusCode.Conflict => UpCloudApiFailureKind.Unsettled,
            >= HttpStatusCode.InternalServerError => UpCloudApiFailureKind.ServerError,
            _ => UpCloudApiFailureKind.Unexpected,
        };
    }
}

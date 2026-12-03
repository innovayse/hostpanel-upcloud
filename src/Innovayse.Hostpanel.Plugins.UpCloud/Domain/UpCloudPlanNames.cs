namespace Innovayse.Hostpanel.Plugins.UpCloud.Domain;

/// <summary>
/// The plan names the plugin accepts before it asks the platform, such as <c>1xCPU-2GB</c>: 1 to
/// <see cref="MaxLength"/> ASCII letters, digits and hyphens. Whether the plan exists is checked against
/// <c>GET /1.3/plan</c>.
/// </summary>
public static class UpCloudPlanNames
{
    /// <summary>
    /// The longest plan name the plugin accepts, in characters.
    /// </summary>
    public const int MaxLength = 64;

    /// <summary>
    /// Tells whether a plan name is well formed.
    /// </summary>
    /// <param name="name">The plan name, or <see langword="null"/>.</param>
    /// <returns><see langword="true"/> for 1 to 64 ASCII letters, digits and hyphens.</returns>
    public static bool IsValid(string? name)
    {
        if (string.IsNullOrEmpty(name) || name.Length > MaxLength)
        {
            return false;
        }

        return name.All(character => char.IsAsciiLetterOrDigit(character) || character == '-');
    }
}

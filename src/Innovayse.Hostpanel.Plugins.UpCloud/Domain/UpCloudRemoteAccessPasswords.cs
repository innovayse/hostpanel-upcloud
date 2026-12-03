using System.Security.Cryptography;

namespace Innovayse.Hostpanel.Plugins.UpCloud.Domain;

/// <summary>
/// Generates the password of a server's remote access. UpCloud API 1.3 accepts exactly 8 characters of a-z, A-Z and
/// 0-9 and lets the client choose it.
/// </summary>
public static class UpCloudRemoteAccessPasswords
{
    /// <summary>
    /// The length the platform requires.
    /// </summary>
    public const int Length = 8;

    /// <summary>
    /// The characters the platform allows.
    /// </summary>
    private const string Alphabet = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";

    /// <summary>
    /// Generates a password with the operating system's cryptographic random number generator. Every character is
    /// drawn uniformly, without modulo bias.
    /// </summary>
    /// <returns>A new password.</returns>
    public static string Generate()
    {
        return new string(RandomNumberGenerator.GetItems<char>(Alphabet, Length));
    }

    /// <summary>
    /// Tells whether a text is a password the platform accepts.
    /// </summary>
    /// <param name="password">The text.</param>
    /// <returns><see langword="true"/> for exactly 8 characters of a-z, A-Z and 0-9.</returns>
    public static bool IsValid(string? password)
    {
        return password is { Length: Length } && password.All(character => Alphabet.Contains(character, StringComparison.Ordinal));
    }
}

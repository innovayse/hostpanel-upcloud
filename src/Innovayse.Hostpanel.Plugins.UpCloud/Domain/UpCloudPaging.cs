using System.Globalization;

namespace Innovayse.Hostpanel.Plugins.UpCloud.Domain;

/// <summary>
/// The paging of the server listing. <c>GET /1.3/server</c> pages by <c>limit</c> and <c>offset</c>; the cursor the
/// plugin hands the host is the offset of the next page in decimal, which it checks before it is sent back.
/// </summary>
public static class UpCloudPaging
{
    /// <summary>
    /// The servers the plugin asks for on one page.
    /// </summary>
    public const int PageSize = 100;

    /// <summary>
    /// The largest offset the plugin accepts in a cursor, so a forged cursor cannot ask for an absurd page.
    /// </summary>
    public const int MaxOffset = 1_000_000;

    /// <summary>
    /// The most digits a cursor holds.
    /// </summary>
    private const int MaxDigits = 7;

    /// <summary>
    /// Reads a cursor.
    /// </summary>
    /// <param name="cursor">The cursor, or <see langword="null"/> for the first page.</param>
    /// <param name="offset">The offset of the page.</param>
    /// <returns><see langword="true"/> for no cursor or a cursor this plugin can have handed out.</returns>
    public static bool TryReadCursor(string? cursor, out int offset)
    {
        offset = 0;
        if (cursor is null)
        {
            return true;
        }

        if (cursor.Length is 0 or > MaxDigits || !cursor.All(char.IsAsciiDigit) || (cursor.Length > 1 && cursor[0] == '0'))
        {
            return false;
        }

        offset = int.Parse(cursor, NumberStyles.None, CultureInfo.InvariantCulture);
        return offset > 0 && offset <= MaxOffset && offset % PageSize == 0;
    }

    /// <summary>
    /// Builds the cursor of the page after one that was read.
    /// </summary>
    /// <param name="offset">The offset of the page that was read.</param>
    /// <param name="count">How many servers that page held.</param>
    /// <returns>
    /// The cursor of the next page, or <see langword="null"/> when the page was not full (the platform reports no
    /// total, so a full page is followed by one more read) or the next offset would pass <see cref="MaxOffset"/>.
    /// </returns>
    public static string? NextCursor(int offset, int count)
    {
        var next = offset + PageSize;
        return count < PageSize || next > MaxOffset ? null : next.ToString(CultureInfo.InvariantCulture);
    }
}

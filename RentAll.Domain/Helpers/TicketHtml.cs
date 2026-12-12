using System.Text.RegularExpressions;

namespace RentAll.Domain.Helpers;

/// <summary>
/// Ticket descriptions and notes are HTML. Images in them are stored files, marked with data-ticket-image-path;
/// inline image data is never saved.
/// </summary>
public static class TicketHtml
{
    private static readonly Regex TicketImagePathRegex = new(
        "data-ticket-image-path=\"(?<path>[^\"]+)\"",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

    private static readonly Regex TicketImageDataSrcRegex = new(
        "\\ssrc=\"data:[^\"]*\"",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

    /// <summary>Removes inline image data (src="data:...") so only the stored image path is kept.</summary>
    public static string PrepareForSave(string? html)
    {
        if (string.IsNullOrWhiteSpace(html))
            return html ?? string.Empty;

        return TicketImageDataSrcRegex.Replace(html, " src=\"\"");
    }

    /// <summary>The ticket image paths the HTML refers to.</summary>
    public static HashSet<string> ExtractImagePaths(string? html)
    {
        var paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(html))
            return paths;

        foreach (Match match in TicketImagePathRegex.Matches(html))
        {
            var path = match.Groups["path"].Value.Trim();
            if (path.Contains("/ticketimage/", StringComparison.OrdinalIgnoreCase))
                paths.Add(path);
        }

        return paths;
    }
}

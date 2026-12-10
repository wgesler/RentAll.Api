using Markdig;
using System.Text.RegularExpressions;

namespace RentAll.Api.Services;

public partial class UserGuidePageService
{
    public const string WelcomeTopic = "welcome";

    private static readonly MarkdownPipeline MarkdownPipeline = new MarkdownPipelineBuilder().UseAdvancedExtensions().UseYamlFrontMatter().Build();
    private static readonly Dictionary<string, string> ImageContentTypes = new(StringComparer.OrdinalIgnoreCase) { [".png"] = "image/png", [".jpg"] = "image/jpeg", [".jpeg"] = "image/jpeg", [".gif"] = "image/gif", [".webp"] = "image/webp", [".svg"] = "image/svg+xml" };

    private readonly string _pagesRoot;

    public UserGuidePageService()
    {
        _pagesRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "UserGuide"));
    }

    #region Pages

    public bool IsValidTopic(string? topic)
    {
        return !string.IsNullOrWhiteSpace(topic) && TopicPattern().IsMatch(topic) && !topic.Contains("..", StringComparison.Ordinal);
    }

    public bool PageExists(string topic)
    {
        return File.Exists(GetPagePath(topic));
    }

    public bool CanViewPage(string topic, string userGroups)
    {
        var groups = SplitUserGroups(userGroups);
        if (groups.Contains("SuperAdmin"))
            return true;

        foreach (var pageTopic in GetTopicAndAncestors(topic))
        {
            var pagePath = GetPagePath(pageTopic);
            if (!File.Exists(pagePath))
                continue;

            var roles = ReadPageRoles(File.ReadAllText(pagePath));
            if (roles.Count > 0 && !roles.Any(groups.Contains))
                return false;
        }

        return true;
    }

    public string RenderPageHtml(string topic)
    {
        var pagePath = GetPagePath(topic);
        var markdown = File.ReadAllText(pagePath);
        var html = Markdown.ToHtml(markdown, MarkdownPipeline);
        return InlineImages(html, Path.GetDirectoryName(pagePath) ?? _pagesRoot);
    }

    #endregion

    #region Helpers

    private string GetPagePath(string topic)
    {
        return Path.GetFullPath(Path.Combine(_pagesRoot, topic.Replace('/', Path.DirectorySeparatorChar) + ".md"));
    }

    private static IEnumerable<string> GetTopicAndAncestors(string topic)
    {
        var segments = topic.Split('/', StringSplitOptions.RemoveEmptyEntries);
        for (var i = 1; i <= segments.Length; i++)
            yield return string.Join('/', segments.Take(i));
    }

    private static HashSet<string> SplitUserGroups(string userGroups)
    {
        return new HashSet<string>((userGroups ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries), StringComparer.OrdinalIgnoreCase);
    }

    private static List<string> ReadPageRoles(string markdown)
    {
        var lines = markdown.Replace("\r\n", "\n").Split('\n');
        if (lines.Length == 0 || lines[0].Trim() != "---")
            return [];

        for (var i = 1; i < lines.Length && lines[i].Trim() != "---"; i++)
        {
            var line = lines[i].Trim();
            if (!line.StartsWith("roles:", StringComparison.OrdinalIgnoreCase))
                continue;

            var value = line["roles:".Length..].Trim().Trim('[', ']');
            return value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
        }

        return [];
    }

    private string InlineImages(string html, string pageDirectory)
    {
        return ImageSourcePattern().Replace(html, match =>
        {
            var source = match.Groups["src"].Value;
            if (source.Contains("://", StringComparison.Ordinal) || source.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
                return match.Value;

            var imagePath = Path.GetFullPath(Path.Combine(pageDirectory, Uri.UnescapeDataString(source).Replace('/', Path.DirectorySeparatorChar)));
            if (!imagePath.StartsWith(_pagesRoot, StringComparison.OrdinalIgnoreCase) || !File.Exists(imagePath) || !ImageContentTypes.TryGetValue(Path.GetExtension(imagePath), out var contentType))
                return match.Value;

            var dataUrl = $"data:{contentType};base64,{Convert.ToBase64String(File.ReadAllBytes(imagePath))}";
            return $"{match.Groups["prefix"].Value}{dataUrl}{match.Groups["suffix"].Value}";
        });
    }

    [GeneratedRegex("^[A-Za-z0-9-]+(/[A-Za-z0-9-]+)*$")]
    private static partial Regex TopicPattern();

    [GeneratedRegex("(?<prefix><img\\b[^>]*?\\bsrc=\")(?<src>[^\"]+)(?<suffix>\")", RegexOptions.IgnoreCase)]
    private static partial Regex ImageSourcePattern();

    #endregion
}

using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Innovayse.Hostpanel.Plugins.UpCloud.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.UpCloud.Tests;

/// <summary>The UpCloud logo is the official one, unaltered, wherever the repository shows it, and the listing images exist.</summary>
public sealed partial class BrandAssetsTests
{
    /// <summary>
    /// The SHA-256 of the full logo's paths, each written as its fill, a bar, its path data and a line feed, in the order
    /// the official file lists them. It pins the path data and the colors, so a redrawn or recolored logo fails.
    /// </summary>
    private const string OfficialLogoDigest = "51014f4bff8ba534d676232fa6249900d6e30ef61da1048282761fa1c4775e61";

    /// <summary>The same digest for the official cloudmark, the icon.</summary>
    private const string OfficialCloudmarkDigest = "91053244b13bfbef80ba5becfd5af6ce1efda698e8bd718f97d19669ddd3c5a9";

    /// <summary>The design sources that show the logo.</summary>
    private static readonly string[] DesignSources =
    [
        "upcloud-cover.svg",
        "upcloud-1-hero.svg",
        "upcloud-2-settings.svg",
        "upcloud-3-plans.svg",
    ];

    /// <summary>Finds a class rule that sets a fill, such as <c>.st0{fill:#7b00ff;}</c>, in the style of an SVG.</summary>
    /// <returns>The pattern.</returns>
    [GeneratedRegex(@"\.([\w-]+)\s*\{[^}]*?\bfill:\s*(#[0-9a-fA-F]+)\s*;", RegexOptions.CultureInvariant)]
    private static partial Regex FillRule();

    /// <summary>Reads the logo paths of an SVG file: the fill of each path, from its attribute or from its class.</summary>
    /// <param name="path">The file.</param>
    /// <returns>The fill and path data of each path, in order.</returns>
    private static List<(string Fill, string Data)> LogoPaths(string path)
    {
        // XDocument.Load refuses a DTD by default, so the file cannot pull in anything external.
        var document = XDocument.Load(path);
        var rules = FillRule().Matches(string.Concat(
                document.Descendants().Where(element => element.Name.LocalName == "style").Select(element => element.Value)))
            .ToDictionary(match => match.Groups[1].Value, match => match.Groups[2].Value);

        return document.Descendants()
            .Where(element => element.Name.LocalName == "path")
            .Select(element => (
                element.Attribute("fill")?.Value ?? rules[element.Attribute("class")!.Value],
                element.Attribute("d")?.Value ?? string.Empty))
            .ToList();
    }

    /// <summary>Hashes the logo paths the way the official digests were made.</summary>
    /// <param name="paths">The paths.</param>
    /// <returns>The lower case hexadecimal digest.</returns>
    private static string Digest(IEnumerable<(string Fill, string Data)> paths)
    {
        var text = string.Concat(paths.Select(p => p.Fill + "|" + p.Data + "\n"));
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();
    }

    /// <summary>The icon is the official cloudmark with only a role and a title added to its root.</summary>
    [Fact]
    public void Icon_TheFile_IsTheOfficialCloudmarkWithOnlyARoleAndATitleAdded()
    {
        var iconPath = RepositoryFiles.ProjectFilePath("assets", "icon.svg");
        var root = XDocument.Load(iconPath).Root ?? throw new InvalidOperationException("The icon has no root.");

        Assert.Equal(
            new[] { "id=Layer_1", "role=img", "version=1.1", "viewBox=0 0 199 132", "xmlns=http://www.w3.org/2000/svg" },
            root.Attributes().Select(attribute => $"{attribute.Name.LocalName}={attribute.Value}").Order().ToArray());
        Assert.Equal(
            new[] { "title", "defs", "path", "path" },
            root.Elements().Select(element => element.Name.LocalName).ToArray());
        Assert.Equal("UpCloud", root.Elements().First().Value);
        Assert.Equal(OfficialCloudmarkDigest, Digest(LogoPaths(iconPath)));
    }

    /// <summary>Every design source carries the official path data and colors unchanged.</summary>
    [Fact]
    public void DesignSources_TheLogo_IsTheOfficialPathDataUnchanged()
    {
        foreach (var name in DesignSources)
        {
            var path = RepositoryFiles.FilePath("design", name);
            Assert.Equal(OfficialLogoDigest, Digest(LogoPaths(path)));
        }
    }

    /// <summary>Every design source has its rendered WebP in the screenshots folder, the folder that ships.</summary>
    [Fact]
    public void Screenshots_EveryDesignSource_HasItsWebpImage()
    {
        foreach (var name in DesignSources)
        {
            var image = RepositoryFiles.FilePath("screenshots", Path.GetFileNameWithoutExtension(name) + ".webp");
            Assert.True(File.Exists(image), image + " is missing");
            Assert.Equal("RIFF", Encoding.ASCII.GetString(File.ReadAllBytes(image), 0, 4));
        }
    }

    /// <summary>The readme names where the logo came from.</summary>
    [Fact]
    public void Readme_TheBrandSection_NamesTheSourceOfTheLogo()
    {
        var readme = File.ReadAllText(RepositoryFiles.FilePath("README.md"));

        Assert.Contains("https://upcloud.com/brand-assets/", readme, StringComparison.Ordinal);
        Assert.Contains("https://upcloud.com/media/upcloud-logo-assets.zip", readme, StringComparison.Ordinal);
    }
}

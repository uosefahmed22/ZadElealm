using System.Text.RegularExpressions;
using Xunit;

namespace ZadElealm.UnitTests.Dashboard;

public sealed class DashboardViewScriptTests
{
    // A wrong path fails silently in the browser: the page opens and its buttons do nothing.
    [Fact]
    public void ScriptFilesReferencedByViews_Exist()
    {
        var references = (from view in Views()
                          from Match match in Regex.Matches(view.Html, """<script[^>]*\ssrc="~/(js/[^"]+)""")
                          select (view.Name, Path: match.Groups[1].Value)).ToList();

        Assert.NotEmpty(references);
        Assert.Empty(references.Where(reference => !File.Exists(Path.Combine(DashboardRoot, "wwwroot", reference.Path))));
    }

    [Fact]
    public void InlineScripts_RemainOnlyWhereTheyNeedRazorValues()
        => Assert.Empty(
            from view in Views()
            from Match match in Regex.Matches(view.Html, "<script>(.*?)</script>", RegexOptions.Singleline)
            where !match.Groups[1].Value.Contains('@')
            select view.Name);

    private static IEnumerable<(string Name, string Html)> Views()
        => Directory.EnumerateFiles(Path.Combine(DashboardRoot, "Views"), "*.cshtml", SearchOption.AllDirectories)
            .Select(path => (Path.GetRelativePath(DashboardRoot, path), File.ReadAllText(path)));

    private static string DashboardRoot { get; } = FindDashboardRoot();

    private static string FindDashboardRoot()
    {
        for (var folder = new DirectoryInfo(AppContext.BaseDirectory); folder is not null; folder = folder.Parent)
        {
            var candidate = Path.Combine(folder.FullName, "AdminDashboard");
            if (Directory.Exists(Path.Combine(candidate, "Views")))
                return candidate;
        }

        throw new DirectoryNotFoundException("AdminDashboard was not found above the test output folder.");
    }
}

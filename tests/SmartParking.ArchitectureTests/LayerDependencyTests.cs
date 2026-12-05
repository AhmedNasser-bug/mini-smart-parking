using System.Xml.Linq;

namespace SmartParking.ArchitectureTests;

/// <summary>
/// Enforces the three-tier dependency rules from AGENTS.md by inspecting every .csproj.
/// If this test fails, a project reference crosses a tier boundary it must not cross.
/// </summary>
public class LayerDependencyTests
{
    // Project -> the ONLY SmartParking projects it may reference directly.
    private static readonly Dictionary<string, string[]> Allowed = new()
    {
        ["SmartParking.Contracts"] = [],
        ["SmartParking.Data"] = ["SmartParking.Contracts"],
        ["SmartParking.Business"] = ["SmartParking.Data", "SmartParking.Contracts"],
        ["SmartParking.Api"] = ["SmartParking.Business", "SmartParking.Contracts"],
        ["SmartParking.ApiClient"] = ["SmartParking.Contracts"],
        ["SmartParking.UI"] = ["SmartParking.ApiClient", "SmartParking.Contracts"],
        ["SmartParking.Web"] = ["SmartParking.UI", "SmartParking.ApiClient", "SmartParking.Contracts"],
        ["SmartParking.Maui"] = ["SmartParking.UI", "SmartParking.ApiClient", "SmartParking.Contracts"],
    };

    public static TheoryData<string> Projects()
    {
        var data = new TheoryData<string>();
        foreach (var name in Allowed.Keys)
        {
            data.Add(name);
        }
        return data;
    }

    [Theory]
    [MemberData(nameof(Projects))]
    public void Project_only_references_allowed_tiers(string project)
    {
        var csproj = FindProjectFile(project);
        var references = XDocument.Load(csproj)
            .Descendants("ProjectReference")
            .Select(e => Path.GetFileNameWithoutExtension(e.Attribute("Include")!.Value.Replace('\\', '/')))
            .ToList();

        var forbidden = references.Except(Allowed[project]).ToList();

        Assert.True(forbidden.Count == 0,
            $"{project} must not reference: {string.Join(", ", forbidden)}. See AGENTS.md > Architecture contract.");
    }

    [Fact]
    public void Every_src_project_is_covered_by_the_rules()
    {
        var srcProjects = Directory.GetFiles(Path.Combine(RepoRoot(), "src"), "*.csproj", SearchOption.AllDirectories)
            .Select(Path.GetFileNameWithoutExtension)
            .ToList();

        var unknown = srcProjects.Where(p => !Allowed.ContainsKey(p!)).ToList();

        Assert.True(unknown.Count == 0,
            $"New project(s) {string.Join(", ", unknown)} need a rule in LayerDependencyTests and AGENTS.md.");
    }

    private static string FindProjectFile(string project) =>
        Directory.GetFiles(Path.Combine(RepoRoot(), "src"), $"{project}.csproj", SearchOption.AllDirectories).Single();

    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "SmartParking.slnx")))
        {
            dir = dir.Parent;
        }
        return dir?.FullName ?? throw new InvalidOperationException("Repository root (SmartParking.slnx) not found.");
    }
}

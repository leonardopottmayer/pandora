using System.Text.RegularExpressions;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol.Server;
using Pottmayer.Tars.Security.Authorization.Abstractions;
using Xunit;

namespace Pottmayer.Pandora.IntegrationTests.Support;

/// <summary>
/// Every user action of the modules in scope has an MCP tool (docs/architecture/en/mcp-server.md §7): a new write
/// permission without one fails here.
/// </summary>
[Collection("Integration")]
public sealed partial class McpCoverageTests(PandoraWebApplicationFactory factory)
{
    private static readonly string[] Modules =
        ["agenda", "finances", "notes", "goals", "communications", "channels", "integrations", "projects", "whiteboards", "study", "files"];

    /// <summary>Modules whose tools are not built yet; empty when P4 ends.</summary>
    private static readonly string[] Pending =
        [];

    private const string Catalog = "The disk catalog is set up from Pandora Desktop, next to the disks it reads.";

    /// <summary>Write permissions with no tool on purpose, and why.</summary>
    private static readonly Dictionary<string, string> Exclusions = new()
    {
        ["finances.analytics.update"] = "How each chart card is drawn: layout of the web screen, not data.",
        ["finances.attachments.create"] = "A file upload: the bytes go through the multipart REST endpoint.",
        ["notes.media.create"] = "A file upload: the bytes go through the multipart REST endpoint.",
        ["files.library.create"] = "A file upload: the bytes go through the multipart REST endpoint.",
        ["files.roots.create"] = Catalog,
        ["files.roots.update"] = Catalog,
        ["files.roots.delete"] = Catalog,
        ["files.scans.run"] = Catalog,
        ["files.review.update"] = Catalog,
        ["files.filters.update"] = Catalog,
        ["files.filters.delete"] = Catalog,
        ["files.preferences.update"] = Catalog,
        ["integrations.accounts.create"] = "Connecting an account is OAuth in the browser, or a secret typed into the screen.",
        ["integrations.accounts.update"] = "Renaming or replacing a secret: account settings stay on the screen.",
        ["integrations.accounts.delete"] = "Disconnecting an account cuts every module that uses it: done on the screen.",
    };

    [Fact]
    public void Every_write_permission_has_a_tool()
    {
        var covered = Tools()
            .SelectMany(tool => tool.Metadata.OfType<RequiresPermissionAttribute>())
            .Select(attribute => attribute.Permission)
            .ToHashSet();

        var missing = factory.Services.GetRequiredService<IPermissionCatalog>().Definitions
            .Where(p => Modules.Contains(p.Module) && !Pending.Contains(p.Module) && p.Action != PermissionActions.Read)
            .Select(p => p.Key)
            .Where(key => !covered.Contains(key) && !Exclusions.ContainsKey(key))
            .ToList();

        Assert.Empty(missing);
    }

    [Fact]
    public void Tools_have_unique_well_formed_names_and_a_description()
    {
        var tools = Tools().Select(tool => tool.ProtocolTool).ToList();
        Assert.NotEmpty(tools);

        Assert.Empty(tools.GroupBy(t => t.Name).Where(g => g.Count() > 1).Select(g => g.Key));
        Assert.All(tools, tool =>
        {
            Assert.Matches(NamePattern(), tool.Name);
            Assert.True(tool.Name.Length <= 64, tool.Name);
            Assert.False(string.IsNullOrWhiteSpace(tool.Description), tool.Name);
        });
    }

    private IEnumerable<McpServerTool> Tools() => factory.Services.GetServices<McpServerTool>();

    [GeneratedRegex("^[a-z]+_[a-z_]+$")]
    private static partial Regex NamePattern();
}

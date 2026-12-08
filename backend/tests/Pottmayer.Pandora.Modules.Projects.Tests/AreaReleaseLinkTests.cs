using Pottmayer.Pandora.Modules.Projects.Application.Services;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Projects.Domain.Errors;
using Xunit;

namespace Pottmayer.Pandora.Modules.Projects.Tests;

/// <summary>The J5 domain rules: the area tree, releases and links between items.</summary>
public sealed class AreaReleaseLinkTests
{
    private static readonly Guid ProjectId = Guid.NewGuid();

    private static Area NewArea(string name, Guid? parentId = null, int position = 0) =>
        Area.Create(ProjectId, parentId, name, position).Value!;

    [Fact]
    public void Areas_build_paths_and_refuse_moving_under_themselves()
    {
        var backend = NewArea("Backend");
        var identity = NewArea("Identity", backend.Id);
        var tokens = NewArea("Tokens", identity.Id);
        var front = NewArea("Front", null, 1);
        IReadOnlyList<Area> all = [backend, identity, tokens, front];

        Assert.Equal("Backend › Identity › Tokens", TreeNodes.PathOf(all, tokens.Id));
        Assert.True(TreeNodes.NameTaken(all, backend.Id, " identity ", null));
        Assert.False(TreeNodes.NameTaken(all, null, "Identity", null));
        Assert.False(TreeNodes.IsValidParent(all, backend, tokens.Id));
        Assert.False(TreeNodes.IsValidParent(all, backend, Guid.NewGuid()));
        Assert.True(TreeNodes.IsValidParent(all, tokens, front.Id));

        // Identity to the top, first: the old siblings close the gap.
        TreeNodes.Move(all, identity, null, 0);
        Assert.Equal([identity, backend, front], TreeNodes.ChildrenOf(all, null));
        Assert.Equal([0, 1, 2], TreeNodes.ChildrenOf(all, null).Select(a => a.Position));
        Assert.Equal("Identity › Tokens", TreeNodes.PathOf(all, tokens.Id));

        Assert.Equal(AreaErrors.InvalidName.Code, Area.Create(ProjectId, null, "  ", 0).Errors[0].Code);
        Assert.Equal(AreaErrors.InvalidName.Code, backend.Rename(new string('x', 61))!.Code);
        Assert.Equal("Backend", backend.Name);
    }

    [Fact]
    public void Releases_check_state_and_description_and_change_nothing_on_error()
    {
        var release = Release.Create(ProjectId, " 1.0 ", new DateOnly(2027, 1, 15), null, " First ", TimeProvider.System).Value!;
        Assert.Equal("1.0", release.Name);
        Assert.Equal(Release.Planned, release.State);
        Assert.Equal("First", release.Description);

        Assert.Equal(ReleaseErrors.InvalidState.Code, release.Edit("1.0", null, "shipped", null)!.Code);
        Assert.Equal(ReleaseErrors.InvalidDescription.Code, release.Edit("1.0", null, null, new string('x', 2001))!.Code);
        Assert.Equal(ReleaseErrors.InvalidName.Code, release.Edit("", null, null, null)!.Code);
        Assert.Equal(new DateOnly(2027, 1, 15), release.TargetDate);

        // A null state keeps the current one.
        Assert.Null(release.Edit("1.0", null, Release.Released, null));
        Assert.Null(release.Edit("1.0.1", null, null, null));
        Assert.Equal(Release.Released, release.State);
        Assert.Null(release.TargetDate);
    }

    [Fact]
    public void Links_read_from_each_side_and_related_joins_both_ways()
    {
        var (a, b) = (Guid.NewGuid(), Guid.NewGuid());
        var blocks = ItemLink.Create(a, b, ItemLink.Blocks, Guid.NewGuid(), TimeProvider.System).Value!;
        Assert.Equal("blocks", blocks.LabelFor(a));
        Assert.Equal("blocked by", blocks.LabelFor(b));
        Assert.Equal(b, blocks.OtherThan(a));
        Assert.True(blocks.Joins(a, b, ItemLink.Blocks));
        Assert.False(blocks.Joins(b, a, ItemLink.Blocks));

        var related = ItemLink.Create(a, b, ItemLink.Related, Guid.NewGuid(), TimeProvider.System).Value!;
        Assert.True(related.Joins(b, a, ItemLink.Related));
        Assert.Equal("related", related.LabelFor(b));

        Assert.Equal((ItemLink.Blocks, false), ItemLink.Parse("blocked-by"));
        Assert.Equal((ItemLink.Predecessor, false), ItemLink.Parse("successor"));
        Assert.Equal((ItemLink.Duplicates, true), ItemLink.Parse("duplicates"));
        Assert.Null(ItemLink.Parse("parent"));
        Assert.Null(ItemLink.Parse(null));

        Assert.Equal(LinkErrors.Self.Code, ItemLink.Create(a, a, ItemLink.Related, Guid.NewGuid(), TimeProvider.System).Errors[0].Code);
        Assert.Equal(LinkErrors.InvalidKind.Code, ItemLink.Create(a, b, "blocked-by", Guid.NewGuid(), TimeProvider.System).Errors[0].Code);
    }
}

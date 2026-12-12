using Pottmayer.Pandora.Modules.Whiteboards.Application.SystemPacks;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Documents;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Errors;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.ValueObjects;
using Xunit;

namespace Pottmayer.Pandora.Modules.Whiteboards.Tests;

public sealed class PackTests
{
    private static readonly TimeProvider Clock = TimeProvider.System;

    private static PackItemSpec Icon(string key, string data = "{\"svg\":\"<svg/>\"}", int position = 0) =>
        new(PackItemKind.Icon, key, key, [], position, data);

    private static Pack System(params PackItemSpec[] items) =>
        Pack.CreateSystem(Guid.NewGuid(), "lucide", "Lucide", null, PackAccess.Free, 1, items, Clock).Value!;

    [Theory]
    [InlineData("lucide", true)]
    [InlineData("simple-icons", true)]
    [InlineData("aws2", true)]
    [InlineData("", false)]
    [InlineData("Lucide", false)]
    [InlineData("a--b", false)]
    [InlineData("-a", false)]
    [InlineData("a.b", false)]
    public void Pack_keys_are_lowercase_words_joined_by_single_hyphens(string key, bool valid) =>
        Assert.Equal(valid, Pack.IsValidKey(key));

    [Fact]
    public void Every_system_template_has_a_gallery_category_and_only_templates_have_one()
    {
        var specs = SystemPackFiles.Load().SelectMany(f => f.Specs()).ToList();
        Assert.All(specs.Where(s => s.Kind == PackItemKind.Template), s => Assert.Contains(s.Category, PackItem.TemplateCategories));
        Assert.All(specs.Where(s => s.Kind != PackItemKind.Template), s => Assert.Null(s.Category));
        Assert.Equal(PackItem.TemplateCategories.Order(), specs.Select(s => s.Category).OfType<string>().Distinct().Order());
    }

    [Fact]
    public void A_user_pack_is_free_owned_and_starts_at_revision_one()
    {
        var owner = Guid.NewGuid();
        var pack = Pack.CreateForUser(owner, "my-icons", "Mine", null, [Icon("star")], Clock).Value!;

        Assert.Equal(owner, pack.OwnerUserId);
        Assert.False(pack.IsSystem);
        Assert.Equal(PackAccess.Free, pack.Access);
        Assert.Equal(1, pack.Revision);
        Assert.Equal(pack.Id, Assert.Single(pack.Items).PackId);
    }

    [Theory]
    [InlineData("Bad Key", "x", "{}")]
    [InlineData("ok", " ", "{}")]
    [InlineData("ok", "x", " ")]
    public void An_item_without_a_valid_key_name_or_data_is_refused(string key, string name, string data)
    {
        var result = Pack.CreateSystem(Guid.NewGuid(), "p", "P", null, PackAccess.Free, 1,
            [new PackItemSpec(PackItemKind.Shape, key, name, [], 0, data)], Clock);

        Assert.False(result.IsSuccess);
        Assert.Equal(PackErrors.InvalidItem("").Code, result.Errors.Single().Code);
    }

    [Fact]
    public void The_same_kind_and_key_twice_is_refused_but_an_icon_and_a_shape_may_share_a_key()
    {
        var twice = Pack.CreateSystem(Guid.NewGuid(), "p", "P", null, PackAccess.Free, 1, [Icon("a"), Icon("a")], Clock);
        var shared = Pack.CreateSystem(Guid.NewGuid(), "p", "P", null, PackAccess.Free, 1,
            [Icon("a"), new PackItemSpec(PackItemKind.Shape, "a", "A", [], 0, "{}")], Clock);

        Assert.False(twice.IsSuccess);
        Assert.True(shared.IsSuccess);
    }

    [Fact]
    public void A_sync_adds_new_items_updates_changed_ones_in_place_and_removes_missing_ones()
    {
        var pack = System(Icon("keep"), Icon("change"), Icon("drop"));
        var keepId = pack.Items.Single(i => i.Key == "keep").Id;
        var changeId = pack.Items.Single(i => i.Key == "change").Id;

        var error = pack.Sync("Lucide 2", "New", PackAccess.Granted, 2,
            [Icon("keep"), Icon("change", "{\"svg\":\"<svg id='2'/>\"}", 5), Icon("new")], Clock);

        Assert.Null(error);
        Assert.Equal(["change", "keep", "new"], pack.Items.Select(i => i.Key).Order());
        Assert.Equal(keepId, pack.Items.Single(i => i.Key == "keep").Id);
        Assert.Null(pack.Items.Single(i => i.Key == "keep").UpdatedAt);
        var changed = pack.Items.Single(i => i.Key == "change");
        Assert.Equal(changeId, changed.Id);
        Assert.Equal(5, changed.Position);
        Assert.NotNull(changed.UpdatedAt);
        Assert.Equal((2, "Lucide 2", PackAccess.Granted), (pack.Revision, pack.Name, pack.Access));
    }

    [Fact]
    public void A_refused_sync_leaves_the_pack_as_it_was()
    {
        var pack = System(Icon("a"));

        var error = pack.Sync("Lucide", null, PackAccess.Free, 2, [Icon("a"), Icon("a")], Clock);

        Assert.NotNull(error);
        Assert.Equal(1, pack.Revision);
        Assert.Single(pack.Items);
    }

    [Fact]
    public void A_retired_pack_comes_back_active_when_the_code_syncs_it_again()
    {
        var pack = System(Icon("a"));
        pack.Retire(Clock);
        Assert.Equal(PackStatus.Retired, pack.Status);

        pack.Sync("Lucide", null, PackAccess.Free, 2, [Icon("a")], Clock);

        Assert.Equal(PackStatus.Active, pack.Status);
    }

    [Fact]
    public void Only_a_system_pack_with_access_granted_can_be_granted()
    {
        var granted = Pack.CreateSystem(Guid.NewGuid(), "aws", "AWS", null, PackAccess.Granted, 1, [], Clock).Value!;
        var free = System();
        var mine = Pack.CreateForUser(Guid.NewGuid(), "mine", "Mine", null, [], Clock).Value!;
        var user = Guid.NewGuid();

        Assert.True(PackGrant.Create(granted, user, PackGrantSource.Purchase, null, Clock).IsSuccess);
        Assert.False(PackGrant.Create(free, user, PackGrantSource.Admin, null, Clock).IsSuccess);
        Assert.False(PackGrant.Create(mine, user, PackGrantSource.Admin, null, Clock).IsSuccess);
    }

    [Fact]
    public void A_grant_ending_in_the_past_is_refused_and_one_ending_later_is_active_until_then()
    {
        var pack = Pack.CreateSystem(Guid.NewGuid(), "aws", "AWS", null, PackAccess.Granted, 1, [], Clock).Value!;
        var now = Clock.GetUtcNow();

        Assert.False(PackGrant.Create(pack, Guid.NewGuid(), PackGrantSource.Purchase, now.AddDays(-1), Clock).IsSuccess);
        var grant = PackGrant.Create(pack, Guid.NewGuid(), PackGrantSource.Purchase, now.AddDays(30), Clock).Value!;
        Assert.True(grant.IsActive(now.AddDays(29)));
        Assert.False(grant.IsActive(now.AddDays(31)));

        Assert.Null(grant.Renew(PackGrantSource.Admin, null, Clock));
        Assert.True(grant.IsActive(now.AddYears(10)));
    }

    [Fact]
    public void Every_template_in_a_system_pack_is_a_valid_board()
    {
        var types = new BoardItemTypes(BoardItemTypes.BuiltIn);
        var templates = SystemPackFiles.Load().SelectMany(f => f.Specs()).Where(s => s.Kind == PackItemKind.Template).ToList();
        Assert.NotEmpty(templates);
        Assert.All(templates, t =>
        {
            var parsed = BoardDocument.Parse(t.Data, types);
            Assert.True(parsed.IsSuccess, $"{t.Key}: {(parsed.IsSuccess ? "" : parsed.Errors[0].Message)}");
        });
    }
}

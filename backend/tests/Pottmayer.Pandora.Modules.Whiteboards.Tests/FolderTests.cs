using Pottmayer.Pandora.Modules.Whiteboards.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Errors;
using Xunit;

namespace Pottmayer.Pandora.Modules.Whiteboards.Tests;

public sealed class FolderTests
{
    private static readonly Guid User = Guid.NewGuid();
    private static readonly TimeProvider Time = TimeProvider.System;

    private static Folder Make(string name, Folder? parent = null) => Folder.Create(User, parent?.Id, name, Time).Value!;

    [Fact]
    public void A_folder_cannot_go_inside_itself_or_its_own_subfolders()
    {
        var work = Make("Work");
        var client = Make("Client", work);
        var drafts = Make("Drafts", client);
        var home = Make("Home");
        Folder[] all = [work, client, drafts, home];

        Assert.Equal(BoardErrors.FolderCycle.Message, work.MoveTo(work.Id, all)!.Message);
        Assert.Equal(BoardErrors.FolderCycle.Message, work.MoveTo(drafts.Id, all)!.Message);
        Assert.Null(drafts.MoveTo(home.Id, all));
        Assert.Equal(home.Id, drafts.ParentId);
        Assert.Null(client.MoveTo(null, all));
        Assert.Null(client.ParentId);
    }

    [Fact]
    public void Names_are_trimmed_and_checked()
    {
        Assert.Equal("Work", Make("  Work ").Name);
        Assert.True(Folder.Create(User, null, "  ", Time).IsFailure);
        Assert.NotNull(Make("x").Rename(new string('a', 101)));
    }
}

using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Projects.Domain.Errors;
using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;
using Xunit;

namespace Pottmayer.Pandora.Modules.Projects.Tests;

/// <summary>Changing a project's key keeps the old ones as aliases (ADR 0008).</summary>
public sealed class ProjectKeyTests
{
    private static readonly TimeProvider Clock = TimeProvider.System;

    private static Project New(string key) => Project.Create(key, "Pandora", null, ProcessTemplate.Basic, Guid.NewGuid(), Clock).Value!;

    [Fact]
    public void A_new_key_keeps_the_old_one_as_an_alias()
    {
        var project = New("PAN");

        Assert.Null(project.ChangeKey(" pdr ", Clock));

        Assert.Equal("PDR", project.Key);
        Assert.Equal(["PAN"], project.KeyAliases.Select(a => a.Key));
        Assert.True(project.Owns("pan"));
        Assert.True(project.Owns("PDR"));
        Assert.False(project.Owns("XYZ"));
    }

    [Fact]
    public void Going_back_to_an_old_key_takes_it_out_of_the_aliases()
    {
        var project = New("PAN");
        project.ChangeKey("PDR", Clock);
        project.ChangeKey("PZ1", Clock);

        project.ChangeKey("PAN", Clock);

        Assert.Equal("PAN", project.Key);
        Assert.Equal(["PDR", "PZ1"], project.KeyAliases.Select(a => a.Key).Order());
    }

    [Fact]
    public void The_same_key_changes_nothing_and_a_bad_one_is_refused()
    {
        var project = New("PAN");

        Assert.Null(project.ChangeKey("pan", Clock));
        Assert.Empty(project.KeyAliases);
        Assert.Equal(ProjectErrors.InvalidKey.Code, project.ChangeKey("1X", Clock)!.Code);
        Assert.Equal("PAN", project.Key);
    }
}

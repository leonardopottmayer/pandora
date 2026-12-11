using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;
using Xunit;

namespace Pottmayer.Pandora.Modules.Projects.Tests;

public sealed class RichTextTests
{
    [Theory]
    [InlineData("""{"version":1,"blocks":[]}""", true)]
    [InlineData("""{"blocks":"x"}""", false)]
    [InlineData("""[1,2]""", false)]
    [InlineData("not json", false)]
    public void IsValid_needs_an_object_with_a_blocks_list(string json, bool valid) =>
        Assert.Equal(valid, RichText.IsValid(json));

    [Fact]
    public void FromText_and_ToText_round_trip_headings_lists_and_paragraphs()
    {
        const string text = "# Goal\nSome context\n\n- first\n* second\n1. step";

        var json = RichText.FromText(text);

        Assert.True(RichText.IsValid(json));
        Assert.Equal("# Goal\nSome context\n- first\n- second\n1. step", RichText.ToText(json));
    }

    [Fact]
    public void ToText_of_nothing_or_garbage_is_empty()
    {
        Assert.Equal(string.Empty, RichText.ToText(null));
        Assert.Equal(string.Empty, RichText.ToText("{oops"));
    }
}

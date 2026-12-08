using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;
using Xunit;

namespace Pottmayer.Pandora.Modules.Projects.Tests;

public sealed class ItemKeyTests
{
    [Theory]
    [InlineData("PAN-12", "PAN", 12)]
    [InlineData(" pan-7 ", "PAN", 7)]
    public void TryParse_reads_project_key_and_number(string value, string project, int number) =>
        Assert.Equal(new ItemKey(project, number), ItemKey.TryParse(value));

    [Theory]
    [InlineData(null)]
    [InlineData("PAN")]
    [InlineData("PAN-0")]
    [InlineData("P-1")]
    [InlineData("1AB-3")]
    public void TryParse_rejects_bad_keys(string? value) => Assert.Null(ItemKey.TryParse(value));
}

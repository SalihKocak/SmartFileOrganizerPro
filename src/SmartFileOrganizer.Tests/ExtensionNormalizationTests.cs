using SmartFileOrganizer.Core.Services;
using SmartFileOrganizer.Core.Utils;

namespace SmartFileOrganizer.Tests;

public sealed class ExtensionNormalizationTests
{
    [Theory]
    [InlineData(".JPG", ".jpg")]
    [InlineData(" jpg ", ".jpg")]
    [InlineData("PDF", ".pdf")]
    [InlineData("", "")]
    [InlineData("   ", "")]
    public void ExtensionUtils_Normalizes(string input, string expected)
    {
        Assert.Equal(expected, ExtensionUtils.Normalize(input));
        Assert.Equal(expected, ConfigService.NormalizeExtension(input));
    }
}



using SmartFileOrganizer.Core.Utils;

namespace SmartFileOrganizer.Tests;

public sealed class DuplicateRenameTests
{
    [Fact]
    public void DuplicateNameResolver_AppendsCounter()
    {
        var reserved = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        bool Exists(string path) => string.Equals(path, "c:\\x\\file.txt", StringComparison.OrdinalIgnoreCase);

        var r1 = DuplicateNameResolver.Resolve("c:\\x\\file.txt", Exists, reserved);
        Assert.True(r1.WasRenamed);
        Assert.Equal("c:\\x\\file (1).txt", r1.FinalPath);

        var r2 = DuplicateNameResolver.Resolve("c:\\x\\file.txt", Exists, reserved);
        Assert.Equal("c:\\x\\file (2).txt", r2.FinalPath);
    }
}



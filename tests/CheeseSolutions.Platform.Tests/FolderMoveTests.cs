namespace CheeseSolutions.Platform.Tests;

public sealed class FolderMoveTests
{
    [Fact]
    public void Moves_everything_and_removes_the_empty_old_folder()
    {
        using var dir = new TempDir();
        Directory.CreateDirectory(dir["old/sub"]);
        File.WriteAllText(dir["old/settings.json"], "{}");
        File.WriteAllText(dir["old/sub/a.txt"], "a");

        var result = FolderMove.MoveOnce(dir["old"], dir["new/CheeseHub/App"]);

        Assert.True(result.Moved);
        Assert.Equal(dir["new/CheeseHub/App"], result.Folder);
        Assert.NotNull(result.Note);
        Assert.Equal("{}", File.ReadAllText(dir["new/CheeseHub/App/settings.json"]));
        Assert.Equal("a", File.ReadAllText(dir["new/CheeseHub/App/sub/a.txt"]));
        Assert.False(Directory.Exists(dir["old"]));
        Assert.False(Directory.Exists(dir["new/CheeseHub/App.moving"]));
    }

    [Fact]
    public void Named_entries_move_and_the_rest_stays()
    {
        using var dir = new TempDir();
        Directory.CreateDirectory(dir["old/recovery"]);
        Directory.CreateDirectory(dir["old/current"]);
        File.WriteAllText(dir["old/recovery/r.bak"], "r");

        var result = FolderMove.MoveOnce(dir["old"], dir["new"], ["recovery", "missing.db"]);

        Assert.True(result.Moved);
        Assert.True(File.Exists(dir["new/recovery/r.bak"]));
        Assert.True(Directory.Exists(dir["old/current"]));
    }

    [Fact]
    public void Nothing_happens_when_the_new_folder_exists()
    {
        using var dir = new TempDir();
        Directory.CreateDirectory(dir["old"]);
        File.WriteAllText(dir["old/a"], "a");
        Directory.CreateDirectory(dir["new"]);

        var result = FolderMove.MoveOnce(dir["old"], dir["new"]);

        Assert.False(result.Moved);
        Assert.Null(result.Note);
        Assert.True(File.Exists(dir["old/a"]));
    }

    [Fact]
    public void Nothing_happens_without_an_old_folder()
    {
        using var dir = new TempDir();
        var result = FolderMove.MoveOnce(dir["old"], dir["new"]);
        Assert.Equal(new FolderMoveResult(dir["new"], false, null), result);
        Assert.False(Directory.Exists(dir["new"]));
    }
}

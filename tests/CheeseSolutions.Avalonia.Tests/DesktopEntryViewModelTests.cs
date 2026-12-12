using CheeseSolutions.Platform;

namespace CheeseSolutions.Avalonia.Tests;

public sealed class DesktopEntryViewModelTests : IDisposable
{
    private static readonly byte[] Png = [0x89, (byte)'P', (byte)'N', (byte)'G'];
    private static readonly DesktopEntryInfo Info = new("io.github.CheeseSolutions.Demo", "io.github.CheeseSolutions.Demo.desktop",
        "Demo", "Demo app", "A demo", "Utility;", "demo;");

    private readonly string _home = Directory.CreateTempSubdirectory("cheese-entry-").FullName;
    private readonly List<string> _messages = [];

    public void Dispose() => Directory.Delete(_home, recursive: true);

    private DesktopEntryViewModel Create(string? appImage = "/apps/Demo.AppImage", Func<byte[]>? icon = null) =>
        new(Info, icon ?? (() => Png), m => _messages.Add(m), m => _messages.Add("error: " + m))
        {
            AppImagePath = appImage,
            DataHome = _home,
        };

    private string EntryFile => Path.Combine(_home, "applications", Info.FileName);

    [Fact]
    public void Without_an_AppImage_nothing_is_offered()
    {
        var vm = Create(appImage: null);
        Assert.False(vm.Check());
        Assert.Equal(DesktopEntryStatus.NotApplicable, vm.Status);
        Assert.False(vm.RegisterCommand.CanExecute(null));
        Assert.False(vm.Register());
    }

    [Fact]
    public void A_missing_entry_is_offered_and_added()
    {
        var vm = Create();
        var changed = new List<string?>();
        vm.PropertyChanged += (_, e) => changed.Add(e.PropertyName);
        Assert.True(vm.Check());
        Assert.Equal(DesktopEntryStatus.Missing, vm.Status);
        Assert.Equal("Add Demo to your applications menu?", vm.Prompt);
        Assert.Equal("Add", vm.ActionText);
        Assert.Contains(nameof(vm.CanRegister), changed);
        Assert.True(vm.RegisterCommand.CanExecute(null));

        vm.RegisterCommand.Execute(null);
        Assert.Equal(DesktopEntryStatus.Current, vm.Status);
        Assert.False(vm.CanRegister);
        Assert.Contains("Exec=/apps/Demo.AppImage %F", File.ReadAllText(EntryFile));
        Assert.Equal(Png, File.ReadAllBytes(Path.Combine(_home, "icons", "hicolor", "512x512", "apps", Info.AppId + ".png")));
        Assert.Equal(["Demo is in your applications menu."], _messages);
    }

    [Fact]
    public void An_entry_for_another_file_asks_to_point_it_here()
    {
        Assert.True(Create(appImage: "/old/Demo.AppImage").Register());
        var vm = Create();
        Assert.True(vm.Check());
        Assert.Equal(DesktopEntryStatus.Stale, vm.Status);
        Assert.Equal("The applications menu starts Demo from another file. Point it to this one?", vm.Prompt);
        Assert.Equal("Update", vm.ActionText);
    }

    [Fact]
    public void An_older_entry_for_this_file_is_rewritten_without_asking()
    {
        Assert.True(Create().Register());
        File.WriteAllText(EntryFile, File.ReadAllText(EntryFile).Replace("Comment=A demo", "Comment=Old text", StringComparison.Ordinal));
        _messages.Clear();

        var vm = Create();
        Assert.False(vm.Check());
        Assert.Equal(DesktopEntryStatus.Current, vm.Status);
        Assert.Contains("Comment=A demo", File.ReadAllText(EntryFile));
        Assert.Empty(_messages);
    }

    [Fact]
    public void A_failed_rewrite_keeps_the_offer_and_a_failed_add_says_why()
    {
        Assert.True(Create().Register());
        File.WriteAllText(EntryFile, File.ReadAllText(EntryFile).Replace("Comment=A demo", "Comment=Old text", StringComparison.Ordinal));
        _messages.Clear();

        var vm = Create(icon: () => throw new IOException("disk full"));
        Assert.True(vm.Check());
        Assert.Equal(DesktopEntryStatus.Outdated, vm.Status);
        Assert.Empty(_messages);

        Assert.False(vm.Register());
        Assert.Equal(["error: Could not add Demo to the applications menu: disk full"], _messages);
    }
}

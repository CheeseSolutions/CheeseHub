using System.Reflection;
using CheeseSolutions.Theme;

namespace CheeseTemplateApp.App;

/// <summary>CheeseTemplateApp's identity for the suite packages.</summary>
internal static class AppInfo
{
    public const string Name = "CheeseTemplateApp";

    /// <summary>The app id: desktop file, AppStream, macOS bundle, X11 WM_CLASS and Wayland app id.</summary>
    public const string Id = "io.github.CheeseSolutions.CheeseTemplateApp";

    public const string Repository = "CheeseSolutions/CheeseTemplateApp";

    /// <summary>The suite accent (ADR 0017): read colours from <see cref="Tokens"/> with it.</summary>
    public const SuiteAccent Accent = SuiteAccent.AccentPlaceholder;

    /// <summary>This build's version, without the commit the SDK appends.</summary>
    public static string Version { get; } =
        typeof(AppInfo).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion is { } v
            ? v.Split('+')[0]
            : "0.0.0";

    public static UpdaterOptions UpdaterOptions { get; } = new(Name, Repository, Version)
    {
        HowToUpdate = "This copy of CheeseTemplateApp is updated by its package manager; the AppImage and the Windows and macOS installs update themselves.",
    };
}

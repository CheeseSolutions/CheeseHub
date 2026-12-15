using System.CommandLine;
using System.Globalization;
using CheeseSolutions.Build.Changes;
using CheeseSolutions.Build.Doctor;
using CheeseSolutions.Build.Fleet;
using CheeseSolutions.Build.GitHub;
using CheeseSolutions.Build.Package;
using CheeseSolutions.Build.Packages;
using CheeseSolutions.Build.Publish;
using CheeseSolutions.Build.Readme;
using CheeseSolutions.Build.Sync;

namespace CheeseSolutions.Build;

/// <summary>Where a command runs and what it talks to; tests give their own.</summary>
internal sealed record CliContext(
    string Root,
    TextWriter Output,
    TextWriter Error,
    IProcessRunner Runner,
    TimeProvider Clock,
    string? HostOs = null,
    Func<string, string?>? Environment = null);

/// <summary>
/// The <c>cheese</c> command line (System.CommandLine). Exit codes for every command: 0 done, 1 a problem in the repo
/// or a failed step (on stderr), 2 a usage error. Commands other than doctor run in the repo root.
/// </summary>
internal static class Cli
{
    public static int Run(string[] args, CliContext context)
    {
        var result = Build(context).Parse(args);
        if (result.Errors.Count > 0)
        {
            foreach (var e in result.Errors)
            {
                context.Error.WriteLine(e.Message);
            }
            context.Error.WriteLine("See cheese --help, or cheese <command> --help.");
            return 2;
        }
        return result.Invoke(new InvocationConfiguration { Output = context.Output, Error = context.Error });
    }

    private static RootCommand Build(CliContext c)
    {
        var root = new RootCommand("The CheeseSolutions build tool (CheeseHub docs/guides/cheese-tool.md).");
        // --version is handled in Program.cs (the informational version without the commit); the subcommands' own
        // --version options are release versions.
        root.Options.Remove(root.Options.OfType<VersionOption>().Single());
        root.Subcommands.Add(Doctor(c));
        root.Subcommands.Add(Changes(c));
        root.Subcommands.Add(NextVersion(c));
        root.Subcommands.Add(Nightly(c));
        root.Subcommands.Add(Publish(c));
        root.Subcommands.Add(Package(c));
        root.Subcommands.Add(Manifests(c));
        root.Subcommands.Add(Sync(c));
        root.Subcommands.Add(ReadmeBlocksCommand(c));
        root.Subcommands.Add(RepoCommands(c));
        root.Subcommands.Add(PackagesCommands(c));
        root.Subcommands.Add(FlatpakCommands(c));
        root.Subcommands.Add(SiteCommands(c));
        root.Subcommands.Add(FleetCommands(c));
        return root;
    }

    private static Command Doctor(CliContext c)
    {
        var repo = new Argument<string?>("repo") { Description = "The app repo (default: the current folder).", Arity = ArgumentArity.ZeroOrOne };
        var format = new Option<string>("--format") { Description = "text or md (Markdown, for an assessment or a PR).", DefaultValueFactory = _ => "text" };
        format.AcceptOnlyFromAmong("text", "md");
        var strict = new Option<bool>("--strict") { Description = "Exit 1 when a finding is not excepted in cheese.json (app CI)." };
        var command = new Command("doctor", "Checks an app repo against the CheeseHub standards. Warn mode: exits 0 whatever it finds.") { repo, format, strict };
        command.SetAction(r =>
        {
            var path = Path.GetFullPath(r.GetValue(repo) ?? c.Root, c.Root);
            if (!File.Exists(Path.Combine(path, "global.json")) && !Directory.Exists(Path.Combine(path, ".git")))
            {
                c.Error.WriteLine($"cheese doctor: {path} is not a repo root (no global.json or .git).");
                return 2;
            }
            var report = Report.For(new Repo(path));
            c.Output.Write(r.GetValue(format) == "md" ? report.ToMarkdown() : report.ToText());
            return r.GetValue(strict) && report.Warnings.Count > 0 ? 1 : 0;
        });
        return command;
    }

    private static Command Changes(CliContext c)
    {
        var changes = new Command("changes", "Changelog fragments in changes/unreleased/ (versioning-changelog.md).");
        ChangesCommand Make() => new(c.Root, c.Output, c.Clock);

        var type = new Option<string>("--type") { Description = "What kind of change.", Required = true };
        type.AcceptOnlyFromAmong(Fragment.Types);
        var summary = new Option<string>("--summary") { Description = "The entry users read: one sentence.", Required = true };
        var slug = new Option<string?>("--slug") { Description = "The file name (default: from the summary)." };
        var breaking = new Option<bool>("--breaking") { Description = "A breaking change (major; minor before 1.0)." };
        var add = new Command("add", "Writes a fragment and prints its path.") { type, summary, slug, breaking };
        add.SetAction(r => Handle(c, "changes add", () => Make().Add(r.GetValue(type)!, r.GetValue(summary)!, r.GetValue(slug), r.GetValue(breaking))));
        changes.Subcommands.Add(add);

        var baseRef = new Option<string>("--base") { Description = "The commit the PR starts from, e.g. origin/main.", Required = true, HelpName = "ref" };
        var skip = new Option<bool>("--skip") { Description = "The PR has the no-changelog label: only check that fragments parse." };
        var check = new Command("check", "Fails when src/ changed since --base and no fragment was added (CI).") { baseRef, skip };
        check.SetAction(r => Handle(c, "changes check", () => Make().Check(r.GetValue(baseRef)!, r.GetValue(skip))));
        changes.Subcommands.Add(check);

        var preview = new Command("preview", "Prints the pending notes.");
        preview.SetAction(_ => Handle(c, "changes preview", () => Make().Preview()));
        changes.Subcommands.Add(preview);

        var version = new Option<string?>("--version") { Description = "Overrides the computed version; must be above the latest release.", HelpName = "x.y.z" };
        var date = new Option<string?>("--date") { Description = "The release date (default: today, UTC).", HelpName = "yyyy-mm-dd" };
        var release = new Command("release", "Prepends the next version's section to CHANGELOG.md, deletes the fragments and prints the version.") { version, date };
        release.SetAction(r => Handle(c, "changes release", () =>
        {
            DateOnly? day = null;
            if (r.GetValue(date) is { } d)
            {
                day = DateOnly.TryParseExact(d, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed)
                    ? parsed
                    : throw new CommandException($"--date '{d}' is not yyyy-mm-dd.");
            }
            Make().Release(r.GetValue(version), day);
        }));
        changes.Subcommands.Add(release);

        var of = new Argument<string?>("version") { Description = "The version (default: the newest).", Arity = ArgumentArity.ZeroOrOne };
        var notes = new Command("notes", "Prints a version's CHANGELOG.md section: the release notes.") { of };
        notes.SetAction(r => Handle(c, "changes notes", () => Make().Notes(r.GetValue(of))));
        changes.Subcommands.Add(notes);
        return changes;
    }

    private static Command NextVersion(CliContext c)
    {
        var nightly = new Option<bool>("--nightly") { Description = "X.Y.Z-nightly.YYYYMMDD[.N] instead." };
        var changelog = new Option<bool>("--changelog") { Description = "The newest CHANGELOG.md section's version if it has no tag yet, else nothing (a merged release PR)." };
        var command = new Command("version", "Prints the next stable version: the latest vX.Y.Z tag bumped by the fragments.") { nightly, changelog };
        command.Validators.Add(r =>
        {
            if (r.GetValue(nightly) && r.GetValue(changelog))
            {
                r.AddError("--nightly and --changelog exclude each other.");
            }
        });
        command.SetAction(r => Handle(c, "version", () => new ChangesCommand(c.Root, c.Output, c.Clock).Version(r.GetValue(nightly), r.GetValue(changelog))));
        return command;
    }

    private static Command Nightly(CliContext c)
    {
        var keep = new Option<int>("--keep") { Description = "How many nightlies to keep, counting a new one.", DefaultValueFactory = _ => 14, HelpName = "n" };
        var notes = new Option<string?>("--notes") { Description = "Write the nightly's release notes to this file.", HelpName = "file" };
        var command = new Command("nightly", "Prints due=, version=, prune= and reason= for a nightly build (the workflow publishes and prunes).") { keep, notes };
        command.SetAction(r => Handle(c, "nightly", () => new NightlyCommand(c.Root, c.Output, c.Clock).Run(r.GetValue(keep), r.GetValue(notes))));
        return command;
    }

    private static Command Publish(CliContext c)
    {
        var rid = Rid();
        var version = new Option<string?>("--version") { Description = "The app version (-p:Version).", HelpName = "x.y.z" };
        var output = Output("artifacts/publish/<rid>/");
        var distro = new Option<bool>("--distro") { Description = "Add cheese.json's distroProperties (builds a package manager updates); default folder <rid>-distro." };
        var command = new Command("publish", "dotnet publish of cheese.json's app.project for a RID, then its size budget (sizeBudgetMB).") { rid, version, output, distro };
        command.SetAction(r => Handle(c, "publish", () =>
            new PublishCommand(c.Root, c.Output, c.Runner).Publish(r.GetValue(rid)!, r.GetValue(version), r.GetValue(output), r.GetValue(distro))));
        return command;
    }

    private static Command Package(CliContext c)
    {
        var rid = Rid();
        var version = new Option<string>("--version") { Description = "The release version.", Required = true, HelpName = "x.y.z" };
        var notes = new Option<string?>("--notes") { Description = "The release notes (Markdown), shown as What's new.", HelpName = "file" };
        var previous = new Option<string?>("--previous") { Description = "The channel's last release (vpk download github), for a delta.", HelpName = "dir" };
        var output = Output("artifacts/package/<rid>/");
        var command = new Command("package", "Builds every format of a RID on its own OS into <output>/releases/ (packaging-distribution.md).") { rid, version, notes, previous, output };
        command.SetAction(r => Handle(c, "package", () =>
            new PackageCommand(c.Root, c.Output, c.Runner, c.HostOs, c.Environment)
                .Package(r.GetValue(rid)!, r.GetValue(version)!, r.GetValue(notes), r.GetValue(previous), r.GetValue(output))));
        return command;
    }

    private static Command Manifests(CliContext c)
    {
        var dir = new Argument<string>("dir") { Description = "The folder with every RID's release files." };
        var version = new Option<string>("--version") { Description = "The release version.", Required = true, HelpName = "x.y.z" };
        var allowMissing = new Option<bool>("--allow-missing") { Description = "Leave a checksum whose file is missing (a local build of one OS)." };
        var command = new Command("manifests", "Fills packaging/**/*.in with the version and checksums into <dir>/manifests/.") { dir, version, allowMissing };
        command.SetAction(r => Handle(c, "manifests", () =>
            new ManifestsCommand(c.Root, c.Output, c.Runner, c.Clock).Fill(r.GetValue(version)!, r.GetValue(dir)!, r.GetValue(allowMissing))));
        return command;
    }

    private static Command Sync(CliContext c) =>
        Writer(c, "sync", "Writes the hub-owned files (.editorconfig, .gitattributes, dco.yml, community files); cheese.json exceptions are left alone.",
            (root, check) => new SyncCommand(root, c.Output).Run(check), "file(s) differ from the hub; run cheese sync.");

    private static Command RepoCommands(CliContext c)
    {
        var isPublic = new Option<bool>("--public") { Description = "Make the GitHub repo public (default: private)." };
        var local = new Option<bool>("--local") { Description = "Only the local repo and its first commit; no GitHub repo." };
        var create = new Command("create", "Makes the local repo and first commit if missing, then CheeseSolutions/<App> on GitHub with the suite settings, main pushed.") { isPublic, local };
        create.SetAction(r => Handle(c, "repo create", () => new RepoCommand(c.Root, c.Output, c.Runner).Create(r.GetValue(isPublic), r.GetValue(local))));

        var exclude = new Option<string[]>("--exclude") { Description = "Leave out required checks whose name contains this (repeatable), e.g. macos.", HelpName = "text", DefaultValueFactory = _ => [] };
        var protect = new Command("protect", "Private vulnerability reporting and branch protection on main, requiring the jobs of the last green CI run plus dco (public repos).") { exclude };
        protect.SetAction(r => Handle(c, "repo protect", () => new RepoCommand(c.Root, c.Output, c.Runner).Protect(r.GetValue(exclude)!)));

        var check = new Command("check", "Compares the GitHub repo's settings with docs/guides/repo-settings.md; exit 1 when one differs.");
        check.SetAction(r =>
        {
            var matches = false;
            var code = Handle(c, "repo check", () => matches = new RepoCommand(c.Root, c.Output, c.Runner).Check());
            return code == 0 && !matches ? 1 : code;
        });

        return new Command("repo", "The app's GitHub repo and its settings, through the GitHub CLI (docs/guides/repo-settings.md).") { create, protect, check };
    }

    private static Command PackagesCommands(CliContext c)
    {
        Option<string?> Fleet() => new("--fleet") { Description = $"A local fleet.json (default: {PackagesCommand.DefaultFleet}'s, through gh).", HelpName = "file" };
        Option<string> Site() => new("--site") { Description = "The site's public URL.", DefaultValueFactory = _ => PackagesCommand.DefaultSite, HelpName = "url" };
        PackagesCommand Command() => new(c.Root, c.Output, c.Error, c.Runner, c.Environment ?? System.Environment.GetEnvironmentVariable);

        var fleet = Fleet();
        var site = Site();
        var check = new Command("check", "Prints changed=true|false: the apps' newest stable releases against the live site's state.json.") { fleet, site };
        check.SetAction(r => Handle(c, "packages check", () => Command().Check(r.GetValue(fleet), r.GetValue(site)!)));

        var buildFleet = Fleet();
        var buildSite = Site();
        var key = new Option<string>("--key") { Description = $"The signing key's fingerprint (in the gpg keyring; passphrase from {PackagesCommand.PassphraseVariable}).", Required = true, HelpName = "fingerprint" };
        var output = new Option<string>("--output", "-o") { Description = "The folder for the site; must be new or empty.", Required = true, HelpName = "dir" };
        var build = new Command("build", "Downloads the apps' newest stable .deb/.rpm files and writes the signed apt/dnf site (ADR 0020).") { buildFleet, buildSite, key, output };
        build.SetAction(r => Handle(c, "packages build", () =>
            Command().Build(r.GetValue(buildFleet), r.GetValue(buildSite)!, r.GetValue(key)!, r.GetValue(output)!)));

        return new Command("packages", "The signed apt/dnf repository of CheeseSolutions/packages (ADR 0020).") { check, build };
    }

    private static Command SiteCommands(CliContext c)
    {
        var fleet = new Option<string?>("--fleet") { Description = $"A local fleet.json (default: {PackagesCommand.DefaultFleet}'s, through gh).", HelpName = "file" };
        var output = new Option<string>("--output", "-o") { Description = "The folder for the site; must be new or empty.", Required = true, HelpName = "dir" };
        var build = new Command("build", "Writes the download page: every app's newest stable release and its install options, the visitor's platform first.") { fleet, output };
        build.SetAction(r => Handle(c, "site build", () => new CheeseSolutions.Build.Site.SiteCommand(c.Root, c.Output, c.Runner).Build(r.GetValue(fleet), r.GetValue(output)!)));
        return new Command("site", "The suite's download page, cheesesolutions.github.io.") { build };
    }

    private static Command FleetCommands(CliContext c)
    {
        Option<string?> FleetFile() => new("--fleet") { Description = "The fleet.json (default: the one in the current folder, the hub).", HelpName = "file" };
        Option<string[]> Only() => new("--app") { Description = "Only this app (repeatable; also reaches an on-hold app).", HelpName = "name", DefaultValueFactory = _ => [] };
        FleetCommand Make() => new(c.Root, c.Output, c.Runner);
        IReadOnlyList<FleetApp> Apps(ParseResult r, Option<string?> fleet, Option<string[]> only) => FleetCommand.Apps(c.Root, r.GetValue(fleet), r.GetValue(only)!);

        int Checked(string name, Func<bool> action)
        {
            var ok = true;
            var code = Handle(c, name, () => ok = action());
            return code == 0 && !ok ? 1 : code;
        }

        var cloneFleet = FleetFile();
        var cloneOnly = Only();
        var clone = new Command("clone", "Clones every app that has no folder at its fleet.json localPath (gh repo clone).") { cloneFleet, cloneOnly };
        clone.SetAction(r => Checked("fleet clone", () => Make().Clone(Apps(r, cloneFleet, cloneOnly))));

        var statusFleet = FleetFile();
        var statusOnly = Only();
        var fetch = new Option<bool>("--fetch") { Description = "git fetch origin first, so ahead/behind is current." };
        var noPrs = new Option<bool>("--no-prs") { Description = "Skip the open PRs (no GitHub calls)." };
        var status = new Command("status", "One line per app: branch, uncommitted changes, ahead/behind, hub pins (MIXED when out of lockstep), open PRs.") { statusFleet, statusOnly, fetch, noPrs };
        status.SetAction(r => Handle(c, "fleet status", () => Make().Status(Apps(r, statusFleet, statusOnly), r.GetValue(fetch), !r.GetValue(noPrs))));

        var runFleet = FleetFile();
        var runOnly = Only();
        var command = new Argument<string[]>("command") { Description = "The program and its arguments; put them after --.", Arity = ArgumentArity.OneOrMore };
        var run = new Command("run", "Runs a command in each app's folder, e.g. cheese fleet run -- dotnet cheese doctor. Exit 1 when it failed anywhere.") { runFleet, runOnly, command };
        run.SetAction(r => Checked("fleet run", () => Make().Run(Apps(r, runFleet, runOnly), r.GetValue(command)!)));

        var prFleet = FleetFile();
        var prOnly = Only();
        var branch = new Option<string>("--branch") { Description = "The branch to create in each app.", Required = true, HelpName = "name" };
        var title = new Option<string>("--title") { Description = "The PR title, also the commit subject.", Required = true, HelpName = "text" };
        var body = new Option<string?>("--body-file") { Description = "The PR body (Markdown), also the commit body.", HelpName = "file" };
        var baseBranch = new Option<string>("--base") { Description = "The branch the changes sit on and the PR targets.", DefaultValueFactory = _ => "main", HelpName = "branch" };
        var trailer = new Option<string[]>("--trailer") { Description = "A commit trailer (repeatable), e.g. \"Co-Authored-By: …\". The sign-off is always added.", HelpName = "text", DefaultValueFactory = _ => [] };
        var include = new Option<string[]>("--include") { Description = "An untracked file or folder to commit (repeatable). An app with any other untracked file is skipped.", HelpName = "path", DefaultValueFactory = _ => [] };
        var pr = new Command("pr", "In each app with uncommitted changes on --base: a branch, one signed-off commit (tracked changes and the --include files), push to origin, gh pr create. Never merges.") { prFleet, prOnly, branch, title, body, baseBranch, trailer, include };
        pr.SetAction(r => Checked("fleet pr", () =>
            Make().Pr(Apps(r, prFleet, prOnly), r.GetValue(branch)!, r.GetValue(title)!, r.GetValue(body), r.GetValue(baseBranch)!, r.GetValue(trailer)!, r.GetValue(include)!)));

        return new Command("fleet", "One action across every app of the hub's fleet.json (on-hold apps left out), run from the hub (ADR 0023).") { clone, status, run, pr };
    }

    private static Command FlatpakCommands(CliContext c)
    {
        Option<string?> Fleet() => new("--fleet") { Description = $"A local fleet.json (default: {PackagesCommand.DefaultFleet}'s, through gh).", HelpName = "file" };
        Option<string> Site() => new("--site") { Description = "The site's public URL.", DefaultValueFactory = _ => FlatpakCommand.DefaultSite, HelpName = "url" };
        FlatpakCommand Command() => new(c.Root, c.Output, c.Error, c.Runner, c.Environment ?? System.Environment.GetEnvironmentVariable);

        var fleet = Fleet();
        var site = Site();
        var check = new Command("check", "Prints changed=true|false: the newest stable releases of the apps with a Flatpak template against the live state.json.") { fleet, site };
        check.SetAction(r => Handle(c, "flatpak check", () => Command().Check(r.GetValue(fleet), r.GetValue(site)!)));

        var buildFleet = Fleet();
        var arch = new Option<string>("--arch") { Description = "x86_64 or aarch64 (the machine's own).", Required = true, HelpName = "arch" };
        var repo = new Option<string>("--repo") { Description = "The OSTree repo to export into (created if missing).", Required = true, HelpName = "dir" };
        var buildSite = Site();
        var all = new Option<bool>("--all") { Description = "Build every app, also those whose newest release is already live." };
        var build = new Command("build", "Builds each app's packaging/flatpak/<app-id>.yml.in, filled for its newest release, with flatpak-builder, when that release is not live yet.") { buildFleet, buildSite, arch, repo, all };
        build.SetAction(r => Handle(c, "flatpak build", () => Command().Build(r.GetValue(buildFleet), r.GetValue(buildSite)!, r.GetValue(arch)!, r.GetValue(repo)!, r.GetValue(all))));

        var publishFleet = Fleet();
        var publishSite = Site();
        var key = new Option<string>("--key") { Description = "The signing key's fingerprint (gpg-agent must have its passphrase).", Required = true, HelpName = "fingerprint" };
        var repos = new Option<string[]>("--repo") { Description = "A per-architecture repo from build (repeatable).", Required = true, HelpName = "dir", AllowMultipleArgumentsPerToken = false };
        var output = new Option<string>("--output", "-o") { Description = "The folder for the site; must be new or empty.", Required = true, HelpName = "dir" };
        var failures = new Option<string?>("--failures") { Description = "Writes one line per app whose new release was not published (empty: none).", HelpName = "file" };
        var publish = new Command("publish", "Merges the new builds with the live ones of the other apps, signs, and writes the site (.flatpakrepo, .flatpakref files, key, index).") { publishFleet, publishSite, key, repos, output, failures };
        publish.SetAction(r => Handle(c, "flatpak publish", () =>
            Command().Publish(r.GetValue(publishFleet), r.GetValue(publishSite)!, r.GetValue(key)!, r.GetValue(repos)!, r.GetValue(output)!, r.GetValue(failures))));

        return new Command("flatpak", "The signed Flatpak repository of CheeseSolutions/flatpak (ADR 0021).") { check, build, publish };
    }

    private static Command ReadmeBlocksCommand(CliContext c) =>
        Writer(c, "readme", "Regenerates README.md's cheese:badges, cheese:install and cheese:footer blocks.",
            (root, check) => new ReadmeCommand(root, c.Output).Run(check), "README.md block(s) are out of date; run cheese readme.");

    /// <summary>A command that writes files in [repo], or with --check only reports and exits 1 when one would change.</summary>
    private static Command Writer(CliContext c, string name, string description, Func<string, bool, bool> run, string stale)
    {
        var repo = new Argument<string?>("repo") { Description = "The app repo (default: the current folder).", Arity = ArgumentArity.ZeroOrOne };
        var check = new Option<bool>("--check") { Description = "Write nothing; exit 1 when something would change." };
        var command = new Command(name, description) { repo, check };
        command.SetAction(r =>
        {
            var path = Path.GetFullPath(r.GetValue(repo) ?? c.Root, c.Root);
            if (!File.Exists(Path.Combine(path, "global.json")) && !Directory.Exists(Path.Combine(path, ".git")))
            {
                c.Error.WriteLine($"cheese {name}: {path} is not a repo root (no global.json or .git).");
                return 2;
            }
            var differs = false;
            var code = Handle(c, name, () => differs = run(path, r.GetValue(check)));
            if (code == 0 && differs && r.GetValue(check))
            {
                c.Error.WriteLine($"cheese {name}: {stale}");
                return 1;
            }
            return code;
        });
        return command;
    }

    private static Option<string> Rid() => new("--runtime", "-r") { Description = "The RID, one of cheese.json's rids.", Required = true, HelpName = "rid" };

    private static Option<string?> Output(string folder) =>
        new("--output", "-o") { Description = $"The folder (default: {folder}, emptied first); must be new or empty.", HelpName = "dir" };

    private static int Handle(CliContext c, string name, Action action)
    {
        try
        {
            action();
            return 0;
        }
        catch (CommandException e)
        {
            c.Error.WriteLine($"cheese {name}: {e.Message}");
            return 1;
        }
    }
}

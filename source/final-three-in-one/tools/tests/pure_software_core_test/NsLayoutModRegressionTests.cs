// Fork addition (2026-12-17, DeepSeek ds1214): offline regression for the standalone
// ns布局mod catalog, Silent Hill f package integrity and the generalized
// Phantom-Blade-Zero install/uninstall engine.
using System.Security.Cryptography;
using System.Text;
using System.IO;
using Y700Switch2V60Viiper;

internal static class NsLayoutModRegressionTests
{
    public static void Run(Action<bool, string> check, string output)
    {
        string root = Path.Combine(output, "nsmod-regressions 中文 空格");
        Directory.CreateDirectory(root);
        var package = NsLayoutModPackageLoader.LoadSilentHillF();
        check(package.Manifest.TestedGameExeSha256 == "f9b9ba65be6599d636ddaeeb7f4e27af1cd3f7531925336b9a3858584bd6d177" &&
              package.Manifest.TestedGameUtocSha256 == "2bae2c13f696df7a804da397a93f29dc8a7628f6d697f7bb3868c2def1136ccb",
            "Silent Hill f package pins the inspected game executable and container identities");
        // Disposable fixtures use their own identities. The production package
        // above remains pinned to the inspected game; no version check is bypassed
        // against an installed game.
        const string fixtureExe = "fixture game executable";
        const string fixtureUtoc = "fixture original utoc";
        package.Manifest.TestedGameExeSha256 = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(fixtureExe)));
        package.Manifest.TestedGameUtocSha256 = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(fixtureUtoc)));
        check(GameModProfiles.All.Count == 2 &&
              GameModProfiles.All[0].Key == "PBZ" &&
              GameModProfiles.All[1].Key == "SHf" &&
              GameModProfiles.SilentHillF.DisplayName == "SILENT HILL f" &&
              GameModProfiles.SilentHillF.SteamAppId == "2947440",
            "ns布局mod catalog keeps the existing PBZ game and adds the supplied SILENT HILL f profile");
        check(package.Manifest.Version == "v1.3-wheel-align" && package.PatchFileNames.Count == 3 &&
              package.PatchFileNames.SequenceEqual(GameModProfiles.SilentHillF.FileNames) &&
              package.Manifest.Files.All(file => file.Length is > 0 and < 16777216 && file.Sha256.Length == 64),
            "Silent Hill f package manifest carries the three original hashed files");
        foreach (string name in package.PatchFileNames)
        {
            string actual = Convert.ToHexString(SHA256.HashData(package.GetFileBytes(name)));
            check(actual.Equals(package.Manifest.Files.Single(file => file.Name == name).Sha256, StringComparison.OrdinalIgnoreCase),
                "embedded SHf NS layout file hash matches manifest " + name);
        }
        check(package.GetFileBytes("SHf-NSLayout_P.pak").Length == 347 &&
              package.GetFileBytes("SHf-NSLayout_P.ucas").Length == 685188 &&
              package.GetFileBytes("SHf-NSLayout_P.utoc").Length == 974,
            "embedded Silent Hill f payload keeps original sizes");

        string wrongGame = Path.Combine(root, "FakeSilentHill2");
        Directory.CreateDirectory(Path.Combine(wrongGame, "SHProto", "Content", "Paks"));
        File.WriteAllText(Path.Combine(wrongGame, "SHProto.exe"), "wrong game, not SHf");
        check(GameGlyphPatchService.NormalizeGameRoot(wrongGame, GameModProfiles.SilentHillF) == null &&
              GameGlyphPatchService.NormalizeGameRoot(wrongGame) == null,
            "Silent Hill 2 and other folders without the matching game marker are not misidentified");

        string game = MakeGame(root, "FixtureGame");
        var service = new GameGlyphPatchService(package,
            Path.Combine(root, "state-basic"), _ => false, () => [], profile: GameModProfiles.SilentHillF);
        check(GameGlyphPatchService.NormalizeGameRoot(game, GameModProfiles.SilentHillF) == game &&
              GameGlyphPatchService.NormalizeGameRoot(Path.Combine(game, "SHf.exe"), GameModProfiles.SilentHillF) == game,
            "SHf game root and executable normalize to the same installation root");
        var before = service.InspectAsync(game).GetAwaiter().GetResult();
        check(before.Status == GameGlyphPatchStatus.NotInstalled && before.CanInstall && !before.CanRestore &&
              before.GameRoot == game && before.ExpectedPatchVersion == "v1.3-wheel-align" &&
              before.VersionMatches && before.CompatibilityDetail.Contains("已验证的游戏版本"),
            "valid SHf installation is detected as ready to install before any ~mods files exist: " + before);
        var installed = service.ApplyAsync(game).GetAwaiter().GetResult();
        string target = Path.Combine(game, "SHf", "Content", "Paks", "~mods");
        check(installed.Success && Directory.Exists(target) &&
              package.PatchFileNames.All(name => File.Exists(Path.Combine(target, name))),
            "supplied SHf package installs through the original transactional engine");
        check(package.PatchFileNames.All(name => File.ReadAllBytes(Path.Combine(target, name))
                .SequenceEqual(package.GetFileBytes(name))),
            "installed SHf files are byte-for-byte the validated embedded payload");
        check(installed.Snapshot.Status == GameGlyphPatchStatus.Installed &&
              installed.Snapshot.InstalledPatchVersion == "v1.3-wheel-align" &&
              installed.Snapshot.CanRestore && !installed.Snapshot.CanInstall,
            "inspection after install reports installed v1.3 and offers uninstall");
        check(Directory.GetFiles(Path.Combine(game, "SHf", "Content", "Paks")).All(path =>
                Path.GetFileName(path) is "global.utoc" or "global.ucas" or "SHf-Windows.utoc"),
            "install creates only ~mods files and never adds or edits original Paks files");
        var idempotent = service.ApplyAsync(game).GetAwaiter().GetResult();
        check(idempotent.Success && idempotent.Message.Contains("已安装") &&
              package.PatchFileNames.All(name => File.ReadAllBytes(Path.Combine(target, name))
                  .SequenceEqual(package.GetFileBytes(name))),
            "applying the same installed payload is an idempotent success");
        check(service.RestoreAsync(game).GetAwaiter().GetResult().Success && !Directory.Exists(target),
            "uninstall removes the three mod files and then removes the empty ~mods directory");
        check(Directory.GetFiles(Path.Combine(game, "SHf", "Content", "Paks")).All(path =>
                Path.GetFileName(path) is "global.utoc" or "global.ucas" or "SHf-Windows.utoc"),
            "uninstall never touches original game Paks files");

        string otherRoot = Path.Combine(root, "KeepOtherMods");
        string otherGame = MakeGame(otherRoot, "Game");
        var otherService = new GameGlyphPatchService(package,
            Path.Combine(otherRoot, "state"), _ => false, () => [], profile: GameModProfiles.SilentHillF);
        otherService.ApplyAsync(otherGame).GetAwaiter().GetResult();
        string otherTarget = Path.Combine(otherGame, "SHf", "Content", "Paks", "~mods");
        string foreign = Path.Combine(otherTarget, "OtherMod_P.pak");
        File.WriteAllText(foreign, "other mod stays");
        var otherRestore = otherService.RestoreAsync(otherGame).GetAwaiter().GetResult();
        check(otherRestore.Success && Directory.Exists(otherTarget) && File.Exists(foreign) &&
              package.PatchFileNames.All(name => !File.Exists(Path.Combine(otherTarget, name))),
            "uninstall preserves other mods and keeps a non-empty ~mods directory");

        string conflictRoot = Path.Combine(root, "Conflict");
        string conflictGame = MakeGame(conflictRoot, "Game");
        string conflictTarget = Path.Combine(conflictGame, "SHf", "Content", "Paks", "~mods");
        Directory.CreateDirectory(conflictTarget);
        string occupied = Path.Combine(conflictTarget, "SHf-NSLayout_P.pak");
        byte[] foreignBytes = Encoding.UTF8.GetBytes("not the supplied mod");
        File.WriteAllBytes(occupied, foreignBytes);
        var conflictService = new GameGlyphPatchService(package,
            Path.Combine(conflictRoot, "state"), _ => false, () => [], profile: GameModProfiles.SilentHillF);
        var conflict = conflictService.InspectAsync(conflictGame).GetAwaiter().GetResult();
        check(conflict.Status == GameGlyphPatchStatus.Conflict && !conflict.CanInstall && !conflict.CanRestore,
            "same-name foreign mod content is reported as conflict");
        check(!conflictService.ApplyAsync(conflictGame).GetAwaiter().GetResult().Success &&
              !conflictService.RestoreAsync(conflictGame).GetAwaiter().GetResult().Success &&
              File.ReadAllBytes(occupied).SequenceEqual(foreignBytes) &&
              !File.Exists(Path.Combine(conflictTarget, "SHf-NSLayout_P.ucas")),
            "conflict refuses both install and uninstall without overwriting or deleting foreign files");

        string partialRoot = Path.Combine(root, "Partial");
        string partialGame = MakeGame(partialRoot, "Game");
        var partialService = new GameGlyphPatchService(package,
            Path.Combine(partialRoot, "state"), _ => false, () => [], profile: GameModProfiles.SilentHillF);
        partialService.ApplyAsync(partialGame).GetAwaiter().GetResult();
        string partialTarget = Path.Combine(partialGame, "SHf", "Content", "Paks", "~mods");
        File.Delete(Path.Combine(partialTarget, "SHf-NSLayout_P.utoc"));
        var partial = partialService.InspectAsync(partialGame).GetAwaiter().GetResult();
        check(partial.Status == GameGlyphPatchStatus.Partial && partial.CanInstall && partial.CanRestore,
            "incomplete supplied-mod set is reported as repairable partial install");
        check(partialService.ApplyAsync(partialGame).GetAwaiter().GetResult().Success &&
              File.Exists(Path.Combine(partialTarget, "SHf-NSLayout_P.utoc")),
            "partial SHf install can be repaired by the same engine");
        check(partialService.RestoreAsync(partialGame).GetAwaiter().GetResult().Success && !Directory.Exists(partialTarget),
            "partial-install repair remains cleanly uninstallable");

        string busyRoot = Path.Combine(root, "Busy");
        string busyGame = MakeGame(busyRoot, "Game");
        var busyService = new GameGlyphPatchService(package,
            Path.Combine(busyRoot, "state"), _ => true, () => [], profile: GameModProfiles.SilentHillF);
        var busy = busyService.InspectAsync(busyGame).GetAwaiter().GetResult();
        check(busy.Status == GameGlyphPatchStatus.Busy && busy.GameRunning && !busy.CanInstall && !busy.CanRestore &&
              !busyService.ApplyAsync(busyGame).GetAwaiter().GetResult().Success &&
              !Directory.Exists(Path.Combine(busyGame, "SHf", "Content", "Paks", "~mods")),
            "running game blocks install before any target directory or file is created");

        string steamRoot = Path.Combine(root, "SteamFixture");
        string apps = Path.Combine(steamRoot, "steamapps");
        string discoveredGame = MakeGame(Path.Combine(apps, "common"), "SHfCustomInstallDir");
        Directory.CreateDirectory(apps);
        File.WriteAllText(Path.Combine(apps, "appmanifest_2947440.acf"),
            "\"AppState\" { \"appid\" \"2947440\" \"name\" \"SILENT HILL f\" \"installdir\" \"SHfCustomInstallDir\" }");
        string decoy = Path.Combine(apps, "common", "SILENT HILL 2");
        Directory.CreateDirectory(Path.Combine(decoy, "SHProto", "Content", "Paks"));
        File.WriteAllText(Path.Combine(decoy, "SHProto.exe"), "not SHf");
        File.WriteAllText(Path.Combine(apps, "appmanifest_2124490.acf"),
            "\"AppState\" { \"appid\" \"2124490\" \"name\" \"SILENT HILL 2\" \"installdir\" \"SILENT HILL 2\" }");
        var discoverService = new GameGlyphPatchService(package,
            Path.Combine(root, "state-discover"), _ => false, () => [steamRoot], profile: GameModProfiles.SilentHillF);
        var found = discoverService.DiscoverSteamInstallations();
        check(found.Count == 1 && found[0].GameRoot == discoveredGame &&
              found[0].DisplayName == "SILENT HILL f" && found[0].Source.Contains("Steam"),
            "Steam discovery finds SILENT HILL f by its manifest and does not confuse SILENT HILL 2");
    }

    private static string MakeGame(string parentRoot, string folder)
    {
        string game = Path.Combine(parentRoot, folder);
        string paks = Path.Combine(game, "SHf", "Content", "Paks");
        Directory.CreateDirectory(paks);
        File.WriteAllText(Path.Combine(game, "SHf.exe"), "fixture game executable");
        File.WriteAllText(Path.Combine(paks, "SHf-Windows.utoc"), "fixture original utoc");
        File.WriteAllText(Path.Combine(paks, "global.utoc"), "fixture original toc");
        File.WriteAllText(Path.Combine(paks, "global.ucas"), "fixture original ucas");
        return game;
    }
}

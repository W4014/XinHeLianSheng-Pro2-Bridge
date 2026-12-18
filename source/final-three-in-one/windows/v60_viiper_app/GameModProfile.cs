// Fork addition (2026-12-17, DeepSeek ds1214): profile registry for the standalone
// ns布局mod tab. Reuses the original Phantom Blade Zero patch engine for both
// the existing glyph patch and the supplied Silent Hill f NS Layout package.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;

namespace Y700Switch2V60Viiper;

public sealed class GameModProfile
{
    public required string Key { get; init; }
    public required string DisplayName { get; init; }
    public required string ModTitle { get; init; }
    public required string Summary { get; init; }
    public required string StateFolderRelative { get; init; }
    public required string[] FileNames { get; init; }
    public required string MarkerRelativePath { get; init; }
    public required string PaksRelativePath { get; init; }
    public string ModSubdirectory { get; init; } = "";
    public string CompatibilityUtocFileName { get; init; } = "";
    public string OverlayUtocAssetName { get; init; } = "";
    public required string[] RunningProcessNames { get; init; }
    public string SteamAppId { get; init; } = "";
    public required string[] SteamNameMarkers { get; init; }
    public required string[] SteamCommonFolderNames { get; init; }
    public bool VerifyGameCompatibility { get; init; }
    public required string ApplyButtonLabel { get; init; }
    public required string RestoreButtonLabel { get; init; }
    public string UpdateButtonLabel { get; init; } = "更新";
    public string TargetDirectory(string gameRoot) =>
        ModSubdirectory.Length == 0
            ? Path.Combine(gameRoot, PaksRelativePath)
            : Path.Combine(gameRoot, PaksRelativePath, ModSubdirectory);
}

public static class GameModProfiles
{
    public static readonly GameModProfile PhantomBladeZero = new()
    {
        Key = "PBZ",
        DisplayName = "影之刃零",
        ModTitle = "Pro2 按键图标 v0.3.0",
        Summary = "《影之刃零》在 PS5 模式下显示对应位置的 Pro2 键名，按键功能不变。只使用独立图标补丁，可随时恢复原图标。",
        StateFolderRelative = Path.Combine("game_glyphs", "PBZ"),
        FileNames = GameGlyphPatchPackage.FileNames.ToArray(),
        MarkerRelativePath = Path.Combine("platform", "steam", "PBZ.exe"),
        PaksRelativePath = Path.Combine("ProjectPBZ", "Content", "Paks"),
        ModSubdirectory = "",
        CompatibilityUtocFileName = "ProjectPBZ-Windows.utoc",
        OverlayUtocAssetName = "PRO2_PBZ_Glyphs_0_P.utoc",
        RunningProcessNames = ["PBZ"],
        SteamAppId = "4115450",
        SteamNameMarkers = ["Phantom Blade Zero", "PBZ"],
        SteamCommonFolderNames = ["PBZ", "Phantom Blade Zero", "PhantomBladeZero"],
        VerifyGameCompatibility = true,
        ApplyButtonLabel = "使用 Pro2 图标",
        RestoreButtonLabel = "恢复原图标",
        UpdateButtonLabel = "更新 Pro2 图标"
    };

    public static readonly GameModProfile SilentHillF = new()
    {
        Key = "SHf",
        DisplayName = "SILENT HILL f",
        ModTitle = "SHf NS 布局 MOD · v1.3 轮盘对齐修正版",
        Summary = "为《SILENT HILL f》启用 Nintendo Switch 布局提示：上 X、右 A、下 B、左 Y，已包含喝药轮盘对齐修正。仅安装到独立的 ~mods 目录，不修改游戏原文件。",
        StateFolderRelative = Path.Combine("ns_layout_mods", "SHf"),
        FileNames = ["SHf-NSLayout_P.pak", "SHf-NSLayout_P.ucas", "SHf-NSLayout_P.utoc"],
        MarkerRelativePath = "SHf.exe",
        PaksRelativePath = Path.Combine("SHf", "Content", "Paks"),
        ModSubdirectory = "~mods",
        CompatibilityUtocFileName = "SHf-Windows.utoc",
        OverlayUtocAssetName = "SHf-NSLayout_P.utoc",
        RunningProcessNames = ["SHf-Win64-Shipping", "SHf"],
        SteamAppId = "2947440",
        SteamNameMarkers = ["SILENT HILL f", "Silent Hill f"],
        SteamCommonFolderNames = ["SILENT HILL f", "Silent Hill f", "SHf"],
        VerifyGameCompatibility = true,
        ApplyButtonLabel = "安装 NS 布局 MOD",
        RestoreButtonLabel = "卸载 MOD",
        UpdateButtonLabel = "更新 NS 布局 MOD"
    };

    public static readonly IReadOnlyList<GameModProfile> All = [PhantomBladeZero, SilentHillF];
}

/// <summary>Loads the supplied, hash-pinned Silent Hill f package into the same
/// validated package representation used by the Phantom Blade Zero glyph patch.</summary>
public static class NsLayoutModPackageLoader
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    public static GameGlyphPatchPackage LoadSilentHillF(Assembly? assembly = null)
    {
        assembly ??= typeof(NsLayoutModPackageLoader).Assembly;
        using var stream = assembly.GetManifestResourceStream("Embedded.NsLayoutMod.SHf.Manifest") ??
            throw new InvalidDataException("程序未包含 SILENT HILL f NS 布局清单。");
        if (stream.Length > 131072) throw new InvalidDataException("NS 布局清单过大。");
        var manifest = JsonSerializer.Deserialize<GameGlyphPatchManifest>(stream, JsonOptions) ??
            throw new InvalidDataException("NS 布局清单无效。");
        var data = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
        foreach (var file in manifest.Files)
        {
            using var input = assembly.GetManifestResourceStream("Embedded.NsLayoutMod.SHf.File." + file.Name) ??
                throw new InvalidDataException("程序未包含 NS 布局文件：" + file.Name);
            if (input.Length > 16777216) throw new InvalidDataException("NS 布局文件过大：" + file.Name);
            using var buffer = new MemoryStream();
            input.CopyTo(buffer);
            data.Add(file.Name, buffer.ToArray());
        }
        return new GameGlyphPatchPackage(manifest, data, GameModProfiles.SilentHillF.FileNames);
    }
}

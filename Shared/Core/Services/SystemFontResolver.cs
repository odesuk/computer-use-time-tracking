using System.IO;
using PDFSharper.Fonts;

namespace ComputerUse.TimeTracking.Services;

/// <summary>
/// Supplies one sans-serif TrueType face to PDFSharper on Windows, macOS and Linux. PDFSharper has no
/// built-in font lookup.
/// </summary>
public sealed class SystemFontResolver : IFontResolver
{
    private const string RegularFace = "TrackerSans";
    private const string BoldFace = "TrackerSans-Bold";
    private static readonly object ConfigurationLock = new();
    private static bool _configured;

    // Empty folder on non-Windows, so File.Exists is false there.
    private static string WinFont(string file) => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), file);

    private static readonly string[] RegularCandidates =
    {
        WinFont("arial.ttf"),
        WinFont("segoeui.ttf"),
        "/System/Library/Fonts/Supplemental/Arial.ttf",
        "/Library/Fonts/Arial.ttf",
        "/usr/share/fonts/truetype/liberation/LiberationSans-Regular.ttf",
        "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf",
        "/usr/share/fonts/truetype/freefont/FreeSans.ttf"
    };

    private static readonly string[] BoldCandidates =
    {
        WinFont("arialbd.ttf"),
        WinFont("segoeuib.ttf"),
        "/System/Library/Fonts/Supplemental/Arial Bold.ttf",
        "/Library/Fonts/Arial Bold.ttf",
        "/usr/share/fonts/truetype/liberation/LiberationSans-Bold.ttf",
        "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf",
        "/usr/share/fonts/truetype/freefont/FreeSansBold.ttf"
    };

    private readonly string _regularPath;
    private readonly string? _boldPath;

    private SystemFontResolver(string regularPath, string? boldPath)
    {
        _regularPath = regularPath;
        _boldPath = boldPath;
    }

    public static void EnsureConfigured()
    {
        lock (ConfigurationLock)
        {
            if (_configured) return;
            string regular = RegularCandidates.FirstOrDefault(File.Exists)
                ?? throw new InvalidOperationException("No supported TrueType font was found for PDF reports.");
            GlobalFontSettings.FontResolver ??= new SystemFontResolver(regular, BoldCandidates.FirstOrDefault(File.Exists));
            _configured = true;
        }
    }

    public FontResolverInfo? ResolveTypeface(string familyName, bool isBold, bool isItalic)
    {
        // Every family maps to the one sans-serif face; bold falls back to simulation when missing.
        if (isBold && _boldPath != null) return new FontResolverInfo(BoldFace);
        return new FontResolverInfo(RegularFace, isBold, isItalic);
    }

    public byte[]? GetFont(string faceName) => faceName switch
    {
        BoldFace when _boldPath != null => File.ReadAllBytes(_boldPath),
        RegularFace => File.ReadAllBytes(_regularPath),
        _ => null
    };
}

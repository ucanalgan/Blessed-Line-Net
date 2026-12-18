using System.Windows;
using System.Windows.Media;

namespace BlessedLine.Desktop;

internal static class ThemeResources
{
    private static readonly Brush[] NetworkColors =
    [
        Paint(0x246299), Paint(0x79458E), Paint(0x8D580C), Paint(0x286B4B)
    ];

    internal static Brush? NetworkBrush(int color) =>
        color > 0 && color <= NetworkColors.Length && !SystemParameters.HighContrast ? NetworkColors[color - 1] : null;

    internal static ResourceDictionary Create(WindowStateData settings)
    {
        var aero = settings.Theme == "Win7";
        var theme = new ResourceDictionary
        {
            Source = new Uri(aero ? "/BlessedLine;component/Themes/Win7.xaml" : "/BlessedLine;component/Themes/XP.xaml", UriKind.Relative)
        };
        if (SystemParameters.HighContrast) return theme;
        switch ((aero, aero ? settings.AeroPalette : settings.XpPalette))
        {
            case (false, 1):
                SetPalette(theme, 0xEEF0DE, 0xF6F7ED, 0xBAC197, 0xB1B78D, 0x394B20, 0x37461E, 0x607241, 0xFFFFFF);
                break;
            case (false, 2):
                SetPalette(theme, 0xEBECF3, 0xF5F5FA, 0xC5C8D6, 0xACB1C7, 0x424A65, 0x3E4560, 0x657091, 0xFFFFFF);
                break;
            case (true, 1):
                SetPalette(theme, 0xE7EDF5, 0xF1F5FA, 0xB8CCDE, 0x829CB8, 0x294E73, 0x152943, 0x385A7B, 0xFFFFFF);
                break;
        }
        return theme;
    }

    private static void SetPalette(ResourceDictionary theme, int background, int alternate, int line, int edge,
        int accent, int captionStart, int captionEnd, int captionInk)
    {
        theme["Base"] = Paint(background);
        theme["Alternate"] = Paint(alternate);
        theme["Line"] = Paint(line);
        theme["Edge"] = Paint(edge);
        theme["Accent"] = Paint(accent);
        theme["CaptionInk"] = Paint(captionInk);
        var caption = new LinearGradientBrush(ColorOf(captionStart), ColorOf(captionEnd), 0);
        caption.Freeze();
        theme["CaptionBrush"] = caption;
    }

    private static SolidColorBrush Paint(int rgb)
    {
        var brush = new SolidColorBrush(ColorOf(rgb));
        brush.Freeze();
        return brush;
    }

    private static Color ColorOf(int rgb) => Color.FromRgb((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb);
}

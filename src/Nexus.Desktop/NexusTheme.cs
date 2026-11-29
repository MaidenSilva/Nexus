using Avalonia;
using Avalonia.Media;

namespace Nexus.Desktop;

public static class AppInfo
{
    public const string Version = "0.5.0";
}

/// <summary>Cores e pinceis do visual do Nexus (tema escuro vermelho/roxo). Fonte unica de cores.</summary>
public static class NexusTheme
{
    private static IBrush Solid(string hex) => new SolidColorBrush(Color.Parse(hex));

    private static IBrush Gradient(string from, string to, double x0 = 0, double y0 = 0.5, double x1 = 1, double y1 = 0.5)
    {
        var b = new LinearGradientBrush
        {
            StartPoint = new RelativePoint(x0, y0, RelativeUnit.Relative),
            EndPoint = new RelativePoint(x1, y1, RelativeUnit.Relative)
        };
        b.GradientStops.Add(new GradientStop(Color.Parse(from), 0));
        b.GradientStops.Add(new GradientStop(Color.Parse(to), 1));
        return b;
    }

    // Fundo e superficies
    public static readonly IBrush WindowBg = Gradient("#0B0710", "#1A0E1E", 0, 0, 1, 1);
    public static readonly IBrush CardBg = Solid("#1C1527");
    public static readonly IBrush CardBorder = Solid("#322646");
    public static readonly IBrush FooterBg = Solid("#120C19");
    public static readonly IBrush TableHeaderBg = Solid("#251C35");
    public static readonly IBrush RowBorder = Solid("#2A2038");
    public static readonly IBrush NavHover = Solid("#2A2038");
    public static readonly IBrush BannerBg = Gradient("#1C1527", "#4A1224");

    // Texto
    public static readonly IBrush Text = Solid("#F2EEF7");
    public static readonly IBrush Muted = Solid("#A79DB8");

    // Destaques
    public static readonly IBrush Accent = Solid("#E02A47");
    public static readonly IBrush AccentSoft = Solid("#99E02A47");
    public static readonly IBrush AccentGradient = Gradient("#E02A47", "#9E1230");
    public static readonly IBrush Purple = Solid("#7B3FBF");

    // Cartoes de indicadores
    public static readonly IBrush CardRedBg = Gradient("#3A1220", "#1C1527");
    public static readonly IBrush CardPurpleBg = Gradient("#2B1A4A", "#1C1527");
    public static readonly IBrush CardGreenBg = Gradient("#12301F", "#1C1527");
    public static readonly IBrush IconRedBg = Solid("#33E02A47");
    public static readonly IBrush IconPurpleBg = Solid("#337B3FBF");
    public static readonly IBrush IconGreenBg = Solid("#3322C55E");

    // Status
    public static readonly IBrush Green = Solid("#22C55E");
    public static readonly IBrush GreenBg = Solid("#1F22C55E");
    public static readonly IBrush GreenBorder = Solid("#6622C55E");
    public static readonly IBrush Red = Solid("#EF4444");
    public static readonly IBrush RedBg = Solid("#1FEF4444");
    public static readonly IBrush RedBorder = Solid("#66EF4444");
    public static readonly IBrush GrayBg = Solid("#1F9CA3AF");
    public static readonly IBrush GrayBorder = Solid("#669CA3AF");

    // Grafico de rosca
    public static readonly IBrush RingEmpty = Solid("#2A2038");
    public static readonly IBrush[] SegmentPalette =
    {
        Solid("#D7263D"), Solid("#7B3FBF"), Solid("#C9C3E0"),
        Solid("#2F9E8F"), Solid("#E0A030"), Solid("#5B6B8C")
    };
}

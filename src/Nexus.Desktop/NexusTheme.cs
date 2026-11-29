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
    public static readonly IBrush WindowBg = Gradient("#09060E", "#190B1C", 0, 0, 1, 1);
    public static readonly IBrush CardBg = Gradient("#1D1328", "#160F1E", 0, 0, 1, 1);
    public static readonly IBrush CardBorder = Solid("#332245");
    public static readonly IBrush FooterBg = Solid("#100A16");
    public static readonly IBrush TableHeaderBg = Solid("#231830");
    public static readonly IBrush RowBorder = Solid("#291C38");
    public static readonly IBrush NavHover = Solid("#281B36");
    public static readonly IBrush BannerBg = Gradient("#1A1124", "#4E1124", 0, 0.5, 1, 0.5);

    // Texto
    public static readonly IBrush Text = Solid("#F4EFFA");
    public static readonly IBrush Muted = Solid("#A699B8");

    // Destaques
    public static readonly IBrush Accent = Solid("#E5243B");
    public static readonly IBrush AccentSoft = Solid("#AAFF2E4C");
    public static readonly IBrush AccentGlow = Gradient("#E5243B", "#5C0E22", 0, 0, 1, 1);
    public static readonly IBrush AccentGradient = Gradient("#E8293E", "#8F1029", 0, 0, 1, 1);
    public static readonly IBrush Purple = Solid("#8B46D6");

    // Cartoes de indicadores
    public static readonly IBrush CardRedBg = Gradient("#421222", "#1B1224", 0, 0, 1, 1);
    public static readonly IBrush CardPurpleBg = Gradient("#2C1948", "#1B1224", 0, 0, 1, 1);
    public static readonly IBrush CardGreenBg = Gradient("#123320", "#1B1224", 0, 0, 1, 1);
    public static readonly IBrush IconRedBg = Solid("#38E5243B");
    public static readonly IBrush IconPurpleBg = Solid("#388B46D6");
    public static readonly IBrush IconGreenBg = Solid("#3822C55E");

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
        Solid("#D92338"), Solid("#7E38C8"), Solid("#C8C2DC"),
        Solid("#2F9E8F"), Solid("#E0A030"), Solid("#5B6B8C")
    };
}

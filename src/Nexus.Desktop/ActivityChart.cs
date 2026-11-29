using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Layout;
using Avalonia.Media;
using Nexus.Infrastructure.Persistence;
using AvPath = Avalonia.Controls.Shapes.Path;

namespace Nexus.Desktop;

/// <summary>Grafico de area "equipamentos online ao longo do tempo", desenhado com formas simples.</summary>
public sealed class ActivityChart : UserControl
{
    private const double Left = 36, Right = 12, Top = 8, Bottom = 24;

    // Pincel proprio: o grafico nao depende de nada novo no NexusTheme.
    private static readonly IBrush AreaFill = CreateAreaFill();

    private static IBrush CreateAreaFill()
    {
        var b = new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0.5, 0, RelativeUnit.Relative),
            EndPoint = new RelativePoint(0.5, 1, RelativeUnit.Relative)
        };
        b.GradientStops.Add(new GradientStop(Color.Parse("#66E02A47"), 0));
        b.GradientStops.Add(new GradientStop(Color.Parse("#05E02A47"), 1));
        return b;
    }

    private readonly Canvas _canvas = new();
    private IReadOnlyList<ActivityPoint> _data = Array.Empty<ActivityPoint>();
    private DateTime _from = DateTime.UtcNow.AddHours(-1);
    private DateTime _to = DateTime.UtcNow;

    public ActivityChart()
    {
        Content = _canvas;
        SizeChanged += (_, _) => Redraw();
    }

    public void SetData(IReadOnlyList<ActivityPoint> data, DateTime fromUtc, DateTime toUtc)
    {
        _data = data;
        _from = fromUtc;
        _to = toUtc > fromUtc ? toUtc : fromUtc.AddMinutes(1);
        Redraw();
    }

    private void Redraw()
    {
        double w = Bounds.Width, h = Bounds.Height;
        _canvas.Children.Clear();
        if (w < 120 || h < 80) return;

        double pw = w - Left - Right, ph = h - Top - Bottom;

        int maxVal = _data.Count == 0 ? 0 : _data.Max(p => Math.Max(p.Total, p.Online));
        int yMax = Math.Max(4, (int)Math.Ceiling(maxVal / 4.0) * 4);

        // grade horizontal + rotulos do eixo Y
        for (int k = 0; k <= 4; k++)
        {
            double y = Top + ph - ph * k / 4.0;
            Place(new Rectangle { Width = pw, Height = 1, Fill = NexusTheme.RowBorder }, Left, y);
            Place(MakeLabel((yMax * k / 4).ToString(), Left - 8, TextAlignment.Right), 0, y - 9);
        }

        // rotulos do eixo X (horario local)
        for (int k = 0; k <= 4; k++)
        {
            double frac = k / 4.0;
            var t = _from + (_to - _from) * frac;
            Place(MakeLabel(t.ToLocalTime().ToString("HH:mm"), 50, TextAlignment.Center), Left + pw * frac - 25, Top + ph + 4);
        }

        if (_data.Count == 0)
        {
            var msg = MakeLabel("Aguardando as primeiras verificações do monitoramento...", pw, TextAlignment.Center);
            Place(msg, Left, Top + ph / 2 - 9);
            return;
        }

        var pts = _data.Select(p => new Point(XOf(p.CapturedUtc, pw), YOf(p.Online, yMax, ph))).ToList();

        // area preenchida
        var area = new StreamGeometry();
        using (var ctx = area.Open())
        {
            ctx.BeginFigure(new Point(pts[0].X, Top + ph), true);
            foreach (var p in pts) ctx.LineTo(p);
            ctx.LineTo(new Point(pts[^1].X, Top + ph));
            ctx.EndFigure(true);
        }
        _canvas.Children.Add(new AvPath { Data = area, Fill = AreaFill });

        // linha
        var line = new StreamGeometry();
        using (var ctx = line.Open())
        {
            ctx.BeginFigure(pts[0], false);
            foreach (var p in pts.Skip(1)) ctx.LineTo(p);
            ctx.EndFigure(false);
        }
        _canvas.Children.Add(new AvPath { Data = line, Stroke = NexusTheme.Accent, StrokeThickness = 2.5 });

        if (pts.Count <= 40)
        {
            foreach (var p in pts)
                Place(new Ellipse { Width = 7, Height = 7, Fill = NexusTheme.Accent }, p.X - 3.5, p.Y - 3.5);
        }
    }

    private double XOf(DateTime utc, double pw)
    {
        double frac = (utc - _from).TotalSeconds / (_to - _from).TotalSeconds;
        return Left + pw * Math.Min(1, Math.Max(0, frac));
    }

    private static double YOf(int value, int yMax, double ph) => Top + ph - ph * value / yMax;

    private void Place(Control c, double x, double y)
    {
        Canvas.SetLeft(c, x);
        Canvas.SetTop(c, y);
        _canvas.Children.Add(c);
    }

    private static TextBlock MakeLabel(string text, double width, TextAlignment align) => new()
    {
        Text = text, Width = width, FontSize = 12, TextAlignment = align, Foreground = NexusTheme.Muted
    };
}

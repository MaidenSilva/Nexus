using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Media;
using AvPath = Avalonia.Controls.Shapes.Path;

namespace Nexus.Desktop;

/// <summary>Grafico de rosca desenhado com arcos (sem biblioteca de graficos).</summary>
public sealed class DonutChart : UserControl
{
    private const double Diameter = 170;
    private const double RingWidth = 26;

    private readonly Canvas _canvas = new() { Width = Diameter, Height = Diameter };

    public DonutChart()
    {
        Width = Diameter;
        Height = Diameter;
        Content = _canvas;
    }

    public void SetData(IReadOnlyList<(double Value, IBrush Brush)> segments)
    {
        _canvas.Children.Clear();

        var positive = segments.Where(s => s.Value > 0).ToList();
        double total = positive.Sum(s => s.Value);
        if (positive.Count == 0 || total <= 0) { AddRing(NexusTheme.RingEmpty); return; }
        if (positive.Count == 1) { AddRing(positive[0].Brush); return; }

        double radius = (Diameter - RingWidth) / 2;
        double center = Diameter / 2;
        const double gap = 2.0; // graus entre fatias
        double start = -90;

        foreach (var (value, brush) in positive)
        {
            double sweep = 360.0 * value / total;
            double a0 = start + gap / 2;
            double a1 = start + sweep - gap / 2;
            start += sweep;
            if (a1 - a0 < 0.5) continue;

            var geometry = new StreamGeometry();
            using (var ctx = geometry.Open())
            {
                ctx.BeginFigure(PointAt(center, radius, a0), false);
                ctx.ArcTo(PointAt(center, radius, a1), new Size(radius, radius), 0, a1 - a0 > 180, SweepDirection.Clockwise);
                ctx.EndFigure(false);
            }
            _canvas.Children.Add(new AvPath { Data = geometry, Stroke = brush, StrokeThickness = RingWidth });
        }
    }

    private void AddRing(IBrush brush)
    {
        var ring = new Ellipse
        {
            Width = Diameter - RingWidth,
            Height = Diameter - RingWidth,
            Stroke = brush,
            StrokeThickness = RingWidth
        };
        Canvas.SetLeft(ring, RingWidth / 2);
        Canvas.SetTop(ring, RingWidth / 2);
        _canvas.Children.Add(ring);
    }

    private static Point PointAt(double center, double radius, double degrees)
    {
        double rad = degrees * Math.PI / 180.0;
        return new Point(center + radius * Math.Cos(rad), center + radius * Math.Sin(rad));
    }
}

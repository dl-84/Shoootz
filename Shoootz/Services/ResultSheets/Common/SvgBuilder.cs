using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Shoootz.Models.ResultSheets.Common;

namespace Shoootz.Services.ResultSheets.Common;

internal static class SvgBuilder
{
    private const double PelletOpacity = 0.85;

    private const double PelletRadius = 2.25;

    private const double RingLabelBaselineOffset = 0.35;

    private const double ViewMargin = 2.6;

    public static string Build(IReadOnlyCollection<ShotModel> shots, TargetGeometryModel geometry)
    {
        ViewBox view = new(GetViewRadius(shots, geometry));
        StringBuilder svg = new(
            $"<svg xmlns='http://www.w3.org/2000/svg' width='400' height='400' viewBox='{view.Origin} {view.Origin} {view.Size} {view.Size}'>"
        );

        AppendBackground(svg, view, geometry);
        AppendRings(svg, view, geometry);
        AppendRingLabels(svg, geometry);
        AppendShots(svg, view, shots);
        AppendUnknownMark(svg, view, shots);
        AppendFrame(svg, view);

        return svg.ToString();
    }

    private static void AppendBackground(StringBuilder svg, ViewBox view, TargetGeometryModel geometry)
    {
        svg.Append(
            $"<defs><clipPath id='view'><rect x='{view.Origin}' y='{view.Origin}' width='{view.Size}' height='{view.Size}'/>"
        );

        svg.Append("</clipPath></defs><g clip-path='url(#view)'>");

        svg.Append(
            $"<rect x='{view.Origin}' y='{view.Origin}' width='{view.Size}' height='{view.Size}' fill='{Colors.TargetPaper}'/>"
        );

        svg.Append($"<circle r='{Format(geometry.BlackAreaRadius)}' fill='{Colors.TargetFace}'/>");
    }

    private static void AppendFrame(StringBuilder svg, ViewBox view)
    {
        svg.Append(
            $"</g><rect x='{view.Origin}' y='{view.Origin}' width='{view.Size}' height='{view.Size}' fill='none' "
        );

        svg.Append($"stroke='{Colors.Line}' stroke-width='{Format(view.Radius * 0.012)}'/></svg>");
    }

    private static void AppendRingLabels(StringBuilder svg, TargetGeometryModel geometry)
    {
        double baselineOffset = geometry.RingLabelSize * RingLabelBaselineOffset;

        foreach (RingLabelModel label in geometry.RingLabels)
        {
            (double X, double Y)[] positions =
            [
                (0, label.Radius + baselineOffset),
                (0, -label.Radius + baselineOffset),
                (-label.Radius, baselineOffset),
                (label.Radius, baselineOffset),
            ];

            foreach ((double x, double y) in positions)
            {
                svg.Append(
                    $"<text x='{Format(x)}' y='{Format(y)}' font-family='{Font.Family}' "
                        + $"font-size='{Format(geometry.RingLabelSize)}' text-anchor='middle' "
                        + $"fill='{Colors.White}'>{label.Ring}</text>"
                );
            }
        }
    }

    private static void AppendRings(StringBuilder svg, ViewBox view, TargetGeometryModel geometry)
    {
        foreach (double radius in geometry.CircleRadii)
        {
            string ringColor = radius <= geometry.BlackAreaRadius ? Colors.TargetRingLight : Colors.TargetRingDark;

            svg.Append(
                $"<circle r='{Format(radius)}' fill='none' stroke='{ringColor}' "
                    + $"stroke-width='{Format(view.Radius * 0.008)}'/>"
            );
        }

        if (geometry.CenterRadius > 0)
        {
            svg.Append($"<circle r='{Format(geometry.CenterRadius)}' fill='{Colors.TargetCenter}'/>");
        }
    }

    private static void AppendShots(StringBuilder svg, ViewBox view, IEnumerable<ShotModel> shots)
    {
        foreach (ShotModel shot in shots.Where(shot => shot.Position is not null))
        {
            ShotPositionModel position = shot.Position!;

            svg.Append(
                $"<circle cx='{Format(position.HorizontalMillimeters)}' cy='{Format(-position.VerticalMillimeters)}' "
                    + $"r='{Format(PelletRadius)}' fill='{Colors.GetPellet(shot.Rings)}' "
                    + $"fill-opacity='{Format(PelletOpacity)}' stroke='{Colors.White}' "
                    + $"stroke-width='{Format(view.Radius * 0.012)}'/>"
            );
        }
    }

    private static void AppendUnknownMark(StringBuilder svg, ViewBox view, IReadOnlyCollection<ShotModel> shots)
    {
        if (shots.Count == 0 || shots.Any(shot => shot.Position is not null))
        {
            return;
        }

        svg.Append(
            $"<text x='0' y='{Format(view.Radius * 0.3)}' font-family='{Font.Family}' font-size='{Format(view.Radius * 0.9)}' "
                + $"text-anchor='middle' fill='{Colors.White}' fill-opacity='0.75'>?</text>"
        );
    }

    private static string Format(double value)
    {
        return value.ToString("0.###", CultureInfo.InvariantCulture);
    }

    private static double GetViewRadius(IEnumerable<ShotModel> shots, TargetGeometryModel geometry)
    {
        double outermost = shots
            .Select(shot => shot.Position)
            .OfType<ShotPositionModel>()
            .Select(position =>
                Math.Sqrt(
                    (position.HorizontalMillimeters * position.HorizontalMillimeters)
                        + (position.VerticalMillimeters * position.VerticalMillimeters)
                ) + ViewMargin
            )
            .DefaultIfEmpty(0)
            .Max();

        return Math.Max(geometry.MinimumViewRadius, outermost);
    }

    private readonly record struct ViewBox(double Radius)
    {
        public string Origin => Format(-Radius);

        public string Size => Format(Radius * 2);
    }
}

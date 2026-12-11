using System;
using System.Collections.Generic;
using System.Linq;
using Shoootz.Models.ResultSheets.Common;

namespace Shoootz.Services.ResultSheets.Common;

internal class EnclosingCircle
{
    private const double Tolerance = 1e-9;

    private EnclosingCircle(double centerX, double centerY, double radius)
    {
        CenterX = centerX;
        CenterY = centerY;
        Radius = radius;
    }

    public double CenterX { get; }

    public double CenterY { get; }

    public double Radius { get; }

    public static EnclosingCircle Smallest(IReadOnlyList<ShotPositionModel> points)
    {
        EnclosingCircle circle = FromPoint(points[0]);

        for (int first = 1; first < points.Count; first++)
        {
            if (circle.Contains(points[first]))
            {
                continue;
            }

            circle = FromPoint(points[first]);

            for (int second = 0; second < first; second++)
            {
                if (circle.Contains(points[second]))
                {
                    continue;
                }

                circle = FromTwoPoints(points[first], points[second]);

                for (int third = 0; third < second; third++)
                {
                    if (!circle.Contains(points[third]))
                    {
                        circle = FromThreePoints(points[first], points[second], points[third]);
                    }
                }
            }
        }

        return circle;
    }

    public bool Contains(ShotPositionModel point)
    {
        return Distance(point.HorizontalMillimeters, point.VerticalMillimeters, CenterX, CenterY) <= Radius + Tolerance;
    }

    private static double Distance(double firstX, double firstY, double secondX, double secondY)
    {
        return Math.Sqrt(Math.Pow(firstX - secondX, 2) + Math.Pow(firstY - secondY, 2));
    }

    private static EnclosingCircle FromPoint(ShotPositionModel point)
    {
        return new EnclosingCircle(point.HorizontalMillimeters, point.VerticalMillimeters, 0);
    }

    private static EnclosingCircle FromThreePoints(
        ShotPositionModel first,
        ShotPositionModel second,
        ShotPositionModel third
    )
    {
        double determinant =
            2
            * (
                (first.HorizontalMillimeters * (second.VerticalMillimeters - third.VerticalMillimeters))
                + (second.HorizontalMillimeters * (third.VerticalMillimeters - first.VerticalMillimeters))
                + (third.HorizontalMillimeters * (first.VerticalMillimeters - second.VerticalMillimeters))
            );

        if (Math.Abs(determinant) < Tolerance)
        {
            return new[]
            {
                FromTwoPoints(first, second),
                FromTwoPoints(first, third),
                FromTwoPoints(second, third),
            }.MaxBy(circle => circle.Radius)!;
        }

        double firstSquare = Math.Pow(first.HorizontalMillimeters, 2) + Math.Pow(first.VerticalMillimeters, 2);
        double secondSquare = Math.Pow(second.HorizontalMillimeters, 2) + Math.Pow(second.VerticalMillimeters, 2);
        double thirdSquare = Math.Pow(third.HorizontalMillimeters, 2) + Math.Pow(third.VerticalMillimeters, 2);

        double centerX =
            (
                (firstSquare * (second.VerticalMillimeters - third.VerticalMillimeters))
                + (secondSquare * (third.VerticalMillimeters - first.VerticalMillimeters))
                + (thirdSquare * (first.VerticalMillimeters - second.VerticalMillimeters))
            ) / determinant;

        double centerY =
            (
                (firstSquare * (third.HorizontalMillimeters - second.HorizontalMillimeters))
                + (secondSquare * (first.HorizontalMillimeters - third.HorizontalMillimeters))
                + (thirdSquare * (second.HorizontalMillimeters - first.HorizontalMillimeters))
            ) / determinant;

        return new EnclosingCircle(
            centerX,
            centerY,
            Distance(first.HorizontalMillimeters, first.VerticalMillimeters, centerX, centerY)
        );
    }

    private static EnclosingCircle FromTwoPoints(ShotPositionModel first, ShotPositionModel second)
    {
        double diameter = Distance(
            first.HorizontalMillimeters,
            first.VerticalMillimeters,
            second.HorizontalMillimeters,
            second.VerticalMillimeters
        );

        return new EnclosingCircle(
            (first.HorizontalMillimeters + second.HorizontalMillimeters) / 2,
            (first.VerticalMillimeters + second.VerticalMillimeters) / 2,
            diameter / 2
        );
    }
}

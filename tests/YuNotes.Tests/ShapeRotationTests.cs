using System.Linq;
using System.Numerics;
using Xunit;
using YuNotes.Models;
using YuNotes.Tools;

namespace YuNotes.Tests;

public class ShapeRotationTests
{
    private static ShapeElement Box(ShapeKind kind) =>
        new() { Kind = kind, X1 = 100, Y1 = 100, X2 = 300, Y2 = 200, StrokeWidth = 2 };

    [Fact]
    public void QuarterTurn_StandsAxesUpright()
    {
        var s = Box(ShapeKind.Axes);
        ShapeGeometry.Rotate(s, 90, new Vector2(200, 150));
        Assert.Equal(90, s.Rotation, 3);
        // The x axis ran (100,150)-(300,150); turned clockwise it runs downward.
        var (a, b) = ShapeGeometry.Segments(s)[0];
        Assert.Equal(200, a.X, 2); Assert.Equal(50, a.Y, 2);
        Assert.Equal(200, b.X, 2); Assert.Equal(250, b.Y, 2);
    }

    [Theory]
    [InlineData(ShapeKind.Axes)]
    [InlineData(ShapeKind.Grid)]
    public void TurnedSegments_StayInsideTheBounds(ShapeKind kind)
    {
        var s = Box(kind);
        ShapeGeometry.Rotate(s, 30, new Vector2(200, 150));
        var box = Bbox.Of(s);
        Assert.All(ShapeGeometry.Segments(s).SelectMany(g => new[] { g.A, g.B }),
                   p => Assert.True(box.Contains(p.X, p.Y), $"{p} is outside {box}"));
    }

    [Theory]
    [InlineData(ShapeKind.Rectangle)]
    [InlineData(ShapeKind.Grid)]
    [InlineData(ShapeKind.Arrow)]
    [InlineData(ShapeKind.Line)]
    public void FourQuarterTurns_ComeBackToTheStart(ShapeKind kind)
    {
        var s = Box(kind);
        for (int i = 0; i < 4; i++) ShapeGeometry.Rotate(s, 90, new Vector2(40, 70));
        Assert.Equal(0, s.Rotation, 2);
        Assert.Equal(100, s.X1, 2); Assert.Equal(100, s.Y1, 2);
        Assert.Equal(300, s.X2, 2); Assert.Equal(200, s.Y2, 2);
    }

    [Fact]
    public void ScaleAlong_SwapsWidthAndHeight_OnAQuarterTurn()
    {
        Assert.Equal((2f, 3f), ShapeGeometry.ScaleAlong(0, 2, 3));
        var (w, h) = ShapeGeometry.ScaleAlong(90, 2, 3);
        Assert.Equal(3, w, 3); Assert.Equal(2, h, 3);
    }

    [Fact]
    public void TurnedImage_HasBoundsAsDrawn()
    {
        var b = Bbox.Of(new ImageElement { X = 100, Y = 100, Width = 200, Height = 100, Rotation = 90 });
        Assert.Equal(150, b.X, 2); Assert.Equal(50, b.Y, 2);
        Assert.Equal(100, b.W, 2); Assert.Equal(200, b.H, 2);
    }
}

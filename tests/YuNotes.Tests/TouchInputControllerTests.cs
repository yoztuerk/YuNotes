using System.Numerics;
using Xunit;
using YuNotes.Input;
using YuNotes.Models;

namespace YuNotes.Tests;

public class TouchInputControllerTests
{
    private static readonly TouchViewportSnapshot View = new(
        HorizontalOffset: 100, VerticalOffset: 500, ZoomFactor: 1,
        ViewportWidth: 800, ViewportHeight: 600, ExtentWidth: 2000, ExtentHeight: 5000,
        ContentOriginX: -100, ContentOriginY: -500, MinZoom: 0.25, MaxZoom: 4,
        MaxUnzoomedBottom: 4800);

    private static TouchInputController Navigating()
    {
        var c = new TouchInputController(new AppSettings { TouchInputMode = TouchInputMode.CapacitiveStylus });
        c.RecordDrawingContact(1, new Vector2(300, 300));
        Assert.Equal(TouchPressOutcome.EnterNavigation,
            c.OnTouchPressed(2, new Vector2(500, 300), false, true, false, View));
        return c;
    }

    [Fact]
    public void TwoFingersMoveTheView()
    {
        var c = Navigating();
        Assert.True(c.OnTouchMoved(1, new Vector2(300, 260), View, true, out var cmd));
        Assert.Equal(520, cmd!.Value.VerticalOffset, 3);
    }

    [Fact]
    public void ViewHoldsStillWhileThePenIsDown()
    {
        var c = Navigating();
        c.OnPenPressed(9);
        Assert.False(c.OnTouchMoved(1, new Vector2(300, 200), View, true, out var cmd));
        Assert.Null(cmd);
    }

    [Fact]
    public void AfterThePenTakesOverANewTouchCanDrawOnceItLifts()
    {
        var c = Navigating();
        c.OnPenPressed(9);
        c.ResetTouchState();
        Assert.False(c.CanBeginPageTouch(3, false, true));
        c.OnPenEnded(9);
        Assert.True(c.CanBeginPageTouch(3, false, true));
    }
}

using PlaywrightWindows.Mcp.Tools;

namespace FlaUI.Mcp.IntegrationTests;

/// <summary>
/// A window keeps its handle however often it is registered again.
/// </summary>
[Collection("TestApps")]
public class WindowHandleTests
{
    private readonly TestAppFixture _fixture;

    public WindowHandleTests(TestAppFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public void RegisterWindow_SameWindowTwice_ReturnsSameHandle()
    {
        var window = _fixture.GetWinFormsWindow()!;

        Assert.Equal(_fixture.WinFormsHandle, _fixture.Session.RegisterWindow(window));
        Assert.Equal(_fixture.WinFormsHandle, _fixture.Session.RegisterWindow(window));
    }

    [Fact]
    public void ListWindows_ReturnsKnownHandles()
    {
        var first = _fixture.Session.ListWindows();
        var second = _fixture.Session.ListWindows();

        Assert.Contains(first, w => w.handle == _fixture.WinFormsHandle);
        Assert.Contains(first, w => w.handle == _fixture.WpfHandle);
        Assert.Equal(first.Select(w => w.handle).Order(), second.Select(w => w.handle).Order());
    }

    [Fact]
    public async Task Snapshot_WithoutHandle_ReusesHandleOfFocusedWindow()
    {
        _fixture.Session.FocusWindow(_fixture.WinFormsHandle);
        await Task.Delay(200);

        var tool = new SnapshotTool(_fixture.Session, _fixture.Elements);
        var snapshot = await _fixture.CallTool(tool, new { maxDepth = 1 });

        Assert.Contains($"[ref={_fixture.WinFormsHandle}e1]", snapshot);
    }
}

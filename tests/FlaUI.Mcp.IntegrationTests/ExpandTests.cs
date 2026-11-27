using PlaywrightWindows.Mcp.Tools;

namespace FlaUI.Mcp.IntegrationTests;

/// <summary>
/// Tests for windows_expand on the WinForms test app's tree.
/// </summary>
[Collection("TestApps")]
public class ExpandTests
{
    private readonly TestAppFixture _fixture;

    public ExpandTests(TestAppFixture fixture)
    {
        _fixture = fixture;
    }

    private async Task<string> OpenTreesTab()
    {
        var tabRef = _fixture.FindRefByName(_fixture.WinFormsHandle, "Trees");
        Assert.NotNull(tabRef);
        await _fixture.CallTool(new ClickTool(_fixture.Elements), new { @ref = tabRef });
        await Task.Delay(200);
        return _fixture.TakeSnapshot(_fixture.WinFormsHandle);
    }

    [Fact]
    public async Task Expand_CollapseAndExpandTreeItem()
    {
        await OpenTreesTab();
        var tool = new ExpandTool(_fixture.Elements);

        var fruits = _fixture.FindRefByName(_fixture.WinFormsHandle, "Fruits");
        Assert.NotNull(fruits);
        var collapsed = await _fixture.CallTool(tool, new { @ref = fruits, action = "collapse" });
        Assert.Contains("Collapsed", collapsed);
        Assert.DoesNotContain("\"Apple\"", _fixture.TakeSnapshot(_fixture.WinFormsHandle));

        fruits = _fixture.FindRefByName(_fixture.WinFormsHandle, "Fruits");
        var expanded = await _fixture.CallTool(tool, new { @ref = fruits });
        Assert.Contains("Expanded", expanded);
        Assert.Contains("\"Apple\"", _fixture.TakeSnapshot(_fixture.WinFormsHandle));
    }

    [Fact]
    public async Task Expand_LeafNode_IsAnError()
    {
        await OpenTreesTab();
        var apple = _fixture.FindRefByName(_fixture.WinFormsHandle, "Apple");
        Assert.NotNull(apple);

        var result = await _fixture.CallTool(new ExpandTool(_fixture.Elements), new { @ref = apple });

        // Depending on the provider a leaf reports LeafNode or no ExpandCollapse pattern at all
        Assert.True(result.Contains("leaf node") || result.Contains("does not support"), result);
    }

    [Fact]
    public async Task Expand_UnknownRef_IsAnError()
    {
        var result = await _fixture.CallTool(new ExpandTool(_fixture.Elements), new { @ref = "w999e1" });

        Assert.Contains("Element not found", result);
    }
}

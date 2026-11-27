using PlaywrightWindows.Mcp.Core;
using PlaywrightWindows.Mcp.Tools;

namespace FlaUI.Mcp.IntegrationTests;

/// <summary>
/// Tests for snapshot node caps and subtree snapshots by ref.
/// </summary>
[Collection("TestApps")]
public class SnapshotLimitTests
{
    private readonly TestAppFixture _fixture;

    public SnapshotLimitTests(TestAppFixture fixture)
    {
        _fixture = fixture;
    }

    private static string[] ElementLines(string snapshot) =>
        snapshot.Split('\n', StringSplitOptions.RemoveEmptyEntries).Where(l => l.Contains("[ref=")).ToArray();

    [Fact]
    public async Task Snapshot_MaxNodes_TruncatesAndSaysSo()
    {
        var tool = new SnapshotTool(_fixture.Session, _fixture.Elements);
        var snapshot = await _fixture.CallTool(tool, new { handle = _fixture.WinFormsHandle, maxNodes = 3 });

        Assert.Equal(3, ElementLines(snapshot).Length);
        Assert.Contains("snapshot truncated at 3 elements", snapshot);
    }

    [Fact]
    public void Snapshot_UnderTheCap_IsNotMarkedTruncated()
    {
        var snapshot = _fixture.TakeSnapshot(_fixture.WinFormsHandle);

        Assert.DoesNotContain("snapshot truncated", snapshot);
    }

    [Fact]
    public async Task Snapshot_Ref_ShowsOnlyTheSubtreeAndKeepsOtherRefs()
    {
        var full = _fixture.TakeSnapshot(_fixture.WinFormsHandle);
        var treesTab = TestAppFixture.FindRefInSnapshot(full, "Trees");
        Assert.NotNull(treesTab);
        await _fixture.CallTool(new ClickTool(_fixture.Elements), new { @ref = treesTab });
        await Task.Delay(200);

        full = _fixture.TakeSnapshot(_fixture.WinFormsHandle);
        var tree = TestAppFixture.FindRefInSnapshot(full, "Category Tree");
        var tabRef = TestAppFixture.FindRefInSnapshot(full, "Buttons");
        Assert.NotNull(tree);
        Assert.NotNull(tabRef);

        var tool = new SnapshotTool(_fixture.Session, _fixture.Elements);
        var subtree = await _fixture.CallTool(tool, new { @ref = tree });

        Assert.Contains("\"Apple\"", subtree);
        Assert.DoesNotContain("\"Buttons\"", subtree);
        Assert.StartsWith($"- tree \"Category Tree\" [ref={_fixture.WinFormsHandle}e", subtree);
        // Refs from the full snapshot still resolve, and new refs don't reuse their numbers
        Assert.NotNull(_fixture.Elements.GetElement(tabRef));
        Assert.DoesNotContain($"[ref={tree}]", subtree);
    }

    [Fact]
    public async Task Snapshot_UnknownRef_IsAnError()
    {
        var tool = new SnapshotTool(_fixture.Session, _fixture.Elements);
        var result = await _fixture.CallTool(tool, new { @ref = "w999e1" });

        Assert.Contains("Element not found", result);
    }

    [Fact]
    public async Task BatchSnapshot_MaxNodes_Truncates()
    {
        var tool = new BatchTool(_fixture.Session, _fixture.Elements);
        var result = await _fixture.CallTool(tool, new
        {
            actions = new[]
            {
                new { action = "snapshot", handle = _fixture.WinFormsHandle, maxNodes = 2 }
            }
        });

        Assert.Equal(2, ElementLines(result).Length);
        Assert.Contains("snapshot truncated at 2 elements", result);
    }
}

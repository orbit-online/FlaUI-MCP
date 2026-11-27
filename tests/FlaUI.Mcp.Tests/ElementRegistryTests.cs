using Xunit;
using PlaywrightWindows.Mcp.Core;

namespace FlaUI.Mcp.Tests;

public class ElementRegistryTests
{
    [Theory]
    [InlineData("w1e5", "w1")]
    [InlineData("w12e345", "w12")]
    [InlineData("we5", null)]
    [InlineData("w1", null)]
    [InlineData("x1e5", null)]
    [InlineData("", null)]
    public void WindowHandleOf_ParsesRefs(string refId, string? expected)
    {
        Assert.Equal(expected, ElementRegistry.WindowHandleOf(refId));
    }
}

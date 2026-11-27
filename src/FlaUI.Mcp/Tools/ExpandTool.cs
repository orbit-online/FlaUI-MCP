using System.Text.Json;
using FlaUI.Core.Definitions;
using PlaywrightWindows.Mcp.Core;

namespace PlaywrightWindows.Mcp.Tools;

/// <summary>
/// Expand or collapse an element by ref through the ExpandCollapse pattern
/// </summary>
public class ExpandTool : ToolBase
{
    private readonly ElementRegistry _elementRegistry;

    public ExpandTool(ElementRegistry elementRegistry)
    {
        _elementRegistry = elementRegistry;
    }

    public override string Name => "windows_expand";

    public override string Description =>
        "Expand or collapse an element by its ref (from windows_snapshot): combo boxes, tree items, menus, " +
        "split buttons, ribbon groups. Uses the ExpandCollapse pattern, no mouse. Elements that support it show " +
        "[expanded] or [collapsed] in the snapshot. Take a new snapshot afterwards to see what opened.";

    public override object InputSchema => new
    {
        type = "object",
        properties = new
        {
            @ref = new
            {
                type = "string",
                description = "Element ref from windows_snapshot (e.g., 'w1e5')"
            },
            action = new
            {
                type = "string",
                @enum = new[] { "expand", "collapse", "toggle" },
                description = "What to do (default: expand)"
            }
        },
        required = new[] { "ref" }
    };

    public override Task<McpToolResult> ExecuteAsync(JsonElement? arguments)
    {
        var refId = GetStringArgument(arguments, "ref");
        if (string.IsNullOrEmpty(refId))
        {
            return Task.FromResult(ErrorResult("Missing required argument: ref"));
        }

        var action = GetStringArgument(arguments, "action") ?? "expand";
        if (action is not ("expand" or "collapse" or "toggle"))
        {
            return Task.FromResult(ErrorResult($"Unknown action: {action}. Use expand, collapse or toggle."));
        }

        var element = _elementRegistry.GetElement(refId);
        if (element == null)
        {
            return Task.FromResult(ErrorResult($"Element not found: {refId}. Run windows_snapshot to refresh element refs."));
        }

        try
        {
            var elementName = element.Properties.Name.ValueOrDefault ?? refId;

            if (!element.Patterns.ExpandCollapse.TryGetPattern(out var pattern))
            {
                return Task.FromResult(ErrorResult(
                    $"{elementName} does not support expand/collapse. Try windows_click instead."));
            }

            var state = pattern.ExpandCollapseState.ValueOrDefault;
            if (state == ExpandCollapseState.LeafNode)
            {
                return Task.FromResult(ErrorResult($"{elementName} is a leaf node and has nothing to expand."));
            }

            var expand = action switch
            {
                "expand" => true,
                "collapse" => false,
                _ => state != ExpandCollapseState.Expanded
            };

            if (expand)
            {
                pattern.Expand();
            }
            else
            {
                pattern.Collapse();
            }

            var newState = pattern.ExpandCollapseState.ValueOrDefault;
            return Task.FromResult(TextResult($"{(expand ? "Expanded" : "Collapsed")} {elementName} (now {newState})"));
        }
        catch (Exception ex)
        {
            return Task.FromResult(ErrorResult($"Failed to {action} {refId}: {ex.Message}"));
        }
    }
}

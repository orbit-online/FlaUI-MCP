using System.Text;
using FlaUI.Core;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Conditions;
using FlaUI.Core.Definitions;

namespace PlaywrightWindows.Mcp.Core;

/// <summary>
/// Builds agent-friendly accessibility snapshots from UI Automation trees
/// </summary>
public class SnapshotBuilder
{
    public const int DefaultMaxDepth = 10;
    public const int DefaultMaxNodes = 1000;

    private readonly ElementRegistry _elementRegistry;
    private readonly int _maxDepth;
    private readonly int _maxNodes;
    private int _nodeCount;
    private bool _truncated;

    public SnapshotBuilder(ElementRegistry elementRegistry, int maxDepth = DefaultMaxDepth, int maxNodes = DefaultMaxNodes)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(maxDepth);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxNodes);
        _elementRegistry = elementRegistry;
        _maxDepth = maxDepth;
        _maxNodes = maxNodes;
    }

    /// <summary>
    /// Snapshot the tree under root. With clearWindow the window's earlier refs are dropped (a snapshot of the whole
    /// window); without it they stay valid and new refs continue the window's numbering (a snapshot of a subtree).
    /// </summary>
    public string BuildSnapshot(string windowHandle, AutomationElement root, bool clearWindow = true)
    {
        if (clearWindow)
        {
            _elementRegistry.ClearWindow(windowHandle);
        }
        _nodeCount = 0;
        _truncated = false;

        var sb = new StringBuilder();

        // Fetch every property and pattern the snapshot reads in the same cross-process call that finds an
        // element, instead of one call per property. The elements keep a live reference (Full), so tools can act
        // on them later.
        AutomationElement? cachedRoot = null;
        var cacheRequest = CreateCacheRequest(root);
        using (cacheRequest.Activate())
        {
            try
            {
                cachedRoot = root.FindFirst(TreeScope.Element, TrueCondition.Default);
            }
            catch
            {
                // The provider can't build a cache for the root
            }
            if (cachedRoot != null)
            {
                BuildElementSnapshot(sb, windowHandle, cachedRoot, 0);
            }
        }
        if (cachedRoot == null)
        {
            BuildElementSnapshot(sb, windowHandle, root, 0);
        }

        if (_truncated)
        {
            sb.AppendLine($"- [snapshot truncated at {_maxNodes} elements: snapshot a subtree with ref=<element ref>, or raise maxNodes]");
        }
        return sb.ToString();
    }

    private static CacheRequest CreateCacheRequest(AutomationElement root)
    {
        var properties = root.Automation.PropertyLibrary;
        var patterns = root.Automation.PatternLibrary;
        var cacheRequest = new CacheRequest
        {
            AutomationElementMode = AutomationElementMode.Full,
            TreeScope = TreeScope.Element,
        };
        cacheRequest.Add(properties.Element.ControlType);
        cacheRequest.Add(properties.Element.Name);
        cacheRequest.Add(properties.Element.AutomationId);
        cacheRequest.Add(properties.Element.IsEnabled);
        cacheRequest.Add(properties.Element.IsOffscreen);
        cacheRequest.Add(patterns.ValuePattern);
        cacheRequest.Add(properties.Value.IsReadOnly);
        cacheRequest.Add(patterns.TogglePattern);
        cacheRequest.Add(properties.Toggle.ToggleState);
        cacheRequest.Add(patterns.SelectionItemPattern);
        cacheRequest.Add(properties.SelectionItem.IsSelected);
        cacheRequest.Add(patterns.ExpandCollapsePattern);
        cacheRequest.Add(properties.ExpandCollapse.ExpandCollapseState);
        return cacheRequest;
    }

    private void BuildElementSnapshot(StringBuilder sb, string windowHandle, AutomationElement element, int depth)
    {
        if (depth > _maxDepth) return;
        if (_nodeCount >= _maxNodes)
        {
            _truncated = true;
            return;
        }

        // Skip elements with no meaningful content
        var name = GetElementName(element);
        var role = GetElementRole(element);
        
        // Skip some noise elements, but keep elements with names or important roles
        if (ShouldSkipElement(element, name, role)) return;

        // Register element and get ref
        var refId = _elementRegistry.Register(windowHandle, element);
        _nodeCount++;

        // Build the line
        var indent = new string(' ', depth * 2);
        var line = BuildElementLine(element, refId, name, role);
        sb.AppendLine($"{indent}- {line}");

        // Process children; at the depth limit they wouldn't be shown, so don't fetch them
        if (depth == _maxDepth) return;
        try
        {
            var children = element.FindAllChildren();
            foreach (var child in children)
            {
                BuildElementSnapshot(sb, windowHandle, child, depth + 1);
                if (_truncated) return;
            }
        }
        catch
        {
            // Some elements throw when accessing children
        }
    }

    private string BuildElementLine(AutomationElement element, string refId, string? name, string role)
    {
        var parts = new List<string>();

        // Role first
        parts.Add(role);

        // Name in quotes if present
        if (!string.IsNullOrEmpty(name))
        {
            parts.Add($"\"{EscapeName(name)}\"");
        }

        // Ref
        parts.Add($"[ref={refId}]");

        // State indicators
        var states = GetStateIndicators(element);
        if (states.Count > 0)
        {
            parts.AddRange(states.Select(s => $"[{s}]"));
        }

        return string.Join(" ", parts);
    }

    private string GetElementRole(AutomationElement element)
    {
        try
        {
            var controlType = element.Properties.ControlType.ValueOrDefault;
            return controlType switch
            {
                ControlType.Button => "button",
                ControlType.Edit => "textbox",
                ControlType.Text => "text",
                ControlType.CheckBox => "checkbox",
                ControlType.RadioButton => "radio",
                ControlType.ComboBox => "combobox",
                ControlType.List => "list",
                ControlType.ListItem => "listitem",
                ControlType.Menu => "menu",
                ControlType.MenuItem => "menuitem",
                ControlType.MenuBar => "menubar",
                ControlType.Tree => "tree",
                ControlType.TreeItem => "treeitem",
                ControlType.Tab => "tablist",
                ControlType.TabItem => "tab",
                ControlType.Table => "table",
                ControlType.DataItem => "row",
                ControlType.Header => "header",
                ControlType.HeaderItem => "columnheader",
                ControlType.Slider => "slider",
                ControlType.Spinner => "spinbutton",
                ControlType.ProgressBar => "progressbar",
                ControlType.Hyperlink => "link",
                ControlType.Image => "image",
                ControlType.Pane => "group",
                ControlType.Group => "group",
                ControlType.Window => "window",
                ControlType.Document => "document",
                ControlType.ToolBar => "toolbar",
                ControlType.ToolTip => "tooltip",
                ControlType.ScrollBar => "scrollbar",
                ControlType.StatusBar => "status",
                ControlType.Separator => "separator",
                ControlType.Thumb => "thumb",
                ControlType.TitleBar => "titlebar",
                ControlType.DataGrid => "grid",
                ControlType.Custom => "custom",
                _ => "element"
            };
        }
        catch
        {
            return "element";
        }
    }

    private string? GetElementName(AutomationElement element)
    {
        try
        {
            var name = element.Properties.Name.ValueOrDefault;
            if (!string.IsNullOrWhiteSpace(name)) return name;

            // Try automation ID as fallback for identification
            var automationId = element.Properties.AutomationId.ValueOrDefault;
            if (!string.IsNullOrWhiteSpace(automationId) && automationId.Length < 50)
            {
                return $"[{automationId}]";
            }

            return null;
        }
        catch
        {
            return null;
        }
    }

    private List<string> GetStateIndicators(AutomationElement element)
    {
        var states = new List<string>();

        try
        {
            if (!element.Properties.IsEnabled.ValueOrDefault)
                states.Add("disabled");

            if (element.Properties.IsOffscreen.ValueOrDefault)
                states.Add("offscreen");

            // Check for readonly (ValuePattern)
            if (element.Patterns.Value.IsSupported)
            {
                var valuePattern = element.Patterns.Value.Pattern;
                if (valuePattern.IsReadOnly.ValueOrDefault)
                    states.Add("readonly");
            }

            // Check toggle state
            if (element.Patterns.Toggle.IsSupported)
            {
                var toggleState = element.Patterns.Toggle.Pattern.ToggleState.ValueOrDefault;
                if (toggleState == ToggleState.On)
                    states.Add("checked");
                else if (toggleState == ToggleState.Indeterminate)
                    states.Add("indeterminate");
            }

            // Check selection state
            if (element.Patterns.SelectionItem.IsSupported)
            {
                if (element.Patterns.SelectionItem.Pattern.IsSelected.ValueOrDefault)
                    states.Add("selected");
            }

            // Check expanded state
            if (element.Patterns.ExpandCollapse.IsSupported)
            {
                var expandState = element.Patterns.ExpandCollapse.Pattern.ExpandCollapseState.ValueOrDefault;
                if (expandState == ExpandCollapseState.Expanded)
                    states.Add("expanded");
                else if (expandState == ExpandCollapseState.Collapsed)
                    states.Add("collapsed");
            }
        }
        catch
        {
            // Ignore state query errors
        }

        return states;
    }

    private bool ShouldSkipElement(AutomationElement element, string? name, string role)
    {
        // Always include named elements
        if (!string.IsNullOrEmpty(name)) return false;

        // Always include actionable element types
        if (role is "button" or "textbox" or "checkbox" or "radio" or "combobox" 
            or "listitem" or "menuitem" or "tab" or "treeitem" or "link" or "slider")
        {
            return false;
        }

        // Include structural elements that might contain others
        if (role is "window" or "group" or "list" or "tree" or "tablist" 
            or "menu" or "menubar" or "toolbar" or "grid" or "table")
        {
            return false;
        }

        // Skip decorative/structural elements without names
        if (role is "element" or "thumb" or "scrollbar" or "separator" or "titlebar")
        {
            return true;
        }

        return false;
    }

    private string EscapeName(string name)
    {
        return name
            .Replace("\\", "\\\\")
            .Replace("\"", "\\\"")
            .Replace("\n", "\\n")
            .Replace("\r", "");
    }
}

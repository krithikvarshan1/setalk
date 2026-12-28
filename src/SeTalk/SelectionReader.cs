using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows.Automation;
using Point = System.Drawing.Point;

namespace SeTalk;

internal sealed class Selection
{
    public string Text { get; }
    public Point Anchor { get; }

    public Selection(string text, Point anchor) => (Text, Anchor) = (text, anchor);
}

// UI Automation calls into other applications. Only use this reader from an MTA worker.
internal static class SelectionReader
{
    public static Selection? Read(IntPtr source, Point anchor, bool keyboard)
    {
        try
        {
            var focus = AutomationElement.FocusedElement;
            if (focus?.Current.IsPassword == true) return null;

            if (!keyboard && Native.GetAncestor(Native.WindowFromPoint(anchor), 2) == source)
            {
                var hit = AutomationElement.FromPoint(new System.Windows.Point(anchor.X, anchor.Y));
                if (hit?.Current.IsPassword == true) return null;
                var selection = FindText(hit, anchor, false);
                if (selection != null) return selection;
            }
            return Native.GetForegroundWindow() == source ? FindText(focus, anchor, keyboard) : null;
        }
        catch (Exception ex) when (ex is ElementNotAvailableException || ex is InvalidOperationException ||
            ex is COMException || ex is UnauthorizedAccessException || ex is ArgumentException ||
            ex is NotSupportedException || ex is TimeoutException)
        {
            // The control was closed, inaccessible or changed its accessibility tree.
            return null;
        }
    }

    private static Selection? FindText(AutomationElement? node, Point anchor, bool keyboard)
    {
        // Browser text nodes often delegate TextPattern to an ancestor document.
        for (int depth = 0; depth < 24 && node != null; depth++)
        {
            if (node.Current.IsPassword) return null;
            if (node.TryGetCurrentPattern(TextPattern.Pattern, out var pattern))
            {
                var ranges = ((TextPattern)pattern).GetSelection();
                var parts = new List<string>();
                foreach (var range in ranges)
                {
                    string part = Core.Passage.Clean(range.GetText(-1));
                    if (part.Length == 0) continue;
                    parts.Add(part);
                    if (keyboard)
                    {
                        var rects = range.GetBoundingRectangles();
                        if (rects.Length > 0)
                        {
                            var last = rects[rects.Length - 1];
                            anchor = new Point((int)last.Right, (int)last.Bottom);
                        }
                    }
                }
                if (parts.Count != 0) return new Selection(string.Join(Environment.NewLine, parts), anchor);
            }
            if (node.Current.ControlType == ControlType.Window) break;
            node = TreeWalker.RawViewWalker.GetParent(node);
        }
        return null;
    }
}

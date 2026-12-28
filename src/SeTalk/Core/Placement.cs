using System;

namespace SeTalk.Core;

internal static class Placement
{
    // Anchor, work area and window size are all physical pixels, including on mixed-DPI displays.
    public static (int x, int y) Near(int x, int y, int width, int height,
        int left, int top, int right, int bottom, int gap)
    {
        int targetY = y + gap + height <= bottom ? y + gap : y - gap - height;
        return (Math.Max(left, Math.Min(x - width / 2, right - width)),
                Math.Max(top, Math.Min(targetY, bottom - height)));
    }
}

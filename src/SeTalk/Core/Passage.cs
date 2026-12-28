using System;
using System.Collections.Generic;

namespace SeTalk.Core;

internal static class Passage
{
    // Bound a single request to a voice. Some SAPI engines stall on very large inputs.
    internal const int ChunkSize = 2400;

    public static string Clean(string text) =>
        text.Replace('\0', ' ').Replace('\a', ' ').Trim();

    public static IEnumerable<string> Split(string text)
    {
        int start = 0;
        while (text.Length - start > ChunkSize)
        {
            int end = start + ChunkSize;
            int space = -1;
            for (int i = end - 1; i >= start + ChunkSize / 2; i--)
            {
                if (!char.IsWhiteSpace(text[i])) continue;
                if (space < 0) space = i + 1;
                if (text[i] == '\n' || ".!?。！？".IndexOf(text[i - 1]) >= 0)
                {
                    space = i + 1;
                    break;
                }
            }
            if (space >= 0) end = space;
            if (char.IsHighSurrogate(text[end - 1])) end--;
            yield return text.Substring(start, end - start);
            start = end;
        }
        if (start < text.Length) yield return text.Substring(start);
    }
}

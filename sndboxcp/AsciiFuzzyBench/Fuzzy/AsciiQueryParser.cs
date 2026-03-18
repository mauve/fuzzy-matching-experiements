namespace AsciiFuzzyBench.Fuzzy;

internal static class AsciiQueryParser
{
    public const int MaxTokenCount = 16;

    public static int NormalizeAndTokenize(
        ReadOnlySpan<char> query,
        Span<byte> queryBytes,
        Span<int> tokenStarts,
        Span<byte> tokenLengths,
        Span<uint> tokenMasks,
        out int normalizedLength,
        out uint totalMask)
    {
        normalizedLength = 0;
        totalMask = 0;

        var previousWasSeparator = true;
        for (var i = 0; i < query.Length && normalizedLength < queryBytes.Length; i++)
        {
            var ch = query[i];
            if ((uint)(ch - 'A') <= ('Z' - 'A'))
            {
                ch = (char)(ch | 0x20);
            }

            var isLetter = (uint)(ch - 'a') <= ('z' - 'a');
            var isDash = ch == '-';
            var isDigit = ch == '2' || ch == '3';

            if (isLetter || isDash || isDigit)
            {
                queryBytes[normalizedLength++] = (byte)ch;
                previousWasSeparator = false;
                continue;
            }

            if (!previousWasSeparator)
            {
                queryBytes[normalizedLength++] = (byte)' ';
                previousWasSeparator = true;
            }
        }

        if (normalizedLength > 0 && queryBytes[normalizedLength - 1] == (byte)' ')
        {
            normalizedLength--;
        }

        if (normalizedLength == 0)
        {
            return 0;
        }

        var tokenCount = 0;
        var cursor = 0;
        while (cursor < normalizedLength && tokenCount < MaxTokenCount)
        {
            var start = cursor;
            uint mask = 0;
            while (cursor < normalizedLength && queryBytes[cursor] != (byte)' ')
            {
                mask |= AsciiScoring.MaskBit(queryBytes[cursor]);
                cursor++;
            }

            tokenStarts[tokenCount] = start;
            tokenLengths[tokenCount] = (byte)(cursor - start);
            tokenMasks[tokenCount] = mask;
            totalMask |= mask;
            tokenCount++;

            cursor++;
        }

        return tokenCount;
    }
}

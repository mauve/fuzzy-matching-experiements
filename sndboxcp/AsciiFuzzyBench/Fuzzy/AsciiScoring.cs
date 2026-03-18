using System.Runtime.CompilerServices;

namespace AsciiFuzzyBench.Fuzzy;

internal static class AsciiScoring
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static uint MaskBit(byte c)
    {
        if (c == (byte)'2')
        {
            return 1u << 27;
        }

        if (c == (byte)'3')
        {
            return 1u << 28;
        }

        if (c == (byte)'-')
        {
            return 1u << 26;
        }

        return 1u << (c - (byte)'a');
    }

    public static bool TryScoreSubsequence(ReadOnlySpan<byte> token, ReadOnlySpan<byte> query, out int score)
    {
        score = int.MinValue;
        if (query.IsEmpty || query.Length > token.Length)
        {
            return false;
        }

        var qi = 0;
        var firstMatch = -1;
        var prevMatch = -1;
        var localScore = 0;

        for (var ti = 0; ti < token.Length && qi < query.Length; ti++)
        {
            if (token[ti] != query[qi])
            {
                continue;
            }

            if (firstMatch < 0)
            {
                firstMatch = ti;
            }

            localScore += 5;

            if (ti == 0 || token[ti - 1] == (byte)'-')
            {
                localScore += 8;
            }

            if (prevMatch >= 0)
            {
                var gap = ti - prevMatch - 1;
                if (gap == 0)
                {
                    localScore += 7;
                }
                else
                {
                    localScore -= gap;
                }
            }

            prevMatch = ti;
            qi++;
        }

        if (qi != query.Length)
        {
            return false;
        }

        localScore -= firstMatch * 2;
        localScore -= (token.Length - prevMatch - 1);

        score = localScore;
        return true;
    }
}

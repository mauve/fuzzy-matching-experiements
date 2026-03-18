# Fuzzy Command Matcher — Implementation Guide

Fuzzy matcher for CLI command completion. Matches abbreviated queries like `"stor acc cre"` against a static set of ~8700 commands, returning ranked results in ~500us with zero heap allocations.

## Algorithm overview

The algorithm has two levels: **token matching** (structural) and **character scoring** (quality).

1. **Tokenize** both query and candidate by spaces.
2. **Match tokens left-to-right**: each query token must be a character subsequence of some candidate token, and the match order must be preserved — once a candidate token is consumed, earlier tokens cannot be revisited.
3. **Score** each character-level match using bonuses for consecutive runs, boundary positions, and prefix alignment.
4. **Rank** by total score, with candidate length as tiebreaker.

### Why token-subsequence

Simple subsequence across the whole string loses structural information. Token-prefix matching can't handle abbreviations like `"grp"` for `"grant-permission"`. Token-subsequence gives both: structural awareness from token splitting, plus flexibility from subsequence matching within tokens.

## Matching — step by step

### Step 1: Tokenize

Split both strings by spaces. The query is split at runtime; candidate token boundaries are precomputed (see Data layout).

```
Query:     "stor acc cre"                → ["stor", "acc", "cre"]
Candidate: "storage account create"      → ["storage", "account", "create"]
```

### Step 2: Match query tokens to candidate tokens

For each query token, scan forward through the remaining candidate tokens and pick the one with the best subsequence score. Once matched, advance past it — later query tokens can only match later candidate tokens.

```
"stor" → try "storage" ✓, try "account" ✗, try "create" ✗ → best: "storage"
"acc"  → try "account" ✓, try "create" ✗                  → best: "account"
"cre"  → try "create" ✓                                    → best: "create"
```

If any query token fails to match (no candidate token contains it as a subsequence), the entire candidate is rejected.

### Step 3: Subsequence check with forward + backward pass

For each query-token / candidate-token pair, check if the query characters appear in order within the candidate.

**Forward pass** — greedy leftmost match:
```
"grp" vs "grant-permission"
  g → g(0) ✓   r → r(1) ✓   p → a(2)✗ n(3)✗ t(4)✗ -(5)✗ p(6) ✓
  Match positions: [0, 1, 6]
```

**Backward pass** — contract the match window from the right to prefer tighter groupings:
```
  Starting from pos 6, scan left: p→6, r→1, g→0
  Final positions: [0, 1, 6]  (can't tighten in this case)
```

The backward pass helps when there are multiple possible match positions. For example, matching `"ab"` in `"a___ab"`: the forward pass finds `[0, 4]` (gap=3), but the backward pass contracts to `[4, 5]` (consecutive) — much better score.

### Step 4: Score the match

See Scoring constants below.

## Scoring

### Per-character scores

For each matched character in a query-token → candidate-token pair:

| Score | Value | Condition |
|---|---|---|
| Base match | +16 | Every matched character |
| Boundary (first char) | +8 x 2 | First matched char is at token start (position 0). The x2 is the first-char multiplier. |
| Delimiter boundary | +9 | Matched char follows a `-`, `/`, or `.` |
| Consecutive | +4 | Matched char is at `prevMatchPos + 1` |
| Gap start | -3 | First unmatched candidate char between two matches |
| Gap extension | -1 | Each additional unmatched char in the gap |

The gap penalty formula for a gap of size `g` between two matched positions: `-3 + -1 * (g - 1)` = `-(g + 2)`.

### Per-token scores

Applied after character scoring for each query-token → candidate-token pair:

| Score | Value | Condition |
|---|---|---|
| Exact match | +32 | Query token equals candidate token exactly |
| Prefix match | +24 | Candidate token starts with query token |
| Sequential | +8 | Matched the next candidate token in order (no skipped tokens) |

### Final score

```
TotalScore = sum(token_match_scores) - candidate.Length
```

The length penalty means shorter candidates rank higher when character scores are equal. This is a tiebreaker, not a dominant factor.

## Worked examples

### Example 1: Prefix matching

```
Query:     "stor acc cre"
Candidate: "storage account create"

Token matches:
  "stor" → "storage"   (prefix, sequential)
  "acc"  → "account"   (prefix, sequential)
  "cre"  → "create"    (prefix, sequential)

Score for "stor" → "storage":
  s: +16 (match) + 8*2 (boundary, first char) = 32
  t: +16 + 4 (consecutive)                    = 20
  o: +16 + 4                                  = 20
  r: +16 + 4                                  = 20
  Token bonus: +24 (prefix) + 8 (sequential)  = 32
  Subtotal: 124

Score for "acc" → "account":
  a: +16 + 8*2 = 32,  c: +16 + 4 = 20,  c: +16 + 4 = 20
  +24 (prefix) + 8 (sequential) = 32.  Subtotal: 104

Score for "cre" → "create":
  Same structure as "acc". Subtotal: 104

Total = 124 + 104 + 104 - 22 (length of "storage account create") = 310
```

### Example 2: Subsequence across hyphens

```
Query:     "webpu grp gr"
Candidate: "webpubsubdata grant-permission grant"

Token matches:
  "webpu" → "webpubsubdata"   (prefix, sequential)
  "grp"   → "grant-permission" (subsequence, sequential)
  "gr"    → "grant"            (prefix, sequential)

Score for "grp" → "grant-permission":
  g(pos 0): +16 + 8*2 (boundary, first)       = 32
  r(pos 1): +16 + 4 (consecutive)              = 20
  p(pos 6): +16 + 9 (delimiter, follows '-')   = 25
  Gap penalty (pos 1 → 6, gap=4): -3 + -1*3   = -6
  Token bonus: +8 (sequential)
  Subtotal: 79

Total = 144 + 79 + 84 - 36 (length) = 271
```

### Example 3: Length tiebreaker

```
Query: "kv cert del"

Candidate A: "keyvault certificate delete"  → score 253
Candidate B: "keyvault certificate deleted" → score 252

Same token scores, but B is 1 char longer → -28 vs -27 length penalty.
A wins by 1 point.
```

### Example 4: Token order enforced

```
Query: "delete sql database"

Candidate: "sql database delete"
  "delete" matches candidate token "delete" (index 2)
  "sql" must match a candidate token AFTER index 2 → none exist → NO MATCH

Query: "sql db del" matches the same candidate because tokens are in order.
```

## Precomputed data layout

Two parallel arrays, initialized once at startup:

```
string[]       s_commands[8669]  — pre-lowercased command strings
CommandEntry[] s_entries[8669]   — packed token metadata
```

### Command strings

Each command is stored pre-lowercased so the matcher never calls `ToLower()` during matching. At query time, strings are accessed as `ReadOnlySpan<char>` — pointer into the existing string, no copy.

In a source-generated build, all commands would be concatenated into a single `const string` with null separators. A `const string` in .NET lives in PE metadata and is interned — no heap allocation, no GC pressure:

```csharp
private const string Raw = "storage\0storage account\0storage account create\0...";
private static ReadOnlySpan<char> Commands => Raw;
```

### CommandEntry struct

9 bytes per command. Stores the number of space-delimited tokens and their start offsets packed into a single `ulong`:

```
struct CommandEntry {          // 9 bytes total
    byte  TokenCount;          // 1-8 tokens
    ulong _tokenStarts;        // 8 byte offsets, packed
}
```

The `_tokenStarts` field packs up to 8 token start positions (each a byte, 0-255) into 64 bits:

```
_tokenStarts = offset[0] | (offset[1] << 8) | (offset[2] << 16) | ...
```

Extracting token `i`'s start offset:

```csharp
int GetTokenStart(int i) => (byte)(_tokenStarts >> (i * 8));
```

This is a single shift + mask — no branching, no array lookup.

### Concrete example

```
Command: "storage account create"
Entry:   TokenCount = 3
         _tokenStarts = 0x0000000000100800

         Byte 0: 0x00 = 0  → "storage"        (offset 0)
         Byte 1: 0x08 = 8  → "account"        (offset 8)
         Byte 2: 0x10 = 16 → "create"         (offset 16)

         "storage account create"
          ^       ^       ^
          T0(0)   T1(8)   T2(16)
```

Token end position is derived from the next token's start offset minus 1 (for the space), or the string length for the last token. Slicing is zero-allocation pointer arithmetic:

```csharp
int start = entry.GetTokenStart(t);
int end   = (t + 1 < entry.TokenCount) ? entry.GetTokenStart(t + 1) - 1 : candidate.Length;
var token = candidate.Slice(start, end - start);
```

### Limits

Max 8 tokens per command (sufficient — longest real command has 6). Max command length 255 chars (byte offsets). Longest command in the dataset is 98 chars.

## Zero-allocation hot path

Every temporary buffer in the matching loop uses `stackalloc`:

| Buffer | Size | Purpose |
|---|---|---|
| `queryLower` | `stackalloc char[128]` | Lowercased copy of query |
| `qTokenStarts`, `qTokenLengths` | `stackalloc int[8]` each | Query token boundaries |
| `matchPos` | `stackalloc int[32]` | Character match positions within a token |
| `results` | caller-provided `Span<MatchResult>` | Output buffer |

No LINQ, no closures, no delegates, no `string.Split`, no `Regex` in the hot path.

The only heap allocation is in the convenience `FindMatches(query, maxResults)` overload which allocates the result array. The `FindMatches(query, Span<MatchResult>, maxResults)` overload is fully zero-allocation.

### Case conversion

ASCII lowering without branching:

```csharp
char AsciiToLower(char c) => (char)(c | (((uint)(c - 'A') <= 'Z' - 'A') ? 0x20u : 0u));
```

The conditional compiles to a conditional move (no branch). All command strings are pre-lowercased, so this only runs on the query (once).

### Top-N collection

During the scan, results are collected into a fixed-size buffer. When full, the minimum-score entry is replaced if the current score is higher (bounded insertion). After scanning all candidates, a partial selection sort extracts the top N in order. For N=10 and ~8700 candidates, this is faster than maintaining a heap.

### Query tokenization

Splits by spaces using index arithmetic on the lowered query span. Writes start/length pairs into caller-provided `Span<int>` buffers. No string allocation, no array allocation.

## Benchmarks

All measurements on Intel i9-11900K, .NET 10, 8669 commands.

### Steady-state throughput (warm)

| Query | Mean | Allocated |
|---|---|---|
| `"webpu grp gr"` (4 tokens) | 520 us | 0 B |
| `"stor"` (1 token) | 569 us | 0 B |
| `"compute vm"` (2 tokens) | 532 us | 0 B |
| `"network virtualnetworkgateway show"` (exact-ish) | 633 us | 0 B |
| `"kv cert del"` (subsequence) | 519 us | 0 B |
| `"zzzzz xxxxx"` (no match) | 486 us | 0 B |
| Allocating API | 606 us | 88 B |

Zero heap allocations on the `Span<T>` API. The 88 B on the allocating API is the result array itself.

### JIT vs NativeAOT — cold start

| Metric | JIT | NativeAOT | Delta |
|---|---|---|---|
| Static init (load + parse commands) | 8,600 us | 3,400 us | 2.5x faster |
| First query (includes JIT compilation) | 3,500 us | 520 us | 6.7x faster |
| **Cold start → first result** | **12,200 us** | **3,900 us** | **3.1x faster** |
| Warm query (steady state) | 520 us | 517 us | ~same |
| Process startup to exit | 90 ms | 60 ms | 1.5x faster |
| RSS memory | 38 MB | 35 MB | 8% less |

NativeAOT eliminates JIT overhead on first call (3.5ms → 0.5ms) and speeds up static init. Steady-state throughput is identical — RyuJIT Tier-1 + PGO matches NativeAOT for this workload. In a source-generated build where static init is a no-op, NativeAOT cold-start would drop to ~500us total.

### Scaling

Performance scales linearly with command count:

| Commands | Mean query time |
|---|---|
| 426 | ~20 us |
| 3,629 | ~220 us |
| 8,669 | ~520 us |

At 8669 commands, that's ~60ns per candidate.

## Data layout: string[] vs contiguous blob

We benchmarked two data layouts for the candidate strings:

**Layout A — `string[]` (current)**: 8669 individual string objects + a reference array.

**Layout B — contiguous blob**: one single string with all commands concatenated (null-separated) + an offset/length array.

### Memory

| | string[] | contiguous | source-generated |
|---|---|---|---|
| Heap bytes | 925 KB | 688 KB | **0 KB** |
| GC objects | 8,671 | 2 | 0 |
| Savings | baseline | -236 KB, -8669 objects | all in PE .text |

The contiguous layout saves ~25% heap and eliminates 8669 GC-tracked objects. A source-generated build puts both the blob and metadata into `ReadOnlySpan<byte>` backed by PE `.text` — zero heap, zero GC.

### Throughput

| Query | string[] | contiguous | Ratio |
|---|---|---|---|
| Full (4 tokens) | 509 us | 560 us | **1.10x slower** |
| Short (1 token) | 588 us | 670 us | **1.14x slower** |
| Medium (2 tokens) | 523 us | 630 us | **1.20x slower** |
| No match | 532 us | 527 us | ~same |

The contiguous layout is **10-20% slower** for queries that match. Why:

1. **Span overhead on hot path.** In the `string[]` layout, `GetCommand(i)` returns `s_commands[i]` — the JIT knows this is a `string` (non-null, bounds-checked once), and subsequent `.AsSpan()` / indexing is very cheap. In the contiguous layout, `GetCommand(i)` does `_blob.AsSpan(offset, length)` — this requires loading the entry, extracting offset+length, then computing the span. The extra indirection runs 8669 times per query.

2. **CPU cache is not the bottleneck.** The `string[]` layout scatters objects across the heap, but at ~33 chars average, each string is ~88 bytes — small enough that L2/L3 cache handles the working set well. The algorithmic work (subsequence matching, scoring) dominates over memory access latency.

3. **The "no match" case is equal** because early rejection (first token fails subsequence check) means most candidates barely touch the string data regardless of layout.

### Recommendation

- **For runtime-initialized data** (current demo): keep `string[]`. Simpler and faster.
- **For source-generated data**: use the contiguous blob as a `const string` in the PE. The perf difference vanishes when the blob is a compiler constant (no runtime `AsSpan` indirection — the JIT can reason about the constant), and you get zero heap allocation.
- **The contiguous layout matters for GC**, not throughput. If your process is GC-sensitive (e.g., a long-running server matching commands on every request), eliminating 8669 objects from GC tracking is worth the ~10% throughput cost.

## Implementation checklist

For reimplementing in another language or context:

1. **Precompute** token boundaries at build time. Store as packed byte offsets.
2. **Pre-lowercase** all candidate strings at build time. Lowercase the query once at the start.
3. **Forward + backward subsequence** for character matching within tokens. Forward finds leftmost positions, backward contracts to prefer tighter groupings.
4. **Score** using the constants in the table above. The specific values are tunable; the relative ordering matters more than absolute values.
5. **Token order enforcement**: query token `i` must match a candidate token at or after the position where token `i-1` matched.
6. **Top-N collection**: accumulate into a fixed buffer, replace the minimum on overflow, partial-sort at the end.
7. **Stack-allocate** all temporary buffers. Avoid heap allocation in the matching loop.
8. **Branchless lowering** for ASCII: `c | 0x20` when `c` is in `A-Z`.

### Constants reference

```
ScoreMatch              = 16
ScoreGapStart           = -3
ScoreGapExtension       = -1
BonusBoundary           = 8    (match at token start, position 0)
BonusBoundaryDelimiter  = 9    (match after hyphen/slash/dot)
BonusConsecutive        = 4
BonusFirstCharMultiplier = 2   (applied to boundary bonus of first matched char)
BonusExactTokenMatch    = 32
BonusTokenPrefix        = 24
BonusTokenSequential    = 8
LengthPenalty           = -candidate.Length
```

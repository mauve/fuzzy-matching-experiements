# AsciiFuzzyBench Implementation Guide

This document explains the matcher architecture used in this repository so another engineer can reimplement it (in C#, Rust, C++, Go, etc.) with the same behavior and performance intent.

It covers:

- matching semantics
- static data layout and encoding
- runtime algorithm
- scoring details
- optimization categories and tradeoffs
- benchmark setup and result interpretation

---

## 1) Problem and constraints

The matcher targets a **static command corpus** (`8669` commands) and must optimize for:

- fast cold start
- low GC pressure (ideally `0 B/op` per query)
- strong steady-state throughput
- predictable behavior on short fuzzy queries like `webpu grp gr`

Character set currently supported by generator + runtime:

- letters: `a-z`
- symbols: `-`
- digits: `2`, `3`
- separators: spaces (input can contain other separators, normalized to spaces)

If you change this set, update both query parsing and static data generation.

---

## 2) Matching semantics (what constitutes a match)

The matcher is **token-order subsequence matching**:

1. Normalize query into lowercase ASCII tokens.
2. For each query token, find a matching command token as a subsequence.
3. Matches must respect token order:
   - if query token `q0` matched command token `t3`, then `q1` can only match `t4+`.
4. If any query token cannot be matched, the command is rejected.
5. Otherwise compute a score; keep top-K scores.

Example:

- query: `stor acc show`
- command: `storage account show`
- token mapping:
  - `stor` -> `storage`
  - `acc` -> `account`
  - `show` -> `show`
- valid, high score

Counterexample:

- query: `show stor`
- command: `storage account show`
- `show` would match a later token; `stor` cannot then match after it
- rejected (order violation)

---

## 3) Query normalization and tokenization

Implemented in `Fuzzy/AsciiQueryParser.cs`.

Rules:

- uppercase `A-Z` -> lowercase (`| 0x20`)
- allowed token chars: `a-z`, `-`, `2`, `3`
- all other chars become separators
- consecutive separators collapse to one space
- trailing space removed

Outputs:

- `queryBytes` (normalized ASCII bytes)
- `tokenStarts[]` (start index per query token)
- `tokenLengths[]` (length per query token)
- `tokenMasks[]` (bitmask per query token)
- `totalMask` (OR of all query token masks)
- token count

Current hard cap: `MaxTokenCount = 16`.

Important behavior:

- if query has >16 tokens, only first 16 are used
- if normalization yields no token chars, match count is `0` immediately

---

## 4) Static corpus generation (build-time precompute)

Implemented in `Tools/CorpusGen/Program.cs`.

Input:

- `Data/commands.txt` (trimmed non-empty lines)

Output:

- `Fuzzy/CommandCorpus.generated.cs`

Why generate at build-time:

- avoid runtime parsing/index building
- maximize cold-start performance
- keep runtime hot path branch-light

### 4.1 Generated arrays and meanings

All arrays are flat and contiguous to improve locality and avoid object graphs.

| Array | Type | Length | Meaning |
|---|---|---:|---|
| `Blob` | `byte[]` | bytes in all commands | Concatenated command text bytes |
| `CommandOffsets` | `int[]` | `CommandCount` | Start byte in `Blob` for each command |
| `CommandLengths` | `byte[]` | `CommandCount` | Command length in bytes |
| `CommandTokenStarts` | `ushort[]` | `CommandCount` | First token index in global token arrays |
| `CommandTokenCounts` | `byte[]` | `CommandCount` | Number of tokens in command |
| `CommandMasks` | `uint[]` | `CommandCount` | OR of token masks for command |
| `TokenLocalOffsets` | `byte[]` | `TokenCount` | Token start offset relative to command start |
| `TokenLengths` | `byte[]` | `TokenCount` | Token length in bytes |
| `TokenMasks` | `uint[]` | `TokenCount` | Character mask for token |

Current constants:

- `CommandCount = 8669`
- `TokenCount = 24296`

### 4.2 Encoding details

`CommandTokenStarts[i]` is a **flat token index**, not compressed:

- `start = CommandTokenStarts[i]`
- `count = CommandTokenCounts[i]`
- token index range = `[start, start + count)`

Token bytes for token index `t`:

- `commandOffset = CommandOffsets[commandId]`
- `tokenOffset = commandOffset + TokenLocalOffsets[t]`
- `tokenLength = TokenLengths[t]`
- bytes = `Blob[tokenOffset .. tokenOffset + tokenLength)`

### 4.3 Bitmask encoding

Implemented by `AsciiScoring.MaskBit`.

- `a-z` -> bits `0..25`
- `-` -> bit `26`
- `2` -> bit `27`
- `3` -> bit `28`

Masks are `uint` and currently use 29 bits.

---

## 5) Runtime algorithm (optimized matcher)

Primary implementation:

- `Fuzzy/StaticAsciiMatcher.cs`
- shared scoring: `Fuzzy/OptimizedMatcherScoring.cs`

### 5.1 Per-query pipeline

1. Parse query with `AsciiQueryParser` into stack buffers.
2. For each command:
   1. command-level prefilter:
      - if `(CommandMasks[c] & queryMask) != queryMask`, skip immediately.
   2. token-order matching + scoring:
      - iterate query tokens
      - advance command token cursor forward only
      - for each candidate token:
        - token-level prefilter with `TokenMasks`
        - subsequence scoring with `AsciiScoring.TryScoreSubsequence`
      - if all query tokens matched, apply command-length/token-count penalty.
   3. insert into top-K with `MatcherUtilities.InsertTopK`.

### 5.2 Why two mask filters

- `CommandMasks` removes impossible commands cheaply before any token work.
- `TokenMasks` removes impossible token comparisons before subsequence scan.

These are especially effective when query tokens contain selective characters.

---

## 6) Scoring function (token-level + command-level)

Implemented in `Fuzzy/AsciiScoring.cs` and `Fuzzy/OptimizedMatcherScoring.cs`.

### 6.1 Token subsequence score (`TryScoreSubsequence`)

If query token is not a subsequence of token: reject.

For each matched character:

- `+5` base match reward
- `+8` boundary bonus if match is at token start or after `-`
- adjacency:
  - `+7` if contiguous with previous matched char
  - `-gap` if separated by `gap` chars

After full token match:

- `- firstMatch * 2` (prefer earlier start)
- `- suffixLength` (prefer matches ending near token end)

### 6.2 Command-level adjustment

After all query tokens matched:

```text
32 - (commandTokenCount - queryTokenCount) * 3
```

This favors commands with fewer extra tokens.

### 6.3 Sentinel for no-match

`int.MinValue` is used as a rejection sentinel from scoring functions.

---

## 7) Top-K result maintenance

Implemented in `Fuzzy/MatcherUtilities.cs`.

Approach:

- caller provides a fixed `Span<SearchResult>` (typically length `5`)
- insertion is in-place, descending by score
- if span is full and score is below current tail, skip immediately

This keeps memory allocation at `0 B/op` for hot path.

---

## 8) Baseline matcher (for comparison)

Implemented in `Fuzzy/BaselineAsciiMatcher.cs`.

Differences vs optimized:

- no command-level or token-level mask pruning
- tokenization of command done at runtime per query via `TryReadNextToken`
- same token scoring core (`TryScoreSubsequence`)

Purpose:

- quantify benefit of static precompute + mask pruning + flatter memory access

---

## 9) Cursor variant (no `CommandTokenStarts` reads)

Implemented in `Fuzzy/CursorStaticAsciiMatcher.cs`.

Idea:

- maintain running `commandTokenStart` and increment by `CommandTokenCounts[commandId]`
- avoids reading `CommandTokenStarts[commandId]` per command

Observed outcome on this corpus:

- slower than direct `CommandTokenStarts` table lookup
- likely due extra dependency chain / arithmetic and less favorable codegen than direct indexed load

So in this implementation, explicit `CommandTokenStarts` remains preferred.

---

## 10) Optimization catalog and when each works

### 10.1 Build-time precompute (major)

What:

- generate offsets, lengths, masks once

When it works:

- static or infrequently changing corpus
- cold-start-sensitive apps

Tradeoff:

- larger binary/source size
- regeneration step required when corpus changes

### 10.2 Bitmask pruning (major)

What:

- command/token impossible-match elimination using bit operations

When it works:

- query tokens include somewhat selective chars
- large corpus

When less effective:

- extremely short/common queries (`a`, `e`) where many masks pass

### 10.3 Flat arrays + packed primitive types (major)

What:

- `byte/ushort/int/uint` arrays instead of object graphs or per-command strings/tokens

When it works:

- read-heavy matching loops
- cache/locality-sensitive workloads

Tradeoff:

- code complexity
- limits tied to chosen widths (`byte`, `ushort`)

### 10.4 Stack allocation + spans (major for GC)

What:

- use `stackalloc` query buffers and caller-provided output span

When it works:

- short/medium query sizes
- very high QPS where allocations matter

Tradeoff:

- must control stack usage and token limits

### 10.5 Early exits and branch shaping (moderate)

What:

- immediate continue on mask mismatch
- skip top-K insertion when score cannot enter

When it works:

- many non-matching candidates
- small top-K

### 10.6 NativeAOT vs JIT (scenario dependent)

Throughput:

- JIT can be faster in steady state due runtime optimizations/PGO in some cases.

Cold start:

- NativeAOT usually wins by removing JIT startup cost.

Use NativeAOT when:

- process startup latency is critical
- app is frequently short-lived

Use JIT when:

- long-running service where peak throughput dominates and startup is amortized

---

## 11) Benchmark setup and interpretation

### 11.1 Throughput benchmark (`FuzzyMatcherBenchmarks`)

Jobs:

- `JIT`: `Job.ShortRun`
- `NativeAOT`: `Job.ShortRun` with `.NET 10 NativeAOT` toolchain

Queries: 9 representative command-like patterns.

Methods:

- `BaselineTop1Score`
- `OptimizedTop1Score`
- `CursorOptimizedTop1Score`

### 11.2 Cold-start benchmark (`ColdStartBenchmarks`)

Measures full child process execution:

- launch runtime/binary
- run one `--cold-start optimized <query>` request
- parse top score and exit

Compares:

- `dotnet AsciiFuzzyBench.dll` (JIT)
- native executable (NativeAOT)

So times represent **startup + first query + process teardown**, not isolated in-process matching.

---

## 12) Result snapshot (current project state)

From latest benchmark artifacts and README snapshot:

- Throughput:
  - optimized vs baseline (full run snapshot):
    - JIT: ~`60x` faster
    - NativeAOT: ~`72x` faster
  - cursor variant vs optimized:
    - JIT: ~`1.19x` slower (avg over 9 queries)
    - NativeAOT: ~`1.39x` slower (avg over 9 queries)
  - optimized path allocations: `0 B/op`
- Cold start (optimized):
  - JIT average: `29.99 ms`
  - NativeAOT average: `14.94 ms`
  - NativeAOT cold start: ~`2.0x` faster

Note: benchmark numbers are machine- and configuration-dependent; treat ratios as directional guidance.

---

## 13) Reimplementation checklist

If implementing elsewhere, follow this order:

1. Define exact normalization rules and character set.
2. Implement deterministic tokenizer.
3. Implement `MaskBit` mapping and validate unsupported chars.
4. Build offline generator for:
   - blob bytes
   - command offsets/lengths
   - token starts/counts
   - token local offsets/lengths
   - masks
5. Implement token subsequence scoring exactly (bonuses + penalties).
6. Implement token-order matcher with forward-only token cursor.
7. Add command and token mask prefilters.
8. Add fixed-size in-place top-K structure.
9. Add smoke tests with known query -> top match expectations.
10. Add throughput + cold-start benchmarks.

---

## 14) Common pitfalls

- Using different normalization between query and corpus generator.
- Forgetting `2`/`3` in masks and parser.
- Not collapsing separators consistently.
- Resetting command token cursor for each query token (breaks order semantics).
- Using dynamic allocations per query (hurts GC and throughput).
- Over-compressing metadata (can save bytes but lose speed in hot path).

---

## 15) Extending the design safely

If corpus grows significantly:

- if `TokenCount > 65535`, change `CommandTokenStarts` to `int[]`
- if command/token lengths can exceed 255, widen related arrays

If character set expands:

- widen mask representation (`ulong` or bitset/vector)
- update parser + generator + scorer in lockstep

If ranking quality needs improvement:

- tune weights in `TryScoreSubsequence`
- keep benchmark + relevance tests together to avoid regressions

---

## 16) Key source files

- `Fuzzy/AsciiQueryParser.cs`
- `Fuzzy/AsciiScoring.cs`
- `Fuzzy/StaticAsciiMatcher.cs`
- `Fuzzy/OptimizedMatcherScoring.cs`
- `Fuzzy/MatcherUtilities.cs`
- `Fuzzy/BaselineAsciiMatcher.cs`
- `Fuzzy/CursorStaticAsciiMatcher.cs`
- `Fuzzy/CommandCorpus.generated.cs`
- `Tools/CorpusGen/Program.cs`
- `Benchmarks/FuzzyMatcherBenchmarks.cs`
- `Benchmarks/ColdStartBenchmarks.cs`

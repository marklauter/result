---
title: Add a mapping Sequence
type: todo
summary: Mapping a fallible function over a collection had no name; callers wrote Select-then-Sequence, which always maps every element.
tags: [api, ergonomics]
created: 2026-08-31
priority: medium
status: closed
relates-to: "[[add-sequence-overloads-mirroring-failures-set]]"
---

## Resolution

Closed 2026-12-09. `Sequence(fn, failures)` overloads for `IEnumerable`, `ReadOnlySpan`, and `ImmutableArray` map and sequence in one pass. The default, `Failures.Accumulate`, matches `Select(fn).Sequence()`. `Failures.StopAtFirst` returns the first failure without calling `fn` on the remaining elements.

The first draft named this `Traverse` and always stopped at the first failure. That split one name's behavior from `Sequence`'s, so the stopping behavior became an explicit option on `Sequence` instead.

## Not done here

`SequenceAsync` over `Func<T, ValueTask<Result<TResult>>>` belongs with [accumulate-errors-across-the-async-boundary.md](accumulate-errors-across-the-async-boundary.md).

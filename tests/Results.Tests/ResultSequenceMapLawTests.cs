using CsCheck;
using System.Collections.Immutable;
using static Results.Tests.PropertyCheck;

namespace Results.Tests;

public sealed class ResultSequenceMapLawTests
{
    private static readonly Gen<(int[], Func<int, Result<int>>)> SourceAndArrow =
        Gen.Select(ResultGen.AnyInt.Array[0, 5], ResultGen.IntToResultInt);

    [Fact]
    public void Accumulate_EqualsSelectThenSequence() =>
        Law(SourceAndArrow, t =>
        {
            var (source, fn) = t;
            return Equivalent(source.AsEnumerable().Sequence(fn), source.Select(fn).Sequence());
        });

    [Fact]
    public void StopAtFirst_ReturnsTheFirstFailure_OrEveryValue() =>
        Law(SourceAndArrow, t =>
        {
            var (source, fn) = t;
            var results = source.Select(fn);
            var expected = results.OfType<Result<int>.Failure>().FirstOrDefault() is { } failure
                ? new Result<ImmutableArray<int>>.Failure(failure.Errors)
                : Result.Success(results.Cast<Result<int>.Success>().Select(static s => s.Value).ToImmutableArray());

            return Equivalent(source.AsEnumerable().Sequence(fn, Failures.StopAtFirst), expected);
        });

    [Fact]
    public void StopAtFirst_InvokesFnThroughTheFirstFailureOnly() =>
        Law(SourceAndArrow, t =>
        {
            var (source, fn) = t;
            var calls = 0;
            _ = source.AsEnumerable().Sequence(x =>
            {
                calls++;
                return fn(x);
            }, Failures.StopAtFirst);

            var first = Array.FindIndex(source, x => fn(x) is Result<int>.Failure);
            return calls == (first < 0 ? source.Length : first + 1);
        });

    [Fact]
    public void OverloadsAgree() =>
        Law(SourceAndArrow, t =>
        {
            var (source, fn) = t;
            return Enum.GetValues<Failures>().All(failures =>
            {
                var viaEnumerable = source.AsEnumerable().Sequence(fn, failures);
                return Equivalent(viaEnumerable, new ReadOnlySpan<int>(source).Sequence(fn, failures))
                    && Equivalent(viaEnumerable, source.ToImmutableArray().Sequence(fn, failures));
            });
        });

    private static bool Equivalent(Result<ImmutableArray<int>> left, Result<ImmutableArray<int>> right) =>
        left.Match(
            l => right.Match(r => l.AsSpan().SequenceEqual(r.AsSpan()), static _ => false),
            l => right.Match(static _ => false, r => l.AsSpan().SequenceEqual(r.AsSpan())));
}

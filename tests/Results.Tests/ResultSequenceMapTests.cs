using System.Collections.Immutable;
using System.Runtime.InteropServices;

namespace Results.Tests;

public sealed class ResultSequenceMapTests
{
    private static Result<int> Parse(string s) =>
        int.TryParse(s, out var n)
            ? Result.Success(n)
            : Result.Failure<int>(Error.Validation(ErrorCode.Unchecked($"parse.{s}"), ErrorMessage.Unchecked($"'{s}' is not a number")));

    public static TheoryData<string> Overloads => ["enumerable", "span", "immutable"];

    private static Result<ImmutableArray<int>> Run(string overload, string[] source, Func<string, Result<int>> fn, Failures failures) => overload switch
    {
        "enumerable" => source.AsEnumerable().Sequence(fn, failures),
        "span" => new ReadOnlySpan<string>(source).Sequence(fn, failures),
        _ => source.ToImmutableArray().Sequence(fn, failures),
    };

    private static string[] Codes(Result<ImmutableArray<int>> result) =>
        [.. Assert.IsType<Result<ImmutableArray<int>>.Failure>(result).Errors.Select(static e => e.Code.Value)];

    [Theory]
    [MemberData(nameof(Overloads))]
    public void AllSuccesses_ReturnsValuesInOrder(string overload)
    {
        foreach (var failures in Enum.GetValues<Failures>())
            Assert.Equal([1, 2, 3], Assert.IsType<Result<ImmutableArray<int>>.Success>(Run(overload, ["1", "2", "3"], Parse, failures)).Value);
    }

    [Theory]
    [MemberData(nameof(Overloads))]
    public void Empty_ReturnsEmptySuccess(string overload) =>
        Assert.Empty(Assert.IsType<Result<ImmutableArray<int>>.Success>(Run(overload, [], Parse, Failures.Accumulate)).Value);

    [Theory]
    [MemberData(nameof(Overloads))]
    public void Accumulate_ReportsEveryError(string overload) =>
        Assert.Equal(["parse.x", "parse.y"], Codes(Run(overload, ["1", "x", "2", "y"], Parse, Failures.Accumulate)));

    [Theory]
    [MemberData(nameof(Overloads))]
    public void StopAtFirst_ReportsOnlyTheFirstFailure(string overload) =>
        Assert.Equal(["parse.x"], Codes(Run(overload, ["1", "x", "2", "y"], Parse, Failures.StopAtFirst)));

    [Theory]
    [MemberData(nameof(Overloads))]
    public void Default_IsAccumulate(string overload)
    {
        string[] source = ["x", "y"];
        var result = overload switch
        {
            "enumerable" => source.AsEnumerable().Sequence(Parse),
            "span" => new ReadOnlySpan<string>(source).Sequence(Parse),
            _ => source.ToImmutableArray().Sequence(Parse),
        };

        Assert.Equal(["parse.x", "parse.y"], Codes(result));
    }

    [Theory]
    [MemberData(nameof(Overloads))]
    public void CallCount_DependsOnMode(string overload)
    {
        foreach (var (failures, expected) in new[] { (Failures.Accumulate, 4), (Failures.StopAtFirst, 2) })
        {
            var calls = 0;
            _ = Run(overload, ["1", "x", "2", "y"], s =>
            {
                calls++;
                return Parse(s);
            }, failures);
            Assert.Equal(expected, calls);
        }
    }

    [Fact]
    public void StopAtFirst_StopsEnumeratingTheSource()
    {
        var pulled = 0;

        IEnumerable<string> Source()
        {
            foreach (var s in new[] { "1", "x", "2" })
            {
                pulled++;
                yield return s;
            }
        }

        _ = Source().Sequence(Parse, Failures.StopAtFirst);

        Assert.Equal(2, pulled);
    }

    [Theory]
    [MemberData(nameof(Overloads))]
    public void FnReturnsNull_ThrowsNamingItsIndex(string overload)
    {
        var ex = Assert.Throws<ArgumentException>(() => Run(overload, ["1", "2", "3"], s => s == "2" ? null! : Parse(s), Failures.Accumulate));
        Assert.Contains("index 1", ex.Message, StringComparison.Ordinal);
        Assert.Equal("fn", ex.ParamName);
    }

    [Theory]
    [MemberData(nameof(Overloads))]
    public void NullFn_ThrowsArgumentNull(string overload) =>
        Assert.Equal("fn", Assert.Throws<ArgumentNullException>(() => Run(overload, ["1"], null!, Failures.Accumulate)).ParamName);

    [Theory]
    [MemberData(nameof(Overloads))]
    public void UndefinedFailures_ThrowsArgumentOutOfRange(string overload) =>
        Assert.Equal("failures", Assert.Throws<ArgumentOutOfRangeException>(() => Run(overload, ["1"], Parse, (Failures)2)).ParamName);

    [Fact]
    public void NullSource_ThrowsArgumentNull() =>
        Assert.Equal("source", Assert.Throws<ArgumentNullException>(() => default(IEnumerable<string>)!.Sequence(Parse)).ParamName);

    [Fact]
    public void DefaultImmutableArray_ThrowsArgumentNull() =>
        Assert.Equal("source", Assert.Throws<ArgumentNullException>(() => default(ImmutableArray<string>).Sequence(Parse)).ParamName);

    [Theory]
    [MemberData(nameof(Overloads))]
    public void SingleFailure_ReusesItsErrorsArray(string overload)
    {
        var failed = Result.Failure<int>(Error.Validation(ErrorCode.Unchecked("err.x"), ErrorMessage.Unchecked("boom")));
        foreach (var failures in Enum.GetValues<Failures>())
        {
            var failure = Assert.IsType<Result<ImmutableArray<int>>.Failure>(Run(overload, ["1", "x", "2"], s => s == "x" ? failed : Parse(s), failures));
            Assert.Same(
                ImmutableCollectionsMarshal.AsArray(((Result<int>.Failure)failed).Errors),
                ImmutableCollectionsMarshal.AsArray(failure.Errors));
        }
    }

    [Fact]
    public void DefaultImmutableArray_ThrowsBeforeGuardingFn() =>
        Assert.Equal("source", Assert.Throws<ArgumentNullException>(
            () => default(ImmutableArray<string>).Sequence(default(Func<string, Result<int>>)!)).ParamName);
}

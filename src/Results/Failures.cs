namespace Results;

/// <summary>How a mapping <c>Sequence</c> handles failures.</summary>
public enum Failures
{
    /// <summary>Map every element and report every error.</summary>
    Accumulate,

    /// <summary>Stop at the first failure without mapping the rest.</summary>
    StopAtFirst,
}

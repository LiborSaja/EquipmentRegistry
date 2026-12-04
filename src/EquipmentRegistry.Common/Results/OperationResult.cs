using System.Diagnostics.CodeAnalysis;

namespace EquipmentRegistry.Common.Results;

/// <summary>
/// Result of an operation that either succeeds with a value or fails with an expected error.
/// </summary>
/// <typeparam name="T">Type of the value returned on success.</typeparam>
public sealed class OperationResult<T>
{
    private OperationResult(T? value, OperationError? error)
    {
        Value = value;
        Error = error;
        IsSuccess = error is null;
    }

    /// <summary>
    /// True when the operation succeeded; then <see cref="Value"/> is set, otherwise <see cref="Error"/> is set.
    /// </summary>
    [MemberNotNullWhen(true, nameof(Value))]
    [MemberNotNullWhen(false, nameof(Error))]
    public bool IsSuccess { get; }

    /// <summary>
    /// The value of a successful operation.
    /// </summary>
    public T? Value { get; }

    /// <summary>
    /// The error of a failed operation.
    /// </summary>
    public OperationError? Error { get; }

    /// <summary>
    /// Creates a successful result.
    /// </summary>
    /// <param name="value">The resulting value.</param>
    /// <returns>The successful result.</returns>
    public static OperationResult<T> Success(T value)
    {
        var result = new OperationResult<T>(value, null);
        return result;
    }

    /// <summary>
    /// Creates a failed result.
    /// </summary>
    /// <param name="error">The reason of the failure.</param>
    /// <returns>The failed result.</returns>
    public static OperationResult<T> Failure(OperationError error)
    {
        var result = new OperationResult<T>(default, error);
        return result;
    }
}

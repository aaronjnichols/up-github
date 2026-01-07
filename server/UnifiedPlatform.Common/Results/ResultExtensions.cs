namespace UnifiedPlatform.Common.Results;

/// <summary>
/// Contains extension methods for working with <see cref="Result"/> and <see cref="Result{T}"/>.
/// </summary>
public static class ResultExtensions
{
    /// <summary>
    /// Matches the result state and executes the corresponding function.
    /// </summary>
    /// <typeparam name="T">The return type of the functions.</typeparam>
    /// <param name="result">The result.</param>
    /// <param name="onSuccess">The function to execute on success.</param>
    /// <param name="onFailure">The function to execute on failure.</param>
    /// <returns>The outcome of the executed function.</returns>
    public static T Match<T>(
        this Result result,
        Func<T> onSuccess,
        Func<Error, T> onFailure)
    {
        return result.IsSuccess ? onSuccess() : onFailure(result.Error);
    }

    /// <summary>
    /// Matches the result state and executes the corresponding function with the value.
    /// </summary>
    /// <typeparam name="T">The return type of the functions.</typeparam>
    /// <typeparam name="TValue">The type of the result value.</typeparam>
    /// <param name="result">The result.</param>
    /// <param name="onSuccess">The function to execute on success.</param>
    /// <param name="onFailure">The function to execute on failure.</param>
    /// <returns>The outcome of the executed function.</returns>
    public static T Match<T, TValue>(
        this Result<TValue> result,
        Func<TValue, T> onSuccess,
        Func<Error, T> onFailure)
    {
        return result.IsSuccess ? onSuccess(result.Value) : onFailure(result.Error);
    }

    /// <summary>
    /// Transforms the value of a successful result using the specified mapper.
    /// </summary>
    /// <typeparam name="TIn">The input value type.</typeparam>
    /// <typeparam name="TOut">The output value type.</typeparam>
    /// <param name="result">The result.</param>
    /// <param name="mapper">The mapping function.</param>
    /// <returns>A new result containing the mapped value, or the original failure.</returns>
    public static Result<TOut> Map<TIn, TOut>(
        this Result<TIn> result,
        Func<TIn, TOut> mapper)
    {
        return result.IsSuccess
            ? Result<TOut>.Success(mapper(result.Value))
            : Result<TOut>.Failure(result.Error);
    }

    /// <summary>
    /// Chains another result-returning operation if the current result is successful.
    /// </summary>
    /// <typeparam name="TIn">The input value type.</typeparam>
    /// <typeparam name="TOut">The output value type.</typeparam>
    /// <param name="result">The result.</param>
    /// <param name="binder">The chaining function.</param>
    /// <returns>The result of the binder function, or the original failure.</returns>
    public static Result<TOut> Bind<TIn, TOut>(
        this Result<TIn> result,
        Func<TIn, Result<TOut>> binder)
    {
        return result.IsSuccess
            ? binder(result.Value)
            : Result<TOut>.Failure(result.Error);
    }

    /// <summary>
    /// Transforms the value of a successful result asynchronously.
    /// </summary>
    /// <typeparam name="TIn">The input value type.</typeparam>
    /// <typeparam name="TOut">The output value type.</typeparam>
    /// <param name="result">The result.</param>
    /// <param name="mapper">The asynchronous mapping function.</param>
    /// <returns>A task representing the result of the mapping.</returns>
    public static async Task<Result<TOut>> MapAsync<TIn, TOut>(
        this Result<TIn> result,
        Func<TIn, Task<TOut>> mapper)
    {
        return result.IsSuccess
            ? Result<TOut>.Success(await mapper(result.Value))
            : Result<TOut>.Failure(result.Error);
    }

    /// <summary>
    /// Chains another result-returning operation asynchronously if the current result is successful.
    /// </summary>
    /// <typeparam name="TIn">The input value type.</typeparam>
    /// <typeparam name="TOut">The output value type.</typeparam>
    /// <param name="result">The result.</param>
    /// <param name="binder">The asynchronous chaining function.</param>
    /// <returns>A task representing the result of the binder function.</returns>
    public static async Task<Result<TOut>> BindAsync<TIn, TOut>(
        this Result<TIn> result,
        Func<TIn, Task<Result<TOut>>> binder)
    {
        return result.IsSuccess
            ? await binder(result.Value)
            : Result<TOut>.Failure(result.Error);
    }

    /// <summary>
    /// Executes an action if the result is successful and returns the original result.
    /// </summary>
    /// <typeparam name="T">The type of the result value.</typeparam>
    /// <param name="result">The result.</param>
    /// <param name="action">The action to execute.</param>
    /// <returns>The original result.</returns>
    public static Result<T> Tap<T>(
        this Result<T> result,
        Action<T> action)
    {
        if (result.IsSuccess)
        {
            action(result.Value);
        }

        return result;
    }

    /// <summary>
    /// Returns the value if the result is successful, or the specified default value.
    /// </summary>
    /// <typeparam name="T">The type of the result value.</typeparam>
    /// <param name="result">The result.</param>
    /// <param name="defaultValue">The value to return if the result is a failure.</param>
    /// <returns>The value or the default.</returns>
    public static T? GetValueOrDefault<T>(this Result<T> result, T? defaultValue = default)
    {
        return result.IsSuccess ? result.Value : defaultValue;
    }

    /// <summary>
    /// Executes an action if the result is successful.
    /// </summary>
    /// <param name="result">The result.</param>
    /// <param name="action">The action to execute.</param>
    /// <returns>The original result.</returns>
    public static Result OnSuccess(this Result result, Action action)
    {
        if (result.IsSuccess)
        {
            action();
        }

        return result;
    }

    /// <summary>
    /// Executes an action if the result is a failure.
    /// </summary>
    /// <param name="result">The result.</param>
    /// <param name="action">The action to execute with the error.</param>
    /// <returns>The original result.</returns>
    public static Result OnFailure(this Result result, Action<Error> action)
    {
        if (result.IsFailure)
        {
            action(result.Error);
        }

        return result;
    }

    /// <summary>
    /// Ensures that the value of a successful result satisfies a predicate.
    /// </summary>
    /// <typeparam name="T">The type of the result value.</typeparam>
    /// <param name="result">The result.</param>
    /// <param name="predicate">The condition to satisfy.</param>
    /// <param name="error">The error to return if the predicate fails.</param>
    /// <returns>The original result if the condition is met, otherwise a failed result.</returns>
    public static Result<T> Ensure<T>(
        this Result<T> result,
        Func<T, bool> predicate,
        Error error)
    {
        if (result.IsFailure)
        {
            return result;
        }

        return predicate(result.Value) ? result : Result<T>.Failure(error);
    }

    /// <summary>
    /// Combines two results into a tuple if both are successful.
    /// </summary>
    /// <typeparam name="T1">The first value type.</typeparam>
    /// <typeparam name="T2">The second value type.</typeparam>
    /// <param name="first">The first result.</param>
    /// <param name="second">The second result.</param>
    /// <returns>A combined result containing a tuple of the values, or the first failure encountered.</returns>
    public static Result<(T1, T2)> Combine<T1, T2>(
        this Result<T1> first,
        Result<T2> second)
    {
        if (first.IsFailure)
        {
            return Result<(T1, T2)>.Failure(first.Error);
        }

        if (second.IsFailure)
        {
            return Result<(T1, T2)>.Failure(second.Error);
        }

        return Result<(T1, T2)>.Success((first.Value, second.Value));
    }
}

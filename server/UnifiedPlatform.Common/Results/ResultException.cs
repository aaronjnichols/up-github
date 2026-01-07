namespace UnifiedPlatform.Common.Results;

/// <summary>
/// Exception thrown when a failed <see cref="Result"/> is used in a context that requires success.
/// </summary>
public class ResultException : Exception
{
    /// <summary>
    /// Gets the error associated with the exception.
    /// </summary>
    public Error Error { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="ResultException"/> class.
    /// </summary>
    /// <param name="error">The error.</param>
    public ResultException(Error error) : base($"{error.Code}: {error.Description}")
    {
        Error = error;
    }
}

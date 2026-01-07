namespace UnifiedPlatform.Common.Results;

/// <summary>
/// Represents an error with a code and a description.
/// </summary>
/// <param name="Code">A unique code identifier for the error.</param>
/// <param name="Description">A human-readable description of the error.</param>
public sealed record Error(string Code, string Description)
{
    /// <summary>
    /// Represents a "no error" state.
    /// </summary>
    public static readonly Error None = new(string.Empty, string.Empty);

    /// <summary>
    /// Creates a Not Found error.
    /// </summary>
    /// <param name="entityName">The name of the entity that was not found.</param>
    /// <param name="id">The identifier of the entity.</param>
    /// <returns>A new <see cref="Error"/> instance.</returns>
    public static Error NotFound(string entityName, object id) =>
        new("NotFound", $"{entityName} with id '{id}' was not found.");

    /// <summary>
    /// Creates a Validation error.
    /// </summary>
    /// <param name="description">The validation failure description.</param>
    /// <returns>A new <see cref="Error"/> instance.</returns>
    public static Error Validation(string description) =>
        new("Validation", description);

    /// <summary>
    /// Creates a Conflict error.
    /// </summary>
    /// <param name="description">The conflict description.</param>
    /// <returns>A new <see cref="Error"/> instance.</returns>
    public static Error Conflict(string description) =>
        new("Conflict", description);

    /// <summary>
    /// Creates an Unauthorized error.
    /// </summary>
    /// <param name="description">The authorization failure description.</param>
    /// <returns>A new <see cref="Error"/> instance.</returns>
    public static Error Unauthorized(string description = "User is not authorized to perform this action.") =>
        new("Unauthorized", description);

    /// <summary>
    /// Creates a Forbidden error.
    /// </summary>
    /// <param name="description">The forbidden access description.</param>
    /// <returns>A new <see cref="Error"/> instance.</returns>
    public static Error Forbidden(string description = "Access to this resource is forbidden.") =>
        new("Forbidden", description);

    /// <summary>
    /// Creates an Internal server error.
    /// </summary>
    /// <param name="description">The internal error description.</param>
    /// <returns>A new <see cref="Error"/> instance.</returns>
    public static Error Internal(string description = "An internal error occurred.") =>
        new("Internal", description);
}

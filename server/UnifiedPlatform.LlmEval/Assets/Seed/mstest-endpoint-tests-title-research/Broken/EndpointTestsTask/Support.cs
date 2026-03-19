namespace EndpointTestsTask;

public sealed class Error
{
    private Error(string code, string message)
    {
        Code = code;
        Message = message;
    }

    public string Code { get; }
    public string Message { get; }

    public static Error NotFound(string message) => new("NotFound", message);
    public static Error Validation(string message) => new("Validation", message);
}

public sealed class Result<T>
{
    private Result(T? value, Error? error)
    {
        Value = value;
        Error = error;
    }

    public T? Value { get; }
    public Error? Error { get; }
    public bool IsSuccess => Error is null;

    public static Result<T> Success(T value) => new(value, null);
    public static Result<T> Failure(Error error) => new(default, error);
}

public sealed class RequestViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
}

public interface IRequestService
{
    Task<Result<RequestViewModel>> CreateAsync(string requestJson, CancellationToken cancellationToken);
    Task<Result<RequestViewModel>> GetVisibleByIdAsync(int id, string username, bool isAdmin, CancellationToken cancellationToken);
    Task<RequestViewModel> RetryFailedStatusesAsync(int id, string username, bool isAdmin, CancellationToken cancellationToken);
}

public interface ICurrentUserService
{
    string GetCurrentUser();
}

public interface IClaimsService
{
    Task<bool> HasClaimAsync(string username, string claim);
}

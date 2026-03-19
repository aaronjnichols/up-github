using Microsoft.EntityFrameworkCore;

namespace ReviewServiceTask;

public interface IClock
{
    DateTimeOffset UtcNow { get; }
}

public sealed class FixedClock(DateTimeOffset utcNow) : IClock
{
    public DateTimeOffset UtcNow { get; } = utcNow;
}

public sealed class Error
{
    private Error(string code, string message)
    {
        Code = code;
        Message = message;
    }

    public string Code { get; }
    public string Message { get; }

    public static Error Forbidden(string message) => new("Forbidden", message);
    public static Error NotFound(string message) => new("NotFound", message);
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

public sealed class ReviewRequest
{
    public int Id { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public long ModifiedUtc { get; set; }
    public string ModifiedBy { get; set; } = string.Empty;
    public bool IsDeleted { get; set; }
    public List<ReviewRequestSet> RequestSets { get; set; } = [];
}

public sealed class ReviewRequestSet
{
    public int Id { get; set; }
    public int RequestId { get; set; }
    public ReviewRequest Request { get; set; } = null!;
    public string Status { get; set; } = string.Empty;
    public long ModifiedUtc { get; set; }
    public string ModifiedBy { get; set; } = string.Empty;
    public bool IsDeleted { get; set; }
    public List<ReviewRequestFile> Files { get; set; } = [];
}

public sealed class ReviewRequestFile
{
    public int Id { get; set; }
    public int RequestSetId { get; set; }
    public ReviewRequestSet RequestSet { get; set; } = null!;
    public string Status { get; set; } = string.Empty;
    public string FileUrl { get; set; } = string.Empty;
    public long ModifiedUtc { get; set; }
    public string ModifiedBy { get; set; } = string.Empty;
    public bool IsDeleted { get; set; }
}

public sealed class ReviewDbContext(DbContextOptions<ReviewDbContext> options) : DbContext(options)
{
    public DbSet<ReviewRequest> Requests => Set<ReviewRequest>();
    public DbSet<ReviewRequestSet> RequestSets => Set<ReviewRequestSet>();
    public DbSet<ReviewRequestFile> RequestFiles => Set<ReviewRequestFile>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ReviewRequest>()
            .HasMany(x => x.RequestSets)
            .WithOne(x => x.Request)
            .HasForeignKey(x => x.RequestId);

        modelBuilder.Entity<ReviewRequestSet>()
            .HasMany(x => x.Files)
            .WithOne(x => x.RequestSet)
            .HasForeignKey(x => x.RequestSetId);
    }
}

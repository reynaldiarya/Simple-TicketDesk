namespace SimpleTicketDesk.Application.Common;

// Service operation result so business-rule failures can be handled by controllers without throwing exceptions.
public class ServiceResult
{
    public bool Succeeded { get; }

    public string? Error { get; }

    protected ServiceResult(bool succeeded, string? error)
    {
        Succeeded = succeeded;
        Error = error;
    }

    public static ServiceResult Success() => new(true, null);

    public static ServiceResult Failure(string error) => new(false, error);
}

// Generic variant for operations that return a value (for example the new ticket id).
public sealed class ServiceResult<T> : ServiceResult
{
    public T? Value { get; }

    private ServiceResult(bool succeeded, T? value, string? error)
        : base(succeeded, error)
    {
        Value = value;
    }

    public static ServiceResult<T> Success(T value) => new(true, value, null);

    public static new ServiceResult<T> Failure(string error) => new(false, default, error);
}

namespace SimpleTicketDesk.Application.Common;

// Hasil operasi service agar kegagalan aturan bisnis bisa ditangani controller tanpa melempar exception.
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

// Versi generik untuk operasi yang menghasilkan nilai (misalnya id tiket baru).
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

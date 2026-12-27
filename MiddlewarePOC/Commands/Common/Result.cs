namespace MiddlewarePOC.Commands.Common;

// IsTransient: the same command may work later, because a system was down or busy.
public sealed record Error(string Code, string Message, bool IsTransient = false);

// Says whether a call worked. Expected failures are returned, not thrown.
public class Result
{
	public Error? Error { get; }
	public bool IsSuccess => Error is null;

	protected Result(Error? error) => Error = error;

	public static Result Success() => new(null);
	public static Result Failure(Error error) => new(error);
}

public sealed class Result<T> : Result
{
	private readonly T? _value;

	private Result(T? value, Error? error) : base(error) => _value = value;

	public T Value => IsSuccess ? _value! : throw new InvalidOperationException($"No value: {Error!.Message}");

	public static Result<T> Success(T value) => new(value, null);
	public static new Result<T> Failure(Error error) => new(default, error);
}

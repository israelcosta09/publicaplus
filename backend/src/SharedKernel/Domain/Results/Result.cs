namespace PublicaPlus.SharedKernel.Domain.Results;

public readonly record struct DomainError(string Code, string Message);

public readonly record struct Result(bool IsSuccess, DomainError? Error)
{
    public bool IsFailure => !IsSuccess;

    public static Result Success() => new(true, null);

    public static Result Failure(string code, string message) =>
        new(false, new DomainError(code, message));

    public static Result NotFound(string message) =>
        Failure("NOT_FOUND", message);
}

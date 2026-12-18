namespace OpsControl.Application.Common;

/// <summary>
/// Qué tipo de fallo esperado ocurrió. La API lo traduce a un código HTTP; la aplicación no sabe nada de HTTP.
/// </summary>
public enum ErrorType
{
    Validation,
    NotFound,
    Conflict,
}

/// <summary>
/// Un fallo esperado del negocio: un código estable (para el frontend y los logs) y un mensaje para el usuario.
/// Se llama AppError y no Error: «Error» es palabra reservada de Visual Basic (CA1716).
/// </summary>
public sealed record AppError(string Code, string Message, ErrorType Type)
{
    public static AppError NotFound(string code, string message) => new(code, message, ErrorType.NotFound);

    public static AppError Conflict(string code, string message) => new(code, message, ErrorType.Conflict);

    public static AppError Validation(string code, string message) => new(code, message, ErrorType.Validation);
}

/// <summary>
/// Resultado de un caso de uso que no devuelve datos. Los fallos esperados (no existe, ya existe) viajan como valor;
/// las excepciones quedan para lo inesperado (la base de datos se cayó).
/// </summary>
public class Result
{
    protected Result(AppError? error) => Error = error;

    public AppError? Error { get; }

    public bool IsSuccess => Error is null;

    public static Result Success() => new(null);

    public static Result Failure(AppError error) => new(error);

    public static implicit operator Result(AppError error) => Failure(error);
}

/// <summary>Resultado con valor: o trae <see cref="Value"/> o trae <see cref="Result.Error"/>, nunca los dos.</summary>
public sealed class Result<T> : Result
{
    private readonly T? _value;

    private Result(T value) : base(null) => _value = value;

    private Result(AppError error) : base(error) { }

    public T Value => IsSuccess ? _value! : throw new InvalidOperationException("Un resultado fallido no tiene valor.");

    // Sin fábricas estáticas en el tipo genérico (CA1000): las conversiones implícitas permiten
    // escribir "return dto;" o "return DataSourceErrors.NotFound(id);" en el caso de uso
    public static implicit operator Result<T>(T value) => new(value);

    public static implicit operator Result<T>(AppError error) => new(error);
}

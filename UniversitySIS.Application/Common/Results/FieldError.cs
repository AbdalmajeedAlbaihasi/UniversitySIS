namespace UniversitySIS.Application.Common.Results;

public sealed record FieldError
{
    public string Field { get; }
    public string Code { get; }
    public string Message { get; }

    public FieldError(string field, string code, string message)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(field);
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        ArgumentException.ThrowIfNullOrWhiteSpace(message);

        Field = field;
        Code = code;
        Message = message;
    }
}
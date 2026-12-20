namespace UniversitySIS.Application.Common.Results
{
    public sealed record Error
    {
        public string Code { get; }

        public string Description { get; }

        public ErrorType Type { get; }

        public IReadOnlyList<FieldError> Fields { get; } = Array.Empty<FieldError>();

        public static Error None { get; } = new();

        private Error()
        {
            Code = string.Empty;
            Description = string.Empty;
            Type = ErrorType.None;
        }

        public Error(string code, string description, ErrorType type,
            IEnumerable<FieldError>? fields = null)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(code);
            ArgumentException.ThrowIfNullOrWhiteSpace(description);

            if (!Enum.IsDefined(type) || type == ErrorType.None)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(type),
                    "A valid error type must be provided.");
            }

            var copy = fields?.ToArray() ?? Array.Empty<FieldError>();
            if (copy.Any(item => item is null))
                throw new ArgumentException("Invalid field error.", nameof(fields));

            if (copy.Length > 0)
                Fields = Array.AsReadOnly(copy);

            Code = code;
            Description = description;
            Type = type;
        }
    }
}
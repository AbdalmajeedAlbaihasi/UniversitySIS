namespace UniversitySIS.Application.Common.Results
{
    public sealed record Error
    {
        public string Code { get; }

        public string Description { get; }

        public ErrorType Type { get; }

        public static Error None { get; } = new();

        private Error()
        {
            Code = string.Empty;
            Description = string.Empty;
            Type = ErrorType.None;
        }

        public Error(string code, string description, ErrorType type)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(code);
            ArgumentException.ThrowIfNullOrWhiteSpace(description);

            if (!Enum.IsDefined(type) || type == ErrorType.None)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(type),
                    "A valid error type must be provided.");
            }

            Code = code;
            Description = description;
            Type = type;
        }
    }
}
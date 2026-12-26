using UniversitySIS.Application.Common.Results;

namespace UniversitySIS.Application.Common.Validation;

public static class RowVersionValidator
{
    public static byte[] Validate(string? value, List<FieldError> errors)
    {
        ArgumentNullException.ThrowIfNull(errors);

        if (string.IsNullOrWhiteSpace(value))
        {
            errors.Add(new FieldError("rowVersion", "Validation.Required", "Row version is required."));
            return Array.Empty<byte>();
        }

        var bytes = new byte[8];

        if (value.Length != 12 || !Convert.TryFromBase64String(value, bytes, out var written) ||
            written != 8 || Convert.ToBase64String(bytes) != value)
        {
            errors.Add(new FieldError("rowVersion", "Validation.InvalidRowVersion", "Invalid row version."));
            return Array.Empty<byte>();
        }

        return bytes;
    }
}

namespace UniversitySIS.Domain.Common
{
    public abstract class AuditableEntity : BaseEntity
    {
        public DateTimeOffset CreatedAt { get; private set; }
        public string? CreatedBy { get; private set; }

        public DateTimeOffset? UpdatedAt { get; private set; }
        public string? UpdatedBy { get; private set; }

        public void SetCreated(string? userId, DateTimeOffset timestamp)
        {
            if (CreatedAt != default)
                throw new InvalidOperationException(
                    "Creation information has already been set.");

            if (timestamp == default)
                throw new ArgumentOutOfRangeException(
                    nameof(timestamp),
                    "Creation timestamp cannot be the default value.");

            CreatedAt = timestamp.ToUniversalTime();
            CreatedBy = userId;
        }

        public void SetUpdated(string? userId, DateTimeOffset timestamp)
        {
            if (CreatedAt == default)
                throw new InvalidOperationException(
                    "Creation information must be set before updating.");

            if (timestamp < CreatedAt)
                throw new ArgumentOutOfRangeException(
                    nameof(timestamp),
                    "Update timestamp cannot be earlier than creation timestamp.");

            if (UpdatedAt.HasValue && timestamp < UpdatedAt.Value)
                throw new ArgumentOutOfRangeException(
                    nameof(timestamp),
                    "Update timestamp cannot be earlier than the previous update.");

            UpdatedAt = timestamp.ToUniversalTime();
            UpdatedBy = userId;
        }
    }
}

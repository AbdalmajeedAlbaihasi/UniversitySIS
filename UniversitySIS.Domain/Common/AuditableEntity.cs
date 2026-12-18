using System;
using System.Collections.Generic;
using System.Text;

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
            CreatedAt = timestamp;
            CreatedBy = userId;
        }

        public void SetUpdated(string? updatedBy, DateTimeOffset timestamp)
        {
            UpdatedAt = timestamp;
            UpdatedBy = updatedBy;
        }
    }
}

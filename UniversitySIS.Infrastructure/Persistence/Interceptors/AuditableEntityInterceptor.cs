using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using UniversitySIS.Application.Interfaces.Services;
using UniversitySIS.Domain.Common;

namespace UniversitySIS.Infrastructure.Persistence.Interceptors
{
    public sealed class AuditableEntityInterceptor
        : SaveChangesInterceptor
    {
        private readonly IAuditActor _auditActor;
        private readonly TimeProvider _timeProvider;

        public AuditableEntityInterceptor(IAuditActor auditActor,TimeProvider timeProvider)
        {
            _auditActor = auditActor;
            _timeProvider = timeProvider;
        }

        public override InterceptionResult<int> SavingChanges(
            DbContextEventData eventData,
            InterceptionResult<int> result)
        {
            UpdateAuditInformation(eventData.Context);

            return result;
        }

        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData,
            InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
        {
            UpdateAuditInformation(eventData.Context);

            return ValueTask.FromResult(result);
        }

        private void UpdateAuditInformation(DbContext? context)
        {
            if (context is null)
                return;

            var entries = context.ChangeTracker.Entries<AuditableEntity>()
                .Where(e => e.State is EntityState.Added or EntityState.Modified)
                .ToArray();

            if (entries.Length == 0)
                return;

            var actorId = _auditActor.GetRequiredActorId();

            if (string.IsNullOrWhiteSpace(actorId) ||
                actorId.Length > 450)
            {
                throw new InvalidOperationException(
                    "A valid audit actor identifier is required.");
            }

            var now = _timeProvider.GetUtcNow().ToUniversalTime();

            foreach (var entry in entries)
            {
                if (entry.State == EntityState.Added)
                {
                    entry.Property(e => e.CreatedAt).CurrentValue = now;
                    entry.Property(e => e.CreatedBy).CurrentValue = actorId;
                    entry.Property(e => e.UpdatedAt).CurrentValue = null;
                    entry.Property(e => e.UpdatedBy).CurrentValue = null;
                    continue;
                }

                entry.Property(e => e.CreatedAt).IsModified = false;
                entry.Property(e => e.CreatedBy).IsModified = false;
                entry.Property(e => e.UpdatedAt).CurrentValue = now;
                entry.Property(e => e.UpdatedBy).CurrentValue = actorId;
                entry.Property(e => e.UpdatedAt).IsModified = true;
                entry.Property(e => e.UpdatedBy).IsModified = true;
            }
        }
    }
}

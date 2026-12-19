using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using UniversitySIS.Application.Interfaces.Services;
using UniversitySIS.Domain.Common;

namespace UniversitySIS.Infrastructure.Persistence.Interceptors
{
    public sealed class AuditableEntityInterceptor
        : SaveChangesInterceptor
    {
        private readonly ICurrentUser _currentUser;
        private readonly TimeProvider _timeProvider;

        public AuditableEntityInterceptor(
            ICurrentUser currentUser,
            TimeProvider timeProvider)
        {
            _currentUser = currentUser;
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

            var userId = _currentUser.UserId;

            if (_currentUser.IsAuthenticated &&
                string.IsNullOrWhiteSpace(userId))
            {
                throw new InvalidOperationException("The authenticated user has no valid identifier.");
            }

            var timestamp = _timeProvider.GetUtcNow();

            var entries = context.ChangeTracker.Entries<AuditableEntity>();

            foreach (var entry in entries)
            {
                switch (entry.State)
                {
                    case EntityState.Added:

                        if (entry.Entity.CreatedAt == default)
                        {
                            entry.Entity.SetCreated(userId, timestamp);
                        }

                        break;

                    case EntityState.Modified:

                        entry.Property(e => e.CreatedAt)
                            .IsModified = false;

                        entry.Property(e => e.CreatedBy)
                            .IsModified = false;

                        entry.Entity.SetUpdated(userId, timestamp);

                        entry.Property(e => e.UpdatedAt)
                            .IsModified = true;

                        entry.Property(e => e.UpdatedBy)
                            .IsModified = true;

                        break;
                }
            }
        }
    }
}
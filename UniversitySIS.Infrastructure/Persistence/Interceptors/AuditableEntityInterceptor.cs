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

            var entries = context.ChangeTracker.Entries<AuditableEntity>()
                .Where(e => e.State is EntityState.Added or EntityState.Modified)
                .ToArray();

            if (entries.Length == 0)
                return;

            var authenticated = _currentUser.IsAuthenticated;
            var userId = authenticated ? _currentUser.UserId : null;

            if (authenticated && string.IsNullOrWhiteSpace(userId))
                throw new InvalidOperationException("The authenticated user has no valid identifier.");

            var now = _timeProvider.GetUtcNow().ToUniversalTime();

            foreach (var entry in entries)
            {
                if (entry.State == EntityState.Added)
                {
                    entry.Property(e => e.CreatedAt).CurrentValue = now;
                    entry.Property(e => e.CreatedBy).CurrentValue = userId;
                    entry.Property(e => e.UpdatedAt).CurrentValue = null;
                    entry.Property(e => e.UpdatedBy).CurrentValue = null;
                    continue;
                }

                entry.Property(e => e.CreatedAt).IsModified = false;
                entry.Property(e => e.CreatedBy).IsModified = false;
                entry.Property(e => e.UpdatedAt).CurrentValue = now;
                entry.Property(e => e.UpdatedBy).CurrentValue = userId;
                entry.Property(e => e.UpdatedAt).IsModified = true;
                entry.Property(e => e.UpdatedBy).IsModified = true;
            }
        }
    }
}
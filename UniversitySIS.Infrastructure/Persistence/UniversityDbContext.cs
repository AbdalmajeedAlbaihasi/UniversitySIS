using Microsoft.EntityFrameworkCore;
using UniversitySIS.Application.Common.Exceptions;
using UniversitySIS.Application.Interfaces.Persistence;
using UniversitySIS.Domain.Organization.Entities;
using UniversitySIS.Infrastructure.Persistence.Configurations.Common;
namespace UniversitySIS.Infrastructure.Persistence
{
    public sealed class UniversityDbContext : DbContext, IUnitOfWork
    {
        public UniversityDbContext(
            DbContextOptions<UniversityDbContext> options)
            : base(options)
        {
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.UseCollation(DatabaseCollations.Default);
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(UniversityDbContext).Assembly);
        }

        async Task<int> IUnitOfWork.SaveChangesAsync(CancellationToken cancellationToken)
        {
            try
            {
                return await base.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateConcurrencyException ex)
            {
                throw new ConcurrencyException(ex);
            }
        }
        public DbSet<University> Universities => Set<University>();

        public DbSet<UniversitySettings> UniversitySettings => Set<UniversitySettings>();

        public DbSet<Branch> Branches => Set<Branch>();
    }
}

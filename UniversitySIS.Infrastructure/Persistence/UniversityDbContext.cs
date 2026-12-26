using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using UniversitySIS.Application.Common.Exceptions;
using UniversitySIS.Application.Interfaces.Persistence;
using UniversitySIS.Application.Organization.Exceptions;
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

        private static bool IsDuplicateBranchCode(DbUpdateException exception)
        {
            if (exception.InnerException is not SqlException sqlException)
                return false;

            return sqlException.Errors.Cast<SqlError>().Any(error =>
                error.Number is 2601 or 2627 &&
                error.Message.Contains("'UX_Branches_UniversityId_Code'", StringComparison.Ordinal));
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
            catch (DbUpdateException ex) when (IsDuplicateBranchCode(ex))
            {
                throw new DuplicateBranchCodeException(ex);
            }
        }
        public DbSet<University> Universities => Set<University>();

        public DbSet<UniversitySettings> UniversitySettings => Set<UniversitySettings>();

        public DbSet<Branch> Branches => Set<Branch>();
    }
}

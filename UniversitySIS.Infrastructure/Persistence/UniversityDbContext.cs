using Microsoft.EntityFrameworkCore;
using UniversitySIS.Application.Interfaces.Persistence;
using UniversitySIS.Domain.Organization.Entities;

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

            modelBuilder.ApplyConfigurationsFromAssembly(typeof(UniversityDbContext).Assembly);
        }

        public DbSet<University> Universities => Set<University>();

        public DbSet<UniversitySettings> UniversitySettings => Set<UniversitySettings>();

        public DbSet<Branch> Branches => Set<Branch>();
    }
}

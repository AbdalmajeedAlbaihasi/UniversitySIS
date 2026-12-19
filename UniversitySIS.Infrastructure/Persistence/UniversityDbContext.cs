using Microsoft.EntityFrameworkCore;
using UniversitySIS.Application.Interfaces.Persistence;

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
    }
}
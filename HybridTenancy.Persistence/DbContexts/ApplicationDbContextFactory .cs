using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using HybridTenancy.Persistence.DbContexts;

namespace HybridTenancy.Persistence
{
    public class ApplicationDbContextFactory : IDesignTimeDbContextFactory<ApplicationDbContext>
    {
        public ApplicationDbContext CreateDbContext(string[] args)
        {
            var optionsBuilder = new DbContextOptionsBuilder<ApplicationDbContext>();

            // Dummy connection for design-time only (won’t be used at runtime)
            optionsBuilder.UseNpgsql("Host=localhost;Database=DesignTimeTenantDb;Username=postgres;Password=yourpassword");

            return new ApplicationDbContext(optionsBuilder.Options);
        }
    }
}

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using HybridTenancy.Persistence.DbContexts;
using HybridTenancy.Application.Services;
using HybridTenancy.Shared.Enums;

namespace Persistence.Services
{
    public class EfCoreTenantMigrator : ITenantMigrator
    {
        private readonly TenantDbContext _sharedDbContext;
        private readonly ILogger<EfCoreTenantMigrator> _logger;
        private readonly IDbContextFactory<ApplicationDbContext> _isolatedContextFactory;

        public EfCoreTenantMigrator(
            TenantDbContext sharedDbContext,
            IDbContextFactory<ApplicationDbContext> isolatedContextFactory,
            ILogger<EfCoreTenantMigrator> logger)
        {
            _sharedDbContext = sharedDbContext;
            _isolatedContextFactory = isolatedContextFactory;
            _logger = logger;
        }

        public async Task ApplyMigrationsAsync(TenantInfo tenant)
        {
            try
            {
                if (tenant.Mode == TenantMode.Isolated)
                {
                    var optionsBuilder = new DbContextOptionsBuilder<ApplicationDbContext>();
                    optionsBuilder.UseNpgsql(tenant.ConnectionString);

                    using var isolatedContext = new ApplicationDbContext(optionsBuilder.Options);
                    await isolatedContext.Database.MigrateAsync();
                    _logger.LogInformation("Isolated tenant migrated: {TenantId}", tenant.TenantId);
                }
                else if (tenant.Mode == TenantMode.Shared)
                {
                    await _sharedDbContext.Database.MigrateAsync();
                    _logger.LogInformation("Shared DB migration completed for {TenantId}", tenant.TenantId);
                }
                else
                {
                    _logger.LogWarning("Unknown tenant mode: {TenantId}", tenant.TenantId);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Migration failed for tenant {TenantId}", tenant.TenantId);
                throw;
            }
        }
    }
}

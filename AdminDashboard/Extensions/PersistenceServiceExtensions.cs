using Microsoft.EntityFrameworkCore;
using ZadElealm.Core.Repositories;
using ZadElealm.Repository.Data.Datbases;
using ZadElealm.Repository.Repositories;

namespace AdminDashboard.Extensions;

public static class PersistenceServiceExtensions
{
    public static IServiceCollection AddPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<AppDbContext>(options =>
            options.UseSqlServer(SqlServerConnectionString.WithoutMultipleActiveResultSets(
                configuration.GetConnectionString("DefaultConnection"))));
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        return services;
    }
}

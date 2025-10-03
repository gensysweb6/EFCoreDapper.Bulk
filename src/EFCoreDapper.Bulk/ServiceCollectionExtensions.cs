using Microsoft.Extensions.DependencyInjection;
using System;

#if NET8_0
using Microsoft.EntityFrameworkCore;
#endif

namespace EFCoreDapper.Bulk
{
    public static class ServiceCollectionExtensions
    {
        public static IServiceCollection AddDapperBulkServices(this IServiceCollection services, Action<BulkOptions>? configure = null)
        {
            var options = new BulkOptions();
            configure?.Invoke(options);

            services.AddSingleton(options);
            services.AddScoped<IBulkService, DapperBulkService>();

            return services;
        }

#if NET8_0
        public static IServiceCollection AddEFCoreBulkServices<TDbContext>(this IServiceCollection services, Action<BulkOptions>? configure = null) where TDbContext : DbContext
        {
            var options = new BulkOptions();
            configure?.Invoke(options);

            services.AddSingleton(options);
            services.AddScoped<DbContext, TDbContext>();
            services.AddScoped<IEFCoreBulkService, EFCoreBulkService>();

            return services;
        }
#endif
    }
}

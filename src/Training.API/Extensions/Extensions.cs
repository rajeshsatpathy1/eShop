using eShop.Training.API.Interceptors;

namespace eShop.Training.API.Extensions;

public static class Extensions
{
    public static void AddApplicationServices(this IHostApplicationBuilder builder)
    {
        // TrainingCatalogContext — reads from catalogdb, no migrations
        builder.AddNpgsqlDbContext<TrainingCatalogContext>("catalogdb");

        // OrderingContext — reads from orderingdb, no migrations
        // Uses the single-arg constructor (IMediator is not registered here, by design)
        builder.AddNpgsqlDbContext<OrderingContext>("orderingdb");

        // Scoped interceptor used by AP-1 and AP-2 to count DB round-trips
        builder.Services.AddScoped<QueryCounterInterceptor>();
    }
}

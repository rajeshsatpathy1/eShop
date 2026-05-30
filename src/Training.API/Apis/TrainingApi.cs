namespace eShop.Training.API.Apis;

public static class TrainingApi
{
    public static IEndpointRouteBuilder MapTrainingApi(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/training");

        // Health probe — confirms Training.API is reachable from WebApp
        group.MapGet("/ping", () => new { status = "ok", service = "training-api" })
             .WithName("TrainingPing")
             .WithSummary("Training API health ping");

        // Anti-pattern endpoint groups will be registered here as each AP is implemented:
        // group.MapNplusOneEndpoints();        // AP-1
        // group.MapCartesianExplosionEndpoints(); // AP-2
        // group.MapClientSideEvalEndpoints();    // AP-3
        // group.MapOverfetchingEndpoints();      // AP-4
        // group.MapPaginationEndpoints();        // AP-5
        // group.MapSyncQueriesEndpoints();       // AP-6
        // group.MapAsNoTrackingEndpoints();      // AP-7
        // group.MapMissingIndexEndpoints();      // AP-8

        return app;
    }
}

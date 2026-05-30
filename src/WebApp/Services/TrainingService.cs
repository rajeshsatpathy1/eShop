namespace eShop.WebApp.Services;

/// <summary>
/// Typed HttpClient for the Training.API microservice.
/// Individual anti-pattern demos will add typed methods here as they are implemented.
/// </summary>
public class TrainingService(HttpClient httpClient)
{
    /// <summary>Generic GET helper used by demo pages before a typed method exists.</summary>
    public Task<T?> GetAsync<T>(string path) =>
        httpClient.GetFromJsonAsync<T>(path);
}

using System.Net.Http.Json;
using Microsoft.Extensions.Options;

namespace Proyecto2.Services.Api;

public interface IApiClient
{
    Task<T?> GetAsync<T>(string relativePath, CancellationToken cancellationToken = default);
    Task<ApiResponse?> PostAsync<TRequest>(string relativePath, TRequest body, CancellationToken cancellationToken = default);
    Task<ApiResponse<TResponse>?> PostAsync<TRequest, TResponse>(string relativePath, TRequest body, CancellationToken cancellationToken = default);
    Task<ApiResponse?> PutAsync<TRequest>(string relativePath, TRequest body, CancellationToken cancellationToken = default);
    Task<ApiResponse?> DeleteAsync(string relativePath, CancellationToken cancellationToken = default);
}

public class ApiClient : IApiClient
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ApiOptions _options;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ILogger<ApiClient> _logger;

    public ApiClient(
        IHttpClientFactory httpClientFactory,
        IOptions<ApiOptions> options,
        IHttpContextAccessor httpContextAccessor,
        ILogger<ApiClient> logger)
    {
        _httpClientFactory = httpClientFactory;
        _options = options.Value;
        _httpContextAccessor = httpContextAccessor;
        _logger = logger;
    }

    public async Task<T?> GetAsync<T>(string relativePath, CancellationToken cancellationToken = default)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, relativePath);
        AttachCookies(request);
        var client = CreateClient();
        using var response = await client.SendAsync(request, cancellationToken);
        await EnsureSuccessAsync(response);
        return await response.Content.ReadFromJsonAsync<T>(cancellationToken: cancellationToken);
    }

    public async Task<ApiResponse?> PostAsync<TRequest>(string relativePath, TRequest body, CancellationToken cancellationToken = default)
    {
        using var response = await SendWithBodyAsync(relativePath, HttpMethod.Post, body, cancellationToken, ensureSuccess: false);
        return await ReadApiResponseOrThrowAsync<ApiResponse>(response, cancellationToken);
    }

    public async Task<ApiResponse<TResponse>?> PostAsync<TRequest, TResponse>(string relativePath, TRequest body, CancellationToken cancellationToken = default)
    {
        using var response = await SendWithBodyAsync(relativePath, HttpMethod.Post, body, cancellationToken, ensureSuccess: false);
        return await ReadApiResponseOrThrowAsync<ApiResponse<TResponse>>(response, cancellationToken);
    }

    public async Task<ApiResponse?> PutAsync<TRequest>(string relativePath, TRequest body, CancellationToken cancellationToken = default)
    {
        using var response = await SendWithBodyAsync(relativePath, HttpMethod.Put, body, cancellationToken, ensureSuccess: false);
        return await ReadApiResponseOrThrowAsync<ApiResponse>(response, cancellationToken);
    }

    public async Task<ApiResponse?> DeleteAsync(string relativePath, CancellationToken cancellationToken = default)
    {
        var request = new HttpRequestMessage(HttpMethod.Delete, relativePath);
        AttachCookies(request);
        var client = CreateClient();
        using var response = await client.SendAsync(request, cancellationToken);
        if (response.IsSuccessStatusCode)
        {
            return await response.Content.ReadFromJsonAsync<ApiResponse>(cancellationToken: cancellationToken);
        }

        var parsed = await TryReadApiResponseAsync<ApiResponse>(response, cancellationToken);
        if (parsed is not null)
        {
            return parsed;
        }

        await EnsureSuccessAsync(response);
        return null;
    }

    private HttpClient CreateClient()
    {
        EnsureBaseUrl();
        var client = _httpClientFactory.CreateClient("Proyecto2Api");
        return client;
    }

    private async Task<HttpResponseMessage> SendWithBodyAsync<T>(string relativePath, HttpMethod method, T body, CancellationToken cancellationToken, bool ensureSuccess = true)
    {
        var request = new HttpRequestMessage(method, relativePath)
        {
            Content = JsonContent.Create(body)
        };
        AttachCookies(request);
        var client = CreateClient();
        var response = await client.SendAsync(request, cancellationToken);
        if (ensureSuccess)
        {
            await EnsureSuccessAsync(response);
        }
        return response;
    }

    private void AttachCookies(HttpRequestMessage request)
    {
        var context = _httpContextAccessor.HttpContext;
        if (context is null)
        {
            return;
        }

        if (context.Request.Headers.TryGetValue("Cookie", out var cookieHeader))
        {
            request.Headers.TryAddWithoutValidation("Cookie", cookieHeader.ToString());
        }
    }

    private async Task EnsureSuccessAsync(HttpResponseMessage response)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        var content = await response.Content.ReadAsStringAsync();
        _logger.LogWarning("Error al llamar al API ({StatusCode}): {Body}", response.StatusCode, content);
        response.EnsureSuccessStatusCode();
    }

    private void EnsureBaseUrl()
    {
        if (string.IsNullOrWhiteSpace(_options.BaseUrl))
        {
            throw new InvalidOperationException("ApiSettings:BaseUrl no está configurado.");
        }
    }

    private async Task<T?> ReadApiResponseOrThrowAsync<T>(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode)
        {
            return await response.Content.ReadFromJsonAsync<T>(cancellationToken: cancellationToken);
        }

        var parsed = await TryReadApiResponseAsync<T>(response, cancellationToken);
        if (parsed is not null)
        {
            return parsed;
        }

        await EnsureSuccessAsync(response);
        return default;
    }

    private async Task<T?> TryReadApiResponseAsync<T>(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        try
        {
            return await response.Content.ReadFromJsonAsync<T>(cancellationToken: cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "No fue posible deserializar la respuesta del API ({StatusCode}).", response.StatusCode);
            return default;
        }
    }
}

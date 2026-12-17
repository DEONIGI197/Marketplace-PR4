using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Marketplace.Wpf.Infrastructure;

public class ApiException(string message) : Exception(message);

/// <summary>
/// Единственное место, где WPF общается с сервером. Напрямую в БД клиент не лезет.
/// Адрес API меняется в BaseUrl.
/// </summary>
public static class ApiClient
{
    public const string BaseUrl = "http://localhost:5080/";

    private static readonly HttpClient Http = new()
    {
        BaseAddress = new Uri(BaseUrl),
        Timeout = TimeSpan.FromSeconds(20)
    };

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public static void SetToken(string? token) =>
        Http.DefaultRequestHeaders.Authorization =
            token == null ? null : new AuthenticationHeaderValue("Bearer", token);

    public static async Task<T> GetAsync<T>(string url) => await ReadAsync<T>(await SendAsync(HttpMethod.Get, url, null));

    public static async Task<T> PostAsync<T>(string url, object? body = null) =>
        await ReadAsync<T>(await SendAsync(HttpMethod.Post, url, body));

    public static async Task PostAsync(string url, object? body = null) =>
        (await SendAsync(HttpMethod.Post, url, body)).Dispose();

    public static async Task<T> PutAsync<T>(string url, object? body = null) =>
        await ReadAsync<T>(await SendAsync(HttpMethod.Put, url, body));

    public static async Task PutAsync(string url, object? body = null) =>
        (await SendAsync(HttpMethod.Put, url, body)).Dispose();

    public static async Task DeleteAsync(string url) =>
        (await SendAsync(HttpMethod.Delete, url, null)).Dispose();

    private static async Task<HttpResponseMessage> SendAsync(HttpMethod method, string url, object? body)
    {
        using var request = new HttpRequestMessage(method, url);
        if (body != null)
            request.Content = JsonContent.Create(body, body.GetType(), options: Json);

        HttpResponseMessage response;
        try
        {
            response = await Http.SendAsync(request);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            throw new ApiException("Не удаётся подключиться к серверу. Проверьте, что Marketplace.Api запущен.");
        }

        if (!response.IsSuccessStatusCode)
        {
            var message = await ReadErrorAsync(response);
            response.Dispose();
            throw new ApiException(message);
        }
        return response;
    }

    private static async Task<T> ReadAsync<T>(HttpResponseMessage response)
    {
        using (response)
        {
            var result = await response.Content.ReadFromJsonAsync<T>(Json);
            return result ?? throw new ApiException("Сервер вернул пустой ответ");
        }
    }

    private static async Task<string> ReadErrorAsync(HttpResponseMessage response)
    {
        try
        {
            var text = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(text);
            if (doc.RootElement.TryGetProperty("message", out var message) && message.GetString() is { Length: > 0 } m)
                return m;
        }
        catch { /* тело ответа не JSON - покажем стандартное сообщение */ }

        return response.StatusCode switch
        {
            HttpStatusCode.Unauthorized => "Необходимо войти в аккаунт",
            HttpStatusCode.Forbidden => "Недостаточно прав для этого действия",
            HttpStatusCode.NotFound => "Не найдено",
            _ => $"Ошибка сервера ({(int)response.StatusCode})"
        };
    }
}

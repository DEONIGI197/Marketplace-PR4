namespace Marketplace.Api.Services;

/// <summary>Ошибка бизнес-логики. Глобальный обработчик превращает её в JSON {"message": "..."}.</summary>
public class ApiException(string message, int statusCode = 400) : Exception(message)
{
    public int StatusCode { get; } = statusCode;
}

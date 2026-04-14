using System.Net;
using System.Net.Sockets;

namespace upr3.Services;

public sealed class IpService(HttpClient httpClient)
{
    private readonly HttpClient _httpClient = httpClient;

    public async Task<(bool Success, string Message)> LookupCountryAsync(string? ipInput, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(ipInput))
        {
            return (false, "IP адресът не може да е празен.");
        }

        var ipText = ipInput.Trim();

        if (!IPAddress.TryParse(ipText, out var address) || address.AddressFamily != AddressFamily.InterNetwork)
        {
            return (false, "Моля, въведете валиден IPv4 адрес.");
        }

        try
        {
            using var response = await SendWithRetryAsync(() => _httpClient.GetAsync($"https://ipapi.co/{ipText}/country_name/", cancellationToken), cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                return (false, $"Заявката за IP завърши със статус код {(int)response.StatusCode}.");
            }

            var country = (await response.Content.ReadAsStringAsync(cancellationToken)).Trim();

            if (string.IsNullOrWhiteSpace(country))
            {
                return (false, "Не беше върната информация за държава.");
            }

            return (true, country);
        }
        catch (HttpRequestException)
        {
            return (false, "Мрежова грешка при проверка на IP адреса.");
        }
        catch (TaskCanceledException)
        {
            return (false, "Заявката за IP адрес изтече.");
        }
    }

    private static async Task<HttpResponseMessage> SendWithRetryAsync(Func<Task<HttpResponseMessage>> action, CancellationToken cancellationToken)
    {
        const int maxAttempts = 2;

        for (var attempt = 1; attempt <= maxAttempts; attempt++)
        {
            try
            {
                return await action();
            }
            catch (HttpRequestException) when (attempt < maxAttempts)
            {
                await Task.Delay(TimeSpan.FromSeconds(1), cancellationToken);
            }
        }

        return await action();
    }
}

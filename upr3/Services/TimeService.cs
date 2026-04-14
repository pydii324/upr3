using HtmlAgilityPack;

namespace upr3.Services;

public sealed class TimeService(HttpClient httpClient)
{
    private readonly HttpClient _httpClient = httpClient;
    private const string SofiaClockUrl = "https://www.timeanddate.com/worldclock/bulgaria/sofia";

    public async Task<(bool Success, string Time, string Date, string Message)> GetCurrentSofiaTimeAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var html = await GetStringWithRetryAsync(SofiaClockUrl, cancellationToken);

            if (string.IsNullOrWhiteSpace(html))
            {
                return (false, string.Empty, string.Empty, "Страницата за време върна празно съдържание.");
            }

            var document = new HtmlDocument();
            document.LoadHtml(html);

            var timeNode = document.DocumentNode.SelectSingleNode("//*[@id='curclock']//*[@id='ct']")
                           ?? document.DocumentNode.SelectSingleNode("//h1[contains(normalize-space(.), 'Current Local Time in Sofia, Bulgaria')]/following::*[@id='ct'][1]");

            var dateNode = document.DocumentNode.SelectSingleNode("//*[@id='curclock']//*[@id='ctdat']")
                           ?? document.DocumentNode.SelectSingleNode("//h1[contains(normalize-space(.), 'Current Local Time in Sofia, Bulgaria')]/following::*[@id='ctdat'][1]");

            var currentTime = HtmlEntity.DeEntitize(timeNode?.InnerText ?? string.Empty).Trim();
            var currentDate = HtmlEntity.DeEntitize(dateNode?.InnerText ?? string.Empty).Trim();

            if (string.IsNullOrWhiteSpace(currentTime) || string.IsNullOrWhiteSpace(currentDate))
            {
                return (false, string.Empty, string.Empty, "Неуспешно намиране на текущия час и дата в страницата.");
            }

            return (true, currentTime, currentDate, string.Empty);
        }
        catch (HttpRequestException)
        {
            return (false, string.Empty, string.Empty, "Мрежова грешка при извличане на страницата за време.");
        }
        catch (TaskCanceledException)
        {
            return (false, string.Empty, string.Empty, "Заявката за време изтече.");
        }
    }

    private async Task<string> GetStringWithRetryAsync(string url, CancellationToken cancellationToken)
    {
        const int maxAttempts = 2;

        for (var attempt = 1; attempt <= maxAttempts; attempt++)
        {
            try
            {
                return await _httpClient.GetStringAsync(url, cancellationToken);
            }
            catch (HttpRequestException) when (attempt < maxAttempts)
            {
                await Task.Delay(TimeSpan.FromSeconds(1), cancellationToken);
            }
        }

        return await _httpClient.GetStringAsync(url, cancellationToken);
    }
}

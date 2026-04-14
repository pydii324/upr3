using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;
using HtmlAgilityPack;
using upr3.Models;

namespace upr3.Services;

public sealed class NewsScraper(HttpClient httpClient)
{
    private readonly HttpClient _httpClient = httpClient;
    private static readonly string[] ExcludedKeywords = ["covid", "корона", "пандем"];
    private static readonly Regex DateRegex = new(@"(Вчера\s+)?(\d{1,2}\.\d{1,2}\.\d{4}\s+)?\d{1,2}:\d{2}", RegexOptions.Compiled | RegexOptions.CultureInvariant);
    private const string MediaPoolUrl = "https://www.mediapool.bg/";
    private const string NewsJsonFileName = "novini.json";

    public async Task<(bool Success, IReadOnlyList<NewsItem> Items, string Message)> GetLatestNewsAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var html = await GetStringWithRetryAsync(MediaPoolUrl, cancellationToken);

            if (string.IsNullOrWhiteSpace(html))
            {
                return (false, [], "Страницата с новини върна празно съдържание.");
            }

            var firstArticleIndex = html.IndexOf("<article", StringComparison.OrdinalIgnoreCase);
            if (firstArticleIndex < 0)
            {
                return (false, [], "Не беше намерен новинарски блок в страницата.");
            }

            var newsHtml = $"<html><body>{html[firstArticleIndex..]}</body></html>";

            var document = new HtmlDocument();
            document.LoadHtml(newsHtml);

            var anchorNodes = document.DocumentNode.SelectNodes("//a[@href]");

            if (anchorNodes is null || anchorNodes.Count == 0)
            {
                return (false, [], "Не бяха намерени линкове в новинарската част на страницата.");
            }

            var linkNodes = anchorNodes
                .Where(node => IsNewsHref(node.GetAttributeValue("href", string.Empty)))
                .ToList();

            if (linkNodes.Count == 0)
            {
                return (false, [], "Не бяха намерени новини в страницата.");
            }

            var items = new List<NewsItem>();
            var seenTitles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var linkNode in linkNodes)
            {
                var title = ExtractTitle(linkNode);
                var date = ExtractDate(linkNode);

                if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(date))
                {
                    continue;
                }

                if (ContainsExcludedKeyword(title))
                {
                    continue;
                }

                if (!seenTitles.Add(title))
                {
                    continue;
                }

                items.Add(new NewsItem
                {
                    Title = title,
                    Date = date
                });
            }

            if (items.Count == 0)
            {
                return (false, [], "Не успях да извлека заглавия и дати от новините.");
            }

            var finalItems = items.Take(20).ToList();
            await SaveNewsAsJsonAsync(finalItems, cancellationToken);

            return (true, finalItems, $"Новините са записани и в {NewsJsonFileName}.");
        }
        catch (HttpRequestException)
        {
            return (false, [], "Мрежова грешка при извличане на страницата с новини.");
        }
        catch (TaskCanceledException)
        {
            return (false, [], "Заявката за новини изтече.");
        }
        catch (IOException)
        {
            return (false, [], "Новините бяха извлечени, но записът в JSON файл се провали.");
        }
    }

    private static string ExtractTitle(HtmlNode linkNode)
    {
        var titleNode = linkNode.SelectSingleNode(".//*[self::h2 or self::h3 or self::h4][1]");
        var title = NormalizeText(titleNode?.InnerText ?? linkNode.InnerText);

        if (string.IsNullOrWhiteSpace(title))
        {
            return string.Empty;
        }

        title = DateRegex.Replace(title, string.Empty).Trim();
        return title;
    }

    private static string ExtractDate(HtmlNode linkNode)
    {
        var candidates = new List<string?>
        {
            linkNode.SelectSingleNode(".//time")?.InnerText,
            linkNode.SelectSingleNode(".//*[self::h2 or self::h3 or self::h4][1]/following-sibling::*[1]")?.InnerText,
            linkNode.SelectSingleNode(".//*[self::h2 or self::h3 or self::h4][1]/following-sibling::text()[normalize-space()][1]")?.InnerText,
            linkNode.SelectSingleNode("following-sibling::*[1]")?.InnerText,
            linkNode.SelectSingleNode("following-sibling::text()[normalize-space()][1]")?.InnerText,
            linkNode.ParentNode?.InnerText,
            linkNode.ParentNode?.ParentNode?.InnerText,
            linkNode.ParentNode?.ParentNode?.ParentNode?.InnerText
        };

        foreach (var candidate in candidates)
        {
            var normalized = NormalizeText(candidate);
            if (string.IsNullOrWhiteSpace(normalized))
            {
                continue;
            }

            var match = DateRegex.Match(normalized);
            if (match.Success)
            {
                return match.Value;
            }
        }

        return string.Empty;
    }

    private static bool IsNewsHref(string href)
    {
        if (string.IsNullOrWhiteSpace(href))
        {
            return false;
        }

        var normalizedHref = href.Trim();

        return normalizedHref.Contains("-news", StringComparison.OrdinalIgnoreCase)
               && !normalizedHref.Contains("-cat", StringComparison.OrdinalIgnoreCase)
               && !normalizedHref.EndsWith("/news/videos", StringComparison.OrdinalIgnoreCase)
               && !normalizedHref.EndsWith("/news/special", StringComparison.OrdinalIgnoreCase);
    }

    private static bool ContainsExcludedKeyword(string title)
    {
        return ExcludedKeywords.Any(keyword => title.Contains(keyword, StringComparison.OrdinalIgnoreCase));
    }

    private static string NormalizeText(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        var decoded = HtmlEntity.DeEntitize(value);
        return Regex.Replace(decoded, "\\s+", " ").Trim();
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

    private static async Task SaveNewsAsJsonAsync(IReadOnlyList<NewsItem> items, CancellationToken cancellationToken)
    {
        await using var stream = File.Create(NewsJsonFileName);

        var options = new JsonSerializerOptions
        {
            WriteIndented = true,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };

        await JsonSerializer.SerializeAsync(stream, items, options, cancellationToken);
    }
}

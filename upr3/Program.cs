using System.Net.Http.Headers;
using System.Text;
using upr3.Services;

Console.InputEncoding = Encoding.UTF8;
Console.OutputEncoding = Encoding.UTF8;

var httpClient = CreateHttpClient();
var ipService = new IpService(httpClient);
var timeService = new TimeService(httpClient);
var newsScraper = new NewsScraper(httpClient);

Console.WriteLine("Програмата започна работа.");

while (true)
{
    PrintMenu();
    Console.Write("Изберете опция: ");

    var input = (await Console.In.ReadLineAsync())?.Trim();

    if (input is null)
    {
        Console.WriteLine("Изключване на програмата.");
        return;
    }

    switch (input)
    {
        case "1":
            await HandleIpLookupAsync(ipService);
            break;
        case "2":
            await HandleTimeScraperAsync(timeService);
            break;
        case "3":
            await HandleNewsScraperAsync(newsScraper);
            break;
        case "0":
            Console.WriteLine("Изключване на програмата.");
            return;
        default:
            Console.WriteLine("Невалидна опция. Моля, изберете 0, 1, 2 или 3.");
            break;
    }

    Console.WriteLine();
}

static HttpClient CreateHttpClient()
{
    var client = new HttpClient
    {
        Timeout = TimeSpan.FromSeconds(30)
    };

    client.DefaultRequestHeaders.UserAgent.Clear();
    client.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/135.0.0.0 Safari/537.36");
    client.DefaultRequestHeaders.Accept.ParseAdd("text/html,application/xhtml+xml,application/xml;q=0.9,image/avif,image/webp,*/*;q=0.8");
    client.DefaultRequestHeaders.AcceptLanguage.ParseAdd("bg-BG,bg;q=0.9,en-US;q=0.8,en;q=0.7");

    return client;
}

static void PrintMenu()
{
    Console.WriteLine("1 - Проверка на IP");
    Console.WriteLine("2 - Извличане на текущо време");
    Console.WriteLine("3 - Извличане на новини");
    Console.WriteLine("0 - Изход");
}

static async Task HandleIpLookupAsync(IpService ipService)
{
    Console.Write("Въведете IPv4 адрес: ");
    var ipInput = await Console.In.ReadLineAsync();

    Console.WriteLine("Извършва се проверка на IP адреса...");
    var result = await ipService.LookupCountryAsync(ipInput);

    if (!result.Success)
    {
        Console.WriteLine($"Грешка: {result.Message}");
        return;
    }

    Console.WriteLine($"Държава: {result.Message}");
}

static async Task HandleTimeScraperAsync(TimeService timeService)
{
    Console.WriteLine("Извличане на текущото време за София...");
    var result = await timeService.GetCurrentSofiaTimeAsync();

    if (!result.Success)
    {
        Console.WriteLine($"Грешка: {result.Message}");
        return;
    }

    Console.WriteLine($"Текущ час: {result.Time}");
    Console.WriteLine($"Текуща дата: {result.Date}");
}

static async Task HandleNewsScraperAsync(NewsScraper newsScraper)
{
    Console.WriteLine("Извличане на новини...");
    var result = await newsScraper.GetLatestNewsAsync();

    if (!result.Success)
    {
        Console.WriteLine($"Грешка: {result.Message}");
        return;
    }

    Console.WriteLine("Намерени новини:");

    foreach (var item in result.Items)
    {
        Console.WriteLine($"- {item.Date} | {item.Title}");
    }

    if (!string.IsNullOrWhiteSpace(result.Message))
    {
        Console.WriteLine(result.Message);
    }
}

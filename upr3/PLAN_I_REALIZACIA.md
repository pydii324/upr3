# План и реализация на проекта `upr3`

## Обща цел
Да се изгради чисто структурирано .NET 10 конзолно приложение с:
- асинхронна работа навсякъде
- коректна употреба на `HttpClient`
- бизнес логика, изнесена в услуги
- HTML парсване чрез `HtmlAgilityPack`
- минимално, но смислено логване в конзолата
- устойчиво поведение при невалиден вход, липсващи HTML възли и мрежови грешки

---

## Първоначален план

### Контекст
Проектът първоначално беше минимално .NET 10 console приложение с:
- `upr3.csproj`
- `Program.cs`

Целта беше да се замени placeholder логиката с структурирано приложение, в което `Program.cs` е тънък orchestration слой, а логиката е в отделни услуги.

### Планирани промени

#### Файлове за промяна
- `upr3.csproj`
- `Program.cs`

#### Файлове за добавяне
- `Services/IpService.cs`
- `Services/TimeService.cs`
- `Services/NewsScraper.cs`
- `Models/NewsItem.cs`

### Планиран подход
1. Добавяне на `HtmlAgilityPack` към проекта.
2. Замяна на `Program.cs` с асинхронно меню.
3. Създаване на `IpService` за IPv4 lookup чрез `https://ipapi.co/{ip}/country_name/`.
4. Създаване на `TimeService` за извличане на текущ час и дата от `timeanddate.com` чрез XPath.
5. Създаване на `NewsScraper` за извличане на заглавия и дата/час от `mediapool.bg`.
6. Създаване на модел `NewsItem`.
7. Добавяне на защити срещу null, невалидни данни и мрежови грешки.
8. Ако остане време: JSON запис и лек retry механизъм.

---

## Какво беше реализирано

### 1. Проект и зависимости
В `upr3.csproj` е добавен пакет:
- `HtmlAgilityPack`

Проектът остава на:
- `.NET 10`
- `Nullable enable`
- `ImplicitUsings enable`

### 2. Меню и конзолно приложение
В `Program.cs` е реализирано:
- безкраен menu loop до избор `0`
- валидиране на избора
- извикване на съответните услуги
- коректно излизане при EOF / липсващ вход
- UTF-8 настройка за конзолата:
  - `Console.InputEncoding = Encoding.UTF8`
  - `Console.OutputEncoding = Encoding.UTF8`

### 3. Конфигуриране на `HttpClient`
Използва се един общ `HttpClient`, създаден в `Program.cs`.
Добавени са browser-like headers:
- `User-Agent`
- `Accept`
- `Accept-Language`

Това беше необходимо, за да се получава коректно HTML съдържание от целевите сайтове.

### 4. `IpService`
Реализирано е:
- валидиране на IPv4 адрес чрез `IPAddress.TryParse`
- проверка за `AddressFamily.InterNetwork`
- извикване на `ipapi.co`
- trim на отговора
- обработка на:
  - празен вход
  - невалиден IP
  - HTTP грешки
  - timeout
- добавен е лек retry механизъм

### 5. `TimeService`
Реализирано е:
- заявка към:
  - `https://www.timeanddate.com/worldclock/bulgaria/sofia`
- HTML парсване с `HtmlAgilityPack`
- XPath селектори за:
  - текущ час
  - текуща дата
- fallback XPath логика при липсващи възли
- безопасно поведение при празен HTML, липсващи възли, HTTP грешки и timeout
- добавен е лек retry механизъм

### 6. `NewsScraper`
Реализирано е:
- заявка към:
  - `https://www.mediapool.bg/`
- HTML парсване с `HtmlAgilityPack`
- филтриране на news линковете по `href`
- извличане на:
  - заглавие
  - дата/час
- филтриране на статии, съдържащи:
  - `covid`
  - `корона`
  - `пандем`
- пропускане на невалидни/непълни записи
- deduplication по заглавие
- ограничаване до първите 20 резултата
- запис в `novini.json`
- лек retry механизъм

### 7. `NewsItem`
Създаден е модел:
- `Title`
- `Date`

---

## Допълнителни корекции по време на реализацията

### Превод на български
Всички user-facing съобщения бяха преведени на български в:
- `Program.cs`
- `IpService.cs`
- `TimeService.cs`
- `NewsScraper.cs`

### Корекция на енкодинга в конзолата
Имаше проблем с визуализацията на кирилица като `???`.
Това беше оправено чрез UTF-8 encoding в `Program.cs`.

### Корекция на news scraper-а
Имаше реален проблем при Mediapool:
- суровият HTML съдържаше news записи
- но `HtmlAgilityPack` не парсваше коректно целия документ

Решението беше:
- да се изолира новинарската част от HTML-а
- да се парсва само тя
- да се филтрират `href`-овете в C#, а не изцяло чрез крехък XPath

### JSON запис с кирилица
Първоначално `System.Text.Json` записваше кирилицата escaped (`\uXXXX`).
Добавена е настройка:
- `JavaScriptEncoder.UnsafeRelaxedJsonEscaping`

Така JSON файлът може да се записва с нормална кирилица.

**Забележка:** Ако `novini.json` все още е със `\uXXXX`, трябва да се стартира scraper-ът отново след спиране на стария работещ процес, за да се презапише файлът.

---

## Текуща структура на проекта

```text
upr3/
├── Program.cs
├── upr3.csproj
├── Models/
│   └── NewsItem.cs
└── Services/
    ├── IpService.cs
    ├── TimeService.cs
    └── NewsScraper.cs
```

---

## Финален статус

### Реализирано успешно
- .NET 10 console app
- async/await навсякъде
- един общ `HttpClient`
- разделение по услуги
- menu system
- IP lookup
- time scraping
- news scraping
- филтриране по ключови думи
- обработка на грешки
- retry logic
- JSON запис
- български интерфейс
- UTF-8 конзолен output

### Последна известна забележка
Кодът за JSON кирилица е коригиран, но ако приложението е било оставено стартирано, е възможно `novini.json` още да не е презаписан с новите настройки. Нужно е:
1. да се спре работещият процес
2. да се стартира приложението наново
3. от менюто да се избере `3 - Извличане на новини`

---

## Основни файлове
- `Program.cs`
- `upr3.csproj`
- `Services/IpService.cs`
- `Services/TimeService.cs`
- `Services/NewsScraper.cs`
- `Models/NewsItem.cs`

---

## Обобщение
Проектът беше изграден от минимално placeholder console приложение до работеща .NET 10 scraper система с три основни функционалности, отделена в услуги, с асинхронна архитектура, устойчиво парсване, обработка на грешки, български интерфейс и JSON export.

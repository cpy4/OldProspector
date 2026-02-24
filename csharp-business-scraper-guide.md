# C# Business Prospecting Tool — A Builder's Guide

> **Who this is for:** A JavaScript/TypeScript developer learning C# / .NET by building a web scraper that finds small-to-medium businesses in DFW that may need software modernization. Includes a SQLite database and a lightweight Razor Pages + HTMX web UI.

---

## Part 1: Setting Up Your .NET Environment

### 1.1 — Install the .NET SDK

Download and install **.NET 9 SDK** (current release, supported through May 2026):

- **All platforms:** https://dotnet.microsoft.com/download/dotnet/9.0
- **macOS:** `brew install dotnet-sdk` (gets latest)
- **Linux:** Follow the instructions for your distro at the link above

Verify with `dotnet --version` — you should see `9.0.x`.

> **.NET 8 vs 9:** .NET 8 is the current LTS (supported until Nov 2026). .NET 9 is the latest STS with newer features. Either works for this project. If you want the longer support window, use `net8.0` everywhere you see `net9.0` in this guide.

### 1.2 — Pick an Editor

You have three solid options:

**Visual Studio 2022 Community** (free, Windows/Mac) — The full-fat IDE. Best debugger, best refactoring, best IntelliSense. If you're on Windows, this is the default choice.

**JetBrains Rider** (paid, all platforms) — Excellent cross-platform IDE. If you liked IntelliJ for Kotlin, Rider is the same experience for C#.

**VS Code + C# Dev Kit** (free, all platforms) — Lighter weight, familiar from your JS work. Install the "C# Dev Kit" extension. Good enough for this project, though you'll miss some of the refactoring power of the full IDEs.

### 1.3 — Create the Project

Open a terminal and run:

```bash
dotnet new webapp -n DfwProspectFinder -f net9.0
cd DfwProspectFinder
```

This scaffolds a Razor Pages web application. Unlike the Kotlin guide where we started with a console app, here we're starting with a web project from day one since the UI is baked in.

### 1.4 — Add Dependencies

```bash
# HTML parsing — like cheerio for Node, or Jsoup from the Kotlin guide
dotnet add package AngleSharp --version 1.2.0

# SQLite via Entity Framework Core
dotnet add package Microsoft.EntityFrameworkCore.Sqlite --version 9.0.1
dotnet add package Microsoft.EntityFrameworkCore.Design --version 9.0.1

# HTMX helpers (optional but convenient)
dotnet add package Htmx --version 1.9.0
dotnet add package Htmx.TagHelpers --version 1.9.0
```

> **JS parallel:** `dotnet add package` is like `npm install`. The `.csproj` file is your `package.json`. NuGet is the npm of the .NET world.

You don't need to install an HTTP client — .NET ships with `HttpClient` built in, and the web app template includes dependency injection, logging, and JSON serialization out of the box.

### 1.5 — Project Structure After Setup

After scaffolding and adding packages, create the following structure:

```
DfwProspectFinder/
├── Program.cs                    // Entry point, DI setup, middleware
├── DfwProspectFinder.csproj      // Dependencies (like package.json)
├── appsettings.json              // Configuration
│
├── Models/
│   ├── Business.cs               // Core data models
│   └── TechSignal.cs
│
├── Data/
│   ├── ProspectDbContext.cs       // EF Core database context
│   └── Migrations/               // Auto-generated DB migrations
│
├── Services/
│   ├── YelpService.cs            // Yelp Fusion API client
│   ├── GooglePlacesService.cs    // Google Places API client
│   ├── TechAnalyzer.cs           // Website technology detection
│   ├── WebScraperService.cs      // Direct scraping approach
│   └── ProspectOrchestrator.cs   // Coordinates the full pipeline
│
├── Pages/
│   ├── _Layout.cshtml            // Shared layout (includes HTMX)
│   ├── Index.cshtml              // Dashboard
│   ├── Index.cshtml.cs
│   ├── Prospects/
│   │   ├── Index.cshtml          // Prospect list with filtering
│   │   ├── Index.cshtml.cs
│   │   ├── Details.cshtml        // Individual prospect detail
│   │   └── Details.cshtml.cs
│   └── Search/
│       ├── Index.cshtml          // Trigger new searches
│       └── Index.cshtml.cs
│
├── wwwroot/
│   ├── css/site.css
│   └── js/                       // Minimal JS (HTMX does the heavy lifting)
│
└── Properties/
    └── launchSettings.json
```

---

## Part 2: C# Crash Course for JS/TS Developers

If you've written TypeScript, C# will feel surprisingly familiar. They share a lot of DNA — both are statically typed, both have async/await, both have generics and lambda expressions. Here's what's different.

### 2.1 — Variables and Types

```csharp
// "var" infers type (like TS "let" with inference, or Kotlin "val")
var companyName = "Acme Corp";          // inferred as string
string explicitName = "Acme Corp";      // explicit type

// const exists but only for compile-time constants
const int maxRetries = 3;               // must be known at compile time

// readonly is closer to JS "const" for runtime values
readonly string apiKey = Environment.GetEnvironmentVariable("API_KEY");
```

**Nullable types** — C# has nullable reference types, very similar to TypeScript's strict mode:

```csharp
// In your .csproj, <Nullable>enable</Nullable> is on by default in .NET 9
string name = "hello";      // cannot be null
string? website = null;     // nullable — like TS's "string | null"

// Null conditional — identical to JS optional chaining
var length = website?.Length;            // int? (nullable int)

// Null coalescing — identical to JS ??
var url = website ?? "https://default.com";

// Null forgiving — like TS's ! postfix
var forced = website!;                  // tells compiler "trust me, not null"
```

### 2.2 — Functions (Methods)

```csharp
// Regular method
public string FetchPage(string url)
{
    // ...
    return htmlContent;
}

// Expression-bodied method (like arrow functions)
public bool IsOutdated(int year) => year < 2020;

// Default parameters — same as JS/TS
public List<Business> Search(string query, int limit = 20, int offset = 0)
{
    // ...
}

// Async method — very close to JS async/await
public async Task<List<Business>> FetchBusinessesAsync(string zipCode)
{
    var response = await _httpClient.GetAsync($"/search?zip={zipCode}");
    // ...
}
```

C# async/await works almost identically to JavaScript. The key differences: methods return `Task<T>` instead of `Promise<T>`, and by convention async methods are suffixed with `Async`.

**Critical rule:** Never call `.Result` or `.Wait()` on a Task — it causes deadlocks. Always `await`. (In JS terms: never use synchronous blocking on a Promise.)

### 2.3 — Classes and Records

```csharp
// Record — like Kotlin's data class or a TS interface + constructor
// Gives you: immutability, equality, toString, deconstruction
public record Business(
    string Name,
    string Address,
    string City,
    string? Phone = null,
    string? Website = null,
    string Category = "",
    double? Rating = null,
    int? ReviewCount = null,
    string Source = ""
);

// Use it
var biz = new Business(
    Name: "Joe's Plumbing",
    Address: "123 Main St",
    City: "Dallas",
    Phone: "214-555-0100",
    Category: "plumber"
);

// Copy with modifications (like spread in JS, or Kotlin's .copy())
var updated = biz with { Website = "https://joesplumbing.com" };
```

`record` is the C# equivalent of Kotlin's `data class`. For database entities with EF Core, you'll use regular `class` instead (EF needs mutability for change tracking).

### 2.4 — Collections and LINQ

LINQ is C#'s killer feature for data manipulation. If you liked JavaScript's `.map()`, `.filter()`, `.reduce()`, you'll love LINQ:

```csharp
var cities = new List<string> { "Dallas", "Fort Worth", "Arlington", "Plano" };

// LINQ — same concepts as JS array methods
var dallasBusinesses = results
    .Where(b => b.Address.Contains("Dallas"))    // .filter()
    .Select(b => b.Name)                         // .map()
    .OrderBy(b => b)                             // .sort()
    .Take(10)                                    // .slice(0, 10)
    .ToList();

// "b =>" is a lambda — identical to JS arrow functions
// You can also use method groups:
var names = results.Select(b => b.Name);
```

Key LINQ methods mapped to JS:

| C# LINQ | JavaScript | Notes |
|---|---|---|
| `.Where(x => ...)` | `.filter(x => ...)` | Same thing |
| `.Select(x => ...)` | `.map(x => ...)` | Same thing |
| `.SelectMany(x => ...)` | `.flatMap(x => ...)` | Same thing |
| `.OrderBy(x => ...)` | `.sort((a,b) => ...)` | Cleaner syntax |
| `.Take(n)` | `.slice(0, n)` | First n items |
| `.Skip(n)` | `.slice(n)` | Skip n items |
| `.First()` | `[0]` | Throws if empty |
| `.FirstOrDefault()` | `[0] ?? undefined` | Returns null if empty |
| `.Any(x => ...)` | `.some(x => ...)` | Same thing |
| `.All(x => ...)` | `.every(x => ...)` | Same thing |
| `.Aggregate(...)` | `.reduce(...)` | Same thing |
| `.GroupBy(x => ...)` | `Object.groupBy(...)` | Same thing |
| `.Distinct()` | `[...new Set()]` | Remove duplicates |
| `.Count()` | `.length` | Count elements |

### 2.5 — String Interpolation

```csharp
var city = "Dallas";
var radius = 25;

// $ prefix enables interpolation — like JS template literals
var query = $"businesses near {city} within {radius} miles";
var detail = $"Found {results.Count} businesses";

// Multi-line (raw string literals in C# 11+)
var json = """
    {
        "query": "plumber",
        "location": "Dallas, TX"
    }
    """;
```

### 2.6 — Pattern Matching (Switch on Steroids)

```csharp
// Switch expressions — like Kotlin's "when"
var classification = score switch
{
    >= 70 => "Strong Prospect",
    >= 40 => "Good Prospect",
    >= 20 => "Moderate Prospect",
    _ => "Low Priority"              // _ is the default case
};

// Pattern matching with types
string DescribeSignal(TechSignal signal) => signal.Severity switch
{
    Severity.Critical => $"CRITICAL: {signal.Name}",
    Severity.High => $"High priority: {signal.Name}",
    _ => signal.Name
};
```

### 2.7 — Dependency Injection (The Big Difference from JS)

This is probably the biggest conceptual shift from the JS world. In Node, you typically `import` modules and call them directly. In .NET, services are registered in a container and injected through constructors:

```csharp
// In Program.cs — register services (like wiring up your app)
builder.Services.AddHttpClient<YelpService>();          // registers with HttpClientFactory
builder.Services.AddScoped<TechAnalyzer>();              // new instance per request
builder.Services.AddScoped<ProspectOrchestrator>();
builder.Services.AddDbContext<ProspectDbContext>(options =>
    options.UseSqlite("Data Source=prospects.db"));

// In YelpService.cs — receive dependencies through constructor
public class YelpService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<YelpService> _logger;

    // .NET automatically provides these when creating YelpService
    public YelpService(HttpClient httpClient, ILogger<YelpService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }
}
```

Think of it this way: instead of `import { httpClient } from './utils'`, you declare what you need in the constructor, and the framework provides it. This makes testing easy (you can swap in mocks) and keeps your code decoupled.

---

## Part 3: Data Models and Database

### 3.1 — Entity Models

Create `Models/Business.cs`:

```csharp
using System.ComponentModel.DataAnnotations;

namespace DfwProspectFinder.Models;

public class Business
{
    [Key]
    public int Id { get; set; }

    [Required, MaxLength(200)]
    public string Name { get; set; } = "";

    [MaxLength(300)]
    public string Address { get; set; } = "";

    [MaxLength(100)]
    public string City { get; set; } = "";

    [MaxLength(20)]
    public string? Phone { get; set; }

    [MaxLength(500)]
    public string? Website { get; set; }

    [MaxLength(100)]
    public string Category { get; set; } = "";

    public double? Rating { get; set; }

    public int? ReviewCount { get; set; }

    [MaxLength(20)]
    public string Source { get; set; } = "";    // "yelp", "google", "web_search"

    // Analysis results
    public int OutdatedScore { get; set; }

    [MaxLength(2000)]
    public string? AnalysisSummary { get; set; }

    public DateTime DiscoveredAt { get; set; } = DateTime.UtcNow;
    public DateTime? LastAnalyzedAt { get; set; }

    // Navigation property — one business has many signals
    public List<TechSignal> TechSignals { get; set; } = new();
}
```

Create `Models/TechSignal.cs`:

```csharp
using System.ComponentModel.DataAnnotations;

namespace DfwProspectFinder.Models;

public class TechSignal
{
    [Key]
    public int Id { get; set; }

    [Required, MaxLength(100)]
    public string Name { get; set; } = "";        // e.g., "jQuery 1.x"

    [MaxLength(50)]
    public string Category { get; set; } = "";    // "frontend", "backend", "cms"

    public Severity Severity { get; set; }

    // Foreign key back to Business
    public int BusinessId { get; set; }
    public Business Business { get; set; } = null!;
}

public enum Severity
{
    Low,
    Medium,
    High,
    Critical
}
```

> **vs the Kotlin guide:** In Kotlin we used immutable `data class` and wrote to CSV. Here, EF Core needs mutable properties with getters/setters for change tracking. The `= ""` and `= null!` defaults prevent nullable warnings while letting EF do its thing.

### 3.2 — Database Context

Create `Data/ProspectDbContext.cs`:

```csharp
using DfwProspectFinder.Models;
using Microsoft.EntityFrameworkCore;

namespace DfwProspectFinder.Data;

public class ProspectDbContext : DbContext
{
    public ProspectDbContext(DbContextOptions<ProspectDbContext> options)
        : base(options) { }

    public DbSet<Business> Businesses => Set<Business>();
    public DbSet<TechSignal> TechSignals => Set<TechSignal>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Create index on Name + City for deduplication
        modelBuilder.Entity<Business>()
            .HasIndex(b => new { b.Name, b.City })
            .IsUnique();

        // Index on OutdatedScore for fast sorting
        modelBuilder.Entity<Business>()
            .HasIndex(b => b.OutdatedScore);

        // Relationship: Business has many TechSignals
        modelBuilder.Entity<TechSignal>()
            .HasOne(t => t.Business)
            .WithMany(b => b.TechSignals)
            .HasForeignKey(t => t.BusinessId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
```

### 3.3 — Create and Apply Migrations

In your terminal:

```bash
# Install the EF Core CLI tool (one time)
dotnet tool install --global dotnet-ef

# Create the initial migration
dotnet ef migrations add InitialCreate

# Apply it — this creates the SQLite database file
dotnet ef database update
```

This creates a `prospects.db` file in your project root. SQLite needs no server, no Docker, no configuration — it's just a file. To inspect it, you can use DB Browser for SQLite (free) or the SQLite extension in VS Code.

---

## Part 4: API-Based Business Discovery

### 4.1 — Configuration

Add to `appsettings.json`:

```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "AllowedHosts": "*",
  "Prospecting": {
    "YelpApiKey": "",
    "GoogleApiKey": "",
    "Latitude": 32.7767,
    "Longitude": -96.7970,
    "RadiusMeters": 40000,
    "RequestDelayMs": 500,
    "MaxConcurrentRequests": 3,
    "Categories": [
      "restaurants",
      "contractors",
      "plumbers",
      "electricians",
      "hvac",
      "realestate",
      "insurance",
      "accountants",
      "lawyers",
      "dentists",
      "veterinarians",
      "autobody",
      "autorepair",
      "drycleaners",
      "landscaping"
    ]
  }
}
```

Create a config class, `Models/ProspectingConfig.cs`:

```csharp
namespace DfwProspectFinder.Models;

public class ProspectingConfig
{
    public string YelpApiKey { get; set; } = "";
    public string GoogleApiKey { get; set; } = "";
    public double Latitude { get; set; } = 32.7767;
    public double Longitude { get; set; } = -96.7970;
    public int RadiusMeters { get; set; } = 40000;
    public int RequestDelayMs { get; set; } = 500;
    public int MaxConcurrentRequests { get; set; } = 3;
    public List<string> Categories { get; set; } = new();
}
```

> **Important:** Don't put real API keys in `appsettings.json` (it gets committed to git). Instead, use User Secrets for local dev:
>
> ```bash
> dotnet user-secrets init
> dotnet user-secrets set "Prospecting:YelpApiKey" "your-key-here"
> dotnet user-secrets set "Prospecting:GoogleApiKey" "your-key-here"
> ```
>
> User Secrets override `appsettings.json` values and are stored outside your project directory.

### 4.2 — Yelp Fusion API Client

Create `Services/YelpService.cs`:

```csharp
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;
using DfwProspectFinder.Models;
using Microsoft.Extensions.Options;

namespace DfwProspectFinder.Services;

public class YelpService
{
    private readonly HttpClient _httpClient;
    private readonly ProspectingConfig _config;
    private readonly ILogger<YelpService> _logger;

    public YelpService(
        HttpClient httpClient,
        IOptions<ProspectingConfig> config,
        ILogger<YelpService> logger)
    {
        _httpClient = httpClient;
        _config = config.Value;
        _logger = logger;

        _httpClient.BaseAddress = new Uri("https://api.yelp.com/v3/");
        _httpClient.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", _config.YelpApiKey);
    }

    public async Task<List<Business>> SearchCategoryAsync(
        string category,
        int offset = 0,
        CancellationToken ct = default)
    {
        _logger.LogInformation("Searching Yelp for '{Category}' (offset={Offset})",
            category, offset);

        var queryString = $"businesses/search?" +
            $"latitude={_config.Latitude}" +
            $"&longitude={_config.Longitude}" +
            $"&radius={_config.RadiusMeters}" +
            $"&categories={category}" +
            $"&limit=50" +
            $"&offset={offset}" +
            $"&sort_by=review_count";

        var response = await _httpClient.GetAsync(queryString, ct);
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync(ct);
        var result = JsonSerializer.Deserialize<YelpSearchResponse>(json, JsonOptions);

        if (result?.Businesses == null)
            return new List<Business>();

        return result.Businesses.Select(yb => new Business
        {
            Name = yb.Name,
            Address = BuildAddress(yb.Location),
            City = yb.Location?.City ?? "Unknown",
            Phone = yb.Phone,
            Category = yb.Categories?.FirstOrDefault()?.Title ?? category,
            Rating = yb.Rating,
            ReviewCount = yb.ReviewCount,
            Source = "yelp"
        }).ToList();
    }

    private static string BuildAddress(YelpLocation? loc)
    {
        if (loc == null) return "Unknown";
        return string.Join(", ",
            new[] { loc.Address1, loc.City, loc.State, loc.ZipCode }
                .Where(s => !string.IsNullOrWhiteSpace(s)));
    }

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower
    };
}

// Yelp API response models — nested inside or in a separate file
public class YelpSearchResponse
{
    public List<YelpBusiness> Businesses { get; set; } = new();
    public int Total { get; set; }
}

public class YelpBusiness
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string? Phone { get; set; }
    public string? Url { get; set; }
    public double? Rating { get; set; }
    public int? ReviewCount { get; set; }
    public YelpLocation? Location { get; set; }
    public List<YelpCategory>? Categories { get; set; }
}

public class YelpLocation
{
    public string? Address1 { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public string? ZipCode { get; set; }
}

public class YelpCategory
{
    public string Alias { get; set; } = "";
    public string Title { get; set; } = "";
}
```

> **JS parallel:** `IOptions<ProspectingConfig>` is the .NET way of injecting config values. Think of it like importing a config object, but the framework handles loading it from `appsettings.json` and user-secrets automatically.

### 4.3 — Google Places API Client

Create `Services/GooglePlacesService.cs`:

```csharp
using System.Text.Json;
using System.Text.Json.Serialization;
using DfwProspectFinder.Models;
using Microsoft.Extensions.Options;

namespace DfwProspectFinder.Services;

public class GooglePlacesService
{
    private readonly HttpClient _httpClient;
    private readonly ProspectingConfig _config;
    private readonly ILogger<GooglePlacesService> _logger;

    public GooglePlacesService(
        HttpClient httpClient,
        IOptions<ProspectingConfig> config,
        ILogger<GooglePlacesService> logger)
    {
        _httpClient = httpClient;
        _config = config.Value;
        _logger = logger;

        _httpClient.BaseAddress =
            new Uri("https://maps.googleapis.com/maps/api/place/");
    }

    public async Task<List<PlaceResult>> SearchNearbyAsync(
        string keyword,
        string? pageToken = null,
        CancellationToken ct = default)
    {
        _logger.LogInformation("Searching Google Places for '{Keyword}'", keyword);

        var query = $"textsearch/json?" +
            $"query={Uri.EscapeDataString($"{keyword} in Dallas Fort Worth TX")}" +
            $"&key={_config.GoogleApiKey}" +
            $"&radius={_config.RadiusMeters}";

        if (pageToken != null)
            query += $"&pagetoken={pageToken}";

        var response = await _httpClient.GetAsync(query, ct);
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync(ct);
        var result = JsonSerializer.Deserialize<PlacesResponse>(json, JsonOptions);

        return result?.Results ?? new List<PlaceResult>();
    }

    public async Task<PlaceDetailResult?> GetDetailsAsync(
        string placeId,
        CancellationToken ct = default)
    {
        var query = $"details/json?" +
            $"place_id={placeId}" +
            $"&key={_config.GoogleApiKey}" +
            $"&fields=name,formatted_address,formatted_phone_number,website";

        var response = await _httpClient.GetAsync(query, ct);
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync(ct);
        var result = JsonSerializer.Deserialize<PlaceDetailsResponse>(json, JsonOptions);

        return result?.Result;
    }

    public Business ToBusinessModel(PlaceResult place, PlaceDetailResult? details, string category)
    {
        return new Business
        {
            Name = place.Name,
            Address = place.FormattedAddress ?? details?.FormattedAddress ?? "Unknown",
            City = ExtractCity(place.FormattedAddress ?? ""),
            Phone = details?.FormattedPhoneNumber,
            Website = details?.Website,
            Category = category,
            Source = "google"
        };
    }

    private static string ExtractCity(string address)
    {
        var parts = address.Split(',').Select(p => p.Trim()).ToArray();
        return parts.Length >= 2 ? parts[1] : "DFW";
    }

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower
    };
}

// Google API response models
public class PlacesResponse
{
    public List<PlaceResult> Results { get; set; } = new();
    public string Status { get; set; } = "";
    public string? NextPageToken { get; set; }
}

public class PlaceResult
{
    public string PlaceId { get; set; } = "";
    public string Name { get; set; } = "";
    public string? FormattedAddress { get; set; }
    public double? Rating { get; set; }
    public int? UserRatingsTotal { get; set; }
    public List<string> Types { get; set; } = new();
}

public class PlaceDetailsResponse
{
    public PlaceDetailResult? Result { get; set; }
    public string Status { get; set; } = "";
}

public class PlaceDetailResult
{
    public string? Name { get; set; }
    public string? FormattedAddress { get; set; }
    public string? FormattedPhoneNumber { get; set; }
    public string? Website { get; set; }
}
```

---

## Part 5: Technology Analysis Engine

This is the same logic from the Kotlin guide, translated to C# with AngleSharp for HTML parsing.

### 5.1 — TechAnalyzer

Create `Services/TechAnalyzer.cs`:

```csharp
using System.Text.RegularExpressions;
using AngleSharp;
using AngleSharp.Dom;
using DfwProspectFinder.Models;

namespace DfwProspectFinder.Services;

public class TechAnalyzer
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<TechAnalyzer> _logger;

    public TechAnalyzer(HttpClient httpClient, ILogger<TechAnalyzer> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public record AnalysisResult(
        List<TechSignal> Signals,
        int Score,
        string Summary
    );

    public async Task<AnalysisResult> AnalyzeAsync(
        string url,
        CancellationToken ct = default)
    {
        try
        {
            var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.Add("User-Agent",
                "Mozilla/5.0 (compatible; ProspectResearch/1.0)");

            var response = await _httpClient.SendAsync(request, ct);
            var html = await response.Content.ReadAsStringAsync(ct);
            var headers = response.Headers;
            var contentHeaders = response.Content.Headers;

            // Parse HTML with AngleSharp
            var context = BrowsingContext.New(Configuration.Default);
            var document = await context.OpenAsync(req =>
                req.Content(html), ct);

            var signals = new List<TechSignal>();

            signals.AddRange(CheckHttpHeaders(headers, contentHeaders));
            signals.AddRange(CheckMetaTags(document));
            signals.AddRange(CheckScriptReferences(document));
            signals.AddRange(CheckCssPatterns(document));
            signals.AddRange(CheckHtmlPatterns(document, html));
            signals.AddRange(CheckResponsiveDesign(document));
            signals.AddRange(CheckSecurity(url));
            signals.AddRange(CheckPerformanceIndicators(document, html));

            var score = CalculateScore(signals);
            var summary = GenerateSummary(signals, score);

            return new AnalysisResult(signals, score, summary);
        }
        catch (Exception ex)
        {
            _logger.LogWarning("Failed to analyze {Url}: {Message}", url, ex.Message);
            return new AnalysisResult(
                Signals: new List<TechSignal>
                {
                    new() { Name = "unreachable", Category = "infrastructure",
                            Severity = Severity.High }
                },
                Score: 80,
                Summary: "Website unreachable — may be down or nonexistent"
            );
        }
    }

    private List<TechSignal> CheckHttpHeaders(
        System.Net.Http.Headers.HttpResponseHeaders headers,
        System.Net.Http.Headers.HttpContentHeaders contentHeaders)
    {
        var signals = new List<TechSignal>();

        var server = headers.Server?.ToString() ?? "";
        var poweredBy = headers.Contains("X-Powered-By")
            ? headers.GetValues("X-Powered-By").FirstOrDefault() ?? ""
            : "";

        // Outdated server software
        if (server.Contains("Apache/2.2", StringComparison.OrdinalIgnoreCase))
            signals.Add(new TechSignal
                { Name = "Apache 2.2 (EOL)", Category = "server", Severity = Severity.High });

        if (Regex.IsMatch(server, @"IIS/[67]", RegexOptions.IgnoreCase))
            signals.Add(new TechSignal
                { Name = "Old IIS version", Category = "server", Severity = Severity.Critical });

        // Old PHP
        if (Regex.IsMatch(poweredBy, @"PHP/[45]\."))
            signals.Add(new TechSignal
                { Name = $"PHP {poweredBy}", Category = "backend", Severity = Severity.High });

        // Missing security headers
        if (!headers.Contains("Strict-Transport-Security"))
            signals.Add(new TechSignal
                { Name = "No HSTS header", Category = "security", Severity = Severity.Low });

        if (!headers.Contains("Content-Security-Policy"))
            signals.Add(new TechSignal
                { Name = "No CSP header", Category = "security", Severity = Severity.Low });

        return signals;
    }

    private List<TechSignal> CheckMetaTags(IDocument doc)
    {
        var signals = new List<TechSignal>();
        var generator = doc.QuerySelector("meta[name=generator]")
            ?.GetAttribute("content") ?? "";

        if (Regex.IsMatch(generator, @"WordPress [1-4]\."))
            signals.Add(new TechSignal
                { Name = $"WordPress {generator}", Category = "cms", Severity = Severity.High });
        else if (Regex.IsMatch(generator, @"WordPress 5\.[0-4]"))
            signals.Add(new TechSignal
                { Name = $"WordPress {generator} (outdated)", Category = "cms",
                  Severity = Severity.Medium });

        if (Regex.IsMatch(generator, @"Joomla! [12]\."))
            signals.Add(new TechSignal
                { Name = $"Joomla {generator}", Category = "cms", Severity = Severity.High });

        if (Regex.IsMatch(generator, @"Drupal [67]"))
            signals.Add(new TechSignal
                { Name = $"Drupal {generator}", Category = "cms", Severity = Severity.High });

        // Missing viewport meta (not mobile-friendly)
        if (doc.QuerySelector("meta[name=viewport]") == null)
            signals.Add(new TechSignal
                { Name = "No viewport meta tag", Category = "mobile",
                  Severity = Severity.Medium });

        return signals;
    }

    private List<TechSignal> CheckScriptReferences(IDocument doc)
    {
        var signals = new List<TechSignal>();
        var scripts = doc.QuerySelectorAll("script[src]")
            .Select(s => s.GetAttribute("src") ?? "")
            .ToList();
        var allScriptContent = string.Join("\n",
            doc.QuerySelectorAll("script").Select(s => s.TextContent));

        // Old jQuery
        var jqueryPattern = new Regex(@"jquery[.\-]?(1\.[0-9]+|2\.[0-2])");
        foreach (var src in scripts)
        {
            var match = jqueryPattern.Match(src);
            if (match.Success)
                signals.Add(new TechSignal
                    { Name = $"jQuery {match.Value}", Category = "frontend",
                      Severity = Severity.Medium });
        }

        // Dead technologies
        if (scripts.Any(s => s.Contains("mootools", StringComparison.OrdinalIgnoreCase)))
            signals.Add(new TechSignal
                { Name = "MooTools", Category = "frontend", Severity = Severity.High });

        if (scripts.Any(s => s.Contains("prototype.js", StringComparison.OrdinalIgnoreCase)))
            signals.Add(new TechSignal
                { Name = "Prototype.js", Category = "frontend", Severity = Severity.High });

        // Flash
        var hasFlash = doc.QuerySelectorAll("object[type*=flash], embed[type*=flash]").Any()
            || allScriptContent.Contains("swfobject", StringComparison.OrdinalIgnoreCase);
        if (hasFlash)
            signals.Add(new TechSignal
                { Name = "Adobe Flash", Category = "frontend", Severity = Severity.Critical });

        return signals;
    }

    private List<TechSignal> CheckCssPatterns(IDocument doc)
    {
        var signals = new List<TechSignal>();
        var stylesheets = doc.QuerySelectorAll("link[rel=stylesheet]")
            .Select(l => l.GetAttribute("href") ?? "")
            .ToList();

        if (stylesheets.Any(s =>
            s.Contains("bootstrap/2", StringComparison.OrdinalIgnoreCase) ||
            s.Contains("bootstrap.2", StringComparison.OrdinalIgnoreCase)))
        {
            signals.Add(new TechSignal
                { Name = "Bootstrap 2.x", Category = "frontend", Severity = Severity.Medium });
        }

        var inlineStyleCount = doc.QuerySelectorAll("[style]").Length;
        if (inlineStyleCount > 50)
            signals.Add(new TechSignal
                { Name = $"Heavy inline styles ({inlineStyleCount} elements)",
                  Category = "frontend", Severity = Severity.Low });

        return signals;
    }

    private List<TechSignal> CheckHtmlPatterns(IDocument doc, string html)
    {
        var signals = new List<TechSignal>();

        // Old DOCTYPE
        if (html.Contains("XHTML 1.0", StringComparison.OrdinalIgnoreCase) ||
            html.Contains("HTML 4.01", StringComparison.OrdinalIgnoreCase))
        {
            signals.Add(new TechSignal
                { Name = "Pre-HTML5 DOCTYPE", Category = "frontend",
                  Severity = Severity.Medium });
        }

        // Table-based layout
        var layoutTables = doc.QuerySelectorAll("table")
            .Count(table =>
                table.QuerySelectorAll("td").Length > 4 &&
                !table.QuerySelectorAll("th").Any() &&
                table.ParentElement?.TagName != "TABLE");

        if (layoutTables > 2)
            signals.Add(new TechSignal
                { Name = "Table-based layout", Category = "frontend",
                  Severity = Severity.High });

        // Deprecated HTML tags
        if (doc.QuerySelectorAll("font, center, marquee, blink").Any())
            signals.Add(new TechSignal
                { Name = "Deprecated HTML tags", Category = "frontend",
                  Severity = Severity.High });

        // Heavy iframe usage
        var iframeCount = doc.QuerySelectorAll("iframe").Length;
        if (iframeCount > 3)
            signals.Add(new TechSignal
                { Name = "Heavy iframe usage", Category = "frontend",
                  Severity = Severity.Medium });

        return signals;
    }

    private List<TechSignal> CheckResponsiveDesign(IDocument doc)
    {
        var signals = new List<TechSignal>();

        var wrapperDivs = doc.QuerySelectorAll(
            "div#wrapper, div#container, div.wrapper, div.container");

        var hasFixedWidth = wrapperDivs.Any(div =>
        {
            var style = div.GetAttribute("style") ?? "";
            return Regex.IsMatch(style, @"width:\s*\d{3,4}px");
        });

        if (hasFixedWidth)
            signals.Add(new TechSignal
                { Name = "Fixed-width layout", Category = "mobile",
                  Severity = Severity.Medium });

        var allStyles = string.Join("\n",
            doc.QuerySelectorAll("style").Select(s => s.TextContent));
        if (allStyles.Length > 0 && !allStyles.Contains("@media"))
            signals.Add(new TechSignal
                { Name = "No CSS media queries detected", Category = "mobile",
                  Severity = Severity.Low });

        return signals;
    }

    private List<TechSignal> CheckSecurity(string url)
    {
        var signals = new List<TechSignal>();

        if (url.StartsWith("http://", StringComparison.OrdinalIgnoreCase))
            signals.Add(new TechSignal
                { Name = "No HTTPS", Category = "security", Severity = Severity.High });

        return signals;
    }

    private List<TechSignal> CheckPerformanceIndicators(IDocument doc, string html)
    {
        var signals = new List<TechSignal>();

        var sizeKb = html.Length / 1024;
        if (sizeKb > 500)
            signals.Add(new TechSignal
                { Name = $"Very large page ({sizeKb}KB HTML)", Category = "performance",
                  Severity = Severity.Low });

        var images = doc.QuerySelectorAll("img");
        if (images.Length > 10 && !images.Any(img => img.HasAttribute("loading")))
            signals.Add(new TechSignal
                { Name = "No lazy-loaded images", Category = "performance",
                  Severity = Severity.Low });

        return signals;
    }

    private static int CalculateScore(List<TechSignal> signals)
    {
        if (!signals.Any()) return 0;

        var points = signals.Sum(s => s.Severity switch
        {
            Severity.Critical => 25,
            Severity.High => 15,
            Severity.Medium => 8,
            Severity.Low => 3,
            _ => 0
        });

        return Math.Min(points, 100);
    }

    private static string GenerateSummary(List<TechSignal> signals, int score)
    {
        var criticals = signals.Count(s => s.Severity == Severity.Critical);
        var highs = signals.Count(s => s.Severity == Severity.High);

        return score switch
        {
            >= 70 => $"Strong prospect — major modernization needed " +
                     $"({criticals} critical, {highs} high issues)",
            >= 40 => $"Good prospect — several areas for improvement ({highs} high issues)",
            >= 20 => "Moderate prospect — some updates needed",
            _ => "Low priority — relatively current technology"
        };
    }
}
```

> **AngleSharp vs Jsoup:** The API is very similar. AngleSharp uses `QuerySelector` / `QuerySelectorAll` (identical to browser DOM APIs you already know from JS), while Jsoup uses CSS selector strings with `.select()`. If you know `document.querySelector()` from the browser, AngleSharp will feel completely natural.

---

## Part 6: Direct Web Scraping (Alternative Approach)

Create `Services/WebScraperService.cs`:

```csharp
using System.Text.RegularExpressions;
using AngleSharp;
using DfwProspectFinder.Models;

namespace DfwProspectFinder.Services;

public class WebScraperService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<WebScraperService> _logger;

    public WebScraperService(
        HttpClient httpClient,
        ILogger<WebScraperService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    /// <summary>
    /// Scrape business info from DuckDuckGo HTML search.
    /// NOTE: Fragile — HTML structure can change. Prefer the API approach.
    /// </summary>
    public async Task<List<Business>> SearchBusinessesAsync(
        string category,
        string location = "Dallas Fort Worth TX",
        CancellationToken ct = default)
    {
        var query = Uri.EscapeDataString($"{category} near {location}");
        var url = $"https://html.duckduckgo.com/html/?q={query}";

        try
        {
            var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.Add("User-Agent",
                "Mozilla/5.0 (Windows NT 10.0; Win64; x64) " +
                "AppleWebKit/537.36 Chrome/120.0.0.0 Safari/537.36");
            request.Headers.Add("Accept-Language", "en-US,en;q=0.9");

            var response = await _httpClient.SendAsync(request, ct);
            var html = await response.Content.ReadAsStringAsync(ct);

            var context = BrowsingContext.New(Configuration.Default);
            var doc = await context.OpenAsync(req => req.Content(html), ct);

            return doc.QuerySelectorAll(".result")
                .Select(result =>
                {
                    var title = result.QuerySelector(".result__title")?.TextContent ?? "";
                    var snippet = result.QuerySelector(".result__snippet")?.TextContent ?? "";
                    var link = result.QuerySelector(".result__url")?.TextContent ?? "";

                    return new Business
                    {
                        Name = title.Trim(),
                        Address = ExtractAddress(snippet),
                        City = "DFW",
                        Phone = ExtractPhone(snippet),
                        Website = NormalizeUrl(link),
                        Category = category,
                        Source = "web_search"
                    };
                })
                .Where(b => !string.IsNullOrWhiteSpace(b.Name)
                         && !string.IsNullOrWhiteSpace(b.Website))
                .ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError("Scraping failed for '{Category}': {Message}",
                category, ex.Message);
            return new List<Business>();
        }
    }

    private static string? ExtractPhone(string text) =>
        Regex.Match(text, @"\(?\d{3}\)?[-.\s]?\d{3}[-.\s]?\d{4}") is { Success: true } m
            ? m.Value
            : null;

    private static string ExtractAddress(string text) =>
        Regex.Match(text,
            @"\d+\s+[\w\s]+(?:St|Ave|Blvd|Dr|Rd|Ln|Way|Pkwy|Hwy)[.,]?\s*[\w\s]*,?\s*TX",
            RegexOptions.IgnoreCase) is { Success: true } m
            ? m.Value
            : "DFW Area";

    private static string NormalizeUrl(string url)
    {
        var cleaned = url.Trim();
        return cleaned.StartsWith("http") ? cleaned : $"https://{cleaned}";
    }
}
```

---

## Part 7: The Orchestrator

Create `Services/ProspectOrchestrator.cs` — this coordinates the full pipeline:

```csharp
using DfwProspectFinder.Data;
using DfwProspectFinder.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace DfwProspectFinder.Services;

public class ProspectOrchestrator
{
    private readonly YelpService _yelp;
    private readonly TechAnalyzer _analyzer;
    private readonly ProspectDbContext _db;
    private readonly ProspectingConfig _config;
    private readonly ILogger<ProspectOrchestrator> _logger;

    public ProspectOrchestrator(
        YelpService yelp,
        TechAnalyzer analyzer,
        ProspectDbContext db,
        IOptions<ProspectingConfig> config,
        ILogger<ProspectOrchestrator> logger)
    {
        _yelp = yelp;
        _analyzer = analyzer;
        _db = db;
        _config = config.Value;
        _logger = logger;
    }

    /// <summary>
    /// Run the full discovery + analysis pipeline for a given category.
    /// </summary>
    public async Task<int> RunSearchAsync(
        string category,
        CancellationToken ct = default)
    {
        // Step 1: Discover businesses from Yelp
        _logger.LogInformation("Discovering '{Category}' businesses...", category);

        var businesses = new List<Business>();

        if (!string.IsNullOrEmpty(_config.YelpApiKey))
        {
            var yelpResults = await _yelp.SearchCategoryAsync(category, ct: ct);
            businesses.AddRange(yelpResults);
        }

        _logger.LogInformation("Found {Count} businesses for '{Category}'",
            businesses.Count, category);

        var newCount = 0;

        foreach (var biz in businesses)
        {
            // Deduplicate — skip if we already have this business
            var exists = await _db.Businesses
                .AnyAsync(b => b.Name == biz.Name && b.City == biz.City, ct);

            if (exists) continue;

            // Step 2: Analyze website if present
            if (!string.IsNullOrWhiteSpace(biz.Website))
            {
                var result = await _analyzer.AnalyzeAsync(biz.Website, ct);
                biz.OutdatedScore = result.Score;
                biz.AnalysisSummary = result.Summary;
                biz.TechSignals = result.Signals.Select(s => new TechSignal
                {
                    Name = s.Name,
                    Category = s.Category,
                    Severity = s.Severity
                }).ToList();
            }
            else
            {
                // No website = automatic strong prospect
                biz.OutdatedScore = 90;
                biz.AnalysisSummary =
                    "No website found — strong candidate for web development services";
            }

            biz.LastAnalyzedAt = DateTime.UtcNow;
            _db.Businesses.Add(biz);
            newCount++;

            // Rate limiting
            await Task.Delay(_config.RequestDelayMs, ct);
        }

        await _db.SaveChangesAsync(ct);

        _logger.LogInformation("Added {NewCount} new businesses for '{Category}'",
            newCount, category);

        return newCount;
    }

    /// <summary>
    /// Run all categories sequentially.
    /// </summary>
    public async Task<int> RunFullScanAsync(CancellationToken ct = default)
    {
        var totalNew = 0;

        foreach (var category in _config.Categories)
        {
            try
            {
                totalNew += await RunSearchAsync(category, ct);
            }
            catch (Exception ex)
            {
                _logger.LogError("Failed category '{Category}': {Message}",
                    category, ex.Message);
            }
        }

        return totalNew;
    }
}
```

---

## Part 8: Razor Pages + HTMX Web UI

This is where it all comes together visually. Razor Pages handle server-side rendering, and HTMX adds interactivity without writing JavaScript.

### 8.1 — Register Services in Program.cs

Replace the contents of `Program.cs`:

```csharp
using DfwProspectFinder.Data;
using DfwProspectFinder.Models;
using DfwProspectFinder.Services;
using Htmx;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Razor Pages
builder.Services.AddRazorPages();

// Configuration
builder.Services.Configure<ProspectingConfig>(
    builder.Configuration.GetSection("Prospecting"));

// Database
builder.Services.AddDbContext<ProspectDbContext>(options =>
    options.UseSqlite("Data Source=prospects.db"));

// HTTP clients (each gets its own managed HttpClient instance)
builder.Services.AddHttpClient<YelpService>();
builder.Services.AddHttpClient<GooglePlacesService>();
builder.Services.AddHttpClient<TechAnalyzer>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(15);
});
builder.Services.AddHttpClient<WebScraperService>();

// Services
builder.Services.AddScoped<ProspectOrchestrator>();

var app = builder.Build();

// Ensure database is created
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ProspectDbContext>();
    db.Database.Migrate();
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.MapRazorPages();

app.Run();
```

### 8.2 — Shared Layout with HTMX

Edit `Pages/Shared/_Layout.cshtml`:

```html
@addTagHelper *, Htmx.TagHelpers
<!DOCTYPE html>
<html lang="en">
<head>
    <meta charset="utf-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1.0" />
    <title>@ViewData["Title"] - DFW Prospect Finder</title>

    <!-- Simple CSS — no build step needed -->
    <link rel="stylesheet"
          href="https://cdn.jsdelivr.net/npm/water.css@2/out/water.css" />

    <style>
        nav { display: flex; gap: 1rem; margin-bottom: 2rem; }
        nav a { text-decoration: none; padding: 0.5rem 1rem;
                border-radius: 4px; background: #e9ecef; }
        nav a:hover { background: #dee2e6; }
        .score-high { color: #d63384; font-weight: bold; }
        .score-medium { color: #fd7e14; }
        .score-low { color: #6c757d; }
        .htmx-indicator { display: none; }
        .htmx-request .htmx-indicator { display: inline; }
        .htmx-request.htmx-indicator { display: inline; }
        table { width: 100%; border-collapse: collapse; }
        th, td { text-align: left; padding: 0.5rem; border-bottom: 1px solid #dee2e6; }
        th { background: #f8f9fa; }
        .badge { display: inline-block; padding: 0.2rem 0.5rem; border-radius: 3px;
                 font-size: 0.8rem; margin: 0.1rem; }
        .badge-critical { background: #dc3545; color: white; }
        .badge-high { background: #fd7e14; color: white; }
        .badge-medium { background: #ffc107; }
        .badge-low { background: #e9ecef; }
    </style>
</head>
<body>
    <h1>DFW Prospect Finder</h1>
    <nav>
        <a href="/">Dashboard</a>
        <a href="/Prospects">Prospects</a>
        <a href="/Search">Run Search</a>
    </nav>

    <main>
        @RenderBody()
    </main>

    <!-- HTMX — this single script is all you need for interactivity -->
    <script src="https://unpkg.com/htmx.org@1.9.10"></script>
</body>
</html>
```

> **Why Water.css?** It's a tiny classless CSS framework that makes plain HTML look good with zero effort. No class names needed — it just styles semantic HTML elements. Perfect for a personal tool.

### 8.3 — Dashboard Page

Edit `Pages/Index.cshtml`:

```html
@page
@model DfwProspectFinder.Pages.IndexModel
@{ ViewData["Title"] = "Dashboard"; }

<h2>Overview</h2>

<div style="display: grid; grid-template-columns: repeat(4, 1fr); gap: 1rem;">
    <div>
        <h3>@Model.TotalProspects</h3>
        <p>Total Businesses</p>
    </div>
    <div>
        <h3 class="score-high">@Model.StrongProspects</h3>
        <p>Strong Prospects (70+)</p>
    </div>
    <div>
        <h3 class="score-medium">@Model.GoodProspects</h3>
        <p>Good Prospects (40-69)</p>
    </div>
    <div>
        <h3>@Model.NoWebsite</h3>
        <p>No Website</p>
    </div>
</div>

<h2>Top Prospects</h2>

<!-- HTMX: load the top prospects table without a full page reload -->
<div hx-get="/Prospects?handler=TopProspects&count=10"
     hx-trigger="load"
     hx-target="this">
    <p class="htmx-indicator">Loading top prospects...</p>
</div>

<h2>Recent Searches</h2>
<p>Last scan: @(Model.LastScanDate?.ToString("g") ?? "Never")</p>
```

Create `Pages/Index.cshtml.cs`:

```csharp
using DfwProspectFinder.Data;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace DfwProspectFinder.Pages;

public class IndexModel : PageModel
{
    private readonly ProspectDbContext _db;

    public IndexModel(ProspectDbContext db) => _db = db;

    public int TotalProspects { get; set; }
    public int StrongProspects { get; set; }
    public int GoodProspects { get; set; }
    public int NoWebsite { get; set; }
    public DateTime? LastScanDate { get; set; }

    public async Task OnGetAsync()
    {
        TotalProspects = await _db.Businesses.CountAsync();
        StrongProspects = await _db.Businesses.CountAsync(b => b.OutdatedScore >= 70);
        GoodProspects = await _db.Businesses
            .CountAsync(b => b.OutdatedScore >= 40 && b.OutdatedScore < 70);
        NoWebsite = await _db.Businesses
            .CountAsync(b => b.Website == null || b.Website == "");
        LastScanDate = await _db.Businesses
            .OrderByDescending(b => b.DiscoveredAt)
            .Select(b => (DateTime?)b.DiscoveredAt)
            .FirstOrDefaultAsync();
    }
}
```

### 8.4 — Prospects List Page

Create `Pages/Prospects/Index.cshtml`:

```html
@page
@model DfwProspectFinder.Pages.Prospects.IndexModel
@{ ViewData["Title"] = "Prospects"; }

<h2>All Prospects</h2>

<!-- Filters — HTMX submits these without a page reload -->
<form hx-get="/Prospects"
      hx-target="#prospect-table"
      hx-push-url="true"
      style="display: flex; gap: 1rem; margin-bottom: 1rem; flex-wrap: wrap;">

    <select name="category" hx-get="/Prospects" hx-target="#prospect-table">
        <option value="">All Categories</option>
        @foreach (var cat in Model.Categories)
        {
            <option value="@cat" selected="@(cat == Model.CurrentCategory)">@cat</option>
        }
    </select>

    <select name="minScore" hx-get="/Prospects" hx-target="#prospect-table">
        <option value="0">All Scores</option>
        <option value="20" selected="@(Model.MinScore == 20)">20+ (Moderate)</option>
        <option value="40" selected="@(Model.MinScore == 40)">40+ (Good)</option>
        <option value="70" selected="@(Model.MinScore == 70)">70+ (Strong)</option>
    </select>

    <input type="search"
           name="search"
           value="@Model.SearchTerm"
           placeholder="Search by name..."
           hx-get="/Prospects"
           hx-target="#prospect-table"
           hx-trigger="keyup changed delay:300ms" />
</form>

<div id="prospect-table">
    @await Html.PartialAsync("_ProspectTable", Model.Prospects)
</div>
```

Create the partial `Pages/Prospects/_ProspectTable.cshtml`:

```html
@model List<DfwProspectFinder.Models.Business>

<p>Showing @Model.Count prospects</p>

<table>
    <thead>
        <tr>
            <th>Score</th>
            <th>Name</th>
            <th>City</th>
            <th>Category</th>
            <th>Website</th>
            <th>Signals</th>
        </tr>
    </thead>
    <tbody>
        @foreach (var biz in Model)
        {
            var scoreClass = biz.OutdatedScore >= 70 ? "score-high"
                : biz.OutdatedScore >= 40 ? "score-medium" : "score-low";
            <tr>
                <td class="@scoreClass">@biz.OutdatedScore</td>
                <td>
                    <a href="/Prospects/Details?id=@biz.Id">@biz.Name</a>
                    @if (biz.Rating.HasValue)
                    {
                        <br /><small>@biz.Rating.Value.ToString("0.0") stars
                            (@(biz.ReviewCount ?? 0) reviews)</small>
                    }
                </td>
                <td>@biz.City</td>
                <td>@biz.Category</td>
                <td>
                    @if (!string.IsNullOrEmpty(biz.Website))
                    {
                        <a href="@biz.Website" target="_blank">Visit</a>
                    }
                    else
                    {
                        <em>None</em>
                    }
                </td>
                <td>
                    @foreach (var signal in biz.TechSignals.Take(3))
                    {
                        var badgeClass = signal.Severity switch
                        {
                            DfwProspectFinder.Models.Severity.Critical => "badge-critical",
                            DfwProspectFinder.Models.Severity.High => "badge-high",
                            DfwProspectFinder.Models.Severity.Medium => "badge-medium",
                            _ => "badge-low"
                        };
                        <span class="badge @badgeClass">@signal.Name</span>
                    }
                    @if (biz.TechSignals.Count > 3)
                    {
                        <span class="badge badge-low">+@(biz.TechSignals.Count - 3) more</span>
                    }
                </td>
            </tr>
        }
    </tbody>
</table>
```

Create `Pages/Prospects/Index.cshtml.cs`:

```csharp
using DfwProspectFinder.Data;
using DfwProspectFinder.Models;
using Htmx;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace DfwProspectFinder.Pages.Prospects;

public class IndexModel : PageModel
{
    private readonly ProspectDbContext _db;

    public IndexModel(ProspectDbContext db) => _db = db;

    public List<Business> Prospects { get; set; } = new();
    public List<string> Categories { get; set; } = new();
    public string? CurrentCategory { get; set; }
    public int MinScore { get; set; }
    public string? SearchTerm { get; set; }

    public async Task<IActionResult> OnGetAsync(
        string? category = null,
        int minScore = 0,
        string? search = null)
    {
        CurrentCategory = category;
        MinScore = minScore;
        SearchTerm = search;

        Categories = await _db.Businesses
            .Select(b => b.Category)
            .Distinct()
            .OrderBy(c => c)
            .ToListAsync();

        var query = _db.Businesses
            .Include(b => b.TechSignals)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(category))
            query = query.Where(b => b.Category == category);

        if (minScore > 0)
            query = query.Where(b => b.OutdatedScore >= minScore);

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(b => b.Name.Contains(search));

        Prospects = await query
            .OrderByDescending(b => b.OutdatedScore)
            .Take(100)
            .ToListAsync();

        // If this is an HTMX request, return just the table partial
        if (Request.IsHtmx())
        {
            return Partial("_ProspectTable", Prospects);
        }

        return Page();
    }

    // Handler for the dashboard's "top prospects" HTMX call
    public async Task<IActionResult> OnGetTopProspectsAsync(int count = 10)
    {
        var topProspects = await _db.Businesses
            .Include(b => b.TechSignals)
            .OrderByDescending(b => b.OutdatedScore)
            .Take(count)
            .ToListAsync();

        return Partial("_ProspectTable", topProspects);
    }
}
```

### 8.5 — Search Trigger Page

Create `Pages/Search/Index.cshtml`:

```html
@page
@model DfwProspectFinder.Pages.Search.IndexModel
@{ ViewData["Title"] = "Run Search"; }

<h2>Run a New Search</h2>

<form method="post">
    <label>
        Category:
        <select name="category">
            <option value="">-- All Categories --</option>
            <option value="plumbers">Plumbers</option>
            <option value="electricians">Electricians</option>
            <option value="hvac">HVAC</option>
            <option value="contractors">Contractors</option>
            <option value="restaurants">Restaurants</option>
            <option value="dentists">Dentists</option>
            <option value="lawyers">Lawyers</option>
            <option value="accountants">Accountants</option>
            <option value="realestate">Real Estate</option>
            <option value="veterinarians">Veterinarians</option>
            <option value="autorepair">Auto Repair</option>
            <option value="landscaping">Landscaping</option>
        </select>
    </label>
    <br /><br />

    <!-- HTMX: POST the form and show results inline -->
    <button type="submit"
            hx-post="/Search"
            hx-target="#search-results"
            hx-indicator="#search-spinner">
        Start Search
    </button>

    <span id="search-spinner" class="htmx-indicator">
        Searching... this may take a few minutes.
    </span>
</form>

<div id="search-results">
    @if (Model.ResultMessage != null)
    {
        <p>@Model.ResultMessage</p>
    }
</div>
```

Create `Pages/Search/Index.cshtml.cs`:

```csharp
using DfwProspectFinder.Services;
using Htmx;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DfwProspectFinder.Pages.Search;

public class IndexModel : PageModel
{
    private readonly ProspectOrchestrator _orchestrator;

    public IndexModel(ProspectOrchestrator orchestrator)
        => _orchestrator = orchestrator;

    public string? ResultMessage { get; set; }

    public void OnGet() { }

    public async Task<IActionResult> OnPostAsync(string? category)
    {
        int newCount;

        if (string.IsNullOrWhiteSpace(category))
        {
            newCount = await _orchestrator.RunFullScanAsync();
            ResultMessage = $"Full scan complete. Added {newCount} new businesses.";
        }
        else
        {
            newCount = await _orchestrator.RunSearchAsync(category);
            ResultMessage = $"Search for '{category}' complete. " +
                           $"Added {newCount} new businesses.";
        }

        if (Request.IsHtmx())
        {
            return Content($"<p>{ResultMessage} " +
                $"<a href='/Prospects'>View prospects →</a></p>",
                "text/html");
        }

        return Page();
    }
}
```

### 8.6 — How HTMX Works (Quick Explanation)

HTMX is the key to making this feel interactive without writing JavaScript. Here's the mental model:

In a traditional web app, clicking a link does a full page reload. In a JS SPA (React, Vue), clicking triggers a JavaScript fetch that updates the DOM. HTMX sits in between — it lets any HTML element make HTTP requests and swap the response into a target element.

When you write `hx-get="/Prospects"` on a `<select>`, HTMX intercepts the change event, makes a GET request to `/Prospects`, and replaces the contents of whatever `hx-target` points to with the response HTML. Your Razor Page handler detects the HTMX request (via `Request.IsHtmx()`) and returns just the partial HTML fragment instead of the full page.

The result: instant filtering, live search, and dynamic updates — all with zero JavaScript on your end. The server renders HTML, HTMX swaps it in.

---

## Part 9: Running the Project

### 9.1 — Set API Keys

```bash
# Use User Secrets (recommended — keys stay out of source control)
dotnet user-secrets set "Prospecting:YelpApiKey" "your-yelp-key-here"
dotnet user-secrets set "Prospecting:GoogleApiKey" "your-google-key-here"
```

### 9.2 — Apply Database Migrations

```bash
dotnet ef database update
```

### 9.3 — Run It

```bash
dotnet run
```

Then open `https://localhost:5001` (or whatever port it shows). You'll see the dashboard. Go to "Run Search", pick a category, and kick off your first scan.

### 9.4 — Development Workflow

```bash
# Hot reload — automatically restarts when you save files
dotnet watch run
```

This is like `nodemon` in the Node world. Edit a `.cshtml` file and the browser refreshes automatically.

---

## Part 10: Key C# Concepts — Quick Reference

| C# | JavaScript/TypeScript | Notes |
|---|---|---|
| `var x = 5` | `let x = 5` | Type-inferred variable |
| `const int x = 5` | `const x = 5` | Compile-time constant only |
| `string?` | `string \| null` | Nullable type |
| `x?.Length` | `x?.length` | Null conditional (identical) |
| `x ?? "default"` | `x ?? "default"` | Null coalescing (identical) |
| `x!` | `x!` | Null forgiving (identical) |
| `async Task<T>` | `async function(): Promise<T>` | Async method |
| `await task` | `await promise` | Same (no `.Result`!) |
| `Task.WhenAll()` | `Promise.all()` | Parallel async |
| `record Foo(...)` | `interface Foo { ... }` | Immutable data type |
| `class Foo { ... }` | `class Foo { ... }` | Same concept |
| `.Where(x => ...)` | `.filter(x => ...)` | LINQ = array methods |
| `.Select(x => ...)` | `.map(x => ...)` | Projection |
| `x => x.Name` | `x => x.name` | Lambda (identical syntax) |
| `switch expression` | `switch` / ternary chain | Pattern matching |
| `$"Hello {name}"` | `` `Hello ${name}` `` | String interpolation |
| `nameof(x)` | — | Get name as string (no JS equivalent) |
| `using (resource)` | — | Auto-dispose (like Python's `with`) |
| `IEnumerable<T>` | `Iterable<T>` | Lazy sequence |
| `List<T>` | `Array<T>` | Mutable list |

---

## Part 11: Extending the Tool

### 11.1 — CSV Export

Add an export endpoint to the Prospects page — a simple handler that returns a CSV file:

```csharp
// Add to Pages/Prospects/Index.cshtml.cs
public async Task<IActionResult> OnGetExportAsync()
{
    var prospects = await _db.Businesses
        .Include(b => b.TechSignals)
        .OrderByDescending(b => b.OutdatedScore)
        .ToListAsync();

    var sb = new StringBuilder();
    sb.AppendLine("Name,Address,City,Phone,Website,Category,Score,Summary");

    foreach (var b in prospects)
    {
        sb.AppendLine($"\"{b.Name}\",\"{b.Address}\",\"{b.City}\"," +
            $"\"{b.Phone}\",\"{b.Website}\",\"{b.Category}\"," +
            $"{b.OutdatedScore},\"{b.AnalysisSummary}\"");
    }

    return File(Encoding.UTF8.GetBytes(sb.ToString()),
        "text/csv", $"dfw_prospects_{DateTime.Now:yyyy-MM-dd}.csv");
}
```

Then add an export button to the Razor page: `<a href="/Prospects?handler=Export">Export CSV</a>`.

### 11.2 — Re-analyze Stale Data

Add a handler that re-analyzes businesses that haven't been checked in a while — useful for catching sites that have been updated or gone offline since your last scan.

### 11.3 — Deeper Website Checks

Same extensions as the Kotlin guide: copyright year in footers, broken links, page load timing, SSL cert age, Google Analytics presence, and social media links.

### 11.4 — Background Processing with Hosted Services

For long-running scans, move the work to a background service so the web UI stays responsive:

```csharp
public class ScanBackgroundService : BackgroundService
{
    // Runs scans on a schedule without blocking the web server
}
```

This is the .NET equivalent of a worker thread or a job queue in Node.

---

## Part 12: Legal and Ethical Considerations

Same rules as the Kotlin guide apply here:

**API Terms of Service** — Yelp and Google have terms governing data use. Personal research and small-scale prospecting is generally fine. Don't resell raw data or build a competing directory.

**Web Scraping** — Scraping public websites for business contact info is generally considered legal, but be respectful. Don't hammer servers, respect robots.txt, and don't scrape login-gated content.

**CAN-SPAM** — If you use results for email outreach, comply with CAN-SPAM: include a physical address, opt-out mechanism, and honest subject lines.

**Rate Limiting** — Always include delays. The 500ms delay in this guide is a minimum. Be a good internet citizen.

---

## Getting Started Checklist

1. Install .NET 9 SDK
2. `dotnet new webapp -n DfwProspectFinder -f net9.0`
3. Add NuGet packages (AngleSharp, EF Core SQLite, Htmx)
4. Create models, DbContext, and run `dotnet ef migrations add InitialCreate`
5. Get a Yelp API key and set it with `dotnet user-secrets`
6. Build YelpService and test with one category
7. Build TechAnalyzer and test against a few known websites
8. Build ProspectOrchestrator to wire discovery + analysis
9. Set up the Razor Pages (Layout, Dashboard, Prospects, Search)
10. `dotnet watch run` and open the browser
11. Run your first search and review prospects
12. Iterate: add Google Places, CSV export, more categories, background scanning

Take it one service at a time. Each piece is independently testable. The Yelp service alone will give you real data to work with from day one.

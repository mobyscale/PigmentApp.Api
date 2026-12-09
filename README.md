<h1><img width="54" height="64" alt="PigmentApp.Api" src="https://raw.githubusercontent.com/mobyscale/PigmentApp.Api/main/icon.png" style="vertical-align:middle;margin-right:8px;" /> PigmentApp.Api</h1>

[![NuGet](https://img.shields.io/nuget/v/PigmentApp.Api.svg)](https://www.nuget.org/packages/PigmentApp.Api/)
[![CI](https://github.com/mobyscale/PigmentApp.Api/actions/workflows/ci.yml/badge.svg)](https://github.com/mobyscale/PigmentApp.Api/actions/workflows/ci.yml)

A strongly-typed .NET client for the [Pigment External API](https://kb.pigment.com/docs/api-management): imports, exports, Data Flows, files and modeling metadata. It includes `AddPigment()` helpers for dependency injection and `IHttpClientFactory`.

> This is a community library. It is not made or supported by Pigment.

- Targets .NET 8 and .NET 10. It is trim and AOT compatible.
- Methods return the models directly and throw `PigmentApiException` on errors.
- Each Pigment API key scope can use a different key.
- Includes polling helpers for imports and Data Flows, async enumeration of files, and streaming CSV exports.

## Installation

```bash
dotnet add package PigmentApp.Api
```

## Setup

### ASP.NET Core or a generic host

```csharp
var builder = WebApplication.CreateBuilder(args);

// Binds the "Pigment" configuration section.
builder.AddPigment();
```

```json
{
  "Pigment": {
    "ApiKey": "<your Pigment API key>"
  }
}
```

Other ways to register the client:

| Call | Use when |
| --- | --- |
| `builder.AddPigment()` | You use `IHostApplicationBuilder` and the `Pigment` configuration section |
| `services.AddPigment(configuration.GetSection("Pigment"))` | You bind a configuration section yourself |
| `services.AddPigment(options => { ... })` | You set the options in code |
| `services.AddPigment(apiKey)` | You only need one API key |

`AddPigment` registers `IPigmentClient` and each API-specific client, so you can inject only what you need:

| Interface | Pigment API | API key scope |
| --- | --- | --- |
| `IPigmentMetadataClient` | Applications, snapshots, blocks, views, import configurations | Modeling metadata |
| `IPigmentImportsClient` | Push CSV, trigger imports and data copies, import status | Import |
| `IPigmentExportsClient` | Export views, lists, metrics and tables as CSV | Export |
| `IPigmentDataFlowsClient` | List and trigger Data Flows, execution status | Data Flows |
| `IPigmentFilesClient` | Upload, list and download files | Files |

`BaseAddress` and `PollingInterval` are validated when the host starts. The API key is checked when a request is sent. So an app can start with no key and turn off its Pigment features. A request for an API that has no key throws `InvalidOperationException` before it is sent.

### API keys

A Pigment API key has one scope. If you have one key for each API, set the scoped keys. A scoped key takes precedence over `ApiKey`.

```json
{
  "Pigment": {
    "ImportApiKey": "<Import key>",
    "ExportApiKey": "<Export key>",
    "MetadataApiKey": "<Modeling metadata key>",
    "FilesApiKey": "<Files key>",
    "DataFlowsApiKey": "<Data Flows key>"
  }
}
```

| Option | Default | Description |
| --- | --- | --- |
| `BaseAddress` | `https://pigment.app/` | The Pigment API address |
| `ApiKey` | | The key for an API that has no scoped key |
| `ImportApiKey`, `ExportApiKey`, `MetadataApiKey`, `FilesApiKey`, `DataFlowsApiKey` | | The key for one API |
| `PollingInterval` | `00:00:05` | The time between status requests in `WaitForCompletionAsync` |

### Resilience and timeouts

The client uses HTTP/2, because Pigment can cut off streamed exports on HTTP/1.x with no error.

`AddPigment` returns the `IHttpClientBuilder`, so you can add handlers. For example, with [Microsoft.Extensions.Http.Resilience](https://www.nuget.org/packages/Microsoft.Extensions.Http.Resilience):

```csharp
builder.AddPigment()
    .AddStandardResilienceHandler(options =>
    {
        // Large exports can take minutes.
        options.AttemptTimeout.Timeout = TimeSpan.FromMinutes(2);
        options.CircuitBreaker.SamplingDuration = TimeSpan.FromMinutes(4);
        options.TotalRequestTimeout.Timeout = TimeSpan.FromMinutes(6);
    });
```

Pigment returns `429 Too Many Requests` when you send too many requests. The standard resilience handler retries these responses and obeys the `Retry-After` header. A retry can send a `PushCsvAsync` or `UploadAsync` stream again only if the stream is seekable.

Without a resilience handler, the `HttpClient` timeout is 100 seconds. To change it, call `.ConfigureHttpClient(client => client.Timeout = TimeSpan.FromMinutes(5))`.

### Without dependency injection

```csharp
using var httpClient = new HttpClient();
var pigment = new PigmentClient(httpClient, new PigmentOptions { ApiKey = "<your API key>" });
```

## Usage

### Find applications, blocks and import configurations

```csharp
public class PigmentCatalog(IPigmentMetadataClient metadata)
{
    public async Task PrintAsync(CancellationToken ct)
    {
        foreach (var app in await metadata.GetApplicationsAsync(ct))
        {
            foreach (var block in await metadata.GetBlocksAsync(app.Id, ct))
            {
                Console.WriteLine($"{app.Name} / {block.Name} ({block.Type})");
            }
        }
    }
}
```

### Import a CSV file and wait for the result

```csharp
await using var csv = File.OpenRead("actuals.csv");

var import = await pigment.Imports.PushCsvAsync(configurationId, csv, ct);
var report = await pigment.Imports.WaitForCompletionAsync(import.ImportId, includeDetailedReport: true, cancellationToken: ct);

if (report.Status is ImportStatus.Failed)
{
    foreach (var error in report.Errors ?? [])
    {
        Console.WriteLine($"{error.Name}: {error.Description}");
    }
}
else
{
    Console.WriteLine($"Inserted {report.DetailedReport?.Summary.InsertedCount} rows");
}
```

`WaitForCompletionAsync` does not throw when the import fails. To limit the wait, pass a `CancellationToken` with a timeout.

To start an integration import, list data copy or metric data copy, use `TriggerAsync(configurationId)`.

### Export data

The `Export*Async` methods return the CSV as a stream. The `Export*AsStringAsync` methods read it into memory.

```csharp
await using var csv = await pigment.Exports.ExportTableAsync(tableId, new TableExportRequest
{
    Scenarios = [budgetScenarioId],
    Fields =
    [
        ExportField.Dimension(monthDimensionId, displayName: "Month"),
        ExportField.Dimension(countryDimensionId, displayPropertyTechnicalName: "IsoCode"),
        ExportField.Value(revenueMetricId, displayName: "Revenue"),
    ],
    ExportFilter = ExportFilter.And(
        ExportFilter.Dimension(countryDimensionId, franceId, germanyId),
        ExportFilter.Value(revenueMetricId, FilterCondition.GreaterThan(1000))),
    FieldDelimiter = ExportCsvDelimiter.Comma,
    FriendlyHeaders = true,
}, ct);

await using var file = File.Create("revenue.csv");
await csv.CopyToAsync(file, ct);
```

```csharp
string items = await pigment.Exports.ExportListAsStringAsync(listId, new ListExportRequest
{
    PropertyTechnicalNames = ["Name", "Region"],
}, ct);
```

### Run a Data Flow

```csharp
var flows = await pigment.DataFlows.GetDataFlowsAsync(applicationId, ct);
var run = await pigment.DataFlows.TriggerAsync(flows.Single(f => f.Name == "Nightly load").Id, ct);
var execution = await pigment.DataFlows.WaitForCompletionAsync(run.DataFlowExecutionId, cancellationToken: ct);

Console.WriteLine(execution.Status); // Completed, PartialFailure or Failed
```

### Files

```csharp
await using var content = File.OpenRead("assumptions.xlsx");
var uploaded = await pigment.Files.UploadAsync(applicationId, content, "assumptions.xlsx", cancellationToken: ct);

await foreach (var file in pigment.Files.GetAllFilesAsync(applicationId, ct))
{
    Console.WriteLine($"{file.DisplayFilename} ({file.SizeBytes} bytes)");
}

await using var download = await pigment.Files.DownloadAsync(applicationId, uploaded.Id, ct);
```

### Errors

A response that is not successful throws `PigmentApiException`. It is an `HttpRequestException`, so `StatusCode` is available. It also has the response body and the `Retry-After` time.

```csharp
try
{
    await pigment.Imports.TriggerAsync(configurationId, ct);
}
catch (PigmentApiException ex) when (ex.StatusCode == HttpStatusCode.TooManyRequests)
{
    await Task.Delay(ex.RetryAfter ?? TimeSpan.FromSeconds(30), ct);
}
```

If a status enum gets a value that this library does not know, the value is `Unknown`. The client does not throw.

## Scope

This library covers the `/api/v1/` endpoints of the [Pigment External API specification](https://pigment.app/api/swagger/external-api.swagger.json). A copy is in [`api/`](api/external-api.swagger.json). It does not cover the older endpoints without a version, because each of them has a `/v1/` replacement.

## Building

```bash
dotnet test
dotnet pack src/PigmentApp.Api -c Release
```

## License

[Apache-2.0](LICENSE)

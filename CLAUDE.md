# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project

`PigmentApp.Api` is a public NuGet package: a hand-written .NET client for the Pigment External API. It is a community library, not affiliated with Pigment. The source spec is `api/external-api.swagger.json` (from https://pigment.app/api/swagger/external-api.swagger.json). Only the `/api/v1/` endpoints are implemented; the unversioned legacy endpoints are intentionally excluded because each has a v1 replacement.

## Commands

```bash
dotnet build -c Release                     # warnings are errors; builds net8.0 and net10.0
dotnet test                                 # runs tests on both target frameworks
dotnet test -f net10.0 --filter "FullyQualifiedName~ImportsClientTests"           # one class, one TFM
dotnet test -f net10.0 --filter "FullyQualifiedName~ImportsClientTests.PushCsvAsync_String_SendsCsvBody"
dotnet pack src/PigmentApp.Api -c Release -o artifacts -p:Version=1.2.3
```

There is no separate lint step: `Directory.Build.props` sets `TreatWarningsAsErrors`, `AnalysisLevel=latest-recommended`, and the library sets `IsAotCompatible` (trim/AOT analyzers) and `GenerateDocumentationFile` (every public member needs an XML doc comment).

## Architecture

- `PigmentClient` (`IPigmentClient`) is a facade with one sub-client per **Pigment API key scope**: `Metadata`, `Imports`, `Exports`, `DataFlows`, `Files` (`Clients/`). Interfaces are public; implementations are `internal sealed` and take a shared `Internal/PigmentHttp`.
- **API key scopes drive the design.** Pigment keys are scoped to one API type. Each sub-client declares `const PigmentApiScope Scope`, and `PigmentHttp` sets `Authorization: Bearer` per request from `PigmentOptions.GetApiKey(scope)` (scoped key, else `ApiKey`, else `InvalidOperationException`). When adding an endpoint, put it in the sub-client whose key scope Pigment requires (e.g. `importConfigurations` is Metadata, not Imports).
- `PigmentHttp` builds absolute URIs from `PigmentOptions.BaseAddress` (normalizes a trailing slash; `HttpClient.BaseAddress` is not used), adds the User-Agent, and maps non-success responses to `PigmentApiException` (an `HttpRequestException` with `ResponseBody` and `RetryAfter`). It deliberately does not dispose requests, because that would dispose caller-owned upload streams. Stream results are wrapped in `ResponseStream`, which disposes the `HttpResponseMessage`.
- **JSON is source-generated** (`Internal/PigmentJsonContext`, web defaults, `WhenWritingNull`). Every new request/response type must be added there with `[JsonSerializable]`. Do not use reflection-based `JsonSerializer` calls; they break the AOT analyzers.
- **Models** (`Models/`) rename the spec's `Api...Dto`/`...Presenter` schemas to clean names and use `[JsonPropertyName]` where the C# name differs from the wire name. Response enums have `Unknown = 0` and `[JsonConverter(typeof(LenientEnumConverter<T>))]` so new server values do not throw; request-only enums use `JsonStringEnumConverter<T>`. Request models expose factory methods (`ExportFilter.And/Or/Dimension/Value`, `FilterCondition.*`, `ExportField.*`); `FilterValue` is an implicit-conversion struct for the spec's string/number/boolean `oneOf`.
- **DI** (`DependencyInjection/`) lives in the `Microsoft.Extensions.DependencyInjection` and `Microsoft.Extensions.Hosting` namespaces for discoverability. `AddPigment` overloads register a named `HttpClient` with `AddTypedClient<IPigmentClient>`, register each sub-client interface as transient (resolved from `IPigmentClient`), add `PigmentOptionsValidator` with `ValidateOnStart`, and return the `IHttpClientBuilder` so callers can add resilience handlers. Configuration binding relies on `EnableConfigurationBindingGenerator`.
- **Package versions are per TFM** in `Directory.Packages.props` (8.x for net8.0, 10.x for net10.0). The 8.x configuration binder generator does not compile under net10.0, so keep them split.

## Tests

xUnit tests in `tests/PigmentApp.Api.Tests` use `TestHelpers/StubHttpHandler` (records requests, body captured at send time) and `TestClient.Create(handler, configure?)`. No mocking libraries. Assert URIs with `AbsoluteUri` (escaped form), not `ToString()`.

## Release

`.github/workflows/ci.yml` builds, tests and packs on every push/PR. Publishing a GitHub release tagged `vX.Y.Z` builds with `-p:Version=X.Y.Z` and pushes to nuget.org with **trusted publishing** (OIDC via `NuGet/login@v1`, environment `nuget`, `vars.NUGET_USER` = the nuget.org user who created the policy). No API key secret is used.

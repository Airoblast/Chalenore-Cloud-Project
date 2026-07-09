# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

---

## Solution Overview

A multi-project .NET 9.0 financial services solution (`Chalenore Cloud Project.slnx`) with six projects:

| Project | Type | Role |
|---|---|---|
| `SMSWizardREST` | ASP.NET Core Web API | SMS/loan origination backend |
| `HeroHubRest` | ASP.NET Core Web API | Advanced processing backend (OCR, AI, rules engine) |
| `SMSWizard_Cloud` | Blazor Server | SMS Wizard UI frontend |
| `HeroHubBlazor` | Blazor Server | HeroHub UI frontend |
| `SharedModels` | .NET Class Library | Cross-project DTOs, models, DB utility |
| `SMSWizardServiceNew` | Windows Service (.NET 4.8) | Background SMS/email/batch processor |

Both Blazor UIs and both APIs reference `SharedModels.csproj` for all shared contracts.

---

## Build & Run Commands

```powershell
# Build entire solution
dotnet build "Chalenore Cloud Project.slnx"

# Run a specific API (from its project folder)
dotnet run --project SMSWizardREST
dotnet run --project HeroHubRest

# Run a specific Blazor UI
dotnet run --project SMSWizard_Cloud
dotnet run --project HeroHubBlazor

# Publish for deployment (win-x64)
dotnet publish SMSWizardREST -c Release -r win-x64
```

There are no automated test projects. APIs expose Swagger UI at `/swagger` in development for manual endpoint testing. PowerShell scripts in project folders (e.g., `test_duplicate_prevention.ps1`) cover specific integration scenarios.

---

## UI Frameworks & Styling

### SMSWizard_Cloud
- **Theme Blueprint:** `SMSWizard_Cloud/Components/Pages/HeroHub/R_HeroHubApplicationsPage.razor`
- **UI Libraries:** MudBlazor 8.x (Material components), Syncfusion Blazor (grids, inputs), DevExpress (reports)
- Read this file before adding or modifying any Blazor page in this project. Replicate its Tailwind class structure, component nesting, and padding tokens exactly.

### HeroHubBlazor
- **Theme Blueprint:** `HeroHubBlazor/Components/Pages/Home.razor`
- **UI Libraries:** MudBlazor 8.x, Syncfusion Blazor, DevExpress reporting
- Read this file before adding or modifying any Blazor page in this project. Replicate its layout margins, typography hierarchy, and utility classes exactly.

---

## ASP.NET Core REST API Architecture (CSI Pattern)

Both API projects enforce a strict **Controller → Interface → Service** pipeline. Never mix concerns across layers.

### Folder Structure (mandatory in both API projects)
- `Controllers/` — HTTP routing, status codes, model validation only. Inherits `ControllerBase`, uses `[ApiController]`. Zero business logic or SQL allowed.
- `Interfaces/` — Async service contracts using SharedModel DTOs (e.g., `Task<IEnumerable<dto_Application>> GetAllAsync()`).
- `Services/` — Implements the corresponding interface. Owns all business logic, SQL connection lifecycle, and DTO mapping.

### DI Registration (`Program.cs`)
```csharp
builder.Services.AddScoped<IMyInterface, MyService>();
```
Controllers inject interfaces only — never concrete service types.

---

## Database Rules

- **CRITICAL — NO EF CORE:** Do not write, scaffold, or reference Entity Framework, NHibernate, LINQ-to-Entities, or any migration tooling under any circumstances.
- **Mandatory pattern:** Raw parameterized SQL via `Microsoft.Data.SqlClient` (`SqlConnection` / `SqlCommand`) or Dapper for SELECT-only mapping.
- **DB Utility:** `SharedModels/Classes/Database.cs` → `clsDatabase_Shared` exposes `ConnectionString()`, `Runq()`, and sequence helpers used across all services.
- Connection strings live in `appsettings.json` under `RESTConfiguration:DBConnectionString` (APIs) and `connectionStrings:SMSWizard_Connection` (legacy service).

**Dapper example (services only):**
```csharp
using IDbConnection connection = new SqlConnection(_db.ConnectionString());
return await connection.QueryAsync<dto_Application>(sql, parameters);
```

---

## SharedModels Project

All DTOs, response wrappers, and the DB utility live here. When adding a new feature:
1. Define the DTO in `SharedModels/DTO/` (sub-folder by domain, e.g., `Application/`, `Gemini/`, `Experian/`).
2. Reference it from both the API service and (if needed) the Blazor UI.
3. Never define request/response models inside an API or UI project — they belong in `SharedModels`.

Key types: `ServiceResponse<T>` (standard API response wrapper), `AppSettings` (config binding model), `clsDatabase_Shared` (DB utility).

---

## Authentication Pattern

Both APIs use **JWT Bearer tokens stored in HTTP-only cookies** (not Authorization headers from the browser). Key points:
- `JwtBearerDefaults.AuthenticationScheme` with cookie extraction override in `Program.cs`.
- Blazor UIs use `CustomAuthenticationStateProvider` + `TokenManager` to handle token refresh transparently.
- `AuthHeaderHandler` (HeroHubBlazor) injects the JWT into outbound `RestSharp` calls automatically.

---

## AI / External Integrations

- **Google Gemini** (`Google.Cloud.AIPlatform.V1`): document extraction (payslips, ID docs, bank statements). Config: `appsettings.json → Gemini:ModelName`.
- **Ollama** (local fallback): same extraction prompts routed to `http://localhost:11434`. Config: `Ollama:Enabled`, `Ollama:ModelName`.
- **Experian**: credit bureau SOAP calls via `ExperianService`. Endpoint: `RESTConfiguration:Experian`.
- **Amplifin**: credit decisioning gateway. Connection string: `connectionStrings:Amplifin`.
- **Meta/WhatsApp**: webhook receiver in `MetaWhatsappController`; outbound via `WhatsAppMsgesService` (singleton).

---

## Interactive Guardrails

**Planning Loop:** Before writing or modifying any files, emit a structured implementation plan listing the affected SharedModel DTOs, Controllers, Services, Interfaces, and Blazor pages. Pause and wait for explicit approval before executing any file changes.

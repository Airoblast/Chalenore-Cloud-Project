# ANTIGRAVITY.md - System Architecture & Engineering Rules

## 🎯 System Bounds & Project Blueprint

This repository houses a multi-project .NET core ecosystem. Direct all system mutations to conform to the project types specified below:

[Repository Root]
├── 📱 UI Frontend Layers
│   ├── SMSWizardCloud/ (Blazor Web UI)
│   └── HeroHubBlazor/  (Blazor Web UI)
└── 🌐 Backend Service Layers
└── [REST API Projects]


---

## 🎨 Frontend UI Alignment

Every UI alteration must match the precise layout parameters, utility tokens, and theme configurations of its host project. Refer to the explicit reference design files below before writing code:

### 1. SMSWizardCloud
* **Design Source of Truth:** `SMSWizardCloud/Chalenore Cloud Project/SMSWizard_Cloud/Components/Pages/HeroHub/R_HeroHubApplicationsPage.razor`
* **Constraint:** Extract and replicate Tailwind classes, structural padding, and component nesting syntax found in this file exactly.

### 2. HeroHub
* **Design Source of Truth:** `HeroHubBlazor/Components/Pages/Home.razor`
* **Constraint:** Replicate layout alignments, margins, and typographic hierarchies defined in this file exactly.

---

## 🌐 ASP.NET Core REST API Architecture

Both REST API projects enforce a strict **Controller-Service-Interface (CSI)** pattern. Structural boundary mixing is prohibited.

### 1. Mandatory Folder Topography
Every API endpoint feature must isolate its concerns across this exact folder matrix:
* `📁 Controllers/` → Pure HTTP protocol handling, routing, status codes, model validation.
* `📁 Services/` → Business logic, direct data operations, mapping.
* `📁 Interfaces/` → Abstract contracts for cross-layer coupling.

### 2. Layer-by-Layer Verification Checklist

[HTTP Request] ──> [Controllers] ──(Constructor Injection)──> [Interfaces] ──> [Services] ──> [Raw SQL Engine]


* **Controllers:** Must inherit from `ControllerBase` and carry the `[ApiController]` metadata. Business logic and SQL handling are strictly forbidden in this layer.
* **Interfaces:** Must house asynchronous contracts passing decoupled, flat DTO layouts (e.g., `Task<IEnumerable<ProductDto>> GetAllProductsAsync();`).
* **Services:** Must implement the corresponding interface exactly. Handles raw connection lifecycles and business mutations.

### 3. Dependency Injection (DI) Engine Rule
* **Registration:** Register services inside `Program.cs` strictly under a scoped lifestyle:
    ```csharp
    builder.Services.AddScoped<IInterface, Service>();
    ```
* **Consumption:** Controllers must strictly instantiate interfaces using **Constructor Injection**. Instantiating concrete classes directly is prohibited.

---

## 🗄️ Database Access Constraints

> ⚠️ **CRITICAL ARCHITECTURAL BOUNDARY**
> This application communicates with the database using **Direct SQL Queries exclusively**.

* 🚫 **PROHIBITED:** Entity Framework Core (EF Core), NHibernate, LINQ-to-Entities, or automated migrations. Do not reference these libraries.
* ✅ **MANDATORY:** Execute raw, explicit ADO.NET commands via `Microsoft.Data.SqlClient`, utilizing highly parameterized transactional strings to prevent injection vectors.

---

## 🛡️ Runtime Execution Guardrails

* **Pre-Flight Planning Loop:** Before executing any physical file-writing or modification scripts, you must emit a structured implementation plan detailing the affected Shared DTOs, Controllers, and Blazor pages.
* **State Pause:** Halt execution immediately after printing the plan. Wait for human operator approval before modifying any files.
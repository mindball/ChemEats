# ChemEats

Internal food-ordering application. Employees browse supplier menus and order meals; administrators manage suppliers, menus, employees and payments, and print reports.

- **Client:** Blazor WebAssembly PWA, in Bulgarian and English, prices in euro
- **Server:** ASP.NET Core Minimal API, which also hosts the client
- **Database:** Firebird through EF Core

## Contents

- [Features](#features)
- [Roles](#roles)
- [Technology](#technology)
- [Solution structure](#solution-structure)
- [Getting started](#getting-started)
- [Configuration](#configuration)
- [Tests](#tests)
- [Database migrations](#database-migrations)
- [API overview](#api-overview)
- [Business rules](#business-rules)
- [Deployment](#deployment)
- [Troubleshooting](#troubleshooting)
- [Contributing](#contributing)

## Features

**Employees**

- Browse menus and order meals for a chosen date
- View and delete their own orders
- View what they owe: meals and other expenses
- Turn email reminders for menus that are about to close on or off
- Change their password

**Supervisors**

- Create menus by hand or from a Word, Excel, CSV or text file, with the meals extracted by AI
- Change the date or closing time of a menu, delete it or finalize it
- Print the report for a menu

**Administrators**

- Manage suppliers, employees and roles, and reset passwords
- Set the company portion (the amount the company pays towards a meal)
- Record payments for meals and other expenses, one by one or all at once
- Manage expense types and per-employee identifiers such as GSM numbers
- Print the summary of outstanding payments, with a column for signatures

**In the background**

- Order reminders by email
- Automatic finalizing of menus whose ordering time has passed

## Roles

| Role | Access |
|---|---|
| Any signed-in user | Menus, own orders, own obligations, own settings |
| `Supervisor` | Also menus, reports and details of suppliers; menu changes only for suppliers they supervise |
| `Admin` | Everything |

The roles `Employee` and `Manager` are also created at startup, but they give no extra access.

## Technology

| Area | Used |
|---|---|
| Platform | .NET 11, C# |
| Client | Blazor WebAssembly, Bootstrap, SweetAlert2 |
| API | ASP.NET Core Minimal API, Swagger (Development only) |
| Data | EF Core, Firebird |
| Sign-in | ASP.NET Core Identity, JWT bearer tokens |
| Menu parsing | Open XML SDK, Ollama, Groq, Gemini |
| Other | Mapster, Serilog |
| Tests | xUnit, Moq, bUnit, SQLite in-memory |

## Solution structure

| Project | Contents | References |
|---|---|---|
| `Shared` | DTOs, enums and `ApiRoutes`, used by both client and server | none |
| `Domain` | Entities, `AppDbContext`, repository interfaces, Identity types | none |
| `Services` | Repository implementations, Mapster mappings | `Domain`, `Shared` |
| `MenuParser` | Text extraction from files and AI meal extraction | none |
| `WebApi` | Endpoints, startup, background jobs, EF Core migrations | `Services`, `MenuParser`, `WebApp` |
| `WebApp` | Blazor pages, components and HTTP data services | `Shared` |
| `Tests/ChemEats.Tests` | Tests, in the same folder structure as the source | all of the above |

```mermaid
flowchart LR
    Browser["WebApp<br/>Blazor WebAssembly"] -->|HTTP + JWT| Api["WebApi<br/>Minimal API"]
    Api --> Services["Services<br/>repositories"]
    Services --> Db[("Firebird")]
    Api --> Parser["MenuParser"]
    Parser --> Ollama
    Parser -.->|fallback| Groq
    Parser -.->|fallback| Gemini
    Api -->|SMTP| Mail["Email"]
```

## Getting started

### Requirements

- [.NET 11 SDK](https://dotnet.microsoft.com/download)
- A Firebird server and an empty database (production runs Firebird 5)
- EF Core tools: `dotnet tool install --global dotnet-ef`
- Optional: [Ollama](https://ollama.com) or a Groq or Gemini API key, for parsing menu files

### First run

Run the commands from the repository root.

1. Store the required settings in user secrets:

   ```powershell
   dotnet user-secrets set "ConnectionStrings:DefaultConnection" "<Firebird connection string>" --project WebApi
   dotnet user-secrets set "Jwt:Issuer" "<issuer>" --project WebApi
   dotnet user-secrets set "Jwt:Audience" "<audience>" --project WebApi
   dotnet user-secrets set "Jwt:Secret" "<random text, at least 32 characters>" --project WebApi
   ```

2. Set the first administrator. This is needed only for an empty database, because employees are added by an administrator:

   ```powershell
   dotnet user-secrets set "BootstrapAdmin:Abbreviation" "<user name>" --project WebApi
   dotnet user-secrets set "BootstrapAdmin:Password" "<temporary password>" --project WebApi
   ```

   The password needs at least 8 characters, including a lowercase letter and a digit, and at least 4 different characters. It must be changed at the first sign-in.

3. Create the tables:

   ```powershell
   dotnet ef database update --project WebApi --startup-project WebApi
   ```

4. Start the application:

   ```powershell
   dotnet run --project WebApi/WebApi.csproj
   ```

Open <https://localhost:7039>. Swagger is at <https://localhost:7039/swagger>.

`WebApi` serves the client too, so it is the only project to start. `WebApp` started on its own has no API to call.

## Configuration

Settings are read from `WebApi/appsettings*.json`, user secrets and environment variables. In environment variables, replace `:` with `__`, for example `Jwt__Secret`.

| Section | Purpose |
|---|---|
| `ConnectionStrings:DefaultConnection` | Firebird connection. **Secret** |
| `Jwt` | `Issuer`, `Audience` and `Secret` are required. `ExpiryMinutes` defaults to 60 and `RememberMeDays` to 30. **Secret** |
| `BootstrapAdmin` | First administrator: `Abbreviation`, `FullName`, `Email`, `Password`. **Secret** |
| `EmailSettings` | SMTP server and sender, for the email reminders. **Secret** |
| `Ollama`, `Groq`, `Gemini` | AI models for menu parsing. The `ApiKey` values are **secret** |
| `OrderReminders` | `Enabled`, `CheckIntervalMinutes`, `LeadTimeMinutes`, `ApplicationUrl` |
| `MenuAutoFinalize` | `Enabled`, `CheckIntervalMinutes` |
| `Cors:AllowedOrigins` | Extra origins allowed to call the API. Empty by default |
| `Serilog` | Logging to the console and to a file |

Never commit secrets to `appsettings*.json`.

The company portion is not in these files. It is set in the admin panel and stored in `WebApi/App_Data/company-settings.json`.

### Menu parsing

Supported files are `.docx`, `.xlsx`, `.csv` and `.txt`. The text is sent to Ollama first. If Ollama fails or takes longer than a minute, Groq is tried, and then Gemini.

## Tests

```powershell
dotnet test Tests/ChemEats.Tests/ChemEats.Tests.csproj
```

Run part of the tests with a filter:

```powershell
dotnet test Tests/ChemEats.Tests/ChemEats.Tests.csproj --filter "FullyQualifiedName~MealOrder"
```

The tests need no Firebird server. Scenarios for manual testing are in [TestCases.txt](TestCases.txt).

## Database migrations

Migrations are in `WebApi/Migrations`. The application does not apply them at startup.

```powershell
dotnet ef migrations add <Name> --project WebApi --startup-project WebApi
dotnet ef database update --project WebApi --startup-project WebApi
```

Check new migrations against Firebird, because the tests run on SQLite. Never edit a migration that has already been applied.

## API overview

Routes are defined in [Shared/ApiRoutes.cs](Shared/ApiRoutes.cs) and used by both the server and the client. Swagger shows the full list with parameters.

| Base route | Purpose | Access |
|---|---|---|
| `api/login` | Sign in and get a token | Public |
| `api/employees` | Employees, roles, passwords | `Admin`; own password: signed in |
| `api/menus` | Menus and file parsing | Reading: signed in; `active`: public; changes: `Admin` or the supplier's supervisor |
| `api/admin/menus` | Finalize a menu | `Admin` or the supplier's supervisor |
| `api/suppliers` | Suppliers | List: signed in; details and editing: `Admin`, `Supervisor`; adding and deleting: `Admin` |
| `api/mealorders` | Own orders and payments | Signed in |
| `api/admin/mealorders` | Payments and outstanding amounts | `Admin` |
| `api/obligations` | Own other expenses | Signed in |
| `api/admin/obligations` | Other expenses of employees | `Admin` |
| `api/admin/obligation-types` | Expense types | `Admin` |
| `api/admin/obligation-identifiers` | Employee identifiers, such as GSM numbers | `Admin` |
| `api/settings` | Company portion | Reading: signed in; changes: `Admin` |
| `api/notifications` | Own reminder settings | Signed in |
| `api/reports` | Data for the menu report | `Admin`, `Supervisor` |

A broken business rule returns HTTP 409 with a description of the problem.

## Business rules

- **One order is one portion.** Ordering three portions creates three orders.
- **Prices are fixed when ordering.** A later price change does not affect existing orders.
- **Menus close at a set time**, between 08:00 and 16:00. After that, or when a menu is finalized by hand, its pending orders are completed and can be paid.
- **The company portion applies once per employee per day**, to the most expensive meal, when the orders are paid. It never applies to other expenses.
- **Deleted orders, menus and expenses stay in the database** and are only marked as deleted.
- **Reports are printed from the browser.** Use "Save as PDF" to get a file.

## Deployment

Production runs on a Debian server, as a self-contained `linux-x64` build behind nginx, managed by the systemd service `chemeats`. The server is reached only over VPN.

See [deploy/linux/README.md](deploy/linux/README.md) for installation and the deploy script.

Releases are made from `master` and tagged `vX.Y.Z`. The version in the bottom right corner of the application is taken from the git tag during the build, so create the tag before building.

## Troubleshooting

**The browser shows an old version.** The service worker of the published application caches its files. Reload the page with Ctrl+F5. If that does not help, run this in the browser console and reload:

```js
navigator.serviceWorker.getRegistrations().then(r => r.forEach(reg => reg.unregister()));
```

**The build cannot copy a file because it is in use.** Visual Studio or a running copy of the application is holding it. Stop debugging or close Visual Studio, then build again.

**"Jwt:Issuer not configured" or a similar message.** A required setting is missing. See [First run](#first-run).

**Nobody can sign in on a new database.** Check that the migrations are applied and that `BootstrapAdmin` is set, then restart the application. The log shows whether the administrator was created.

## Contributing

- Work in a feature branch and open a pull request to `master`.
- Every change in behavior comes with tests.
- Keep dependencies as listed in [Solution structure](#solution-structure). `WebApp` never references `Domain` or `Services`.
- Put business rules in the `Domain` entities, not in the endpoints.
- Never commit secrets, private keys or production settings.

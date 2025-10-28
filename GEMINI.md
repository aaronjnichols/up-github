# GEMINI.md

## Project Overview

This project is a .NET 9 ASP.NET Core Web API named `UnifiedPlatform.WebApi`. It serves as a backend for the Atwell Unified Platform, providing data and services to a client-side application.

**Key Technologies:**

*   **Framework:** ASP.NET Core 9
*   **Authentication:** Windows Authentication (Negotiate)
*   **Database Access:** Dapper and `Microsoft.Data.SqlClient` for connecting to SQL Server databases.
*   **API Documentation:** OpenAPI (Swagger) for development and testing.
*   **Dependencies:**
    *   Dapper
    *   Microsoft.AspNetCore.Authentication.Negotiate
    *   Microsoft.AspNetCore.OpenApi
    *   Microsoft.Data.SqlClient

**Architecture:**

The application follows a standard ASP.NET Core Web API structure. It uses a service-oriented architecture with services registered as singletons. Endpoints are defined to expose functionalities related to the current user and PTO (Paid Time Off).

## Building and Running

**Building:**

To build the project, you can use the .NET CLI:

```bash
dotnet build
```

**Running:**

To run the project locally, you can use the .NET CLI:

```bash
dotnet run --project UnifiedPlatform.WebApi
```

The application will start and listen on the configured port (likely found in `Properties/launchSettings.json`).

**Testing:**

There are no test projects in this solution.

## Development Conventions

*   **Coding Style:** The project uses the standard C# and ASP.NET Core coding conventions.
*   **Error Handling:** The project is configured to treat warnings as errors in both Debug and Release configurations.
*   **Configuration:** Application settings are managed in `appsettings.json` and `appsettings.Development.json`. Connection strings and CORS origins are configured in these files.
*   **Dependencies:** Project dependencies are managed using NuGet packages defined in the `.csproj` file.

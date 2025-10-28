# Project: Unified Platform

## Project Overview

This project is a .NET 9 Web API that serves as the backend for the Unified Platform application. It uses Dapper for data access and connects to two databases: `AtwellBI` and `Vision`. The API provides endpoints for user-related information, PTO (Paid Time Off) management, and potentially other functionalities. It uses Windows Authentication (`Negotiate`) for security.

## Building and Running

To build and run this project, you will need the .NET 9 SDK installed.

**Running the project:**

```bash
dotnet run --project UnifiedPlatform.WebApi
```

This will start the web server. By default, it listens on `http://localhost:5000` and `https://localhost:5001`.

**Building the project:**

```bash
dotnet build
```

This will compile the project and its dependencies.

## Development Conventions

*   **Framework:** The project is built with ASP.NET Core in .NET 9.
*   **Data Access:** Dapper is used for database interactions, suggesting a preference for lightweight, performance-oriented data access over a full-fledged ORM like Entity Framework.
*   **Authentication:** The application uses Windows Authentication, which is suitable for intranet applications.
*   **Configuration:** Application settings, including database connection strings and CORS origins, are managed in `appsettings.json`.
*   **Dependency Injection:** Services are registered for dependency injection in `Program.cs`, following standard ASP.NET Core practices.
*   **Endpoints:** The API endpoints are defined in separate files and then mapped in `Program.cs`. This helps to keep the code organized.

## Best Practices

*   **Required Properties:** The project uses the `required` keyword for non-nullable properties in view models. This ensures that these properties are initialized when the object is created, which helps to prevent null reference exceptions.
*   **Database Project Structure:** The SQL database project is organized by schema and then by object type. For example, tables are located in the `dbo/Tables` folder. This follows best practices for organizing SSDT projects and makes it easier to find and manage database objects.

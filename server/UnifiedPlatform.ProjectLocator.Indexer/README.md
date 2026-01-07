# UnifiedPlatform.ProjectLocator.Indexer

The ProjectLocator Indexer is a command-line tool designed to index project-related data and files into an OpenSearch server. It retrieves configuration details for index servers and folders from the central Portal API and manages the indexing process based on defined schedules or manual triggers.

## Prerequisites

-   .NET 10.0 SDK
-   Access to the Portal API (configured in `appsettings.json`)
-   A running OpenSearch instance

## Configuration

The application requires an `ApiKey` and `ApiUrl` in `appsettings.json` to communicate with the ProjectLocator API:

```json
{
    "ApiKey": "YOUR_API_KEY",
    "ApiUrl": "https://portal.atwell.com/api/projectlocator"
}
```

## Usage

You can run the tool using `dotnet run` followed by the desired command.

### Commands

#### 1. Show Configuration

Retrieve the configuration details for the current computer.

```bash
dotnet run -- config show
```

#### 2. Indexing

Rebuild or update an index in OpenSearch.

```bash
dotnet run -- index [options]
```

**Options:**

-   `-i|--index-name <NAME>`: The specific name of the index to rebuild. If omitted, all due indexes are processed.
-   `-u|--url <URL>`: The URL of the OpenSearch server (Default: `http://localhost:9200`).
-   `-f|--files`: Boolean flag to indicate if files should also be indexed.
-   `--force`: Force a reindex even if it's not currently due based on the scan schedule.
-   `-l|--log-level <LEVEL>`: Set the logging level (`Trace`, `Debug`, `Info`, `Warning`, `Error`, `Critical`, `None`).

**Example:**

```bash
dotnet run -- index --index-name "Projects_2024" --url "http://opensearch-prod:9200" --files
```

## Publishing

The project includes a publish profile (`FolderProfile`) configured to produce a single-file executable for Windows x64.

To publish the application:

```bash
dotnet publish -c Release /p:PublishProfile=FolderProfile
```

The published output will be located in:
`bin\Release\net10.0\publish\win-x64\`

### Publish Profile Details

-   **Configuration:** Release
-   **Target Framework:** net10.0
-   **Runtime Identifier:** win-x64
-   **Single File:** Enabled
-   **ReadyToRun:** Enabled
-   **Self-Contained:** Enabled

```

```

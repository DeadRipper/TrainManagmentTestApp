# TrainManagmentTestApp

REST API for managing train components, built with **ASP.NET Core (.NET 9)**, **Entity Framework Core** and **SQL Server**.
It demonstrates a resilient data-access layer: DB calls go through a **Polly** retry policy that retries only transient failures.

## Features

- CRUD-style endpoints for train components (list, get by id, update, assign quantity)
- Validation rules for quantity assignment (positive integers only, only for components that allow it)
- Retry policy for DB access (Polly): up to 3 retries with linear backoff (300 / 600 / 900 ms) for timeouts, dropped connections, deadlock victims and Azure SQL transient errors. Constraint violations, concurrency conflicts and other errors are **not** retried
- Global error-handling middleware
- Swagger UI at the application root
- NUnit + Moq tests, including the retry behaviour

## Endpoints

| Method | Route | Description |
|---|---|---|
| GET | `/api/components` | List all components |
| GET | `/api/components/{id}` | Get one component |
| PUT | `/api/components/{id}/assignQuantity` | Set quantity (`{ "quantity": 5 }`), only if `canAssignQuantity` is `Yes` |
| PUT | `/api/components/updateComponent` | Update a component |

## Project structure

```
TrainComponentManagementAPI/   API project (controllers, handlers, services, EF Core context, migrations)
TrainTests/                    NUnit tests (controllers, DB retry, policy handler)
```

## Getting started

Prerequisites: [.NET 9 SDK](https://dotnet.microsoft.com/download), SQL Server (LocalDB or a container).

1. Set the connection string in `TrainComponentManagementAPI/appsettings.json` (`ConnectionStrings:DefaultConnection`) or via user secrets.
2. Apply migrations and run:

```bash
dotnet ef database update --project TrainComponentManagementAPI
dotnet run --project TrainComponentManagementAPI
```

3. Open the Swagger UI at the URL printed in the console.

## Tests

```bash
dotnet test
```

## Docker

A `Dockerfile` is included in `TrainComponentManagementAPI/`.

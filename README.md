# TaskTracker API

A .NET 8 Web API for managing tasks, built as part of a technical interview assignment.

---

## Getting Started

### Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8)

### Run the API

```bash
cd src/TaskTracker.API
dotnet run
```

The API starts on `http://localhost:5050`. Swagger UI is available at:

```
http://localhost:5050/swagger
```

The SQLite database (`tasks.db`) is created automatically on first run — no migration step needed.

> **HTTPS:** An HTTPS profile is also configured on port 5051. To use it, run `dotnet dev-certs https --trust` first. The default profile uses plain HTTP so reviewers don't need to trust a dev certificate just to try the API.

### Run the Tests

```bash
dotnet test
```

Run from the solution root. All 3 test assemblies are discovered automatically.

---

## Endpoints

| Method   | Route          | Description       | Success          | Errors                   |
|----------|----------------|-------------------|------------------|--------------------------|
| `POST`   | `/tasks`       | Create a task     | `201 Created`    | `400`, `422`             |
| `GET`    | `/tasks`       | List all tasks    | `200 OK`         | —                        |
| `GET`    | `/tasks/{id}`  | Get task by ID    | `200 OK`         | `404 Not Found`          |
| `PUT`    | `/tasks/{id}`  | Replace a task    | `200 OK`         | `400`, `404`, `422`      |
| `DELETE` | `/tasks/{id}`  | Delete a task     | `204 No Content` | `404 Not Found`          |

### Status Codes

- **400 Bad Request** — request is structurally invalid (missing required field, value too long, unrecognised enum value). Handled by FluentValidation before the controller action runs.
- **404 Not Found** — the task ID does not exist.
- **422 Unprocessable Entity** — request is well-formed but violates a domain business rule (e.g. marking a task `Done` when the title is empty). Returned by the global exception handler when `BusinessRuleException` is thrown.

### Example Payloads

**POST /tasks**
```json
{
  "title": "Write integration tests",
  "description": "Cover the happy path and edge cases",
  "status": "InProgress",
  "dueDate": "2025-12-31T00:00:00Z"
}
```

**PUT /tasks/1**
```json
{
  "title": "Write integration tests",
  "description": "Cover the happy path and edge cases",
  "status": "Done"
}
```

### TaskItem Fields

| Field         | Type        | Rules                                              |
|---------------|-------------|----------------------------------------------------|
| `id`          | `int`       | Auto-assigned, read-only                           |
| `title`       | `string`    | Required, max 100 characters                       |
| `description` | `string?`   | Optional, max 500 characters                       |
| `status`      | `string`    | `Todo` \| `InProgress` \| `Done` (default: `Todo`) |
| `dueDate`     | `DateTime?` | Optional, ISO 8601 UTC                             |

---

## Architecture

The solution is split into three projects that enforce a strict dependency direction:

```
TaskTracker/
├── src/
│   ├── TaskTracker.Core/            # No external dependencies
│   │   ├── Entities/
│   │   │   ├── TaskItem.cs          # Domain entity — owns business rules
│   │   │   └── TaskItemStatus.cs
│   │   ├── DTOs/                    # Request/response contracts
│   │   ├── Interfaces/
│   │   │   ├── ITaskRepository.cs   # Persistence abstraction (implemented in Infrastructure)
│   │   │   └── ITaskService.cs
│   │   └── Exceptions/              # Domain exceptions
│   │
│   ├── TaskTracker.Infrastructure/  # Depends on Core only
│   │   ├── Data/
│   │   │   └── AppDbContext.cs
│   │   ├── Repositories/
│   │   │   └── TaskRepository.cs    # EF Core implementation of ITaskRepository
│   │   └── Extensions/
│   │       └── InfrastructureServiceExtensions.cs
│   │
│   └── TaskTracker.API/             # Depends on Core + Infrastructure
│       ├── Controllers/
│       ├── Services/
│       │   └── TaskService.cs
│       ├── Middleware/
│       │   └── GlobalExceptionHandler.cs
│       ├── Validators/
│       └── Program.cs
│
└── tests/
    └── TaskTracker.Tests/
        ├── Domain/                  # Entity-level tests
        ├── Services/                # Service-level tests (Moq)
        └── Validators/              # FluentValidation tests
```

**Dependency rule:** Core has zero external NuGet dependencies. Infrastructure depends on Core. API depends on both. Nothing flows in the other direction.

---

## Design Decisions

### 1. Business rule lives on the entity

`TaskItem` exposes a `Create()` factory method and an `Update()` method instead of a public constructor with public setters. Both call a private `EnforceBusinessRules()` method that throws `BusinessRuleException` if a `Done` status is paired with an empty or whitespace title.

The consequence is that `TaskItem` **cannot be put into an invalid state from outside the class**, regardless of how many services or callers exist. The business rule is tested directly in `Domain/TaskItemTests.cs`, independent of the service or EF Core.

### 2. `ITaskRepository` is defined in Core

The persistence abstraction lives in the innermost project. `TaskService` depends on `ITaskRepository` — an interface — and never references EF Core, `AppDbContext`, or anything in the Infrastructure project. EF Core is a detail of Infrastructure, not a concern of the domain or application layers.

`Program.cs` calls `builder.Services.AddInfrastructure(config)` to register EF Core and the repository binding. The API project knows that method exists but does not know what is inside it.

### 3. Two distinct validation layers

**Input validation** (FluentValidation) guards the request boundary: is the title present? is it within 100 characters? is the status a known enum value? These are structural rules that return `400 Bad Request` automatically via `AddFluentValidationAutoValidation()` before the controller action is ever reached.

**Business rule enforcement** (`TaskItem.EnforceBusinessRules`) guards domain invariants: is this state transition semantically valid? This is a separate concern from whether the HTTP request was well-formed, which is why it returns `422 Unprocessable Entity` rather than `400`. A `422` tells the client "I understood your request, but it violates a rule" — a more precise signal than a generic bad-request.

### 4. Centralised exception handling

Controllers contain no `try/catch` blocks. `GlobalExceptionHandler` (registered via `AddExceptionHandler<T>`) catches all unhandled exceptions and maps them to RFC 7807 `ProblemDetails` responses:

| Exception               | Status |
|-------------------------|--------|
| `BusinessRuleException` | 422    |
| `NotFoundException`     | 404    |
| `UnauthorizedException` | 401    |
| Anything else           | 500 (detail suppressed) |

This means adding a new exception type and its HTTP mapping requires a one-line change in one file, not a hunt through controller try/catch blocks.

### 5. `CancellationToken` throughout

Every async method on `ITaskRepository`, `ITaskService`, and the controllers accepts a `CancellationToken`. Controllers receive it automatically via ASP.NET Core's binding (the framework injects `HttpContext.RequestAborted`). This ensures that if a client disconnects mid-request, the database query is cancelled rather than completing for no reason.

### 6. `EnsureCreated()` instead of migrations

`db.Database.EnsureCreated()` is called at startup. This is intentional for a self-contained demo: the schema is created from the model on first run with no migration step. In a production API you would use `db.Database.MigrateAsync()` backed by tracked EF Core migrations generated with `dotnet ef migrations add`.

### 7. Enum stored as string in SQLite

```csharp
entity.Property(e => e.Status).HasConversion<string>();
```

Storing `"Todo"` / `"InProgress"` / `"Done"` rather than `0` / `1` / `2` makes the raw SQLite rows readable without a code lookup. Renaming an enum member is also a non-breaking schema change when stored as a string; renaming an integer-backed value would silently corrupt existing rows.

### 8. `AsNoTracking()` on read queries

`GetAllAsync()` uses `.AsNoTracking()` because the returned entities are never modified in that call path. This avoids the overhead of EF Core's change tracker on read-only operations.

### 9. `TaskItemStatus` naming

`System.Threading.Tasks.TaskStatus` is a BCL type in the same implicit-usings scope. Naming the domain enum `TaskItemStatus` avoids an ambiguous-reference compile error and is more descriptive in context.

### 10. `PUT` semantics (full replacement)

`PUT /tasks/{id}` replaces the full resource. `PATCH` for partial updates is out of scope per the assignment requirements; the repository and service layer would support it without structural changes.

---

## Test Coverage

| Class | Layer | What it covers |
|-------|-------|----------------|
| `TaskItemTests` | Domain | `Create` and `Update` field mapping, title/description trimming, business rule enforcement with `[Theory]` across all invalid title inputs, valid state transitions |
| `TaskServiceTests` | Service (Moq) | Successful create and update paths; `GetAll`, `GetById`, `Delete`; business rule exceptions propagate and repository `AddAsync`/`UpdateAsync` are never called when the entity throws |
| `ValidatorTests` | Validators | Empty and whitespace titles (`[Theory]`); title length boundary (1, 50, 100 valid; 101, 200 invalid); all three valid status values; all three invalid status values; description max length; null description |

---

## What I Would Add Next

- **Pagination** on `GET /tasks` — returning all rows is fine for a demo but not for production.
- **Filtering and sorting** — by status, due date, or title.
- **Authentication** — JWT bearer tokens; the `UnauthorizedException` type and handler are already wired up.
- **Structured logging** — Serilog with request/response logging middleware.
- **Integration tests** — `WebApplicationFactory<Program>` + EF Core InMemory to test the full HTTP stack end-to-end.
- **Docker** — a `Dockerfile` and `docker-compose.yml` so the API runs with a single command anywhere.
- **EF Core migrations** — replace `EnsureCreated()` with `MigrateAsync()` and a proper migration history.

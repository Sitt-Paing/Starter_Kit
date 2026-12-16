# Starter_Kit Implementation Plan

> **Architecture Stack:** .NET 11 (`net11.0`) · Clean Architecture · Simple DDD · Fixed Generic Repository + Unit of Work (`ES_HR` style) · GlobalExceptionHandler · Response Wrapper Middleware · OpenAPI + Scalar Documentation  
> **Note:** Uses built-in .NET exceptions with `GlobalExceptionHandler` (no custom Domain Exception classes).

---

## Current Project Overview

| Layer | Existing Files | Status |
|---|---|---|
| **Domain** | `Common/BaseEntity.cs`, `Common/BaseAuditableEntity.cs`, `Common/PageResult.cs` | Phase 2 complete |
| **Application** | `Interfaces/Repository/IRepositoryBase.cs`, `Interfaces/Repository/IUnitOfWork.cs`, `Interfaces/ICurrentUserService.cs`, `DependencyInjection.cs` | Phase 1 & 2 complete |
| **Infrastructure** | `Persistence/Context/ApplicationDbContext.cs`, `Persistence/Interceptors/AuditableEntityInterceptor.cs`, `Persistence/Repositories/RepositoryBase.cs`, `Persistence/Repositories/UnitOfWork.cs`, `DependencyInjection.cs` | Phase 1 & 2 complete |
| **Api** | `Common/ApiResponse.cs`, `Common/HttpContextExtensions.cs`, `Middlewares/GlobalExceptionHandler.cs`, `Middlewares/ResponseWrapperMiddleware.cs`, `Services/CurrentUserService.cs`, `Program.cs` | Phase 2 & 3 complete |
| **Docs** | `Scalar.AspNetCore` mapped at `/docs/scalar`, XML docs enabled, `README.md`, `docs/IMPLEMENTATION_PLAN.md` | Phase 5 complete |

---

## Phase 1: Fixed Generic Repository & Unit of Work *(Completed)*

- [x] **1.1 Align `IRepositoryBase<T>` & `RepositoryBase<T>`**
  - `Starter_Kit.Application/Interfaces/Repository/IRepositoryBase.cs`
  - `Starter_Kit.Infrastructure/Persistence/Repositories/RepositoryBase.cs`
  - Removed `abstract` from `RepositoryBase<T>` so it works as a fixed generic repository without per-feature subclasses.
  - Standardized `disabledTracking` naming, `GetFirstAsync` nullable predicate, required `orderBy` on `GetLastAsync`, and `GetPagedAsync` returning `PageResult<T>`.
  - Fixed `GetDynamicAsync` connection lifecycle (`await using` + `try/finally`) and let errors bubble to `GlobalExceptionHandler`.
  - Updated `GetFromSqlInterpolatedAsync` to use `.FromSql(sql)` (EF Core 11).
- [x] **1.2 Create `IUnitOfWork`**
  - `Starter_Kit.Application/Interfaces/Repository/IUnitOfWork.cs`
  - Generic `Repository<T>()`, `SaveAsync(CancellationToken)`, `BeginTransactionAsync`, `CommitTransactionAsync`, `RollbackTransactionAsync`.
- [x] **1.3 Create `UnitOfWork`**
  - `Starter_Kit.Infrastructure/Persistence/Repositories/UnitOfWork.cs`
  - Caches `RepositoryBase<T>` instances per scope using `ConcurrentDictionary<Type, object>` on a shared `ApplicationDbContext`.

---

## Phase 2: Simple DDD, Auto-Audit Interceptor & DI Setup *(Completed)*

- [x] **2.1 Domain Base Classes (`Starter_Kit.Domain`)**
  - Kept existing `Common/BaseEntity.cs`, `Common/BaseAuditableEntity.cs` (`CreatedOn/By`, `UpdatedOn/By`, `DeletedOn/By`), and `Common/PageResult.cs` (`Items`, `TotalRecords`, `PageNumber`, `PageSize`).
- [x] **2.2 Current User Contract & Service**
  - Created `Starter_Kit.Application/Interfaces/ICurrentUserService.cs` (`UserId`, `UserName`).
  - Created `Starter_Kit.Api/Services/CurrentUserService.cs` using `IHttpContextAccessor`.
- [x] **2.3 Auditable Entity Interceptor & DbContext (`Starter_Kit.Infrastructure`)**
  - Created `Persistence/Interceptors/AuditableEntityInterceptor.cs` (`SaveChangesInterceptor` checking EF property metadata via `SetIfMissing`/`SetIfExists`/`ProtectIfExists` — handles `CreatedOn/By`, `UpdatedOn/By`, and `DeletedOn/By` soft-delete cleanly for both Code-First and DB-First `Scaffold-DbContext` entities).
  - Updated `Persistence/Context/ApplicationDbContext.cs` (`ApplyConfigurationsFromAssembly`).
- [x] **2.4 Layer Dependency Injection & Configuration**
  - Created `Starter_Kit.Application/DependencyInjection.cs` (`AddApplication()`).
  - Created `Starter_Kit.Infrastructure/DependencyInjection.cs` (`AddInfrastructure(IConfiguration)` registering `AuditableEntityInterceptor`, `ApplicationDbContext`, `IRepositoryBase<>`, `IUnitOfWork`).
  - Added `"ConnectionStrings": { "DefaultConnection": "..." }` in `Starter_Kit.Api/appsettings.json` and wired DI in `Starter_Kit.Api/Program.cs`.

---

## Phase 3: GlobalExceptionHandler & Response Interceptor Middleware (`Starter_Kit.Api`) *(Completed)*

- [x] **3.1 Finalize `Middlewares/GlobalExceptionHandler.cs`**
  - Mapped built-in exceptions (`KeyNotFoundException` -> 404, `ArgumentException` -> 400, `UnauthorizedAccessException` -> 401, `DbUpdateConcurrencyException` / `DbUpdateException` -> 409, `TimeoutException` -> 504, unhandled -> 500).
  - Unified `{ success, code, data, message }` response format via `Common/ApiResponse.cs` using `System.Text.Json` (camelCase).
  - Always returns short, user-friendly messages to clients while logging full technical details + `TraceId` to `ILogger`.
- [x] **3.2 Create `Middlewares/ResponseWrapperMiddleware.cs` & `Common/HttpContextExtensions.cs`**
  - Automatically wraps controller responses into `{ success, code, data, message }` so controllers never use `DefaultResponseModel`.
  - Dynamic `message` priority: optional `HttpContext.SetResponseMessage(...)` -> plain text / string / `ProblemDetails.title` -> HTTP status code default message.
  - Skips `/openapi`, `/docs`, `/scalar`, `/swagger`, `204 NoContent`, `304 NotModified`, and binary/file/HTML responses.
- [x] **3.3 Wire Pipeline Order in `Program.cs`**
  1. `app.UseMiddleware<GlobalExceptionHandler>();` *(outer-most)*
  2. `if (app.Environment.IsDevelopment()) { app.MapOpenApi(); app.MapScalarApiReference("/docs/scalar"); }`
  3. `app.UseHttpsRedirection();`
  4. `app.UseMiddleware<ResponseWrapperMiddleware>();`
  5. `app.UseAuthorization();`
  6. `app.MapControllers();`

---

## Phase 4: Sample Feature (Reference Template)

- [ ] **4.1 Domain Entity (`Starter_Kit.Domain/Entities/`)**
  - Example entity inheriting `BaseAuditableEntity<Guid>` using Simple DDD (`private set;` properties + domain behavior methods).
- [ ] **4.2 EF Core Configuration (`Starter_Kit.Infrastructure/Persistence/Configurations/`)**
  - `IEntityTypeConfiguration<T>` fluent configuration + `DbSet<T>` in `ApplicationDbContext`.
- [ ] **4.3 Application Service (`Starter_Kit.Application/`)**
  - Feature DTOs, service interface, and service implementation using `IUnitOfWork.Repository<T>()` and `SaveAsync()`.
- [ ] **4.4 API Controller (`Starter_Kit.Api/Controllers/`)**
  - Controller endpoints returning raw DTOs / `PageResult<T>` directly (auto-wrapped by `ResponseWrapperMiddleware`).
- [ ] **4.5 Verify End-to-End**
  - Run `dotnet build`, apply EF migration / test database, and verify endpoints in Scalar UI (`/docs/scalar`).

---

## Phase 5: Documentation *(Completed)*

- [x] **5.1 XML Documentation Comments**
  - Enabled `<GenerateDocumentationFile>true</GenerateDocumentationFile>` (with `NoWarn` `1591`) in `Starter_Kit.Api/Starter_Kit.Api.csproj` so XML summaries appear in OpenAPI / Scalar UI.
- [ ] **5.2 OpenAPI Response Transformer *(Optional)***
  - Can be added later via `IOpenApiOperationTransformer` if wrapped `{ success, code, data, message }` schema documentation is needed in Scalar UI.
- [x] **5.3 Root `README.md`**
  - Created `README.md` with architecture overview, folder structure, Code-First & DB-First (`Scaffold-DbContext`) workflows, feature guide, response format, and exception mapping table.

# Starter_Kit Implementation Plan

> **Architecture Stack:** .NET 11 (`net11.0`) · Clean Architecture · Simple DDD · Fixed Generic Repository + Unit of Work (`ES_HR` style) · GlobalExceptionHandler · Response Wrapper Middleware · OpenAPI + Scalar Documentation  
> **Note:** Uses built-in .NET exceptions with `GlobalExceptionHandler` (no custom Domain Exception classes).

---

## Current Project Overview

| Layer | Existing Files | Status |
|---|---|---|
| **Domain** | `Common/BaseEntity.cs`, `Common/BaseAuditableEntity.cs`, `Common/PageResult.cs` | Core base classes created (Phase 2 enhancements pending) |
| **Application** | `Interfaces/Repository/Base/IRepositoryBase.cs`, `Interfaces/Repository/Base/IUnitOfWork.cs` | Phase 1 complete |
| **Infrastructure** | `Persistence/Context/ApplicationDbContext.cs`, `Persistence/Repositories/Base/RepositoryBase.cs`, `Persistence/Repositories/Base/UnitOfWork.cs` | Phase 1 complete (Interceptor & DI pending) |
| **Api** | `Middlewares/GlobalExceptionHandler.cs`, `Program.cs` (`MapOpenApi` + `Scalar`) | Exception middleware created (Wrapper & wiring pending) |
| **Docs** | `Scalar.AspNetCore` mapped at `/docs/scalar` | XML docs & `README.md` pending |

---

## Phase 1: Fixed Generic Repository & Unit of Work *(Completed)*

- [x] **1.1 Align `IRepositoryBase<T>` & `RepositoryBase<T>`**
  - `Starter_Kit.Application/Interfaces/Repository/Base/IRepositoryBase.cs`
  - `Starter_Kit.Infrastructure/Persistence/Repositories/Base/RepositoryBase.cs`
  - Removed `abstract` from `RepositoryBase<T>` so it works as a fixed generic repository without per-feature subclasses.
  - Standardized `disabledTracking` naming, `GetFirstAsync` nullable predicate, required `orderBy` on `GetLastAsync`, and `GetPagedAsync` returning `PageResult<T>`.
  - Fixed `GetDynamicAsync` connection lifecycle (`await using` + `try/finally`) and let errors bubble to `GlobalExceptionHandler`.
  - Updated `GetFromSqlInterpolatedAsync` to use `.FromSql(sql)` (EF Core 11).
- [x] **1.2 Create `IUnitOfWork`**
  - `Starter_Kit.Application/Interfaces/Repository/Base/IUnitOfWork.cs`
  - Generic `Repository<T>()`, `SaveAsync(CancellationToken)`, `BeginTransactionAsync`, `CommitTransactionAsync`, `RollbackTransactionAsync`.
- [x] **1.3 Create `UnitOfWork`**
  - `Starter_Kit.Infrastructure/Persistence/Repositories/Base/UnitOfWork.cs`
  - Caches `RepositoryBase<T>` instances per scope using `ConcurrentDictionary<Type, object>` on a shared `ApplicationDbContext`.

---

## Phase 2: Simple DDD, Auto-Audit Interceptor & DI Setup

- [ ] **2.1 Minimal Domain Enhancements (`Starter_Kit.Domain`)**
  - Create `Common/IAuditableEntity.cs` (non-generic interface for EF Core `ChangeTracker` inspection).
  - Update `Common/BaseAuditableEntity.cs` to implement `IAuditableEntity` and add `public bool IsDeleted { get; set; }`.
  - Update `Common/PageResult.cs` with computed properties: `TotalPages`, `HasPreviousPage`, `HasNextPage`.
  - *(Optional)* Create `Common/ValueObject.cs` for immutable value objects.
- [ ] **2.2 Current User Contract & Service**
  - Create `Starter_Kit.Application/Interfaces/ICurrentUserService.cs` (`UserId`, `UserName`).
  - Create `Starter_Kit.Api/Services/CurrentUserService.cs` using `IHttpContextAccessor`.
- [ ] **2.3 Auditable Entity Interceptor & DbContext (`Starter_Kit.Infrastructure`)**
  - Create `Persistence/Interceptors/AuditableEntityInterceptor.cs` (`SaveChangesInterceptor` to auto-populate `CreatedOn/By`, `UpdatedOn/By`, and handle soft-delete `DeletedOn/By` + `IsDeleted`).
  - Update `Persistence/Context/ApplicationDbContext.cs` to auto-apply `IEntityTypeConfiguration<>` from assembly and apply global soft-delete query filter (`!e.IsDeleted`) on `IAuditableEntity`.
- [ ] **2.4 Layer Dependency Injection & Configuration**
  - Create `Starter_Kit.Application/DependencyInjection.cs` (`AddApplication()`).
  - Create `Starter_Kit.Infrastructure/DependencyInjection.cs` (`AddInfrastructure(IConfiguration)` registering `ApplicationDbContext`, `AuditableEntityInterceptor`, `IRepositoryBase<>`, `IUnitOfWork`).
  - Add `"ConnectionStrings": { "DefaultConnection": "..." }` in `Starter_Kit.Api/appsettings.json`.

---

## Phase 3: GlobalExceptionHandler & Response Interceptor Middleware (`Starter_Kit.Api`)

- [ ] **3.1 Finalize `Middlewares/GlobalExceptionHandler.cs`**
  - Keep standard built-in exception mapping (e.g., `KeyNotFoundException` -> 404, `ArgumentException` / `InvalidOperationException` -> 400, `UnauthorizedAccessException` -> 401, unhandled -> 500).
  - Ensure JSON response format matches `ResponseWrapperMiddleware` (`{ success, code, data, message }`).
  - Hide sensitive exception details in Production while showing details in Development.
- [ ] **3.2 Create `Middlewares/ResponseWrapperMiddleware.cs`**
  - Intercept controller JSON responses and automatically wrap raw DTOs into `{ success = true, code = statusCode, data = ..., message = "Success" }` so controllers never use `DefaultResponseModel`.
  - Skip paths/conditions: `/openapi`, `/docs/scalar`, non-JSON content types (files/streams), `204 NoContent`, and error responses (`StatusCode >= 400`).
- [ ] **3.3 Wire Pipeline Order in `Program.cs`**
  1. `app.UseMiddleware<GlobalExceptionHandler>();` *(must be above `ResponseWrapperMiddleware`)*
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

## Phase 5: Documentation

- [ ] **5.1 XML Documentation Comments**
  - Enable `<GenerateDocumentationFile>true</GenerateDocumentationFile>` in `Starter_Kit.Api.csproj` (and `Application` if needed) so XML summaries appear in OpenAPI / Scalar UI.
- [ ] **5.2 OpenAPI Response Transformer *(Optional)***
  - Add an `IOpenApiOperationTransformer` so Scalar UI documents the wrapped `{ success, code, data, message }` response schema rather than only the raw DTO.
- [ ] **5.3 Root `README.md`**
  - Architecture overview & dependency rules
  - Folder structure guide
  - Local setup, EF Core migration commands, and Scalar docs URL (`/docs/scalar`)
  - Step-by-step guide for adding a new feature

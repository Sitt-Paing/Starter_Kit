# Clean Architecture + Simple DDD + Fixed Generic Repository Pattern (`Starter_Kit`)

> **Target Framework:** `.NET 11` (`net11.0`) · **Database:** SQL Server (EF Core 11) · **Auth:** ASP.NET Core Identity (`IdentityUser`) + JWT (Access + Refresh Token + Revoke) · **Docs:** OpenAPI + Scalar UI

ဒီစာရွက်စာတမ်းသည် `Starter_Kit` တစ်ခုလုံး၏ **Architecture မှစ၍ Layer တစ်ခုချင်းစီ၏ Code Design၊ Middleware Pipeline၊ Authentication နှင့် NuGet Packages များအထိ** အပြည့်အစုံ မှတ်တမ်းတင်ထားသော Technical Reference ဖြစ်ပါသည်။

---

## ၁။ Clean Architecture & Dependency Rules

Project ကို **4 Layers** ဖြင့် ခွဲထားပြီး Dependency များကို အပြင်မှ အတွင်းဘက် (`Domain`) သို့သာ ညွှန်ထားပါသည်:

```text
┌──────────────────────────────────────────────────────────┐
│ Starter_Kit.Api            (Presentation / Entry Point)  │
│   └─ References: Application, Infrastructure             │
├──────────────────────────────────────────────────────────┤
│ Starter_Kit.Infrastructure (EF Core, Identity, JWT, Repo)│
│   └─ References: Application                             │
├──────────────────────────────────────────────────────────┤
│ Starter_Kit.Application    (Services, Interfaces, DTOs)  │
│   └─ References: Domain                                  │
├──────────────────────────────────────────────────────────┤
│ Starter_Kit.Domain         (Pure C# Entities & Models)   │
│   └─ References: None (0 Project / 0 NuGet dependencies) │
└──────────────────────────────────────────────────────────┘
```

| Layer | တာဝန် (Responsibility) |
|---|---|
| **`Starter_Kit.Domain`** | Core Entities (`Category`, `RefreshToken`), Base classes (`BaseEntity`, `BaseAuditableEntity`), `PageResult<T>` — Framework dependency လုံးဝမရှိပါ။ |
| **`Starter_Kit.Application`** | Repository / UnitOfWork / Auth / CurrentUser interfaces, Auth DTOs, Business Services (`CategoryService`), Auto-DI (`AddApplication()`). |
| **`Starter_Kit.Infrastructure`** | `StarterKitDbContext` (`IdentityDbContext<IdentityUser>`), `ApplicationDbContext` (initial reference), `RepositoryBase<T>`, `UnitOfWork`, `AuditableEntityInterceptor`, `JwtTokenService`, `AuthService`, `AddInfrastructure()`. |
| **`Starter_Kit.Api`** | Controllers (`AuthController`, `CategoriesController`), Middlewares (`GlobalExceptionHandler`, `ResponseWrapperMiddleware`), `CurrentUserService`, OpenAPI/Scalar setup (`ServiceCollectionExtension`), CORS, `Program.cs`. |

---

## ၂။ Project & Folder Structure

```text
Starter_Kit/
├── Starter_Kit.slnx
├── README.md
├── .gitignore
├── docs/
│   ├── clean architecture + ddd + repo pattern.md
│   └── IMPLEMENTATION_PLAN.md
│
├── Starter_Kit.Domain/
│   ├── Common/
│   │   ├── BaseEntity.cs                       # [JsonPropertyOrder(-1)] Id (Optional for Code-First)
│   │   ├── BaseAuditableEntity.cs              # Created/Updated/Deleted On & By (Optional for Code-First)
│   │   └── PageResult.cs                       # Items, TotalRecords, PageNumber, PageSize
│   └── Entities/
│       ├── Category.cs                         # Sample Master Entity
│       └── RefreshToken.cs                     # Refresh Token Entity (SHA-256 TokenHash)
│
├── Starter_Kit.Application/
│   ├── DependencyInjection.cs                  # AddApplication() — TryAddScoped auto-scan (*Service)
│   ├── DTOs/Auth/
│   │   └── AuthDtos.cs                         # RegisterRequest, LoginRequest, Refresh/Revoke, AuthResponse
│   ├── Interfaces/
│   │   ├── IAuthService.cs
│   │   ├── ICurrentUserService.cs
│   │   ├── IJwtTokenService.cs
│   │   └── Repository/
│   │       ├── IRepositoryBase.cs
│   │       └── IUnitOfWork.cs
│   └── Services/
│       └── CategoryService.cs                  # Sample CRUD Service (auto-registered)
│
├── Starter_Kit.Infrastructure/
│   ├── DependencyInjection.cs                  # AddInfrastructure() — DbContext, Interceptor, Identity, JWT, Repo, UoW
│   ├── Auth/
│   │   ├── JwtSettings.cs
│   │   └── JwtTokenService.cs                  # HmacSha256 Access Token + 64-byte Refresh Token + SHA-256 Hash
│   ├── Identity/
│   │   └── AuthService.cs                      # Register, Login, Refresh (Rotation + Reuse Detection), Revoke, RevokeAll
│   └── Persistence/
│       ├── Configurations/
│       │   └── RefreshTokenConfiguration.cs    # Fluent API (Unique Index on TokenHash, Index on UserId)
│       ├── Context/
│       │   ├── ApplicationDbContext.cs         # Initial state reference template
│       │   └── StarterKitDbContext.cs          # Active IdentityDbContext<IdentityUser> (RefreshTokens, Categories)
│       ├── Interceptors/
│       │   └── AuditableEntityInterceptor.cs   # Auto-audit & Soft-Delete (Code-First & Scaffold compatible)
│       ├── Migrations/                         # EF Core migrations
│       └── Repositories/
│           ├── RepositoryBase.cs               # Fixed Generic Repository (concrete class)
│           └── UnitOfWork.cs                   # ConcurrentDictionary repo cache + SaveAsync + Transactions
│
└── Starter_Kit.Api/
    ├── Program.cs                              # Composition root & HTTP middleware pipeline
    ├── appsettings.json                        # ConnectionStrings, JwtSettings, Cors, Logging
    ├── Common/
    │   ├── ApiResponse.cs                      # { success, code, message, data }
    │   └── Extensions/
    │       └── ServiceCollectionExtension.cs   # AddOpenApiDoc() with Bearer JWT SecurityScheme
    ├── Controllers/
    │   ├── AuthController.cs                   # /api/auth/*
    │   └── CategoriesController.cs             # /api/categories/* (Sample CRUD)
    ├── Middlewares/
    │   ├── GlobalExceptionHandler.cs           # Outer-most exception catcher & TraceId logger
    │   └── ResponseWrapperMiddleware.cs        # Auto-wraps raw controller responses into ApiResponse
    └── Services/
        └── CurrentUserService.cs               # Reads UserId & UserName from IHttpContextAccessor
```

---

## ၃။ Simple DDD & Domain Layer (`Starter_Kit.Domain`)

AggregateRoot နှင့် Domain Events ရှုပ်ထွေးမှုများ မထည့်ဘဲ **Simple DDD** ပုံစံဖြင့် Code-First ရော DB-First (`Scaffold-DbContext`) ပါ ၂ မျိုးလုံး အဆင်ပြေအောင် တည်ဆောက်ထားပါသည်။

- **`BaseEntity<TId>`:** `[JsonPropertyOrder(-1)] public TId Id { get; set; } = default!;` — JSON response တွင် `id` ကို အပေါ်ဆုံး၌ ပေါ်စေရန် order `-1` ပေးထားသည်။
- **`BaseAuditableEntity<TId> : BaseEntity<TId>`:** `CreatedOn`, `CreatedBy`, `UpdatedOn`, `UpdatedBy`, `DeletedOn`, `DeletedBy` ပါဝင်သည်။
  - **Code-First:** Entity များက inherit ယူသုံးနိုင်သည်။
  - **DB-First (`Scaffold-DbContext`):** Scaffold entity များက inherit မယူလည်း Repo နှင့် Interceptor အားလုံး ပုံမှန်အလုပ်လုပ်သည် (မလိုလျှင် `BaseEntity.cs` နှင့် `BaseAuditableEntity.cs` ကို ဖျက်ပစ်နိုင်သည်)။
- **`PageResult<T>`:** `Items`, `TotalRecords`, `PageNumber`, `PageSize` ပါသော Pagination model။
- **`RefreshToken`:** `Id`, `UserId`, `TokenHash`, `ExpiresAt`, `CreatedAt`, `RevokedAt`, `ReplacedByTokenHash` နှင့် computed properties (`IsExpired`, `IsRevoked`, `IsActive`)။

---

## ４။ Fixed Generic Repository Pattern & Unit of Work

Feature အသစ်တိုင်းအတွက် Repository class အသစ်များ လိုက်မရေးရစေရန် **Fixed Generic Repository (`RepositoryBase<T>`)** နှင့် **`UnitOfWork`** ကို အသေတည်ဆောက်ထားပါသည်။

### `IRepositoryBase<T>` & `RepositoryBase<T>` (`where T : class`)
- **Query / Read (`AsNoTracking` default):**
  - `FindAll`, `FindByConditions(predicate)`
  - `Get()`, `GetAsync()`, `GetAsync(predicate)`, `GetAsync(predicate, orderBy, includeString, disabledTracking)`
  - `GetAsync(predicate, orderBy, includes, disabledTracking)`
  - `GetPaginationAsync(orderBy, includes, skip, take, disabledTracking)` *(2 overloads)*
  - `GetPagedAsync(pageNumber, pageSize, predicate, orderBy, includes, disabledTracking)` → `PageResult<T>` *(auto-clamps `pageNumber < 1` -> `1`, `pageSize < 1` -> `20`)*
  - `GetByIdAsync(key)` / `GetByIdAsync(params keys)`
  - `GetFirstAsync(predicate)` / `GetFirstAsync(predicate, orderBy, disabledTracking)`
  - `GetLastAsync(orderBy, predicate, disabledTracking)` *(orderBy required to prevent EF runtime error)*
  - `GetFromSqlAsync`, `GetFromSqlInterpolatedAsync` (`.FromSql`), `GetFromSqlRawAsync`, `GetDynamicAsync` (`await using` + `try/finally` connection-safe)
- **Check:** `AnyAsync(predicate)`, `CountAsync()`, `CountAsync(predicate)`
- **Write:** `Attach`, `Create`, `CreateRange`, `Update`, `UpdateRange`, `UpdateBulk` (`ExecuteUpdateAsync`), `Delete`, `DeleteRange`

### `IUnitOfWork` & `UnitOfWork`
- **`Repository<T>()`:** `ConcurrentDictionary<Type, object>` ဖြင့် Request scope တစ်ခုအတွင်း `RepositoryBase<T>` instance ကို cache လုပ်ထားပြီး တူညီသော `StarterKitDbContext` ကို မျှသုံးသည်။
- **`SaveAsync(CancellationToken)`:** `SaveChangesAsync()` ကို ခေါ်ပြီး `AuditableEntityInterceptor` ကို auto trigger လုပ်သည်။
- **Transactions:** `BeginTransactionAsync()`, `CommitTransactionAsync()` (error ဖြစ်လျှင် auto rollback), `RollbackTransactionAsync()`.

---

## ၅။ Persistence & Auto-Audit Interceptor (`Starter_Kit.Infrastructure`)

### `StarterKitDbContext`
- `IdentityDbContext<IdentityUser>` ကို inherit ယူထားသောကြောင့် `AspNetUsers`, `AspNetRoles`, `AspNetUserRoles`, `AspNetUserClaims`, `AspNetRoleClaims`, `AspNetUserLogins`, `AspNetUserTokens` 7 tables ပါဝင်သည်။
- `modelBuilder.ApplyConfigurationsFromAssembly(...)` ဖြင့် `Persistence/Configurations/` အောက်ရှိ `IEntityTypeConfiguration<T>` များကို auto apply လုပ်သည်။

### `AuditableEntityInterceptor` (`SaveChangesInterceptor`)
`unitOfWork.SaveAsync()` ခေါ်တိုင်း DB သို့ SQL မပို့ခင် EF `ChangeTracker.Entries()` ၏ property metadata ကို စစ်၍ အလိုအလျောက် ဖြည့်ပေးသည် (**Code-First ရော Scaffolded/Legacy tables များအတွက်ပါ crash မဖြစ်ဘဲ အလုပ်လုပ်သည်**):

| EntityState | စစ်ဆေးမည့် Column Names | လုပ်ဆောင်ချက် |
|---|---|---|
| **`Added`** | `CreatedOn`/`CreatedAt`/`CreatedDate`, `CreatedBy`/`CreateBy` | `SetIfMissing` — မပါသေးလျှင် `DateTime.UtcNow` နှင့် `ICurrentUserService.UserName` (သို့ `"System"`) ဖြည့် |
| **`Modified`** | `CreatedOn*`, `CreatedBy*` / `UpdatedOn`/`UpdateOn`/`UpdatedAt`/`ModifiedOn`, `UpdatedBy`/`UpdateBy`/`ModifiedBy` | `Created*` ကို `IsModified = false` ဖြင့် ကာကွယ်ပြီး `Updated*` ကို auto ဖြည့် |
| **`Deleted`** | `DeletedOn`/`DeletedAt`, `DeletedBy` | `DeletedOn`/`DeletedAt` ရှိလျှင် `EntityState.Modified` ပြောင်း၍ **Soft Delete** လုပ် (မရှိလျှင် **Hard Delete**) |

> **Query Rule:** Active records များအတွက် `!x.DeletedOn.HasValue` ဖြင့် filter ထုတ်ပါ။

---

## ၆။ Application Layer & Auto Dependency Injection

### Auto-Registration (`Starter_Kit.Application/DependencyInjection.cs`)
```csharp
public static IServiceCollection AddApplication(this IServiceCollection services)
{
    // Singleton / Transient လိုအပ်ပါက ဒီနေရာတွင် manual override ရေးပါ:
    // services.AddSingleton<SomeCacheService>();

    IEnumerable<Type> serviceTypes = typeof(DependencyInjection).Assembly
        .GetTypes()
        .Where(t => t.IsClass && !t.IsAbstract && t.Name.EndsWith("Service"));

    foreach (Type serviceType in serviceTypes)
    {
        services.TryAddScoped(serviceType);
    }

    return services;
}
```
- `Starter_Kit.Application` ထဲတွင် `*Service` ဖြင့် ဆုံးသော class အသစ်ရေးတိုင်း `Scoped` အဖြစ် auto register ဖြစ်သည်။
- `TryAddScoped` သုံးထားသောကြောင့် `Singleton` / `Transient` manual override များကို overwrite မလုပ်ပါ။

---

## ၇။ Authentication & Security (Identity + JWT + CORS)

### ASP.NET Core Identity + JWT Setup (`Starter_Kit.Infrastructure/DependencyInjection.cs`)
- Web API တွင် Cookie `302` redirect မဖြစ်စေရန် `AddIdentityCore<IdentityUser>()` + `.AddRoles<IdentityRole>()` + `.AddEntityFrameworkStores<StarterKitDbContext>()` + `.AddDefaultTokenProviders()` ကို သုံးထားသည်။
- `JwtBearerDefaults.AuthenticationScheme` တွင် `ValidateIssuer`, `ValidateAudience`, `ValidateLifetime`, `ValidateIssuerSigningKey`, `ClockSkew = TimeSpan.Zero` ဖွင့်ထားသည်။
- Startup တွင် `JwtSettings:SecretKey` (32+ chars) မရှိပါက fail-fast `InvalidOperationException` ပြသည်။

### Token Design & Security (`JwtTokenService` + `AuthService`)
- **Access Token:** `HmacSha256` JWT (default `30` minutes), Claims: `ClaimTypes.NameIdentifier`, `ClaimTypes.Name`, `Jti`, `ClaimTypes.Role` → `CurrentUserService` မှတစ်ဆင့် `AuditableEntityInterceptor` နှင့် auto ချိတ်ဆက်သည်။
- **Refresh Token:** 64-byte `RandomNumberGenerator` token (default `7` days), DB (`RefreshTokens`) တွင် **SHA-256 Hash** အနေဖြင့်သာ သိမ်းသည်။
- **Token Rotation & Reuse Detection:** `/api/auth/refresh` ခေါ်တိုင်း token အဟောင်းကို revoke ပြီး အသစ်ထုတ်ပေးသည်။ Revoke ဖြစ်ပြီးသား token ကို ပြန်သုံးလာပါက အဲဒီ user ၏ session အားလုံးကို auto revoke လုပ်သည်။

### Auth Endpoints (`/api/auth`)
| Method & Route | Auth | Description |
|---|---|---|
| `POST /api/auth/register` | Public | User အသစ်ဖွင့်ပြီး Access + Refresh Token ထုတ်ပေး |
| `POST /api/auth/login` | Public | Username/Email + Password ဖြင့် Login |
| `POST /api/auth/refresh` | Public | Refresh Token Rotation |
| `POST /api/auth/revoke` | `[Authorize]` | လက်ရှိ device session revoke (Logout) |
| `POST /api/auth/revoke-all` | `[Authorize]` | `UpdateBulk` ဖြင့် user ၏ active sessions အားလုံး revoke |
| `GET /api/auth/me` | `[Authorize]` | Authenticated user's `UserId`, `UserName` |

### CORS (`Program.cs` & `appsettings.json`)
- `Cors:AllowedOrigins` မှ origins များကို ဖတ်၍ `DefaultCors` policy (`AllowAnyHeader`, `AllowAnyMethod`, `AllowCredentials`) ဖြင့် `UseCors("DefaultCors")` ချိတ်ထားသည်။

---

## ၈။ Middleware Pipeline, Unified Response & Exception Handling

### HTTP Pipeline Order (`Starter_Kit.Api/Program.cs`)
```text
1. app.UseMiddleware<GlobalExceptionHandler>()      ← အပေါ်ဆုံး (Error အားလုံး ဖမ်းမည်)
2. app.MapOpenApi() + app.MapScalarApiReference("/docs/scalar")  (Development only)
3. app.UseHttpsRedirection()
4. app.UseCors("DefaultCors")
5. app.UseMiddleware<ResponseWrapperMiddleware>()   ← Controller JSON/Text responses ကို wrap မည်
6. app.UseAuthentication()                          ← JWT Validation
7. app.UseAuthorization()                           ← [Authorize] / Roles
8. app.MapControllers()
```

### Unified `ApiResponse` Format
Success ရော Error ပါ အားလုံး တူညီသော JSON format တစ်ခုတည်း ထွက်သည် (Controller များတွင် `DefaultResponseModel` လုံးဝ မသုံးရ):
```json
{
  "success": true,
  "code": 200,
  "message": "Success.",
  "data": {}
}
```
- **Unicode Support:** `Program.cs` နှင့် `ResponseWrapperMiddleware.cs` တွင် `JavaScriptEncoder.UnsafeRelaxedJsonEscaping` သုံးထား၍ မြန်မာစာ Unicode များ `\uXXXX` မဖြစ်ဘဲ အမှန်အတိုင်း ထွက်သည်။
- **`ResponseWrapperMiddleware` Skip Rules:** `/openapi`, `/docs`, `/scalar`, `/swagger`, `204 NoContent`, `304 NotModified`, နှင့် binary/file/image/HTML responses များကို wrap မလုပ်ဘဲ skip သည်။
- **`GlobalExceptionHandler` Mapping:**
  - `KeyNotFoundException` → `404`
  - `ArgumentException` → `400`
  - `UnauthorizedAccessException` → `401`
  - `DbUpdateConcurrencyException` / `DbUpdateException` → `409`
  - `TimeoutException` → `504`
  - All other unhandled exceptions → `500` (`"An unexpected error occurred. Please try again later."`) — Full error + stack trace + `TraceId` ကို `ILogger` ထဲတွင်သာ မှတ်သည်။

---

## ၉။ OpenAPI & Scalar API Documentation

- **`ServiceCollectionExtension.AddOpenApiDoc()`:** OpenAPI 3.0 document (`v1`) တွင် **HTTP Bearer (`JWT`) Security Scheme** ထည့်ပေးထားသောကြောင့် Scalar UI (`/docs/scalar`) မှ `[Authorize]` endpoints များကို တိုက်ရိုက် test လုပ်နိုင်သည်။
- **XML Comments:** `Starter_Kit.Api.csproj` တွင် `<GenerateDocumentationFile>true</GenerateDocumentationFile>` (နှင့် `<NoWarn>$(NoWarn);1591</NoWarn>`) ဖွင့်ထား၍ Controller method များ၏ `/// <summary>` comments များ Scalar UI တွင် auto ပေါ်သည်။

---

## ၁၀။ NuGet Packages (All Projects — 0 Vulnerabilities)

| Project | Package | Version | Purpose |
|---|---|---|---|
| **`Starter_Kit.Domain`** | *(None)* | — | Pure C# Domain Layer (0 dependencies) |
| **`Starter_Kit.Application`** | `Microsoft.EntityFrameworkCore` | `11.0.1` | `UpdateSettersBuilder<T>` in `IRepositoryBase<T>` |
| **`Starter_Kit.Infrastructure`** | `Microsoft.AspNetCore.Authentication.JwtBearer` | `11.0.1` | JWT Bearer Authentication & Token generation |
| | `Microsoft.AspNetCore.Identity.EntityFrameworkCore` | `11.0.1` | `IdentityDbContext`, `UserManager`, `RoleManager` |
| | `Microsoft.Bcl.Cryptography` | `11.0.1` | Pinned patched version (fixes transitive `10.0.2` NU1903 vulnerability) |
| | `Microsoft.EntityFrameworkCore` | `11.0.1` | EF Core ORM |
| | `Microsoft.EntityFrameworkCore.SqlServer` | `11.0.1` | SQL Server DB Provider |
| | `Microsoft.EntityFrameworkCore.Design` | `11.0.1` | EF Core design-time tooling (`PrivateAssets="all"`) |
| | `Microsoft.EntityFrameworkCore.Tools` | `11.0.1` | Package Manager Console EF commands (`PrivateAssets="all"`) |
| **`Starter_Kit.Api`** | `Microsoft.AspNetCore.OpenApi` | `11.0.1` | Built-in .NET OpenAPI document generation |
| | `Scalar.AspNetCore` | `3.5.0` | Interactive Scalar API Docs UI (`/docs/scalar`) |
| | `Microsoft.EntityFrameworkCore` | `11.0.1` | `DbUpdateException` / `DbUpdateConcurrencyException` handling |
| | `Microsoft.EntityFrameworkCore.Design` | `11.0.1` | Required in startup project for `dotnet ef` CLI |

---

## ၁၁။ Essential CLI Commands

```powershell
# 1. User Secrets (Development)
dotnet user-secrets init --project Starter_Kit.Api
dotnet user-secrets set "JwtSettings:SecretKey" "YourSuperStrongRandomSecretKeyAtLeast32CharactersLong!" --project Starter_Kit.Api
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=.;Database=your_dbname;User Id=your_username;Password=your_password;MultipleActiveResultSets=true;TrustServerCertificate=True;" --project Starter_Kit.Api

# 2. Build & Vulnerability Check
dotnet build Starter_Kit.slnx
dotnet list Starter_Kit.slnx package --vulnerable --include-transitive

# 3. EF Core Migrations (Code-First)
dotnet ef migrations add InitialCreate --context StarterKitDbContext --project Starter_Kit.Infrastructure --startup-project Starter_Kit.Api --output-dir Persistence/Migrations
dotnet ef database update --context StarterKitDbContext --project Starter_Kit.Infrastructure --startup-project Starter_Kit.Api

# 4. EF Core Scaffold (DB-First)
dotnet ef dbcontext scaffold "Name=ConnectionStrings:DefaultConnection" Microsoft.EntityFrameworkCore.SqlServer `
  --project Starter_Kit.Infrastructure `
  --startup-project Starter_Kit.Api `
  --output-dir ../Starter_Kit.Domain/Entities `
  --namespace Starter_Kit.Domain.Entities `
  --context StarterKitDbContext `
  --context-dir Persistence/Context `
  --context-namespace Starter_Kit.Infrastructure.Persistence.Context `
  --no-onconfiguring `
  --force

# 5. Run API (Scalar UI opens at /docs/scalar)
dotnet run --project Starter_Kit.Api
```

# Starter_Kit — Developer Documentation (.NET 11 Clean Architecture)

ဒီ project သည် **.NET 11 (`net11.0`)** ဖြင့် တည်ဆောက်ထားသော Reusable API Starter Kit ဖြစ်ပါသည်။  
Clone ယူပြီး project အသစ်တစ်ခု စတင်ရေးသားမည့် developer များအတွက် အောက်ပါ **အဆင့် ၁ မှ ၁၀** အထိ ခေါင်းစဉ်တစ်ခုချင်းစီကို **နှိပ်၍ (Click to expand)** အသေးစိတ် ဖတ်ရှုနိုင်ပါသည်။

---

<details>
<summary><strong>၁။ Clean Architecture &amp; Project Structure (အခြေခံ ဖွဲ့စည်းပုံ)</strong></summary>

<br/>

Project ကို **Clean Architecture 4 Layers** ဖြင့် ခွဲထားပြီး Dependency Rule ကို အတွင်းဘက်သို့သာ ညွှန်ထားပါသည်:

```text
Starter_Kit.Api            ──▶ Application, Infrastructure  (Controllers, Middlewares, Program.cs)
Starter_Kit.Infrastructure ──▶ Application                  (EF Core, DbContext, Repo, UnitOfWork, Auth, Interceptors)
Starter_Kit.Application    ──▶ Domain                       (Interfaces, DTOs, Services, DI)
Starter_Kit.Domain         ──▶ (Dependency မရှိ — Pure C#) (Entities, Common Models)
```

### Folder Structure
```text
Starter_Kit/
├── docs/
│   └── IMPLEMENTATION_PLAN.md
├── Starter_Kit.Domain/
│   ├── Common/
│   │   ├── BaseEntity.cs                 # Optional base class (Code-First, Id order -1)
│   │   ├── BaseAuditableEntity.cs        # Optional audit base class (Code-First)
│   │   └── PageResult.cs                 # Pagination result model
│   └── Entities/
│       ├── Category.cs                   # Sample master entity
│       └── RefreshToken.cs               # Refresh token entity (SHA-256 hash)
├── Starter_Kit.Application/
│   ├── DTOs/Auth/AuthDtos.cs
│   ├── Interfaces/
│   │   ├── IAuthService.cs
│   │   ├── ICurrentUserService.cs
│   │   ├── IJwtTokenService.cs
│   │   └── Repository/
│   │       ├── IRepositoryBase.cs
│   │       └── IUnitOfWork.cs
│   ├── Services/
│   │   └── CategoryService.cs            # Sample CRUD service (auto-registered)
│   └── DependencyInjection.cs            # AddApplication() (*Service auto-DI)
├── Starter_Kit.Infrastructure/
│   ├── Auth/
│   │   ├── JwtSettings.cs
│   │   └── JwtTokenService.cs
│   ├── Identity/
│   │   └── AuthService.cs
│   ├── Persistence/
│   │   ├── Configurations/RefreshTokenConfiguration.cs
│   │   ├── Context/StarterKitDbContext.cs
│   │   ├── Interceptors/AuditableEntityInterceptor.cs
│   │   └── Repositories/
│   │       ├── RepositoryBase.cs
│   │       └── UnitOfWork.cs
│   └── DependencyInjection.cs            # AddInfrastructure(configuration)
└── Starter_Kit.Api/
    ├── Common/
    │   ├── ApiResponse.cs
    │   └── Extensions/
    │       └── ServiceCollectionExtension.cs
    ├── Controllers/
    │   ├── AuthController.cs
    │   └── CategoriesController.cs       # Sample master CRUD controller
    ├── Middlewares/
    │   ├── GlobalExceptionHandler.cs
    │   └── ResponseWrapperMiddleware.cs
    ├── Services/
    │   └── CurrentUserService.cs
    ├── appsettings.json
    └── Program.cs
```

### Request တစ်ခု ဖြတ်သန်းသွားပုံ (Pipeline Order)
```text
Client Request
  ──▶ GlobalExceptionHandler       (Error အားလုံး ဖမ်းပေးမယ် — အပေါ်ဆုံး)
  ──▶ OpenAPI / Scalar             (/docs/scalar, /openapi/v1.json)
  ──▶ UseHttpsRedirection
  ──▶ UseCors("DefaultCors")
  ──▶ ResponseWrapperMiddleware    (Controller response တွေကို auto-wrap လုပ်ပေးမယ်)
  ──▶ UseAuthentication            (JWT Token စစ်မယ်)
  ──▶ UseAuthorization             ([Authorize] / Role စစ်မယ်)
  ──▶ Controller ──▶ Service ──▶ UnitOfWork / RepositoryBase ──▶ DbContext ──▶ AuditableEntityInterceptor ──▶ SQL Server
```

</details>

---

<details>
<summary><strong>၂။ Project Clone ပြီး စတင် Setup &amp; Run နည်း (Quick Start)</strong></summary>

<br/>

### Step 1: Database Connection String ပြင်ပါ
`Starter_Kit.Api/appsettings.json` ထဲရှိ `DefaultConnection` ကို မိမိ SQL Server database (Username &amp; Password) အတိုင်း ပြင်ပါ:
```json
"ConnectionStrings": {
  "DefaultConnection": "Server=.;Database=your_dbname;User Id=your_username;Password=your_password;MultipleActiveResultSets=true;TrustServerCertificate=True;"
}
```
*(Windows Auth သုံးမည်ဆိုပါက `User Id=...;Password=...;` အစား `Trusted_Connection=True;` ပြောင်းသုံးနိုင်ပြီး၊ တကယ့် password ကို Git ထဲ မပါစေရန် `dotnet user-secrets set "ConnectionStrings:DefaultConnection" "..." --project Starter_Kit.Api` ဖြင့်လည်း သိမ်းနိုင်ပါသည်။)*

### Step 2: JWT SecretKey ကို `dotnet user-secrets` ဖြင့် ထည့်ပါ *(မဖြစ်မနေ)*
`appsettings.json` ထဲတွင် `SecretKey` ကို Git ထဲ မပါစေရန် အလွတ် `""` ထားထားပါသည်။ Development တွင် `user-secrets` ဖြင့် အနည်းဆုံး **32 characters** ရှိသော key ထည့်ပေးရပါမည်:
```powershell
dotnet user-secrets init --project Starter_Kit.Api
dotnet user-secrets set "JwtSettings:SecretKey" "YourSuperStrongRandomSecretKeyAtLeast32CharactersLong!" --project Starter_Kit.Api
```
> **Production တွင်:** Environment Variable `JwtSettings__SecretKey` (underscore ၂ ခု) ဖြင့် ပေးပါ။ Key မထည့်ထားပါက Startup တွင် error ပြ၍ ရပ်ပေးပါမည်။

### Step 3: Build &amp; Run
```powershell
dotnet build Starter_Kit.slnx
dotnet run --project Starter_Kit.Api
```
- **Scalar API Docs:** `https://localhost:<port>/docs/scalar`
- **OpenAPI JSON:** `https://localhost:<port>/openapi/v1.json`

</details>

---

<details>
<summary><strong>၃။ Simple DDD &amp; Database Workflow (Code-First vs DB-First Scaffold)</strong></summary>

<br/>

ဒီ Starter Kit သည် **Simple DDD** (AggregateRoot / Domain Events ရှုပ်ထွေးမှု မပါဘဲ Entity ထဲတွင် business logic methods ထည့်ရေးသောပုံစံ) ဖြစ်ပြီး **Code-First** ရော **DB-First (`Scaffold-DbContext`)** ပါ ၂ မျိုးလုံး အသုံးပြုနိုင်ပါသည်။

### Option A: Code-First (EF Core Migrations)
- `BaseEntity<TId>` (Audit မလိုသော table) သို့မဟုတ် `BaseAuditableEntity<TId>` (`CreatedOn/By`, `UpdatedOn/By`, `DeletedOn/By` ပါသော table) ကို inherit ယူ၍ Entity ရေးပါ။
- Migration run ရန် (`Starter_Kit.Api` တွင် `Microsoft.EntityFrameworkCore.Design` ရှိရန်လိုသည်):
```powershell
dotnet ef migrations add InitialCreate --context StarterKitDbContext --project Starter_Kit.Infrastructure --startup-project Starter_Kit.Api --output-dir Persistence/Migrations
dotnet ef database update --context StarterKitDbContext --project Starter_Kit.Infrastructure --startup-project Starter_Kit.Api
```

### Option B: DB-First (`Scaffold-DbContext`)
- SQL Database အရင်ဆောက်ပြီး scaffold ဆွဲမည်ဆိုပါက `BaseEntity.cs` နှင့် `BaseAuditableEntity.cs` ကို သုံးစရာမလိုပါ (မလိုလျှင် ဖျက်ပစ်နိုင်သည် — မည်သည့် layer ကိုမျှ မထိခိုက်ပါ)။
```powershell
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
```
> **Tip:** `--force` ဖြင့် ပြန် scaffold လုပ်လျှင် generated file များ overwrite ဖြစ်မည်ဖြစ်၍ custom DDD methods များကို သီးခြား `partial class` ဖိုင်များ (`Starter_Kit.Domain/Entities/Partials/`) ထဲတွင် ခွဲရေးပါ။

</details>

---

<details>
<summary><strong>၄။ Fixed Generic Repository Pattern &amp; Unit of Work</strong></summary>

<br/>

Feature အသစ်တစ်ခု ထည့်တိုင်း `IProductRepository`, `ProductRepository` များ ထပ်မရေးရစေရန် **Fixed Generic Repository (`IRepositoryBase<T>`)** နှင့် **`IUnitOfWork`** ကို အသေတည်ဆောက်ထားပါသည်။

- **`IRepositoryBase<T> where T : class`:** Entity မှန်သမျှ (Code-First ရော Scaffolded ရော) အားလုံးအတွက် အသုံးပြုနိုင်ပါသည်။
- **`IUnitOfWork.Repository<T>()`:** Request တစ်ခုအတွင်း `ConcurrentDictionary` ဖြင့် repo instance ကို cache လုပ်ထားပြီး တူညီသော `StarterKitDbContext` ကို မျှသုံးပေးပါသည်။

### အဓိက Methods များ
| Category | Methods |
|---|---|
| **Query / Read** | `FindAll`, `FindByConditions(...)`, `GetAsync(...)` overloads, `GetByIdAsync(...)`, `GetFirstAsync(...)`, `GetLastAsync(...)`, `GetPaginationAsync(...)`, `GetPagedAsync(...)` (`PageResult<T>`), `GetFromSqlAsync(...)`, `GetDynamicAsync(...)` |
| **Check** | `AnyAsync(...)`, `CountAsync(...)` |
| **Write** | `Create`, `CreateRange`, `Update`, `UpdateRange`, `UpdateBulk`, `Delete`, `DeleteRange`, `Attach` |
| **Unit of Work** | `SaveAsync()`, `BeginTransactionAsync()`, `CommitTransactionAsync()`, `RollbackTransactionAsync()` |

### အသုံးပြုပုံ ဥပမာ
```csharp
public class ProductService(IUnitOfWork unitOfWork)
{
    public async Task<PageResult<Product>> GetPagedAsync(int page, int size)
    {
        return await unitOfWork.Repository<Product>().GetPagedAsync(
            pageNumber: page,
            pageSize: size,
            predicate: x => !x.DeletedOn.HasValue,
            orderBy: q => q.OrderByDescending(x => x.CreatedOn));
    }

    public async Task<Product> CreateAsync(string name)
    {
        var product = new Product { Name = name };
        unitOfWork.Repository<Product>().Create(product);
        await unitOfWork.SaveAsync();
        return product;
    }
}
```
*(မှတ်ချက်: Read query များတွင် default `disabledTracking = true` (`AsNoTracking`) ဖြစ်ပြီး၊ ပြင်ဆင်/ဖျက်ဆီးရန် ဖတ်မည်ဆိုပါက `GetByIdAsync` သို့မဟုတ် `disabledTracking: false` ကို သုံးပါ။)*

</details>

---

<details>
<summary><strong>၅။ Auto-Audit &amp; Soft-Delete (<code>AuditableEntityInterceptor</code>)</strong></summary>

<br/>

`Starter_Kit.Infrastructure/Persistence/Interceptors/AuditableEntityInterceptor.cs` သည် `SaveChanges` / `SaveChangesAsync` (`unitOfWork.SaveAsync()`) ခေါ်တိုင်း **အလိုအလျောက်** အလုပ်လုပ်ပေးပါသည်။ Service/Controller ထဲမှ တိုက်ရိုက် ခေါ်စရာမလိုပါ။

### အလုပ်လုပ်ပုံ
1. **`EntityState.Added` (Insert):**
   - `CreatedOn` / `CreatedAt` / `CreatedDate` နှင့် `CreatedBy` / `CreateBy` ရှိပါက `DateTime.UtcNow` နှင့် Current User (`ICurrentUserService`) ကို auto ဖြည့်ပေးသည်။ (ကိုယ်တိုင် ကြိုထည့်ထားပြီးသားဆိုလျှင် overwrite မလုပ်ပါ။)
2. **`EntityState.Modified` (Update):**
   - မူလ `CreatedOn` / `CreatedBy` မပျက်စေရန် `IsModified = false` ဖြင့် ကာကွယ်ပေးပြီး `UpdatedOn` / `UpdateOn` / `UpdatedAt` / `ModifiedOn` နှင့် `UpdatedBy` / `UpdateBy` / `ModifiedBy` ကို auto ဖြည့်ပေးသည်။
3. **`EntityState.Deleted` (Delete):**
   - Entity တွင် `DeletedOn` / `DeletedAt` column **ရှိပါက** Hard Delete မလုပ်ဘဲ `EntityState.Modified` ပြောင်း၍ `DeletedOn` နှင့် `DeletedBy` ကို ဖြည့်ပေးသည် (**Soft Delete**)။
   - `DeletedOn` column **မရှိသော table** ဆိုပါက ပုံမှန်အတိုင်း **Hard Delete** လုပ်ပေးသည်။
4. **Audit column တစ်ခုမှ မပါသော table:** EF metadata တွင် ရှာမတွေ့ပါက error မတက်ဘဲ auto skip သွားသည်။

### Soft-Delete Query သတိပြုရန်
- Global Query Filter မထည့်ထားသောကြောင့် Active records များဖတ်သည့်အခါ **`x => !x.DeletedOn.HasValue`** ကို ထည့်စစ်ပါ။
- `UpdateBulk` (`ExecuteUpdateAsync`) သည် `SaveChanges` ကို မဖြတ်သောကြောင့် `UpdateBulk` သုံးလျှင် `UpdatedOn` ကို expression ထဲတွင် ကိုယ်တိုင်ထည့်ပေးပါ။

</details>

---

<details>
<summary><strong>၆။ Response Interceptor Middleware (<code>ResponseWrapperMiddleware</code>)</strong></summary>

<br/>

Controller action တိုင်းတွင် `DefaultResponseModel` လိုက်မပတ်ဘဲ **Raw DTO ကိုသာ တိုက်ရိုက် return ပြန်** နိုင်စေရန် `Starter_Kit.Api/Middlewares/ResponseWrapperMiddleware.cs` ကို ထည့်ထားပါသည်။

### Standard Response Format (JSON)
```json
{
  "success": true,
  "code": 200,
  "message": "Success.",
  "data": { ... }
}
```

### Controller ရေးနည်း နှင့် Client ရရှိမည့် ရလဒ်
| Controller Return | HTTP | `message` | `data` |
|---|---|---|---|
| `return Ok(data);` | `200` | `"Success."` | `data` |
| `return CreatedAtAction(..., data);` | `201` | `"Created successfully."` | `data` |
| `return Ok("Token revoked successfully.");` | `200` | `"Token revoked successfully."` | `null` |
| `return BadRequest("Email already exists.");` | `400` | `"Email already exists."` | `null` |
| DTO `[Required]` validation fail | `400` | `"One or more validation errors occurred."` | `{ "Field": [...] }` |
| `return NotFound();` / `Unauthorized()` | `404` / `401` | `"Not found."` / `"Unauthorized."` | `null` |
| `return NoContent();` / `return File(...);` | `204` / `200` | *(Wrap မလုပ် — မူလအတိုင်း ထွက်)* | — |

### Auto-Skip ပြုလုပ်သော Paths &amp; Responses
- `/openapi`, `/docs`, `/scalar`, `/swagger`
- `204 NoContent`, `304 NotModified`
- Binary / File Download / Image / HTML responses

</details>

---

<details>
<summary><strong>၇။ Global Exception Handling (<code>GlobalExceptionHandler</code>)</strong></summary>

<br/>

`Starter_Kit.Api/Middlewares/GlobalExceptionHandler.cs` သည် Pipeline ၏ **အပေါ်ဆုံး** တွင် ရှိနေပြီး unhandled exception အားလုံးကို ဖမ်း၍ လူနားလည်လွယ်သော short message ဖြင့် `{ success: false, code, data: null, message }` ပြန်ပေးပါသည်။

- **Technical error အရှည်ကြီးများ / SQL errors / Stack trace** များကို Client ဆီ လုံးဝ မပြဘဲ Server `ILogger` ထဲတွင် `TraceId` နှင့်တကွ log မှတ်ပေးပါသည်။
- `ResponseWrapperMiddleware` ၏ အပေါ်တွင် ရှိနေသောကြောင့် error response ကို double-wrap လုံးဝ မဖြစ်ပါ။

### Exception-to-HTTP Status Mapping
| Exception | HTTP Status | Client ရမည့် `message` |
|---|---|---|
| `KeyNotFoundException` | `404` | `ex.Message` (သို့ `"The requested resource was not found."`) |
| `ArgumentException` | `400` | `ex.Message` (သို့ `"Invalid request."`) |
| `UnauthorizedAccessException` | `401` | `ex.Message` (သို့ `"You are not authorized to access this resource."`) |
| `DbUpdateConcurrencyException` | `409` | `"The record was modified by another user. Please refresh and try again."` |
| `DbUpdateException` | `409` | `"Unable to save changes due to a data conflict."` |
| `TimeoutException` | `504` | `"The request timed out. Please try again."` |
| အခြား Unknown / SQL / System Errors | `500` | `"An unexpected error occurred. Please try again later."` |

</details>

---

<details>
<summary><strong>၈။ Authentication — ASP.NET Core Identity &amp; JWT (Access + Refresh Token + Revoke)</strong></summary>

<br/>

`IdentityDbContext<IdentityUser>` (`AspNetUsers`, `AspNetRoles`, ...) + **JWT Access Token (30m)** + **Refresh Token (7d, SHA-256 Hash in `RefreshTokens` table)** ကို ထည့်သွင်းထားပါသည်။

### Login / Refresh Response Data Format
```json
{
  "access_token": "eyJhbGciOi...",
  "refresh_token": "...",
  "expiration": 30,
  "user": {
    "id": "...",
    "userName": "devadmin",
    "email": "devadmin@gmail.com",
    "phoneNumber": null,
    "user_role": ""
  }
}
```

### Security Features
- **Token Rotation:** `/api/auth/refresh` ခေါ်တိုင်း Refresh Token အဟောင်းကို revoke (`RevokedAt`, `ReplacedByTokenHash`) လုပ်ပြီး token အသစ်ထုတ်ပေးသည်။
- **Reuse Detection:** Revoke ဖြစ်ပြီးသား Refresh Token ကို ပြန်သုံးလာပါက အဲဒီ user ၏ active session အားလုံးကို အလိုအလျောက် revoke လုပ်ပစ်သည်။
- **Audit Integration:** JWT ထဲတွင် `ClaimTypes.NameIdentifier` နှင့် `ClaimTypes.Name` ပါဝင်သောကြောင့် `CurrentUserService` မှတစ်ဆင့် `AuditableEntityInterceptor` တွင် `CreatedBy`/`UpdatedBy`/`DeletedBy` အလိုအလျောက် ဝင်သွားသည်။

### Built-in Endpoints (`/api/auth`)
| Method &amp; Route | Auth | Description |
|---|---|---|
| `POST /api/auth/register` | Public | User အသစ်ဖွင့်ပြီး Access + Refresh Token ထုတ်ပေး |
| `POST /api/auth/login` | Public | Username သို့ Email + Password ဖြင့် Login ဝင်ပြီး Token ထုတ်ပေး |
| `POST /api/auth/refresh` | Public | Refresh Token ဖြင့် Token အတွဲအသစ် ပြန်ထုတ် (Rotation) |
| `POST /api/auth/revoke` | `[Authorize]` | လက်ရှိ device ၏ Refresh Token ကို revoke လုပ် (Logout) |
| `POST /api/auth/revoke-all` | `[Authorize]` | User ၏ device အားလုံးမှ session များကို `UpdateBulk` ဖြင့် revoke လုပ် |
| `GET /api/auth/me` | `[Authorize]` | လက်ရှိ Login ဝင်ထားသော User ၏ `UserId`, `UserName` ပြန်ပေး |

</details>

---

<details>
<summary><strong>၉။ API Documentation (OpenAPI &amp; Scalar UI)</strong></summary>

<br/>

- `Program.cs` တွင် `AddOpenApiDoc()` (Bearer JWT Auth scheme ပါဝင်)၊ `app.MapOpenApi()` နှင့် `app.MapScalarApiReference("/docs/scalar")` တို့ကို ချိတ်ထားပါသည်။
- `Starter_Kit.Api.csproj` တွင် `<GenerateDocumentationFile>true</GenerateDocumentationFile>` ဖွင့်ထားသောကြောင့် Controller action များအပေါ်တွင် XML comments (`/// <summary>...</summary>`) ရေးလိုက်ရုံဖြင့် Scalar UI (`/docs/scalar`) တွင် description များ အလိုအလျောက် ပေါ်လာပါမည်။

```csharp
/// <summary>Get paginated list of active products.</summary>
[HttpGet]
public async Task<IActionResult> GetAll([FromQuery] int page = 1, [FromQuery] int size = 10) { ... }
```

</details>

---

<details>
<summary><strong>၁၀။ Feature အသစ်တစ်ခု ထည့်နည်း (Step-by-Step Guide)</strong></summary>

<br/>

ဥပမာ — `Product` feature အသစ်တစ်ခု ထည့်မည်ဆိုပါက အဆင့် ၄ ဆင့်သာ လုပ်ရန်လိုပါသည် (**Repository class အသစ်၊ Service Interface အသစ်၊ Manual DI register လုပ်စရာမလိုပါ**):

1. **Entity (`Starter_Kit.Domain/Entities/Product.cs`):**
   ```csharp
   public class Product : BaseAuditableEntity<int>
   {
       public string Name { get; set; } = string.Empty;
       public decimal Price { get; set; }
   }
   ```
2. **DbContext &amp; Config (`Starter_Kit.Infrastructure/Persistence/`):**
   - `StarterKitDbContext` ထဲတွင် `public DbSet<Product> Products => Set<Product>();` ထည့်ပါ။
   - လိုအပ်ပါက `Configurations/ProductConfiguration.cs` (`IEntityTypeConfiguration<Product>`) ရေးပါ (auto-apply ဖြစ်သည်)။
3. **Service (`Starter_Kit.Application/Services/ProductService.cs`):**
   - Class အမည်ကို `Service` ဖြင့် ဆုံးအောင်ပေးပါ — `AddApplication()` က `TryAddScoped` ဖြင့် **အလိုအလျောက် register** လုပ်ပေးသည်။ (`Singleton`/`Transient` လိုအပ်မှသာ `Starter_Kit.Application/DependencyInjection.cs` အပေါ်ပိုင်းတွင် override ၁ ကြောင်း ရေးပါ။)
   ```csharp
   public class ProductService(IUnitOfWork unitOfWork)
   {
       public Task<PageResult<Product>> GetPagedAsync(int pageNumber, int pageSize)
           => unitOfWork.Repository<Product>().GetPagedAsync(
               pageNumber, pageSize,
               x => !x.DeletedOn.HasValue,
               q => q.OrderByDescending(x => x.CreatedOn));
   }
   ```
4. **Controller (`Starter_Kit.Api/Controllers/ProductsController.cs`):**
   - `DefaultResponseModel` မသုံးဘဲ raw data သာ return ပြန်ပါ (`ResponseWrapperMiddleware` က auto wrap ပေးသည်):
   ```csharp
   [ApiController]
   [Route("api/[controller]")]
   [Authorize]
   public class ProductsController(ProductService productService) : ControllerBase
   {
       [HttpGet]
       public async Task<IActionResult> GetAll([FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 10)
           => Ok(await productService.GetPagedAsync(pageNumber, pageSize));
   }
   ```

</details>

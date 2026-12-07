# Employee Management System (EMS) – Complete Technical & Functional Documentation

**Solution Root:** `C:\Users\HP\OneDrive\Desktop\EmployeeManagement` (`EmployeeManagement.sln`)  
**Backend Stack:** .NET 8 Web API, Entity Framework Core 8.0.13, SQL Server  
**Frontend Stack:** Angular 21 (`@angular/core` ^21.2.0), TypeScript ~5.9.2, RxJS ~7.8.0  

> **Scope & Verification Note:** Every class name, interface, route, DTO, table column, constraint, and UI workflow in this document is verified directly from the repository source files. Where build or migration tooling could not execute in the authoring shell environment, that status is explicitly noted without fabricated results.

---

## Table of Contents

1. [Project Overview](#1-project-overview)
2. [Solution and Project Structure](#2-solution-and-project-structure)
3. [Application Architecture and Request Flow](#3-application-architecture-and-request-flow)
4. [Database Design](#4-database-design)
5. [Authentication and Authorization](#5-authentication-and-authorization)
6. [Roles and Permissions](#6-roles-and-permissions)
7. [Employee Management Module](#7-employee-management-module)
8. [Department and Designation Modules](#8-department-and-designation-modules)
9. [Dashboard Module](#9-dashboard-module)
10. [Leave Management Module](#10-leave-management-module)
11. [Attendance Management Module](#11-attendance-management-module)
12. [API Reference](#12-api-reference)
13. [Angular Frontend](#13-angular-frontend)
14. [Validation and Error Handling](#14-validation-and-error-handling)
15. [Security](#15-security)
16. [Configuration and Running the Application](#16-configuration-and-running-the-application)
17. [Complete Manual Testing Guide](#17-complete-manual-testing-guide)
18. [Known Limitations and Future Enhancements](#18-known-limitations-and-future-enhancements)
19. [Project Completion Summary](#19-project-completion-summary)

---

## 1. Project Overview

### What is the Employee Management System?
The Employee Management System (EMS) is a role-based workforce administration web application built with an **ASP.NET Core (.NET 8) REST API** backend, **SQL Server** persistence via **Entity Framework Core 8**, and an **Angular 21** single-page frontend.

### Project Objectives
- Centralize employee master records, organizational hierarchy (`ManagerId`), departments, and designations.
- Enforce strict role-based access control (RBAC) across four system roles: `Admin`, `HR`, `Manager`, and `Employee`.
- Provide role-tailored operational dashboards.
- Automate employee leave lifecycle workflows (application, overlap prevention, manager/admin approval or rejection, and cancellation).
- Provide daily attendance check-in/check-out tracking using `Asia/Kolkata` local attendance dates, UTC timestamp storage, and server-side working-hour classification (`Present` vs `HalfDay`).

### Technologies Used & Verified Versions

| Layer | Technology | Version / Configuration |
| --- | --- | --- |
| Backend Runtime | .NET SDK / ASP.NET Core | `net8.0` |
| ORM & Database | Entity Framework Core + SQL Server | `8.0.13` (`Microsoft.EntityFrameworkCore`, `.SqlServer`, `.Design`, `.Tools`) |
| Auth & Identity | JWT Bearer + ASP.NET Identity Core | `Microsoft.AspNetCore.Authentication.JwtBearer` `8.0.13`, `Microsoft.Extensions.Identity.Core` `8.0.13`, `System.IdentityModel.Tokens.Jwt` `7.1.2` |
| API Documentation | Swashbuckle Swagger | `Swashbuckle.AspNetCore` `6.6.2` |
| Frontend Framework | Angular CLI & Core | `@angular/core` `^21.2.0`, `@angular/cli` `^21.2.31`, `@angular/build` `^21.2.31` |
| Frontend Language | TypeScript & RxJS | `typescript` `~5.9.2`, `rxjs` `~7.8.0` |
| Test Runner (UI scaffold) | Vitest & JSDOM | `vitest` `^4.0.8`, `jsdom` `^28.0.0` |

### Main Implemented Features
- JWT authentication with SHA-256 hashed rotating refresh tokens and token replay revocation.
- Role-based authorization (`Admin`, `HR`, `Manager`, `Employee`) enforced on Angular routes/sidebar, API controllers, and service methods.
- Employee directory CRUD with soft delete, circular manager-hierarchy protection, search, filtering, sorting, and server-side pagination.
- Department and Designation master CRUD with code/name uniqueness and soft deactivation.
- Role-specific dashboards for Admin/HR, Manager, and Employee.
- Full Leave Management module (`My Leaves`, `Team Leaves`, `All Leaves`, overlap validation, `Serializable` transactions, `RowVersion` optimistic concurrency).
- Full Attendance Management code implementation (`My Attendance`, `Team Attendance`, `All Attendance`, check-in/check-out, `Asia/Kolkata` local date, 240-minute threshold, summary metrics).

### High-Level Architecture Diagram

```mermaid
flowchart LR
    Browser["Angular 21 SPA (EmployeeManagement.UI)"] -->|"HTTPS / JSON + Bearer JWT"| Pipeline["ASP.NET Core Middleware Pipeline"]
    Pipeline -->|"AuthN / AuthZ / RateLimit"| Controllers["API Controllers (EmployeeManagement.API)"]
    Controllers -->|"DTOs -> Entities / Service Calls"| Services["Business Services (EmployeeManagement.BusinessLogic)"]
    Services -->|"Domain Rules & Transactions"| Repos["Repositories (BusinessLogic/Repositories)"]
    Repos -->|"LINQ / EF Core 8"| DbCtx["AppDbContext (EmployeeManagement.DataAccess)"]
    DbCtx -->|"SQL Server Provider"| SQL[("SQL Server Database")]
    Models["Shared Entities, Enums & DTOs (EmployeeManagement.Models)"] -.-> Controllers
    Models -.-> Services
    Models -.-> DbCtx
```

---

## 2. Solution and Project Structure

`EmployeeManagement.sln` contains four .NET projects plus the Angular UI workspace:

| Project / Folder | Responsibility | Project References |
| --- | --- | --- |
| `EmployeeManagement.API` | Host startup (`Program.cs`), DI composition, JWT/CORS/RateLimiter setup, `GlobalExceptionMiddleware`, `SecurityHeadersMiddleware`, `AttendancesController` / `LeavesController` / etc., `MappingExtensions`, `ClaimsPrincipalExtensions`, development seeding. | `BusinessLogic`, `DataAccess`, `Models` |
| `EmployeeManagement.BusinessLogic` | Business services (`Services/Contracts`, `Services/Implementations`), repository contracts & implementations (`Repositories/Contracts`, `Repositories/Implementations`), domain `AppException` hierarchy, `JwtSettings` options, `SqlExceptionHelper`, `LookupQueryHelper`. | `DataAccess`, `Models` |
| `EmployeeManagement.DataAccess` | `AppDbContext` (audit timestamps, `DbSet`s), Fluent API `IEntityTypeConfiguration<T>` classes under `Configurations/`, EF Core `Migrations/`. | `Models` |
| `EmployeeManagement.Models` | Domain entities (`Entities/`), enums (`Enums/`), and request/response/query DTOs (`DTOs/`). | None |
| `EmployeeManagement.UI` | Standalone Angular 21 frontend (`src/app/core`, `src/app/features`, `src/app/layout`, `src/app/shared`, `src/environments`). | Consumes `EmployeeManagement.API` over HTTP |

### Solution Folder Structure

```text
EmployeeManagement/
├── EmployeeManagement.sln
├── EMS_Complete_Documentation.md
├── EmployeeManagement.Models/
│   ├── Entities/          (Attendance, Department, Designation, Employee, LeaveRequest, RefreshToken, Role, User, UserRole)
│   ├── Enums/             (AttendanceStatus, EmployeeStatus, LeaveStatus, LeaveType)
│   └── DTOs/
│       ├── Attendance/    (AttendanceQueryParametersDto, AttendanceResponseDto, AttendanceSummaryDto, CheckInRequestDto, CheckOutRequestDto)
│       ├── Auth/          (LoginRequestDto, LoginResponseDto, AuthenticatedUserDto, RefreshTokenRequestDto, LogoutRequestDto)
│       ├── Common/        (PagedResult<T>, LookupQueryParametersBase)
│       ├── Dashboard/     (DashboardSummaryDto, DepartmentEmployeeCountDto, DesignationEmployeeCountDto, EmployeeDashboardDto, ManagerDashboardDto, RecentEmployeeDto, TeamMemberDto)
│       ├── Departments/   (CreateDepartmentRequestDto, UpdateDepartmentRequestDto, DepartmentQueryParametersDto, DepartmentResponseDto)
│       ├── Designations/  (CreateDesignationRequestDto, UpdateDesignationRequestDto, DesignationQueryParametersDto, DesignationResponseDto)
│       ├── Employees/     (EmployeeRequestBase, CreateEmployeeRequestDto, UpdateEmployeeRequestDto, EmployeeQueryParametersDto, EmployeeResponseDto)
│       └── Leaves/        (ApplyLeaveRequestDto, LeaveQueryParametersDto, LeaveRequestResponseDto, LeaveSummaryDto, ReviewLeaveRequestDto)
├── EmployeeManagement.DataAccess/
│   ├── AppDbContext.cs
│   ├── Configurations/    (AttendanceConfiguration, DepartmentConfiguration, DesignationConfiguration, EmployeeConfiguration, LeaveRequestConfiguration, RefreshTokenConfiguration, RoleConfiguration, UserConfiguration, UserRoleConfiguration)
│   └── Migrations/        (AppDbContextModelSnapshot.cs + prior EF migrations)
├── EmployeeManagement.BusinessLogic/
│   ├── Exceptions/        (AppException, BadRequestException, ConflictException, ForbiddenException, NotFoundException, UnauthorizedException)
│   ├── Helpers/           (LookupQueryHelper, SqlExceptionHelper)
│   ├── Options/           (JwtSettings)
│   ├── Repositories/
│   │   ├── Contracts/     (IGenericRepository<T>, IAttendanceRepository, IDashboardRepository, IDepartmentRepository, IDesignationRepository, IEmployeeRepository, ILeaveRequestRepository, IRefreshTokenRepository, IUserRepository)
│   │   └── Implementations/
│   └── Services/
│       ├── Contracts/     (IAttendanceService, IAuthService, IDashboardService, IDepartmentService, IDesignationService, IEmployeeService, IJwtTokenService, ILeaveService, IPasswordService, IRefreshTokenService)
│       └── Implementations/
├── EmployeeManagement.API/
│   ├── Program.cs
│   ├── appsettings.json / appsettings.Development.json / Properties/launchSettings.json
│   ├── Controllers/       (AttendancesController, AuthController, DashboardController, DepartmentsController, DesignationsController, EmployeesController, LeavesController)
│   ├── Extensions/        (ClaimsPrincipalExtensions)
│   ├── Mappings/          (MappingExtensions)
│   ├── Middleware/        (GlobalExceptionMiddleware, SecurityHeadersMiddleware)
│   └── Seeding/           (DevelopmentEmployeeAccountSeeder)
└── EmployeeManagement.UI/
    └── src/
        ├── styles.css
        ├── environments/  (environment.ts, environment.development.ts)
        └── app/
            ├── app.ts / app.config.ts / app.routes.ts / app.spec.ts
            ├── core/      (guards/, interceptors/, models/, services/, utils/)
            ├── layout/app-layout/
            ├── shared/components/confirm-dialog/
            └── features/  (auth/, attendance/, dashboard/, departments/, designations/, employees/, leaves/, settings/)
```

---

## 3. Application Architecture and Request Flow

### Communication & Layering
1. **Angular Frontend (`HttpClient` + `jwtInterceptor`):**
   - Feature components call `@Injectable({ providedIn: 'root' })` API services (`AuthService`, `EmployeeService`, `DepartmentService`, `DesignationService`, `DashboardService`, `LeaveService`, `AttendanceService`).
   - `jwtInterceptor` injects `Authorization: Bearer <accessToken>` on outgoing requests to `${environment.apiBaseUrl}` (except `/auth/login`, `/auth/refresh`, `/auth/logout`) and handles `401` responses via transparent single-flight token refresh.
2. **ASP.NET Core Pipeline (`Program.cs`):**
   - Production `UseHsts()`, `UseHttpsRedirection()`, `SecurityHeadersMiddleware`, `GlobalExceptionMiddleware`, Development Swagger + `DevelopmentEmployeeAccountSeeder`, `UseCors("AngularClient")`, `UseRateLimiter()`, `UseAuthentication()`, `UseAuthorization()`, `MapControllers()`.
   - JSON enum serialization uses `JsonStringEnumConverter` (`System.Text.Json`), so enums serialize as strings (`"Present"`, `"Approved"`, `"Active"`).
3. **Controller → Service → Repository → `AppDbContext`:**
   - **Controllers** bind/validate DTOs via `[ApiController]`, extract authenticated `UserId` via `User.GetRequiredUserId()`, enforce coarse `[Authorize(Roles = ...)]` attributes, call services, and map entities/tuples to response DTOs via `MappingExtensions`.
   - **Services** enforce business rules, DB-backed role/employee validation (`IUserRepository`), date/timezone logic, hierarchy validation, and `TransactionScope` isolation (`Serializable`) where race conditions exist.
   - **Repositories** inherit `GenericRepository<T>` for shared CRUD and `ToPagedResultAsync`, encapsulate EF Core `.AsNoTracking()`, eager `.Include()` graphs, `.IgnoreQueryFilters()` when soft-deleted employee history must remain visible, and deterministic `.ThenBy(x => x.Id)` sorting.
   - **`AppDbContext`** automatically populates `CreatedAt`, `AssignedAt`, and `UpdatedAt` (preserving `CreatedAt` on updates) in `SaveChanges` / `SaveChangesAsync`.

### Request Flow Diagram

```mermaid
sequenceDiagram
    participant UI as "Angular Component"
    participant Int as "jwtInterceptor"
    participant MW as "GlobalExceptionMiddleware"
    participant Ctrl as "API Controller"
    participant Svc as "Business Service"
    participant Repo as "Repository / AppDbContext"
    participant DB as "SQL Server"

    UI->>Int: "HttpClient call"
    Int->>MW: "Request + Bearer JWT"
    MW->>Ctrl: "Next()"
    Ctrl->>Ctrl: "ModelState validation (DataAnnotations + IValidatableObject)"
    Ctrl->>Svc: "User.GetRequiredUserId() + DTO/Params + CancellationToken"
    Svc->>Repo: "Resolve user roles / validate rules / query or save"
    Repo->>DB: "Parameterized T-SQL (+ Serializable scope if applicable)"
    DB-->>Repo: "Rows / Constraint / RowVersion check"
    Repo-->>Svc: "Entity or PagedResult"
    Svc-->>Ctrl: "Result (or throws AppException)"
    Ctrl-->>MW: "Mapped DTO + 200/201/204 (or unhandled exception)"
    MW-->>Int: "JSON DTO or RFC 7807 ProblemDetails"
    Int-->>UI: "Response (or 401 refresh + retry)"
```

### Dependency Injection Registrations (`Program.cs`)
- **Repositories (`AddScoped`):** `IGenericRepository<>` → `GenericRepository<>`, `IEmployeeRepository` → `EmployeeRepository`, `IDepartmentRepository` → `DepartmentRepository`, `IDesignationRepository` → `DesignationRepository`, `IUserRepository` → `UserRepository`, `IRefreshTokenRepository` → `RefreshTokenRepository`, `IDashboardRepository` → `DashboardRepository`, `ILeaveRequestRepository` → `LeaveRequestRepository`, `IAttendanceRepository` → `AttendanceRepository`.
- **Services (`AddScoped`):** `IEmployeeService` → `EmployeeService`, `IDepartmentService` → `DepartmentService`, `IDesignationService` → `DesignationService`, `IDashboardService` → `DashboardService`, `ILeaveService` → `LeaveService`, `IAttendanceService` → `AttendanceService`, `IPasswordHasher<User>` → `PasswordHasher<User>`, `IPasswordService` → `PasswordService`, `IJwtTokenService` → `JwtTokenService`, `IRefreshTokenService` → `RefreshTokenService`, `IAuthService` → `AuthService`.

---

## 4. Database Design

### Entity Relationship Diagram

```mermaid
erDiagram
    Departments ||--o{ Employees : "has employees (NoAction)"
    Designations ||--o{ Employees : "assigned to (NoAction)"
    Employees ||--o{ Employees : "Manager -> DirectReports (NoAction)"
    Employees ||--o| Users : "optional 1:1 link (SetNull)"
    Users ||--o{ UserRoles : "has roles (Cascade)"
    Roles ||--o{ UserRoles : "assigned to users (Cascade)"
    Users ||--o{ RefreshTokens : "owns tokens (Cascade)"
    Employees ||--o{ LeaveRequests : "submits leaves (NoAction)"
    Users ||--o{ LeaveRequests : "reviews leaves (NoAction)"
    Employees ||--o{ Attendances : "records daily attendance (NoAction)"

    Departments {
        int Id PK
        nvarchar100 Name UK
        nvarchar20 Code UK
        nvarchar500 Description
        bit IsActive
        datetime2 CreatedAt
        datetime2 UpdatedAt
    }

    Designations {
        int Id PK
        nvarchar100 Title UK
        nvarchar20 Code UK
        int Level
        nvarchar500 Description
        bit IsActive
        datetime2 CreatedAt
        datetime2 UpdatedAt
    }

    Employees {
        int Id PK
        nvarchar20 EmployeeCode UK
        nvarchar100 FirstName
        nvarchar100 LastName
        nvarchar256 WorkEmail UK
        nvarchar20 PhoneNumber
        date DateOfBirth
        date DateOfJoining
        int Status
        int DepartmentId FK
        int DesignationId FK
        int ManagerId FK
        bit IsDeleted
        datetime2 DeletedAt
        datetime2 CreatedAt
        datetime2 UpdatedAt
    }

    Users {
        int Id PK
        nvarchar100 Username UK
        nvarchar256 Email UK
        nvarchar500 PasswordHash
        int EmployeeId FK
        bit IsActive
        datetime2 LastLoginAt
        datetime2 CreatedAt
        datetime2 UpdatedAt
    }

    Roles {
        int Id PK
        nvarchar50 Name UK
        nvarchar250 Description
        datetime2 CreatedAt
        datetime2 UpdatedAt
    }

    UserRoles {
        int UserId PK,FK
        int RoleId PK,FK
        datetime2 AssignedAt
    }

    RefreshTokens {
        int Id PK
        int UserId FK
        nvarchar256 TokenHash UK
        datetime2 ExpiresAt
        bit IsRevoked
        datetime2 RevokedAt
        datetime2 CreatedAt
    }

    LeaveRequests {
        int Id PK
        int EmployeeId FK
        int LeaveType
        date StartDate
        date EndDate
        int TotalDays
        nvarchar1000 Reason
        int Status
        datetime2 AppliedAt
        int ReviewedBy FK
        datetime2 ReviewedAt
        nvarchar500 ReviewerComments
        rowversion RowVersion
        datetime2 CreatedAt
        datetime2 UpdatedAt
    }

    Attendances {
        int Id PK
        int EmployeeId FK
        date AttendanceDate
        datetime2 CheckInAt
        datetime2 CheckOutAt
        int TotalWorkingMinutes
        int Status
        nvarchar500 Remarks
        rowversion RowVersion
        datetime2 CreatedAt
        datetime2 UpdatedAt
    }
```

### Detailed Table Specifications

#### 1. `Departments` (`DepartmentConfiguration`)
- **Columns:** `Id` (PK identity), `Name` (`nvarchar(100)`, required), `Code` (`nvarchar(20)`, required), `Description` (`nvarchar(500)`, nullable), `IsActive` (`bit`, required, default `true`), `CreatedAt` (`datetime2`), `UpdatedAt` (`datetime2`, nullable).
- **Indexes:** Unique `UX_Departments_Name`, Unique `UX_Departments_Code`, `IX_Departments_IsActive`.

#### 2. `Designations` (`DesignationConfiguration`)
- **Columns:** `Id` (PK identity), `Title` (`nvarchar(100)`, required), `Code` (`nvarchar(20)`, required), `Level` (`int`, required), `Description` (`nvarchar(500)`, nullable), `IsActive` (`bit`, required, default `true`), `CreatedAt` (`datetime2`), `UpdatedAt` (`datetime2`, nullable).
- **Indexes:** Unique `UX_Designations_Title`, Unique `UX_Designations_Code`, `IX_Designations_IsActive`.
- **Check Constraints:** `CK_Designations_Level`: `[Level] BETWEEN 1 AND 5`.

#### 3. `Employees` (`EmployeeConfiguration`)
- **Columns:** `Id` (PK identity), `EmployeeCode` (`nvarchar(20)`, required), `FirstName` (`nvarchar(100)`, required), `LastName` (`nvarchar(100)`, required), `WorkEmail` (`nvarchar(256)`, required), `PhoneNumber` (`nvarchar(20)`, nullable), `DateOfBirth` (`date`, nullable), `DateOfJoining` (`date`, required), `Status` (`int`, required, default `EmployeeStatus.Active = 1`), `DepartmentId` (FK, required), `DesignationId` (FK, required), `ManagerId` (self FK, nullable), `IsDeleted` (`bit`, required, default `false`), `DeletedAt` (`datetime2`, nullable), `CreatedAt` (`datetime2`), `UpdatedAt` (`datetime2`, nullable).
- **Foreign Keys:** `DepartmentId -> Departments.Id` (`NoAction`), `DesignationId -> Designations.Id` (`NoAction`), `ManagerId -> Employees.Id` (`NoAction`).
- **Indexes:** Unique `UX_Employees_EmployeeCode`, Unique `UX_Employees_WorkEmail`, `IX_Employees_DepartmentId`, `IX_Employees_DesignationId`, `IX_Employees_ManagerId`, `IX_Employees_IsDeleted_Status`, `IX_Employees_LastName_FirstName`.
- **Check Constraints:** `CK_Employees_Status`: `[Status] IN (1, 2, 3, 4)`; `CK_Employees_NoSelfManager`: `[ManagerId] IS NULL OR [ManagerId] <> [Id]`.
- **Soft Delete:** Global EF query filter `HasQueryFilter(e => !e.IsDeleted)`. Active employee queries automatically omit soft-deleted rows; company-wide Leave/Attendance history and duplicate `EmployeeCode`/`WorkEmail` checks explicitly bypass via `.IgnoreQueryFilters()`.

#### 4. `Users` (`UserConfiguration`)
- **Columns:** `Id` (PK identity), `Username` (`nvarchar(100)`, required), `Email` (`nvarchar(256)`, required), `PasswordHash` (`nvarchar(500)`, required), `EmployeeId` (FK, nullable), `IsActive` (`bit`, required, default `true`), `LastLoginAt` (`datetime2`, nullable), `CreatedAt` (`datetime2`), `UpdatedAt` (`datetime2`, nullable).
- **Relationship:** Optional 1:1 with `Employee` (`OnDelete(DeleteBehavior.SetNull)`).
- **Indexes:** Unique `UX_Users_Username`, Unique `UX_Users_Email`, Filtered Unique `UX_Users_EmployeeId` (`[EmployeeId] IS NOT NULL`).

#### 5. `Roles` (`RoleConfiguration`)
- **Columns:** `Id` (PK identity), `Name` (`nvarchar(50)`, required), `Description` (`nvarchar(250)`, nullable), `CreatedAt` (`datetime2`), `UpdatedAt` (`datetime2`, nullable).
- **Indexes:** Unique `UX_Roles_Name`.

#### 6. `UserRoles` (`UserRoleConfiguration`)
- **Columns:** `UserId` (PK, FK `Cascade`), `RoleId` (PK, FK `Cascade`), `AssignedAt` (`datetime2`, required).
- **Indexes:** `IX_UserRoles_RoleId`.

#### 7. `RefreshTokens` (`RefreshTokenConfiguration`)
- **Columns:** `Id` (PK identity), `UserId` (FK `Cascade`), `TokenHash` (`nvarchar(256)`, required), `ExpiresAt` (`datetime2`, required), `IsRevoked` (`bit`, required, default `false`), `RevokedAt` (`datetime2`, nullable), `CreatedAt` (`datetime2`).
- **Indexes:** Unique `UX_RefreshTokens_TokenHash`, `IX_RefreshTokens_UserId_IsRevoked`.

#### 8. `LeaveRequests` (`LeaveRequestConfiguration`)
- **Columns:** `Id` (PK identity), `EmployeeId` (FK `NoAction`), `LeaveType` (`int`, required), `StartDate` (`date`, required), `EndDate` (`date`, required), `TotalDays` (`int`, required), `Reason` (`nvarchar(1000)`, required), `Status` (`int`, required, default `Pending = 1`), `AppliedAt` (`datetime2`, required), `ReviewedBy` (FK `Users.Id`, nullable, `NoAction`), `ReviewedAt` (`datetime2`, nullable), `ReviewerComments` (`nvarchar(500)`, nullable), `RowVersion` (`rowversion` concurrency token), `CreatedAt` (`datetime2`), `UpdatedAt` (`datetime2`, nullable).
- **Indexes:** `IX_LeaveRequests_EmployeeId_Status`, `IX_LeaveRequests_Status_AppliedAt`, `IX_LeaveRequests_StartDate_EndDate`, plus auto-index on `ReviewedBy`.
- **Check Constraints:** `CK_LeaveRequests_DateRange` (`[EndDate] >= [StartDate]`), `CK_LeaveRequests_TotalDays` (`[TotalDays] >= 1`), `CK_LeaveRequests_LeaveType` (`[LeaveType] IN (1, 2, 3, 4, 5)`), `CK_LeaveRequests_Status` (`[Status] IN (1, 2, 3, 4)`).

#### 9. `Attendances` (`AttendanceConfiguration`)
- **Columns:** `Id` (PK identity), `EmployeeId` (FK `NoAction`), `AttendanceDate` (`date`, required), `CheckInAt` (`datetime2`, nullable), `CheckOutAt` (`datetime2`, nullable), `TotalWorkingMinutes` (`int`, nullable), `Status` (`int`, required, default `Present = 1`), `Remarks` (`nvarchar(500)`, nullable), `RowVersion` (`rowversion` concurrency token), `CreatedAt` (`datetime2`), `UpdatedAt` (`datetime2`, nullable).
- **Indexes:** Unique `UX_Attendances_EmployeeId_AttendanceDate`, `IX_Attendances_AttendanceDate`, `IX_Attendances_Status`.
- **Check Constraints:** `CK_Attendances_Status` (`[Status] IN (1, 2, 3)`), `CK_Attendances_TotalWorkingMinutes` (`[TotalWorkingMinutes] IS NULL OR [TotalWorkingMinutes] >= 0`), `CK_Attendances_CheckOutAfterCheckIn` (`[CheckOutAt] IS NULL OR [CheckInAt] IS NULL OR [CheckOutAt] > [CheckInAt]`).

### Migration History & Current Status
- **Verified Snapshot (`AppDbContextModelSnapshot.cs`):** Contains `Departments`, `Designations`, `Employees`, `LeaveRequests`, `RefreshTokens`, `Roles`, `Users`, and `UserRoles` (EF Core `8.0.13`).
- **Pending Migration (`AddAttendanceManagement`):** `Attendances` is configured in `AppDbContext` and `AttendanceConfiguration`, **but `AddAttendanceManagement` has NOT yet been generated or applied to SQL Server** (due to shell directory constraints during development). Exact historical migration filenames inside `EmployeeManagement.DataAccess/Migrations/` could not be listed without shell execution and should be verified via `Get-Migration` / `dotnet ef migrations list` locally.

---

## 5. Authentication and Authorization

### Backend Authentication Mechanics
1. **Login (`AuthController.Login` → `AuthService.LoginAsync`):**
   - Rate-limited by `"LoginRateLimit"` fixed-window policy (`5` requests per minute per client IP).
   - Fetches active user + roles (`_userRepository.GetActiveByUsernameOrEmailWithRolesAsync`).
   - Verifies password hash via `PasswordService.VerifyPassword` (`IPasswordHasher<User>`). If `SuccessRehashNeeded`, automatically rehashes and saves.
   - Updates `user.LastLoginAt = DateTime.UtcNow`.
   - Generates JWT access token (`JwtTokenService.GenerateAccessToken`, `HmacSha256`, default 15 min) containing `sub`, `NameIdentifier`, `unique_name`, `Name`, `email`, `Email`, `jti`, and distinct `ClaimTypes.Role` claims.
   - Generates a 64-byte Base64Url random refresh token (`RefreshTokenService`), stores its **SHA-256 hex hash** in `RefreshTokens`, and returns `LoginResponseDto`.
2. **Refresh Token Rotation & Replay Detection (`AuthService.RefreshTokenAsync`):**
   - Hashes submitted token and loads `RefreshToken` + `User` + `UserRoles`.
   - **Replay detection:** If `existingToken.IsRevoked` is already `true`, calls `HandleRefreshTokenReuseAsync` which revokes **all active refresh tokens** for that `UserId` and logs a warning before returning `401`.
   - If expired (`ExpiresAt <= utcNow`) or user inactive, revokes tokens and throws `UnauthorizedException`.
   - Executes atomic rotation inside `RefreshTokenRepository.ExecuteInTransactionAsync` using `TryRevokeTokenAsync` + inserting a new replacement token; if concurrent revocation fails, treats as replay and revokes all user tokens.
3. **Logout (`AuthService.LogoutAsync`):**
   - Idempotent (`204 NoContent`); revokes matching active refresh token by hash.

### Frontend Authentication & Guards
- **`AuthService` (`src/app/core/services/auth.service.ts`):** Persists `ems_access_token`, `ems_refresh_token`, and `ems_user` in `localStorage`; exposes `currentUser` and `isAuthenticated` signals; deduplicates concurrent `refreshToken()` calls using `refreshInFlight$` + `shareReplay(1)`.
- **`jwtInterceptor`:** Attaches `Authorization: Bearer ...` on API calls, intercepts `401` errors (skipping `/auth/*` and already-retried requests marked with `IS_REFRESH_RETRY`), calls `authService.refreshToken()`, clones and retries the request, and clears session + redirects to `/login` on refresh failure.
- **Route Guards:**
  - `authGuard`: Verifies `authService.isAuthenticated()`, redirects to `/login` otherwise.
  - `roleGuard`: Reads `route.data['roles']` and `route.data['fallbackRoute']` (defaults to `/dashboard`); uses `hasAnyRole()`.
  - `selfOrManagementGuard`: Used on `/employees/:id`; allows `Admin`, `HR`, `Manager`, or `Employee` viewing only `requestedId === currentUser.employeeId`.
- **Backend DB Role Authority:** `LeaveService` and `AttendanceService` re-query `IUserRepository.GetActiveByIdWithRolesAsync(userId)` from SQL Server on sensitive operations rather than trusting JWT role claims alone.

### Authentication & Token Refresh Diagram

```mermaid
sequenceDiagram
    participant U as "User / Angular"
    participant Int as "jwtInterceptor"
    participant API as "AuthController / Protected API"
    participant DB as "Users & RefreshTokens"

    U->>API: "POST /api/auth/login"
    API->>DB: "Verify active user + PasswordHasher + insert hashed RefreshToken"
    DB-->>API: "User + Roles"
    API-->>U: "AccessToken (15m) + RefreshToken (7d) + User"
    U->>Int: "GET /api/attendance/my"
    Int->>API: "Request + Expired Bearer JWT"
    API-->>Int: "401 Unauthorized"
    Int->>API: "POST /api/auth/refresh (deduplicated via shareReplay)"
    API->>DB: "Atomic TryRevoke + Issue Replacement Token (or revoke all on replay)"
    API-->>Int: "New AccessToken + RefreshToken"
    Int->>API: "Retry GET /api/attendance/my (IS_REFRESH_RETRY = true)"
    API-->>U: "200 OK"
```

---

## 6. Roles and Permissions

| Capability / Screen | Admin | HR | Manager | Employee | Notes / Restrictions |
| --- | :---: | :---: | :---: | :---: | --- |
| **Admin/HR Dashboard** (`/dashboard`) | Yes | Yes | No | No | Company-wide employee/dept/designation stats |
| **Manager Dashboard** (`/dashboard`) | No (sees Admin) | No (sees HR) | Yes | No | Direct reports summary & team table (`GET /api/dashboard/manager` also allows Admin/HR if called directly) |
| **Employee Dashboard** (`/dashboard`) | No (sees Admin) | No (sees HR) | No (sees Manager) | Yes | Own linked profile card |
| **Employees List** (`/employees`) | Full CRUD | Full CRUD | Read (Direct Reports) | No (`403`) | Soft delete blocks managers who still have active direct reports |
| **Employee Details** (`/employees/:id`) | Any | Any | Direct reports & self (`404` otherwise) | Self only (`404` otherwise) | Enforced by both `selfOrManagementGuard` and `EmployeeService` |
| **Departments & Designations** | Full CRUD | Full CRUD | Read-only | No (`403`) | `DELETE` sets `IsActive = false` |
| **My Leaves** (`/leaves/my`) | Yes | Yes | Yes | Yes | Own requests; apply & cancel pending before `StartDate` |
| **Team Leaves** (`/leaves/team`) | Yes (Direct Reports) | Hidden in UI (API allows read, blocks approval) | Yes (Direct Reports) | No (`403`) | Can approve/reject direct reports; **no self-approval (`403`)**; rejection requires comments |
| **All Leaves** (`/leaves/all`) | Yes (Read-only) | Yes (Read-only) | No (`403`) | No (`403`) | Includes soft-deleted employees' historical leaves; HR has zero approval actions |
| **My Attendance** (`/attendance/my`) | Yes | Yes | Yes | Yes | Check-in, Check-out, own attendance history (Active/OnLeave only) |
| **Team Attendance** (`/attendance/team`) | Yes (Direct Reports) | No (`403`) | Yes (Direct Reports) | No (`403`) | Read-only; no check-in/out/edit/delete for others |
| **All Attendance & Summary** (`/attendance/all`) | Yes (Read-only) | Yes (Read-only) | No (`403`) | No (`403`) | Read-only company records + summary; preserves soft-deleted employee history |
| **Settings** (`/settings`) | Yes | Yes | Yes | Yes | Displays user account, linked employee details, and Sign Out |

---

## 7. Employee Management Module

### Core Entity & Statuses
- `EmployeeStatus`: `Active = 1`, `Inactive = 2`, `OnLeave = 3`, `Terminated = 4`.
- `Employee` stores `EmployeeCode` (normalized `.Trim().ToUpperInvariant()`), `WorkEmail` (normalized `.Trim().ToLowerInvariant()`), `PhoneNumber`, `DateOfBirth`, `DateOfJoining`, `DepartmentId`, `DesignationId`, `ManagerId`, `IsDeleted`, `DeletedAt`.

### Business Workflows & Validation (`EmployeeService`)
1. **Create & Update:**
   - DTO validation (`EmployeeRequestBase`): required fields, email format, `DateOfBirth < DateTime.UtcNow.Date`, `DateOfBirth < DateOfJoining`.
   - Service uniqueness checks use `ExistsByEmployeeCodeIncludingDeletedAsync` and `ExistsByWorkEmailIncludingDeletedAsync` (checking even soft-deleted rows) plus `SqlExceptionHelper` translation of SQL unique violations (`2601`/`2627`) into `409 Conflict`.
   - Verifies referenced `Department` and `Designation` exist and `IsActive == true` (`400 BadRequest` if inactive).
   - **Manager Hierarchy & Cycle Prevention (`ValidateManagerHierarchyAsync`):** Rejects self-management (`ManagerId == employeeId`), rejects inactive/terminated immediate manager (`400 BadRequest`), and walks ancestor `ManagerId` chain with a `HashSet<int>` throwing `BadRequestException("Circular manager hierarchy is not allowed.")` on any cycle.
   - Prevents editing soft-deleted employees (`400 BadRequest`).
2. **Soft Delete (`SoftDeleteEmployeeAsync`):**
   - Rejects deleting if employee has active direct reports (`409 Conflict`).
   - Marks `IsDeleted = true` and `DeletedAt = DateTime.UtcNow` in `EmployeeRepository.Delete`.
3. **Search, Sorting & Pagination (`EmployeeRepository`):**
   - Filters by `search` (`EmployeeCode`, `FirstName`, `LastName`, `WorkEmail`), `departmentId`, `designationId`, `status`, and optional `scopedManagerId`.
   - Sorts by `employeeCode` (default `asc`), `firstName`, `lastName`, `dateOfJoining`, `createdAt`, with `.ThenBy(e => e.Id)`.
4. **Frontend Components:** `EmployeeList` (`/employees`), `EmployeeForm` (`/employees/new`, `/employees/:id/edit`), `EmployeeDetails` (`/employees/:id`), using `ConfirmDialog` for soft-delete confirmation.

### Employee API Summary
- `GET /api/employees` (`Admin,HR,Manager`): `EmployeeQueryParametersDto` → `PagedResult<EmployeeResponseDto>` (`200`).
- `GET /api/employees/{id:int}` (`Admin,HR,Manager,Employee`): `EmployeeResponseDto` (`200` / `404`).
- `POST /api/employees` (`Admin,HR`): `CreateEmployeeRequestDto` → `201 Created` (`EmployeeResponseDto`).
- `PUT /api/employees/{id:int}` (`Admin,HR`): `UpdateEmployeeRequestDto` → `204 NoContent`.
- `DELETE /api/employees/{id:int}` (`Admin,HR`): `204 NoContent` (or `409` if manager has direct reports).
- `GET /api/employees/department/{departmentId:int}` (`Admin,HR,Manager`): `IReadOnlyList<EmployeeResponseDto>`.
- `GET /api/employees/{managerId:int}/direct-reports` (`Admin,HR,Manager`): `IReadOnlyList<EmployeeResponseDto>`.

---

## 8. Department and Designation Modules

- **Entities:** `Department` (`Name`, `Code`, `Description`, `IsActive`) and `Designation` (`Title`, `Code`, `Level` 1–5, `Description`, `IsActive`).
- **Validation & Normalization:** Services trim names/titles, uppercase `Code`, enforce `Level` 1–5 for `Designation`, and reject duplicate `Name`/`Title` or `Code` with `ConflictException` (`409`).
- **Activation/Deactivation:** `PUT` updates `IsActive`; `DELETE /api/departments/{id}` and `DELETE /api/designations/{id}` perform idempotent soft deactivation (`IsActive = false`).
- **Querying:** Both use `LookupQueryParametersBase` (`Search`, `IsActive`, `PageNumber` >= 1, `PageSize` 1–100) via `LookupQueryHelper`.
- **Frontend Pages:** `DepartmentList` (`/departments`), `DepartmentForm` (`/departments/new`, `/departments/:id/edit`), `DepartmentDetails` (`/departments/:id`); `DesignationList` (`/designations`), `DesignationForm`, `DesignationDetails`. Details pages display employees in that department/designation (`getDepartmentEmployees`, `getDesignationEmployees`).

---

## 9. Dashboard Module

- **Backend (`DashboardController` / `DashboardService` / `DashboardRepository`):**
  - `GET /api/dashboard/summary` (`Admin,HR`): Counts non-deleted employees by status (`Active`, `Inactive`, `OnLeave`, `Terminated`), new joiners within the last `30` days (`DateOfJoining >= UtcToday - 30d`), total departments, and total designations.
  - `GET /api/dashboard/department-summary` & `designation-summary` (`Admin,HR`): Headcount per department/designation (excluding soft-deleted employees).
  - `GET /api/dashboard/recent-hires?count=5` (`Admin,HR`): `count` (`1..50`) most recently joined active employees.
  - `GET /api/dashboard/manager?count=5` (`Admin,HR,Manager`): Scoped direct-report status breakdown, full `TeamMembers` list, and `RecentTeamJoiners` (or `HasLinkedEmployee = false` if user has no linked employee).
  - `GET /api/dashboard/employee` (`Admin,HR,Manager,Employee`): Linked employee profile summary (`EmployeeDashboardDto`).
- **Frontend:** `Dashboard` resolves primary role (`resolvePrimaryDashboardRole` in priority `Admin > HR > Manager > Employee`) and renders `AdminDashboard`, `HrDashboard`, `ManagerDashboard`, or `EmployeeDashboard`.
- **Current Limitations:** Does not display Leave or Attendance KPIs/cards on the main dashboard yet.

---

## 10. Leave Management Module

### Enums & Fields
- `LeaveType`: `Annual = 1`, `Sick = 2`, `Casual = 3`, `Unpaid = 4`, `Other = 5`.
- `LeaveStatus`: `Pending = 1`, `Approved = 2`, `Rejected = 3`, `Cancelled = 4`.

### Implemented Business Rules (`LeaveService` & `LeaveRequestRepository`)
- **Eligibility:** Only active users linked to a non-deleted employee with `Status == Active || Status == OnLeave` can apply (`400 BadRequest` for `Inactive`/`Terminated` or unlinked accounts).
- **Dates & Calculation:** Server validates `StartDate.Date >= DateTime.UtcNow.Date`, `EndDate.Date >= StartDate.Date`, non-empty `Reason` (<= 1000 chars), and computes `TotalDays = (endDate - startDate).Days + 1` exclusively on the server. `EmployeeId`, `Status = Pending`, and `AppliedAt = DateTime.UtcNow` are assigned server-side.
- **Overlap Prevention & Concurrency:** `ApplyLeaveAsync` uses `IsolationLevel.Serializable` `TransactionScope` (`TransactionScopeAsyncFlowOption.Enabled`) with `HasOverlappingLeaveAsync` (checking `Pending` and `Approved` requests where `lr.StartDate <= endDate && lr.EndDate >= startDate`). SQL deadlock (`1205`) is converted to `409 Conflict`.
- **Approval & Rejection (`ApproveLeaveAsync`, `RejectLeaveAsync`):**
  - Only `Admin` and `Manager` roles (verified in DB) can review; `HR` and `Employee` are rejected (`403`).
  - Reviewers **cannot** approve/reject their own request (`403 Forbidden`).
  - Managers can review only current direct reports (`Employee.ManagerId == reviewer.EmployeeId`, not deleted); out-of-scope IDs throw `404 NotFound` to prevent ID probing.
  - `Admin` can approve/reject any valid employee's pending leave (fallback authority), provided it's not their own.
  - Rejections require non-empty `ReviewerComments` (<= 500 chars).
  - Approvals verify target employee is active (`!IsDeleted` and not `Inactive`/`Terminated`), verify status is `Pending`, re-check overlap against other `Approved` leaves inside a `Serializable` `TransactionScope`, and enforce `RowVersion` optimistic concurrency (`DbUpdateConcurrencyException` → `409 Conflict`).
- **Cancellation (`CancelLeaveAsync`):** Owner-only (`404` otherwise), only when `Status == Pending` (`409` otherwise), and only strictly before leave start (`leave.StartDate.Date > DateTime.UtcNow.Date`, `400` otherwise).
- **Soft-Deleted History:** Company-wide queries (`GetPagedCompanyWideAsync`, `GetCompanySummaryAsync`, `GetByIdWithDetailsAsync(..., includeDeletedEmployees: true)`) use `.IgnoreQueryFilters()`; `ActiveOnLeave` in `LeaveSummaryDto` counts distinct non-deleted employees with an `Approved` leave spanning `today`.
- **Frontend Pages:** `MyLeaves` (`/leaves/my`), `TeamLeaves` (`/leaves/team`), `AllLeaves` (`/leaves/all`), sharing `LeaveDetailsModal` and `leaves-shared.css`.

### Leave Service & Repository Inventory
- `ILeaveService`: `ApplyLeaveAsync`, `GetMyLeavesAsync`, `GetTeamLeavesAsync`, `GetCompanyLeavesAsync`, `GetLeaveByIdAsync`, `ApproveLeaveAsync`, `RejectLeaveAsync`, `CancelLeaveAsync`, `GetCompanySummaryAsync`.
- `ILeaveRequestRepository`: `CreateAsync`, `GetByIdWithDetailsAsync`, `GetByIdForUpdateAsync`, `GetPagedByEmployeeIdAsync`, `GetPagedByManagerIdAsync`, `GetPagedCompanyWideAsync`, `GetCompanySummaryAsync`, `HasOverlappingLeaveAsync`, `HasOverlappingApprovedLeaveAsync`, `UpdateAndSaveAsync`.

### Leave Workflow Diagrams

```mermaid
flowchart TD
    A["Employee submits ApplyLeaveRequestDto"] --> B{"Active user & Active/OnLeave employee?"}
    B -- No --> Err1["400 BadRequest / 401"]
    B -- Yes --> C{"StartDate >= UtcToday & EndDate >= StartDate & Reason valid?"}
    C -- No --> Err2["400 BadRequest"]
    C -- Yes --> D["Serializable Transaction: HasOverlappingLeaveAsync"]
    D -- Overlap or SQL 1205 --> Err3["409 Conflict"]
    D -- Clear --> E["Save Pending Leave (Server TotalDays & AppliedAt) -> 201 Created"]
```

```mermaid
flowchart TD
    R["Admin or Manager calls Approve/Reject"] --> R1{"DB Role Admin or Manager?"}
    R1 -- No --> F1["403 Forbidden"]
    R1 -- Yes --> R2{"Not Own Leave?"}
    R2 -- No --> F2["403 Forbidden"]
    R2 -- Yes --> R3{"Admin OR (Manager & Direct Report)?"}
    R3 -- No --> F3["404 NotFound"]
    R3 -- Yes --> R4{"Status == Pending?"}
    R4 -- No --> F4["409 Conflict"]
    R4 -- Reject --> R5{"Comments present?"}
    R5 -- No --> F5["400 BadRequest"]
    R5 -- Yes --> Save["Update Status + RowVersion Check -> 200 OK"]
    R4 -- Approve --> R6["Serializable Transaction: Check Approved Overlap + Active Employee -> Save -> 200 OK"]
```

```mermaid
flowchart TD
    C["Employee calls PUT /api/leaves/{id}/cancel"] --> C1{"Owned by user & Employee active?"}
    C1 -- No --> C2["404 NotFound"]
    C1 -- Yes --> C3{"Status == Pending?"}
    C3 -- No --> C4["409 Conflict"]
    C3 -- Yes --> C5{"StartDate > UtcToday?"}
    C5 -- No --> C6["400 BadRequest"]
    C5 -- Yes --> C7["Set Status = Cancelled + RowVersion check -> 200 OK"]
```

---

## 11. Attendance Management Module

### Status Enum & Constants
- `AttendanceStatus`: `Present = 1`, `HalfDay = 2`, `Absent = 3`.
- `AttendanceService.FullDayMinimumMinutes = 240` (4 hours).
- `AttendanceService.MaxRemarksLength = 500`.

### Implemented Business Rules (`AttendanceService` & `AttendanceRepository`)
1. **Cross-Platform Timezone & UTC Storage:**
   - `ResolveIndiaTimeZone()` calls `TimeZoneInfo.FindSystemTimeZoneById("Asia/Kolkata")` and falls back to `"India Standard Time"` on Windows systems without IANA timezone support.
   - `AttendanceDate` is derived as `TimeZoneInfo.ConvertTimeFromUtc(utcNow, IndiaTimeZone).Date`.
   - `CheckInAt` and `CheckOutAt` are stored exclusively as UTC timestamps (`DateTime.UtcNow`). Clients never send `EmployeeId`, `Status`, `CheckInAt`, `CheckOutAt`, or `TotalWorkingMinutes`.
2. **One Record Per Employee Per Local Date & Concurrency:**
   - Enforced at the application layer via `ExistsByEmployeeAndDateAsync` inside an `IsolationLevel.Serializable` `TransactionScope` (`TransactionScopeAsyncFlowOption.Enabled`), and at the database layer via unique index `UX_Attendances_EmployeeId_AttendanceDate`.
   - Unique constraint violations (`2601`/`2627` via `SqlExceptionHelper`) and SQL deadlock (`1205`) are translated to `ConflictException` (`409`).
3. **Check-In (`CheckInAsync`):**
   - Resolves user and roles from DB (`IUserRepository.GetActiveByIdWithRolesAsync`), requires valid role (`Admin`, `HR`, `Manager`, or `Employee`), and verifies non-deleted employee with `Status == Active || Status == OnLeave` (`400` if `Inactive`/`Terminated`).
   - Does **not** modify `Employee.Status`.
   - Creates `Attendance` with `Status = AttendanceStatus.Present`, `CheckInAt = utcNow`, `CheckOutAt = null`, `TotalWorkingMinutes = null`, and trimmed optional `Remarks`.
4. **Check-Out (`CheckOutAsync`):**
   - Fetches today's tracked entity (`GetByEmployeeAndDateForUpdateAsync`, including `RowVersion`) using `GetKolkataLocalDate(DateTime.UtcNow)`.
   - Rejects if no check-in exists (`BadRequestException`), if `CheckOutAt` is already set (`ConflictException`), or if `utcNow <= checkInUtc` (`BadRequestException`, matching `CK_Attendances_CheckOutAfterCheckIn`).
   - Calculates `TotalWorkingMinutes = (int)(utcNow - checkInUtc).TotalMinutes` (elapsed whole minutes).
   - Sets `Status = Present` if `>= 240` minutes, otherwise `HalfDay`.
   - Saves tracked entity; `DbUpdateConcurrencyException` maps to `409 Conflict`.
5. **Visibility, Scopes & Read-Only Enforcement:**
   - `GetMyAttendanceAsync`: Authenticated employee's own active records (`!a.Employee.IsDeleted`).
   - `GetTeamAttendanceAsync`: `Admin` and `Manager` roles (verified in DB); scoped strictly to direct reports (`a.Employee.ManagerId == employee.Id` and `!a.Employee.IsDeleted`).
   - `GetCompanyAttendanceAsync` & `GetAttendanceSummaryAsync`: `Admin` and `HR` only (`403` otherwise); uses `.IgnoreQueryFilters()` to preserve historical attendance records of soft-deleted employees. `MarkedPresentForDate` counts distinct active employees marked `Present` on `targetDate`.
   - `GetAttendanceByIdAsync`: Admin/HR see all (including deleted employees); Manager sees own or direct report; Employee sees own. Out-of-scope records throw `NotFoundException` (`404`).
   - No manual attendance editing, HR alteration, self-service overrides, or automatic `Absent` marking jobs exist.

### Attendance DTOs, Service & Repository Methods
- **DTOs (`Models/DTOs/Attendance/`):** `CheckInRequestDto` (`Remarks` <= 500), `CheckOutRequestDto` (`Remarks` <= 500), `AttendanceQueryParametersDto` (`PageNumber`, `PageSize`, `Status`, `FromDate`, `ToDate`, `DepartmentId`, `Search`, `SortBy`, `SortDirection`), `AttendanceResponseDto` (`Id`, `EmployeeId`, `EmployeeCode`, `EmployeeName`, `DepartmentName`, `DesignationName`, `AttendanceDate`, `CheckInAt`, `CheckOutAt`, `TotalWorkingMinutes`, `Status`, `Remarks`, `CreatedAt`, `UpdatedAt` — omits `RowVersion`), `AttendanceSummaryDto` (`Total`, `Present`, `HalfDay`, `Absent`, `MarkedPresentForDate`).
- **`IAttendanceService`:** `CheckInAsync`, `CheckOutAsync`, `GetMyAttendanceAsync`, `GetTeamAttendanceAsync`, `GetCompanyAttendanceAsync`, `GetAttendanceByIdAsync`, `GetAttendanceSummaryAsync`.
- **`IAttendanceRepository`:** `CreateAsync`, `GetByIdWithDetailsAsync`, `GetByIdForUpdateAsync`, `GetByEmployeeAndDateForUpdateAsync`, `GetPagedByEmployeeIdAsync`, `GetPagedByManagerIdAsync`, `GetPagedCompanyWideAsync`, `ExistsByEmployeeAndDateAsync`, `GetCompanySummaryAsync`, `UpdateAndSaveAsync`.

### Attendance Angular Screens
1. **My Attendance (`/attendance/my`, `MyAttendanceComponent`):**
   - Loads today's status via `getMyAttendance({ fromDate: todayIst, toDate: todayIst, pageNumber: 1, pageSize: 1 })`.
   - Displays `Asia/Kolkata` date, `Not Checked In` / `Checked In` / `Checked Out` state, UTC timestamps converted to IST (`formatKolkataTime`), server `totalWorkingMinutes` (`formatWorkingDuration`), optional inline remarks input, and `Check In` / `Check Out` buttons guarded by `exhaustMap` + loading/submitting flags.
   - Displays paginated history table with `From Date`, `To Date`, `Status`, `Clear Filters`, page sizes `5/10/20/50`, and loading/empty/error states.
2. **Team Attendance (`/attendance/team`, `TeamAttendanceComponent`):**
   - Accessible to `Admin` and `Manager` (`TEAM_ATTENDANCE_ROLES`).
   - Reuses `AttendanceRecordsSection`, `createAttendanceListState`, and `AttendanceDetailsModal` for read-only direct-report search, filtering, sorting, pagination, and record details.
3. **All Attendance (`/attendance/all`, `AllAttendanceComponent`):**
   - Accessible to `Admin` and `HR` (`WRITE_ROLES`).
   - Renders 5 summary cards (`Total Records`, `Present`, `Half Day`, `Absent`, and `Present (<selected date>)` with a date selector) via `getAttendanceSummary()`, plus company-wide read-only table & details modal preserving soft-deleted employee history.

### Attendance Flow Diagrams

```mermaid
flowchart TD
    S["Check-In / Check-Out Request"] --> U{"Active User & Valid DB Role & Active/OnLeave Employee?"}
    U -- No --> E1["400 / 401 / 403"]
    U -- Yes --> TZ["Derive AttendanceDate = India Local Date (Asia/Kolkata), Now = UtcNow"]
    TZ --> Action{"Action?"}
    Action -- Check-In --> CI["Serializable Scope: ExistsByEmployeeAndDateAsync?"]
    CI -- Exists / UX / 1205 --> E2["409 Conflict"]
    CI -- New --> CISave["Insert Status=Present, CheckInAt=UtcNow -> 201 Created"]
    Action -- Check-Out --> CO["GetByEmployeeAndDateForUpdateAsync (Tracked)"]
    CO -- Missing CheckInAt --> E3["400 BadRequest"]
    CO -- Already Checked Out --> E4["409 Conflict"]
    CO -- Now <= CheckInAt --> E5["400 BadRequest"]
    CO -- Valid --> Calc["Minutes = floor(UtcNow - CheckInAt); Status = (>=240 ? Present : HalfDay)"]
    Calc --> Save["UpdateAndSaveAsync (RowVersion) -> 200 OK (409 on concurrency)"]
```

```mermaid
flowchart LR
    Role{"Authenticated User Role"} -->|Employee / Any Role| My["/attendance/my -> GET /api/attendance/my (Own Active Records)"]
    Role -->|Manager / Admin| Team["/attendance/team -> GET /api/attendance/team (Direct Reports)"]
    Role -->|HR / Admin| All["/attendance/all -> GET /api/attendance + /summary (Company-Wide Read-Only + History)"]
```

---

## 12. API Reference

All APIs except `AuthController` (`[AllowAnonymous]` actions) require `Authorization: Bearer <JWT>`. `EmployeeManagement.API` sets `JsonStringEnumConverter` globally.

### 12.1 `AuthController` (`api/auth`)

| Method | Route | Purpose | Auth Roles | Request | Response & Codes | Key Validation |
| --- | --- | --- | --- | --- | --- | --- |
| `POST` | `/api/auth/login` | Authenticate user & issue token pair | `[AllowAnonymous]` | `LoginRequestDto` (`UsernameOrEmail`, `Password`) | `200` `LoginResponseDto`; `400`, `401`, `429` | Rate limit 5/min/IP; `UsernameOrEmail` <= 256, `Password` required |
| `POST` | `/api/auth/refresh` | Rotate refresh token & issue new JWT | `[AllowAnonymous]` | `RefreshTokenRequestDto` (`RefreshToken`) | `200` `LoginResponseDto`; `400`, `401` | `RefreshToken` required; replay revokes all user tokens |
| `POST` | `/api/auth/logout` | Revoke refresh token | `[AllowAnonymous]` | `LogoutRequestDto` (`RefreshToken`) | `204 NoContent`; `400` | `RefreshToken` required |

### 12.2 `EmployeesController` (`api/employees`)

| Method | Route | Purpose | Auth Roles | Request | Response & Codes | Key Validation |
| --- | --- | --- | --- | --- | --- | --- |
| `GET` | `/api/employees` | Paged employee directory | `Admin,HR,Manager` | Query: `EmployeeQueryParametersDto` | `200` `PagedResult<EmployeeResponseDto>`; `400`, `401`, `403` | `PageNumber >= 1`, `PageSize 1..100`, allow-listed `SortBy` |
| `GET` | `/api/employees/{id:int}` | Get employee details (scoped) | `Admin,HR,Manager,Employee` | Route: `id` | `200` `EmployeeResponseDto`; `401`, `403`, `404` | Manager/Employee out-of-scope returns `404` |
| `POST` | `/api/employees` | Create employee | `Admin,HR` | Body: `CreateEmployeeRequestDto` | `201` `EmployeeResponseDto`; `400`, `401`, `403`, `404`, `409` | Unique code/email, active dept/desig, manager hierarchy check |
| `PUT` | `/api/employees/{id:int}` | Update employee | `Admin,HR` | Route: `id`; Body: `UpdateEmployeeRequestDto` | `204 NoContent`; `400`, `401`, `403`, `404`, `409` | Required `Status`; rejects soft-deleted & circular managers |
| `DELETE` | `/api/employees/{id:int}` | Soft-delete employee | `Admin,HR` | Route: `id` | `204 NoContent`; `400`, `401`, `403`, `404`, `409` | Rejects if employee has active direct reports (`409`) |
| `GET` | `/api/employees/department/{departmentId:int}` | Employees by department | `Admin,HR,Manager` | Route: `departmentId` | `200` `EmployeeResponseDto[]`; `401`, `403`, `404` | Scoped to direct reports for Managers |
| `GET` | `/api/employees/{managerId:int}/direct-reports` | Manager direct reports | `Admin,HR,Manager` | Route: `managerId` | `200` `EmployeeResponseDto[]`; `401`, `403`, `404` | Manager can only query own `managerId` (`404` otherwise) |

### 12.3 `DepartmentsController` (`api/departments`)

| Method | Route | Purpose | Auth Roles | Request | Response & Codes | Key Validation |
| --- | --- | --- | --- | --- | --- | --- |
| `GET` | `/api/departments` | Paged departments list | `Admin,HR,Manager` | Query: `DepartmentQueryParametersDto` | `200` `PagedResult<DepartmentResponseDto>`; `400`, `401`, `403` | `PageNumber >= 1`, `PageSize 1..100` |
| `GET` | `/api/departments/{id:int}` | Get department by ID | `Admin,HR,Manager` | Route: `id` | `200` `DepartmentResponseDto`; `401`, `403`, `404` | Exists check |
| `POST` | `/api/departments` | Create department | `Admin,HR` | Body: `CreateDepartmentRequestDto` | `201` `DepartmentResponseDto`; `400`, `401`, `403`, `409` | `Name` (<=100), `Code` (<=20, uppercased), unique Name/Code |
| `PUT` | `/api/departments/{id:int}` | Update department | `Admin,HR` | Route: `id`; Body: `UpdateDepartmentRequestDto` | `204 NoContent`; `400`, `401`, `403`, `404`, `409` | `IsActive` required; unique Name/Code |
| `DELETE` | `/api/departments/{id:int}` | Deactivate department | `Admin,HR` | Route: `id` | `204 NoContent`; `401`, `403`, `404` | Sets `IsActive = false` |

### 12.4 `DesignationsController` (`api/designations`)

| Method | Route | Purpose | Auth Roles | Request | Response & Codes | Key Validation |
| --- | --- | --- | --- | --- | --- | --- |
| `GET` | `/api/designations` | Paged designations list | `Admin,HR,Manager` | Query: `DesignationQueryParametersDto` | `200` `PagedResult<DesignationResponseDto>`; `400`, `401`, `403` | `PageNumber >= 1`, `PageSize 1..100` |
| `GET` | `/api/designations/{id:int}` | Get designation by ID | `Admin,HR,Manager` | Route: `id` | `200` `DesignationResponseDto`; `401`, `403`, `404` | Exists check |
| `POST` | `/api/designations` | Create designation | `Admin,HR` | Body: `CreateDesignationRequestDto` | `201` `DesignationResponseDto`; `400`, `401`, `403`, `409` | `Title` (<=100), `Code` (<=20), `Level` `1..5`, unique Title/Code |
| `PUT` | `/api/designations/{id:int}` | Update designation | `Admin,HR` | Route: `id`; Body: `UpdateDesignationRequestDto` | `204 NoContent`; `400`, `401`, `403`, `404`, `409` | `Level` `1..5`, `IsActive` required |
| `DELETE` | `/api/designations/{id:int}` | Deactivate designation | `Admin,HR` | Route: `id` | `204 NoContent`; `401`, `403`, `404` | Sets `IsActive = false` |

### 12.5 `DashboardController` (`api/dashboard`)

| Method | Route | Purpose | Auth Roles | Request | Response & Codes | Key Validation |
| --- | --- | --- | --- | --- | --- | --- |
| `GET` | `/api/dashboard/summary` | Company workforce KPIs | `Admin,HR` | None | `200` `DashboardSummaryDto`; `401`, `403` | Excludes soft-deleted employees |
| `GET` | `/api/dashboard/department-summary` | Headcount per department | `Admin,HR` | None | `200` `DepartmentEmployeeCountDto[]`; `401`, `403` | Excludes soft-deleted employees |
| `GET` | `/api/dashboard/designation-summary` | Headcount per designation | `Admin,HR` | None | `200` `DesignationEmployeeCountDto[]`; `401`, `403` | Excludes soft-deleted employees |
| `GET` | `/api/dashboard/recent-hires` | Recent hires | `Admin,HR` | Query: `count` (default `5`) | `200` `RecentEmployeeDto[]`; `400`, `401`, `403` | `[Range(1, 50)]` |
| `GET` | `/api/dashboard/manager` | Manager team dashboard | `Admin,HR,Manager` | Query: `count` (default `5`) | `200` `ManagerDashboardDto`; `400`, `401`, `403` | `[Range(1, 50)]`; scoped by `UserId -> EmployeeId` |
| `GET` | `/api/dashboard/employee` | Employee self dashboard | `Admin,HR,Manager,Employee` | None | `200` `EmployeeDashboardDto`; `401`, `403` | Scoped by `UserId -> EmployeeId` |

### 12.6 `LeavesController` (`api/leaves`)

| Method | Route | Purpose | Auth Roles | Request | Response & Codes | Key Validation |
| --- | --- | --- | --- | --- | --- | --- |
| `POST` | `/api/leaves` | Apply for leave | `Admin,HR,Manager,Employee` | Body: `ApplyLeaveRequestDto` | `201` `LeaveRequestResponseDto`; `400`, `401`, `403`, `409` | Active/OnLeave employee, `StartDate >= UtcToday`, `EndDate >= StartDate`, `Reason` 1..1000, no overlap |
| `GET` | `/api/leaves/my` | Employee's own leaves | `Admin,HR,Manager,Employee` | Query: `LeaveQueryParametersDto` | `200` `PagedResult<LeaveRequestResponseDto>`; `400`, `401`, `403` | Paging, filter & sort allow-list |
| `GET` | `/api/leaves/team` | Direct reports' leaves | `Admin,HR,Manager` | Query: `LeaveQueryParametersDto` | `200` `PagedResult<LeaveRequestResponseDto>`; `400`, `401`, `403` | Scoped by `Employee.ManagerId` |
| `GET` | `/api/leaves` | Company-wide leaves | `Admin,HR` | Query: `LeaveQueryParametersDto` | `200` `PagedResult<LeaveRequestResponseDto>`; `400`, `401`, `403` | Includes soft-deleted employee history |
| `GET` | `/api/leaves/summary` | Company leave KPIs | `Admin,HR` | None | `200` `LeaveSummaryDto`; `401`, `403` | ActiveOnLeave excludes deleted employees |
| `GET` | `/api/leaves/{id:int}` | Leave details (scoped) | `Admin,HR,Manager,Employee` | Route: `id` | `200` `LeaveRequestResponseDto`; `401`, `403`, `404` | Out-of-scope returns `404` |
| `PUT` | `/api/leaves/{id:int}/approve` | Approve pending leave | `Admin,Manager` | Route: `id`; Optional Body: `ReviewLeaveRequestDto` | `200` `LeaveRequestResponseDto`; `400`, `401`, `403`, `404`, `409` | No self-approval; comments <= 500; approved overlap & RowVersion checks |
| `PUT` | `/api/leaves/{id:int}/reject` | Reject pending leave | `Admin,Manager` | Route: `id`; Body: `ReviewLeaveRequestDto` | `200` `LeaveRequestResponseDto`; `400`, `401`, `403`, `404`, `409` | `ReviewerComments` required (<= 500) |
| `PUT` | `/api/leaves/{id:int}/cancel` | Cancel own pending leave | `Admin,HR,Manager,Employee` | Route: `id` | `200` `LeaveRequestResponseDto`; `400`, `401`, `403`, `404`, `409` | Owner only, `Pending` only, `StartDate > UtcToday` |

### 12.7 `AttendancesController` (`api/attendance`)

| Method | Route | Purpose | Auth Roles | Request | Response & Codes | Key Validation |
| --- | --- | --- | --- | --- | --- | --- |
| `POST` | `/api/attendance/check-in` | Daily check-in | `Admin,HR,Manager,Employee` | Optional Body: `CheckInRequestDto` (`Remarks`) | `201` `AttendanceResponseDto`; `400`, `401`, `403`, `409` | `Remarks` <= 500; Active/OnLeave only; 1/day (India local date) |
| `PUT` | `/api/attendance/check-out` | Daily check-out | `Admin,HR,Manager,Employee` | Optional Body: `CheckOutRequestDto` (`Remarks`) | `200` `AttendanceResponseDto`; `400`, `401`, `403`, `409` | `Remarks` <= 500; requires check-in, not already checked out, `UtcNow > CheckInAt` |
| `GET` | `/api/attendance/my` | Own attendance history | `Admin,HR,Manager,Employee` | Query: `AttendanceQueryParametersDto` | `200` `PagedResult<AttendanceResponseDto>`; `400`, `401`, `403` | Paging `1..100`, `ToDate >= FromDate`, sort allow-list |
| `GET` | `/api/attendance/team` | Direct reports' attendance | `Admin,Manager` | Query: `AttendanceQueryParametersDto` | `200` `PagedResult<AttendanceResponseDto>`; `400`, `401`, `403` | Scoped to direct reports via `Employee.ManagerId` |
| `GET` | `/api/attendance` | Company-wide attendance | `Admin,HR` | Query: `AttendanceQueryParametersDto` | `200` `PagedResult<AttendanceResponseDto>`; `400`, `401`, `403` | Includes soft-deleted employee history |
| `GET` | `/api/attendance/summary` | Company attendance summary | `Admin,HR` | Query: `DateTime? date` | `200` `AttendanceSummaryDto`; `401`, `403` | Defaults to today (`Asia/Kolkata`) |
| `GET` | `/api/attendance/{id:int}` | Attendance details (scoped) | `Admin,HR,Manager,Employee` | Route: `id` | `200` `AttendanceResponseDto`; `401`, `403`, `404` | Out-of-scope returns `404` |

---

## 13. Angular Frontend

### Architecture & Routing (`src/app/app.routes.ts`)
All components are **Angular 21 standalone components** using `inject()`, `signal()`, `computed()`, `input()`/`output()`, `NonNullableFormBuilder`, `takeUntilDestroyed(DestroyRef)`, and RxJS (`switchMap`, `exhaustMap`, `catchError`, `timer` debouncing).

| Route | Component | Guard | Allowed Roles (`role.util.ts`) |
| --- | --- | --- | --- |
| `/login` | `Login` | Public | Any |
| `/dashboard` | `Dashboard` | `authGuard` | Authenticated |
| `/employees` | `EmployeeList` | `authGuard`, `roleGuard` | `MANAGEMENT_READ_ROLES` (`Admin, HR, Manager`) |
| `/employees/new` | `EmployeeForm` | `authGuard`, `roleGuard` | `WRITE_ROLES` (`Admin, HR`) |
| `/employees/:id` | `EmployeeDetails` | `authGuard`, `selfOrManagementGuard` | Management or own `employeeId` |
| `/employees/:id/edit` | `EmployeeForm` | `authGuard`, `roleGuard` | `WRITE_ROLES` |
| `/departments` | `DepartmentList` | `authGuard`, `roleGuard` | `MANAGEMENT_READ_ROLES` |
| `/departments/new`, `:id/edit` | `DepartmentForm` | `authGuard`, `roleGuard` | `WRITE_ROLES` |
| `/departments/:id` | `DepartmentDetails` | `authGuard`, `roleGuard` | `MANAGEMENT_READ_ROLES` |
| `/designations` | `DesignationList` | `authGuard`, `roleGuard` | `MANAGEMENT_READ_ROLES` |
| `/designations/new`, `:id/edit` | `DesignationForm` | `authGuard`, `roleGuard` | `WRITE_ROLES` |
| `/designations/:id` | `DesignationDetails` | `authGuard`, `roleGuard` | `MANAGEMENT_READ_ROLES` |
| `/leaves/my` | `MyLeaves` | `authGuard`, `roleGuard` | `ALL_USER_ROLES` |
| `/leaves/team` | `TeamLeaves` | `authGuard`, `roleGuard` | `TEAM_LEAVE_ROLES` (`Admin, Manager`) |
| `/leaves/all` | `AllLeaves` | `authGuard`, `roleGuard` | `WRITE_ROLES` |
| `/attendance/my` | `MyAttendanceComponent` | `authGuard`, `roleGuard` | `ALL_USER_ROLES` |
| `/attendance/team` | `TeamAttendanceComponent` | `authGuard`, `roleGuard` | `TEAM_ATTENDANCE_ROLES` (`Admin, Manager`) |
| `/attendance/all` | `AllAttendanceComponent` | `authGuard`, `roleGuard` | `WRITE_ROLES` |
| `/settings` | `Settings` | `authGuard` | Authenticated |

### Core Services, Models & Shared Components
- **Services (`src/app/core/services/`):** `AuthService`, `DashboardService`, `EmployeeService`, `DepartmentService`, `DesignationService`, `LeaveService`, `AttendanceService`.
- **Models (`src/app/core/models/`):** `auth.models.ts`, `common.models.ts` (`PagedResult<T>`), `dashboard.models.ts`, `employee.models.ts`, `lookup.models.ts`, `leave.models.ts`, `attendance.models.ts`.
- **Shared Utilities & Components:** `api-error.util.ts`, `role.util.ts`, `employee-ui.util.ts`, `leave-ui.util.ts`, `attendance-ui.util.ts`, `ConfirmDialog`, `LeaveDetailsModal`, `AttendanceDetailsModal`, `AttendanceRecordsSection`, `createAttendanceListState`.
- **Role-Aware Sidebar (`AppLayout`):** Dynamically computes `navItems` from `currentUser()`, showing management links (`Employees`, `Departments`, `Designations`) for `MANAGEMENT_READ_ROLES` or `My Profile` for Employees, plus role-filtered Leave & Attendance links and `Settings`.
- **States & Responsiveness:** Every page implements loading spinners (`.state-card`), inline/banner errors (`.error-card`, `.alert-error`) with retry actions, empty states (`.empty-state`), success notifications (`.alert-success`), and CSS media-query breakpoints (`1200px`, `1024px`, `768px`, `640px`).

---

## 14. Validation and Error Handling

### Multi-Layer Validation
1. **Frontend Reactive Forms & Filters:** `Validators.required`, `Validators.maxLength`, custom `noWhitespaceValidator`, `applyLeaveDateValidator`, and filter date-range guards (`ToDate < FromDate`) prevent invalid API calls.
2. **DTO Binding (`[ApiController]`):** DataAnnotations (`[Required]`, `[StringLength]`, `[Range]`, `[EmailAddress]`, `[EnumDataType]`) and `IValidatableObject` (`EmployeeRequestBase`, `ApplyLeaveRequestDto`, `LeaveQueryParametersDto`, `AttendanceQueryParametersDto`) return automatic `400 BadRequest` `ValidationProblemDetails`.
3. **Service Business Validation:** Enforces server-derived rules (uniqueness, manager cycles, active statuses, overlap rules, UTC timestamps, `Asia/Kolkata` local dates).

### Global Exception Mapping (`GlobalExceptionMiddleware`)

| Exception / Condition | HTTP Status | Response `Title` | `Detail` Behavior |
| --- | --- | --- | --- |
| `BadRequestException` | `400 Bad Request` | `"Bad Request"` | `exception.Message` |
| `UnauthorizedException` | `401 Unauthorized` | `"Unauthorized"` | `exception.Message` |
| `ForbiddenException` | `403 Forbidden` | `"Forbidden"` | `exception.Message` |
| `NotFoundException` | `404 Not Found` | `"Resource Not Found"` | `exception.Message` |
| `ConflictException` | `409 Conflict` | `"Conflict"` | `exception.Message` |
| `DbUpdateConcurrencyException` | `409 Conflict` | `"Conflict"` | `"The record was modified or deleted by another user. Please refresh and try again."` |
| `DbUpdateException` (`2601` / `2627` via `SqlExceptionHelper`) | `409 Conflict` | `"Conflict"` | `"A record with the same unique value already exists."` (or service-level specific message) |
| `OperationCanceledException` (client aborted) | `499 Client Closed Request` | — | Logged, no body |
| Unhandled `Exception` | `500 Internal Server Error` | `"Internal Server Error"` | `exception.Message` in Development; generic message in Production |

All `GlobalExceptionMiddleware` responses return `application/problem+json` with `traceId`. On the frontend, `extractApiErrorMessage()` maps status `0` (network offline), `401`, `403`, `ProblemDetails.detail`, `ProblemDetails.errors`, and `409` fallback text.

---

## 15. Security

### Implemented Security Controls
- **Password Hashing:** ASP.NET Core Identity `IPasswordHasher<User>` via `PasswordService`, with transparent automatic rehashing (`SuccessRehashNeeded`). Plain-text passwords are never stored.
- **JWT Configuration:** Symmetric `HmacSha256` validated on startup (`Jwt:SecretKey` >= 32 UTF-8 bytes required, `ValidateIssuer`, `ValidateAudience`, `ValidateLifetime`, `ValidateIssuerSigningKey`, `ClockSkew = 30s`, `ValidAlgorithms = [HmacSha256]`).
- **Refresh Tokens:** 64-byte CSPRNG tokens stored only as lowercase SHA-256 hex hashes (`RefreshTokens.TokenHash`), rotated atomically per use with full-family revocation upon replay detection.
- **Rate Limiting:** Fixed-window limiter `"LoginRateLimit"` (`5` requests/minute/IP, skipping `OPTIONS` preflight; uses `Connection.RemoteIpAddress` directly rather than untrusted `X-Forwarded-For`). Returns `429` `ProblemDetails` with `Retry-After`.
- **CORS (`AngularClient`):** Explicit origin allow-list from `Cors:AllowedOrigins` (ignores `*`), restricting methods to `GET, POST, PUT, DELETE, OPTIONS` and headers to `Content-Type, Authorization`.
- **Security Headers & HSTS:** Kestrel disables `Server` header; Production enables HSTS (365 days, `IncludeSubDomains`); `SecurityHeadersMiddleware` sets `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy: no-referrer`, `Permissions-Policy`, and strips `Server`, `X-Powered-By`, and `X-AspNet-Version`.
- **SQL Injection Protection:** Exclusive EF Core parameterized LINQ queries.
- **Secrets & Development Seeder:** `Jwt:SecretKey` is kept out of `appsettings.json` (UserSecretsId configured in `EmployeeManagement.API.csproj`). `DevelopmentEmployeeAccountSeeder` runs **only** when `app.Environment.IsDevelopment()` and links one test `Employee` user to an unlinked active employee if none exists.

### Recommended Security Improvements (Current Gaps)
- Access and refresh tokens are stored in browser `localStorage` (exposed to XSS); moving refresh tokens to `HttpOnly; Secure; SameSite=Strict` cookies would strengthen token protection.
- No `Content-Security-Policy` header is configured in `SecurityHeadersMiddleware`.
- No failed-login account lockout (`AccessFailedCount` / lockout window) exists beyond IP rate limiting.
- Base `appsettings.json` uses `Trusted_Connection=True;TrustServerCertificate=True`; production deployments must use encrypted connections with trusted certificates and secret management.
- Missing self-service password change/reset and user administration controls.

---

## 16. Configuration and Running the Application

### Prerequisites
- **.NET 8 SDK**
- **SQL Server** (LocalDB, SQL Server Express, or Developer Edition)
- **Node.js (LTS) & npm** + **Angular CLI** (`@angular/cli` 21)
- Visual Studio 2022 / VS Code / PowerShell

### Configuration Steps
1. **Connection String (`EmployeeManagement.API/appsettings.json`):**
   - Configured under `ConnectionStrings:DefaultConnection` (defaults to local server `Server=.;Database=EMDb;Trusted_Connection=True;TrustServerCertificate=True;`). Adjust server name or credentials via User Secrets or environment variables for your environment.
2. **JWT Secret Key (User Secrets or Environment Variables):**
   - `Program.cs` and `JwtTokenService` require `Jwt:SecretKey` to be at least **32 bytes** or startup throws `InvalidOperationException`.
   - Set via .NET User Secrets inside `EmployeeManagement.API/`:
     ```powershell
     dotnet user-secrets init
     dotnet user-secrets set "Jwt:SecretKey" "<replace-with-a-32-plus-character-random-secret>"
     ```
3. **CORS (`appsettings.Development.json`):**
   - Already includes `"http://localhost:4200"` under `Cors:AllowedOrigins`.
4. **Frontend API URL:**
   - Development (`environment.development.ts`): `https://localhost:7011/api`
   - Production (`environment.ts`): `/api`

### Database Migration Commands (Required for Attendance)
In **Visual Studio Package Manager Console** (or `dotnet ef` from the solution root):
```powershell
Add-Migration AddAttendanceManagement -Project EmployeeManagement.DataAccess -StartupProject EmployeeManagement.API
Update-Database -Project EmployeeManagement.DataAccess -StartupProject EmployeeManagement.API
```
Verify the generated `AddAttendanceManagement` migration creates only the `Attendances` table, FK, indexes, and check constraints before running `Update-Database`.

### Running Backend, Swagger & Frontend
- **Backend API (HTTPS profile from `launchSettings.json`):**
  ```powershell
  cd C:\Users\HP\OneDrive\Desktop\EmployeeManagement
  dotnet build EmployeeManagement.sln
  dotnet run --project EmployeeManagement.API --launch-profile https
  ```
  - HTTPS API: `https://localhost:7011` (HTTP fallback: `http://localhost:5170`)
  - **Swagger UI (Development only):** `https://localhost:7011/swagger`
- **Angular Frontend:**
  ```powershell
  cd C:\Users\HP\OneDrive\Desktop\EmployeeManagement\EmployeeManagement.UI
  npm install
  npm run build
  npm start
  ```
  - Angular Dev Server: `http://localhost:4200`
- **Development Seeded Employee Account:** In `Development`, `DevelopmentEmployeeAccountSeeder` ensures an active `Employee`-role test account exists with username `employee.test` (or `employee.test.<id>` if already taken) linked to the first unlinked active `Employee` record if no Employee-role account already exists. Inspect `DevelopmentEmployeeAccountSeeder.cs` locally for the development password constant if needed (not reproduced here per security rules).

### Common Startup Errors & Solutions
- **`JWT SecretKey is not configured or is shorter than 32 bytes`**: Set `Jwt:SecretKey` (>= 32 chars) via `dotnet user-secrets` or `Jwt__SecretKey` environment variable.
- **`InvalidOperationException` on SQL connection / missing `Attendances` table (`Invalid object name 'Attendances'`)**: Ensure SQL Server is running, connection string matches your instance, and `Add-Migration AddAttendanceManagement` + `Update-Database` have been run.
- **`Unable to reach the API server` (`status === 0`) in Angular**: Start the backend with `--launch-profile https` (`https://localhost:7011`), trust the .NET dev HTTPS certificate (`dotnet dev-certs https --trust`), and verify `Cors:AllowedOrigins` contains `http://localhost:4200`.

---

## 17. Complete Manual Testing Guide

> **Notice:** All test cases below have **Actual Result** and **Pass/Fail** intentionally blank because runtime E2E execution has not yet been performed against the complete solution.

| Test Case ID | Module | Role | Preconditions | Test Steps | Expected Result | Actual Result | Pass/Fail |
| --- | --- | --- | --- | --- | --- | --- | --- |
| **TC-AUTH-01** | Authentication | All | Active user exists | Open `/login`, enter valid credentials, click Sign In | `200 OK`, tokens stored, redirected to `/dashboard`, role workspace shown | | |
| **TC-AUTH-02** | Authentication | All | On `/login` | Enter invalid password 6 times within 1 minute | First 5 return `401 Invalid username or password`; 6th returns `429 Too Many Requests` | | |
| **TC-AUTH-03** | Token Refresh | Employee | Signed in; wait for JWT expiry (or manually alter stored access token while keeping valid refresh token) | Click Refresh on `/attendance/my` | `jwtInterceptor` calls `/api/auth/refresh` once, updates stored tokens, retries API (`200 OK`) | | |
| **TC-AUTH-04** | Refresh Replay & Logout | Admin | Valid refresh token captured | Click Logout; replay old refresh token directly via Swagger `/api/auth/refresh` | Logout returns `204` and clears `localStorage`; replay returns `401` and revokes any active tokens | | |
| **TC-EMP-01** | Employee CRUD | HR | Active Dept & Desig exist; signed in as HR | Navigate `/employees` → `+ Add Employee`, submit valid data, then edit & soft-delete a leaf employee | Create `201`, Edit `204`, Delete `204` after ConfirmDialog; deleted employee disappears from `/employees` | | |
| **TC-EMP-02** | Manager Cycle Guard | Admin | Employee A manages Employee B | Edit Employee A and set Manager to Employee B | `400 BadRequest` (`Circular manager hierarchy is not allowed.`) | | |
| **TC-EMP-03** | Employee Scoping | Employee | Signed in as Employee (ID `X`) | Visit `/employees`, `/employees/new`, and `/employees/<otherId>` | `roleGuard` / `selfOrManagementGuard` redirects to `/dashboard`; direct API calls return `403` / `404` | | |
| **TC-ORG-01** | Dept & Desig CRUD | Admin | Signed in as Admin | Create Department & Designation (Level 3), attempt duplicate Code, update, then Deactivate (`DELETE`) | Unique violation returns `409`; valid create `201`, update `204`, deactivate sets `IsActive=false` | | |
| **TC-ORG-02** | Role Restrictions | Manager / Employee | Signed in as Manager, then Employee | Manager visits `/departments` (Create/Edit absent); Employee visits `/departments` | Manager sees read-only list (`403` on POST/PUT/DELETE API); Employee redirected to `/dashboard` | | |
| **TC-DASH-01** | Dashboard | Admin, HR, Manager, Employee | Seeded org data with direct reports | Log in sequentially as Admin, HR, Manager, Employee and open `/dashboard` | Admin/HR see org KPIs & dept/desig summaries; Manager sees direct reports; Employee sees self profile | | |
| **TC-LVE-01** | Leave Apply & Overlap | Employee | Active Employee | On `/leaves/my`, submit valid leave (today or future), then submit overlapping date leave | First returns `201` with server `totalDays`; overlapping returns `409 Conflict` | | |
| **TC-LVE-02** | Leave Approval / Reject | Manager | Pending leave for direct report & own pending leave | On `/leaves/team`, reject without comment; reject with comment; approve another request; try API approve on own leave | Empty rejection blocked (`400`/UI validation); valid reject/approve `200`; own leave approval blocked (`403`) | | |
| **TC-LVE-03** | Leave Read-Only HR | HR | Leaves exist across company | Visit `/leaves/all` as HR; check sidebar and API `/api/leaves/{id}/approve` | HR sees all leaves (including soft-deleted history), zero approve/reject buttons; API returns `403` | | |
| **TC-LVE-04** | Leave Cancellation | Employee | Pending future leave & started/approved leave | Cancel future pending leave; attempt cancel on started or approved leave | Future pending becomes `Cancelled` (`200`); approved/started rejected (`409` / `400`) | | |
| **TC-ATT-01** | Check-In & Check-Out | Employee | Active Employee, no attendance today (IST) | Open `/attendance/my`, enter optional remarks, click **Check In**, wait/test **Check Out** | Check-in `201` (`Present`), card switches to `Checked In`; Check-out `200`, `totalWorkingMinutes` computed (`<240m` → `HalfDay`, `>=240m` → `Present`) | | |
| **TC-ATT-02** | Duplicate & Invalid Check-Out | Employee | Already checked in/out today | Call `POST /api/attendance/check-in` again via Swagger; call `PUT /api/attendance/check-out` a second time | Duplicate check-in returns `409 Conflict`; second check-out returns `409 Conflict` | | |
| **TC-ATT-03** | Concurrent Requests | Employee | Same employee, no record today | Send two simultaneous `POST /api/attendance/check-in` requests (e.g., Swagger/script) | One succeeds (`201`), second fails cleanly with `409 Conflict` via `Serializable` scope / `UX_Attendances_EmployeeId_AttendanceDate` | | |
| **TC-ATT-04** | Team Attendance Scope | Manager | Manager has direct report A and non-report B | Visit `/attendance/team` as Manager; filter/search/sort/paginate & click View; request B's ID via API | Only direct report records appear; no edit/check-in controls; API `GET /api/attendance/{idOfB}` returns `404` | | |
| **TC-ATT-05** | HR/Admin Company View & History | HR, Admin | Employee with attendance was soft-deleted | Open `/attendance/all` as HR, test summary date picker, search, dept/status/date filters, sort, pagination, and View modal | All 5 summary cards load; historical attendance for soft-deleted employee remains visible; HR has zero write controls | | |
| **TC-ATT-06** | Validation & Inactive Employee | HR/Admin + Inactive Employee | Employee status set to `Inactive` or `Terminated` | Sign in as inactive employee and click Check In; test invalid `ToDate < FromDate` filter in UI | Check-in rejected (`400 BadRequest`); invalid date filter blocked with inline error before API call | | |

---

## 18. Known Limitations and Future Enhancements

Confirmed directly from codebase inspection (all absent from current implementation):
1. **User Management UI & API:** No controller/service/UI to create application users, assign/edit roles, or deactivate user accounts (users are currently seeded directly in SQL Server / `DevelopmentEmployeeAccountSeeder`).
2. **Password Change & Reset:** No self-service Change Password or Forgot Password flow exists.
3. **Automated Test Suite:** `EmployeeManagement.sln` has **0** .NET unit/integration test projects; `EmployeeManagement.UI` contains only the default `app.spec.ts` smoke spec.
4. **Dashboard Leave/Attendance Widgets:** `DashboardController` and Angular dashboards do not yet surface Leave or Attendance counts/today check-in shortcuts.
5. **Leave Balance & Entitlements:** No annual/sick leave quota tracking or accrual balances exist on `Employee` or `LeaveService`.
6. **Holiday Calendar & Half-Day Leaves:** `LeaveRequest` supports full calendar days only (`TotalDays = (endDate - startDate).Days + 1`) without weekend/holiday exclusion or half-day leave requests.
7. **Attendance Correction & Auto-Absent Marking:** By design, no manual attendance correction endpoint/UI or background job to mark missing employees `Absent` exists yet.
8. **Notifications & Audits:** No email/in-app notification service for leave approvals or attendance alerts.
9. **Production Ops & Hardening:** Missing `/health` endpoint, Content-Security-Policy header, `HttpOnly` cookie token storage, and CI/CD build/test pipelines.

---

## 19. Project Completion Summary

### Implemented Modules
- **Completed & Previously Run (lacks automated tests & post-Attendance re-build):** Auth/JWT/Refresh Rotation, Employee Management, Department & Designation Management, Role-Based Dashboards, Leave Management (`My`, `Team`, `All`), Global Exception & Security Headers Middleware.
- **Implemented in Code, Pending Build/Migration/Runtime Testing:** Attendance Management (Backend entities/EF config/repository/service/DTOs/mapping/controller/DI + Frontend models/service/routes/sidebar + `MyAttendance`, `TeamAttendance`, `AllAttendance`).

### Build, Migration & Testing Status
- **Build Verification Status:** **Not verified after Attendance changes.** Both `dotnet build` and `ng build` could not run in the authoring session's command runner because its working directory pointed to an unrelated missing path (`TravelManagementSystem`). Local build execution is required before testing.
- **Database Migration Status:** Pre-Attendance tables (8 tables) are tracked in `AppDbContextModelSnapshot.cs`. **`AddAttendanceManagement` has NOT yet been generated or applied** (`Attendances` table does not exist in SQL Server yet).
- **Testing Status:** **0%** backend automated tests, minimal boilerplate (`app.spec.ts`) on Angular, and **0%** manual/E2E execution for Attendance.

### Remaining Work & Production Readiness Assessment
1. Run `dotnet build EmployeeManagement.sln` and `npm run build` locally to confirm zero compile errors.
2. Generate, inspect, and apply the `AddAttendanceManagement` EF Core migration via Visual Studio Package Manager Console (`Add-Migration` + `Update-Database`).
3. Execute the Manual Testing Guide (Section 17) across all four roles (`Admin`, `HR`, `Manager`, `Employee`).
4. Add `.NET` unit/integration tests and Angular component/service/guard specs.

**Completion Criteria Assessment:** While ~83–84% of application code features are written across backend, frontend, and EF Core definitions, **unverified compilation, pending database migration execution for Attendance, and lack of automated/E2E verification** mean the system is **feature-complete in source for core EMS + Leave + Attendance, but ~65% complete overall toward verified readiness**, and **not yet production-ready** until builds pass, migrations apply, E2E tests execute, and production hardening (User Management, secrets/TLS, CSP, tests) is completed.

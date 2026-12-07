# Employee Management System (EMS) – Complete Application Workflow & End-to-End Testing Guide

**Solution Root:** `C:\Users\HP\OneDrive\Desktop\EmployeeManagement` (`EmployeeManagement.sln`)  
**Backend:** .NET 8 Web API (`EmployeeManagement.API`)  
**Frontend:** Angular 21 (`EmployeeManagement.UI`)  
**Database:** SQL Server (via Entity Framework Core 8)

> **How to use this guide:** Keep this file open beside your browser, Swagger UI (`https://localhost:7011/swagger`), and SQL Server Management Studio (SSMS) while manually testing the application. Every route, component, API endpoint, table, and rule described here is verified directly from the source code.

---

## SECTION 1 – Understand the Complete Application

### 1.1 What Happens When the Application Starts?
1. **Backend (`EmployeeManagement.API/Program.cs`):**
   - Loads `Jwt` settings (`Issuer`, `Audience`, `SecretKey`, token lifetimes) and validates that `Jwt:SecretKey` is at least 32 bytes.
   - Connects `AppDbContext` to SQL Server using `ConnectionStrings:DefaultConnection`.
   - Registers all repositories and services via Dependency Injection (`AddScoped`).
   - Configures JWT Bearer authentication, CORS (`AngularClient` policy allowing `http://localhost:4200` in Development), and `LoginRateLimit` (5 login attempts per minute per IP).
   - In `Development`, enables Swagger UI (`/swagger`) and runs `DevelopmentEmployeeAccountSeeder.SeedEmployeeTestUserAsync(...)` to ensure one `Employee`-role test account exists if none is present.
2. **Frontend (`EmployeeManagement.UI`):**
   - Starts on `http://localhost:4200` (`ng serve`).
   - In Development (`environment.development.ts`), `apiBaseUrl` points to `https://localhost:7011/api`.
   - `app.config.ts` registers `provideRouter(routes)` and `provideHttpClient(withInterceptors([jwtInterceptor]))`.
   - Unauthenticated visitors are redirected by `authGuard` to `/login`.

### 1.2 How Login Works
1. User enters `Username or Email` and `Password` on `/login` (`Login` component).
2. Angular sends `POST /api/auth/login` (`AuthController.Login` → `AuthService.LoginAsync`).
3. Backend checks `Users` for an active user (`IsActive == true`), verifies the password using `PasswordHasher<User>`, updates `LastLoginAt`, generates a 15-minute JWT access token + a 64-byte random refresh token, stores the **SHA-256 hash** of the refresh token in `RefreshTokens`, and returns both tokens + `User` (`id`, `username`, `email`, `employeeId`, `roles`).
4. Angular `AuthService` saves tokens and user info in `localStorage` (`ems_access_token`, `ems_refresh_token`, `ems_user`) and navigates to `/dashboard`.
5. On every API call, `jwtInterceptor` attaches `Authorization: Bearer <accessToken>`. If an API returns `401 Unauthorized`, `jwtInterceptor` automatically calls `POST /api/auth/refresh` once, rotates tokens, and retries the original request.

### 1.3 How All Four Roles & Core Entities Connect
- **Company Structure:** `Departments` and `Designations` are master tables.
- **Employees:** Each `Employee` belongs to one `DepartmentId`, one `DesignationId`, and optionally reports to another `Employee` via `ManagerId`.
- **Users & Roles:** A `User` account (`Users`) has one or more `Roles` (`Admin`, `HR`, `Manager`, `Employee`) via `UserRoles`, and is optionally linked 1:1 to an `Employee` via `Users.EmployeeId`.
- **Leaves & Attendance:** Both `LeaveRequests` and `Attendances` link to `Employees.Id` (`EmployeeId`). When a logged-in user applies for leave or checks in/out, the backend reads `UserId` from the JWT, looks up `Users.EmployeeId` in SQL Server, and acts on that linked employee.

```mermaid
flowchart LR
    Org["Departments & Designations"] --> Emp["Employees (ManagerId -> Manager)"]
    Emp <-->|"1:0..1 EmployeeId"| Usr["Users"]
    Usr -->|"Many-to-Many (UserRoles)"| Role["Roles: Admin, HR, Manager, Employee"]
    Emp -->|"Apply / Cancel"| Leave["LeaveRequests (Pending -> Approved/Rejected/Cancelled)"]
    Emp -->|"Check-In / Check-Out"| Att["Attendances (1 per Employee per IST Date)"]
    Role -->|"Manager: Direct Reports / Admin: Fallback"| Leave
    Role -->|"Manager: Team / HR & Admin: Company-Wide"| Att
```

---

## SECTION 2 – Initial Admin Setup and Company Workflow

Because **User Management UI/API is not implemented** in this version, initial `Admin`, `HR`, `Manager`, and custom `Employee` login accounts are created/seeded in SQL Server, while `Departments`, `Designations`, and `Employees` are created by Admin/HR through the Angular UI.

### Step-by-Step Company Setup Order
1. **Admin Opens Application & Logs In:**
   - Open `http://localhost:4200/login`.
   - Log in with your seeded `Admin` user account (from `Users` + `UserRoles` with role `Admin`).
   - *API:* `POST /api/auth/login` → *DB:* updates `Users.LastLoginAt`, inserts row in `RefreshTokens`.
2. **Admin Views Dashboard (`/dashboard`):**
   - `Dashboard` renders `AdminDashboard` showing company KPIs (`TotalEmployees`, `ActiveEmployees`, `OnLeaveEmployees`, `InactiveEmployees`, `TerminatedEmployees`, `NewJoinersCount`, `TotalDepartments`, `TotalDesignations`), Department headcount, Designation headcount, and Recent Hires.
3. **Admin Creates Departments (`/departments` → `/departments/new`):**
   - Click **Departments** in the sidebar → **+ Add Department**.
   - Fill `Name` (required, max 100), `Code` (required, max 20, uppercased by backend), `Description` (optional), `IsActive` (default `true`), and click **Save**.
   - *API:* `POST /api/departments` → *DB:* inserts into `Departments`.
4. **Admin Creates Designations (`/designations` → `/designations/new`):**
   - Click **Designations** in the sidebar → **+ Add Designation**.
   - Fill `Title` (required), `Code` (required), `Level` (`1` to `5`), `Description` (optional), `IsActive` (`true`), and click **Save**.
   - *Note:* Designations are **not** linked to Departments; Employees link to both independently.
   - *API:* `POST /api/designations` → *DB:* inserts into `Designations`.
5. **Admin Creates Employee Records (`/employees` → `/employees/new`):**
   - Click **Employees** in the sidebar → **+ Add Employee**.
   - **Required fields:** `EmployeeCode` (unique, max 20), `FirstName`, `LastName`, `WorkEmail` (unique, valid email), `DateOfJoining`, `DepartmentId` (must be active), `DesignationId` (must be active), `Status` (`Active`, `Inactive`, `OnLeave`, `Terminated`).
   - **Optional fields:** `PhoneNumber`, `DateOfBirth` (must be `< Today` and `< DateOfJoining`), `ManagerId` (must be an active/non-terminated employee and cannot form a cycle).
   - *API:* `POST /api/employees` → *DB:* inserts into `Employees`.
6. **Assigning Manager Relationship:**
   - Select an existing employee in the **Manager** dropdown when creating or editing an employee (`Employees.ManagerId`).
   - Backend `ValidateManagerHierarchyAsync` walks up the manager chain to block self-management and circular hierarchies (`400 BadRequest`).
7. **Creating/Linking User Accounts & Roles (Current Process):**
   - **Not implemented in UI/API.** Currently handled via:
     - **Development Employee Seeder:** On startup in `Development`, `DevelopmentEmployeeAccountSeeder` automatically creates one `Employee`-role user (`employee.test` or `employee.test.<id>`) linked to the first unlinked active `Employee` if no active `Employee`-role user exists yet.
     - **Direct SQL Server Setup:** For additional `Employee`, `Manager`, `HR`, or `Admin` accounts, insert into `Users` (with a valid `PasswordHasher<User>` hash and `EmployeeId` pointing to `Employees.Id`) and `UserRoles` (linking `UserId` to `Roles.Id`).
8. **How Employees Receive Credentials:**
   - Provided out-of-band by the administrator/developer for the created/seeded `Users` record (no email/invite or password-reset flow exists yet).

---

## SECTION 3 – Admin Complete Workflow

1. **Login (`/login`):** Admin signs in → `POST /api/auth/login` → redirected to `/dashboard`.
2. **Admin Dashboard (`/dashboard`):** Sees `AdminDashboard` (`GET /api/dashboard/summary`, `department-summary`, `designation-summary`, `recent-hires`).
3. **Employee List (`/employees`):** Sees all non-deleted employees (`GET /api/employees`). Can search (code/name/email), filter (Department, Designation, Status), sort, and paginate (`5/10/20/50`).
4. **Create Employee (`/employees/new`):** Submits `EmployeeForm` → `POST /api/employees` → `201 Created` → navigates to `/employees` or details. Failure (duplicate code/email) returns `409 Conflict` shown in `.alert-error`.
5. **Edit Employee (`/employees/:id/edit`):** Updates fields/status/manager → `PUT /api/employees/{id}` → `204 NoContent`.
6. **View Employee Details (`/employees/:id`):** `GET /api/employees/{id}` displays full profile, manager, and direct reports.
7. **Soft-Delete Employee:** Click **Delete** on `/employees` → `ConfirmDialog` opens → `DELETE /api/employees/{id}` → sets `IsDeleted = 1`, `DeletedAt = UtcNow`. Fails with `409 Conflict` if the employee still has active direct reports.
8. **Department & Designation Management (`/departments`, `/designations`):** Full Create, Edit, View Details (including employees in that dept/designation), and Deactivate (`DELETE` sets `IsActive = 0`).
9. **My Leaves (`/leaves/my`):** If Admin's `User` has an `EmployeeId`, Admin can apply for/view/cancel their own leaves. If `EmployeeId` is `NULL` (e.g., pure system `admin`), backend returns `400 BadRequest` (`"Your user account is not linked to an employee record."`).
10. **Team Leaves (`/leaves/team`):** Admin sees leaves of their direct reports (`GET /api/leaves/team`). Admin can approve/reject pending requests as a **fallback approver** (`PUT /api/leaves/{id}/approve` or `/reject`), **except their own leave** (`403 Forbidden`).
11. **All Leaves (`/leaves/all`):** Admin sees company-wide leaves (`GET /api/leaves`) and summary cards (`GET /api/leaves/summary`), including historical leaves of soft-deleted employees.
12. **My Attendance (`/attendance/my`):** If linked to an `Employee`, Admin can Check In, Check Out, and view own attendance history.
13. **Team Attendance (`/attendance/team`):** Admin views direct reports' attendance (`GET /api/attendance/team`, read-only).
14. **All Attendance (`/attendance/all`):** Admin views 5 summary cards (`GET /api/attendance/summary?date=...`) and company-wide read-only attendance table (`GET /api/attendance`), including soft-deleted employee history.

---

## SECTION 4 – Employee Complete Workflow

1. **Receive Credentials & Open App:** Employee receives username/email + password and opens `http://localhost:4200/login`.
2. **Login:** Enters credentials → `POST /api/auth/login` → redirected to `/dashboard`.
3. **How Backend Identifies Employee:** Every protected request carries `UserId` in the JWT `sub`/`NameIdentifier` claim. Services call `User.GetRequiredUserId()`, load `Users` from SQL Server, and read `Users.EmployeeId`.
4. **Employee Dashboard (`/dashboard`):** Renders `EmployeeDashboard` (`GET /api/dashboard/employee`) showing Employee Code, Name, Work Email, Phone, Department, Designation, Manager Name, Status, Date of Joining, and Date of Birth.
5. **Own Profile (`/employees/:id`):** Clicking **My Profile** in the sidebar navigates to `/employees/{ownEmployeeId}`. `selfOrManagementGuard` allows access only to their own ID.
6. **Leave History & Applying (`/leaves/my`):**
   - Loads personal summary cards (calculated from loaded records) and paginated leave table (`GET /api/leaves/my`).
   - Click **+ Apply for Leave** → modal opens (`LeaveType`, `StartDate`, `EndDate`, `Reason`).
   - *Validation:* All fields required; `StartDate >= Today`; `EndDate >= StartDate`; `Reason` non-whitespace (<= 1000 chars). Client does **not** send `EmployeeId`, `Status`, or `TotalDays`.
   - *API:* `POST /api/leaves` → `201 Created` (`Status = Pending`). Overlapping `Pending`/`Approved` dates return `409 Conflict`.
7. **Viewing Statuses & Cancelling (`/leaves/my`):**
   - Filter by `Status` (`Pending`, `Approved`, `Rejected`, `Cancelled`) or `LeaveType`.
   - Click **Cancel** on an eligible `Pending` request (`StartDate > Today`) → `ConfirmDialog` → `PUT /api/leaves/{id}/cancel` → status becomes `Cancelled`.
8. **Daily Attendance (`/attendance/my`):**
   - **Today's Attendance Card** loads `GET /api/attendance/my?fromDate=<todayIST>&toDate=<todayIST>&pageNumber=1&pageSize=1`.
   - **Check In:** Enter optional remarks (<= 500 chars) → click **Check In** → `POST /api/attendance/check-in` → `201 Created` (`Status = Present`, `CheckInAt = UtcNow`, `AttendanceDate = Asia/Kolkata date`). Duplicate check-in returns `409 Conflict`.
   - **Check Out:** Later that day, click **Check Out** → `PUT /api/attendance/check-out` → `200 OK`. Server computes `TotalWorkingMinutes` (`>= 240` → `Present`, `< 240` → `HalfDay`).
   - **History Table:** Filter by `From Date`, `To Date`, `Status`, paginate (`5/10/20/50`), all UTC times displayed in `Asia/Kolkata` (IST).
9. **Unauthorized Access Attempt:** If Employee manually enters `/employees`, `/employees/<otherId>`, `/departments`, `/leaves/team`, `/leaves/all`, `/attendance/team`, or `/attendance/all` in the URL bar, `roleGuard` / `selfOrManagementGuard` redirects to `/dashboard`. Direct API calls return `403 Forbidden` (or `404 NotFound` on out-of-scope IDs).

---

## SECTION 5 – Manager Complete Workflow

1. **Login & Dashboard (`/dashboard`):** Manager logs in → sees `ManagerDashboard` (`GET /api/dashboard/manager`) with direct-report counts (`TeamSize`, `ActiveTeamMembers`, `OnLeaveTeamMembers`, etc.), team table, and recent team joiners.
2. **How Direct Reports Work:** Backend queries `Employees.Where(e => !e.IsDeleted && e.ManagerId == managerEmployeeId)`. If an employee's `ManagerId` is reassigned in Employee Edit, team visibility in Dashboard, Employees, Team Leaves, and Team Attendance updates immediately on next load.
3. **Employee Pages (`/employees`):** Manager can view list and details of their direct reports and self (read-only; no Add/Edit/Delete buttons).
4. **My Leaves (`/leaves/my`):** Manager applies for and tracks their own leaves just like an Employee.
5. **Team Leaves (`/leaves/team`):**
   - Lists direct reports' leave requests (`GET /api/leaves/team`). Filter by Status, Leave Type, Search, Sort, Paginate.
   - Click **View** → `LeaveDetailsModal` (`GET /api/leaves/{id}`).
   - Click **Approve** → confirmation modal (optional comments) → `PUT /api/leaves/{id}/approve` → `200 OK` (checks approved overlap + `RowVersion`).
   - Click **Reject** → confirmation modal (**comments required**, else blocked) → `PUT /api/leaves/{id}/reject` → `200 OK`.
   - **Self-approval blocked:** Manager cannot approve/reject their own leave (`403 Forbidden`).
6. **My Attendance (`/attendance/my`):** Manager checks in/out for themselves.
7. **Team Attendance (`/attendance/team`):** Manager views direct reports' attendance (`GET /api/attendance/team`) with search, status/department/date filters, sorting, pagination, and **View** modal (`AttendanceDetailsModal`). Read-only: no check-in/out/edit/delete controls.
8. **Out-of-Scope Employee:** Requesting a non-direct-report's leave or attendance by ID returns `404 NotFound` so Managers cannot probe other teams' IDs.

---

## SECTION 6 – HR Complete Workflow

1. **Login & Dashboard (`/dashboard`):** HR logs in → sees `HrDashboard` (company-wide employee, department, designation, and recent hire stats).
2. **Employee, Department & Designation Management:** HR has full CRUD + soft-delete/deactivation permissions on `/employees`, `/departments`, and `/designations`.
3. **My Leaves (`/leaves/my`) & My Attendance (`/attendance/my`):** HR manages their own personal leaves and attendance (requires linked `EmployeeId`).
4. **All Leaves (`/leaves/all`):**
   - HR views company-wide leave summary cards (`GET /api/leaves/summary`) and all leave requests (`GET /api/leaves`), including historical leaves of soft-deleted employees.
   - **Read-Only:** HR has **no** Approve or Reject buttons. Team Leaves is hidden from HR's sidebar.
5. **All Attendance (`/attendance/all`):**
   - HR views 5 summary cards (`GET /api/attendance/summary?date=...`, with date picker) and company-wide attendance table (`GET /api/attendance`), including soft-deleted employee history.
   - **Read-Only:** HR cannot check in/out for other employees or edit/delete attendance records.
6. **What HR Cannot Do:** Cannot approve/reject leave requests (`403 Forbidden`), cannot access `/attendance/team` (`403`), and cannot modify another employee's attendance.

---

## SECTION 7 – How All Four Roles Are Connected

### Role Interaction Matrix

| Workflow | Admin | HR | Manager | Employee |
| --- | --- | --- | --- | --- |
| **Company Structure (Dept / Desig / Employees)** | Creates & maintains | Creates & maintains | Views own + direct reports | Views own profile only |
| **User Accounts & Roles** | Direct SQL / Dev Seeder | Direct SQL / Dev Seeder | None | Uses provided credentials |
| **Leave Application** | Own (if linked Employee) | Own (if linked Employee) | Own | Own |
| **Leave Approval / Rejection** | Fallback for any (not own) | **Read-only (Cannot approve)** | Direct reports (not own) | None |
| **Leave Monitoring** | Own + Team + All | Own + All (Company-wide) | Own + Team (Direct reports) | Own only |
| **Attendance Marking** | Own (if linked Employee) | Own (if linked Employee) | Own | Own |
| **Attendance Monitoring** | Own + Team + All + Summary | Own + All + Summary (Read-only) | Own + Team (Direct reports) | Own only |

```mermaid
flowchart TD
    Admin["Admin"] -->|"1. Creates Depts, Desig, Employees & ManagerId"| Org["Org Structure"]
    SQL["SQL Server / Dev Seeder"] -->|"2. Links Users + Roles to Employees"| Auth["Auth & RBAC"]
    Emp["Employee"] -->|"3. Applies Leave / Marks Attendance"| Ops["Daily Operations"]
    Mgr["Manager"] -->|"4. Approves/Rejects Leave & Views Team Attendance (ManagerId)"| Ops
    Admin -->|"5. Fallback Leave Approval"| Ops
    HR["HR"] -->|"6. Monitors All Leaves & All Attendance (Read-Only)"| Ops
```

---

## SECTION 8 – Complete Real-World Scenarios

### Scenario 1: Admin Creates a Department, Designation & Employee
- **Preconditions:** Logged in as `Admin` on `/dashboard`.
- **Steps:**
  1. Go to **Departments** (`/departments`) → **+ Add Department** → enter `Engineering`, `ENG`, `Active = true` → **Save**.
  2. Go to **Designations** (`/designations`) → **+ Add Designation** → enter `Software Engineer`, `SWE`, `Level = 2`, `Active = true` → **Save**.
  3. Go to **Employees** (`/employees`) → **+ Add Employee** → enter `EMP-101`, name, unique work email, joining date, select `Engineering` + `Software Engineer`, select an active Manager, `Status = Active` → **Save**.
- **Expected UI / API / DB:** `POST /api/departments` (`201`), `POST /api/designations` (`201`), `POST /api/employees` (`201`); rows inserted in `Departments`, `Designations`, `Employees`.
- **Negative Case:** Reuse `EMP-101` or same email → `409 Conflict` inline error.

### Scenario 2: Linking an Employee User Account
- **Preconditions:** Active `Employee` record exists without a linked `User`.
- **Steps:**
  1. *Dev Seeder option:* Restart API in `Development`; `DevelopmentEmployeeAccountSeeder` creates `employee.test` linked to the first unlinked active `Employee` with role `Employee`.
  2. *Manual SQL option:* Insert row in `Users` (`EmployeeId = <EmpId>`, `IsActive = 1`, `PasswordHasher<User>` hash) and `UserRoles` (`RoleId = Employee Role Id`).
- **Expected DB:** `Users.EmployeeId` points to `Employees.Id`; `UserRoles` links user to `Employee` role.

### Scenario 3: Employee Logs In & Views Own Profile
- **Role:** `Employee` | **Preconditions:** Active user linked to `Employee` ID `X`.
- **Steps:** Log in at `/login` → view `/dashboard` (`EmployeeDashboard`) → click **My Profile** (`/employees/X`).
- **Expected:** `GET /api/dashboard/employee` (`200`), `GET /api/employees/X` (`200`).
- **Negative Case:** Navigate to `/employees/<otherId>` → `selfOrManagementGuard` redirects to `/dashboard`; direct API returns `404`.

### Scenario 4: Employee Applies for Annual Leave
- **Role:** `Employee` | **Navigation:** **My Leaves** (`/leaves/my`).
- **Steps:** Click **+ Apply for Leave** → select `Annual`, `StartDate` = tomorrow, `EndDate` = +2 days, `Reason` = `"Family trip"` → **Submit**.
- **Expected:** `POST /api/leaves` (`201`), `TotalDays = 3`, `Status = Pending`, row inserted in `LeaveRequests`.
- **Negative Case:** Submit overlapping dates → `409 Conflict`.

### Scenario 5: Manager Approves Employee's Leave
- **Role:** `Manager` (assigned as Employee's `ManagerId`) | **Navigation:** **Team Leaves** (`/leaves/team`).
- **Steps:** Locate Employee's `Pending` request → click **Approve** → optionally add comments → **Confirm**.
- **Expected:** `PUT /api/leaves/{id}/approve` (`200`), `LeaveRequests.Status = 2` (`Approved`), `ReviewedBy = ManagerUserId`, `ReviewedAt = UtcNow`.
- **Negative Case:** Manager tries to approve own leave via API → `403 Forbidden`.

### Scenario 6: Employee Verifies Approved Status
- **Role:** `Employee` | **Navigation:** **My Leaves** (`/leaves/my`).
- **Steps:** Refresh `/leaves/my` → click **View** on the request.
- **Expected:** Green `Approved` badge, `TotalDays = 3`, reviewer name and timestamp visible; **Cancel** button is hidden.

### Scenario 7: Manager Rejects Leave With Comments
- **Role:** `Manager` | **Navigation:** **Team Leaves** (`/leaves/team`).
- **Steps:** Click **Reject** on a `Pending` direct report leave → try submitting empty comments (blocked by validation) → enter `"Project deadline"` → **Confirm**.
- **Expected:** `PUT /api/leaves/{id}/reject` (`200`), `LeaveRequests.Status = 3` (`Rejected`), `ReviewerComments = "Project deadline"`.

### Scenario 8: Employee Cancels Eligible Pending Leave
- **Role:** `Employee` | **Navigation:** **My Leaves** (`/leaves/my`).
- **Steps:** On a `Pending` leave with `StartDate > Today`, click **Cancel** → confirm in `ConfirmDialog`.
- **Expected:** `PUT /api/leaves/{id}/cancel` (`200`), `LeaveRequests.Status = 4` (`Cancelled`).
- **Negative Case:** Attempt to cancel an `Approved` leave → `409 Conflict`.

### Scenario 9: Employee Checks In & Checks Out
- **Role:** `Employee` | **Navigation:** **My Attendance** (`/attendance/my`).
- **Steps:** Enter optional remarks `"Morning shift"` → click **Check In** → verify card switches to `Checked In` with IST time → later click **Check Out**.
- **Expected:** `POST /api/attendance/check-in` (`201`, `Status = Present`), `PUT /api/attendance/check-out` (`200`, `TotalWorkingMinutes` calculated; `< 240` → `HalfDay`, `>= 240` → `Present`), saved in `Attendances`.
- **Negative Case:** Second check-in same day → `409 Conflict`.

### Scenario 10: Manager Views Team Attendance
- **Role:** `Manager` | **Navigation:** **Team Attendance** (`/attendance/team`).
- **Steps:** Search by employee code/name, filter by Status/Department/Date, sort by `Working Hours`, click **View**.
- **Expected:** `GET /api/attendance/team` (`200`) shows direct reports only; `GET /api/attendance/{id}` (`200`) opens `AttendanceDetailsModal`; zero edit/check-in buttons.
- **Negative Case:** Request non-direct-report ID via API → `404 NotFound`.

### Scenario 11: HR Views Company-Wide Leave & Attendance
- **Role:** `HR` | **Navigation:** **All Leaves** (`/leaves/all`) and **All Attendance** (`/attendance/all`).
- **Steps:** Open `/leaves/all` → inspect summary & table (including soft-deleted employee records). Open `/attendance/all` → change **Summary Date** → inspect 5 summary cards & table.
- **Expected:** `GET /api/leaves`, `/api/leaves/summary`, `/api/attendance`, `/api/attendance/summary` all `200 OK`; HR has **no** Approve/Reject/Edit/Check-In buttons.

### Scenario 12: Admin Fallback Leave Approval
- **Role:** `Admin` | **Navigation:** **Team Leaves** (`/leaves/team`) or Swagger `PUT /api/leaves/{id}/approve`.
- **Steps:** Admin approves a direct report's (or via API, any non-self employee's) pending leave when Manager is unavailable.
- **Expected:** `200 OK`, `LeaveRequests.Status = Approved`, `ReviewedBy = AdminUserId`.

---

## SECTION 9 – Exact Manual Testing Checklist

*(Leave **Actual Result** and **Pass/Fail** blank until executed.)*

| ID | Role | Module | Preconditions | Steps | Expected Result | Actual Result | Pass/Fail | Notes |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| **MT-01** | Admin | Auth | Seeded Admin | Log in at `/login` | `200 OK`, `/dashboard` (`AdminDashboard`) | | | |
| **MT-02** | All | Auth | On `/login` | Submit wrong password 6x in 1 min | 5x `401`, 6th `429 Too Many Requests` | | | |
| **MT-03** | Employee | Auth/JWT | Valid refresh token | Wait/expire JWT, call `/attendance/my` | Auto `POST /api/auth/refresh` + retry `200 OK` | | | |
| **MT-04** | Admin | Dept/Desig | Logged in as Admin | Create Dept & Desig, test duplicate Code | Create `201`, duplicate `409 Conflict` | | | |
| **MT-05** | HR | Employee | Active Dept & Desig | Create Employee, Edit, Soft-Delete | `201`, `204`, `204`; hidden from `/employees` | | | |
| **MT-06** | Admin | Employee | A manages B | Set A's Manager = B | `400` Circular hierarchy blocked | | | |
| **MT-07** | Employee | RBAC | Employee ID `X` | Visit `/employees`, `/employees/999` | Redirected to `/dashboard`; API `403`/`404` | | | |
| **MT-08** | Employee | Leave | Active Employee | Apply valid leave on `/leaves/my` | `201`, `Pending`, server `TotalDays` | | | |
| **MT-09** | Employee | Leave | Existing Pending leave | Apply overlapping dates | `409 Conflict` | | | |
| **MT-10** | Employee | Leave | Future Pending leave | Click Cancel → Confirm | `200`, `Status = Cancelled` | | | |
| **MT-11** | Manager | Leave | Direct report Pending leave | Reject empty comment, then with comment | Empty blocked; valid `200 Rejected` | | | |
| **MT-12** | Manager | Leave | Own Pending leave | Call `PUT /api/leaves/{ownId}/approve` | `403 Forbidden` (no self-approval) | | | |
| **MT-13** | HR | Leave | Leaves exist | Open `/leaves/all` & `/leaves/team` | `/all` read-only (`200`); `/team` blocked | | | |
| **MT-14** | Employee | Attendance | No record today (IST) | Click Check In, then Check Out | `201` Checked In; `200` Checked Out (`HalfDay`/`Present`) | | | |
| **MT-15** | Employee | Attendance | Already checked in | Send 2nd `POST /api/attendance/check-in` | `409 Conflict` | | | |
| **MT-16** | Employee | Attendance | Checked in | Send 2 simultaneous Check-Ins (API) | 1x `201`, 1x `409 Conflict` | | | |
| **MT-17** | Manager | Attendance | Direct report + other emp | Open `/attendance/team`, test filters/sort/View | Direct reports only; other ID API → `404` | | | |
| **MT-18** | HR | Attendance | Soft-deleted emp record | Open `/attendance/all`, change Summary Date | 5 summary cards + deleted emp history visible | | | |
| **MT-19** | Admin | Attendance | Active | Open `/attendance/all` & `/attendance/team` | Read-only views load (`200 OK`) | | | |
| **MT-20** | Employee | Attendance | `ToDate < FromDate` | Select invalid date range on `/attendance/my` | Inline error shown; no broken API call | | | |

---

## SECTION 10 – How to Test in the Correct Order

Follow this exact sequence to avoid false failures:
1. **Start SQL Server & Verify Database:** Confirm SQL Server is running and `EMDb` is accessible.
2. **Apply Pending Migration:** In Visual Studio Package Manager Console, run `Add-Migration AddAttendanceManagement -Project EmployeeManagement.DataAccess -StartupProject EmployeeManagement.API` and `Update-Database -Project EmployeeManagement.DataAccess -StartupProject EmployeeManagement.API`. Verify `Attendances` table exists.
3. **Start .NET API:** Run `dotnet run --project EmployeeManagement.API --launch-profile https` (`https://localhost:7011`). Confirm no `Jwt:SecretKey` startup error.
4. **Open Swagger (`https://localhost:7011/swagger`):** Confirm all 7 controllers (`Auth`, `Employees`, `Departments`, `Designations`, `Dashboard`, `Leaves`, `Attendances`) appear.
5. **Start Angular (`npm start` in `EmployeeManagement.UI`):** Open `http://localhost:4200`.
6. **Login as Admin:** Verify `AdminDashboard` loads.
7. **Verify Company Setup:** Create/verify Departments, Designations, and Employees (including `ManagerId` assignments).
8. **Verify Employee/Manager/HR Accounts:** Confirm `Users` + `UserRoles` + `EmployeeId` links exist in SQL Server.
9. **Login as Employee:** Verify `EmployeeDashboard` and **My Profile** (`/employees/{ownId}`).
10. **Test Leave Workflow (Employee):** Apply, test overlap `409`, and test Cancel.
11. **Login as Manager:** Verify `ManagerDashboard`, **Team Leaves** (approve/reject), and **Team Attendance** scope.
12. **Login as HR:** Verify `HrDashboard`, Employee/Dept/Desig CRUD, and read-only **All Leaves** + **All Attendance** + Summary cards.
13. **Test Attendance Workflow (Employee):** Check-in, duplicate check-in `409`, check-out, `TotalWorkingMinutes`, and IST display.
14. **Verify SQL Server Tables:** Inspect `Employees`, `LeaveRequests`, `Attendances`, and `RefreshTokens` in SSMS.
15. **Test Unauthorized & Error Scenarios:** Test `401`, `403`, `404` out-of-scope IDs, `409` concurrency, and `429` login rate limit.

---

## SECTION 11 – Troubleshooting

| Issue | Likely Cause | Solution |
| --- | --- | --- |
| **Invalid login** | Wrong username/email/password, `IsActive = 0`, or rate limit (`429`) | Verify `Users.IsActive = 1` in SQL Server; wait 1 min if `429`. |
| **User has no linked Employee record** | `Users.EmployeeId` is `NULL` (common for pure `admin` account) | Link `Users.EmployeeId` to an active `Employees.Id` to test Leave/Attendance self-service. |
| **Employee does not see My Leaves / My Attendance** | Missing `EmployeeId` link, or `Employee.IsDeleted = 1` | Check `Users.EmployeeId` and `Employees.IsDeleted = 0`. |
| **Manager sees no team members** | No active employees have `Employees.ManagerId = <ManagerEmpId>` | Edit employees in `/employees` and assign the Manager. |
| **Manager cannot approve leave** | Leave belongs to Manager (`403` self-approval), or employee is not a direct report (`404`) | Approve with a different Manager or Admin; verify `ManagerId`. |
| **HR cannot access Team Leaves** | Intentional RBAC rule: `roleGuard` restricts `/leaves/team` to `Admin, Manager` | HR should use `/leaves/all` (company-wide read-only). |
| **Attendance duplicate check-in (`409`)** | Employee already has an `Attendances` row for today's `Asia/Kolkata` date | Expected behavior; use **Check Out** instead. |
| **Attendance check-out fails** | No check-in today (`400`), already checked out (`409`), or `UtcNow <= CheckInAt` (`400`) | Check in first; verify only one check-out per day. |
| **`401 Unauthorized`** | Expired/missing JWT and invalid/revoked refresh token | Sign in again at `/login`. |
| **`403 Forbidden`** | Role lacks permission (e.g., HR calling `/approve` or Employee calling `/employees`) | Expected RBAC enforcement; test with authorized role. |
| **`404 Not Found`** | Record doesn't exist **or** out-of-scope ID for Employee/Manager | Expected anti-enumeration behavior. |
| **`409 Conflict`** | Duplicate Code/Email/Check-In, overlapping leave, or `RowVersion` concurrency | Refresh the page and retry with current data. |
| **Angular API / CORS error (`status === 0`)** | Backend not running on `https://localhost:7011`, untrusted dev cert, or CORS mismatch | Run `dotnet dev-certs https --trust`, start API with `--launch-profile https`, check `appsettings.Development.json`. |
| **Database migration / `Invalid object name 'Attendances'`** | `AddAttendanceManagement` migration not generated/applied | Run `Add-Migration AddAttendanceManagement` and `Update-Database` in PMC. |

---

## SECTION 12 – Final Quick Reference

| Role | Login | Dashboard | Employee Access | Leave Access | Attendance Access | Main Restrictions |
| --- | --- | --- | --- | --- | --- | --- |
| **Admin** | `/login` | Org KPIs & Summaries | Full CRUD + Soft Delete | My, Team (Direct Reports), All, Fallback Approve/Reject | My, Team (Direct Reports), All + Summary | Cannot approve own leave |
| **HR** | `/login` | Org KPIs & Summaries | Full CRUD + Soft Delete | My, All (Read-only) | My, All + Summary (Read-only) | Cannot approve/reject leaves; cannot edit others' attendance |
| **Manager** | `/login` | Direct Reports Summary | Read-only (Self + Direct Reports) | My, Team (Approve/Reject Direct Reports) | My, Team (Direct Reports, Read-only) | Cannot approve own leave; cannot see other teams |
| **Employee** | `/login` | Own Profile Summary | Own Profile only (`/employees/:id`) | My (Apply & Cancel Pending) | My (Check-In, Check-Out, History) | No access to other employees, Team, or All pages |

### End-to-End Lifecycle Diagram

```mermaid
flowchart LR
    A["1. Admin Setup (Depts, Desig, Employees, ManagerId)"] --> B["2. SQL / Dev Seeder (Users + Roles + EmployeeId)"]
    B --> C["3. Employee Daily Use (Check-In/Out, Apply Leave)"]
    C --> D["4. Manager Review (Approve/Reject Leave, View Team Attendance)"]
    D --> E["5. HR & Admin Oversight (All Leaves, All Attendance, Summary)"]
```

# Employee Time Tracking and Productivity Monitoring System

A fully functional enterprise-grade workforce management application built with ASP.NET Core 8 MVC, Entity Framework Core 8, SQLite and Bootstrap 5.

---

## Project Objectives

- Track employee attendance (check-in / check-out) with duplicate prevention and late-arrival detection.
- Monitor browser-based productivity (Active / Idle / Away) without capturing keystrokes, screenshots or clipboard data.
- Provide role-specific dashboards with real-time statistics and Chart.js visualisations.
- Generate filterable attendance, work-hours and activity reports with CSV export.
- Secure every operation with ASP.NET Core Identity and role-based authorisation.

---

## Technology Stack

| Layer        | Technology                                      |
|--------------|-------------------------------------------------|
| Framework    | ASP.NET Core 8 MVC                              |
| Language     | C# 12                                           |
| ORM          | Entity Framework Core 8                         |
| Database     | SQLite (`employee_tracking.db`)                 |
| Auth         | ASP.NET Core Identity 8                         |
| UI           | Bootstrap 5 + Bootstrap Icons                   |
| Charts       | Chart.js 4                                      |
| CSV Export   | CsvHelper 33                                    |
| Runtime      | .NET 8 (rolls forward to .NET 11 if 8 is absent)|

---

## Architecture

```
Request → Controller (Authorize) → Service → ApplicationDbContext → SQLite
                ↓
           ViewModel → Razor View (Bootstrap 5 + Chart.js)
```

- **Controllers** are thin — all business logic lives in scoped services.
- **Services** are injected via interfaces, making them independently testable.
- **DbInitializer** runs `EnsureCreated` on first launch and seeds all roles, users and sample data automatically.
- All database operations are `async`/`await`.
- Server-side IDOR protection: employees can only access their own records.

---

## Features

### Authentication & Roles
| Role     | Permissions |
|----------|-------------|
| Admin    | Full access — employees, departments, all attendance, all reports, audit log |
| Manager  | View & manage assigned team attendance and reports |
| Employee | Own profile, own attendance, own activity, own reports |

### Modules
- **Employee Management** — CRUD with search, department filter, status filter, pagination
- **Attendance** — Check-in/check-out, late-arrival detection, 30-day history
- **Activity Tracking** — Browser heartbeat every 30 s, Active/Idle/Away states, timeline
- **Admin Dashboard** — 8 KPI cards, weekly attendance bar chart, Active/Idle line chart, department doughnut chart
- **Manager Dashboard** — Team KPIs, team attendance table
- **Employee Dashboard** — Personal KPIs, quick actions
- **Reports** — Attendance, Work Hours, Activity; date/dept/employee filters; CSV export
- **Departments** — CRUD (Admin only)

---

## Database Design

```
Departments  ─┐
              ├──< Employees >──< Attendances
              │               ├──< WorkSessions >──< ActivityLogs
              │               └──< LeaveRequests
AspNetUsers ──┘  (1-to-1 via UserId)
AspNetRoles
AuditLogs
```

Key constraints:
- Unique index on `Employees.Email`
- Composite unique index on `(EmployeeId, AttendanceDate)` — prevents duplicate check-ins
- Self-referencing FK on `Employees.ManagerId`
- All timestamps stored in UTC

---

## Setup & Running

### Prerequisites
- .NET 8 SDK **or** any SDK that can target `net8.0` (e.g. .NET 11 SDK — already on this machine)
- No database server required

### 1 — Clone / open the project
```
cd c:\Users\91965\Desktop\assignment\EmployeeTrackingSystem
```

### 2 — Restore packages
```
dotnet restore
```

### 3 — Build
```
dotnet build
```

### 4 — Run
```powershell
$env:DOTNET_ROLL_FORWARD = "Major"
dotnet run --launch-profile http
```

> `DOTNET_ROLL_FORWARD=Major` is needed only when the installed `Microsoft.AspNetCore.App 8.x` runtime is absent (e.g. only .NET 11 runtime is present). The app targets `net8.0` and runs on 11.0 via roll-forward.

On first launch the app will automatically:
1. Create `employee_tracking.db`
2. Build the full schema via `EnsureCreated`
3. Seed all roles, users, departments, attendance records, work sessions and activity logs

### 5 — Open in browser
```
http://localhost:5033
```

---

## Demo Credentials

| Role     | Email                  | Password        |
|----------|------------------------|-----------------|
| Admin    | admin@ets.local        | Admin@12345     |
| Manager  | manager1@ets.local     | Manager@12345   |
| Manager  | manager2@ets.local     | Manager@12345   |
| Employee | emp1@ets.local         | Employee@12345  |
| Employee | emp2@ets.local         | Employee@12345  |
| Employee | emp3@ets.local         | Employee@12345  |
| Employee | emp4@ets.local         | Employee@12345  |
| Employee | emp5@ets.local         | Employee@12345  |

---

## How Activity Tracking Works

1. When an employee checks in, a **WorkSession** is opened in the database.
2. The browser runs a JavaScript monitor that detects:
   - Mouse movement, clicks and scrolling
   - Keyboard key-down events (keystroke count only — no content captured)
   - Browser tab visibility changes (`visibilitychange` event)
3. Every **30 seconds** the browser sends a `POST /Activity/Heartbeat` with the current state (`Active`, `Idle` or `Away`).
4. The server records the transition in `ActivityLogs`, computing durations from server-side timestamps. Client-submitted durations are never trusted.
5. If no interaction is detected for **5 minutes** (configurable via `ActivityTracking:IdleThresholdMinutes`), the client reports `Idle`.
6. Employees can manually click **Mark Away** when stepping away from their desk.
7. When the employee checks out the WorkSession is closed.

**Limitation:** This is browser-scoped monitoring. It detects activity within the web application only — it cannot detect activity in other applications or OS-level idle state.

---

## Configuration

| Key | Default | Purpose |
|-----|---------|---------|
| `ConnectionStrings:DefaultConnection` | `Data Source=employee_tracking.db` | SQLite file path |
| `AdminSeed:Email` | `admin@ets.local` | Seeded admin email |
| `AdminSeed:Password` | `Admin@12345` | Seeded admin password |
| `ActivityTracking:IdleThresholdMinutes` | `5` | Minutes before Idle state |

---

## Project Structure

```
EmployeeTrackingSystem/
├── Controllers/
│   ├── AccountController.cs      ← Login, Logout, AccessDenied
│   ├── ActivityController.cs     ← Heartbeat endpoint, summary
│   ├── AttendanceController.cs   ← CheckIn, CheckOut, All
│   ├── DashboardController.cs    ← Admin / Manager / Employee
│   ├── DepartmentsController.cs  ← CRUD (Admin only)
│   ├── EmployeesController.cs    ← CRUD with IDOR protection
│   ├── HomeController.cs         ← Redirect to dashboard
│   └── ReportsController.cs      ← Attendance, WorkHours, Activity, CSV
├── Data/
│   ├── ApplicationDbContext.cs   ← Identity + domain DbSets + Fluent API
│   └── DbInitializer.cs          ← EnsureCreated + seed on startup
├── Migrations/                   ← EF Core migration files
├── Models/                       ← Domain entities + ApplicationUser
├── Services/                     ← Interfaces + implementations
├── ViewModels/                   ← Strongly-typed view models
├── Views/                        ← Razor views (Bootstrap 5)
├── wwwroot/css/site.css          ← Custom enterprise styles
├── wwwroot/js/site.js            ← Sidebar, tooltips, auto-dismiss alerts
├── appsettings.json
└── Program.cs                    ← DI, Identity, middleware pipeline
```

---

## Known Limitations

1. **Browser-only activity tracking** — cannot monitor activity in other desktop applications.
2. **No HTTPS certificate** — runs on HTTP locally. Add a dev cert with `dotnet dev-certs https --trust` for HTTPS.
3. **No email confirmation** — `EmailConfirmed = true` is set on seed. Add an SMTP provider for production.
4. **Roll-forward required** — this machine has only the .NET 11 SDK. Set `DOTNET_ROLL_FORWARD=Major` before running.
5. **Leave management** — `LeaveRequest` model and DB table are in place; the UI module is scaffolded for a future sprint.

---

## Testing

```powershell
# 1. Build
dotnet build

# 2. Run
$env:DOTNET_ROLL_FORWARD = "Major"
dotnet run --launch-profile http

# 3. Open http://localhost:5033
# 4. Log in as admin@ets.local / Admin@12345
# 5. Verify: Dashboard KPIs show 7 employees, charts render
# 6. Log out, log in as emp1@ets.local / Employee@12345
# 7. Check In → verify status changes to "Checked in"
# 8. Visit Activity page → verify heartbeat fires every 30 s
# 9. Check Out → verify checkout time recorded
# 10. Log in as manager1@ets.local / Manager@12345
# 11. Verify team dashboard shows only Alice + Bob
# 12. Reports → Attendance → Export CSV → verify file downloads
```

---

*Built for academic/college enterprise software assignment — .NET 8 · C# · ASP.NET Core MVC · EF Core 8 · SQLite · Bootstrap 5*

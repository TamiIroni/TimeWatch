# TimeClock System

A full-stack employee time clock application built with **React + ASP.NET Core + SQL Server**.

## Tech Stack

| Layer | Technology |
|---|---|
| Frontend | React 19, Vite, TypeScript, TanStack Query, Axios |
| Backend | ASP.NET Core 9, Entity Framework Core 9 |
| Database | Microsoft SQL Server |
| Auth | JWT (15-min) + HttpOnly refresh token (7-day) |
| Time API | timeapi.io → worldtimeapi.org (waterfall fallback) |

## Key Design Decisions

- **All timestamps come from an external API (Europe/Zurich timezone)** — never from browser or server clock
- **Backend proxies the time API** — frontend never fetches time directly, preventing client-side tampering
- **If both APIs fail → HTTP 503** — the system never silently falls back to server time
- **Filtered unique index** on DB prevents race conditions on double-tap Clock In

## Prerequisites

- .NET 9 SDK
- Node.js 18+
- SQL Server (LocalDB or full instance)

## Quick Start

### 1. Backend

```bash
cd backend/TimeClock.API

# Set connection string (or edit appsettings.json)
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost;Database=TimeClockDb;Trusted_Connection=True;TrustServerCertificate=True;"

# Run (auto-migrates and seeds on startup)
dotnet run
# → https://localhost:7xxx / http://localhost:5000
```

Swagger UI: `http://localhost:5000/swagger`

### 2. Frontend

```bash
cd frontend/timeclock-frontend
npm install
npm run dev
# → http://localhost:5173
```

### Demo Accounts

| Role | Email | Password |
|---|---|---|
| Admin | alice@timeclock.demo | Admin123! |
| Admin | bob@timeclock.demo | Admin123! |
| Employee | carol@timeclock.demo | Employee123! |
| Employee | dave@timeclock.demo | Employee123! |
| Employee | eve@timeclock.demo | Employee123! |

## Features

### Employee
- **Clock In / Clock Out** — one click, timestamps from Zurich time API
- **Live clock** — Europe/Zurich time, polls API every 5s, interpolates locally at 1s
- **Shift progress ring** — SVG circle fills over 8h, turns amber → red on overtime
- **Shift history** — paginated, filterable by date range
- **Weekly/monthly summary** — total hours, shift count, average

### Admin
- **Live status dashboard** — see all employees' clock-in status with elapsed time, auto-refreshes every 30s
- **Force-close shifts** — close forgotten open shifts with a reason
- **Employee management** — create new employees with temporary passwords
- **All shifts view** — paginated, filterable, with CSV export

### System
- **Overnight shift auto-close** — background job at 03:00 Zurich time closes shifts open > 16h
- **Audit-safe** — all actions can be traced, force-close reason stored on shift
- **Race condition prevention** — DB-level filtered unique index + app-level check
- **Graceful API failure** — 503 returned if both time APIs are down (no silent fallback)

## API Endpoints

```
POST   /api/auth/login
POST   /api/auth/refresh
POST   /api/auth/logout

GET    /api/time/current

POST   /api/shifts/clock-in
POST   /api/shifts/clock-out
GET    /api/shifts/current
GET    /api/shifts/history
GET    /api/shifts/summary

GET    /api/admin/employees/status
GET    /api/admin/employees
POST   /api/admin/employees
POST   /api/admin/shifts/{id}/force-close
GET    /api/admin/shifts
GET    /api/admin/reports/export
```

## Project Structure

```
timeclock-system/
├── backend/TimeClock.API/
│   ├── Controllers/        AuthController, ShiftsController, TimeController, AdminController
│   ├── Services/           TimeService, ShiftService, AuthService, AdminService, ReportService
│   ├── Data/               AppDbContext, Entities, SeedData, Migrations
│   ├── DTOs/
│   ├── Middleware/         ExceptionHandlingMiddleware
│   ├── BackgroundJobs/     OvernightShiftCleanupJob
│   └── Helpers/            JwtHelper
└── frontend/timeclock-frontend/
    └── src/
        ├── api/            axiosInstance, authApi, shiftsApi, timeApi, adminApi
        ├── auth/           AuthContext, ProtectedRoute
        ├── hooks/          useCurrentTime, useShifts, useAdmin
        ├── pages/          Login, EmployeeDashboard, ShiftHistory, AdminDashboard, AdminEmployees, AdminShifts
        ├── components/     ClockWidget, LiveClock, ShiftProgressRing, EmployeeStatusGrid, ForceCloseModal
        ├── types/
        └── utils/          formatZurichTime, formatDuration, isOvernightShift
```

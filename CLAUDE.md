# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

Full-stack employee time-tracking (clock in/out) system. All timestamps come from external time APIs (Europe/Zurich timezone) — never from browser or server clock — to ensure auditable, tamper-proof records.

## Commands

### Backend (ASP.NET Core 9)
```bash
cd Tami/backend/TimeClock.API
dotnet run          # Starts API on http://localhost:5000, auto-migrates & seeds DB
dotnet build        # Build only
dotnet ef migrations add <Name>   # Add EF migration
```
Swagger UI: `http://localhost:5000/swagger`

### Frontend (React + Vite)
```bash
cd Tami/frontend/timeclock-frontend
npm install
npm run dev         # Dev server at http://localhost:5173
npm run build       # tsc -b && vite build
npm run lint        # ESLint
npm run preview     # Preview production build
```

## Architecture

### Backend (`Tami/backend/TimeClock.API/`)

**Time integrity** is the core constraint: `TimeService` fetches from `timeapi.io` (primary, 3s timeout) then `worldtimeapi.org` (fallback). If both fail → HTTP 503 (`TimeServiceUnavailableException`). No silent fallback to server time ever.

**Auth flow**: Login → BCrypt verify → JWT (15-min) + refresh token (7-day, HttpOnly cookie). Refresh rotates the token (old revoked). All protected endpoints use `[Authorize]`.

**Shift race condition prevention**: Filtered unique DB index on `(EmployeeId, Status='Open')` — only one open shift per employee at database level.

**Exception middleware** (`Middleware/ExceptionHandlingMiddleware.cs`) maps domain exceptions to HTTP codes:
- `TimeServiceUnavailableException` → 503
- `ShiftConflictException` → 409
- `UnauthorizedException` → 401
- `NotFoundException` → 404

**Background job** (`BackgroundJobs/OvernightShiftCleanupJob.cs`): Runs at 03:00 Zurich time, auto-closes shifts open > 16h.

### Frontend (`Tami/frontend/timeclock-frontend/src/`)

**Auth state**: React Context (`auth/AuthContext.tsx`) + localStorage for access token. `ProtectedRoute` enforces role-based access.

**Axios interceptor** (`api/axiosInstance.ts`): Auto-attaches JWT; on 401 queues requests and attempts refresh via HttpOnly cookie; logs out on permanent failure.

**Live clock** (`hooks/useCurrentTime.ts`): Fetches Zurich time from backend every 5s, interpolates locally every 1s to avoid hammering the API.

**Data fetching**: TanStack Query (React Query v5) throughout. Hooks in `hooks/` wrap all API calls with caching/refetch logic.

## Key Configuration

`appsettings.json`:
- `ConnectionStrings:DefaultConnection` — SQL Server
- `Jwt:Secret` — signing key (15-min access token, 7-day refresh)
- `AllowedOrigins` — CORS (default: `http://localhost:5173`)

## Demo Accounts (seeded by `Data/SeedData.cs`)

| Role | Email | Password |
|------|-------|----------|
| Admin | alice@timeclock.demo | Admin123! |
| Employee | carol@timeclock.demo | Employee123! |

# HRManagementSystem

[![CI](https://github.com/mhdababneh2020-hash/HRManagementSystem/actions/workflows/ci.yml/badge.svg)](https://github.com/mhdababneh2020-hash/HRManagementSystem/actions/workflows/ci.yml)

An ASP.NET Core 10 Web API for managing departments, employees, and leave requests, with JWT authentication, role-based authorization, and an invitation-token registration flow that prevents employee-identity takeover.

Built as a portfolio project with a focus on doing the fundamentals properly: layered architecture, real authorization rules, secure-by-default configuration, and a test suite that pins the security contract.

## Main Features

- **Department & employee management** — full CRUD, admin-only writes
- **Leave request workflow** — employees request leave; admins approve or reject; decisions are final
- **JWT authentication** with two roles (`Admin`, `Employee`) and ownership-based access control
- **Invitation-token registration** — accounts can only be created for employees explicitly invited by an admin
- **Fail-fast production configuration** — the app refuses to start in non-Development environments without an admin seed password and explicit CORS origins
- **69 unit tests** covering business logic, auth, and the authorization contract

## Tech Stack

| Layer | Technology |
|---|---|
| Framework | ASP.NET Core 10 (LTS) |
| Data access | Entity Framework Core 10 + SQL Server, code-first migrations |
| Authentication | JWT Bearer (`Microsoft.AspNetCore.Authentication.JwtBearer`) |
| Password hashing | BCrypt (`BCrypt.Net-Next`) |
| API documentation | Swagger / Swashbuckle with JWT Bearer support |
| Testing | xUnit, Moq, EF Core InMemory |
| Containerization | Docker (multi-stage build) |
| CI | GitHub Actions (build + tests on every push/PR) |

## Architecture

Classic layered service architecture — deliberately simple for the project's scale:

```
Controllers  →  Services (behind interfaces)  →  AppDbContext (EF Core)
     ↕                    ↕
   DTOs            Domain models
```

- **Controllers** handle HTTP concerns only: routing, status codes, claims, `[Authorize]` attributes.
- **Services** own all business rules and are registered via DI behind interfaces, which keeps them independently testable.
- **DTOs** with DataAnnotations validation form the API contract; EF entities never leave the service layer.
- **Entities:** `Department` 1—\* `Employee` 1—\* `LeaveRequest`, plus `User` for authentication (optionally linked to an employee).

## Security Highlights

- **Invitation-token registration** (see below) — closes the account-takeover hole that open self-registration would create
- **Token hygiene:** invitation tokens are 256-bit cryptographically random values; only a SHA-256 hash is stored, comparison is constant-time, tokens are single-use and expire after 7 days
- **Anti-enumeration:** all registration failures (unknown employee, wrong/expired token, mismatched email, already registered) return one identical generic message
- **BCrypt** password hashing with per-password salts
- **Two-level authorization:** declarative role gates (`[Authorize(Roles = "Admin")]`) plus imperative ownership checks (an employee can only read their own data)
- **The employee identity on a leave request always comes from the JWT**, never from the request body
- **Fail-fast configuration:** in non-Development environments the app throws at startup if `Seed:AdminPassword` (when seeding is needed) or `Cors:AllowedOrigins` is missing — no silent fallback to a default admin password or permissive CORS
- **No secrets in the repo or the Docker image:** `appsettings.json` is gitignored and dockerignored; configuration is supplied via environment variables
- **The authorization contract is pinned by tests:** reflection-based tests assert the `[Authorize]` role requirements per endpoint, so weakening one fails CI

## Authentication & Roles

| Action | Admin | Employee |
|---|---|---|
| Manage departments/employees (create/update/delete) | ✅ | ❌ |
| Issue registration invitations | ✅ | ❌ |
| List all employees / all leave requests | ✅ | ❌ |
| Approve / reject leave requests | ✅ | ❌ |
| Create own leave request | — (no employee link) | ✅ |
| View own profile / own leave requests | ✅ (any) | ✅ (own only) |

An `Admin` account is seeded at first startup (configured under `Seed` in configuration). JWTs carry the user id, username, role, and — for employee accounts — an `employeeId` claim used for ownership checks. Tokens are valid for 24 hours.

## Registration Flow (Invitation Tokens)

```
Admin                                   Employee
  │ POST /api/employees                    │
  │ POST /api/employees/{id}/invite        │
  │   → one-time token (shown once)        │
  │ ──── hands token over out-of-band ───► │
  │                                        │ POST /api/auth/register
  │                                        │   username, email (must match record),
  │                                        │   password, employeeId, invitationToken
  │                                        │   → token consumed, account created
  │                                        │ POST /api/auth/login → JWT
```

Design decisions worth noting:

- Inviting an employee who already has an account is rejected — no dead tokens.
- Re-inviting an unregistered employee replaces (invalidates) the previous token.
- The registration email must match the employee record — defense in depth on top of the token.

## Leave Request Workflow

- A request starts as **Pending** and is decided exactly once: **Approved** or **Rejected** (transitions from a decided state are rejected).
- An employee cannot have two pending/approved requests with overlapping dates; **rejected requests don't block** re-applying for the same period.
- `EndDate` must be on or after `StartDate` (validated at both the DTO and service level).
- Employees see only their own requests; admins see and decide all of them.

## Database & Migrations

Code-first EF Core with two migrations (`InitialCreate`, `AddRegistrationInvitation`), applied automatically at startup via `Database.Migrate()` — appropriate for a single-instance deployment; for multi-instance, apply migrations as a deployment step instead.

Relationship rules are explicit in `OnModelCreating`:

| Relationship | Delete behavior | Why |
|---|---|---|
| Employee → Department | `Restrict` | A department with employees can't be deleted |
| LeaveRequest → Employee | `Cascade` | Deleting an employee removes their requests |
| User → Employee | `SetNull` | Deleting an employee detaches the login account |

Unique indexes on `Employees.Email` and `Users.Username`.

## Run Locally

Requirements: .NET 10 SDK, SQL Server (e.g. SQL Server Express).

```bash
git clone https://github.com/mhdababneh2020-hash/HRManagementSystem.git
cd HRManagementSystem
cp appsettings.example.json appsettings.json   # then edit: connection string, JWT key, admin password
dotnet run --launch-profile http
```

Migrations apply automatically on startup and the admin account is seeded. Swagger UI opens at `http://localhost:5210/swagger`.

## Docker

The image contains no `appsettings.json` — all configuration is supplied via environment variables. Outside Development the app fails fast at startup if `Seed:AdminPassword` (when the admin account has not been seeded yet) or `Cors:AllowedOrigins` is missing.

```bash
docker build -t hrmanagementsystem .
docker run -p 8080:8080 \
  -e ConnectionStrings__DefaultConnection="Server=...;Database=HRManagementDB;User Id=...;Password=...;TrustServerCertificate=True;" \
  -e Jwt__Key="your-long-random-key" \
  -e Seed__AdminPassword="a-strong-password" \
  -e Cors__AllowedOrigins__0="https://your-frontend.example.com" \
  hrmanagementsystem
```

Note: use SQL authentication in the connection string — Windows integrated auth doesn't work from a Linux container.

## Testing

```bash
dotnet test HRManagementSystem.Tests/HRManagementSystem.Tests.csproj
```

69 tests (xUnit + Moq + EF Core InMemory), covering:

- **Leave approval logic** — state transitions, double-decision rejection, overlap detection, rejected-doesn't-block
- **Invitation & registration** — token validation, expiry, single-use consumption, hash-only storage, re-invite replacement, anti-enumeration messages
- **Login & JWT** — BCrypt verification, and parsing issued tokens to assert role/employeeId claims
- **Ownership checks** — controller tests with faked `ClaimsPrincipal`s (employee vs admin vs non-owner)
- **The authorization contract** — reflection tests pinning `[Authorize]`/role attributes per endpoint
- **CRUD edge cases** — duplicate names/emails, missing references, delete restrictions

Known gap (deliberate, documented): no integration tests yet — the JWT middleware pipeline was verified manually; a `WebApplicationFactory` suite is the planned next step.

## API Endpoints

| Method & Route | Access | Purpose |
|---|---|---|
| `POST /api/auth/register` | Public | Register with invitation token |
| `POST /api/auth/login` | Public | Login, returns JWT |
| `GET /api/departments`, `GET /api/departments/{id}` | Authenticated | List / read departments |
| `POST` / `PUT` / `DELETE` `/api/departments...` | Admin | Manage departments |
| `GET /api/employees` | Admin | List all employees |
| `GET /api/employees/me` | Authenticated | Own employee profile |
| `GET /api/employees/{id}` | Admin or self | Read employee |
| `POST` / `PUT` / `DELETE` `/api/employees...` | Admin | Manage employees |
| `POST /api/employees/{id}/invite` | Admin | Issue one-time registration token |
| `GET /api/leaverequests` | Admin | All leave requests |
| `GET /api/leaverequests/my` | Authenticated | Own leave requests |
| `GET /api/leaverequests/{id}` | Admin or owner | Read one request |
| `POST /api/leaverequests` | Authenticated | Create own request (id from JWT) |
| `PUT /api/leaverequests/{id}/approve` / `.../reject` | Admin | Decide a pending request |
| `GET /health` | Public | Health check |

## Swagger

Swagger UI is available at `/swagger` with JWT support configured:

1. `POST /api/auth/login` → copy the `token` value.
2. Click **Authorize** and enter: `Bearer <token>`.
3. All subsequent requests carry the Authorization header.

## Technical Highlights / What I Learned

- **Threat-modeling a real flow:** the original open registration allowed anyone to claim an unregistered employee's identity by guessing a sequential id. Fixing it properly meant an admin-issued invitation system — hashed single-use tokens, expiry, and identical error messages so the endpoint can't be used to enumerate employees.
- **Hash what you don't need to read back:** invitation tokens follow the same principle as passwords — the plaintext is returned exactly once and only a hash is persisted — but use fast SHA-256 instead of BCrypt, because high-entropy random tokens don't need a slow hash.
- **Authorization is two problems, not one:** role gates are declarative attributes, but "is this *your* record?" is imperative logic — and both deserve tests. The reflection tests that pin the `[Authorize]` contract have already caught what they were designed to catch during development.
- **EF Core delete behaviors are design decisions:** `Restrict` vs `Cascade` vs `SetNull` each encode a business rule; picking them consciously (and testing the fallout) beats accepting defaults.
- **Fail fast beats fail silently:** a missing production password or CORS config now stops startup with a clear error instead of quietly running with a well-known default.
- **Major-version upgrades are about the edges:** migrating .NET 9 → 10 touched almost no application code — the entire diff outside project files was the Swagger security-scheme block, adapted to Microsoft.OpenApi 2.x's restructured reference API.

## License

[MIT](LICENSE)

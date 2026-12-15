# remotesim-api

Backend for the Remote Sim web application: sign-in and admin management for the cloud-streamed
X-Plane 12 + ToLiss trainer. Pilots sign in on the website and are sent to their X-Plane seat;
admins manage users and seats. There is no self sign-up — admins add every user.

**Stack:** .NET 10 minimal API · ASP.NET Core Identity (cookie sign-in) · EF Core 10 · PostgreSQL.

The React app is in the companion repo `remotesim-web`.

## Run locally

Needs the .NET 10 SDK and PostgreSQL (local Windows install, port 5432).

```powershell
cd src/RemoteSim.Api
dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Port=5432;Database=remotesim;Username=postgres;Password=<db password>"
dotnet user-secrets set "Seed:AdminEmail" "<first admin email>"
dotnet user-secrets set "Seed:AdminPassword" "<first admin password>"
dotnet run --launch-profile http        # http://localhost:5024
```

On start-up the API applies EF migrations, creates the `Admin` and `Pilot` roles, and — only if no admin
exists yet — creates the first admin from the `Seed:*` settings. OpenAPI JSON is at `/openapi/v1.json`
in Development.

New migrations: `dotnet ef migrations add <Name> -o Data/Migrations` (from `src/RemoteSim.Api`).

## API

| Method | Path | Who | What |
|---|---|---|---|
| GET | `/health` | anyone | Liveness check |
| POST | `/api/auth/login` | anyone | `{ email, password }` → signs in (cookie), returns the user + seat |
| POST | `/api/auth/logout` | signed in | Signs out |
| GET | `/api/auth/me` | signed in | Current user, role and seat |
| GET/POST | `/api/admin/users` | Admin | List / create users (`email, fullName, password, role, seatId`) |
| PUT/DELETE | `/api/admin/users/{id}` | Admin | Update (`fullName, role, isActive, seatId`) / delete |
| POST | `/api/admin/users/{id}/password` | Admin | Set a new password |
| GET/POST | `/api/admin/seats` | Admin | List / create seats (`name, url`) |
| PUT/DELETE | `/api/admin/seats/{id}` | Admin | Update / delete a seat |

Rules: 5 failed sign-ins lock an account for 10 minutes; inactive users cannot sign in; admins cannot
deactivate, demote or delete themselves; deactivating a user or changing their role ends their
sessions within 5 minutes.

## Configuration

| Key | Purpose |
|---|---|
| `ConnectionStrings:Default` | PostgreSQL connection string (keep the password out of `appsettings.json`) |
| `Seed:AdminEmail`, `Seed:AdminPassword`, `Seed:AdminName` | First admin, created once if none exists |

On the server these come from environment variables (`ConnectionStrings__Default`, `Seed__AdminEmail`, …).
Not deployed yet.

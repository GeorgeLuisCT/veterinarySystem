# 🐾 Veterinary System

A comprehensive, modern full-stack application designed for managing veterinary clinics. This system provides a robust backend for data management and a polished, responsive frontend for user interaction, orchestrated efficiently using Docker.

It is **multi-tenant**: one deployment serves many clinics, each one isolated in **its own PostgreSQL schema** (`t_<slug>`).
Business tables have no `tenant_id` column. See [docs/adr/0001-multiempresa-por-schema.md](docs/adr/0001-multiempresa-por-schema.md).

## 🚀 Technology Stack

### 💻 Frontend (Client)
- **Framework**: [Next.js 15](https://nextjs.org/) (React)
- **Language**: TypeScript
- **Styling**: [Tailwind CSS 4](https://tailwindcss.com/)
- **UI Components**: [Radix UI](https://www.radix-ui.com/) (Headless), [Lucide React](https://lucide.dev/) (Icons)
- **Forms & Validation**: React Hook Form, Zod
- **Data Fetching**: Axios
- **Visualization**: Recharts

### 🛡️ Backend (Server)
- **Framework**: [.NET 10 LTS](https://dotnet.microsoft.com/) — ASP.NET Core Minimal APIs
- **Language**: C# 14
- **Database**: PostgreSQL 15 (one schema per clinic)
- **ORM**: Entity Framework Core 10 + Npgsql (migrations applied to every clinic schema on startup)
- **API Standards**: REST & GraphQL (reports, [HotChocolate 16](https://chillicream.com/docs/hotchocolate))
- **Security**: JWT + BCrypt, role rules per route
- **Validation / Logging**: FluentValidation, Serilog

### 🏗️ Infrastructure & DevOps
- **Containerization**: Docker & Docker Compose
- **Web Server / Gateway**: Nginx
- **Build Tools**: dotnet CLI (Backend), npm (Frontend)

---

## 🛠️ Prerequisites

Before you begin, ensure you have the following installed:
- [Docker](https://www.docker.com/) & [Docker Compose](https://docs.docker.com/compose/)
- **Git**

*(Optional for local non-Docker development)*
- .NET 10 SDK
- Node.js (LTS or Latest)

---

## 🏁 Getting Started

Follow these steps to get a local copy up and running.

### 1. Clone the Repository
```bash
git clone https://github.com/GeorgeLuisCT/veterinarySystem.git
cd veterinarySystem
```

### 2. Environment Configuration
Create a `.env` file in the root directory. This file manages your database credentials and security keys.

**Example `.env` file:**
```ini
# Database Configuration
POSTGRES_DB=veterinary_db
POSTGRES_USER=postgres
POSTGRES_PASSWORD=your_secure_password

# Application DB Connection (Must match above)
DB_NAME=veterinary_db
DB_USERNAME=postgres
DB_PASSWORD=your_secure_password

# Security (JWT)
# Use a strong secret key for production (base64 or plain text, at least 32 bytes)!
JWT_SECRET=YourSuperLongAndSecretKeyForSigningTokens123456
CORS_ORIGINS=https://vet-app.gaedet.com
# Access token: 15 min; refresh token: 30 days, rotating (fixed by ADR 0003, see docs/autenticacion.md)

# Transactional email (docs/correo.md): Smtp or Resend in production (Console only in development)
EMAIL_PROVIDER=Smtp
EMAIL_FROM=Gaedet Vet <no-reply@vet.gaedet.com>
SMTP_HOST=smtp.example.com
SMTP_PORT=587
SMTP_USER=...
SMTP_PASSWORD=...
# RESEND_API_KEY=re_...           # with EMAIL_PROVIDER=Resend
# Base URLs used in email links (password recovery)
APP_BASE_URL=https://vet-app.gaedet.com
ADMIN_BASE_URL=https://vet-admin.gaedet.com

# Platform super-admin (creates / suspends clinics). Created only if it does not exist yet.
PLATFORM_ADMIN_EMAIL=super@example.com
PLATFORM_ADMIN_PASSWORD=change-me-please-123

# Optional: first clinic, created on startup with its schema and admin user
BOOTSTRAP_TENANT_SLUG=coryvet
BOOTSTRAP_TENANT_NAME=Veterinaria Coryvet
BOOTSTRAP_ADMIN_EMAIL=admin@example.com    # the clinic admin signs in with this email
BOOTSTRAP_ADMIN_PASSWORD=a-strong-password-123

```

### 3. Run with Docker 🐳
Build and launch the entire system (Database, Backend, Frontend, Nginx) with a single command:

```bash
docker-compose up -d --build
```
*Wait a few moments for the containers to initialize and the database to be ready.*

### 4. Access the Application
- **Web Interface**: `http://localhost` (Proxied via Nginx)
- **Backend API**: reached by the Next.js BFFs over the internal network. Nginx never exposes `/api/auth/*` or `/api/platform/*` to the browser.
- **Health**: `GET /api/health` (alive) and `GET /api/health/ready` (database reachable in ≤ 2 s, otherwise 503 `SERVICE_UNAVAILABLE`).

### 5. Clinics (tenants) and URLs
URLs follow [docs/adr/0002-urls-por-producto-y-empresa.md](docs/adr/0002-urls-por-producto-y-empresa.md) (shared with the hardware store and the hotel). Every host is one level under `gaedet.com`, so the free Cloudflare certificate covers it:

| Host | What |
|---|---|
| `vet-app.gaedet.com/<clinic>` | Public portal of the clinic. `/<clinic>/login` is the staff login and `/<clinic>/dashboard` the app. `/api` holds the business API. |
| `vet-admin.gaedet.com` | Super-admin panel (`vet-admin`); its BFF talks to `/api/platform` over the internal network |
| `vet.gaedet.com` | Commercial site (`vet-public`) plus `/api/public` (plans and clinic sign-up) |

- Each clinic is identified by a short code (*slug*, e.g. `coryvet`) taken from the URL. Users never type it.
- **Local development**: `http://localhost:3100/coryvet`. `http://localhost:3100/` lets you type the code once.
- The frontend sends the clinic from the URL as the `X-Tenant` header. With a session the JWT decides, and a mismatch returns 403 (back to `/<clinic>/login`).
- Staff sign in with **email + password** (no usernames). Tokens live in HttpOnly cookies scoped to `/<clinic>`, set by the Next.js BFF (`/<clinic>/api/...`); browser JavaScript never sees them. One browser can hold a session per clinic. Details: [docs/autenticacion.md](docs/autenticacion.md).
- Password recovery: `/<clinic>/forgot-password` sends a one-time link (60 min) by email ([docs/correo.md](docs/correo.md)).
- Every API error has the same body: `{ "code", "message", "errors", "traceId" }`.
- Reserved slugs (`api`, `admin`, `login`, `dashboard`, `demo`…) cannot be used as clinic codes.

Create more clinics with the platform API:

The super-admin needs email + password + a TOTP code (2FA is mandatory; the first login in the `vet-admin` panel shows the QR to set it up). The usual way is the panel. The backend's auth routes are not public, so curl only works from inside the Docker network (or against a local backend):

```bash
TOKEN=$(curl -s http://backend:8080/api/platform/auth/login -H 'Content-Type: application/json' \
  -d '{"email":"super@example.com","password":"change-me-please-123","code":"123456"}' | jq -r .accessToken)

curl http://backend:8080/api/platform/tenants -H "Authorization: Bearer $TOKEN" -H 'Content-Type: application/json' -d '{
  "slug": "patitas", "name": "Veterinaria Patitas", "industry": "Veterinaria",
  "adminEmail": "admin@patitas.pe", "adminPassword": "another-strong-pass-1",
  "branchName": "Sede principal", "branchLocation": "Lima"
}'
```

### Permissions, audit and time zones
- Every endpoint is classified in `EndpointAccessMap` (public, platform, authenticated or a `module.action` permission); the API refuses to start otherwise. Clinics edit their roles in **Settings → Roles and permissions**. See [docs/autorizacion.md](docs/autorizacion.md).
- Money, access and customer/patient changes are written to the append-only `audit_logs` (**Settings → Activity log**). See [docs/trazabilidad.md](docs/trazabilidad.md).
- "Today" is computed in each branch's time zone (`IBranchClock`, default `America/Lima`, **Settings → Branches**). See [docs/zona-horaria.md](docs/zona-horaria.md).

### Continuous integration
`.github/workflows/ci.yml` runs on every push and pull request: backend build + tests against a real PostgreSQL service, and `npm ci`, `npm run lint`, `npm run build` for `veterinarysystemfront`, `vet-admin` and `vet-public`.

### Backend development
.NET 10 runs in Docker (`backend/build.sh` wraps the SDK image):

```bash
cd backend
./build.sh build src/VetSaas/VetSaas.csproj
./build.sh test                             # xUnit + Testcontainers (real PostgreSQL, needs Docker)
dotnet run --project src/VetSaas            # applies migrations to platform + every clinic schema
dotnet ef migrations add <Name> --project src/VetSaas --context TenantDbContext \
  -o Shared/Infrastructure/Persistence/Migrations/Tenant
```

---

## 📂 Project Structure

```plaintext
veterinarySystem/
├── docker-compose.yml       # Docker services orchestration
├── .env                     # Environment variables (Create this!)
├── nginx/                   # Nginx gateway configuration
├── docs/adr/                # Architecture decisions (multi-tenancy by schema)
├── backend/                 # .NET 10 Backend Source
│   ├── src/VetSaas/
│   │   ├── Modules/         # Platform, Users, Customers, Inventory, Finance, Sales, Clinic, Fieldwork, Reports, PublicPortal
│   │   └── Shared/          # Tenancy, persistence, security, validation, JSON
│   ├── VetSaas.sln
│   └── Dockerfile
└── veterinarysystemfront/   # Next.js Frontend Source
    ├── src/                 # React/Next.js source code
    ├── package.json         # NPM dependencies
    └── Dockerfile
```


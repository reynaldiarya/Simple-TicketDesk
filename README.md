# Simple-TicketDesk

A small, production-minded helpdesk ticketing system for managing support conversations between customers, support agents, and administrators. Built with ASP.NET Core MVC (.NET 10), Razor, Entity Framework Core, PostgreSQL, and SignalR.

<p align="center">
  <img src="https://img.shields.io/badge/.NET-10-512BD4.svg" />
  <img src="https://img.shields.io/badge/ASP.NET%20Core%20MVC-10-512BD4.svg" />
  <img src="https://img.shields.io/badge/EF%20Core-10-512BD4.svg" />
  <img src="https://img.shields.io/badge/PostgreSQL-16-4169E1.svg" />
  <img src="https://img.shields.io/badge/Docker-Compose-2496ED.svg" />
  <a href="LICENSE">
    <img alt="License" src="https://img.shields.io/badge/license-MIT-yellow.svg" target="_blank" />
  </a>
</p>

## Description

Simple-TicketDesk is a personal learning project built to practice modern ASP.NET Core engineering in a realistic helpdesk domain. It covers more than basic CRUD: role- and team-scoped ticket queues, a strict ticket workflow, SLA tracking and escalation, background email delivery, real-time SignalR notifications, audit logs, canned replies, satisfaction surveys, and a documented read-only REST API.

The solution uses a layered architecture so controllers stay thin and business rules live in the Application layer. Input validation, policy-based authorization, attachment checks, and owner/team visibility rules are enforced server-side rather than only hidden in the UI.

The project is intentionally small in scope, but it is treated as a serious learning exercise. It was built with AI assistance as a hands-on way for the author to learn ASP.NET Core MVC, EF Core, Identity, background services, real-time communication, testing, Docker, and CI.

## Key Features

- **Role-Based Access Control** - `Customer`, `Agent`, and `Admin` roles backed by ASP.NET Core Identity and authorization policies.
- **Guided Ticket Workflow** - A single state machine enforces valid transitions across `Open`, `In Progress`, `Waiting for Customer`, `Resolved`, and `Closed`.
- **Team-Scoped Queues** - Admins can create teams, assign categories and agents to teams, and route unassigned tickets to separate team queues or the general queue.
- **Conversations & Attachments** - Public replies and staff-only internal notes, with validated file attachments stored outside `wwwroot` and served through an authorized download endpoint.
- **Canned Responses** - Admins manage reusable reply templates; agents can insert active templates from the reply form.
- **SLA Rules & Automation** - Configurable per-priority first-response and resolution targets, automatic breach flagging and priority escalation, and auto-close for stale `Resolved` tickets.
- **Queued Email Notifications** - Ticket creation, replies, and status changes enqueue MailKit/SMTP emails through a background worker with retry and failure logging.
- **Real-Time Updates** - SignalR pushes notifications to a navbar bell, dropdown history, and toast messages without exposing comment bodies or internal notes.
- **Satisfaction Surveys** - The ticket creator can submit one 1-5 rating after closure; results appear on the ticket and in admin dashboard statistics.
- **Admin Dashboard & Audit Trail** - Aggregate ticket, priority, SLA, user, category, and satisfaction metrics, plus an audit log for workflow changes.
- **Read-Only REST API** - Cookie-authenticated ticket list and detail endpoints share the same visibility rules as the UI, with Swagger/OpenAPI documentation.
- **Secure Defaults** - Anti-forgery protection on state-changing forms, file type/size validation, safe error responses for out-of-scope attachments, and internal content filtering across email, API, and realtime channels.
- **Modern Responsive UI** - Meridian (Stisla) admin template with responsive navigation and a light/dark theme toggle.

## Tech Stack

- **Backend Framework**: ASP.NET Core MVC (.NET 10) with Razor views
- **ORM**: Entity Framework Core 10 with Npgsql
- **Database**: PostgreSQL 16
- **Authentication**: ASP.NET Core Identity with cookie authentication and policy-based authorization
- **Real-Time**: ASP.NET Core SignalR (`TicketHub` at `/hubs/tickets`) with the `@microsoft/signalr` browser client
- **Background Processing**: `BackgroundService` workers with an in-process `Channel<T>` email queue and scheduled automation scans
- **Email**: MailKit / SMTP
- **Logging**: Serilog structured logging with correlation IDs
- **API Documentation**: Swashbuckle / OpenAPI (Swagger UI)
- **Frontend**: Razor views, Meridian (Stisla) template, custom CSS, and vanilla JavaScript
- **Testing**: xUnit, `WebApplicationFactory`, and PostgreSQL-backed integration tests
- **DevOps**: Docker, Docker Compose, and GitHub Actions

## Installation Guide

### Prerequisites

- [.NET SDK 10.0](https://dotnet.microsoft.com/download) for local development
- PostgreSQL 16 (or compatible) for local development
- An SMTP server such as Mailpit for local email testing (optional; email delivery can be disabled)
- Docker Engine or Docker Desktop with Compose for the containerized setup

### Setup Instructions

#### Option 1: Docker Compose (quickest way to run)

1. Clone the repository and navigate to the project directory:
```bash
git clone https://github.com/reynaldiarya/Simple-TicketDesk.git
cd Simple-TicketDesk
```

2. Create a local environment file from the example:
```bash
cp .env.example .env
```
Edit `.env` if you want to change the default admin credentials, password, or host port.

3. Build and start the application and PostgreSQL:
```bash
docker compose up --build
```

4. Open the app at [http://localhost:8080](http://localhost:8080) (or your configured `APP_PORT`).

The Compose setup applies EF Core migrations automatically, seeds the admin account from `.env`, stores attachments in a named volume, and disables real SMTP delivery. The default Compose sign-in is `admin@simpleticketdesk.local` / `Admin12345`; change it in `.env` before using anything beyond local learning.

#### Option 2: Local .NET Development

1. Clone the repository and navigate to the project directory:
```bash
git clone https://github.com/reynaldiarya/Simple-TicketDesk.git
cd Simple-TicketDesk
```

2. Create a PostgreSQL database named `simple_ticketdesk`. The default development connection string expects `postgres` / `postgres` on `localhost:5432`; update `src/SimpleTicketDesk.Web/appsettings.json` or set `ConnectionStrings__DefaultConnection` if your local credentials differ.

3. Restore tools and packages:
```bash
dotnet tool restore
dotnet restore
```

4. Apply the EF Core migrations:
```bash
dotnet ef database update --project src/SimpleTicketDesk.Infrastructure --startup-project src/SimpleTicketDesk.Web
```
Alternatively, set `Database__AutoMigrate=true` so the app applies migrations at startup.

5. Run the web app:
```bash
dotnet run --project src/SimpleTicketDesk.Web
```
Open the URL printed by `dotnet run`. The Development launch profiles use `http://localhost:5049` and `https://localhost:7215`.

6. Optional email testing: the default development SMTP settings target `localhost:1025` (for example, Mailpit). If no SMTP server is running, set `Email__Enabled=false`; ticket actions remain non-blocking either way.

The Development profile seeds a default admin account from `appsettings.Development.json` (`admin@simpleticketdesk.local` / `Admin12345`). Roles are always seeded, and the admin account is created only when the configured email/password are present and the account does not already exist.

## Configuration

### Docker Compose `.env` Variables

Copy `.env.example` to `.env` and adjust these values for the Compose setup:

| Variable | Description | Default |
|----------|-------------|---------|
| `APP_PORT` | Host port published by Docker Compose | `8080` |
| `POSTGRES_PASSWORD` | Password for the Compose PostgreSQL user | `ticketdesk_dev_password` |
| `SEED_ADMIN_EMAIL` | Initial admin account email | `admin@simpleticketdesk.local` |
| `SEED_ADMIN_PASSWORD` | Initial admin account password | `Admin12345` |
| `SEED_ADMIN_FULLNAME` | Initial admin display name | `Helpdesk Administrator` |

### Application Settings

Settings live in `appsettings.json` and can also be supplied as environment variables. Use double underscores (`__`) in environment variable names in place of configuration section separators (`:`).

| Variable / Setting | Description | Default |
|--------------------|-------------|---------|
| `ConnectionStrings__DefaultConnection` | PostgreSQL connection string | `Host=localhost;Port=5432;Database=simple_ticketdesk;Username=postgres;Password=postgres` |
| `Database__AutoMigrate` | Apply pending EF Core migrations on startup | `false` (`true` in Compose and integration tests) |
| `SeedAdmin__Email`, `SeedAdmin__Password`, `SeedAdmin__FullName` | Initial admin account seeded at startup; account creation is skipped when email or password is empty | Development profile uses local defaults; Compose supplies values from `.env` |
| `Attachments__MaxFileSizeBytes` | Maximum size per uploaded file in bytes | `5242880` (5 MB) |
| `Attachments__MaxFilesPerUpload` | Maximum attachments per upload | `5` |
| `Attachments__AllowedExtensions` | Allowed attachment extensions | `.pdf`, `.png`, `.jpg`, `.jpeg`, `.gif`, `.txt` |
| `Storage__AttachmentsPath` | Directory for stored attachments outside `wwwroot` | `App_Data/attachments` |
| `Email__Enabled` | Enables real SMTP delivery; when `false`, queued messages are processed without connecting | `true` (`false` in Compose) |
| `Email__Host`, `Email__Port` | SMTP server host and port | `localhost`, `1025` |
| `Email__UseStartTls` | Use STARTTLS when connecting to SMTP | `false` |
| `Email__UserName`, `Email__Password` | Optional SMTP credentials | *(empty)* |
| `Email__FromEmail`, `Email__FromName` | Sender address and display name | `no-reply@simpleticketdesk.local`, `Simple Ticket Desk` |
| `Email__MaxAttempts`, `Email__RetryDelaySeconds` | Delivery attempts and delay between retries | `3`, `2` |
| `Automation__ScanIntervalSeconds` | Interval between SLA and auto-close scans | `60` |
| `Automation__ResolvedAutoCloseAfterDays` | Days a ticket may stay `Resolved` before automatic closure | `3` |

Default SLA targets are configurable in the admin **SLA policies** page: Low (24h first response / 72h resolution), Medium (8h / 48h), High (4h / 24h), and Urgent (1h / 8h).

## Usage

### Roles and Capabilities

| Role | Capabilities |
|------|--------------|
| **Customer** | Register and sign in, create tickets with attachments, view and reply to their own tickets, close or reopen their own `Resolved` tickets, and submit a satisfaction survey after closure. |
| **Agent** | Work a team-scoped or general queue, take unassigned tickets, reply to customers, add internal notes, insert active canned responses, and move assigned tickets through the allowed status transitions. |
| **Admin** | View and manage all tickets, assign agents, and administer users, categories, teams, canned responses, SLA policies, audit logs, and dashboard statistics. |

New public registrations receive the `Customer` role. An admin can change a user's role or team from **Users**; role and team claims are stored in the sign-in cookie, so changes take effect the next time that user signs in.

### Web Workflow

1. Open the app and sign in at `/Account/Login`, or register a customer account at `/Account/Register`.
2. A customer creates a ticket at `/Tickets/Create` and tracks the conversation on `/Tickets/Details/{id}`.
3. Staff see tickets in their queue on `/Tickets`, take an unassigned ticket, reply publicly or add an internal note, and update status while following the state machine.
4. Admins can assign tickets to agents and manage configuration from the **Administration** section of the sidebar.
5. When a ticket is `Resolved`, the customer can reopen it to `In Progress` or close it to `Closed`. After closure, the customer can submit a 1-5 satisfaction rating once from the ticket detail page.
6. Automated scans flag SLA breaches, escalate priority, and auto-close stale `Resolved` tickets; notifications are queued in the background.

### Real-Time Notifications

Signed-in browsers connect to `/hubs/tickets` using SignalR. Admins receive all staff alerts, team agents receive alerts for their team's queue, and teamless agents receive general-queue alerts. Ticket-specific updates go to the relevant user groups. The navbar bell keeps a short history and shows live toasts; realtime updates are an enhancement and the pages continue to work if the hub is unreachable.

### API Endpoints

The REST API is read-only and uses the same Identity cookie session as the MVC pages. Sign in through `/Account/Login` first. Unauthenticated `/api` requests return `401` JSON, forbidden requests return `403`, and tickets outside the caller's visibility scope return `404`.

#### 1. List Tickets
Returns a paginated ticket list filtered by the signed-in user's role and team visibility.
- **Endpoint**: `GET /api/tickets`
- **Query parameters**: `search`, `page` (default `1`), `pageSize` (default `10`)

Example:
```http
GET /api/tickets?search=printer&page=1&pageSize=10
```

#### 2. Get Ticket Details
Returns a single ticket with its public conversation, SLA fields, attachments, and staff-visible audit trail as allowed by visibility rules. Internal notes and internal-note attachments are excluded for customers.
- **Endpoint**: `GET /api/tickets/{id}`

Interactive API documentation is available at `/swagger` (OpenAPI JSON at `/swagger/v1/swagger.json`).

## Project Structure

```text
/
├── src/
│   ├── SimpleTicketDesk.Domain/          # Entities and enums (no EF Core or Identity dependencies)
│   ├── SimpleTicketDesk.Application/     # Services, DTOs, state machine, validation, SLA and ticket rules
│   ├── SimpleTicketDesk.Infrastructure/  # EF Core DbContext, migrations, Identity, repositories, SMTP queue, workers
│   └── SimpleTicketDesk.Web/             # MVC controllers, Razor views, ViewModels, SignalR hub, middleware, wwwroot
│       ├── Controllers/                  # MVC controllers and read-only /api/tickets endpoints
│       ├── Hubs/                         # TicketHub real-time hub
│       ├── Views/                        # Razor pages for tickets, admin screens, account pages
│       └── wwwroot/                      # CSS, JavaScript, Meridian/Stisla assets
├── tests/
│   └── SimpleTicketDesk.Tests/
│       ├── Unit/                         # State machine, SLA, automation, surveys, teams, canned responses
│       └── Integration/                  # Real-host HTTP tests against PostgreSQL via WebApplicationFactory
├── .github/workflows/ci.yml              # Restore, build, test, and Docker image build in CI
├── docker-compose.yml                    # App + PostgreSQL 16 services
├── Dockerfile                            # Multi-stage ASP.NET Core runtime image
├── .env.example                          # Compose environment template
├── SimpleTicketDesk.sln                  # Solution file
└── LICENSE                               # MIT License
```

## Testing

Unit tests run without a database:

```bash
dotnet test tests/SimpleTicketDesk.Tests/SimpleTicketDesk.Tests.csproj --filter "FullyQualifiedName~Unit"
```

Integration tests boot the real HTTP pipeline with `WebApplicationFactory` and require a dedicated PostgreSQL database. They apply migrations and seed a test admin, so never point them at a development or production database.

```bash
export SIMPLETICKETDESK_TEST_CONNECTION="Host=localhost;Port=5432;Database=simple_ticketdesk_test;Username=postgres;Password=postgres"
dotnet test tests/SimpleTicketDesk.Tests/SimpleTicketDesk.Tests.csproj
```

On Windows PowerShell, set the variable with `$env:SIMPLETICKETDESK_TEST_CONNECTION = "..."` instead.

The GitHub Actions workflow in `.github/workflows/ci.yml` runs the full test suite against a PostgreSQL 16 service on pushes to `main` and builds the Docker image.

## Contributing

1. Fork the repository
2. Create your feature branch (`git checkout -b feature/improvement`)
3. Commit your changes (`git commit -m 'Add new feature'`)
4. Push to the branch (`git push origin feature/improvement`)
5. Open a Pull Request

## Acknowledgements

The interface is built on the Meridian (Stisla) admin template. Original template credits — "Designed by Nauval at Kredibel" — are preserved in the application sidebar footer.

## License

This project is licensed under the MIT License. See the [LICENSE](LICENSE) file for the full license text.

## Author

Reynaldi Arya

> **Learning Project Note:** Simple-TicketDesk is a personal learning project created to help the author learn ASP.NET Core MVC and modern .NET engineering. The implementation and documentation were built with AI assistance.

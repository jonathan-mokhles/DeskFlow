# DeskFlow — Enterprise Service Desk System with SLA Automation

A production-ready RESTful API for managing IT support tickets, built with **ASP.NET Core** and following clean architecture principles.

---

## Demo
[![Watch the Demo](https://img.youtube.com/vi/9YW1dBVwuSw/0.jpg)](https://youtu.be/9YW1dBVwuSw)


## Overview

DeskFlow is a full-featured IT service desk system that routes tickets to operational support groups. It supports role-based access control, SLA monitoring, email notifications, and a complete audit trail for every ticket action. Departments remain organizational context; support groups own operational ticket queues.

---

## Features

- **JWT Authentication** with refresh token rotation
- **Role-Based Access Control** — Admin, Agent, User
- **Support-Group Routing** — categories define a default group; membership records distinguish Leaders from Technicians
- **Ticket Lifecycle Management** — status transitions enforced by business rules per role
- **SLA Tracking** — automatic breach detection with hourly background jobs
- **Audit History** — every ticket change is logged with who made it and why
- **File Attachments** — upload/download files per ticket with type and size validation
- **Email Notifications** — triggered on ticket creation, assignment, resolution, and SLA breaches via background queue (Hangfire)
- **Pagination & Filtering** — on tickets and users
- **Swagger UI** — full API documentation with XML comments

---

## Tech Stack

| Layer | Technology |
|---|---|
| Framework | ASP.NET Core |
| ORM | Entity Framework Core |
| Database | SQL Server |
| Authentication | JWT Bearer + Refresh Tokens |
| Authorization | ASP.NET Core Policy-Based Auth |
| Background Jobs | Hangfire |
| Email | MailKit (SMTP) |
| Testing | xUnit, Moq, FluentAssertions, AutoFixture |
| API Docs | Swagger / OpenAPI |

---

## Architecture

The solution follows **Clean Architecture** with three layers:

```
DeskFlow.Core           → Domain entities, DTOs, service contracts, business rules
DeskFlow.Infrastructure → EF Core repositories, email sender, file storage, Hangfire
DeskFlow.WebAPI         → Controllers, middleware, authorization handlers, DI wiring
DeskFlow.Tests          → Unit tests (services) + Integration tests (controllers)
```

---

## Diagrams

### Entity Relationship Diagram
![ERD](docs/erd.png)

### Ticket State Machine
<img src="docs/ticket-state-diagram.png" width="50%">

---

## Permissions Matrix

| Action | Admin | Agent | User |
|---|:---:|:---:|:---:|
| Create/Delete/Edit Users | ✅ | ❌ | ❌ |
| Create Ticket | ✅ | ✅ | ✅ |
| Delete Ticket | ✅ | ❌ | ❌ |
| View Ticket | All | Tickets in the Agent's support groups | Own tickets |
| Update Status | ✅ | ✅ | ❌ |
| Update Impact/Urgency | ✅ | ✅ | ❌ |
| Assign Agent | Any group member | Leaders: group members; Technicians: self only | ❌ |
| Manage Departments, Support Groups, SLA | ✅ | ❌ | ❌ |

---

## Support-Group Routing

New tickets inherit `SupportGroupId` from the category's required `DefaultSupportGroupId`. Existing tickets are assigned to a group during the database migration. An Agent can belong to multiple groups, with a unique membership per user/group pair and a responsibility of `Leader` or `Technician`. Agents can access their group queues; Technicians can assign themselves, while Leaders can assign other Agents in the same group. Admins manage group memberships through the support-group endpoints.

## API Highlights

| Method | Endpoint | Description |
|---|---|---|
| `POST` | `/api/auth/login` | Login and receive JWT + refresh token |
| `POST` | `/api/auth/refresh-token` | Rotate tokens |
| `POST` | `/api/tickets` | Open a new ticket and route it to the category's default group |
| `GET` | `/api/SupportGroup` | List support groups |
| `GET` | `/api/SupportGroup/{supportGroupId}/members` | List group members |
| `PUT` | `/api/SupportGroup/{supportGroupId}/members/{userId}` | Add an Agent or change their responsibility |
| `DELETE` | `/api/SupportGroup/{supportGroupId}/members/{userId}` | Remove a group member |
| `GET` | `/api/tickets/{id}` | Get ticket details |
| `PATCH` | `/api/tickets/{id}/status` | Update ticket status |
| `PATCH` | `/api/tickets/{id}/assign` | Assign agent |
| `GET` | `/api/tickets/{id}/history` | View audit log |
| `POST` | `/api/tickets/{id}/attachments` | Upload file |
| `GET` | `/api/tickets/{id}/comments` | Get comments |

---
## Getting Started

### Prerequisites

- .NET 10 SDK
- SQL Server

### Setup

```bash
# Clone the repository
git clone https://github.com/your-username/DeskFlow.git
cd DeskFlow

# Set your connection string and JWT secret in user secrets
dotnet user-secrets set "connectionStrings:DefaultConnection" "your_connection_string" --project DeskFlow.WebAPI
dotnet user-secrets set "Jwt:SecretKey" "your_secret_key" --project DeskFlow.WebAPI

# Apply migrations
dotnet ef database update --project DeskFlow.Infrastructure --startup-project DeskFlow.WebAPI

# Existing Manager role assignments are demoted to User by the RemoveManagerRole migration.
# Reassign any elevated accounts to Agent or Admin based on their responsibilities.

# Run the API
dotnet run --project DeskFlow.WebAPI
```

Swagger UI will be available at `https://localhost:7155/swagger`.

---

## Running Tests

```bash
dotnet test
```

The test suite includes:

- **Unit Tests** — `TicketService`, `UserService`, `JwtService` with mocked dependencies
- **Integration Tests** — Controller-level tests using an in-memory database and a custom `TestAuthHandler` to simulate roles without real JWT tokens

---

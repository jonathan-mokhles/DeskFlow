# DeskFlow — Project Specification

# 1. Project Overview

## 1.1 Project Description

**DeskFlow** is an internal IT Service Management System designed to help organizations manage IT incidents and service requests submitted by their employees.

It provides a centralized platform for handling support tickets, coordinating IT support groups, monitoring Service Level Agreements (SLAs), and tracking organizational IT assets.


## 1.2 Problem Statement

Organizations often handle IT support requests through emails, phone calls, or informal communication channels. This can result in lost requests, unclear responsibilities, poor visibility into ticket progress, and difficulty monitoring support team performance and service commitments.

DeskFlow addresses these challenges by centralizing IT support operations in one structured platform.

## 1.3 Project Objectives

- Centralize employee incidents and service requests.
- Organize IT support teams and ticket assignments.
- Track ticket progress from submission to resolution.
- Monitor response and resolution deadlines through SLA management.
- Maintain IT asset records and associate assets with employees and support tickets.
- Provide accountability through ticket history, audit logs, and notifications.

## 1.4 Target Organization and Users

DeskFlow targets a medium-sized organization with one internal IT department divided into multiple specialized support groups, such as Service Desk Support, Network & Infrastructure, and Application Support.

The system serves employees and support personnel:

- **Employee (Requester):** Submits and tracks support requests.
- **Agent:** Handles assigned tickets and resolves technical issues.
- **Support Group Leader:** Coordinates a support group and oversees ticket assignments and workload.
- **System Administrator:** Manages users, roles, support groups, and system configurations.

## 1.5 Project Scope

The project focuses on the following areas:

- Incident Management
- Service Request Management
- Support Group Management
- Ticket Assignment and Workflow Management
- SLA Management
- IT Asset Management
- Notifications and Audit History
- User Authentication and Authorization

---

# 2. User Roles & Permissions

DeskFlow has four primary user roles. Each role has specific responsibilities and access permissions within the system.

## 2.1 Employee (Requester)

Employees are the users who receive IT support services.

**Responsibilities:**
- Create incidents and service requests.
- View and track their own tickets.
- Add comments and attachments to their tickets.
- Respond to requests for additional information.
- Confirm whether an issue has been resolved.

## 2.2 Agent

Agents are responsible for handling and resolving IT support tickets.

**Responsibilities:**
- View tickets assigned to their support group.
- Access tickets individually assigned to them.
- Update ticket status and priority when authorized.
- Investigate issues and provide solutions.
- Communicate with requesters through ticket comments.
- Record work performed and resolution details.
- View relevant IT asset information.

## 2.3 Support Group Leader

Support Group Leaders coordinate the activities of their respective support groups.

**Responsibilities:**
- View and monitor tickets belonging to their support group.
- Assign tickets to agents within their group.
- Monitor agent workloads and ticket progress.
- Reassign tickets when necessary.
- Monitor SLA compliance within their group.
- Oversee the group's support operations.
- Handle tickets when necessary, in addition to their coordination responsibilities.

## 2.4 System Administrator

System Administrators are responsible for managing and configuring DeskFlow.

**Responsibilities:**
- Create, update, and deactivate user accounts.
- Manage user roles and permissions.
- Create and manage support groups.
- Assign agents and leaders to support groups.
- Configure system-wide settings.
- Manage system-wide SLA configurations and other administrative settings.

## 2.5 Role Access Summary

| Capability | Employee | Agent | Group Leader | Admin |
|---|:---:|:---:|:---:|:---:|
| Create tickets | ✓ | ✓ | ✓ | ✓ |
| View own tickets | ✓ | ✓ | ✓ | ✓ |
| View group tickets | — | ✓ | ✓ | ✓ |
| Update ticket status | — | ✓ | ✓ | ✓ |
| Assign tickets | — | — | ✓ | ✓ |
| Manage support groups | — | — | — | ✓ |
| Manage users and roles | — | — | — | ✓ |
| Configure system settings | — | — | — | ✓ |

### Access Control Rules

- Employees can access only their own tickets.
- Agents can access tickets belonging to their assigned support groups, subject to individual assignment and authorization rules.
- Support Group Leaders can manage tickets and agents within their own groups.
- System Administrators have organization-wide administrative access.

### Additional Role Rules

- An agent can belong to multiple support groups.
- A Support Group Leader can also work as an agent and handle tickets.
- A user may have different responsibilities depending on their support group membership.


# 3. Functional Requirements

This section defines the main functional capabilities that DeskFlow must provide.

## 3.1 Ticket Management

- **FR-001:** The system shall allow employees to create incidents and service requests.
- **FR-002:** Each ticket shall contain a title, description, type, category, priority, requester, creation date, and current status.
- **FR-003:** The system shall allow authorized users to view, update, and manage tickets according to their permissions.
- **FR-004:** Employees shall be able to view and track the progress of their own tickets.
- **FR-005:** The system shall support ticket statuses, including Open, In Progress, On Hold, Resolved, Closed, and Canceled.
- **FR-006:** The system shall allow users to add comments and attachments to tickets, subject to their permissions.
- **FR-007:** The system shall maintain a history of ticket updates and status changes.

## 3.2 Support Group Management

- **FR-008:** Administrators shall be able to create, update, and manage support groups.
- **FR-009:** Administrators shall be able to assign users to one or more support groups.
- **FR-010:** Each support group shall have a designated leader responsible for coordinating its activities.
- **FR-011:** Each ticket shall be assigned to a support group.
- **FR-012:** Authorized group leaders and administrators shall be able to assign tickets to agents within the relevant support group.
- **FR-013:** The system shall allow tickets to be reassigned between support groups when necessary.

## 3.3 SLA Management

- **FR-014:** The system shall support configurable SLA policies based on ticket priority.
- **FR-015:** Each applicable ticket shall have a response deadline and a resolution deadline.
- **FR-016:** The system shall monitor SLA deadlines and identify response and resolution breaches.
- **FR-017:** The system shall notify relevant support personnel when an SLA deadline is approaching or breached.
- **FR-018:** The system shall maintain SLA-related information for each ticket.

## 3.4 IT Asset Management

- **FR-019:** Administrators shall be able to register, update, and manage IT assets.
- **FR-020:** Each asset shall contain identifying information, such as its name, asset type, serial number, manufacturer, model, and status.
- **FR-021:** The system shall allow assets to be assigned to employees.
- **FR-022:** The system shall allow tickets to be associated with relevant IT assets.
- **FR-023:** Users with appropriate permissions shall be able to view an asset's related tickets and assignment information.

## 3.5 Notifications

- **FR-024:** The system shall notify relevant users when important ticket events occur.
- **FR-025:** Notifications shall cover events such as ticket creation, assignment, reassignment, status changes, comments, and SLA breaches.
- **FR-026:** The system shall deliver notifications through email.

## 3.6 User and Access Management

- **FR-027:** Administrators shall be able to create, update, and deactivate user accounts.
- **FR-028:** The system shall support role-based access control.
- **FR-029:** The system shall enforce access restrictions based on user roles and support group membership.
- **FR-030:** The system shall provide secure authentication for system users.

## 3.7 Audit and History

- **FR-031:** The system shall record important user actions and changes to system data.
- **FR-032:** Audit records shall identify the user who performed an action and when it occurred.
- **FR-033:** Authorized users shall be able to review relevant audit records.

## 3.8 Ticket Search and Filtering

- **FR-034:** The system shall allow authorized users to search and filter tickets using relevant criteria, such as status, priority, category, support group, assigned agent, and creation date.
- **FR-035:** The system shall support pagination when retrieving ticket lists.
- **FR-036:** Administrators shall manage service catalog items with a category, fulfillment support group, approval requirement, and designated approver.
- **FR-037:** The system shall retain the selected service catalog item for each service request.

# 4. Business Workflows

This section describes the main operational workflows in DeskFlow and how users interact with the system to manage IT support operations.

## 4.1 Incident and Service Request Lifecycle

Incidents and service requests follow a structured ticket lifecycle.

### Ticket Creation
1. An employee submits an incident or selects a service request from the catalog.
2. The employee provides the required information, including title, description, and any relevant IT asset. The requester provides service-specific details in the title and description.
3. The system derives the request's category and fulfillment support group from that catalog item. Incidents use their selected category and its default support group.
4. The system creates the ticket as **Pending Approval** when the catalog item requires approval; otherwise it creates the ticket as **Open**. Incidents start **Open**.
5. The system records the requester and creation date. Requests that do not require approval enter the assignment process.

### Ticket Processing
1. A ticket is assigned to an appropriate support group.
2. The support group leader or an authorized user assigns it to an agent.
3. The agent investigates the request and updates its status to **In Progress**.
4. The agent may communicate with the requester, add comments, and attach relevant files.
5. If additional information or an external action is required, the agent may put the ticket **On Hold**, providing a reason.
6. Once the issue or request has been handled, the agent marks the ticket as **Resolved**.

### Ticket Closure
1. The requester is notified when the ticket is resolved.
2. The requester can confirm whether the solution is satisfactory.
3. The ticket is marked **Closed** after confirmation.
4. If the issue remains unresolved, the ticket can be reopened for further investigation.

Tickets may also be canceled when they are no longer required or were submitted incorrectly.

## 4.2 Ticket Assignment and Escalation

DeskFlow uses support groups to organize ticket ownership and distribute work among agents.

1. When a ticket is created, it is routed to an appropriate support group based on its category or other configured assignment rules.
2. If automatic routing cannot determine the appropriate group, an authorized user can assign it manually.
3. The support group leader or an authorized administrator assigns the ticket to an agent within that group.
4. An agent can handle tickets from multiple support groups if they are a member of those groups.
5. If a ticket requires expertise from another team, it can be reassigned to a different support group.
6. The system records assignment and reassignment history, including the users and groups involved.

Reassignment between support groups must preserve the ticket's existing history and relevant SLA information.

## 4.3 SLA Management Workflow

DeskFlow monitors response and resolution commitments for tickets.

### SLA Initialization
1. When a ticket is created, the system determines the applicable SLA policy based on configured criteria, such as ticket priority.
2. The system calculates the response and resolution deadlines.
3. The deadlines are stored with the ticket.

### SLA Monitoring
1. The system monitors tickets against their SLA deadlines.
2. The response timer tracks the time until the first response from support personnel.
3. The resolution timer tracks the time until the ticket is resolved.
4. Tickets approaching their deadlines may trigger notifications.
5. If a deadline is exceeded, the corresponding SLA breach is recorded.

### SLA Pause and Completion
- The resolution timer may be paused while a ticket is On Hold for an approved reason, according to the applicable SLA policy.
- The response timer stops when the first qualifying response is recorded.
- The resolution timer stops when the ticket is marked Resolved.
- SLA records remain associated with the ticket for reporting and auditing.

SLA calculations follow the working calendar and timing rules configured for the applicable policy.

## 4.4 Service Request Approval Workflow

Some service requests require approval before the IT team can fulfill them. Each service catalog item defines whether approval is required and identifies its designated approver.

1. An employee selects a service request from the catalog and describes what they need in the ticket title and description.
2. The system routes the request to its configured fulfillment support group.
3. If approval is required, the request is sent to the designated approver.
4. The request remains in **Pending Approval** until a decision is made.
5. If approved, the request proceeds to the appropriate support group for fulfillment.
6. If rejected, the request is marked as rejected, and the requester is notified.
7. Requests that do not require approval proceed directly to assignment.

Approval decisions and their associated users and timestamps are recorded.

## 4.5 IT Asset Management Workflow

DeskFlow maintains IT asset information and connects assets with employees and support tickets.

### Asset Registration and Assignment
1. An administrator registers an IT asset in the system.
2. The asset's identifying information and current status are recorded.
3. The asset can be assigned to an employee.
4. The system maintains its assignment information.

### Asset-Related Support
1. When submitting a ticket, an employee can associate it with one of their assigned assets.
2. Support personnel can view the asset's information while investigating the ticket.
3. The ticket becomes part of the asset's related support history.
4. Authorized users can review the asset's previous tickets and assignment information.

### Asset Status Management
Assets can have statuses such as:
- Available
- In Use
- Under Maintenance
- Retired

Authorized users can update an asset's status when its operational condition or assignment changes.

# 5. Domain Model

This section defines the main entities in DeskFlow and their relationships.

## 5.1 Core Entities

### User
Represents an employee or system user.

Key information:
- Full Name
- Email
- Account Status
- Role

Users can submit tickets, handle support requests, and participate in support group activities according to their permissions.

### SupportGroup
Represents a team within the organization's IT department.

Key information:
- Name
- Description
- Status

A support group contains multiple users and is responsible for handling tickets within its area of expertise.

### SupportGroupMembership
Represents the membership of a user in a support group.

Key information:
- User
- Support Group
- Group Responsibility (Leader or Agent)

A user can belong to multiple support groups. A group leader can also perform agent responsibilities.

### Ticket
Represents an incident or service request submitted by an employee.

Key information:
- Ticket Number
- Title
- Description
- Type (Incident or Service Request)
- Category
- Priority
- Status
- Requester
- Support Group
- Assigned Agent
- Related Asset (optional)
- Creation and Modification Dates

Each ticket belongs to one requester and can be assigned to one support group and an individual agent.

### TicketComment
Stores communication and additional information associated with a ticket.

Key information:
- Ticket
- Author
- Content
- Creation Date

### Attachment
Stores references to files uploaded to tickets.

Key information:
- Ticket
- Uploaded By
- File Name
- File Path or Storage Reference
- Content Type
- Upload Date

### TicketHistory
Records important changes throughout a ticket's lifecycle.

Key information:
- Ticket
- Action
- Previous Value
- New Value
- Performed By
- Timestamp

### Category
Represents the classification of incidents and service requests.

Key information:
- Name
- Description
- Status

Categories help organize tickets and determine their appropriate support groups.

### SLAPolicy
Defines the response and resolution commitments applicable to tickets.

Key information:
- Name
- Priority
- Response Time
- Resolution Time
- Working Calendar

### TicketSLA
Stores the SLA information calculated for an individual ticket.

Key information:
- Ticket
- Applied SLA Policy
- Response Deadline
- Resolution Deadline
- Response Breach Status
- Resolution Breach Status

### Asset
Represents an IT asset owned or managed by the organization.

Key information:
- Asset Name
- Asset Type
- Serial Number
- Manufacturer
- Model
- Status

An asset can be assigned to an employee and associated with multiple tickets over time.

### AssetAssignment
Records the assignment history of assets to employees.

Key information:
- Asset
- Assigned Employee
- Assigned Date
- Return Date

### Approval
Records approval decisions for service requests that require authorization.

Key information:
- Ticket
- Approver
- Status
- Decision Date
- Comments

### Notification
Stores notifications generated by important system events.

Key information:
- Recipient
- Type
- Content
- Related Ticket (optional)
- Creation Date
- Read Status

## 5.2 Entity Relationships

The main relationships between entities are:

| Relationship | Cardinality |
|---|---|
| User → Ticket (Requester) | One-to-Many |
| User → Ticket (Assigned Agent) | One-to-Many |
| User ↔ SupportGroup | Many-to-Many |
| SupportGroup → Ticket | One-to-Many |
| Category → Ticket | One-to-Many |
| Ticket → TicketComment | One-to-Many |
| Ticket → Attachment | One-to-Many |
| Ticket → TicketHistory | One-to-Many |
| Ticket → TicketSLA | One-to-One |
| SLAPolicy → TicketSLA | One-to-Many |
| Asset → AssetAssignment | One-to-Many |
| User → AssetAssignment | One-to-Many |
| Asset → Ticket | One-to-Many |
| Ticket → Approval | One-to-Many |
| User → Notification | One-to-Many |

## 5.3 Important Business Rules

- Every ticket must have one requester.
- A ticket can belong to only one support group at a time.
- A ticket can be assigned to one agent at a time, or remain unassigned.
- An assigned agent must belong to the ticket's support group.
- A user can belong to multiple support groups.
- A support group must have a designated leader.
- An asset can have only one active employee assignment at a time.
- A ticket can be associated with an asset, but an asset is not mandatory.
- Ticket history must be preserved throughout the ticket lifecycle.
- SLA information must remain associated with its ticket for monitoring and auditing purposes.

# 6. Technical Design

## 6.1 Architecture

DeskFlow follows **Clean Architecture**, separating the application into three main layers:

- **WebApi:** Exposes RESTful endpoints, handles HTTP requests, authentication, authorization, and API responses.
- **Core:** Contains domain entities, business rules, interfaces, and application services.
- **Infrastructure:** Implements data persistence, repository operations, external services, email delivery, and background job processing.

Dependencies are directed inward. The Core layer remains independent of infrastructure and presentation concerns.

## 6.2 Technology Stack

| Technology | Purpose |
|---|---|
| C# | Primary programming language |
| ASP.NET Core Web API | REST API development |
| Entity Framework Core | Object-relational mapping and database access |
| Relational Database | Persistent application data |
| ASP.NET Core Identity | User and role management |
| JWT | Authentication and access token management |
| Hangfire | Background job processing |
| Swagger / OpenAPI | API documentation and exploration |
| xUnit | Unit and integration testing |
| Moq | Mocking dependencies during unit testing |

## 6.3 Design and Implementation Principles

- **Separation of Concerns:** Each layer and component has clearly defined responsibilities.
- **Dependency Injection:** Dependencies are provided through the built-in ASP.NET Core dependency injection container.
- **Service Layer:** Business logic is handled by application services rather than controllers.
- **Repository Pattern:** Used where it provides value for data access abstraction and query organization.
- **DTOs:** Request and response models are separated from database entities.
- **Validation:** Incoming requests and business operations are validated before processing.
- **Centralized Exception Handling:** A global exception-handling mechanism provides consistent API error responses.

## 6.4 Authentication and Authorization

- ASP.NET Core Identity manages users and roles.
- JWT access tokens are used to authenticate API requests.
- Refresh tokens support session renewal through token rotation.
- Role-based and resource-based authorization restrict access to application functionality and data.
- Support group membership is considered when determining access to tickets and support operations.

## 6.5 Background Processing

Hangfire is used to execute scheduled and background tasks outside the normal HTTP request lifecycle.

Its responsibilities include:

- Monitoring SLA deadlines and identifying breaches.
- Processing scheduled SLA checks.
- Sending email notifications asynchronously.
- Executing other tasks that should not block API requests.

## 6.6 API Design

DeskFlow exposes functionality through RESTful API endpoints.

The API follows these principles:

- Use appropriate HTTP methods and status codes.
- Organize endpoints around application resources.
- Use DTOs for input and output.
- Apply consistent validation and error responses.
- Support filtering, sorting, and pagination where appropriate.
- Document endpoints using Swagger / OpenAPI.

## 6.7 Testing Strategy

Testing focuses on verifying business logic, API behavior, and the integration of application components.

- **Unit Testing:** Verify application services and business rules independently.
- **Integration Testing:** Verify interactions between API endpoints, application services, and infrastructure components.
- **Authorization Testing:** Verify that users cannot access operations or data beyond their permissions.
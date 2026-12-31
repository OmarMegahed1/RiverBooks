# RiverBooks

RiverBooks is a **modular monolith** e-commerce API built with **.NET 8**. It demonstrates bounded contexts (Books, Users, Order Processing, Email Sending, Reporting) composed into a single deployable web application (`RiverBooks.Web`), with cross-module communication via **MediatR** commands, queries, domain events, and integration events.

The sample supports browsing books, user registration/login, shopping cart, checkout, order history, email outbox, and sales reporting.

A **React + Vite** SPA lives in [`riverbooks-web/`](riverbooks-web/README.md) — run the API first, then `npm run dev` in that folder (http://localhost:5173).

---

## Table of contents

- [Architecture overview](#architecture-overview)
- [Solution structure](#solution-structure)
- [Technology stack](#technology-stack)
- [Modules in detail](#modules-in-detail)
- [Data stores](#data-stores)
- [Request flows](#request-flows)
- [API reference](#api-reference)
- [Prerequisites](#prerequisites)
- [Getting started](#getting-started)
- [Running tests](#running-tests)
- [Configuration](#configuration)
- [Development tips](#development-tips)
- [Known limitations](#known-limitations)

---

## Architecture overview

The application follows a **modular monolith** pattern: each business area is a separate class library with its own endpoints, domain logic, and persistence, but everything runs in one process and shares a single SQL Server database (`RiverBooks`) with **schema-per-module** isolation.

```mermaid
flowchart TB
    subgraph Client["Client"]
        HTTP["REST Client / Swagger / Browser"]
    end

    subgraph Web["RiverBooks.Web (Host)"]
        FE["FastEndpoints"]
        JWT["JWT Bearer Auth"]
        MediatR["MediatR Pipeline"]
        FE --> JWT
        FE --> MediatR
    end

    subgraph Modules["Bounded Context Modules"]
        Books["RiverBooks.Books"]
        Users["RiverBooks.Users"]
        Orders["RiverBooks.OrderProcessing"]
        Email["RiverBooks.EmailSending"]
        Reporting["RiverBooks.Reporting"]
    end

    subgraph Contracts["Cross-Module Contracts"]
        BC["Books.Contracts"]
        UC["Users.Contracts"]
        OC["OrderProcessing.Contracts"]
        EC["EmailSending.Contracts"]
    end

    subgraph Shared["Shared"]
        SK["RiverBooks.SharedKernel"]
    end

    HTTP --> FE
    MediatR --> Books
    MediatR --> Users
    MediatR --> Orders
    MediatR --> Email
    MediatR --> Reporting

    Users -.-> OC
    Users -.-> BC
    Users -.-> EC
    Orders -.-> OC
    Orders -.-> UC
    Orders -.-> EC
    Reporting -.-> OC
    Reporting -.-> BC

    Books --> SK
    Users --> SK
    Orders --> SK
```



### Composition root

`RiverBooks.Web/Program.cs` is the **composition root**. It registers:

- **FastEndpoints** + Swagger + JWT authentication
- Each module's `Add*ModuleServices` extension method
- **MediatR** (handlers discovered from all module assemblies)
- **FluentValidation** pipeline behavior
- **Domain event dispatcher** (`MediatRDomainEventDispatcher`)

```mermaid
sequenceDiagram
    participant EP as FastEndpoint
    participant M as MediatR
    participant H as Command/Query Handler
    participant DB as EF Core DbContext
    participant DE as Domain Event Dispatcher

    EP->>M: Send(command)
    M->>H: Handle
    H->>DB: SaveChangesAsync
    DB->>DE: Dispatch domain events
    DE->>M: Publish(domain events)
    M-->>EP: Result
```



### Domain events vs integration events


| Concept                   | Scope                      | Example                                  | Handler location              |
| ------------------------- | -------------------------- | ---------------------------------------- | ----------------------------- |
| **Domain event**          | Inside a bounded context   | `OrderCreatedEvent`                      | OrderProcessing, EmailSending |
| **Integration event**     | Cross-module notification  | `OrderCreatedIntegrationEvent`           | Reporting                     |
| **MediatR command/query** | Explicit cross-module call | `CreateOrderCommand`, `BookDetailsQuery` | Any module                    |


Domain events are raised by aggregates (`Order`, `ApplicationUser`) and dispatched after a successful `SaveChangesAsync`. Integration events are published explicitly by handlers (e.g. after an order is created) so other modules can react without referencing domain types.

---

## Solution structure

```
RiverBooks/
├── RiverBooks.Web/                 # ASP.NET Core host, Program.cs, appsettings
├── RiverBooks.sln
│
├── Books Module/
│   ├── RiverBooks.Books/           # Catalog CRUD, EF BookDbContext (schema: Books)
│   ├── RiverBooks.Books.Contracts/ # BookDetailsQuery for other modules
│   └── RiverBooks.Books.Tests/     # FastEndpoints integration tests
│
├── Users Module/
│   ├── RiverBooks.Users/           # Identity, cart, addresses (schema: Users)
│   └── RiverBooks.Users.Contracts/ # User/address queries, integration events
│
├── OrderProcessing Module/
│   ├── RiverBooks.OrderProcessing/ # Orders, Redis address cache (schema: OrderProcessing)
│   ├── OrderProcessing.Contracts/  # CreateOrderCommand, OrderCreatedIntegrationEvent
│   └── RiverBooks.OrderProcessing.Tests/  # ArchUnit architecture tests
│
├── EmailSending Module/
│   ├── RiverBooks.EmailSending/    # MongoDB outbox, SMTP background worker
│   └── RiverBooks.EmailSending.Contracts/  # SendEmailCommand
│
├── Reporting Module/
│   └── RiverBooks.Reporting/       # Dapper reports, event ingestion (schema: Reporting)
│
└── RiverBooks.SharedKernel/        # DomainEventBase, IDomainEventDispatcher
```

### Project dependency graph

```mermaid
flowchart LR
    Web["RiverBooks.Web"]
    Books["RiverBooks.Books"]
    Users["RiverBooks.Users"]
    Orders["RiverBooks.OrderProcessing"]
    Email["RiverBooks.EmailSending"]
    Reporting["RiverBooks.Reporting"]
    SK["SharedKernel"]

    Web --> Books
    Web --> Users
    Web --> Orders
    Web --> Email
    Web --> Reporting

    Users --> SK
    Users --> Books.Contracts
    Users --> OrderProcessing.Contracts
    Users --> EmailSending.Contracts

    Orders --> OrderProcessing.Contracts
    Orders --> Users.Contracts
    Orders --> EmailSending.Contracts

    Reporting --> OrderProcessing.Contracts
    Reporting --> Books.Contracts

    Email --> EmailSending.Contracts
    Books --> Books.Contracts
```



Modules **never reference each other's implementation projects** directly. Cross-module calls go through **Contracts** assemblies (queries, commands, integration events) and **MediatR**.

---

## Technology stack


| Layer            | Technology                                                  |
| ---------------- | ----------------------------------------------------------- |
| Runtime          | .NET 8                                                      |
| Web API          | [FastEndpoints](https://fast-endpoints.com/) 5.x            |
| Auth             | JWT Bearer (FastEndpoints.Security)                         |
| CQRS / messaging | MediatR 12                                                  |
| Validation       | FluentValidation                                            |
| ORM              | Entity Framework Core 8 (SQL Server)                        |
| Ad-hoc SQL       | Dapper                                                      |
| Document store   | MongoDB (email outbox)                                      |
| Cache            | Redis (StackExchange.Redis)                                 |
| Email            | MailKit / MimeKit                                           |
| Logging          | Serilog                                                     |
| Testing          | xUnit, FastEndpoints.Testing, FluentAssertions, ArchUnitNET |


---

## Modules in detail

### Books (`RiverBooks.Books`)

Manages the book catalog.

- **Schema:** `Books.Books`
- **DbContext:** `BookDbContext`
- **Seeded data:** Three Tolkien books (see [Seeded books](#seeded-books))
- **Endpoints:** List, get by id, create, update price, delete
- **Cross-module:** `BookDetailsQuery` handler lets Users and Reporting look up book title/author/price

### Users (`RiverBooks.Users`)

Handles authentication, cart, and addresses.

- **Schema:** `Users` (ASP.NET Identity tables + cart + addresses)
- **DbContext:** `UsersDbContext`
- **Auth:** ASP.NET Identity Core + JWT with `EmailAddress` claim
- **Cart:** Items keyed by `BookId`; adding the same book merges quantities
- **Addresses:** Adding an address raises `AddressAddedEvent` → integration event → Redis cache update in OrderProcessing

### Order Processing (`RiverBooks.OrderProcessing`)

Creates and stores orders.

- **Schema:** `OrderProcessing.Orders`, `OrderProcessing.OrderItem`
- **DbContext:** `OrderProcessingDbContext` (dispatches domain events on save)
- **Address cache:** Read-through Redis cache (`ReadThroughOrderAddressCache`) — tries Redis first, falls back to Users module via MediatR
- **On order create:** `OrderCreatedEvent` triggers confirmation email + `OrderCreatedIntegrationEvent` for reporting

### Email Sending (`RiverBooks.EmailSending`)

Implements the **outbox pattern** with MongoDB.

1. `SendEmailCommand` → insert `EmailOutboxEntity` into MongoDB (`dateTimeUtcProcessed: null`)
2. `EmailSendingBackgroundService` polls every 10 seconds
3. `MimeKitEmailSender` attempts SMTP delivery to `localhost:25`
4. On success, MongoDB document is updated with `dateTimeUtcProcessed`

### Reporting (`RiverBooks.Reporting`)

Two reporting strategies:


| Endpoint         | Strategy            | Data source                                                                    |
| ---------------- | ------------------- | ------------------------------------------------------------------------------ |
| `GET /topsales`  | **Reach-in query**  | Live join across `Books` + `OrderProcessing` schemas (Dapper)                  |
| `GET /topsales2` | **Event ingestion** | `Reporting.MonthlyBookSales` table populated by `OrderCreatedIntegrationEvent` |


The ingestion table is created automatically on first sale via `OrderIngestionService`.

---

## Data stores

All EF modules share one SQL Server database (`RiverBooks`) with separate schemas. MongoDB and Redis are separate services.

```mermaid
flowchart TB
    subgraph SQL["SQL Server (LocalDB): RiverBooks"]
        BooksSchema["Books.*"]
        UsersSchema["Users.*"]
        OrdersSchema["OrderProcessing.*"]
        ReportingSchema["Reporting.MonthlyBookSales"]
    end

    subgraph Mongo["MongoDB: RiverBooksEmail"]
        Outbox["EmailOutboxEntityCollection"]
    end

    subgraph Redis["Redis :6379"]
        AddrCache["Order address cache"]
    end

    BooksMod["Books module"] --> BooksSchema
    UsersMod["Users module"] --> UsersSchema
    OrdersMod["OrderProcessing module"] --> OrdersSchema
    ReportingMod["Reporting module"] --> OrdersSchema
    ReportingMod --> ReportingSchema
    EmailMod["Email module"] --> Outbox
    OrdersMod --> AddrCache
```



### Seeded books


| Title                      | Id                                     | Price  |
| -------------------------- | -------------------------------------- | ------ |
| The Fellowship of the Ring | `A89F6CD7-4693-457B-9009-02205DBBFE45` | $10.99 |
| The Two Towers             | `E4FA19BF-6981-4E50-A542-7C9B26E9EC31` | $11.99 |
| The Return of the King     | `17C61E41-3953-42CD-8F88-D3F698869B35` | $12.99 |


---

## Request flows

### Checkout flow

```mermaid
sequenceDiagram
    actor User
    participant API as POST /cart/checkout
    participant Cart as CheckoutCartHandler
    participant OP as CreateOrderCommandHandler
    participant Redis as Address Cache
    participant SQL as OrderProcessing DB
    participant DE as Domain Events
    participant Email as SendConfirmationEmail
    participant Rpt as Reporting Ingestion

    User->>API: JWT + address IDs
    API->>Cart: CheckoutCartCommand
    Cart->>Cart: Load cart items for EmailAddress claim
    Cart->>OP: CreateOrderCommand (MediatR)
    OP->>Redis: Get shipping/billing address
    Redis-->>OP: OrderAddress
    OP->>SQL: Save Order
    SQL->>DE: OrderCreatedEvent
    DE->>Email: Queue confirmation email (MongoDB)
    DE->>Rpt: OrderCreatedIntegrationEvent
    Cart->>Cart: Clear cart
    API-->>User: 200 + new order ID
```



### Email outbox flow

```mermaid
flowchart LR
    A["User created / Order placed"] --> B["SendEmailCommand"]
    B --> C["MongoDB outbox<br/>processed = null"]
    C --> D["Background service<br/>every 10s"]
    D --> E{"SMTP localhost:25"}
    E -->|Success| F["Set dateTimeUtcProcessed"]
    E -->|Fail| C
```



### Adding multiple books to cart

Each `POST /cart` adds **one book line**. Different `bookId` values create separate cart rows; the same `bookId` merges quantities. One `POST /cart/checkout` purchases the entire cart.

---

## API reference

Base URL (Development): **[http://localhost:5125](http://localhost:5125)**

Swagger UI: **[http://localhost:5125/swagger](http://localhost:5125/swagger)**

A full REST Client file is at `RiverBooks.Web/RiverBooks.Web.http`.

### Books


| Method | Route                      | Auth      | Description                              |
| ------ | -------------------------- | --------- | ---------------------------------------- |
| GET    | `/books`                   | Anonymous | List all books                           |
| GET    | `/books/{id}`              | Anonymous | Get book by id (404 if missing)          |
| POST   | `/books`                   | Anonymous | Create book (409 if duplicate id)        |
| POST   | `/books/{id}/pricehistory` | Anonymous | Update price (404 if missing)            |
| DELETE | `/books/{id}`              | Anonymous | Delete book (always 204 today; 404 TODO) |


### Users & cart


| Method | Route              | Auth      | Description                   |
| ------ | ------------------ | --------- | ----------------------------- |
| POST   | `/users`           | Anonymous | Register (422 if email taken) |
| POST   | `/users/login`     | Anonymous | Returns JWT string            |
| GET    | `/users/addresses` | JWT       | List addresses for token user |
| POST   | `/users/addresses` | JWT       | Add address                   |
| POST   | `/cart`            | JWT       | Add/update cart item          |
| GET    | `/cart`            | JWT       | List cart items               |
| POST   | `/cart/checkout`   | JWT       | Create order from cart        |
| GET    | `/orders`          | JWT       | List orders for token user    |


### Operations & reporting


| Method | Route                     | Auth      | Description                  |
| ------ | ------------------------- | --------- | ---------------------------- |
| GET    | `/emails`                 | Anonymous | List MongoDB email outbox    |
| POST   | `/flushcache`             | Anonymous | Redis FLUSHDB (testing only) |
| GET    | `/topsales?month=&year=`  | Anonymous | Live SQL report              |
| GET    | `/topsales2?month=&year=` | Anonymous | Ingested report              |


JWT must include the `EmailAddress` claim (set automatically at login). The token **is** the identity — there is no server-side session.

---

## Prerequisites


| Requirement                                                       | Version / notes                                                      |
| ----------------------------------------------------------------- | -------------------------------------------------------------------- |
| [.NET SDK](https://dotnet.microsoft.com/download)                 | **8.0** (project targets `net8.0`)                                   |
| SQL Server LocalDB                                                | `(localdb)\mssqllocaldb` (included with Visual Studio / SQL Express) |
| [Docker Desktop](https://www.docker.com/products/docker-desktop/) | For Redis and MongoDB (recommended)                                  |
| EF Core tools                                                     | `dotnet tool install --global dotnet-ef`                             |
| Optional                                                          | VS Code REST Client extension or Visual Studio for `.http` file      |


---

## Getting started

### 1. Clone and restore

```powershell
cd "RiverBooks Project"
dotnet restore RiverBooks.sln
dotnet build RiverBooks.sln
```

> **Tip:** Stop a running `RiverBooks.Web` process before rebuilding — file locks on DLLs will cause build errors.

### 2. Start Redis and MongoDB (Docker)

There is no `docker-compose.yml` in the repo. Start containers manually:

```powershell
docker run -d --name riverbooks-redis -p 6379:6379 redis:latest
docker run -d --name riverbooks-mongo -p 27017:27017 mongo:latest
```

Verify:

```powershell
docker ps
```

### 3. Create and migrate the SQL database

Ensure LocalDB is running:

```powershell
sqllocaldb start mssqllocaldb
```

Create the database (optional — migrations can create it):

```powershell
sqlcmd -S "(localdb)\mssqllocaldb" -Q "IF DB_ID('RiverBooks') IS NULL CREATE DATABASE [RiverBooks];"
```

Apply **three separate EF migrations** (one DbContext each):

```powershell
dotnet ef database update --project RiverBooks.Books --startup-project RiverBooks.Web --context BookDbContext

dotnet ef database update --project RiverBooks.Users --startup-project RiverBooks.Web --context UsersDbContext

dotnet ef database update --project RiverBooks.OrderProcessing --startup-project RiverBooks.Web --context OrderProcessingDbContext
```

The Books migration seeds the three Tolkien titles. The Reporting schema (`Reporting.MonthlyBookSales`) is created automatically on first ingested sale.

### 4. Run the API

```powershell
dotnet run --project RiverBooks.Web --launch-profile http
```


| URL                                                            | Purpose              |
| -------------------------------------------------------------- | -------------------- |
| [http://localhost:5125/swagger](http://localhost:5125/swagger) | Interactive API docs |
| [http://localhost:5125/books](http://localhost:5125/books)     | Quick health check   |


### 5. Exercise the API

Open `RiverBooks.Web/RiverBooks.Web.http` in VS Code (REST Client) or Rider.

**Recommended first-time flow:**

1. `GET /books` — confirm API is up
2. `POST /users` — register (skip if 422 "already taken")
3. `POST /users/login` — copy token into `@token` variable
4. `POST /users/addresses` — add a shipping address
5. `GET /users/addresses` — copy address id(s) for checkout
6. `POST /cart` — add book(s); repeat with different `bookId` for multiple books
7. `GET /cart` — verify cart
8. `POST /cart/checkout` — place order
9. `GET /orders` — view order history
10. `GET /emails` — view outbox in API (or MongoDB Compass)
11. `GET /topsales?month=5&year=2026` — live report after orders exist

**MongoDB Compass connection:** `mongodb://localhost:27017` → database `RiverBooksEmail` → collection `EmailOutboxEntityCollection`

**SSMS / Azure Data Studio:** Server `(localdb)\mssqllocaldb`, database `RiverBooks`, Windows Authentication.

---

## Running tests

Integration tests use a separate database: `**RiverBooks.Testing`** (`appsettings.Testing.json`).

### Prepare test database

```powershell
sqlcmd -S "(localdb)\mssqllocaldb" -Q "IF DB_ID('RiverBooks.Testing') IS NULL CREATE DATABASE [RiverBooks.Testing];"

dotnet ef database update --project RiverBooks.Books --startup-project RiverBooks.Web --context BookDbContext --connection "Server=(localdb)\mssqllocaldb;Integrated Security=true;Initial Catalog=RiverBooks.Testing;"
```

### Run tests

```powershell
dotnet test RiverBooks.sln
```


| Project                            | Tests                             | Requirements                                          |
| ---------------------------------- | --------------------------------- | ----------------------------------------------------- |
| `RiverBooks.Books.Tests`           | 5 FastEndpoints integration tests | LocalDB test DB, **Redis** on 6379, Mongo recommended |
| `RiverBooks.OrderProcessing.Tests` | 1 ArchUnit test                   | No infrastructure                                     |


Tests set `ASPNETCORE_ENVIRONMENT=Testing` automatically via FastEndpoints.Testing.

---

## Configuration

### `appsettings.json` (Development)


| Key                                                 | Purpose                        | Default                     |
| --------------------------------------------------- | ------------------------------ | --------------------------- |
| `ConnectionStrings:BooksConnectionString`           | Books EF                       | LocalDB → `RiverBooks`      |
| `ConnectionStrings:UsersConnectionString`           | Users EF                       | LocalDB → `RiverBooks`      |
| `ConnectionStrings:OrderProcessingConnectionString` | Orders EF + reach-in reporting | LocalDB → `RiverBooks`      |
| `ConnectionStrings:ReportingConnectionString`       | Ingestion reporting            | LocalDB → `RiverBooks`      |
| `Auth:JwtSecret`                                    | JWT signing key                | Placeholder (demo only)     |
| `MongoDB:ConnectionString`                          | Email outbox                   | `mongodb://localhost:27017` |
| `MongoDB:DatabaseName`                              | Mongo database                 | `RiverBooksEmail`           |


### Hardcoded (not yet in config)


| Component | Value            | File                                         |
| --------- | ---------------- | -------------------------------------------- |
| Redis     | `localhost:6379` | `RedisOrderAddressCache.cs`, `FlushCache.cs` |
| SMTP      | `localhost:25`   | `MimeKitEmailSender.cs`                      |


### Environments


| Environment | Config files                                        | Database                                  |
| ----------- | --------------------------------------------------- | ----------------------------------------- |
| Development | `appsettings.json` + `appsettings.Development.json` | `RiverBooks`                              |
| Testing     | `appsettings.Testing.json`                          | `RiverBooks.Testing` (Books + Users only) |


---

## Development tips

### REST Client variables

In `RiverBooks.Web.http`:

```http
@HostAddress = http://localhost:5125
@token = <paste JWT after login>
```

Use `@HostAddress` (not a name with dots like `RiverBooks.Web_HostAddress`) — dots break REST Client variable parsing.

### Token identity

The Bearer token determines the user for all protected routes. Logging in as user A but sending user B's token means **all cart/order operations run as user B**.

### Email `dateTimeUtcProcessed: null`

Expected when no SMTP server listens on `localhost:25`. Emails are still **queued in MongoDB**. For local delivery testing, run [smtp4dev](https://github.com/rnwood/smtp4dev) or similar on port 25.

### Flush cache

`POST /flushcache` runs Redis `FLUSHDB`. Use only to reset address cache during testing — not required for normal operation.

---

## Known limitations

This is a **training/demo** codebase. Several items are intentional exercises (marked with `TODO` in source):


| Area                                   | Status                                              |
| -------------------------------------- | --------------------------------------------------- |
| Book mutations (create/update/delete)  | No staff role / auth                                |
| `/emails`, `/flushcache`, `/topsales`* | Anonymous access                                    |
| JWT secret                             | Hardcoded in appsettings                            |
| Redis / SMTP                           | Hardcoded `localhost`                               |
| Delete book                            | Always returns 204 (404 not implemented)            |
| Confirmation email body                | Counts line items, not total quantity               |
| SMTP delivery                          | Requires local mail server or provider config       |
| Checkout                               | No empty-cart guard; address ownership not verified |


See inline `TODO` comments in the codebase for the full list of planned improvements.

---

## Troubleshooting


| Symptom                                        | Likely cause                            | Fix                                              |
| ---------------------------------------------- | --------------------------------------- | ------------------------------------------------ |
| Build: "file is being used by another process" | API still running                       | Stop `RiverBooks.Web` process                    |
| Cannot open database "RiverBooks"              | DB not created / migrations not applied | Run EF migrations (step 3)                       |
| Redis connection errors at startup             | Docker not running                      | `docker start riverbooks-redis`                  |
| MongoDB outbox errors                          | Mongo container down                    | `docker start riverbooks-mongo`                  |
| `Error processing outbox: connection refused`  | No SMTP on port 25                      | Expected locally; emails stay in MongoDB         |
| Checkout 404 on addresses                      | Wrong address GUID or cache miss        | Add address, use IDs from `GET /users/addresses` |
| 401 on cart/orders                             | Expired or wrong JWT                    | Re-login, update `@token`                        |
| 422 on create user                             | Email already registered                | Skip create, use login                           |
| Tests fail on Books.Tests                      | Missing `RiverBooks.Testing` or Redis   | See [Running tests](#running-tests)              |
| `/topsales` empty GUIDs                        | Dapper mapping issue                    | Fixed: SQL uses `b.Id as BookId`                 |


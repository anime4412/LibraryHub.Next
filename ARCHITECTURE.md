# Architecture

> Updated on 2026-12-14 (LibraryHub.Online — PostgreSQL 16 Neon + Render Docker)

## Overview
`LibraryHub.Online` is a full-stack library management and smart circulation platform built on **ASP.NET Core (.NET 10)** using **Clean Architecture**. It combines server-rendered Razor Views (`Bootstrap 5` in `@layer bootstrap` + custom Atelier design system with 100% monochrome `stroke="currentColor"` SVG icons and WCAG AA+ Light/Dark Mode), a RESTful Minimal API (`95+` routes under `/api/v1/*`), **3 real-time SignalR hubs** (`/hubs/notifications`, `/hubs/support`, `/hubs/blog`), **EF Core 10** persistence on **PostgreSQL 16 (Neon Serverless)** with **41 tables** (`AspNetUsers` + 40 domain tables), a dynamic 3D CSS curved bookshelf (`IsNewArrival` `MỚI` badge + `BroadcastChannel` sync + Lazy-loaded Three.js + local WebP covers), offline SVG analytics dashboards, **QRCoder** + **jsQR** counter scanning, **EMVCo NAPAS 247 VietQR** fine payments with SePay/Casso webhook reconciliation, **Reader Reputation Score (/100)**, **Blog & Isolated SignalR Realtime Discussion Rooms** (replacing `/help`), Vietnamese human-readable Audit Logs, and a **Google Gemini SSE Streaming** AI assistant (`/api/v1/help/chat/stream`).

## System Diagram
```
+-------------------------------------------------------------------------+
| Browser Client (Razor Views + Bootstrap 5 + Vanilla ES6 JS)             |
| - Public/Reader: / , /catalog , /books/{id} , /blog , /blog/{id} ,      |
|                  /me/* , /support (/help -> 302 /blog)                  |
| - Admin 2-Pane Workspace: /admin/* , SVG Analytics , <dialog> Modals    |
| - CSS 3D Shelf (0% idle CPU, WebP) + Lazy Three.js | Monochrome SVGs    |
| - QR Scanner (jsQR) | Gemini SSE Chatbot | 1-Click Quick Login (3 roles)|
+-------------------------------+-----------------------------------------+
                                | HTTPS / JSON / SSE / WebSockets
                                v
+-------------------------------------------------------------------------+
| Presentation & Host Layer: src/LibraryHub.Web                           |
| - Program.cs (DI, Identity RequireConfirmedEmail=false, OAuth,          |
|               DataProtection, Migrations, BlogSchemaInitializer, Seeds) |
| - 7 MVC Controllers (Home, Admin, Stage3, Auth, BorrowCart, Help, Blog) |
| - Minimal API: Api.cs (95+ /api/v1/* incl. /blog/*, /help/chat/stream)  |
|                + QrAndVietQrService.cs (/qr/*.svg) + VietQrWebhookSvc   |
| - 3 SignalR Hubs: NotificationHub, SupportHub, BlogHub (/hubs/blog)     |
| - Workers: PickupExpirationWorker (5 min), BorrowReminderEmailService   |
| - Helpers: AuditHelper, AuditLogFormatter, GeminiChatbotService (SSE),  |
|            CatalogReadCache (BooksById, RatingsByBookId),               |
|            SmartSearchHelper, InitialAccountSeeder, InitialBlogSeeder   |
+-------------------------------+-----------------------------------------+
                                | Interfaces & Contracts
                                v
+-------------------------------------------------------------------------+
| Application Layer: src/LibraryHub.Application                           |
| - BorrowService, ReservationService, BusinessPolicies                   |
| - Contracts (ILibraryStore, IBorrowService, IReservationService, ...)   |
| - PermissionCatalog, SupportServices (QuickHelp, RuleBasedChatbot)      |
+-------------------------------+-----------------------------------------+
                                | Implements ILibraryStore & Domain Rules
                                v
+-------------------------------------------------------------------------+
| Infrastructure Layer: src/LibraryHub.Infrastructure                     |
| - LibraryDbContext (EF Core 10 + IdentityDbContext + SQL FOR UPDATE)    |
| - BookLifecycleService, BlogSchemaInitializer, PermissionSeeder,        |
|   SmtpEmailSender, NotificationPublisher, SystemClock                   |
| - PostgreSQL 16 (Neon Singapore, SSL Require) -> 41 Tables              |
+-------------------------------+-----------------------------------------+
                                | References Core Models
                                v
+-------------------------------------------------------------------------+
| Domain Layer: src/LibraryHub.Domain (Zero External Dependencies)        |
| - DomainModel.cs (40 Entities incl. BlogPost, BlogChatMessage,          |
|   BlogPostLike, Book.IsNewArrival; SoftDeletableEntity; DomainRuleEx)   |
| - VietnameseEnumExtensions.cs (Localized enum labels)                   |
+-------------------------------------------------------------------------+
```

## Components

### 1. LibraryHub.Domain
- **Purpose:** Core enterprise entities, domain invariants, enums, and domain exception types with zero infrastructure dependencies.
- **Location:** `src/LibraryHub.Domain` ([DomainModel.cs](file:///d:/test/LibraryHub.Next/LibraryHub.Next/src/LibraryHub.Domain/DomainModel.cs), [VietnameseEnumExtensions.cs](file:///d:/test/LibraryHub.Next/LibraryHub.Next/src/LibraryHub.Domain/VietnameseEnumExtensions.cs))
- **Dependencies:** None (pure .NET 10 class library).
- **Dependents:** `LibraryHub.Application`, `LibraryHub.Infrastructure`, `LibraryHub.Web`.
- **Key Entities (40 domain tables + `AspNetUsers` = 41 tables):** `Book` (with `IsNewArrival`), `Category`, `Author`, `Publisher`, `Shelf`, `Reader`, `ReaderFeaturedBook`, `Employee`, `Position`, `EmployeeStatusOption`, `StaffAccount`, `Role`, `Permission`, `RolePermission`, `UserPermission`, `BorrowSlip`, `BorrowDetail`, `BorrowReturn`, `Reservation`, `Fine`, `FineDetail`, `SystemSettings`, `BookFavorite`, `BookComment`, `BookCommentLike`, `BookRating`, `BookViewHistory`, `ReadingHistory`, `ProfileComment`, `ProfileTagPin`, `CommentReport`, `BlogPost`, `BlogChatMessage`, `BlogPostLike`, `SupportTicket`, `SupportMessage`, `Notification`, `AuditLog`, `PaymentWebhookLog`, `EmailDispatchLog`.

### 2. LibraryHub.Application
- **Purpose:** Encapsulates library circulation rules, fine calculations, reservation queues, permission catalog constants, and application service contracts.
- **Location:** `src/LibraryHub.Application` ([BorrowService.cs](file:///d:/test/LibraryHub.Next/LibraryHub.Next/src/LibraryHub.Application/BorrowService.cs), [ReservationService.cs](file:///d:/test/LibraryHub.Next/LibraryHub.Next/src/LibraryHub.Application/ReservationService.cs), [BusinessPolicies.cs](file:///d:/test/LibraryHub.Next/LibraryHub.Next/src/LibraryHub.Application/BusinessPolicies.cs), [Contracts.cs](file:///d:/test/LibraryHub.Next/LibraryHub.Next/src/LibraryHub.Application/Contracts.cs), [PermissionCatalog.cs](file:///d:/test/LibraryHub.Next/LibraryHub.Next/src/LibraryHub.Application/PermissionCatalog.cs), [SupportServices.cs](file:///d:/test/LibraryHub.Next/LibraryHub.Next/src/LibraryHub.Application/SupportServices.cs))
- **Dependencies:** `LibraryHub.Domain`.
- **Dependents:** `LibraryHub.Infrastructure`, `LibraryHub.Web`, `LibraryHub.UnitTests`.

### 3. LibraryHub.Infrastructure
- **Purpose:** EF Core Code First persistence, SQL Server transactional row-level locking (`WITH (UPDLOCK, ROWLOCK)`), Identity user store, book suspension/maintenance lifecycle, permission seeding, notifications, and SMTP email delivery.
- **Location:** `src/LibraryHub.Infrastructure` ([LibraryDbContext.cs](file:///d:/test/LibraryHub.Next/LibraryHub.Next/src/LibraryHub.Infrastructure/LibraryDbContext.cs), [BookLifecycleService.cs](file:///d:/test/LibraryHub.Next/LibraryHub.Next/src/LibraryHub.Infrastructure/BookLifecycleService.cs), [InfrastructureServices.cs](file:///d:/test/LibraryHub.Next/LibraryHub.Next/src/LibraryHub.Infrastructure/InfrastructureServices.cs), [PermissionSeeder.cs](file:///d:/test/LibraryHub.Next/LibraryHub.Next/src/LibraryHub.Infrastructure/PermissionSeeder.cs), [Identity.cs](file:///d:/test/LibraryHub.Next/LibraryHub.Next/src/LibraryHub.Infrastructure/Identity.cs), `Migrations/`)
- **Dependencies:** `LibraryHub.Domain`, `LibraryHub.Application`, `EntityFrameworkCore.SqlServer`, `Identity.EntityFrameworkCore`.
- **Dependents:** `LibraryHub.Web`, `LibraryHub.UnitTests`, `LibraryHub.IntegrationTests`.

### 4. LibraryHub.Web
- **Purpose:** Composition root, MVC + Razor UI, `/api/v1` Minimal API endpoints, `/qr/*` SVG generators, SignalR real-time hubs, background sweep worker, AI chatbot integration, and responsive frontend assets.
- **Location:** `src/LibraryHub.Web` ([Program.cs](file:///d:/test/LibraryHub.Next/LibraryHub.Next/src/LibraryHub.Web/Program.cs), [Api.cs](file:///d:/test/LibraryHub.Next/LibraryHub.Next/src/LibraryHub.Web/Api.cs), [QrAndVietQrService.cs](file:///d:/test/LibraryHub.Next/LibraryHub.Next/src/LibraryHub.Web/QrAndVietQrService.cs), `Controllers/`, `Views/`, `wwwroot/`)
- **Dependencies:** `LibraryHub.Application`, `LibraryHub.Infrastructure`, `QRCoder`, `Authentication.Google`, `Authentication.Facebook`.
- **Dependents:** `LibraryHub.UnitTests`, `LibraryHub.IntegrationTests`.

### 5. Automated Test Suites
- **Purpose:** Unit tests (InMemory EF Core & pure policy logic) and end-to-end HTTP/SQL Server integration tests via `WebApplicationFactory<Program>`.
- **Location:** `tests/LibraryHub.UnitTests`, `tests/LibraryHub.IntegrationTests`
- **Dependencies:** `xUnit v3`, `Microsoft.AspNetCore.Mvc.Testing`, `Microsoft.EntityFrameworkCore.InMemory`.

## Data Flow

1. **Borrow -> Pickup -> Return -> VietQR Fine -> Audit Trail:**
   - Reader selects books into `localStorage` borrow cart -> `POST /api/v1/borrows` (requires `X-LibraryHub-Request: XMLHttpRequest` + `Idempotency-Key`) -> `BorrowService.CreateAsync` locks reader row, enforces card expiry, `MaxBorrowBooks`, `MinimumAge`, unpaid fines block, and overdue block -> saves `BorrowSlip` (`PendingApproval`).
   - Librarian approves/delivers in `/admin/circulation` (or scans QR `/qr/slip/{id}.svg` via `jsQR` camera / image / USB scanner calling `GET /api/v1/circulation/lookup`) -> stock decrements cleanly inside SQL transaction -> SignalR notifies reader.
   - Partial/full return checks condition (`Intact`, `Damaged`, `Lost`) -> calculates late/damage/lost `Fine` -> writes off lost/100%-damaged stock.
   - Reader views EMVCo NAPAS 247 VietQR on `/me/fines` (`/qr/vietqr/{fineId}.svg`) and submits `POST /api/v1/fines/{id}/submit-transfer` (`PendingApproval`) -> Staff verifies via `approve-transfer` or `reject-transfer` -> `AuditHelper` appends structured before/after diffs to `AuditLogs` (rendered in Vietnamese by `AuditLogFormatter` on `/admin/audit-logs`).
2. **Blog Community, Isolated SignalR Rooms & Likes (`/blog`, `/blog/{id}`, `/hubs/blog`):**
   - `/help` redirects (`302`) to `/blog`. Authenticated users publish posts (`POST /api/v1/blog/posts`) with client-side compressed WebP images stored in DB (`/api/v1/blog/posts/{id}/image`) and optional attached books (with direct `+ Giỏ mượn` button).
   - Each post owns an isolated SignalR group `blog-post-{id}` on `/hubs/blog` supporting realtime chat, replies, `PUT /api/v1/blog/posts/{id}` editing, pinning, chat locking, and deletion.
   - Toggling hearts (`POST /api/v1/blog/posts/{id}/like`) syncs `BlogPostLikes` & `LikeCount` live across `/blog` cards, the dedicated **"Tim bạn thích"** shelf (`#blog-liked-shelf`, `/blog?liked=true`), and **"Chi tiết lượt thả tim"** (`#blog-like-breakdown` with liker names & role badges).
3. **Gemini SSE Streaming AI Assistant & Support Escalation:**
   - Rendered on non-`/admin` routes (`_Layout.cshtml`). Streams personalized answers via `POST /api/v1/help/chat/stream` using live catalog context + **Reader Reputation Score (/100)**, active borrows, fines, favorites, and current book, with inline `+ Giỏ` buttons, `[FOLLOWUPS]` chips, and 1-click support ticket escalation (`POST /api/v1/support/tickets`).
4. **Background Sweep (`PickupExpirationWorker` & `BorrowReminderEmailService`):**
   - Runs every 5 minutes: expires uncollected `ApprovedAwaitingPickup` slips & `ReadyToBorrow` reservations, transitions overdue active slips, dispatches due-soon/overdue SignalR notifications, and runs deduplicated SMTP email reminder sweeps (`EmailDispatchLogs`).

## Integration Points

| External Service / System | Type | Purpose |
|---|---|---|
| PostgreSQL 16 (Neon Singapore) | Relational Database (EF Core 10 + Npgsql) | Primary transactional store (41 tables) with `SELECT ... FOR UPDATE` row locking & SSL Require |
| Google Gemini API | External HTTP Streaming SSE (`HttpClient("Gemini")`) | Personalized streaming AI reader assistant (`/api/v1/help/chat/stream`), falls back to rule-based help if unconfigured |
| Google & Facebook OAuth 2.0 | External Identity Providers | Optional external reader login & account linking (`AuthController`), alongside instant activation registration (`RequireConfirmedEmail = false`) & 1-click Quick Login |
| SMTP Mail Server | Email (`System.Net.Mail.SmtpClient`) | Automated due-soon/overdue reminders, VietQR receipts, and password-reset emails (`EmailDispatchLogs`) |
| SignalR WebSockets | Internal Real-Time Push | 3 hubs: `/hubs/notifications`, `/hubs/support`, and `/hubs/blog` (isolated per-post discussion rooms) |
| EMVCo NAPAS 247 VietQR + SePay/Casso | QR Payload (`QRCoder`) + Webhooks | Local SVG VietQR generation & automated idempotent fine reconciliation (`/webhooks/sepay`, `/webhooks/casso`, `PaymentWebhookLogs`) |

## Conventions
- **Naming & Language:** C# PascalCase with localized Vietnamese UI (`Display(Name = ...)` attributes, `VietnameseUi`, `ProblemDetails` messages in Vietnamese); internal domain codes in dotted lowercase (`reader.unpaid_fines`).
- **Structure:** Strict Clean Architecture (`Domain` <- `Application` <- `Infrastructure` <- `Web`); Central Package Management (`Directory.Packages.props`); strict compiler flags (`TreatWarningsAsErrors=true`, `Nullable=enable`).
- **Concurrency & Safety:** Optimistic `RowVersion` timestamps across `Entity`, soft deletion (`SoftDeletableEntity`), PostgreSQL `FOR UPDATE` row locks on circulation & fine mutations, CSRF verification via `X-LibraryHub-Request: XMLHttpRequest` filter on `/api/v1`, safe URL validation (`IsSafeUrl`), and `Idempotency-Key` enforcement on critical mutations.
- **UI, Performance & Accessibility:** Layered Bootstrap 5 CSS (`@import ... layer(bootstrap)`) overridden by `design-system.css` and `atelier-theme.css`; 100% monochrome SVG icons (`stroke="currentColor"`) with WCAG AA+ Light/Dark contrast; local WebP covers (`seed-*.webp`) + expanded `CatalogReadCache` (`BooksById`, `RatingsByBookId`); pure CSS 3D curved shelf (`0%` idle CPU, `IsNewArrival` `MỚI` badge) + Lazy Three.js on click; native `IntersectionObserver` (heavy GSAP/Lenis/SplitText/anime.js/bootstrap.bundle removed; `domcontentloaded ~1.1s`); native `<dialog>` modals and independent 2-pane scrolling on `/admin/*`.
- **Testing:** xUnit v3 (`62/62` unit tests passing in `LibraryHub.Online`, `50/50` in `LibraryHub.Next`).

## Technical Debt
- [ ] `src/LibraryHub.Web/LibraryHub.Web.csproj` suppresses `AD0001` (`<NoWarn>$(NoWarn);AD0001</NoWarn>`) to work around a `RouteHandlerAnalyzer` crash in the locally installed `.NET 10.0.400-preview` SDK.
- [ ] `src/LibraryHub.Web/Api.cs` (~2,000 lines) hosts all Minimal API route groups (`MapCatalog`, `MapCirculation`, `MapCommunity`, `MapSupport`, `MapAdministration`) in one file; splitting into feature modules would improve readability.
- [ ] `IEmailSender` (`src/LibraryHub.Infrastructure/InfrastructureServices.cs`) is currently only called in `AuthController.cs`; `PickupExpirationWorker` sends in-app SignalR notifications without overdue/due-soon emails.
- [ ] `Payments:VietQr` in `src/LibraryHub.Web/appsettings.json` uses static demo bank config (`0987654321`) and relies on manual librarian approval rather than automated bank webhook verification (e.g. SePay/Casso).
- [ ] Book inventory is tracked via aggregate counters (`TotalQuantity`, `AvailableQuantity`) on `Book` rather than individual physical copy barcodes (`BookCopy`).
- [ ] Legacy RBAC API endpoints (`/api/v1/roles`, `/api/v1/permissions`, `/api/v1/employees/{id}/permission/*`) still exist in `Api.cs` even though `/admin/rbac` UI was removed.
- [ ] `tests/LibraryHub.IntegrationTests/LocalDbIntegrationTests.cs` (~2,275 lines, sequential LocalDB tests) is monolithic and slower to run in full; splitting by domain feature would speed up targeted runs.

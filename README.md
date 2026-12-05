# BookMySlot — Real-Time Seat Booking & Concurrency Engine

**BookMySlot** is a full-stack, real-time seat reservation platform built with **ASP.NET Core (.NET 10) Clean Architecture**, **PostgreSQL**, **Entity Framework Core**, **SignalR**, and **React + Tailwind CSS**.

Instead of a basic CRUD app, BookMySlot solves real-world distributed systems and concurrency problems: preventing double-booking when multiple users click the same seat simultaneously, managing 10-minute temporary seat holds with automatic background cleanup, and broadcasting live seat-map updates across connected browsers.

## 1. Problem Statement & Core Requirements

### The Problem

In ticket and appointment booking platforms (like BookMyShow or Practo), two major issues break user trust:

1. **Race Conditions (Double Booking):** If two users click the last available seat at the exact same millisecond, naive `SELECT -> UPDATE` logic lets both succeed or corrupts state.
2. **Zombie Seat Locks:** When a user selects a seat and abandons checkout without paying, that seat stays blocked indefinitely unless a background mechanism releases it.
3. **Stale UI:** Users viewing the same event see outdated seat availability unless they manually refresh the page.

### Functional & Non-Functional Requirements

* **Role-Based Access Control (RBAC):** `Admin` users create events and auto-generate seat grids; `User` accounts browse events, hold/confirm/cancel seats, and view booking history.
* **10-Minute Temporary Hold:** Clicking an available seat locks it for 10 minutes (`Held` state) and creates a `Pending` booking.
* **Optimistic Concurrency Control:** Concurrent hold attempts on the same seat must fail safely with `409 Conflict`.
* **Automatic Hold Expiry:** A background worker must periodically scan expired holds and release them back to `Available`.
* **Real-Time Sync:** Seat status changes (`Available`, `Held`, `Booked`) must push instantly to all clients viewing that event.

## 2. Why This Project Stands Out in Interviews

| Feature | Implementation Detail | Interview Talking Point |
| ----- | ----- | ----- |
| **Clean Architecture** | 4-project `.sln` (`Domain`, `Application`, `Infrastructure`, `API`) | Strict dependency inversion; `Application` defines `ISlotNotificationService`, `API` implements it via SignalR. |
| **Optimistic Concurrency** | PostgreSQL `xmin` system column mapped to `SeatSlot.Version` | Zero extra locking tables or pessimistic row locks; catches `DbUpdateConcurrencyException` and returns `409 Conflict`. |
| **Background Worker** | `HoldExpiryWorker : BackgroundService` (30s interval) | Uses `IServiceScopeFactory` to safely resolve scoped `AppDbContext` inside a Singleton hosted service. |
| **Real-Time WebSockets** | ASP.NET Core SignalR (`SlotHub`) with per-event rooms | Clients join `JoinEventRoom(eventId)` and receive targeted `SlotUpdated` broadcasts instead of global polling. |
| **Security & Auth** | PBKDF2 (`Rfc2898DeriveBytes`) + JWT Bearer + `[Authorize(Roles = "Admin")]` | Built-in cryptographic hashing with per-user random 16-byte salts and fixed-time comparison. |

## 3. High-Level Design (HLD)

### System Architecture Diagram

```mermaid
flowchart LR
    subgraph Client["Frontend (React 19 + Tailwind v4)"]
        UI["React UI & Seat Map"]
        SRClient["SignalR Client"]
    end

    subgraph API["BookMySlot.API (.NET 10)"]
        Controllers["REST Controllers (Auth, Events, Bookings)"]
        AuthMW["JWT Bearer + RBAC"]
        Hub["SlotHub (/hubs/slots)"]
        Notifier["SignalRSlotNotificationService"]
    end

    subgraph App["BookMySlot.Application"]
        Interfaces["Service Interfaces & DTOs"]
    end

    subgraph Infra["BookMySlot.Infrastructure"]
        Services["AuthService, EventService, BookingService"]
        Worker["HoldExpiryWorker (BackgroundService)"]
        EF["AppDbContext (EF Core)"]
    end

    DB[("PostgreSQL (bookmyslot_db + xmin)")]

    UI -->|"HTTPS + JWT"| AuthMW --> Controllers --> Interfaces
    Interfaces --> Services --> EF --> DB
    Worker -->|"Every 30s (IServiceScopeFactory)"| EF
    Services -->|"NotifySlotUpdatedAsync"| Notifier --> Hub
    Worker -->|"NotifySlotUpdatedAsync"| Notifier
    Hub -->|"SlotUpdated (WebSocket)"| SRClient --> UI
```

### Architecture Flow

1. **React Client (`Vite + Tailwind v4`)** authenticates via JWT, loads events over REST (`Axios`), and opens a persistent WebSocket connection to `/hubs/slots`.
2. **ASP.NET Core API (`BookMySlot.API`)** validates JWT tokens, enforces RBAC policies, routes requests to `Application` interfaces, and hosts `SlotHub`.
3. **Application Layer (`BookMySlot.Application`)** holds immutable `record` DTOs and service contracts (`IAuthService`, `IEventService`, `IBookingService`, `ISlotNotificationService`).
4. **Infrastructure Layer (`BookMySlot.Infrastructure`)** implements business logic with EF Core (`AppDbContext`), handles PostgreSQL `xmin` concurrency exceptions, and runs `HoldExpiryWorker`.
5. **PostgreSQL (`bookmyslot_db`)** stores normalized relational tables with unique composite indexes and row-version concurrency tracking.

### Solution Structure

```text
BookMySlot/
├── BookMySlot.sln
├── src/
│   ├── BookMySlot.Domain/           # Entities (User, EventSession, SeatSlot, Booking) & Enums
│   ├── BookMySlot.Application/      # DTO records & Service Interfaces
│   ├── BookMySlot.Infrastructure/   # AppDbContext, Migrations, Services, HoldExpiryWorker
│   └── BookMySlot.API/              # Controllers, SlotHub, SignalR Notifier, Program.cs
└── client/                          # React + Vite + Tailwind CSS + SignalR Frontend
    └── src/
        ├── api/client.js            # Axios instance + JWT interceptor
        ├── context/                 # AuthContext.jsx & authStore.js
        └── pages/                   # AuthPage, EventsPage, SeatMapPage, MyBookingsPage
```

## 4. Low-Level Design (LLD)

### Concurrency & Real-Time Booking Sequence

```mermaid
sequenceDiagram
    actor UserA as "User A (Browser 1)"
    actor UserB as "User B (Browser 2)"
    participant API as "BookMySlot.API"
    participant DB as "PostgreSQL (xmin)"
    participant Hub as "SignalR SlotHub"
    participant Worker as "HoldExpiryWorker"

    UserA->>API: POST /api/bookings/hold (Seat S01)
    UserB->>API: POST /api/bookings/hold (Seat S01)
    API->>DB: UPDATE SeatSlots SET Status=Held WHERE Id=S01 AND xmin=v1
    DB-->>API: 1 row updated (User A wins, new xmin=v2)
    API-->>UserA: 200 OK (Held for 10 mins)
    API->>Hub: Broadcast SlotUpdated (S01 = Held)
    Hub-->>UserB: Live UI turns S01 Amber

    API->>DB: UPDATE SeatSlots SET Status=Held WHERE Id=S01 AND xmin=v1
    DB-->>API: 0 rows updated (DbUpdateConcurrencyException)
    API-->>UserB: 409 Conflict ("Seat was just grabbed")

    alt User A Confirms within 10 mins
        UserA->>API: POST /api/bookings/{id}/confirm
        API->>DB: SET Seat=Booked, Booking=Confirmed
        API->>Hub: Broadcast SlotUpdated (S01 = Booked)
    else 10 mins Expire without Confirmation
        Worker->>DB: Scan Held seats where HoldExpiresAt <= UtcNow
        Worker->>DB: Reset Seat=Available, Booking=Expired
        Worker->>Hub: Broadcast SlotUpdated (S01 = Available)
    end
```

### Entity Relationship Diagram (PostgreSQL)

```mermaid
erDiagram
    Users ||--o{ Bookings : "places"
    EventSessions ||--o{ SeatSlots : "contains"
    SeatSlots ||--o{ Bookings : "reserved_by"

    Users {
        uuid Id PK
        string FullName
        string Email UK
        string PasswordHash
        string Role
        timestamptz CreatedAt
    }

    EventSessions {
        uuid Id PK
        string Title
        string Venue
        timestamptz StartsAt
        int TotalSeats
        decimal Price
    }

    SeatSlots {
        uuid Id PK
        uuid EventSessionId FK
        string SeatNumber
        int Status
        uuid HeldByUserId
        timestamptz HoldExpiresAt
        uint Version "xmin"
    }

    Bookings {
        uuid Id PK
        uuid UserId FK
        uuid SeatSlotId FK
        int Status
        decimal Amount
        timestamptz CreatedAt
        timestamptz ConfirmedAt
    }
```

### Seat & Booking State Machine

* **SlotStatus:** `0 = Available` → `1 = Held` (10-min lock) → `2 = Booked` (on confirm) or back to `0 = Available` (on cancel / expiry).
* **BookingStatus:** `0 = Pending` → `1 = Confirmed` / `2 = Expired` / `3 = Cancelled`.

### API & SignalR Endpoints

| Method & Route | Auth | Purpose |
| ----- | ----- | ----- |
| `POST /api/auth/register` | Public | Register User or Admin and return JWT |
| `POST /api/auth/login` | Public | Authenticate credentials and return JWT |
| `GET /api/auth/me` | Bearer | Return current authenticated user claims |
| `GET /api/events` | Public | List all events with available seat counts |
| `GET /api/events/{id}` | Public | Fetch event details and full seat grid |
| `POST /api/events` | Admin | Create event and auto-generate `S01..SN` seats |
| `POST /api/bookings/hold` | Bearer | Hold seat for 10 mins (`409` on race condition) |
| `POST /api/bookings/{id}/confirm` | Bearer | Confirm pending hold and mark seat `Booked` |
| `POST /api/bookings/{id}/cancel` | Bearer | Cancel booking and release seat to `Available` |
| `GET /api/bookings/my` | Bearer | List authenticated user's booking history |
| `WS /hubs/slots` | Public | SignalR Hub (`JoinEventRoom`, `SlotUpdated`) |

## 5. Application Screenshots

> Place your 5 output screenshots inside a `screenshots/` folder at the project root (or update the file paths below to match your image names).

### 1. Authentication (Login & Register)


### 2. Events Dashboard & Admin Event Creation


### 3. Real-Time Live Seat Map (SignalR Connected)


### 4. 10-Minute Seat Hold & Booking Confirmation


### 5. My Bookings History & Cancellation


## 6. Local Setup & Running the Project

### Prerequisites

* .NET 10 SDK
* PostgreSQL (running on `localhost:5432`)
* Node.js & npm

### 1. Backend Setup

Update `ConnectionStrings:DefaultConnection` in `src/BookMySlot.API/appsettings.json` with your PostgreSQL password, then run:

```powershell
dotnet ef database update --project src/BookMySlot.Infrastructure --startup-project src/BookMySlot.API
dotnet run --project src/BookMySlot.API
```

### 2. Frontend Setup

Set `VITE_API_URL` in `client/.env` to match your backend port, then start Vite:

```powershell
cd client
npm install
npm run dev
```

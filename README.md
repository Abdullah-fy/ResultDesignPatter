# 🎯 Result Design Pattern — ASP.NET Core Web API

A practical **ASP.NET Core 8 Web API** that demonstrates the **Result Design Pattern** applied end-to-end — from the **database / repository layer** all the way up to the **controller**. The sample domain is a simple **movie-ticket booking system** backed by **SQL Server** and **Entity Framework Core**.

---

## 📌 Why the Result Pattern?

Traditional .NET code often relies on **throwing exceptions** to signal business failures (user not found, validation error, insufficient balance …). This is problematic because:

| Problem | Result Pattern Solution |
|---|---|
| Exceptions are *expensive* at runtime | `Result` is a lightweight object — zero allocation on the happy path |
| Error semantics are hidden inside `catch` blocks | Every method **explicitly** returns `Result` or `Result<T>`, making success/failure part of the API contract |
| Callers can forget to catch | The caller **must** inspect `IsSuccess` / `IsFailure` before accessing the value |
| Hard to accumulate multiple errors | `Result` carries a `List<Error>` — you can return several validation errors at once |

> **In short:** the Result Pattern replaces exceptions-for-control-flow with a *typed, composable* object that makes error handling **explicit, predictable, and testable**.

---

## 🏗️ Architecture Overview

```
┌──────────────────────────────────────────────────────┐
│                    Presentation                      │
│              BookingController (API)                 │
│        receives Result ► returns JsonResult          │
└────────────────────────┬─────────────────────────────┘
                         │
┌────────────────────────▼─────────────────────────────┐
│                  Business Logic                      │
│                 BookingService                       │
│    validates ► orchestrates ► returns Result          │
└────────────────────────┬─────────────────────────────┘
                         │
┌────────────────────────▼─────────────────────────────┐
│                Data Access Layer                     │
│    UnitOfWork  ►  GenaricRepo<T>  ►  EF Core         │
│     every DB call returns Result<T>                  │
└────────────────────────┬─────────────────────────────┘
                         │
                   ┌─────▼─────┐
                   │ SQL Server│
                   └───────────┘
```

Every layer communicates success or failure **through `Result` / `Result<T>`** — no exceptions leak between boundaries.

---

## 📂 Project Structure

```
ResultDesignPattern/
│
├── Controllers/
│   └── BookingController.cs      # API endpoint — POST /api/Booking/NewBook
│
├── Services/
│   └── BookingService.cs         # Core business rules & validation
│
├── Repositories/
│   ├── IRepositories/
│   │   ├── IGenaricRepo.cs       # Generic repository interface
│   │   └── IUnitOfWork.cs        # Unit of Work interface
│   ├── GenaricRepo.cs            # EF Core generic repository (returns Result<T>)
│   └── UnitOfWork.cs             # Coordinates repos & SaveChangesAsync
│
├── Models/
│   ├── User.cs                   # User entity (GUID PK, Name, Balance)
│   ├── ShowTime.cs               # Movie show entity (Title, Price, Seats, Date)
│   ├── Booking.cs                # Booking junction entity
│   └── DBContext.cs              # EF Core DbContext (code-first from DB)
│
├── utils/
│   ├── Result.cs                 # ⭐ Result & Result<T> implementation
│   ├── Error.cs                  # Typed Error with Code, Message, Description
│   └── Enums.cs                  # ErrorType enum (maps to HTTP status codes)
│
├── Program.cs                    # DI registration & pipeline
├── Dockerfile                    # Multi-stage Docker build
├── appsettings.json              # Connection string config
└── ResultDesignPattern.csproj    # .NET 8 project file
```

---

## ⭐ Core Components

### `Result` & `Result<T>` — *utils/Result.cs*

The heart of the pattern. Two classes that wrap operation outcomes:

```csharp
// Non-generic — for commands that return no data
public class Result
{
    public bool IsSuccess => _errors.Count == 0;
    public bool IsFailure => !IsSuccess;
    public IReadOnlyList<Error> Errors => _errors;

    public static Result Ok();
    public static Result Failure(Error error);
    public static Result Failure(List<Error> errors);
}

// Generic — for queries that return a value on success
public class Result<TValue> : Result
{
    public TValue Value => IsSuccess
        ? _value
        : throw new InvalidOperationException("Cannot access the value of a failed Result");

    public static Result<TValue> Ok(TValue value);
    public static Result<TValue> Fail(Error error);
    public static Result<TValue> Fail(List<Error> errors);
}
```

**Key design decisions:**
- `Value` throws only if you try to read it on a *failed* result — this acts as a safety net, not a control-flow mechanism.
- Factory methods (`Ok`, `Failure`, `Fail`) keep constructors private, ensuring a `Result` is always created in a valid state.
- The generic version inherits from the non-generic one, so code that only cares about success/failure can work with the base `Result`.

---

### `Error` — *utils/Error.cs*

A structured error with a numeric **Code**, a human-readable **Message**, and a **Description**:

```csharp
public class Error
{
    public int Code { get; }          // e.g. 401, 404, 500
    public string Message { get; }    // e.g. "Validation Error"
    public string Description { get; } // e.g. "UserId cannot be empty"
}
```

Pre-built factory methods map to common HTTP semantics:

| Factory Method | Code | Use Case |
|---|---|---|
| `AuthenticationError` | 401 | Unauthorized access |
| `ValidationError` | 400 | Invalid input |
| `NotFoundError` | 404 | Entity does not exist |
| `BadRequestError` | 400 | Malformed request |
| `FailureError` | 422 | Logical failure (e.g. duplicate booking) |
| `ServerError` | 500 | Infrastructure failure |
| `UnExpectedError` | 500 | Catch-all unexpected error |

---

### `Enums.ErrorType` — *utils/Enums.cs*

Maps error categories to their HTTP status codes so the `Error` class stays decoupled from `Microsoft.AspNetCore.*`:

```csharp
public enum ErrorType
{
    AuthenticationError = 401,
    ValidationError     = 400,
    NotFoundError       = 404,
    ServerError         = 500,
    BadRequestError     = 400,
    FailureError        = 422,
    UnExpectedError     = 500
}
```

---

## 🔄 How the Result Pattern Flows Through the Code

### 1️⃣ Repository Layer — `GenaricRepo<T>`

Every database operation returns a `Result<T>` instead of throwing:

```csharp
// Querying
public async Task<Result<TResult>> GetByIdAsync<TResult>(...) { ... }

// Inserting
public async Task<Result<T>> InsertAsync(T entity) { ... }
```

If the entity is not found → `Result<T>.Fail(Error.NotFoundError(...))`.  
If an exception occurs → it is **caught**, logged, and wrapped: `Result<T>.Fail(Error.UnExpectedError(...))`.

### 2️⃣ Unit of Work — `UnitOfWork.SaveAsync()`

```csharp
public async Task<Result> SaveAsync()
{
    var rowsAffected = await _db.SaveChangesAsync();
    if (rowsAffected > 0)
        return Result.Ok();

    return Result.Failure(Error.FailureError("No changes were saved."));
}
```

Even `SaveChangesAsync` is wrapped — the caller never sees a raw `DbUpdateException`.

### 3️⃣ Service Layer — `BookingService.BookTicket()`

The service method chains multiple `Result` checks in a **flat, readable** flow — no nested `try/catch`, no exception juggling:

```csharp
public async Task<Result> BookTicket(Guid UserId, int? showtimeid)
{
    // 1. Input validation
    if (UserId == Guid.Empty)
        return Result.Failure(Error.ValidationError("UserId cannot be empty"));

    // 2. Check user exists
    var userResult = await _unitOfWork._UserRepo.GetByIdAsync<User>(...);
    if (userResult.IsFailure)
        return Result.Failure(Error.NotFoundError("User not found."));

    // 3. Check showtime exists
    var showtimeResult = await _unitOfWork._ShowTimesRepo.GetByIdAsync<ShowTime>(...);
    if (showtimeResult.IsFailure)
        return Result.Failure(Error.NotFoundError("Show not found."));

    // 4. Business rules
    if (showtimeResult.Value.ShowDate <= DateTime.UtcNow)
        return Result.Failure(Error.ValidationError("Show has ended."));
    if (showtimeResult.Value.AvailableSeats == 0)
        return Result.Failure(Error.ValidationError("No available seats."));
    if (userResult.Value.Balance < showtimeResult.Value.TicketPrice)
        return Result.Failure(Error.ValidationError("Your balance is less than the ticket price."));

    // 5. Duplicate check
    var existingBooking = await _unitOfWork._BookingRepo.GetByIdAsync<Booking>(...);
    if (existingBooking.IsSuccess)
        return Result.Failure(Error.FailureError("You have already booked this show."));

    // 6. Insert & save
    var insertResult = await _unitOfWork._BookingRepo.InsertAsync(newBooking);
    if (insertResult.IsFailure)
        return Result.Failure(insertResult.Errors.First());

    var saved = await _unitOfWork.SaveAsync();
    if (saved.IsSuccess)
        return Result<Booking>.Ok(inserted);

    return Result.Failure(Error.UnExpectedError("Unexpected error occurred while booking."));
}
```

> **Notice:** no `try/catch` in the service. All error handling is structural and explicit.

### 4️⃣ Controller — `BookingController`

The controller is kept thin — it delegates to the service and returns the `Result` as JSON:

```csharp
[HttpPost("NewBook")]
public async Task<IActionResult> NewBook(Guid userId, int BookshowId)
{
    var result = await _bookingService.BookTicket(userId, BookshowId);
    return new JsonResult(result);
}
```

The client receives a structured JSON response:

```jsonc
// ✅ Success
{
  "isSuccess": true,
  "isFailure": false,
  "errors": [],
  "value": { "userID": "...", "showtimeID": 1, "bookingDate": "..." }
}

// ❌ Failure
{
  "isSuccess": false,
  "isFailure": true,
  "errors": [
    { "code": 400, "message": "Validation Error", "description": "No available seats." }
  ]
}
```

---

## 🗄️ Database Schema

The application uses **SQL Server** with three tables:

```
┌─────────────┐       ┌─────────────┐       ┌─────────────┐
│   Users      │       │   Booking    │       │  ShowTime    │
├─────────────┤       ├─────────────┤       ├─────────────┤
│ UserID (PK) │◄──────│ UserID (FK)  │       │ ShowTimeID   │
│ Name         │       │ ShowtimeID   │──────►│ MovieTitle   │
│ Balance      │       │ BookingDate  │       │ TicketPrice  │
│              │       │ BookingID(PK)│       │AvailableSeats│
└─────────────┘       └─────────────┘       │ ShowDate     │
                                             └─────────────┘
```

---

## 🛠️ Tech Stack

| Layer | Technology |
|---|---|
| Framework | ASP.NET Core 8 (Web API) |
| ORM | Entity Framework Core 8 |
| Database | SQL Server |
| API Docs | Swagger / Swashbuckle |
| Container | Docker (multi-stage build) |

---

## 🚀 Getting Started

### Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- SQL Server (local or remote)

### 1. Clone the repository

```bash
git clone https://github.com/<your-username>/ResultDesignPattern.git
cd ResultDesignPattern/ResultDesignPattern
```

### 2. Configure the database connection

Update **`appsettings.json`** with your SQL Server connection string:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Data Source=.;Initial Catalog=ResultDP;Integrated Security=True;TrustServerCertificate=True"
  }
}
```

### 3. Create the database

Run the following SQL to create the `ResultDP` database and its tables:

```sql
CREATE DATABASE ResultDP;
GO
USE ResultDP;

CREATE TABLE Users (
    UserID UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    Name NVARCHAR(50) NOT NULL UNIQUE,
    Balance DECIMAL(10,2)
);

CREATE TABLE ShowTime (
    ShowTimeID INT IDENTITY PRIMARY KEY,
    MovieTitle NVARCHAR(200) NOT NULL UNIQUE,
    TicketPrice DECIMAL(18,0) NOT NULL,
    AvailableSeats INT,
    ShowDate DATETIME
);

CREATE TABLE Booking (
    BookingID INT IDENTITY PRIMARY KEY,
    UserID UNIQUEIDENTIFIER FOREIGN KEY REFERENCES Users(UserID),
    ShowtimeID INT FOREIGN KEY REFERENCES ShowTime(ShowTimeID),
    BookingDate DATETIME DEFAULT GETDATE()
);
```

### 4. Run the application

```bash
dotnet run
```

The API will be available at `https://localhost:<port>` with **Swagger UI** at `/swagger`.

### 5. (Optional) Run with Docker

```bash
docker build -t result-design-pattern .
docker run -p 8080:8080 result-design-pattern
```

---

## 📡 API Endpoints

| Method | Route | Description |
|---|---|---|
| `POST` | `/api/Booking/NewBook?userId={guid}&BookshowId={int}` | Book a ticket for a user |

### Sample Request

```http
POST /api/Booking/NewBook?userId=3fa85f64-5717-4562-b3fc-2c963f66afa6&BookshowId=1
```

### Sample Responses

**✅ Success (200)**
```json
{
  "isSuccess": true,
  "isFailure": false,
  "errors": [],
  "value": {
    "userID": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "showtimeID": 1,
    "bookingDate": "2026-02-26T12:00:00Z"
  }
}
```

**❌ Validation Error**
```json
{
  "isSuccess": false,
  "isFailure": true,
  "errors": [
    {
      "code": 400,
      "message": "Validation Error",
      "description": "Your balance is less than the ticket price."
    }
  ]
}
```

---

## ✅ Benefits Demonstrated

1. **No exceptions for control flow** — every failure is a first-class `Result` value.
2. **Self-documenting methods** — `Task<Result<T>>` tells you at a glance that a method can fail.
3. **Flat, readable service code** — linear `if (result.IsFailure) return` checks instead of nested `try/catch`.
4. **Consistent API responses** — the client always gets the same JSON shape (`isSuccess`, `errors`, `value`).
5. **Testable** — services return `Result` objects that are trivial to assert on in unit tests.
6. **Separation of concerns** — error *creation* (in `Error`) is decoupled from error *handling* (in services/controllers).

---

## 📄 License

This project is open-source and available under the [MIT License](LICENSE).

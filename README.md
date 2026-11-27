# Order Intake & Tracking System (.NET 8 + SQLite + Angular 18)

Full-stack sample solution for the **Order Intake & Tracking** take-home assessment.

## Solution Structure

```text
OrderTrackingFullStack/
├── backend/
│   ├── OrderTrackingSolution.sln
│   ├── src/
│   │   ├── OrderTracking.Domain/          # Entities, Value Objects, Enums, State Machine
│   │   ├── OrderTracking.Application/     # DTOs, Service Interfaces, Use Cases
│   │   ├── OrderTracking.Infrastructure/  # EF Core DbContext & SQLite Repository
│   │   └── OrderTracking.Api/             # Minimal API, CORS, Swagger, ProblemDetails
│   └── tests/
│       └── OrderTracking.UnitTests/       # Domain unit tests & in-memory SQLite tests
└── frontend/                              # Angular v18 Standalone Application
    ├── angular.json
    ├── package.json
    ├── proxy.conf.json
    └── src/
        ├── app/
        │   ├── models/order.model.ts
        │   ├── services/order.service.ts
        │   ├── components/
        │   │   ├── order-capture/         # Reactive Form for Order Intake
        │   │   └── order-tracker/         # Order Lookup & Status Progression
        │   ├── app.component.ts
        │   └── app.config.ts
        └── ...
```

## Quick Start

### 1. Run the Backend (.NET 8 API + SQLite)
```bash
cd backend
dotnet test
dotnet run --project src/OrderTracking.Api
```
The API starts on `http://localhost:5000` (Swagger UI available at `http://localhost:5000/swagger`) and automatically creates `orders.db`.

### 2. Run the Frontend (Angular v18)
```bash
cd frontend
npm install
npm start
```
The Angular app starts on `http://localhost:4200` and proxies `/api` requests to `http://localhost:5000`.

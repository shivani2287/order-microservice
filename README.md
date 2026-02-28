# 🛒 Order Microservice — .NET 8 Web API

A production-ready **Order Management Microservice** built with .NET 8, demonstrating clean architecture, event-driven messaging via Azure Service Bus, and containerised deployment to Azure Container Apps.

## 📐 Architecture

```
Client → API Gateway
           │
           ▼
    ┌─────────────┐
    │ Order API   │  ← .NET 8 Web API (Container App)
    └──────┬──────┘
           │  publishes events
           ▼
    ┌─────────────┐       ┌──────────────┐
    │ Service Bus │──────▶│ Event Grid   │
    └─────────────┘       └──────────────┘
           │
    ┌──────▼──────┐
    │  Azure SQL  │  ← Order persistence
    └─────────────┘
```

## 🚀 Features

- **RESTful API** with versioning (`/api/v1/orders`)
- **CQRS-lite pattern** — Commands and Queries separated
- **Azure Service Bus** integration for order events (`OrderCreated`, `OrderUpdated`)
- **Entity Framework Core 8** with Azure SQL
- **Repository pattern** with Unit of Work
- **xUnit + MOQ** test suite with 80%+ coverage
- **Docker** support with multi-stage build
- **GitHub Actions** CI/CD pipeline
- **Swagger/OpenAPI** documentation

## 🛠️ Tech Stack

| Layer | Technology |
|-------|-----------|
| Runtime | .NET 8 |
| API | ASP.NET Core Web API |
| ORM | Entity Framework Core 8 |
| Database | Azure SQL / SQL Server |
| Messaging | Azure Service Bus |
| Container | Docker → Azure Container Apps |
| Testing | xUnit, MOQ, FluentAssertions |
| CI/CD | GitHub Actions |

## 📁 Project Structure

```
src/
├── OrderService/
│   ├── Controllers/       # API endpoints
│   ├── Models/            # Domain entities & DTOs
│   ├── Services/          # Business logic
│   ├── Data/              # EF Core DbContext & Repositories
│   └── Events/            # Service Bus event publishers
├── Shared/                # Shared contracts & interfaces
tests/
└── OrderService.Tests/    # Unit & integration tests
docs/
└── architecture.md        # C4 diagrams & design decisions
```

## ⚡ Quick Start

### Prerequisites
- .NET 8 SDK
- Docker Desktop
- Azure CLI (for cloud deployment)

### Run Locally

```bash
# Clone the repo
git clone https://github.com/yourusername/order-microservice.git
cd order-microservice

# Set user secrets (local dev)
dotnet user-secrets set "ConnectionStrings:SqlServer" "Server=localhost;Database=OrdersDb;Trusted_Connection=true;"
dotnet user-secrets set "AzureServiceBus:ConnectionString" "YOUR_SERVICEBUS_CONNECTION_STRING"

# Run with Docker Compose
docker-compose up --build

# API available at: http://localhost:5000/swagger
```

### Run Tests

```bash
dotnet test --collect:"XPlat Code Coverage"
```

## 🌐 Deploy to Azure Container Apps

```bash
# Login
az login

# Deploy (uses GitHub Actions in .github/workflows/deploy.yml)
# Push to main branch → auto deploys via CI/CD
```

## 📡 API Endpoints

| Method | Endpoint | Description |
|--------|----------|-------------|
| GET | `/api/v1/orders` | List all orders |
| GET | `/api/v1/orders/{id}` | Get order by ID |
| POST | `/api/v1/orders` | Create new order |
| PUT | `/api/v1/orders/{id}` | Update order |
| DELETE | `/api/v1/orders/{id}` | Cancel order |
| GET | `/api/v1/orders/{id}/events` | Get order event history |

## 🏗️ Design Decisions

See [docs/architecture.md](docs/architecture.md) for full C4 diagrams and ADRs (Architecture Decision Records).

## 👩‍💻 Author

**Shivani Sharma** — Technical Architect (Azure / .NET)
- Email: shivanish.net@gmail.com
- LinkedIn: linkedin.com/in/shivanisharma

---
*Part of my cloud architecture portfolio. See also:*
*[azure-functions-starter](https://github.com/yourusername/azure-functions-starter) · [terraform-azure-modules](https://github.com/yourusername/terraform-azure-modules)*

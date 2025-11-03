# Schwab Advisory Services - Polly & Simmy Demonstration

This is a complete .NET microservices application demonstrating **Polly** (resilience patterns) and **Simmy** (chaos engineering) for Schwab Advisory Services. The application consists of a web frontend, two microservices, and a PostgreSQL database, all containerized with Docker.

## Architecture

```
┌─────────────────┐    ┌─────────────────┐    ┌─────────────────┐
│   Web Frontend  │────│ Account Service │    │Portfolio Service│
│   (Port 9092)   │    │   (Port 9090)   │────│   (Port 9091)   │
└─────────────────┘    └─────────────────┘    └─────────────────┘
                                │                        │
                                └────────────────────────┘
                                          │
                                ┌─────────────────┐
                                │   PostgreSQL    │
                                │   (Port 5434)   │
                                └─────────────────┘
```

## Services

1. **Web Frontend** (Port 9092) - MVC application demonstrating resilient API calls
2. **Account Service** (Port 9090) - Manages client accounts
3. **Portfolio Service** (Port 9091) - Manages investment portfolios and holdings
4. **PostgreSQL Database** (Port 5434) - Shared database for all services

## Polly Resilience Patterns Demonstrated

- **Retry Policy** - Exponential backoff with jitter for transient failures
- **Circuit Breaker** - Prevents cascading failures by failing fast
- **Timeout Policy** - Prevents hanging requests
- **Bulkhead Isolation** - Separate HTTP clients for each service

## Simmy Chaos Engineering Features

- **Latency Injection** - Random delays to simulate network issues (10% of requests)
- **Fault Injection** - Random exceptions to test error handling (5% of requests)
- **Enabled in Development** - Chaos policies active only in development environment

## Prerequisites

- Docker Desktop
- .NET 9.0 SDK (for local development)

## Quick Start

1. **Clone and navigate to the repository:**
   ```bash
   cd /path/to/SchwabAdvisoryServices
   ```

2. **Build and run with Docker Compose:**
   ```bash
   docker-compose up --build
   ```

3. **Access the applications:**
   - Web Frontend: http://localhost:9092
   - Account Service API: http://localhost:9090/swagger
   - Portfolio Service API: http://localhost:9091/swagger
   - PostgreSQL Database: localhost:5434 (schwab_user/SchwabStrong@Pass123)

## Testing Resilience Features

### 1. Normal Operations
- Visit http://localhost:9092 to see the dashboard
- Navigate through Accounts and Portfolios pages
- Observe normal response times and successful data loading

### 2. Chaos Engineering in Action
Since chaos is enabled in development mode, you'll experience:
- **Random Latency**: Some requests will be slower (5-second delays)
- **Random Failures**: Some requests will fail and retry automatically
- **Circuit Breaker**: After multiple failures, the circuit breaker will open

### 3. Manual Testing
Stop individual services to test resilience:

```bash
# Stop Account Service to test circuit breaker
docker stop schwab-accountservice

# Stop Portfolio Service to test retry policies
docker stop schwab-portfolioservice

# Restart services
docker start schwab-accountservice
docker start schwab-portfolioservice
```

## API Endpoints

### Account Service (http://localhost:9090)
- `GET /api/accounts` - Get all accounts
- `GET /api/accounts/{id}` - Get account by ID
- `GET /api/accounts/by-number/{accountNumber}` - Get account by number
- `POST /api/accounts` - Create new account
- `PUT /api/accounts/{id}` - Update account
- `DELETE /api/accounts/{id}` - Delete account
- `GET /api/accounts/health` - Health check

### Portfolio Service (http://localhost:9091)
- `GET /api/portfolios` - Get all portfolios
- `GET /api/portfolios/{id}` - Get portfolio by ID
- `GET /api/portfolios/by-account/{accountId}` - Get portfolios by account
- `GET /api/portfolios/{id}/performance` - Get portfolio performance
- `POST /api/portfolios` - Create new portfolio
- `PUT /api/portfolios/{id}` - Update portfolio
- `DELETE /api/portfolios/{id}` - Delete portfolio
- `GET /api/portfolios/health` - Health check

## Configuration

### Polly Configuration
Located in `src/Shared/SchwabAdvisory.Shared.Infrastructure/ResilienceExtensions.cs`:
- **Retry**: 3 attempts with exponential backoff
- **Circuit Breaker**: Opens after 3 consecutive failures, stays open for 30 seconds
- **Timeout**: 10-second timeout per request

### Simmy Configuration
Chaos policies are configured in the same file:
- **Latency Injection**: 10% of requests get 5-second delay
- **Fault Injection**: 5% of requests throw exceptions
- **Environment**: Only enabled in Development mode

## Monitoring and Logging

- Application logs show Polly retry attempts and circuit breaker state changes
- Console output displays chaos engineering events
- Use `docker-compose logs <service-name>` to view specific service logs

## Sample Data

The application comes pre-loaded with sample data:

### Accounts
- John Smith (Individual) - $150,000
- Jane & Bob Johnson (Joint) - $325,000  
- Alice Wilson (IRA) - $75,000

### Portfolios
- Growth Portfolio (Apple, Microsoft, SPY ETF)
- Conservative Portfolio (Bond ETF, Stock ETF, Cash)

## Development

### Local Development
```bash
# Restore packages
dotnet restore

# Build solution
dotnet build

# Run specific service
cd src/Services/AccountService/SchwabAdvisory.AccountService
dotnet run
```

### Database Connection
Connection string for local development:
```
Host=localhost;Port=5434;Database=SchwabAdvisoryDB;Username=schwab_user;Password=SchwabStrong@Pass123;
```

## Troubleshooting

1. **PostgreSQL Connection Issues**
   - Ensure PostgreSQL container is healthy: `docker ps`
   - Check logs: `docker logs schwab-postgres`
   - Connect to database: `psql -h localhost -p 5434 -U schwab_user -d SchwabAdvisoryDB`

2. **Service Communication Issues**
   - Verify all containers are on the same network
   - Check service URLs in resilience configuration

3. **Build Issues**
   - Clean and rebuild: `docker-compose down && docker-compose up --build`
   - Remove volumes: `docker-compose down -v`

## Key Learning Points

1. **Polly Integration** - How to configure retry, circuit breaker, and timeout policies
2. **Microservice Communication** - Resilient HTTP client configuration
3. **Chaos Engineering** - Using Simmy to test application resilience
4. **Containerization** - Running distributed applications with Docker Compose
5. **Entity Framework** - Shared data access patterns across microservices

This application demonstrates production-ready patterns for building resilient microservices with .NET, suitable for financial services environments where reliability and fault tolerance are critical.
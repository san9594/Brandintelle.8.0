# BrandIntelle API

A modern .NET 8 Web API built with Clean Architecture principles for managing brand intelligence operations. This API provides comprehensive authentication, authorization, monitoring, and health check capabilities.

## 🏗️ Architecture

This project follows **Clean Architecture** principles with the following layers:

- **API Layer** (`Brandintelle.API`) - Controllers, Middleware, Configuration
- **Application Layer** (`Brandintelle.Application`) - DTOs, Interfaces, Business Logic
- **Infrastructure Layer** (`Brandintelle.Infrastructure`) - External Services, JWT, Caching
- **Persistence Layer** (`Brandintelle.Persistence`) - Database Context, Entities, Repositories
- **Identity Layer** (`Brandintelle.Identity`) - Identity Management
- **Shared Layer** (`Brandintelle.Shared`) - Common Models, Responses

## 🚀 Features

### Core Features
- **JWT Authentication & Authorization** - Secure token-based authentication
- **API Monitoring** - Automatic logging of all API calls with performance metrics
- **Health Checks** - Comprehensive health monitoring endpoints
- **Caching** - Redis-based distributed caching
- **Clean Architecture** - Maintainable and testable code structure
- **Swagger Documentation** - Interactive API documentation with JWT support

### Security Features
- **JWT Token Validation** - Secure authentication with refresh tokens
- **Password Hashing** - Secure password storage using industry standards
- **SQL Injection Protection** - Built-in validation and filtering
- **CORS Configuration** - Cross-origin resource sharing support
- **Rate Limiting** - API rate limiting via Nginx

### Monitoring & Observability
- **API Call Logging** - Automatic logging of all API requests/responses
- **Performance Metrics** - Response time tracking and analysis
- **Error Tracking** - Comprehensive error logging and monitoring
- **Health Endpoints** - Multiple health check endpoints for different purposes

## 📋 Prerequisites

- **.NET 8 SDK** or later
- **SQL Server** (2019 or later)
- **Redis** (optional, for caching)
- **Docker & Docker Compose** (for containerized deployment)

## 🛠️ Installation & Setup

### 1. Clone the Repository
```bash
git clone <repository-url>
cd BrandIntelle_API
```

### 2. Configuration

Update `appsettings.json` with your database and Redis connections:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost;Database=BrandIntelle;Trusted_Connection=true;TrustServerCertificate=true;",
    "Redis": "localhost:6379"
  },
  "JwtSettings": {
    "Key": "your-super-secret-jwt-key-here-minimum-32-characters",
    "Issuer": "BrandIntelle.API",
    "Audience": "BrandIntelle.Client",
    "ExpirationInMinutes": 1440
  }
}
```

### 3. Database Setup

The API uses Entity Framework Core with an existing SQL Server database. Ensure your database schema matches the entity models in the `Brandintelle.Persistence.Entities` namespace.

### 4. Running the Application

#### Option A: Local Development
```bash
dotnet restore
dotnet build
dotnet run --project src/Brandintelle.API
```

#### Option B: Docker Development Environment
```bash
# Windows
docker-scripts\start-dev.bat

# Linux/Mac
./docker-scripts/start-dev.sh
```

#### Option C: Docker Production Environment
```bash
docker-compose up -d
```

## 🌐 API Endpoints

### Authentication
- `POST /api/auth/login` - User login with JWT token generation
- `POST /api/auth/refresh-token` - Refresh JWT token
- `POST /api/auth/logout` - User logout
- `POST /api/auth/change-password` - Change user password

### Health Checks
- `GET /health` - Basic health check with JSON response
- `GET /api/health` - Basic health status
- `GET /api/health/ready` - Readiness probe for Kubernetes
- `GET /api/health/live` - Liveness probe for Kubernetes
- `GET /api/health/detailed` - Detailed health information (Admin only)

### Monitoring
- `GET /api/monitoring/api-calls` - Retrieve API call logs
- `GET /api/monitoring/metrics` - Get API metrics and statistics
- `DELETE /api/monitoring/cleanup` - Cleanup old logs (Admin only)

### Documentation
- `/swagger` - Interactive API documentation (Development only)

## 🐳 Docker Support

### Development Environment
The development environment includes:
- **BrandIntelle API** with hot reload
- **SQL Server** for database
- **Redis** for caching
- **Adminer** for database management (http://localhost:8082)
- **Redis Commander** for Redis management (http://localhost:8083)

```bash
# Start development environment
docker-compose -f docker-compose.dev.yml up -d

# View logs
docker-compose -f docker-compose.dev.yml logs -f

# Stop environment
docker-compose -f docker-compose.dev.yml down
```

### Production Environment
The production environment includes:
- **BrandIntelle API** (optimized build)
- **SQL Server** with persistent storage
- **Redis** with persistent storage
- **Nginx** as reverse proxy with SSL support

```bash
# Start production environment
docker-compose up -d

# View logs
docker-compose logs -f

# Stop environment
docker-compose down
```

## 🔧 Configuration

### JWT Settings
Configure JWT authentication in `appsettings.json`:
- **Key**: Secret key for token signing (minimum 32 characters)
- **Issuer**: Token issuer identifier
- **Audience**: Token audience identifier
- **ExpirationInMinutes**: Token expiration time

### Database Configuration
The API supports SQL Server with Entity Framework Core:
- Connection string in `appsettings.json`
- Entities defined in `Brandintelle.Persistence.Entities`
- DbContext configured in `ApplicationDbContext`

### Caching Configuration
Redis caching is optional but recommended:
- Configure Redis connection string
- Caching service automatically handles serialization
- Fallback to in-memory caching if Redis unavailable

## 🔒 Security

### Authentication Flow
1. User submits credentials to `/api/auth/login`
2. API validates credentials against database
3. JWT token generated and returned
4. Client includes token in `Authorization: Bearer <token>` header
5. AuthorizationMiddleware validates token on each request

### Authorization Middleware
The `AuthorizationMiddleware` handles:
- JWT token validation
- User context extraction
- API call monitoring and logging
- Performance tracking
- Error handling and logging

### Security Headers
Nginx configuration includes security headers:
- X-Frame-Options
- X-XSS-Protection
- X-Content-Type-Options
- Referrer-Policy
- Content-Security-Policy

## 📊 Monitoring & Logging

### API Monitoring
All API calls are automatically logged with:
- Request/Response details
- Performance metrics (response time)
- User information (if authenticated)
- Error information (if applicable)
- IP address and User-Agent

### Health Checks
Multiple health check endpoints provide:
- **Basic Health**: Simple up/down status
- **Readiness**: Database connectivity and dependencies
- **Liveness**: Application responsiveness
- **Detailed**: Comprehensive system information

### Logging
Structured logging with Serilog:
- Console output for development
- File output for production
- Configurable log levels
- Request/response correlation

## 🚀 Deployment

### Local Deployment
1. Configure `appsettings.json`
2. Run database migrations (if needed)
3. Start the application with `dotnet run`

### Docker Deployment
1. Build images: `./docker-scripts/build.sh`
2. Start services: `docker-compose up -d`
3. Monitor logs: `docker-compose logs -f`

### Production Considerations
- Use HTTPS with valid SSL certificates
- Configure proper database connection strings
- Set up Redis for caching
- Configure Nginx for load balancing
- Set up monitoring and alerting
- Regular database backups
- Log rotation and retention policies

## 🧪 Testing

### API Testing
Use the Swagger UI for interactive testing:
1. Navigate to `/swagger`
2. Authenticate using the login endpoint
3. Copy the JWT token
4. Click "Authorize" and enter `Bearer <token>`
5. Test protected endpoints

### Health Check Testing
```bash
# Basic health check
curl http://localhost:8080/health

# Detailed health check (requires authentication)
curl -H "Authorization: Bearer <token>" http://localhost:8080/api/health/detailed
```

## 📝 API Documentation

### Swagger/OpenAPI
Interactive API documentation is available at `/swagger` in development mode. The documentation includes:
- All endpoints with request/response schemas
- Authentication requirements
- Example requests and responses
- Model definitions

### Authentication in Swagger
1. Use the login endpoint to get a JWT token
2. Click the "Authorize" button in Swagger UI
3. Enter `Bearer <your-jwt-token>`
4. All subsequent requests will include the authorization header

## 🔧 Development

### Project Structure
```
BrandIntelle_API/
├── src/
│   ├── Brandintelle.API/           # Web API layer
│   ├── Brandintelle.Application/   # Application logic
│   ├── Brandintelle.Infrastructure/# External services
│   ├── Brandintelle.Persistence/   # Data access
│   ├── Brandintelle.Identity/      # Identity management
│   └── Brandintelle.Shared/        # Shared models
├── docker-scripts/                 # Docker build scripts
├── nginx/                          # Nginx configuration
├── scripts/                        # Database scripts
└── docs/                          # Documentation
```

### Adding New Features
1. Define DTOs in `Application` layer
2. Create interfaces in `Application/Interfaces`
3. Implement services in `Infrastructure` layer
4. Add controllers in `API` layer
5. Register services in DI containers

### Database Changes
1. Update entity models in `Persistence/Entities`
2. Update `ApplicationDbContext` if needed
3. The API works with existing database schema

## 🤝 Contributing

1. Fork the repository
2. Create a feature branch
3. Make your changes
4. Add tests if applicable
5. Update documentation
6. Submit a pull request

## 📄 License

This project is licensed under the MIT License - see the LICENSE file for details.

## 🆘 Support

For support and questions:
- Check the API documentation at `/swagger`
- Review the health check endpoints
- Check application logs
- Verify database connectivity
- Ensure Redis is running (if configured)

## 🔄 Version History

- **v1.0.0** - Initial release with authentication, monitoring, and health checks
- Clean Architecture implementation
- Docker support with development and production environments
- Comprehensive API documentation
- Security best practices implementation
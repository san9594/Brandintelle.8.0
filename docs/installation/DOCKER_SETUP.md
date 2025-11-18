# 🐳 Docker Setup Guide

## 📋 **Overview**

This guide covers the complete Docker setup for the BrandIntelle API, including Redis for caching and proper development environment configuration.

---

## 🎯 **Prerequisites**

### **System Requirements**
- **OS**: Windows 10/11, macOS, or Linux
- **RAM**: Minimum 8GB (16GB recommended)
- **Storage**: At least 10GB free space
- **Network**: Internet connection for image downloads

### **Required Software**
- **Docker Desktop** (latest version)
- **Visual Studio 2022** or **VS Code** (for debugging)
- **Git** (for cloning repository)

---

## 🚀 **Docker Desktop Installation**

### **Windows Installation**

1. **Download Docker Desktop**
   ```bash
   # Visit: https://www.docker.com/products/docker-desktop/
   # Download Docker Desktop for Windows
   ```

2. **Install Docker Desktop**
   - Run the installer as Administrator
   - Enable WSL 2 integration (recommended)
   - Restart your computer when prompted

3. **Verify Installation**
   ```powershell
   docker --version
   docker-compose --version
   ```

4. **Start Docker Desktop**
   - Launch Docker Desktop from Start Menu
   - Wait for the whale icon to show "Docker Desktop is running"

### **macOS Installation**

1. **Download and Install**
   ```bash
   # Visit: https://www.docker.com/products/docker-desktop/
   # Download Docker Desktop for Mac
   # Drag to Applications folder
   ```

2. **Verify Installation**
   ```bash
   docker --version
   docker-compose --version
   ```

### **Linux Installation**

1. **Install Docker Engine**
   ```bash
   # Ubuntu/Debian
   sudo apt-get update
   sudo apt-get install docker.io docker-compose
   
   # CentOS/RHEL
   sudo yum install docker docker-compose
   ```

2. **Start Docker Service**
   ```bash
   sudo systemctl start docker
   sudo systemctl enable docker
   ```

---

## 🔴 **Redis Setup with Docker**

### **Quick Redis Setup**

1. **Pull Redis Image**
   ```bash
   docker pull redis:latest
   ```

2. **Run Redis Container**
   ```bash
   docker run -d \
     --name redis-server \
     -p 6379:6379 \
     --restart unless-stopped \
     redis:latest
   ```

3. **Verify Redis is Running**
   ```bash
   docker ps
   # Should show redis-server container running
   ```

4. **Test Redis Connection**
   ```bash
   docker exec -it redis-server redis-cli ping
   # Should return: PONG
   ```

### **Redis with Persistence (Recommended)**

1. **Create Redis Data Directory**
   ```bash
   # Windows
   mkdir C:\docker-data\redis
   
   # macOS/Linux
   mkdir -p ~/docker-data/redis
   ```

2. **Run Redis with Volume**
   ```bash
   # Windows
   docker run -d \
     --name redis-server \
     -p 6379:6379 \
     -v C:\docker-data\redis:/data \
     --restart unless-stopped \
     redis:latest redis-server --appendonly yes
   
   # macOS/Linux
   docker run -d \
     --name redis-server \
     -p 6379:6379 \
     -v ~/docker-data/redis:/data \
     --restart unless-stopped \
     redis:latest redis-server --appendonly yes
   ```

### **Redis Configuration**

1. **Create Redis Config File**
   ```bash
   # Create redis.conf
   echo "maxmemory 256mb" > redis.conf
   echo "maxmemory-policy allkeys-lru" >> redis.conf
   echo "save 900 1" >> redis.conf
   echo "save 300 10" >> redis.conf
   echo "save 60 10000" >> redis.conf
   ```

2. **Run Redis with Custom Config**
   ```bash
   docker run -d \
     --name redis-server \
     -p 6379:6379 \
     -v $(pwd)/redis.conf:/usr/local/etc/redis/redis.conf \
     --restart unless-stopped \
     redis:latest redis-server /usr/local/etc/redis/redis.conf
   ```

---

## 🏗️ **BrandIntelle API Docker Setup**

### **Using Docker Compose (Recommended)**

1. **Navigate to Project Directory**
   ```bash
   cd D:\Projects\BrandIntelle_API
   ```

2. **Review Docker Compose Configuration**
   ```yaml
   # docker-compose.yml
   version: '3.8'
   
   services:
     brandintelle-api:
       build:
         context: .
         dockerfile: Dockerfile
       ports:
         - "7000:8080"
         - "7001:8081"
       environment:
         - ASPNETCORE_ENVIRONMENT=Development
         - ConnectionStrings__DefaultConnection=Server=host.docker.internal;Database=BrandIntelle;Trusted_Connection=true;
         - Redis__ConnectionString=host.docker.internal:6379
       depends_on:
         - redis
       networks:
         - brandintelle-network
   
     redis:
       image: redis:latest
       ports:
         - "6379:6379"
       volumes:
         - redis-data:/data
       command: redis-server --appendonly yes
       networks:
         - brandintelle-network
   
   volumes:
     redis-data:
   
   networks:
     brandintelle-network:
       driver: bridge
   ```

3. **Start All Services**
   ```bash
   docker-compose up -d
   ```

4. **Verify Services**
   ```bash
   docker-compose ps
   # Should show both API and Redis running
   ```

### **Manual Docker Build**

1. **Build API Image**
   ```bash
   docker build -t brandintelle-api .
   ```

2. **Run API Container**
   ```bash
   docker run -d \
     --name brandintelle-api \
     -p 7000:8080 \
     -p 7001:8081 \
     -e ASPNETCORE_ENVIRONMENT=Development \
     --link redis-server:redis \
     brandintelle-api
   ```

---

## 🛠️ **Development Environment Setup**

### **Hybrid Development (Recommended)**

This setup allows you to **debug the API in Visual Studio** while **Redis runs in Docker**.

1. **Start Only Redis in Docker**
   ```bash
   docker run -d \
     --name redis-server \
     -p 6379:6379 \
     --restart unless-stopped \
     redis:latest
   ```

2. **Update appsettings.json**
   ```json
   {
     "ConnectionStrings": {
       "DefaultConnection": "Server=localhost;Database=BrandIntelle;Trusted_Connection=true;",
       "Redis": "localhost:6379"
     }
   }
   ```

3. **Run API from Visual Studio**
   - Open `Brandintelle.sln` in Visual Studio
   - Set `Brandintelle.API` as startup project
   - Press `F5` to start debugging

4. **Verify Setup**
   - API: `https://localhost:7000`
   - Swagger: `https://localhost:7000/swagger`
   - Redis: `localhost:6379`

### **Full Docker Development**

1. **Start All Services**
   ```bash
   docker-compose -f docker-compose.dev.yml up -d
   ```

2. **Access Services**
   - API: `http://localhost:7000`
   - Redis: `localhost:6379`

3. **View Logs**
   ```bash
   # API logs
   docker-compose logs -f brandintelle-api
   
   # Redis logs
   docker-compose logs -f redis
   ```

---

## 🔧 **Docker Commands Reference**

### **Container Management**

```bash
# List running containers
docker ps

# List all containers
docker ps -a

# Stop container
docker stop redis-server

# Start container
docker start redis-server

# Restart container
docker restart redis-server

# Remove container
docker rm redis-server

# View container logs
docker logs redis-server

# Execute command in container
docker exec -it redis-server redis-cli
```

### **Image Management**

```bash
# List images
docker images

# Remove image
docker rmi redis:latest

# Pull latest image
docker pull redis:latest

# Build custom image
docker build -t brandintelle-api .
```

### **Docker Compose Commands**

```bash
# Start services
docker-compose up -d

# Stop services
docker-compose down

# View logs
docker-compose logs -f

# Rebuild services
docker-compose up -d --build

# Scale services
docker-compose up -d --scale brandintelle-api=3
```

---

## 📊 **Monitoring & Health Checks**

### **Container Health Monitoring**

1. **Check Container Status**
   ```bash
   docker stats
   ```

2. **Health Check API**
   ```bash
   curl http://localhost:7000/health
   ```

3. **Redis Health Check**
   ```bash
   docker exec redis-server redis-cli ping
   ```

### **Resource Usage**

```bash
# Container resource usage
docker stats redis-server

# System resource usage
docker system df

# Clean up unused resources
docker system prune
```

---

## 🐛 **Troubleshooting**

### **Common Issues**

#### **Issue 1: Docker Desktop Not Starting**
```bash
# Solution 1: Restart Docker Desktop
# Close Docker Desktop completely
# Restart as Administrator

# Solution 2: Reset Docker Desktop
# Docker Desktop > Settings > Reset > Reset to factory defaults
```

#### **Issue 2: Port Already in Use**
```bash
# Check what's using the port
netstat -ano | findstr :6379

# Kill the process (Windows)
taskkill /PID <PID> /F

# Use different port
docker run -d --name redis-server -p 6380:6379 redis:latest
```

#### **Issue 3: Redis Connection Failed**
```bash
# Check Redis is running
docker ps | grep redis

# Check Redis logs
docker logs redis-server

# Test connection
docker exec -it redis-server redis-cli ping
```

#### **Issue 4: API Can't Connect to Redis**
```bash
# Check network connectivity
docker network ls

# Use host.docker.internal (Windows/Mac)
# Use 172.17.0.1 (Linux)

# Update connection string
"Redis": "host.docker.internal:6379"
```

### **Performance Issues**

#### **Slow Container Startup**
```bash
# Allocate more resources to Docker Desktop
# Docker Desktop > Settings > Resources
# Increase CPU and Memory allocation
```

#### **High Memory Usage**
```bash
# Limit Redis memory
docker run -d --name redis-server -p 6379:6379 \
  redis:latest redis-server --maxmemory 256mb
```

---

## 📈 **Production Considerations**

### **Security**

1. **Use Specific Image Tags**
   ```yaml
   # Instead of redis:latest
   image: redis:7.2.4-alpine
   ```

2. **Enable Redis Authentication**
   ```bash
   docker run -d --name redis-server -p 6379:6379 \
     redis:latest redis-server --requirepass yourpassword
   ```

3. **Use Docker Secrets**
   ```yaml
   secrets:
     redis_password:
       file: ./redis_password.txt
   ```

### **Performance**

1. **Use Alpine Images**
   ```dockerfile
   FROM mcr.microsoft.com/dotnet/aspnet:8.0-alpine
   ```

2. **Multi-stage Builds**
   ```dockerfile
   FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
   # Build stage
   
   FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
   # Runtime stage
   ```

### **Monitoring**

1. **Health Checks**
   ```yaml
   healthcheck:
     test: ["CMD", "redis-cli", "ping"]
     interval: 30s
     timeout: 10s
     retries: 3
   ```

2. **Logging**
   ```yaml
   logging:
     driver: "json-file"
     options:
       max-size: "10m"
       max-file: "3"
   ```

---

## 🎯 **Next Steps**

1. ✅ **Verify Docker Setup** - Ensure all containers are running
2. 📖 **Read [Redis Setup Guide](./REDIS_SETUP.md)** - Detailed Redis configuration
3. 🗄️ **Setup [Database](./DATABASE_SETUP.md)** - Configure SQL Server
4. 🛠️ **Configure [Development Environment](./DEVELOPMENT_SETUP.md)** - Visual Studio setup
5. 🚀 **Follow [Quick Start Guide](./QUICK_START.md)** - Get API running

---

**🐳 Docker setup complete! Your BrandIntelle API is now containerized and ready for development!**

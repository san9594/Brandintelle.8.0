# 🔴 Redis Setup Guide

## 📋 **Overview**

Redis is used by BrandIntelle API for **high-performance caching** of user rights, session data, and rate limiting counters. This guide covers complete Redis setup and configuration.

---

## 🎯 **Why Redis?**

### **Performance Benefits**
- ⚡ **Sub-millisecond response times** for cached data
- 🚀 **In-memory storage** for ultra-fast access
- 📈 **Horizontal scaling** support
- 🔄 **Automatic expiration** of cached data

### **Use Cases in BrandIntelle API**
- 🔐 **User Rights Caching** - Department, Brand, Activity rights
- ⚡ **Rate Limiting Counters** - API request tracking
- 🔄 **Request Deduplication** - Duplicate request detection
- 📊 **Session Management** - User session data

---

## 🚀 **Installation Options**

### **Option 1: Docker (Recommended for Development)**

#### **Quick Start**
```bash
# Pull and run Redis
docker run -d \
  --name redis-server \
  -p 6379:6379 \
  --restart unless-stopped \
  redis:latest
```

#### **With Data Persistence**
```bash
# Create data directory
mkdir -p ~/redis-data

# Run with volume mounting
docker run -d \
  --name redis-server \
  -p 6379:6379 \
  -v ~/redis-data:/data \
  --restart unless-stopped \
  redis:latest redis-server --appendonly yes
```

#### **With Custom Configuration**
```bash
# Create redis.conf
cat > redis.conf << EOF
# Memory management
maxmemory 512mb
maxmemory-policy allkeys-lru

# Persistence
save 900 1
save 300 10
save 60 10000
appendonly yes
appendfsync everysec

# Security
requirepass your-secure-password

# Performance
tcp-keepalive 300
timeout 0
EOF

# Run with custom config
docker run -d \
  --name redis-server \
  -p 6379:6379 \
  -v $(pwd)/redis.conf:/usr/local/etc/redis/redis.conf \
  -v ~/redis-data:/data \
  --restart unless-stopped \
  redis:latest redis-server /usr/local/etc/redis/redis.conf
```

### **Option 2: Windows Native Installation**

#### **Using Chocolatey**
```powershell
# Install Chocolatey (if not installed)
Set-ExecutionPolicy Bypass -Scope Process -Force
[System.Net.ServicePointManager]::SecurityProtocol = [System.Net.ServicePointManager]::SecurityProtocol -bor 3072
iex ((New-Object System.Net.WebClient).DownloadString('https://chocolatey.org/install.ps1'))

# Install Redis
choco install redis-64 -y

# Start Redis service
redis-server
```

#### **Manual Installation**
1. **Download Redis for Windows**
   - Visit: https://github.com/microsoftarchive/redis/releases
   - Download latest `.msi` file

2. **Install Redis**
   - Run the installer as Administrator
   - Choose installation directory (default: `C:\Program Files\Redis`)
   - Select "Add Redis to PATH"

3. **Start Redis**
   ```powershell
   # Start Redis server
   redis-server
   
   # Or start as Windows service
   redis-server --service-install
   redis-server --service-start
   ```

### **Option 3: Linux Installation**

#### **Ubuntu/Debian**
```bash
# Update package list
sudo apt update

# Install Redis
sudo apt install redis-server -y

# Start and enable Redis
sudo systemctl start redis-server
sudo systemctl enable redis-server

# Verify installation
redis-cli ping
```

#### **CentOS/RHEL**
```bash
# Install EPEL repository
sudo yum install epel-release -y

# Install Redis
sudo yum install redis -y

# Start and enable Redis
sudo systemctl start redis
sudo systemctl enable redis

# Verify installation
redis-cli ping
```

#### **From Source (Latest Version)**
```bash
# Install dependencies
sudo apt install build-essential tcl -y

# Download and compile Redis
wget http://download.redis.io/redis-stable.tar.gz
tar xzf redis-stable.tar.gz
cd redis-stable
make
sudo make install

# Create Redis user and directories
sudo adduser --system --group --no-create-home redis
sudo mkdir /var/lib/redis
sudo chown redis:redis /var/lib/redis
sudo chmod 770 /var/lib/redis
```

### **Option 4: macOS Installation**

#### **Using Homebrew**
```bash
# Install Homebrew (if not installed)
/bin/bash -c "$(curl -fsSL https://raw.githubusercontent.com/Homebrew/install/HEAD/install.sh)"

# Install Redis
brew install redis

# Start Redis
brew services start redis

# Verify installation
redis-cli ping
```

---

## ⚙️ **Configuration**

### **Redis Configuration File (redis.conf)**

```ini
# =========================================================================================
# BrandIntelle API Redis Configuration
# =========================================================================================

# Network
bind 127.0.0.1
port 6379
tcp-backlog 511
tcp-keepalive 300
timeout 0

# General
daemonize no
supervised no
pidfile /var/run/redis_6379.pid
loglevel notice
logfile ""
databases 16

# Snapshotting (Persistence)
save 900 1      # Save if at least 1 key changed in 900 seconds
save 300 10     # Save if at least 10 keys changed in 300 seconds  
save 60 10000   # Save if at least 10000 keys changed in 60 seconds
stop-writes-on-bgsave-error yes
rdbcompression yes
rdbchecksum yes
dbfilename dump.rdb
dir ./

# Append Only File (AOF)
appendonly yes
appendfilename "appendonly.aof"
appendfsync everysec
no-appendfsync-on-rewrite no
auto-aof-rewrite-percentage 100
auto-aof-rewrite-min-size 64mb
aof-load-truncated yes

# Memory Management
maxmemory 512mb
maxmemory-policy allkeys-lru
maxmemory-samples 5

# Security
requirepass your-secure-password-here
rename-command FLUSHDB ""
rename-command FLUSHALL ""
rename-command DEBUG ""

# Performance
hash-max-ziplist-entries 512
hash-max-ziplist-value 64
list-max-ziplist-size -2
list-compress-depth 0
set-max-intset-entries 512
zset-max-ziplist-entries 128
zset-max-ziplist-value 64
hll-sparse-max-bytes 3000

# Slow Log
slowlog-log-slower-than 10000
slowlog-max-len 128

# Client Output Buffer Limits
client-output-buffer-limit normal 0 0 0
client-output-buffer-limit replica 256mb 64mb 60
client-output-buffer-limit pubsub 32mb 8mb 60
```

### **BrandIntelle API Configuration**

#### **appsettings.json**
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost;Database=BrandIntelle;Trusted_Connection=true;",
    "Redis": "localhost:6379"
  },
  "Redis": {
    "ConnectionString": "localhost:6379",
    "Password": "your-secure-password-here",
    "Database": 0,
    "KeyPrefix": "BrandIntelle:",
    "DefaultExpiration": "01:00:00",
    "UserRightsExpiration": "01:00:00",
    "RateLimitExpiration": "00:01:00"
  }
}
```

#### **appsettings.Production.json**
```json
{
  "Redis": {
    "ConnectionString": "your-production-redis-server:6379",
    "Password": "your-production-password",
    "Database": 0,
    "KeyPrefix": "BrandIntelle:Prod:",
    "DefaultExpiration": "02:00:00",
    "UserRightsExpiration": "02:00:00",
    "RateLimitExpiration": "00:01:00",
    "SSL": true,
    "ConnectTimeout": 5000,
    "SyncTimeout": 5000
  }
}
```

---

## 🔧 **Redis CLI Commands**

### **Basic Operations**

```bash
# Connect to Redis
redis-cli

# Connect with password
redis-cli -a your-password

# Connect to specific database
redis-cli -n 1

# Test connection
ping
# Expected: PONG
```

### **Key Management**

```bash
# List all keys
keys *

# List keys with pattern
keys BrandIntelle:*

# Get key value
get BrandIntelle:UserRights:user123

# Set key value
set test-key "test-value"

# Set key with expiration (seconds)
setex temp-key 60 "expires in 1 minute"

# Check key existence
exists BrandIntelle:UserRights:user123

# Get key type
type BrandIntelle:UserRights:user123

# Get key TTL (time to live)
ttl BrandIntelle:UserRights:user123

# Delete key
del test-key

# Delete all keys (BE CAREFUL!)
flushall
```

### **Hash Operations (Used for User Rights)**

```bash
# Set hash field
hset BrandIntelle:UserRights:user123 DepartmentRights "[1,2,3]"

# Get hash field
hget BrandIntelle:UserRights:user123 DepartmentRights

# Get all hash fields
hgetall BrandIntelle:UserRights:user123

# Check if hash field exists
hexists BrandIntelle:UserRights:user123 BrandRights

# Delete hash field
hdel BrandIntelle:UserRights:user123 ActivityRights
```

### **Monitoring Commands**

```bash
# Monitor all commands in real-time
monitor

# Get Redis info
info

# Get memory usage
info memory

# Get client connections
client list

# Get slow queries
slowlog get 10

# Get Redis configuration
config get maxmemory
```

---

## 📊 **Monitoring & Performance**

### **Redis Performance Metrics**

#### **Memory Usage**
```bash
# Check memory usage
info memory

# Key metrics to monitor:
# used_memory_human: Total memory used
# used_memory_peak_human: Peak memory usage
# mem_fragmentation_ratio: Memory fragmentation
```

#### **Connection Monitoring**
```bash
# Check connected clients
info clients

# Monitor client connections
client list

# Set max connections
config set maxclients 1000
```

#### **Performance Monitoring**
```bash
# Check operations per second
info stats

# Monitor slow queries
config set slowlog-log-slower-than 1000
slowlog get 10

# Check hit/miss ratio
info stats | grep keyspace
```

### **BrandIntelle API Redis Monitoring**

#### **User Rights Cache Monitoring**
```bash
# Check cached user rights
keys BrandIntelle:UserRights:*

# Monitor cache hit rates
info stats | grep keyspace_hits
info stats | grep keyspace_misses

# Check specific user rights
hgetall BrandIntelle:UserRights:user123:app456
```

#### **Rate Limiting Monitoring**
```bash
# Check rate limit counters
keys ratelimit:*

# Monitor rate limit hits
get ratelimit:user:123:/api/auth/login
```

---

## 🛡️ **Security Configuration**

### **Authentication**

```bash
# Set password
config set requirepass your-secure-password

# Change password
config set requirepass new-secure-password

# Authenticate
auth your-secure-password
```

### **Command Renaming/Disabling**

```ini
# In redis.conf
rename-command FLUSHDB ""          # Disable FLUSHDB
rename-command FLUSHALL ""         # Disable FLUSHALL
rename-command DEBUG ""            # Disable DEBUG
rename-command CONFIG "CONFIG_abc123"  # Rename CONFIG
```

### **Network Security**

```ini
# Bind to specific interfaces only
bind 127.0.0.1 192.168.1.100

# Disable protected mode (only if using password)
protected-mode no

# Set client timeout
timeout 300
```

---

## 🐛 **Troubleshooting**

### **Common Issues**

#### **Issue 1: Redis Won't Start**
```bash
# Check if port is in use
netstat -tulpn | grep :6379

# Check Redis logs
tail -f /var/log/redis/redis-server.log

# Start with verbose logging
redis-server --loglevel verbose
```

#### **Issue 2: Connection Refused**
```bash
# Check if Redis is running
ps aux | grep redis

# Check Redis status
systemctl status redis

# Test local connection
redis-cli ping

# Check firewall
sudo ufw status
```

#### **Issue 3: Out of Memory**
```bash
# Check memory usage
redis-cli info memory

# Set memory limit
redis-cli config set maxmemory 512mb

# Set eviction policy
redis-cli config set maxmemory-policy allkeys-lru
```

#### **Issue 4: Slow Performance**
```bash
# Check slow queries
redis-cli slowlog get 10

# Monitor operations
redis-cli monitor

# Check memory fragmentation
redis-cli info memory | grep fragmentation
```

### **BrandIntelle API Specific Issues**

#### **Issue: User Rights Not Cached**
```bash
# Check if keys exist
redis-cli keys "BrandIntelle:UserRights:*"

# Check API logs for Redis connection errors
docker logs brandintelle-api | grep -i redis

# Verify connection string in appsettings.json
```

#### **Issue: Rate Limiting Not Working**
```bash
# Check rate limit keys
redis-cli keys "ratelimit:*"

# Monitor rate limit operations
redis-cli monitor | grep ratelimit

# Check middleware order in Program.cs
```

---

## 🚀 **Performance Optimization**

### **Memory Optimization**

```ini
# Optimize data structures
hash-max-ziplist-entries 512
hash-max-ziplist-value 64
list-max-ziplist-size -2
set-max-intset-entries 512
zset-max-ziplist-entries 128
zset-max-ziplist-value 64

# Enable compression
rdbcompression yes
```

### **Persistence Optimization**

```ini
# For high-write workloads
save ""                    # Disable RDB snapshots
appendonly yes            # Enable AOF
appendfsync everysec      # Sync every second

# For read-heavy workloads
save 900 1               # Enable RDB snapshots
appendonly no            # Disable AOF
```

### **Network Optimization**

```ini
# Increase TCP backlog
tcp-backlog 511

# Enable TCP keepalive
tcp-keepalive 300

# Disable timeout for persistent connections
timeout 0
```

---

## 📈 **Production Deployment**

### **High Availability Setup**

#### **Redis Sentinel**
```bash
# sentinel.conf
port 26379
sentinel monitor mymaster 192.168.1.100 6379 2
sentinel down-after-milliseconds mymaster 5000
sentinel failover-timeout mymaster 10000
sentinel parallel-syncs mymaster 1

# Start sentinel
redis-sentinel sentinel.conf
```

#### **Redis Cluster**
```bash
# Create cluster
redis-cli --cluster create \
  192.168.1.100:7000 192.168.1.100:7001 \
  192.168.1.101:7000 192.168.1.101:7001 \
  192.168.1.102:7000 192.168.1.102:7001 \
  --cluster-replicas 1
```

### **Backup Strategy**

```bash
# Automated backup script
#!/bin/bash
DATE=$(date +%Y%m%d_%H%M%S)
redis-cli --rdb /backup/redis_backup_$DATE.rdb
redis-cli bgsave
```

### **Monitoring in Production**

```bash
# Use Redis monitoring tools
# - RedisInsight (GUI)
# - redis-stat (CLI)
# - Prometheus + Grafana

# Install redis-stat
gem install redis-stat

# Run monitoring
redis-stat --server localhost:6379
```

---

## 🎯 **Next Steps**

1. ✅ **Verify Redis Installation** - Test connection and basic operations
2. 🔧 **Configure BrandIntelle API** - Update connection strings
3. 🗄️ **Setup [Database](./DATABASE_SETUP.md)** - Configure SQL Server
4. 🛠️ **Configure [Development Environment](./DEVELOPMENT_SETUP.md)** - Visual Studio setup
5. 🚀 **Follow [Quick Start Guide](./QUICK_START.md)** - Get API running

---

**🔴 Redis setup complete! Your BrandIntelle API now has blazing-fast caching capabilities!**

# 🎯 Polly & Simmy Demonstration Guide

## Quick Access URLs
- **Main Dashboard**: http://localhost:9092
- **Account Service API**: http://localhost:9090/swagger
- **Portfolio Service API**: http://localhost:9091/swagger
- **PostgreSQL**: localhost:5434

## 🔧 Built-in Resilience Features

### Your application automatically includes:

1. **Polly Retry Policy**: 3 retries with exponential backoff (2s, 4s, 8s)
2. **Circuit Breaker**: Opens after 3 failures, stays open for 30 seconds
3. **Timeout Policy**: 10-second request timeout
4. **Simmy Chaos**: 10% latency injection + 5% fault injection (Development mode only)

---

## 🎮 Live Demonstration Steps

### 1. **See Normal Operations**
```bash
# Open the web dashboard
open http://localhost:9092
```
- Navigate through Dashboard → Accounts → Portfolios
- Notice normal response times (< 1 second)
- Observe successful data loading

### 2. **Observe Automatic Chaos Engineering**
Since chaos is enabled in development mode, simply refresh pages multiple times:

```bash
# Keep refreshing to trigger chaos
# In your browser, press F5 or Cmd+R repeatedly on:
# http://localhost:9092 (Dashboard)
# http://localhost:9092/Home/Accounts
# http://localhost:9092/Home/Portfolios
```

**What you'll see:**
- **Random Delays**: Some page loads take 1-3 seconds (latency injection)
- **Automatic Retries**: Failed requests retry automatically
- **Console Logging**: Polly retry messages in Docker logs

### 3. **View Real-Time Logs**
Open a new terminal to watch the resilience patterns in action:

```bash
# Watch Account Service logs
docker logs schwab-accountservice -f

# Watch Portfolio Service logs (in another terminal)
docker logs schwab-portfolioservice -f

# Watch Web App logs (in another terminal)
docker logs schwab-webapp -f
```

**Look for these log messages:**
- `[Polly Retry] Attempt 1 after 2000ms delay`
- `[Polly Circuit Breaker] Opened for 30 seconds`
- `[Simulated Chaos] Injecting 1500ms latency`
- `[Simulated Chaos] Injecting fault`

### 4. **Manual Circuit Breaker Testing**
Test the circuit breaker by stopping services:

```bash
# Stop Account Service to trigger circuit breaker
docker stop schwab-accountservice

# Now refresh the web dashboard multiple times
# You'll see errors, then the circuit breaker opens

# Restart the service
docker start schwab-accountservice
```

### 5. **API Testing with Curl**
Test resilience patterns directly via API:

```bash
# Test Account Service (watch for retries)
for i in {1..10}; do
  echo "Request $i:"
  curl -w "Time: %{time_total}s\n" http://localhost:9090/api/accounts/health
  sleep 1
done

# Test Portfolio Service (watch for chaos)
for i in {1..10}; do
  echo "Request $i:"
  curl -w "Time: %{time_total}s\n" http://localhost:9091/api/portfolios/health
  sleep 1
done
```

### 6. **Swagger API Testing**
Use the built-in Swagger interfaces:

```bash
# Open Account Service Swagger
open http://localhost:9090/swagger

# Open Portfolio Service Swagger  
open http://localhost:9091/swagger
```

**Try these endpoints repeatedly:**
- `GET /api/accounts` (Account Service)
- `GET /api/portfolios` (Portfolio Service)
- `GET /api/portfolios/1/performance` (Has chaos simulation)

---

## 📊 What to Look For

### **Polly Retry Pattern**
```
[Polly Retry] Attempt 1 after 2000ms delay
[Polly Retry] Attempt 2 after 4000ms delay  
[Polly Retry] Attempt 3 after 8000ms delay
```

### **Circuit Breaker Pattern**
```
[Polly Circuit Breaker] Opened for 30 seconds
[Polly Circuit Breaker] Reset - requests will flow again
```

### **Simmy Chaos Engineering**
```
[Simulated Chaos] Injecting 2500ms latency
[Simulated Chaos] Injecting fault
```

### **Timeout Pattern**
```
[Polly Timeout] Request timed out after 10 seconds
```

---

## 🎯 Advanced Testing Scenarios

### **Scenario 1: Database Connectivity Issues**
```bash
# Stop PostgreSQL to test database resilience
docker stop schwab-postgres

# Try accessing the web app - you'll see graceful error handling
# Restart PostgreSQL
docker start schwab-postgres
```

### **Scenario 2: Network Latency Simulation**
The chaos engineering automatically simulates:
- 10% of requests get 1-3 second delays
- 5% of requests throw exceptions
- All failures trigger automatic retries

### **Scenario 3: Load Testing**
```bash
# Install Apache Bench (if not already installed)
brew install httpie

# Load test with multiple requests
for i in {1..20}; do
  http GET localhost:9092 &
done
wait
```

---

## 🔍 Monitoring Dashboard

### **Check Container Status**
```bash
docker ps
docker-compose logs --tail=50
```

### **Monitor Resource Usage**
```bash
docker stats
```

### **Database Connection**
```bash
psql -h localhost -p 5434 -U schwab_user -d SchwabAdvisoryDB
```

---

## 🎪 Demo Script for Presentations

1. **Show Normal Operations** (30 seconds)
   - Open http://localhost:9092
   - Click through Dashboard, Accounts, Portfolios

2. **Trigger Chaos Engineering** (2 minutes)
   - Refresh pages rapidly to trigger chaos
   - Show Docker logs with Polly messages

3. **Demonstrate Circuit Breaker** (2 minutes)
   - Stop Account Service: `docker stop schwab-accountservice`
   - Show failures and circuit breaker opening
   - Restart: `docker start schwab-accountservice`

4. **API Testing** (1 minute)
   - Open Swagger: http://localhost:9090/swagger
   - Execute endpoints repeatedly to show retries

5. **Show Logs** (1 minute)
   - `docker logs schwab-portfolioservice -f`
   - Point out Polly and Simmy messages

**Total Demo Time: ~6 minutes**

---

## 🏆 Key Takeaways

✅ **Polly Patterns Working**: Automatic retries, circuit breaker, timeouts
✅ **Simmy Chaos**: Random latency and fault injection
✅ **Graceful Degradation**: Services fail gracefully 
✅ **Production Ready**: Real-world resilience patterns
✅ **Observable**: Rich logging and monitoring

This demonstrates production-ready microservices resilience patterns suitable for financial services environments!
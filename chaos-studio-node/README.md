# Schwab Chaos Engineering Studio - Node.js Version

A modern, enterprise-grade chaos engineering platform built with Node.js, Express, and Socket.IO for real-time chaos experiment monitoring.

## Features

- **Real-time Experiment Monitoring** - Live updates via Socket.IO
- **Multiple Chaos Patterns** - Latency injection, fault injection, circuit breaker testing, and load testing
- **Enterprise Dashboard** - Beautiful, responsive UI with real-time metrics
- **Service Health Monitoring** - Monitor multiple microservices simultaneously
- **Experiment History** - Track and analyze past experiments
- **Emergency Stop** - Safety controls for immediate experiment termination

## Quick Start

### Prerequisites
- Node.js 16+ 
- npm or yarn
- Running microservices (Account Service on port 5001, Portfolio Service on port 5002)

### Installation

1. Navigate to the chaos studio directory:
```bash
cd chaos-studio-node
```

2. Install dependencies:
```bash
npm install
```

3. Start the application:
```bash
npm start
```

4. Open your browser and navigate to:
```
http://localhost:3000/chaos/dashboard
```

### Development Mode

For development with auto-restart:
```bash
npm run dev
```

## API Endpoints

- `GET /chaos/dashboard` - Main dashboard view
- `POST /api/chaos/experiment` - Start a new chaos experiment
- `GET /api/chaos/experiment/:id` - Get experiment status
- `POST /api/chaos/experiment/:id/stop` - Stop a specific experiment
- `POST /api/chaos/emergency-stop` - Emergency stop all experiments
- `GET /api/chaos/metrics` - Get service health metrics

## Architecture

### Backend
- **Express.js** - Web framework
- **Socket.IO** - Real-time communication
- **Winston** - Logging
- **Axios** - HTTP client for service calls

### Frontend
- **Bootstrap 5** - UI framework
- **Chart.js** - Data visualization
- **Font Awesome** - Icons
- **Socket.IO Client** - Real-time updates

### Chaos Engines
- **Latency Injection** - Simulates network delays
- **Fault Injection** - Simulates service failures
- **Circuit Breaker** - Tests circuit breaker patterns
- **Load Testing** - Generates high request volumes

## Experiment Types

### 1. Latency Injection
- **Purpose**: Test timeout handling and retry mechanisms
- **Intensity**: 10-50% injection rate
- **Duration**: Configurable delays (100ms-2000ms)

### 2. Fault Injection
- **Purpose**: Test error handling and graceful degradation
- **Intensity**: 5-30% failure rate
- **Types**: TimeoutError, ConnectionError, ServiceUnavailable

### 3. Circuit Breaker Testing
- **Purpose**: Validate circuit breaker patterns
- **Load**: 20-100 rapid requests
- **Patterns**: Failure → Circuit Open → Recovery

### 4. Load Testing
- **Purpose**: Test system performance under load
- **Concurrency**: 5-50 concurrent users
- **Metrics**: Throughput, response time, error rate

## Configuration

### Environment Variables
```bash
PORT=3000                           # Server port
LOG_LEVEL=info                      # Logging level
ACCOUNT_SERVICE_URL=http://localhost:5001
PORTFOLIO_SERVICE_URL=http://localhost:5002
```

### Service Endpoints
Update the chaos engines to target your specific services:
- Account Service: `http://localhost:5001/api/accounts`
- Portfolio Service: `http://localhost:5002/api/portfolios`

## Real-time Monitoring

The dashboard provides real-time updates including:
- Success/failure rates
- Response time metrics
- Throughput measurements
- Experiment progress
- Live event logging

## Safety Features

- **Emergency Stop**: Immediately halt all running experiments
- **Auto-stop**: Configurable thresholds for automatic experiment termination
- **Timeout Protection**: Built-in request timeouts
- **Rate Limiting**: Controlled experiment execution

## Comparison with C# Version

### Advantages of Node.js Version:
- **Real-time Updates**: Socket.IO provides instant feedback
- **Lighter Weight**: Faster startup and lower memory usage
- **JSON-first**: Natural handling of experiment configurations
- **Rich Ecosystem**: Access to excellent chaos engineering libraries
- **Simplified Deployment**: Single process, easier containerization

### Key Improvements:
- WebSocket-based real-time experiment monitoring
- Simplified API design
- Better error handling and logging
- More responsive user interface
- Easier to extend with new chaos patterns

## Development

### Project Structure
```
chaos-studio-node/
├── src/
│   ├── server.js              # Main application entry
│   ├── controllers/           # API controllers
│   ├── models/               # Data models
│   ├── chaos/                # Chaos engineering implementations
│   └── utils/                # Utilities (logging, etc.)
├── views/                    # EJS templates
├── public/                   # Static assets
└── logs/                     # Application logs
```

### Adding New Chaos Patterns
1. Implement the pattern in `src/chaos/chaosEngines.js`
2. Add the experiment type to the controller
3. Update the frontend UI with new experiment cards
4. Add configuration options as needed

## Monitoring and Observability

- **Structured Logging**: Winston with JSON format
- **Health Checks**: Automated service health monitoring
- **Metrics Collection**: Response times, success rates, throughput
- **Event Tracking**: Detailed experiment event logs

## Troubleshooting

### Common Issues:

1. **Services not responding**:
   - Ensure Account Service is running on port 5001
   - Ensure Portfolio Service is running on port 5002
   - Check service health in the dashboard

2. **Real-time updates not working**:
   - Verify Socket.IO connection in browser console
   - Check for WebSocket blocks in network/firewall

3. **Experiments not starting**:
   - Check application logs in `logs/` directory
   - Verify API endpoints are accessible
   - Check for proper request formatting

## Contributing

1. Fork the repository
2. Create a feature branch
3. Implement your changes
4. Add tests if applicable
5. Submit a pull request

## License

This project is part of the Schwab Advisory Services demonstration and is for educational/demonstration purposes.
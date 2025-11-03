const express = require('express');
const http = require('http');
const socketIo = require('socket.io');
const cors = require('cors');
const helmet = require('helmet');
const morgan = require('morgan');
const path = require('path');

const chaosController = require('./controllers/chaosController');
const logger = require('./utils/logger');

const app = express();
const server = http.createServer(app);
const io = socketIo(server, {
  cors: {
    origin: "*",
    methods: ["GET", "POST"]
  }
});

// Middleware
app.use(helmet());
app.use(cors());
app.use(morgan('combined'));
app.use(express.json());
app.use(express.static(path.join(__dirname, '../public')));

// Set view engine
app.set('view engine', 'ejs');
app.set('views', path.join(__dirname, '../views'));

// Make socket.io available to controllers
app.set('io', io);

// Routes
app.use('/api/chaos', chaosController);

// Serve the dashboard
app.get('/', (req, res) => {
  res.redirect('/chaos/dashboard');
});

app.get('/chaos/dashboard', (req, res) => {
  const defaultSettings = {
    latencyEnabled: true,
    latencyPercentage: 10,
    latencyMinMs: 1000,
    latencyMaxMs: 3000,
    faultEnabled: true,
    faultPercentage: 5,
    timeoutEnabled: true,
    timeoutMs: 10000,
    circuitBreakerEnabled: true,
    retryEnabled: true,
    retryCount: 3
  };
  
  res.render('dashboard', { 
    title: 'Chaos Engineering Studio',
    chaosSettings: defaultSettings 
  });
});

// Error handling
app.use((err, req, res, next) => {
  logger.error('Unhandled error:', err);
  res.status(500).json({ error: 'Internal server error' });
});

const PORT = process.env.PORT || 3000;
server.listen(PORT, () => {
  logger.info(`Chaos Studio running on port ${PORT}`);
  logger.info(`Dashboard available at http://localhost:${PORT}/chaos/dashboard`);
});

module.exports = app;
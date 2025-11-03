const express = require('express');
const { v4: uuidv4 } = require('uuid');
const axios = require('axios');
const router = express.Router();
const logger = require('../utils/logger');
const ChaosExperiment = require('../models/ChaosExperiment');
const { applyLatencyChaos, applyFaultChaos, applyCircuitBreakerChaos } = require('../chaos/chaosEngines');

// In-memory storage for running experiments
const runningExperiments = new Map();

// Dashboard endpoint
router.get('/dashboard', (req, res) => {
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
  
  res.json({ chaosSettings: defaultSettings });
});

// Start experiment
router.post('/experiment', async (req, res) => {
  try {
    const experimentId = uuidv4();
    const experiment = new ChaosExperiment({
      id: experimentId,
      name: req.body.name,
      type: req.body.type,
      config: req.body,
      startTime: new Date()
    });

    runningExperiments.set(experimentId, experiment);

    // Start experiment in background
    executeExperiment(experiment, req.app.get('io'));

    res.json({ experimentId, status: 'Started' });
  } catch (error) {
    logger.error('Error starting experiment:', error);
    res.status(500).json({ error: error.message });
  }
});

// Get experiment status
router.get('/experiment/:id', (req, res) => {
  const experiment = runningExperiments.get(req.params.id);
  if (!experiment) {
    return res.status(404).json({ error: 'Experiment not found' });
  }
  res.json(experiment);
});

// Stop experiment
router.post('/experiment/:id/stop', (req, res) => {
  const experiment = runningExperiments.get(req.params.id);
  if (!experiment) {
    return res.status(404).json({ error: 'Experiment not found' });
  }
  
  experiment.status = 'Stopped';
  experiment.endTime = new Date();
  
  logger.info(`Experiment ${req.params.id} stopped by user request`);
  res.json({ success: true, message: 'Experiment stopped successfully' });
});

// Emergency stop
router.post('/emergency-stop', (req, res) => {
  try {
    runningExperiments.forEach(experiment => {
      experiment.status = 'Emergency Stopped';
      experiment.endTime = new Date();
    });
    
    logger.warn('Emergency stop activated - all chaos experiments terminated');
    res.json({ success: true, message: 'Emergency stop completed' });
  } catch (error) {
    logger.error('Error during emergency stop:', error);
    res.status(500).json({ success: false, message: error.message });
  }
});

// Get metrics
router.get('/metrics', async (req, res) => {
  try {
    const metrics = await collectMetrics();
    res.json(metrics);
  } catch (error) {
    logger.error('Error getting metrics:', error);
    res.status(500).json({ error: error.message });
  }
});

async function executeExperiment(experiment, io) {
  try {
    experiment.status = 'Running';
    
    for (let i = 0; i < experiment.config.requestCount; i++) {
      if (experiment.status !== 'Running') break;
      
      const requestResult = await executeSingleRequest(experiment.config, i);
      experiment.requestResults.push(requestResult);
      
      // Update metrics
      updateExperimentMetrics(experiment);
      
      // Emit real-time update via WebSocket
      io.emit('experimentUpdate', {
        experimentId: experiment.id,
        progress: (i + 1) / experiment.config.requestCount,
        metrics: experiment.getMetrics()
      });
      
      // Wait between requests
      const delayMs = (experiment.config.durationSeconds * 1000) / experiment.config.requestCount;
      await new Promise(resolve => setTimeout(resolve, delayMs));
    }
    
    experiment.status = 'Completed';
    experiment.endTime = new Date();
    
    io.emit('experimentComplete', { experimentId: experiment.id, result: experiment });
    
  } catch (error) {
    logger.error('Experiment failed:', error);
    experiment.status = 'Failed';
    experiment.endTime = new Date();
    experiment.error = error.message;
  }
}

async function executeSingleRequest(config, requestIndex) {
  const startTime = new Date();
  const requestId = `${config.type}-${requestIndex + 1}`;
  
  try {
    // Apply chaos based on experiment type
    await applyChaosEngineering(config, requestIndex);
    
    // Make actual HTTP request
    const response = await axios.get(config.endpoint, {
      timeout: config.timeoutMs || 30000,
      validateStatus: () => true // Don't throw for HTTP error status codes
    });
    
    const endTime = new Date();
    const responseTime = endTime - startTime;
    
    return {
      requestId,
      success: response.status >= 200 && response.status < 400,
      statusCode: response.status,
      responseTimeMs: responseTime,
      startTime,
      endTime,
      errorMessage: response.status >= 400 ? `HTTP ${response.status}` : null
    };
    
  } catch (error) {
    const endTime = new Date();
    return {
      requestId,
      success: false,
      statusCode: 0,
      responseTimeMs: endTime - startTime,
      startTime,
      endTime,
      errorMessage: error.message
    };
  }
}

async function applyChaosEngineering(config, requestIndex) {
  switch (config.type.toLowerCase()) {
    case 'latency':
      await applyLatencyChaos();
      break;
    case 'fault':
      await applyFaultChaos();
      break;
    case 'circuit-breaker':
      await applyCircuitBreakerChaos();
      break;
  }
}

function updateExperimentMetrics(experiment) {
  experiment.successCount = experiment.requestResults.filter(r => r.success).length;
  experiment.failureCount = experiment.requestResults.filter(r => !r.success).length;
  
  if (experiment.endTime) {
    experiment.duration = experiment.endTime - experiment.startTime;
  } else {
    experiment.duration = new Date() - experiment.startTime;
  }
  
  // Calculate throughput
  const durationSeconds = experiment.duration / 1000;
  experiment.throughput = durationSeconds > 0 ? experiment.requestResults.length / durationSeconds : 0;
  
  // Calculate response time metrics
  const successfulResults = experiment.requestResults.filter(r => r.success);
  if (successfulResults.length > 0) {
    experiment.averageResponseTime = successfulResults.reduce((sum, r) => sum + r.responseTimeMs, 0) / successfulResults.length;
    experiment.minResponseTime = Math.min(...successfulResults.map(r => r.responseTimeMs));
    experiment.maxResponseTime = Math.max(...successfulResults.map(r => r.responseTimeMs));
  } else {
    experiment.averageResponseTime = 0;
    experiment.minResponseTime = 0;
    experiment.maxResponseTime = 0;
  }
}

async function collectMetrics() {
  const metrics = {
    lastUpdated: new Date(),
    totalRequests: 0,
    successfulRequests: 0,
    failedRequests: 0,
    averageResponseTime: 0,
    retryAttempts: 0,
    circuitBreakerTrips: 0,
    timeoutOccurrences: 0,
    latencyInjections: 0,
    faultInjections: 0
  };

  try {
    // Test Account Service (Docker port 9090)
    const accountStart = Date.now();
    const accountResponse = await axios.get('http://localhost:9090/api/accounts', { timeout: 5000 });
    const accountDuration = Date.now() - accountStart;
    
    metrics.accountServiceStatus = accountResponse.status === 200 ? 'Healthy' : 'Unhealthy';
    metrics.accountServiceResponseTime = accountDuration;

    // Test Portfolio Service (Docker port 9091)
    const portfolioStart = Date.now();
    const portfolioResponse = await axios.get('http://localhost:9091/api/portfolios', { timeout: 5000 });
    const portfolioDuration = Date.now() - portfolioStart;
    
    metrics.portfolioServiceStatus = portfolioResponse.status === 200 ? 'Healthy' : 'Unhealthy';
    metrics.portfolioServiceResponseTime = portfolioDuration;

    // Add aggregated metrics from running experiments
    runningExperiments.forEach(experiment => {
      metrics.totalRequests += experiment.requestResults.length;
      metrics.successfulRequests += experiment.successCount;
      metrics.failedRequests += experiment.failureCount;
    });

    metrics.averageResponseTime = (metrics.accountServiceResponseTime + metrics.portfolioServiceResponseTime) / 2;

  } catch (error) {
    logger.error('Error collecting metrics:', error);
    metrics.accountServiceStatus = 'Error';
    metrics.portfolioServiceStatus = 'Error';
    metrics.accountServiceResponseTime = 0;
    metrics.portfolioServiceResponseTime = 0;
  }

  return metrics;
}

module.exports = router;
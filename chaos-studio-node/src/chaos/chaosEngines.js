const logger = require('../utils/logger');

async function applyLatencyChaos() {
  if (Math.random() < 0.25) { // 25% injection rate
    const delay = Math.floor(Math.random() * 900) + 100; // 100-1000ms
    logger.debug(`Injecting latency: ${delay}ms`);
    await new Promise(resolve => setTimeout(resolve, delay));
  }
}

async function applyFaultChaos() {
  if (Math.random() < 0.15) { // 15% fault rate
    const faultTypes = ['TimeoutError', 'ConnectionError', 'ServiceUnavailable'];
    const faultType = faultTypes[Math.floor(Math.random() * faultTypes.length)];
    logger.debug(`Injecting fault: ${faultType}`);
    throw new Error(`Injected fault: ${faultType}`);
  }
}

async function applyCircuitBreakerChaos() {
  // Circuit breaker logic would go here
  // This is a simplified version
  if (Math.random() < 0.1) { // 10% circuit breaker activation
    logger.debug('Circuit breaker activated');
    throw new Error('Circuit breaker open');
  }
}

module.exports = {
  applyLatencyChaos,
  applyFaultChaos,
  applyCircuitBreakerChaos
};
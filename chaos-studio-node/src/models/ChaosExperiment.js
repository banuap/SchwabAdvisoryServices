class ChaosExperiment {
  constructor({ id, name, type, config, startTime }) {
    this.id = id;
    this.name = name;
    this.type = type;
    this.config = config;
    this.startTime = startTime;
    this.endTime = null;
    this.status = 'Pending';
    this.requestResults = [];
    this.successCount = 0;
    this.failureCount = 0;
    this.duration = 0;
    this.throughput = 0;
    this.averageResponseTime = 0;
    this.minResponseTime = 0;
    this.maxResponseTime = 0;
    this.error = null;
  }

  getMetrics() {
    return {
      successCount: this.successCount,
      failureCount: this.failureCount,
      successRate: this.requestResults.length > 0 ? (this.successCount / this.requestResults.length) * 100 : 0,
      duration: this.duration,
      throughput: this.throughput,
      averageResponseTime: this.averageResponseTime,
      minResponseTime: this.minResponseTime,
      maxResponseTime: this.maxResponseTime
    };
  }

  toJSON() {
    return {
      experimentId: this.id,
      name: this.name,
      type: this.type,
      status: this.status,
      startTime: this.startTime,
      endTime: this.endTime,
      duration: this.duration,
      requestResults: this.requestResults,
      successCount: this.successCount,
      failureCount: this.failureCount,
      successRate: this.requestResults.length > 0 ? (this.successCount / this.requestResults.length) * 100 : 0,
      throughput: this.throughput,
      averageResponseTime: this.averageResponseTime,
      minResponseTime: this.minResponseTime,
      maxResponseTime: this.maxResponseTime,
      error: this.error
    };
  }
}

module.exports = ChaosExperiment;
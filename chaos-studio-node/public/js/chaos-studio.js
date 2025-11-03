// Enhanced Chaos Engineering Studio JavaScript for Node.js
class ChaosStudio {
    constructor() {
        this.isExperimentRunning = false;
        this.currentExperiment = null;
        this.metricsUpdateInterval = null;
        this.experimentTimer = null;
        
        // Initialize when DOM is ready
        if (document.readyState === 'loading') {
            document.addEventListener('DOMContentLoaded', () => this.init());
        } else {
            this.init();
        }
    }
    
    init() {
        console.log('🚀 Initializing Chaos Studio...');
        this.setupEventListeners();
        this.setupSliderListeners();
        this.startHealthMonitoring();
        this.initializeCharts();
        console.log('✅ Chaos Studio initialized successfully');
    }
    
    setupEventListeners() {
        console.log('🔧 Setting up event listeners...');
        
        // Use event delegation for experiment buttons
        document.addEventListener('click', (e) => {
            // Handle experiment buttons
            const experimentBtn = e.target.closest('.experiment-btn');
            if (experimentBtn) {
                e.preventDefault();
                e.stopPropagation();
                
                const experimentCard = experimentBtn.closest('.experiment-card');
                const experimentType = experimentCard ? experimentCard.dataset.experiment : experimentBtn.dataset.experiment;
                
                if (experimentType) {
                    console.log(`🎯 Experiment button clicked: ${experimentType}`);
                    this.handleExperimentClick(experimentType);
                }
                return;
            }
            
            // Handle stop experiment button
            if (e.target.closest('#stop-experiment')) {
                console.log('⏹️ Stop experiment clicked');
                this.stopExperiment();
                return;
            }
            
            // Handle emergency stop button
            if (e.target.closest('#emergency-stop')) {
                console.log('🚨 Emergency stop clicked');
                this.emergencyStop();
                return;
            }
        });
        
        console.log('✅ Event listeners setup complete');
    }
    
    handleExperimentClick(experimentType) {
        if (this.isExperimentRunning) {
            this.showNotification('warning', 'Experiment Running', 'Please stop the current experiment before starting a new one.');
            return;
        }
        
        console.log(`🧪 Starting ${experimentType} experiment...`);
        
        const config = {
            type: experimentType,
            name: `${this.getExperimentDisplayName(experimentType)} - ${new Date().toLocaleTimeString()}`,
            endpoint: this.getEndpointForExperiment(experimentType),
            requestCount: 10,
            durationSeconds: 30
        };
        
        this.startExperiment(config);
    }
    
    getExperimentDisplayName(type) {
        const names = {
            'latency': 'Latency Injection',
            'fault': 'Fault Injection', 
            'circuit-breaker': 'Circuit Breaker Test',
            'load': 'Load Test'
        };
        return names[type] || 'Experiment';
    }
    
    getEndpointForExperiment(type) {
        // Default to account service for now
        return 'http://localhost:9090/api/accounts';
    }

    initSocketConnection() {
        this.socket = io();
        
        this.socket.on('experimentUpdate', (data) => {
            this.updateLiveResults(data);
        });
        
        this.socket.on('experimentComplete', (data) => {
            this.onExperimentComplete(data.result);
        });
        
        console.log('🔌 Socket.IO connection established');
    }
    
    async startExperiment(config) {
        if (this.isExperimentRunning) {
            this.showNotification('warning', 'Experiment Already Running', 'Please wait for the current experiment to complete.');
            return;
        }
        
        try {
            console.log('🧪 Starting experiment:', config);
            
            this.isExperimentRunning = true;
            this.currentExperiment = config;
            
            // Show results dashboard
            this.showResultsDashboard();
            this.updateExperimentDisplay();
            
            // Call the Node.js API
            const response = await fetch('/api/chaos/experiment', {
                method: 'POST',
                headers: {
                    'Content-Type': 'application/json'
                },
                body: JSON.stringify(config)
            });
            
            if (!response.ok) {
                const errorText = await response.text();
                console.error('Backend error:', response.status, errorText);
                throw new Error(`Backend error: ${response.status} - ${errorText}`);
            }

            const result = await response.json();
            console.log('✅ Experiment started successfully:', result);
            
            // Start progress timer
            this.startExperimentTimer(config.durationSeconds || 30);

        } catch (error) {
            console.error('❌ Error starting experiment:', error);
            
            // Reset state on error
            this.isExperimentRunning = false;
            this.currentExperiment = null;
            this.hideResultsDashboard();
            
            this.showNotification('error', 'Experiment Failed', 
                `Failed to start experiment: ${error.message}`);
        }
    }
    
    async stopExperiment() {
        if (!this.isExperimentRunning) return;
        
        try {
            const response = await fetch('/api/chaos/emergency-stop', {
                method: 'POST',
                headers: {
                    'Content-Type': 'application/json'
                }
            });
            
            if (response.ok) {
                this.isExperimentRunning = false;
                this.currentExperiment = null;
                this.hideResultsDashboard();
                this.clearTimers();
                
                this.showNotification('success', 'Experiment Stopped', 'Experiment stopped successfully.');
            }
        } catch (error) {
            console.error('Error stopping experiment:', error);
            this.showNotification('error', 'Error', 'Failed to stop experiment.');
        }
    }
    
    async emergencyStop() {
        try {
            const response = await fetch('/api/chaos/emergency-stop', {
                method: 'POST',
                headers: {
                    'Content-Type': 'application/json'
                }
            });
            
            if (response.ok) {
                this.isExperimentRunning = false;
                this.currentExperiment = null;
                this.hideResultsDashboard();
                this.clearTimers();
                
                this.showNotification('warning', 'Emergency Stop', 'All experiments stopped immediately.');
            }
        } catch (error) {
            console.error('Error during emergency stop:', error);
        }
    }
    
    showResultsDashboard() {
        const dashboard = document.getElementById('results-dashboard');
        if (dashboard) {
            dashboard.style.display = 'block';
            dashboard.scrollIntoView({ behavior: 'smooth' });
        }
    }
    
    hideResultsDashboard() {
        const dashboard = document.getElementById('results-dashboard');
        if (dashboard) {
            dashboard.style.display = 'none';
        }
    }
    
    updateExperimentDisplay() {
        // Update experiment name
        const nameElement = document.getElementById('experiment-name');
        if (nameElement && this.currentExperiment) {
            nameElement.textContent = this.currentExperiment.name;
        }
        
        // Show stop button
        const stopButton = document.getElementById('stop-experiment');
        if (stopButton) {
            stopButton.style.display = 'inline-block';
        }
        
        // Show emergency stop
        const emergencyButton = document.getElementById('emergency-stop');
        if (emergencyButton) {
            emergencyButton.style.display = 'inline-block';
        }
    }
    
    updateLiveResults(data) {
        if (!data.metrics) return;
        
        const metrics = data.metrics;
        
        // Update live metrics
        this.updateElement('live-success-rate', `${metrics.successRate.toFixed(1)}%`);
        this.updateElement('live-avg-response', `${metrics.averageResponseTime.toFixed(0)} ms`);
        this.updateElement('live-throughput', `${metrics.throughput.toFixed(2)}/sec`);
        
        // Update progress
        if (data.progress) {
            const progressPercentage = Math.round(data.progress * 100);
            this.updateElement('progress-percentage', `${progressPercentage}%`);
            
            const progressBar = document.getElementById('experiment-progress-bar');
            if (progressBar) {
                progressBar.style.width = `${progressPercentage}%`;
            }
        }
    }
    
    onExperimentComplete(result) {
        this.isExperimentRunning = false;
        this.currentExperiment = null;
        this.clearTimers();
        
        this.showNotification('success', 'Experiment Complete', 
            `Experiment completed with ${result.successRate?.toFixed(1)}% success rate.`);
        
        // Hide results dashboard after a delay
        setTimeout(() => {
            this.hideResultsDashboard();
        }, 5000);
    }
    
    startExperimentTimer(durationSeconds) {
        let elapsedSeconds = 0;
        
        this.experimentTimer = setInterval(() => {
            elapsedSeconds++;
            const minutes = Math.floor(elapsedSeconds / 60);
            const seconds = elapsedSeconds % 60;
            const timeString = `${minutes.toString().padStart(2, '0')}:${seconds.toString().padStart(2, '0')}`;
            
            this.updateElement('experiment-duration', timeString);
            
            if (elapsedSeconds >= durationSeconds) {
                this.clearTimers();
            }
        }, 1000);
    }
    
    clearTimers() {
        if (this.experimentTimer) {
            clearInterval(this.experimentTimer);
            this.experimentTimer = null;
        }
        
        if (this.metricsUpdateInterval) {
            clearInterval(this.metricsUpdateInterval);
            this.metricsUpdateInterval = null;
        }
    }
    
    // Health monitoring methods
    startHealthMonitoring() {
        this.checkServiceHealth();
        
        // Update metrics every 30 seconds
        this.metricsUpdateInterval = setInterval(() => {
            this.checkServiceHealth();
        }, 30000);
    }
    
    async checkServiceHealth() {
        try {
            const response = await fetch('/api/chaos/metrics');
            if (response.ok) {
                const metrics = await response.json();
                this.updateHealthMetrics(metrics);
            } else {
                this.updateHealthMetricsWithDefaults();
            }
        } catch (error) {
            console.error('Error checking service health:', error);
            this.updateHealthMetricsWithDefaults();
        }
        
        this.updateLastCheckTime();
    }
    
    updateHealthMetrics(metrics) {
        // Update service status
        this.updateServiceStatus('account', metrics.accountServiceStatus);
        this.updateServiceStatus('portfolio', metrics.portfolioServiceStatus);
        
        // Update response times
        this.updateServiceMetric('account-response-time', `${metrics.accountServiceResponseTime} ms`);
        this.updateServiceMetric('portfolio-response-time', `${metrics.portfolioServiceResponseTime} ms`);
        
        // Update success rates (mock data)
        this.updateServiceMetric('account-success-rate', '99.2%');
        this.updateServiceMetric('portfolio-success-rate', '98.8%');
        
        // Update throughput (mock data)
        this.updateServiceMetric('account-rps', '145/min');
        this.updateServiceMetric('portfolio-rps', '128/min');
    }
    
    updateHealthMetricsWithDefaults() {
        // Set default values when services are unavailable
        this.updateServiceStatus('account', 'Unknown');
        this.updateServiceStatus('portfolio', 'Unknown');
        
        this.updateServiceMetric('account-response-time', '-- ms');
        this.updateServiceMetric('portfolio-response-time', '-- ms');
        this.updateServiceMetric('account-success-rate', '--%');
        this.updateServiceMetric('portfolio-success-rate', '--%');
        this.updateServiceMetric('account-rps', '--/min');
        this.updateServiceMetric('portfolio-rps', '--/min');
    }
    
    updateServiceMetric(elementId, value) {
        const element = document.getElementById(elementId);
        if (element) {
            element.textContent = value;
        }
    }
    
    updateServiceStatus(service, status) {
        const badge = document.getElementById(`${service}-status-badge`);
        if (badge) {
            const icon = badge.querySelector('i');
            const span = badge.querySelector('span');
            
            // Remove existing classes
            badge.classList.remove('healthy', 'unhealthy', 'unknown');
            
            switch (status.toLowerCase()) {
                case 'healthy':
                    badge.classList.add('healthy');
                    if (icon) icon.className = 'fas fa-check-circle';
                    if (span) span.textContent = 'Healthy';
                    break;
                case 'unhealthy':
                    badge.classList.add('unhealthy');
                    if (icon) icon.className = 'fas fa-exclamation-triangle';
                    if (span) span.textContent = 'Unhealthy';
                    break;
                default:
                    badge.classList.add('unknown');
                    if (icon) icon.className = 'fas fa-question-circle';
                    if (span) span.textContent = 'Unknown';
                    break;
            }
        }
    }
    
    updateLastCheckTime() {
        const element = document.getElementById('last-check-time');
        if (element) {
            const now = new Date();
            element.textContent = now.toLocaleTimeString();
        }
    }
    
    setupSliderListeners() {
        // Latency slider
        const latencySlider = document.getElementById('latency-slider');
        const latencyIntensity = document.getElementById('latency-intensity');
        if (latencySlider && latencyIntensity) {
            latencySlider.addEventListener('input', (e) => {
                latencyIntensity.textContent = e.target.value;
            });
        }
        
        // Fault slider
        const faultSlider = document.getElementById('fault-slider');
        const faultIntensity = document.getElementById('fault-intensity');
        if (faultSlider && faultIntensity) {
            faultSlider.addEventListener('input', (e) => {
                faultIntensity.textContent = e.target.value;
            });
        }
        
        // Circuit breaker slider
        const circuitSlider = document.getElementById('circuit-slider');
        const circuitBurst = document.getElementById('circuit-burst');
        if (circuitSlider && circuitBurst) {
            circuitSlider.addEventListener('input', (e) => {
                circuitBurst.textContent = e.target.value;
            });
        }
        
        // Load test slider
        const loadSlider = document.getElementById('load-slider');
        const loadUsers = document.getElementById('load-users');
        if (loadSlider && loadUsers) {
            loadSlider.addEventListener('input', (e) => {
                loadUsers.textContent = e.target.value;
            });
        }
    }
    
    // Utility methods
    initializeCharts() {
        // Initialize Chart.js charts for service metrics
        // This is a simplified version - you can expand this as needed
        console.log('📊 Charts initialized');
    }
    
    updateElement(id, value) {
        const element = document.getElementById(id);
        if (element) {
            element.textContent = value;
        }
    }
    
    showNotification(type, title, message) {
        // Simple notification system
        console.log(`${type.toUpperCase()}: ${title} - ${message}`);
        
        // You can integrate with a proper notification library here
        alert(`${title}: ${message}`);
    }
    
    // Placeholder methods for UI interactions
    showHelpDialog() {
        alert('Chaos Engineering Studio Help\n\nThis is a chaos engineering platform for testing system resilience.\n\n1. Start with the Service Health Monitor\n2. Choose an experiment type\n3. Run controlled chaos tests\n4. Analyze the results');
    }
    
    hideQuickStart() {
        const quickStart = document.getElementById('quick-start');
        if (quickStart) {
            quickStart.style.display = 'none';
        }
    }
    
    showTemplateSelector() {
        alert('Experiment templates coming soon!');
    }
    
    showExperimentHistory() {
        const historySection = document.getElementById('history-section');
        if (historySection) {
            historySection.scrollIntoView({ behavior: 'smooth' });
        }
    }
    
    refreshHealthStatus() {
        this.checkServiceHealth();
        this.showNotification('info', 'Refreshed', 'Service health status updated.');
    }
    
    exportHealthReport() {
        alert('Health report export coming soon!');
    }
    
    clearEventLog() {
        const logContainer = document.getElementById('live-log');
        if (logContainer) {
            logContainer.innerHTML = '<div class="log-entry info"><span class="log-timestamp">[00:00:00]</span><span class="log-level">INFO</span><span class="log-message">Event log cleared</span></div>';
        }
    }
    
    exportEventLog() {
        alert('Event log export coming soon!');
    }
}

// Make ChaosStudio available globally
window.ChaosStudio = ChaosStudio;
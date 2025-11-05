require('dotenv').config();
const cron = require('node-cron');
const winston = require('winston');
const SyncManager = require('./src/SyncManager');
const EmailService = require('./src/EmailService');

// Configure logger
const logger = winston.createLogger({
  level: process.env.LOG_LEVEL || 'info',
  format: winston.format.combine(
    winston.format.timestamp(),
    winston.format.errors({ stack: true }),
    winston.format.json()
  ),
  transports: [
    new winston.transports.Console({
      format: winston.format.combine(
        winston.format.colorize(),
        winston.format.simple()
      )
    }),
    new winston.transports.File({ 
      filename: process.env.LOG_FILE || './logs/sync-service.log',
      maxsize: 10485760, // 10MB
      maxFiles: 5
    })
  ]
});

// Initialize services
const syncManager = new SyncManager(logger);
const emailService = new EmailService(logger);

// Graceful shutdown handler
process.on('SIGINT', () => {
  logger.info('🛑 Sync service shutting down gracefully...');
  process.exit(0);
});

process.on('SIGTERM', () => {
  logger.info('🛑 Sync service terminated');
  process.exit(0);
});

// Main sync function
async function performScheduledSync() {
  const startTime = new Date();
  logger.info('🔄 Starting scheduled ADO sync...', { timestamp: startTime.toISOString() });

  try {
    const result = await syncManager.performFullSync();
    
    const duration = Date.now() - startTime.getTime();
    logger.info('✅ Scheduled sync completed successfully', {
      duration: `${duration}ms`,
      projectsSync: result.projectsSync,
      totalWorkItems: result.totalWorkItems,
      errors: result.errors?.length || 0
    });

    // Send success summary if there were any issues
    if (result.errors && result.errors.length > 0) {
      await emailService.sendSyncAlert({
        type: 'partial_success',
        summary: result,
        errors: result.errors
      });
    }

  } catch (error) {
    const duration = Date.now() - startTime.getTime();
    logger.error('❌ Scheduled sync failed', {
      duration: `${duration}ms`,
      error: error.message,
      stack: error.stack
    });

    // Send failure alert
    await emailService.sendSyncAlert({
      type: 'failure',
      error: error.message,
      duration
    });
  }
}

// Manual sync function for testing
async function performManualSync() {
  logger.info('🧪 Starting manual sync for testing...');
  await performScheduledSync();
}

// Schedule the sync job
const scheduleExpression = process.env.SYNC_SCHEDULE || '0 22 * * *'; // Default: 10pm daily
logger.info(`📅 Sync service scheduled: ${scheduleExpression} (daily at 10pm)`);

cron.schedule(scheduleExpression, performScheduledSync, {
  scheduled: true,
  timezone: "America/New_York" // Adjust timezone as needed
});

// Start the service
logger.info('🚀 ADO Sync Service started successfully');
logger.info('📊 Service will sync all Azure DevOps projects nightly at 10pm');
logger.info('📧 Alerts will be sent to: ' + process.env.ALERT_EMAIL);

// If running with --manual flag, run sync immediately
if (process.argv.includes('--manual')) {
  performManualSync();
} else {
  logger.info('⏰ Waiting for scheduled sync time...');
}

// Keep the process alive
setInterval(() => {
  // Health check - could be expanded to monitor service health
}, 60000); // Check every minute
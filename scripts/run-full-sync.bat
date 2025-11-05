@echo off
echo Starting Azure DevOps Full Sync at %DATE% %TIME%
cd /d "C:\Users\Ketan\Delivery-Automation-Platform\RequirementsQualityAnalyzer\src\delivery-automation-frontend"
node scripts\production-ado-sync.js
echo Sync completed at %DATE% %TIME%
pause
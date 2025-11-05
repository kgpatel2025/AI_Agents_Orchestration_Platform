# Simple PowerShell script to schedule the Azure DevOps full sync for 8 PM tonight
# Creates a Windows scheduled task for the sync

$TaskName = "ADO-FullSync-Initial"
$SyncTime = "20:00"  # 8:00 PM
$ScriptPath = "C:\Users\Ketan\Delivery-Automation-Platform\RequirementsQualityAnalyzer\src\delivery-automation-frontend\scripts\production-ado-sync.js"
$WorkingDirectory = "C:\Users\Ketan\Delivery-Automation-Platform\RequirementsQualityAnalyzer\src\delivery-automation-frontend"

Write-Host "🕐 Scheduling Azure DevOps Full Sync for TODAY at $SyncTime" -ForegroundColor Green

# Calculate trigger time
$Today = Get-Date
$TriggerTime = Get-Date -Hour 20 -Minute 0 -Second 0

# If 8 PM has already passed today, schedule for tomorrow
if ($TriggerTime -lt (Get-Date)) {
    $TriggerTime = $TriggerTime.AddDays(1)
    Write-Warning "⚠️  8 PM has already passed today. Scheduling for tomorrow: $($TriggerTime.ToString('yyyy-MM-dd HH:mm'))"
}

Write-Host "⏰ Scheduled for: $($TriggerTime.ToString('yyyy-MM-dd HH:mm'))"

# Create scheduled task using schtasks command (more reliable)
$Command = "node"
$Arguments = "`"$ScriptPath`""

$TaskCommand = @"
schtasks /create /tn "$TaskName" /tr "cmd /c cd /d `"$WorkingDirectory`" && $Command $Arguments" /sc once /st $SyncTime /sd $($TriggerTime.ToString('MM/dd/yyyy')) /f
"@

Write-Host "📋 Creating scheduled task..."
Write-Host "Command: $TaskCommand"

try {
    Invoke-Expression $TaskCommand
    
    Write-Host ""
    Write-Host "✅ SUCCESS! Scheduled task created!" -ForegroundColor Green
    Write-Host "🕐 Task Name: $TaskName"
    Write-Host "⏰ Scheduled for: $($TriggerTime.ToString('yyyy-MM-dd HH:mm'))"
    Write-Host "⚡ Estimated duration: 6+ hours"
    Write-Host "📊 Will sync 34 active projects (~76,043 work items)"
    Write-Host ""
    Write-Host "🔍 To monitor the task:"
    Write-Host "   - Open Task Scheduler: taskschd.msc"
    Write-Host "   - Look for '$TaskName'"
    Write-Host "   - Check logs in: C:\Users\Ketan\Delivery-Automation-Platform\RequirementsQualityAnalyzer\logs\"
    Write-Host ""
    Write-Host "⚠️  KEEP YOUR COMPUTER ON TONIGHT!"
    
} catch {
    Write-Error "❌ Failed to create scheduled task: $($_.Exception.Message)"
    Write-Host ""
    Write-Host "🔧 Manual alternative - Run this command as Administrator:"
    Write-Host $TaskCommand
}

# List all scheduled tasks
Write-Host ""
Write-Host "📅 Checking scheduled tasks..."
schtasks /query /tn $TaskName /fo list
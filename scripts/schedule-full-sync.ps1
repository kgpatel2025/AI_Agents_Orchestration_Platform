# PowerShell script to schedule the Azure DevOps full sync for 8 PM tonight
# Run this script as Administrator to create the scheduled task

param(
    [string]$SyncTime = "20:00",  # 8:00 PM in 24-hour format
    [string]$TaskName = "ADO-FullSync-Initial"
)

# Configuration
$ScriptPath = "C:\Users\Ketan\Delivery-Automation-Platform\RequirementsQualityAnalyzer\src\delivery-automation-frontend\scripts\production-ado-sync.js"
$WorkingDirectory = "C:\Users\Ketan\Delivery-Automation-Platform\RequirementsQualityAnalyzer\src\delivery-automation-frontend"
$LogPath = "C:\Users\Ketan\Delivery-Automation-Platform\RequirementsQualityAnalyzer\logs"
$LogFile = "$LogPath\ado-sync-$(Get-Date -Format 'yyyy-MM-dd').log"

Write-Host "🕐 Scheduling Azure DevOps Full Sync for TODAY at $SyncTime" -ForegroundColor Green
Write-Host "📁 Script: $ScriptPath"
Write-Host "📂 Working Directory: $WorkingDirectory"
Write-Host "📝 Log File: $LogFile"

# Ensure log directory exists
if (!(Test-Path $LogPath)) {
    New-Item -ItemType Directory -Path $LogPath -Force
    Write-Host "✅ Created log directory: $LogPath"
}

# Create the scheduled task
try {
    # Define the action (what to run)
    $Action = New-ScheduledTaskAction -Execute "node" -Argument "`"$ScriptPath`"" -WorkingDirectory $WorkingDirectory

    # Define the trigger (when to run)
    $Today = Get-Date
    $TriggerTime = [DateTime]::ParseExact("$($Today.ToString('yyyy-MM-dd')) $SyncTime", "yyyy-MM-dd HH:mm", $null)
    
    # If the time has already passed today, schedule for tomorrow
    if ($TriggerTime -lt (Get-Date)) {
        $TriggerTime = $TriggerTime.AddDays(1)
        Write-Warning "⚠️  $SyncTime has already passed today. Scheduling for tomorrow: $($TriggerTime.ToString('yyyy-MM-dd HH:mm'))"
    }
    
    $Trigger = New-ScheduledTaskTrigger -Once -At $TriggerTime

    # Define settings
    $Settings = New-ScheduledTaskSettingsSet -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -StartWhenAvailable

    # Define principal (run as current user)
    $Principal = New-ScheduledTaskPrincipal -UserId $env:USERNAME -LogonType Interactive

    # Create the task
    $Task = New-ScheduledTask -Action $Action -Trigger $Trigger -Settings $Settings -Principal $Principal -Description "Azure DevOps Full Sync - Initial data load for all active projects"

    # Register the task
    Register-ScheduledTask -TaskName $TaskName -InputObject $Task -Force

    Write-Host ""
    Write-Host "✅ SUCCESS! Scheduled task created successfully!" -ForegroundColor Green
    Write-Host "🕐 Task Name: $TaskName"
    Write-Host "⏰ Scheduled for: $($TriggerTime.ToString('yyyy-MM-dd HH:mm'))"
    Write-Host "⚡ Estimated duration: 6+ hours"
    Write-Host "📊 Will sync 34 active projects (~76,043 work items)"
    Write-Host ""
    Write-Host "📋 Task Details:"
    Write-Host "   - Command: node `"$ScriptPath`""
    Write-Host "   - Working Directory: $WorkingDirectory"
    Write-Host "   - Log Location: $LogFile"
    Write-Host ""
    Write-Host "🔍 To monitor the task:"
    Write-Host "   1. Open Task Scheduler (taskschd.msc)"
    Write-Host "   2. Look for '$TaskName' in Task Scheduler Library"
    Write-Host "   3. Check the log file: $LogFile"
    Write-Host ""
    Write-Host "⚠️  IMPORTANT NOTES:"
    Write-Host "   - Keep your computer on and connected to internet"
    Write-Host "   - The sync will run for 6+ hours (estimated completion: 2+ AM)"
    Write-Host "   - You can work normally while it runs in the background"
    Write-Host "   - Database will be created at: $WorkingDirectory\data\ado-sync.db"

} catch {
    Write-Error "❌ Failed to create scheduled task: $($_.Exception.Message)"
    Write-Host ""
    Write-Host "🔧 Manual scheduling alternative:"
    Write-Host "   1. Open Task Scheduler (Win+R, type taskschd.msc)"
    Write-Host "   2. Create Basic Task..."
    Write-Host "   3. Set trigger for today at $SyncTime"
    Write-Host "   4. Action: Start a program"
    Write-Host "   5. Program: node"
    Write-Host "   6. Arguments: `"$ScriptPath`""
    Write-Host "   7. Start in: $WorkingDirectory"
}
}

# Show existing scheduled tasks related to ADO sync
Write-Host ""
Write-Host "📅 Existing ADO sync tasks:"
try {
    Get-ScheduledTask -TaskName "*ADO*" -ErrorAction SilentlyContinue | ForEach-Object {
        $NextRun = (Get-ScheduledTaskInfo -TaskName $_.TaskName).NextRunTime
        if ($NextRun) {
            Write-Host "   - $($_.TaskName): $NextRun"
        } else {
            Write-Host "   - $($_.TaskName): Not scheduled"
        }
    }
} catch {
    Write-Host "   No existing ADO sync tasks found"
}

Write-Host ""
Write-Host "🎯 Next Steps:"
Write-Host "   1. Continue working on other platform features"
Write-Host "   2. Check sync progress after 8 PM: $LogFile"
Write-Host "   3. Review results tomorrow morning"
Write-Host "   4. Set up daily incremental sync (much faster!)"
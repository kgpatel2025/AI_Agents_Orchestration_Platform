# Simple PowerShell script to monitor the Azure DevOps sync progress
param([switch]$Watch = $false, [int]$RefreshSeconds = 30)

$LogDir = "C:\Users\Ketan\Delivery-Automation-Platform\RequirementsQualityAnalyzer\logs"
$LogFile = "$LogDir\ado-sync-$(Get-Date -Format 'yyyy-MM-dd').log"
$DatabasePath = "C:\Users\Ketan\Delivery-Automation-Platform\RequirementsQualityAnalyzer\src\delivery-automation-frontend\data\ado-sync.db"
$TaskName = "ADO-FullSync-Tonight"

function Show-SyncStatus {
    Clear-Host
    Write-Host "Azure DevOps Sync Monitor - $(Get-Date -Format 'yyyy-MM-dd HH:mm:ss')" -ForegroundColor Green
    Write-Host "================================================================="
    
    # Check scheduled task
    Write-Host ""
    Write-Host "Scheduled Task Status:" -ForegroundColor Yellow
    try {
        $task = Get-ScheduledTask -TaskName $TaskName -ErrorAction Stop
        $taskInfo = Get-ScheduledTaskInfo -TaskName $TaskName
        Write-Host "   Name: $($task.TaskName)"
        Write-Host "   State: $($task.State)"
        Write-Host "   Next Run: $($taskInfo.NextRunTime)"
        Write-Host "   Last Run: $($taskInfo.LastRunTime)"
        Write-Host "   Last Result: $($taskInfo.LastTaskResult)"
    } catch {
        Write-Host "   Task not found or error checking status" -ForegroundColor Red
    }
    
    # Check if sync process is running
    Write-Host ""
    Write-Host "Process Status:" -ForegroundColor Yellow
    $nodeProcesses = Get-Process -Name "node" -ErrorAction SilentlyContinue
    $syncRunning = $false
    
    foreach ($proc in $nodeProcesses) {
        try {
            if ($proc.MainModule.FileName -match "node") {
                Write-Host "   Node process found: PID $($proc.Id), Started: $($proc.StartTime)" -ForegroundColor Green
                $syncRunning = $true
            }
        } catch {
            # Ignore access denied errors
        }
    }
    
    if (-not $syncRunning) {
        Write-Host "   No sync process currently running" -ForegroundColor Red
    }
    
    # Check log file
    Write-Host ""
    Write-Host "Log File Status:" -ForegroundColor Yellow
    if (Test-Path $LogFile) {
        $logInfo = Get-Item $LogFile
        Write-Host "   File: $LogFile"
        Write-Host "   Size: $([math]::Round($logInfo.Length / 1KB, 2)) KB"
        Write-Host "   Last Modified: $($logInfo.LastWriteTime)"
        
        Write-Host ""
        Write-Host "Last 8 log entries:" -ForegroundColor Cyan
        $lastLines = Get-Content $LogFile -Tail 8
        foreach ($line in $lastLines) {
            if ($line -match "ERROR") {
                Write-Host "   $line" -ForegroundColor Red
            } elseif ($line -match "SUCCESS|Completed|✅") {
                Write-Host "   $line" -ForegroundColor Green
            } else {
                Write-Host "   $line"
            }
        }
    } else {
        Write-Host "   Log file not found: $LogFile" -ForegroundColor Red
    }
    
    # Check database
    Write-Host ""
    Write-Host "Database Status:" -ForegroundColor Yellow
    if (Test-Path $DatabasePath) {
        $dbInfo = Get-Item $DatabasePath
        $currentSizeMB = [math]::Round($dbInfo.Length / 1MB, 2)
        $targetSizeMB = 355
        $progressPercent = [math]::Round(($currentSizeMB / $targetSizeMB) * 100, 1)
        
        Write-Host "   File: $DatabasePath"
        Write-Host "   Size: $currentSizeMB MB"
        Write-Host "   Target Size: $targetSizeMB MB"
        Write-Host "   Estimated Progress: $progressPercent%"
        
        # Simple progress indicator
        $bars = [math]::Round($progressPercent / 5)
        $progressBar = "#" * $bars + "-" * (20 - $bars)
        Write-Host "   Progress: [$progressBar] $progressPercent%"
        
    } else {
        Write-Host "   Database file not found: $DatabasePath" -ForegroundColor Red
    }
    
    Write-Host ""
    Write-Host "================================================================="
    
    if ($Watch) {
        Write-Host "Refreshing in $RefreshSeconds seconds... (Press Ctrl+C to stop)" -ForegroundColor Gray
    } else {
        Write-Host "Use -Watch parameter for continuous monitoring" -ForegroundColor Gray
    }
}

# Main execution
if ($Watch) {
    Write-Host "Starting continuous monitoring..."
    while ($true) {
        Show-SyncStatus
        Start-Sleep -Seconds $RefreshSeconds
    }
} else {
    Show-SyncStatus
}
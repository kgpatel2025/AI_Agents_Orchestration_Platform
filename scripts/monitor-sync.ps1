# PowerShell script to monitor the Azure DevOps sync progress
# Run this script to check the status of the sync running at 8 PM

param(
    [switch]$Watch = $false,  # Use -Watch to continuously monitor
    [int]$RefreshSeconds = 30 # Refresh interval when watching
)

$LogDir = "C:\Users\Ketan\Delivery-Automation-Platform\RequirementsQualityAnalyzer\logs"
$LogFile = "$LogDir\ado-sync-$(Get-Date -Format 'yyyy-MM-dd').log"
$DatabasePath = "C:\Users\Ketan\Delivery-Automation-Platform\RequirementsQualityAnalyzer\src\delivery-automation-frontend\data\ado-sync.db"
$TaskName = "ADO-FullSync-Tonight"

function Show-SyncStatus {
    Clear-Host
    Write-Host "🔍 Azure DevOps Sync Monitor - $(Get-Date -Format 'yyyy-MM-dd HH:mm:ss')" -ForegroundColor Green
    Write-Host "=" * 70
    
    # Check scheduled task status
    Write-Host "📅 Scheduled Task Status:" -ForegroundColor Yellow
    try {
        $task = schtasks /query /tn $TaskName /fo csv | ConvertFrom-Csv
        Write-Host "   Task Name: $($task.TaskName)"
        Write-Host "   Status: $($task.Status)"
        Write-Host "   Next Run: $($task.'Next Run Time')"
        Write-Host "   Last Run: $($task.'Last Run Time')"
        Write-Host "   Last Result: $($task.'Last Task Result')"
    } catch {
        Write-Host "   ❌ Task not found or error checking status" -ForegroundColor Red
    }
    
    Write-Host ""
    
    # Check if sync is currently running
    $nodeProcesses = Get-Process -Name "node" -ErrorAction SilentlyContinue | Where-Object { 
        $_.CommandLine -like "*production-ado-sync*" 
    }
    
    if ($nodeProcesses) {
        Write-Host "🟢 Sync is RUNNING!" -ForegroundColor Green
        Write-Host "   Process ID: $($nodeProcesses.Id)"
        Write-Host "   Started: $($nodeProcesses.StartTime)"
        Write-Host "   CPU Time: $($nodeProcesses.TotalProcessorTime)"
        Write-Host "   Memory: $([math]::Round($nodeProcesses.WorkingSet64 / 1MB, 2)) MB"
    } else {
        Write-Host "🔴 Sync is NOT running" -ForegroundColor Red
    }
    
    Write-Host ""
    
    # Check log file
    Write-Host "📝 Log File Status:" -ForegroundColor Yellow
    if (Test-Path $LogFile) {
        $logInfo = Get-Item $LogFile
        Write-Host "   File: $LogFile"
        Write-Host "   Size: $([math]::Round($logInfo.Length / 1KB, 2)) KB"
        Write-Host "   Last Modified: $($logInfo.LastWriteTime)"
        
        # Show last few lines
        Write-Host ""
        Write-Host "📄 Last 10 log entries:" -ForegroundColor Cyan
        Get-Content $LogFile -Tail 10 | ForEach-Object {
            if ($_ -match "ERROR") {
                Write-Host "   $_" -ForegroundColor Red
            } elseif ($_ -match "✅|SUCCESS|Completed") {
                Write-Host "   $_" -ForegroundColor Green
            } elseif ($_ -match "⚡|Batch|Progress") {
                Write-Host "   $_" -ForegroundColor Yellow
            } else {
                Write-Host "   $_"
            }
        }
    } else {
        Write-Host "   ❌ Log file not found: $LogFile" -ForegroundColor Red
    }
    
    Write-Host ""
    
    # Check database
    Write-Host "💾 Database Status:" -ForegroundColor Yellow
    if (Test-Path $DatabasePath) {
        $dbInfo = Get-Item $DatabasePath
        Write-Host "   File: $DatabasePath"
        Write-Host "   Size: $([math]::Round($dbInfo.Length / 1MB, 2)) MB"
        Write-Host "   Last Modified: $($dbInfo.LastWriteTime)"
        
        # Estimate progress based on database size
        $targetSizeMB = 355  # Expected ~355 MB final size
        $currentSizeMB = [math]::Round($dbInfo.Length / 1MB, 2)
        $progressPercent = [math]::Round(($currentSizeMB / $targetSizeMB) * 100, 1)
        
        Write-Host "   📊 Estimated Progress: $progressPercent% ($currentSizeMB MB / $targetSizeMB MB)"
        
        # Progress bar
        $barLength = 40
        $filledLength = [math]::Round(($progressPercent / 100) * $barLength)
        $bar = "█" * $filledLength + "░" * ($barLength - $filledLength)
        Write-Host "   [$bar] $progressPercent%"
        
    } else {
        Write-Host "   ❌ Database file not found: $DatabasePath" -ForegroundColor Red
    }
    
    Write-Host ""
    
    # Estimated completion time
    if ($nodeProcesses -and (Test-Path $DatabasePath)) {
        $dbInfo = Get-Item $DatabasePath
        $currentSizeMB = [math]::Round($dbInfo.Length / 1MB, 2)
        $targetSizeMB = 355
        $elapsedMinutes = ((Get-Date) - $nodeProcesses.StartTime).TotalMinutes
        
        if ($currentSizeMB -gt 0 -and $elapsedMinutes -gt 5) {
            $estimatedTotalMinutes = ($elapsedMinutes * $targetSizeMB) / $currentSizeMB
            $remainingMinutes = $estimatedTotalMinutes - $elapsedMinutes
            $estimatedCompletion = (Get-Date).AddMinutes($remainingMinutes)
            
            Write-Host "⏱️  Estimated Completion:" -ForegroundColor Magenta
            Write-Host "   Time Elapsed: $([math]::Round($elapsedMinutes, 1)) minutes"
            Write-Host "   Time Remaining: $([math]::Round($remainingMinutes, 1)) minutes"
            Write-Host "   Estimated Finish: $($estimatedCompletion.ToString('yyyy-MM-dd HH:mm:ss'))"
        }
    }
    
    Write-Host ""
    Write-Host "=" * 70
    
    if ($Watch) {
        Write-Host "🔄 Refreshing in $RefreshSeconds seconds... (Press Ctrl+C to stop)" -ForegroundColor Gray
    } else {
        Write-Host "💡 Use -Watch parameter for continuous monitoring" -ForegroundColor Gray
        Write-Host "💡 Example: .\monitor-sync.ps1 -Watch" -ForegroundColor Gray
    }
}

# Main execution
if ($Watch) {
    Write-Host "🔄 Starting continuous monitoring (refresh every $RefreshSeconds seconds)..."
    Write-Host "Press Ctrl+C to stop monitoring"
    Write-Host ""
    
    while ($true) {
        Show-SyncStatus
        Start-Sleep -Seconds $RefreshSeconds
    }
} else {
    Show-SyncStatus
}
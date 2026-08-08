$csvPath = "c:\Progs\AVCDesigns\Chalenor Finanace\SMSWizardCloud\Chalenore Cloud Project\TimeCard_Task_Detail_Report_1016598075.csv"
$lines = Get-Content $csvPath

$inResults = $false
$nameIdx = -1
$devIdIdx = -1
$taskIdIdx = -1
$startIdx = -1
$taskTimeIdx = -1

$records = @()

foreach ($line in $lines) {
    if ([string]::IsNullOrWhiteSpace($line)) { continue }
    
    if (-not $inResults) {
        if ($line.Contains("Results") -or $line.Contains("Device ID")) {
            $inResults = $true
            if ($line.Contains("Device ID")) {
                $headers = $line -split ',' | ForEach-Object { $_.Trim('"').Trim().ToLower() }
                $nameIdx = $headers.IndexOf("name")
                $devIdIdx = $headers.IndexOf("device id")
                $taskIdIdx = $headers.IndexOf("task id")
                $startIdx = $headers.IndexOf("start")
                $taskTimeIdx = $headers.IndexOf("task time")
            }
        }
        continue
    }

    if ($devIdIdx -eq -1 -and $line.Contains("Device ID")) {
        $headers = $line -split ',' | ForEach-Object { $_.Trim('"').Trim().ToLower() }
        $nameIdx = $headers.IndexOf("name")
        $devIdIdx = $headers.IndexOf("device id")
        $taskIdIdx = $headers.IndexOf("task id")
        $startIdx = $headers.IndexOf("start")
        $taskTimeIdx = $headers.IndexOf("task time")
        continue
    }

    if ($devIdIdx -eq -1) { continue }

    # Parse line keeping quoted strings together
    $cols = [System.Text.RegularExpressions.Regex]::Split($line, ',(?=(?:[^\"]*\"[^\"]*\")*[^\"]*$)') | ForEach-Object { $_.Trim('"').Trim() }
    
    if ($cols.Count -gt $devIdIdx) {
        $csvName = if ($nameIdx -ge 0 -and $nameIdx -lt $cols.Count) { $cols[$nameIdx] } else { "" }
        $devId = if ($devIdIdx -ge 0 -and $devIdIdx -lt $cols.Count) { $cols[$devIdIdx] } else { "" }
        $taskId = if ($taskIdIdx -ge 0 -and $taskIdIdx -lt $cols.Count) { $cols[$taskIdIdx] } else { "" }
        $start = if ($startIdx -ge 0 -and $startIdx -lt $cols.Count) { $cols[$startIdx] } else { "" }
        $taskTime = if ($taskTimeIdx -ge 0 -and $taskTimeIdx -lt $cols.Count) { $cols[$taskTimeIdx] } else { "" }

        if (-not $devId -and -not $csvName) { continue }

        $isTravel = ($taskId -eq "Travel Time")
        $mins = 0
        if ($taskTime -match '(\d+):(\d+)') {
            $mins = [int]$matches[1] * 60 + [int]$matches[2]
        }

        $records += [PSCustomObject]@{
            Name = $csvName
            DeviceID = $devId
            TaskID = $taskId
            Start = $start
            TaskTime = $taskTime
            Minutes = $mins
            IsTravel = $isTravel
        }
    }
}

Write-Host "Total extracted records: $($records.Count)"
$records | Group-Object DeviceID, Name | ForEach-Object {
    $devId = $_.Group[0].DeviceID
    $name = $_.Group[0].Name
    $nonTravel = $_.Group | Where-Object { -not $_.IsTravel }
    $travel = $_.Group | Where-Object { $_.IsTravel }
    $totalMins = ($_.Group | Measure-Object -Property Minutes -Sum).Sum
    Write-Host "Rep: '$name' (DeviceID: '$devId') -> Total Calls/Visits: $($nonTravel.Count), Travel Segments: $($travel.Count), Total Task Mins: $totalMins"
}

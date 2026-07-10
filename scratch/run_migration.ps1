$connString = "Data Source=41.76.214.177;Initial Catalog=SMSWizard;Persist Security Info=True;User ID=SMSWizardREST;Password=cmtmCC#0321;Encrypt=false"
$sqlFile = "C:\Progs\AVCDesigns\Chalenor Finanace\SMSWizardCloud\Chalenore Cloud Project\InsertOutstandingDealsReport.sql"
$content = Get-Content $sqlFile -Raw
$batches = $content -split "(?m)^\s*GO\s*$"
$connection = New-Object System.Data.SqlClient.SqlConnection($connString)
$connection.Open()
foreach ($batch in $batches) {
    if (-not [string]::IsNullOrWhiteSpace($batch)) {
        $command = $connection.CreateCommand()
        $command.CommandText = $batch
        $command.ExecuteNonQuery() | Out-Null
    }
}
$connection.Close()
Write-Host "Database migration executed successfully!"

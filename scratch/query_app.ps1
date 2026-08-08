$connString = "Data Source=41.76.214.177;Initial Catalog=SMSWizard;User ID=SMSWizardREST;Password=cmtmCC#0321;Encrypt=False"
$connection = New-Object System.Data.SqlClient.SqlConnection
$connection.ConnectionString = $connString
$connection.Open()

Write-Host "--- Dealer 5090 details ---"
$query = "SELECT DealerCode, DealerName, Dlr_Type_HFO FROM Dealers WHERE DealerCode = '5090'"
$command = New-Object System.Data.SqlClient.SqlCommand($query, $connection)
$reader = $command.ExecuteReader()
while ($reader.Read()) {
    for ($i = 0; $i -lt $reader.FieldCount; $i++) {
        Write-Host ($reader.GetName($i) + ": " + $reader.GetValue($i))
    }
}
$reader.Close()

$connection.Close()

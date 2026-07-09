# ==========================================
# Verification Script for Duplicate Checks
# ==========================================

$connString = "Data Source=41.76.214.177;Initial Catalog=SMSWizard;Persist Security Info=True;User ID=SMSWizardREST;Password=cmtmCC#0321;Encrypt=false"

function Execute-SQL($query) {
    $connection = New-Object System.Data.SqlClient.SqlConnection($connString)
    try {
        $connection.Open()
        $command = New-Object System.Data.SqlClient.SqlCommand($query, $connection)
        $command.ExecuteNonQuery() | Out-Null
    }
    catch {
        Write-Error "SQL Error: $_"
    }
    finally {
        $connection.Close()
    }
}

function Get-RowCount($table, $cellColumn, $cellValue) {
    $connection = New-Object System.Data.SqlClient.SqlConnection($connString)
    try {
        $connection.Open()
        $query = "SELECT COUNT(*) FROM $table WHERE $cellColumn = '$cellValue'"
        $command = New-Object System.Data.SqlClient.SqlCommand($query, $connection)
        return [int]$command.ExecuteScalar()
    }
    catch {
        Write-Error "SQL Error: $_"
        return -1
    }
    finally {
        $connection.Close()
    }
}

function Assert-RowCount($expected, $actual, $testName) {
    if ($actual -eq $expected) {
        Write-Host "[PASS] $testName (Row count: $actual)" -ForegroundColor Green
        return $true
    } else {
        Write-Host "[FAIL] $testName (Expected: $expected, Got: $actual)" -ForegroundColor Red
        return $false
    }
}

$allPassed = $true

# ------------------------------------------
# Test RemoteSend Table
# ------------------------------------------
Write-Host "`n--- Testing RemoteSend Table (with Dynamic URLs) ---"
Execute-SQL "DELETE FROM RemoteSend WHERE Cell = '27000000001'"

# Test 1: First insert (Should succeed)
Execute-SQL "INSERT INTO RemoteSend (Cell, Msg) VALUES ('27000000001', 'CHALLENOR: Ngwako, loan approved! R20000 over 3m. Instalment R7468.00. Payment soon. Agreement: https://cf.co.za/b1db1a')"
$count1 = Get-RowCount "RemoteSend" "Cell" "27000000001"
$allPassed = (Assert-RowCount 1 $count1 "Insert first message with URL A") -and $allPassed

# Test 2: Duplicate insert with different URL suffix (Should be blocked)
Execute-SQL "INSERT INTO RemoteSend (Cell, Msg) VALUES ('27000000001', 'CHALLENOR: Ngwako, loan approved! R20000 over 3m. Instalment R7468.00. Payment soon. Agreement: https://cf.co.za/f274aa')"
$count2 = Get-RowCount "RemoteSend" "Cell" "27000000001"
$allPassed = (Assert-RowCount 1 $count2 "Duplicate insert with URL B blocked") -and $allPassed

# Test 3: Different message content (Should succeed)
Execute-SQL "INSERT INTO RemoteSend (Cell, Msg) VALUES ('27000000001', 'CHALLENOR: Ngwako, loan approved! R30000 over 3m. Instalment R10000.00. Payment soon. Agreement: https://cf.co.za/f274aa')"
$count3 = Get-RowCount "RemoteSend" "Cell" "27000000001"
$allPassed = (Assert-RowCount 2 $count3 "Different message content allowed") -and $allPassed

# Test 4: Simulation of 10 min passing (Should succeed)
Execute-SQL "UPDATE RemoteSend SET DateCreated = DATEADD(minute, -15, GETDATE()) WHERE Cell = '27000000001' AND Msg LIKE '%R20000%'"
Execute-SQL "INSERT INTO RemoteSend (Cell, Msg) VALUES ('27000000001', 'CHALLENOR: Ngwako, loan approved! R20000 over 3m. Instalment R7468.00. Payment soon. Agreement: https://cf.co.za/b1db1a')"
$count4 = Get-RowCount "RemoteSend" "Cell" "27000000001"
$allPassed = (Assert-RowCount 3 $count4 "Duplicate allowed after 10 minutes") -and $allPassed

# Clean up
Execute-SQL "DELETE FROM RemoteSend WHERE Cell = '27000000001'"


# ------------------------------------------
# Test RemoteSend_Meta Table
# ------------------------------------------
Write-Host "`n--- Testing RemoteSend_Meta Table (with Dynamic URLs) ---"
Execute-SQL "DELETE FROM RemoteSend_Meta WHERE Cell = '27000000001'"

# Test 1: First insert (Should succeed)
Execute-SQL "INSERT INTO RemoteSend_Meta (Cell, Msg) VALUES ('27000000001', 'CHALLENOR: Ngwako, loan approved! R20000 over 3m. Instalment R7468.00. Payment soon. Agreement: https://cf.co.za/b1db1a')"
$count1 = Get-RowCount "RemoteSend_Meta" "Cell" "27000000001"
$allPassed = (Assert-RowCount 1 $count1 "Insert first message with URL A") -and $allPassed

# Test 2: Duplicate insert with different URL suffix (Should be blocked)
Execute-SQL "INSERT INTO RemoteSend_Meta (Cell, Msg) VALUES ('27000000001', 'CHALLENOR: Ngwako, loan approved! R20000 over 3m. Instalment R7468.00. Payment soon. Agreement: https://cf.co.za/f274aa')"
$count2 = Get-RowCount "RemoteSend_Meta" "Cell" "27000000001"
$allPassed = (Assert-RowCount 1 $count2 "Duplicate insert with URL B blocked") -and $allPassed

# Test 3: Different message content (Should succeed)
Execute-SQL "INSERT INTO RemoteSend_Meta (Cell, Msg) VALUES ('27000000001', 'CHALLENOR: Ngwako, loan approved! R30000 over 3m. Instalment R10000.00. Payment soon. Agreement: https://cf.co.za/f274aa')"
$count3 = Get-RowCount "RemoteSend_Meta" "Cell" "27000000001"
$allPassed = (Assert-RowCount 2 $count3 "Different message content allowed") -and $allPassed

# Test 4: Simulation of 10 min passing (Should succeed)
Execute-SQL "UPDATE RemoteSend_Meta SET DateCreated = DATEADD(minute, -15, GETDATE()) WHERE Cell = '27000000001' AND Msg LIKE '%R20000%'"
Execute-SQL "INSERT INTO RemoteSend_Meta (Cell, Msg) VALUES ('27000000001', 'CHALLENOR: Ngwako, loan approved! R20000 over 3m. Instalment R7468.00. Payment soon. Agreement: https://cf.co.za/b1db1a')"
$count4 = Get-RowCount "RemoteSend_Meta" "Cell" "27000000001"
$allPassed = (Assert-RowCount 3 $count4 "Duplicate allowed after 10 minutes") -and $allPassed

# Clean up
Execute-SQL "DELETE FROM RemoteSend_Meta WHERE Cell = '27000000001'"


# ------------------------------------------
# Test RemoteSendTemplate Table
# ------------------------------------------
Write-Host "`n--- Testing RemoteSendTemplate Table ---"
Execute-SQL "DELETE FROM RemoteSendTemplate WHERE ToNumber = '27000000001'"

# Test 1: First insert with NULL Send (Should succeed)
Execute-SQL "INSERT INTO RemoteSendTemplate (ToNumber, Template) VALUES ('27000000001', 'template_a')"
$count1 = Get-RowCount "RemoteSendTemplate" "ToNumber" "27000000001"
$allPassed = (Assert-RowCount 1 $count1 "Insert first template (Send is NULL)") -and $allPassed

# Test 2: Duplicate insert with NULL Send (Should be blocked)
Execute-SQL "INSERT INTO RemoteSendTemplate (ToNumber, Template) VALUES ('27000000001', 'template_a')"
$count2 = Get-RowCount "RemoteSendTemplate" "ToNumber" "27000000001"
$allPassed = (Assert-RowCount 1 $count2 "Duplicate template blocked (Send is NULL)") -and $allPassed

# Test 3: Different template (Should succeed)
Execute-SQL "INSERT INTO RemoteSendTemplate (ToNumber, Template) VALUES ('27000000001', 'template_b')"
$count3 = Get-RowCount "RemoteSendTemplate" "ToNumber" "27000000001"
$allPassed = (Assert-RowCount 2 $count3 "Different template allowed") -and $allPassed

# Test 4: Simulate sending the message (Set Send to GETDATE())
Execute-SQL "UPDATE RemoteSendTemplate SET Send = GETDATE() WHERE ToNumber = '27000000001' AND Template = 'template_a'"

# Test 5: Duplicate insert within 10 min of Send (Should be blocked)
Execute-SQL "INSERT INTO RemoteSendTemplate (ToNumber, Template) VALUES ('27000000001', 'template_a')"
$count5 = Get-RowCount "RemoteSendTemplate" "ToNumber" "27000000001"
$allPassed = (Assert-RowCount 2 $count5 "Duplicate template blocked after sending within 10 minutes") -and $allPassed

# Test 6: Simulation of 10 min passing of Send (Should succeed)
Execute-SQL "UPDATE RemoteSendTemplate SET Send = DATEADD(minute, -15, GETDATE()) WHERE ToNumber = '27000000001' AND Template = 'template_a'"
Execute-SQL "INSERT INTO RemoteSendTemplate (ToNumber, Template) VALUES ('27000000001', 'template_a')"
$count6 = Get-RowCount "RemoteSendTemplate" "ToNumber" "27000000001"
$allPassed = (Assert-RowCount 3 $count6 "Duplicate template allowed after 10 minutes") -and $allPassed

# Clean up
Execute-SQL "DELETE FROM RemoteSendTemplate WHERE ToNumber = '27000000001'"

Write-Host "`n------------------------------------------"
if ($allPassed) {
    Write-Host "Verification successfully completed! All tests passed." -ForegroundColor Green
} else {
    Write-Warning "Verification failed! Some tests did not return expected results."
}

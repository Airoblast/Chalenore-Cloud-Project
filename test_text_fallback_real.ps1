$pdfPath = "C:\Hosting\ChallenorFinance\ChallenoreSMSWizard\wwwroot\Documents\Applications\707447\79f387ff-1e5d-4577-86d1-3a6cc1b3314f_mohane.pdf"
$dllPath = "c:\Progs\AVCDesigns\Chalenor Finanace\SMSWizardCloud\Chalenore Cloud Project\HeroHubRest\bin\Debug\net9.0\Syncfusion.Pdf.NET.dll"

# Load Syncfusion PDF dll
[System.Reflection.Assembly]::LoadFrom($dllPath) | Out-Null

Write-Host "Opening PDF to extract page 1 text..."
$fileStream = New-Object System.IO.FileStream($pdfPath, [System.IO.FileMode]::Open, [System.IO.FileAccess]::Read)
$loadedDoc = New-Object Syncfusion.Pdf.Parsing.PdfLoadedDocument($fileStream)
Write-Host "Total Pages: $($loadedDoc.Pages.Count)"

$page1 = $loadedDoc.Pages[0]
$page1Text = $page1.ExtractText()
$loadedDoc.Close()
$fileStream.Close()

Write-Host "Page 1 Text Length: $($page1Text.Length)"
Write-Host "Sample text from Page 1 (first 200 chars):"
Write-Host ($page1Text.Substring(0, [Math]::Min(200, $page1Text.Length)))
Write-Host "--------------------------------------------------------"

# Fetch prompt from DB
$connString = "Data Source=41.76.214.177;Initial Catalog=SMSWizard;Persist Security Info=True;User ID=SMSWizardREST;Password=cmtmCC#0321;Connection Timeout=15;Encrypt=false"
$connection = New-Object System.Data.SqlClient.SqlConnection
$connection.ConnectionString = $connString
$connection.Open()

$query = "SELECT PromptInstruction, JsonSchemaDefinition FROM GeminiPrompts WHERE PromptKey = 'BankStatementTransactions'"
$command = $connection.CreateCommand()
$command.CommandText = $query

$adapter = New-Object System.Data.SqlClient.SqlDataAdapter($command)
$dataset = New-Object System.Data.DataSet
$adapter.Fill($dataset)
$connection.Close()

$promptInstruction = $dataset.Tables[0].Rows[0]["PromptInstruction"].ToString()
$jsonSchema = $dataset.Tables[0].Rows[0]["JsonSchemaDefinition"].ToString()

# Format prompt
$promptInstruction = $promptInstruction.Replace("{{Today}}", "2026-06-05")
$fullPrompt = $promptInstruction + "`n`r `n`r" + $jsonSchema + "`n`n[DOCUMENT TEXT START]`n" + $page1Text + "`n[DOCUMENT TEXT END]"

$uri = "http://localhost:11434/api/generate"

# Run Test 1: WITHOUT format="json"
$body1 = @{
    model = "gemma4:e4b"
    prompt = $fullPrompt
    stream = $false
    options = @{
        temperature = 0.0
        num_ctx = 8192
    }
} | ConvertTo-Json -Depth 10

Write-Host "`n--- Test 1: WITHOUT format='json' (Free Generation) ---"
$stopwatch = [System.Diagnostics.Stopwatch]::StartNew()
try {
    $resp1 = Invoke-RestMethod -Uri $uri -Method Post -Body $body1 -ContentType "application/json" -TimeoutSec 300
    $stopwatch.Stop()
    Write-Host "Time taken: $($stopwatch.Elapsed.TotalSeconds) seconds"
    Write-Host "Raw response output:"
    Write-Host $resp1.response
    $resp1.response | Out-File -FilePath "c:\Progs\AVCDesigns\Chalenor Finanace\SMSWizardCloud\Chalenore Cloud Project\raw_response_no_json.txt"
} catch {
    $stopwatch.Stop()
    Write-Error $_.Exception.Message
}

# Run Test 2: WITH format="json"
$body2 = @{
    model = "gemma4:e4b"
    prompt = $fullPrompt
    stream = $false
    format = "json"
    options = @{
        temperature = 0.0
        num_ctx = 8192
    }
} | ConvertTo-Json -Depth 10

Write-Host "`n--- Test 2: WITH format='json' (Constrained Generation) ---"
$stopwatch = [System.Diagnostics.Stopwatch]::StartNew()
try {
    $resp2 = Invoke-RestMethod -Uri $uri -Method Post -Body $body2 -ContentType "application/json" -TimeoutSec 300
    $stopwatch.Stop()
    Write-Host "Time taken: $($stopwatch.Elapsed.TotalSeconds) seconds"
    Write-Host "Raw response output:"
    Write-Host $resp2.response
    $resp2.response | Out-File -FilePath "c:\Progs\AVCDesigns\Chalenor Finanace\SMSWizardCloud\Chalenore Cloud Project\raw_response_with_json.txt"
} catch {
    $stopwatch.Stop()
    Write-Error $_.Exception.Message
}

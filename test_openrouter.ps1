# test_openrouter.ps1
# This script loads configuration from appsettings.json and tests OpenRouter extraction.

$appSettingsPath = Join-Path $PSScriptRoot "HeroHubRest\appsettings.json"
if (-not (Test-Path $appSettingsPath)) {
    Write-Error "Could not find appsettings.json at $appSettingsPath"
    exit
}

Write-Host "Loading configuration from appsettings.json..."
$config = Get-Content -Raw -Path $appSettingsPath | ConvertFrom-Json

$apiKey = $config.OpenRouter.ApiKey
$endpoint = $config.OpenRouter.Endpoint
$defaultModel = $config.OpenRouter.ModelName

if ($apiKey -eq "YOUR_OPENROUTER_API_KEY" -or [string]::IsNullOrWhiteSpace($apiKey)) {
    Write-Warning "OpenRouter ApiKey is not configured in appsettings.json. Please add your key first."
    Write-Host "Attempting test using environment variable OPENROUTER_API_KEY as fallback..."
    $apiKey = [System.Environment]::GetEnvironmentVariable("OPENROUTER_API_KEY")
    if ([string]::IsNullOrWhiteSpace($apiKey)) {
        Write-Error "No API Key found. Set OpenRouter:ApiKey in appsettings.json or the OPENROUTER_API_KEY env var."
        exit
    }
}

Write-Host "Configuration Loaded:"
Write-Host "  Endpoint: $endpoint"
Write-Host "  Model:    $defaultModel"
Write-Host "  API Key:  [PRESENT]"

# Test 1: Direct OpenRouter Chat Completion API Test
Write-Host "`n--- Test 1: Direct API Call to OpenRouter ---"
$testModels = @($defaultModel, "meta-llama/llama-3-8b-instruct:free")

foreach ($model in $testModels) {
    Write-Host "Testing model: $model..."
    $body = @{
        model = $model
        messages = @(
            @{
                role = "user"
                content = @(
                    @{
                        type = "text"
                        text = "Reply ONLY with the text 'OPENROUTER_OK' if you can read this."
                    }
                )
            }
        )
        temperature = 0.0
    } | ConvertTo-Json -Depth 10

    $headers = @{
        "Authorization" = "Bearer $apiKey"
        "HTTP-Referer" = "https://herohub.challenorfinance.co.za"
        "X-Title" = "HeroHub-Test"
    }

    try {
        $stopwatch = [System.Diagnostics.Stopwatch]::StartNew()
        $resp = Invoke-RestMethod -Uri "$endpoint/chat/completions" -Method Post -Body $body -ContentType "application/json" -Headers $headers -TimeoutSec 30
        $stopwatch.Stop()
        
        $reply = $resp.choices[0].message.content.Trim()
        Write-Host "Response received in $($stopwatch.Elapsed.TotalSeconds)s: $reply"
        if ($reply -match "OPENROUTER_OK") {
            Write-Host "SUCCESS: $model is working correctly!" -ForegroundColor Green
        } else {
            Write-Host "WARNING: Unexpected response content." -ForegroundColor Yellow
        }
    } catch {
        Write-Host "ERROR calling OpenRouter: $($_.Exception.Message)" -ForegroundColor Red
        if ($_.Exception.InnerException) {
            Write-Host "Detail: $($_.Exception.InnerException.Message)" -ForegroundColor Red
        }
    }
}

# Test 2: Local Web Server Endpoint Test
Write-Host "`n--- Test 2: Testing Local REST API (extract-url-update-date) ---"
$localHost = "http://localhost:5003"
$urlToTest = "https://www.google.com"

Write-Host "Testing endpoint: $localHost/OpenRouter/extract-url-update-date..."
try {
    $stopwatch = [System.Diagnostics.Stopwatch]::StartNew()
    $localResp = Invoke-RestMethod -Uri "$localHost/OpenRouter/extract-url-update-date?url=$urlToTest" -Method Post -TimeoutSec 60
    $stopwatch.Stop()
    Write-Host "Response received in $($stopwatch.Elapsed.TotalSeconds)s:"
    $localResp | ConvertTo-Json -Depth 5
} catch {
    Write-Host "Note: If the web server is not currently running locally, this test is expected to fail." -ForegroundColor Gray
    Write-Host "REST Endpoint Call failed: $($_.Exception.Message)" -ForegroundColor Yellow
}

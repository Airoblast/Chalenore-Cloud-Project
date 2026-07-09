$uri = "http://localhost:11434/api/generate"

# Test 1: Without format="json"
$body1 = @{
    model = "gemma4:e4b"
    prompt = "Tell me your name and write a JSON object with your name. Do not explain."
    stream = $false
} | ConvertTo-Json

Write-Host "--- Test 1: Without format='json' ---"
try {
    $resp1 = Invoke-RestMethod -Uri $uri -Method Post -Body $body1 -ContentType "application/json" -TimeoutSec 120
    Write-Host "Response:"
    $resp1.response
} catch {
    Write-Error $_.Exception.Message
}

# Test 2: With format="json"
$body2 = @{
    model = "gemma4:e4b"
    prompt = "Write a JSON object with your name. Do not explain."
    stream = $false
    format = "json"
} | ConvertTo-Json

Write-Host "`n--- Test 2: With format='json' ---"
try {
    $resp2 = Invoke-RestMethod -Uri $uri -Method Post -Body $body2 -ContentType "application/json" -TimeoutSec 120
    Write-Host "Response:"
    $resp2.response
} catch {
    Write-Error $_.Exception.Message
}

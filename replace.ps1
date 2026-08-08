$files = @(
    "c:\Progs\AVCDesigns\Chalenor Finanace\SMSWizardCloud\Chalenore Cloud Project\SMSWizardREST\Services\ReportService.cs",
    "c:\Progs\AVCDesigns\Chalenor Finanace\SMSWizardCloud\Chalenore Cloud Project\HeroHubRest\Services\ReportService.cs"
)

foreach ($file in $files) {
    $content = Get-Content -Path $file -Raw -Encoding UTF8
    $content = $content -replace '"R#,##0.00"', '"#,##0"'
    $content = $content -replace '"R #,##0.00"', '"#,##0"'
    $content = $content -replace '"#,##0.00"', '"#,##0"'
    $content = $content -replace '"0.0%"', '"0%"'
    Set-Content -Path $file -Value $content -Encoding UTF8
}
Write-Output "Replacement complete"

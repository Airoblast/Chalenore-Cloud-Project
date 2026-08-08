import os

files = [
    r'c:\Progs\AVCDesigns\Chalenor Finanace\SMSWizardCloud\Chalenore Cloud Project\SMSWizardREST\Services\ReportService.cs',
    r'c:\Progs\AVCDesigns\Chalenor Finanace\SMSWizardCloud\Chalenore Cloud Project\HeroHubRest\Services\ReportService.cs'
]

for file in files:
    with open(file, 'r', encoding='utf-8') as f:
        content = f.read()

    # Replace formatting strings
    content = content.replace('"R#,##0.00"', '"#,##0"')
    content = content.replace('"R #,##0.00"', '"#,##0"')
    content = content.replace('"#,##0.00"', '"#,##0"')
    content = content.replace('"0.0%"', '"0%"')

    with open(file, 'w', encoding='utf-8') as f:
        f.write(content)

print("Replacement complete")

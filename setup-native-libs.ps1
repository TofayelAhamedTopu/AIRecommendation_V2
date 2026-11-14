# setup-native-libs.ps1
# Windows setup script for Daenet.DocumentParser native OCR libraries (Tesseract + Leptonica)
# - Copies native DLLs into: <SolutionRoot>\ImportMode\bin\x64\Debug\net10.0
# - Creates aliases expected by Daenet:
#     leptonica-1.82.0.dll
#     tesseract50.dll
# - Prints diagnostics

param(
    # Where Tesseract is installed on Windows
    [string]$TesseractPath = "C:\Program Files\Tesseract-OCR",

    # EXE project output relative to SOLUTION ROOT (script folder)
    [string]$OutputDir = "ImportMode\bin\x64\Debug\net10.0",

    # Aliases expected by Daenet
    [string]$ExpectedLeptonicaName = "leptonica-1.82.0.dll",
    [string]$ExpectedTesseractName = "tesseract50.dll",

    [switch]$VerboseOutput
)

Write-Host "=== Setting up native libraries for Daenet.DocumentParser ===" -ForegroundColor Cyan
Write-Host "Platform: Windows" -ForegroundColor Green
Write-Host ""

# ------------------------------------------------------------
# 0) Resolve OutputDir to an ABSOLUTE path based on script location
# ------------------------------------------------------------
$OutputDir = Join-Path $PSScriptRoot $OutputDir
Write-Host "Resolved OutputDir: $OutputDir" -ForegroundColor Yellow
Write-Host ""

# ------------------------------------------------------------
# 1) Validate Tesseract install path
# ------------------------------------------------------------
if (-not (Test-Path $TesseractPath)) {
    Write-Host "Tesseract not found at: $TesseractPath" -ForegroundColor Yellow

    $commonPaths = @(
        "C:\Program Files\Tesseract-OCR",
        "C:\Program Files (x86)\Tesseract-OCR",
        "$env:LOCALAPPDATA\Programs\Tesseract-OCR"
    )

    $found = $false
    foreach ($p in $commonPaths) {
        if (Test-Path $p) {
            $TesseractPath = $p
            $found = $true
            Write-Host "Found Tesseract at: $TesseractPath" -ForegroundColor Green
            break
        }
    }

    if (-not $found) {
        Write-Host "ERROR: Tesseract not found." -ForegroundColor Red
        Write-Host "Install: https://github.com/UB-Mannheim/tesseract/wiki" -ForegroundColor Yellow
        exit 1
    }
}

Write-Host "TesseractPath: $TesseractPath" -ForegroundColor Yellow

# ------------------------------------------------------------
# 2) Validate DLL presence
# ------------------------------------------------------------
$dlls = Get-ChildItem -Path $TesseractPath -Filter "*.dll" -ErrorAction SilentlyContinue
if (-not $dlls -or $dlls.Count -eq 0) {
    Write-Host "ERROR: No DLL files found in $TesseractPath" -ForegroundColor Red
    exit 1
}

# ------------------------------------------------------------
# 3) Create output directory
# ------------------------------------------------------------
Write-Host ""
Write-Host "Creating output directory..." -ForegroundColor Cyan
New-Item -ItemType Directory -Force -Path $OutputDir | Out-Null

# ------------------------------------------------------------
# 4) Copy ALL Tesseract DLLs
# ------------------------------------------------------------
Write-Host "Copying native DLLs..." -ForegroundColor Cyan
Copy-Item -Path (Join-Path $TesseractPath "*.dll") -Destination $OutputDir -Force

# ------------------------------------------------------------
# 5) Create Leptonica alias (Daenet expects: leptonica-1.82.0.dll)
# ------------------------------------------------------------
Write-Host "Searching for Leptonica DLL..." -ForegroundColor Cyan

$leptSource = Get-ChildItem -Path $TesseractPath -Filter "*.dll" |
    Where-Object { $_.Name -match "lept|leptonica" } |
    Select-Object -First 1

if (-not $leptSource) {
    Write-Host "ERROR: Could not find any Leptonica-related DLL in $TesseractPath" -ForegroundColor Red
    Write-Host "Available DLLs:" -ForegroundColor Yellow
    Get-ChildItem -Path $TesseractPath -Filter "*.dll" | ForEach-Object {
        Write-Host ("  - " + $_.Name)
    }
    exit 1
}

$leptAliasPath = Join-Path $OutputDir $ExpectedLeptonicaName
Copy-Item $leptSource.FullName $leptAliasPath -Force
Write-Host "Aliased $($leptSource.Name) -> $ExpectedLeptonicaName" -ForegroundColor Green

# ------------------------------------------------------------
# 6) Create Tesseract alias (Daenet expects: tesseract50.dll)
# ------------------------------------------------------------
Write-Host "Searching for Tesseract DLL..." -ForegroundColor Cyan

$tessSource = Get-ChildItem -Path $TesseractPath -Filter "*.dll" |
    Where-Object { $_.Name -match "tesseract" } |
    Select-Object -First 1

if (-not $tessSource) {
    Write-Host "ERROR: Could not find any Tesseract DLL in $TesseractPath" -ForegroundColor Red
    Write-Host "Available DLLs:" -ForegroundColor Yellow
    Get-ChildItem -Path $TesseractPath -Filter "*.dll" | ForEach-Object {
        Write-Host ("  - " + $_.Name)
    }
    exit 1
}

$tessAliasPath = Join-Path $OutputDir $ExpectedTesseractName
Copy-Item $tessSource.FullName $tessAliasPath -Force
Write-Host "Aliased $($tessSource.Name) -> $ExpectedTesseractName" -ForegroundColor Green

# ------------------------------------------------------------
# 7) Output listing
# ------------------------------------------------------------
Write-Host ""
Write-Host "Files now in output folder:" -ForegroundColor Cyan
Get-ChildItem $OutputDir | Sort-Object Name | ForEach-Object {
    Write-Host ("  - " + $_.Name)
}

if ($VerboseOutput) {
    Write-Host ""
    Write-Host "Verbose: Full path listing" -ForegroundColor DarkCyan
    Get-ChildItem $OutputDir | Sort-Object Name | ForEach-Object {
        Write-Host ("  " + $_.FullName)
    }
}

# ------------------------------------------------------------
# 8) Final instructions
# ------------------------------------------------------------
Write-Host ""
Write-Host "=== Setup Complete ===" -ForegroundColor Cyan
Write-Host "NEXT:" -ForegroundColor Yellow
Write-Host "1) Close Visual Studio completely" -ForegroundColor Yellow
Write-Host "2) Clean + Rebuild" -ForegroundColor Yellow
Write-Host "3) Run again" -ForegroundColor Yellow
Write-Host ""
Write-Host "If you still get a missing DLL error, paste the DLL name here." -ForegroundColor White
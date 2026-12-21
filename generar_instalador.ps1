# Script para compilar ZyncPOS en modo Release y preparar el paquete de instalacion
$ErrorActionPreference = "Stop"

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "  ZyncPOS - Generador Release & Setup" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan

# 1. Compilar en modo Release
Write-Host "`n[1/3] Compilando ZyncPOS en modo Release..." -ForegroundColor Yellow
dotnet build SistemaPOS.csproj -c Release --nologo -v minimal
if ($LASTEXITCODE -ne 0) {
    throw "Error al compilar en modo Release."
}

# 2. Preparar carpeta limpia dist\ZyncPOS_Release (sin bases de datos ni PDBs)
Write-Host "`n[2/3] Preparando paquete limpio en dist\ZyncPOS_Release..." -ForegroundColor Yellow
$distDir = Join-Path $PSScriptRoot "dist\ZyncPOS_Release"
if (Test-Path $distDir) {
    Remove-Item $distDir -Recurse -Force
}
New-Item -ItemType Directory -Path $distDir -Force | Out-Null

$releaseBin = Join-Path $PSScriptRoot "bin\Release"
Copy-Item -Path "$releaseBin\*" -Destination $distDir -Recurse -Force -Exclude "*.db","*.db-wal","*.db-shm","*.pdb","*.xml"

Write-Host "Paquete listo en: $distDir" -ForegroundColor Green

# 3. Compilar instalador con Inno Setup 6 si esta instalado
Write-Host "`n[3/3] Buscando Inno Setup 6 (ISCC.exe)..." -ForegroundColor Yellow
$isccPaths = @(
    "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe",
    "$env:ProgramFiles\Inno Setup 6\ISCC.exe"
)
$iscc = $isccPaths | Where-Object { Test-Path $_ } | Select-Object -First 1

if ($iscc) {
    Write-Host "Compilando instalador ZyncPOS_Setup.exe..." -ForegroundColor Cyan
    & $iscc (Join-Path $PSScriptRoot "installer\ZyncPOS_Setup.iss")
    if ($LASTEXITCODE -eq 0) {
        Write-Host "`nInstalador creado: dist\ZyncPOS_Setup.exe" -ForegroundColor Green
    }
} else {
    Write-Host "Inno Setup 6 no esta instalado en este equipo." -ForegroundColor DarkYellow
    Write-Host "El paquete Release limpio ya quedo en: dist\ZyncPOS_Release" -ForegroundColor Cyan
    Write-Host "Para generar dist\ZyncPOS_Setup.exe, instala Inno Setup 6 y ejecuta este script nuevamente." -ForegroundColor Gray
}

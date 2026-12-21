# Script de Compilacion Release - ZyncPOS
# Modo Release optimizado para distribucion
$ErrorActionPreference = "Stop"

Write-Host ""
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "  ZyncPOS - Compilacion Release" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""

# Paso 1: Limpiar y preparar proyecto
Write-Host "[1/4] Preparando proyecto..." -ForegroundColor Yellow
if (Get-Command msbuild -ErrorAction SilentlyContinue) {
    msbuild SistemaPOS.csproj /t:Clean /p:Configuration=Release /nologo /v:quiet 2>$null
}

# Paso 2: Copiar librerias requeridas y sincronizar Web/Resources
Write-Host "[2/4] Verificando dependencias, librerias y Web..." -ForegroundColor Yellow
if (-not (Test-Path "bin\Release")) {
    New-Item -ItemType Directory -Path "bin\Release" -Force | Out-Null
}
if (Test-Path "lib\*.dll") {
    Copy-Item "lib\*.dll" "bin\Release\" -Force -ErrorAction SilentlyContinue
}
if (Test-Path "Web") {
    if (Test-Path "bin\Release\Web") { Remove-Item "bin\Release\Web" -Recurse -Force }
    if (Test-Path "bin\Debug\Web") { Remove-Item "bin\Debug\Web" -Recurse -Force }
    Copy-Item "Web" "bin\Release\Web" -Force -Recurse
    Copy-Item "Web" "bin\Debug\Web" -Force -Recurse
}
if (Test-Path "Resources") {
    if (-not (Test-Path "bin\Release\Resources")) { New-Item -ItemType Directory -Path "bin\Release\Resources" -Force | Out-Null }
    Copy-Item "Resources\*" "bin\Release\Resources\" -Force -Recurse
}
Write-Host "      Librerias, Web y Resources listos" -ForegroundColor Green

# Paso 3: Compilar en modo Release
Write-Host "[3/4] Compilando en modo Release..." -ForegroundColor Yellow
if (Get-Command msbuild -ErrorAction SilentlyContinue) {
    msbuild SistemaPOS.csproj /p:Configuration=Release /v:minimal /nologo /m
} else {
    dotnet build SistemaPOS.csproj -c Release --nologo -v minimal
}

if ($LASTEXITCODE -ne 0) {
    Write-Host ""
    Write-Host "ERROR: Fallo en la compilacion" -ForegroundColor Red
    exit 1
}

# Paso 4: Empaquetar dist\ZyncPOS_Release
Write-Host "[4/4] Empaquetando dist\ZyncPOS_Release..." -ForegroundColor Yellow
$distDir = Join-Path $PSScriptRoot "dist\ZyncPOS_Release"
if (Test-Path $distDir) {
    Remove-Item $distDir -Recurse -Force
}
New-Item -ItemType Directory -Path $distDir -Force | Out-Null
Copy-Item -Path "bin\Release\*" -Destination $distDir -Recurse -Force -Exclude "*.db","*.db-wal","*.db-shm","*.pdb","*.xml","Backups"

Write-Host "      Compilacion y empaquetado Release exitosos!" -ForegroundColor Green
Write-Host ""
Write-Host "========================================" -ForegroundColor Green
Write-Host "   COMPILACION COMPLETADA" -ForegroundColor Green
Write-Host "========================================" -ForegroundColor Green
Write-Host ""
Write-Host "Ejecutable generado en:" -ForegroundColor Cyan
Write-Host "  .\bin\Release\ZyncPOS.exe" -ForegroundColor White
Write-Host "  .\dist\ZyncPOS_Release\ZyncPOS.exe" -ForegroundColor White
Write-Host ""

$exePath = ".\bin\Release\ZyncPOS.exe"
if (Test-Path $exePath) {
    $fileSize = (Get-Item $exePath).Length / 1KB
    Write-Host "Tamano del ejecutable: $($fileSize.ToString('N2')) KB" -ForegroundColor Gray
}

# Script de Compilación Rápida - Sistema POS
# Modo Debug con ejecución automática

Write-Host ""
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "   Sistema POS - Compilación Debug" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""

# Paso 1: Limpiar proyecto
Write-Host "[1/4] Preparando proyecto..." -ForegroundColor Yellow
if (Get-Command msbuild -ErrorAction SilentlyContinue) {
    msbuild SistemaPOS.csproj /t:Clean /nologo /v:quiet 2>$null
}

# Paso 2: Copiar librerías locales
Write-Host "[2/4] Verificando dependencias y librerías..." -ForegroundColor Yellow
if (Test-Path "lib\*.dll") {
    Copy-Item "lib\*.dll" "bin\Debug\" -Force -ErrorAction SilentlyContinue
    Copy-Item "lib\*.dll" "bin\" -Force -ErrorAction SilentlyContinue
}
Write-Host "      Librerías listas" -ForegroundColor Green

# Paso 3: Compilar proyecto
Write-Host "[3/4] Compilando proyecto..." -ForegroundColor Yellow
if (Get-Command msbuild -ErrorAction SilentlyContinue) {
    msbuild SistemaPOS.csproj /p:Configuration=Debug /v:minimal /nologo
} else {
    dotnet build SistemaPOS.csproj -c Debug --nologo -v minimal
}

if ($LASTEXITCODE -ne 0) {
    Write-Host ""
    Write-Host "ERROR: Fallo en la compilación" -ForegroundColor Red
    Write-Host "Revisa los errores arriba para más detalles" -ForegroundColor Red
    exit 1
}

Write-Host "      Compilación exitosa!" -ForegroundColor Green

# Paso 4: Ejecutar aplicación
Write-Host "[4/4] Ejecutando aplicación..." -ForegroundColor Yellow
Write-Host ""
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "   Iniciando Sistema POS..." -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""

Start-Sleep -Milliseconds 500
.\bin\Debug\SistemaPOS.exe

Write-Host ""
Write-Host "Aplicación cerrada." -ForegroundColor Gray

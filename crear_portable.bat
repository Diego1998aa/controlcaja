@echo off
setlocal enabledelayedexpansion
echo ==================================================
echo   CREANDO VERSION PORTABLE DE SISTEMA POS
echo ==================================================

REM 1. Configuracion de rutas
set "SOURCE_DIR=%~dp0"
set "DIST_DIR=%SOURCE_DIR%SistemaPOS_Portable"
set "RELEASE_DIR=%SOURCE_DIR%bin\Release"

REM 2. Compilar en modo Release
echo [1/3] Compilando proyecto en modo Release...
call powershell -ExecutionPolicy Bypass -File "%SOURCE_DIR%compilar_release.ps1"

if not exist "%RELEASE_DIR%\SistemaPOS.exe" (
    echo.
    echo ERROR: No se pudo generar el ejecutable Release.
    pause
    exit /b 1
)

REM 3. Limpiar carpeta portable anterior y crear nueva
echo [2/3] Preparando paquete portable...
if exist "%DIST_DIR%" rmdir /s /q "%DIST_DIR%"
mkdir "%DIST_DIR%"

REM 4. Copiar archivos necesarios
echo Copiando ejecutables y dependencias...
xcopy /E /I /Y "%RELEASE_DIR%\*" "%DIST_DIR%\" >nul

REM Eliminar archivos .pdb o .xml de documentacion innecesarios para el usuario
if exist "%DIST_DIR%\SistemaPOS.pdb" del /q "%DIST_DIR%\SistemaPOS.pdb"
if exist "%DIST_DIR%\System.Data.SQLite.xml" del /q "%DIST_DIR%\System.Data.SQLite.xml"

REM 5. Copiar guia de uso
if exist "%SOURCE_DIR%LEEME_NEGOCIO.txt" (
    copy /Y "%SOURCE_DIR%LEEME_NEGOCIO.txt" "%DIST_DIR%\" >nul
)

echo.
echo ==================================================
echo   PAQUETE PORTABLE CREADO CON EXITO!
echo ==================================================
echo Carpeta lista para copiar a pendrive:
echo %DIST_DIR%
echo.
pause

@echo off
setlocal
title Habilitar Conexion Celular / Tablet - ZyncPOS

echo ========================================================
echo   CONFIGURANDO PERMISOS DE RED PARA CELULARES Y TABLETS
echo ========================================================
echo.

REM Verificar si se ejecuta como Administrador
net session >nul 2>&1
if %errorlevel% neq 0 (
    echo Solicitando permisos de Administrador...
    powershell -Command "Start-Process '%~f0' -Verb RunAs"
    exit /b
)

echo 1. Abriendo puerto 5000 en el Firewall de Windows (perfil Public y Private)...
netsh advfirewall firewall delete rule name="ZyncPOS_Tablet_5000" >nul 2>&1
netsh advfirewall firewall add rule name="ZyncPOS_Tablet_5000" dir=in action=allow protocol=TCP localport=5000 profile=any >nul

echo 2. Permitiendo aplicacion ZyncPOS en el Firewall...
netsh advfirewall firewall delete rule name="ZyncPOS_App" >nul 2>&1
netsh advfirewall firewall delete rule name="ZyncPOS_App_Debug" >nul 2>&1
netsh advfirewall firewall delete rule name="ZyncPOS_App_Portable" >nul 2>&1
if exist "%~dp0bin\ZyncPOS.exe" (
    netsh advfirewall firewall add rule name="ZyncPOS_App" dir=in action=allow program="%~dp0bin\ZyncPOS.exe" profile=any >nul
)
if exist "%~dp0bin\Debug\ZyncPOS.exe" (
    netsh advfirewall firewall add rule name="ZyncPOS_App_Debug" dir=in action=allow program="%~dp0bin\Debug\ZyncPOS.exe" profile=any >nul
)
if exist "%~dp0SistemaPOS_Portable\SistemaPOS.exe" (
    netsh advfirewall firewall add rule name="ZyncPOS_App_Portable" dir=in action=allow program="%~dp0SistemaPOS_Portable\SistemaPOS.exe" profile=any >nul
)

echo 3. Cambiando red Wi-Fi a perfil Privado (recomendado para red local)...
powershell -Command "Get-NetConnectionProfile | Where-Object { $_.NetworkCategory -eq 'Public' } | Set-NetConnectionProfile -NetworkCategory Private" >nul 2>&1

echo.
echo ========================================================
echo   LISTO! Firewall configurado correctamente.
echo ========================================================
echo.
echo DIRECCION ACTUAL DE ESTA COMPUTADORA EN LA RED WIFI:
powershell -Command "$ip = (Get-NetIPAddress -AddressFamily IPv4 | Where-Object { $_.InterfaceAlias -like '*Wi-Fi*' -and -not $_.IPAddress.StartsWith('169.') } | Select-Object -First 1).IPAddress; if (-not $ip) { $ip = (Get-NetIPAddress -AddressFamily IPv4 | Where-Object { -not $_.IPAddress.StartsWith('127.') -and -not $_.IPAddress.StartsWith('169.') } | Select-Object -First 1).IPAddress }; Write-Host ('Enlace para el celular: http://' + $ip + ':5000') -ForegroundColor Cyan"
echo.
echo Recuerda:
echo  1. Abre ZyncPOS en la computadora.
echo  2. Asegurate de que el celular este conectado al MISMO Wi-Fi.
echo  3. En el celular abre Chrome/Safari y entra al enlace indicado arriba.
echo.
pause

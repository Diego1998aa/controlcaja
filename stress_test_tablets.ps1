<#
.SYNOPSIS
    Prueba de estres concurrente para ZyncPOS (4 tablets simultaneas contra TabletServerService).
.DESCRIPTION
    Simula 4 puestos (Puesto 1..4) consultando /api/status, /api/productos y enviando pedidos
    simultaneos a POST /api/pedidos en paralelo mediante PowerShell Runspaces.
    Valida que no ocurran errores HTTP 500 ni "database is locked" en SQLite WAL.
#>
param(
    [string]$BaseUrl = "http://127.0.0.1:5000",
    [int]$Tablets = 4,
    [int]$PedidosPorTablet = 10,
    [string]$Pin = "",
    [switch]$CancelarPedidosPrueba = $true
)

$ErrorActionPreference = "Stop"

Write-Host "==============================================" -ForegroundColor Cyan
Write-Host "  ZyncPOS - Prueba de Estres 4 Tablets" -ForegroundColor Cyan
Write-Host "==============================================" -ForegroundColor Cyan
Write-Host "Servidor destino: $BaseUrl" -ForegroundColor Gray

try {
    $status = Invoke-RestMethod -Uri "$BaseUrl/api/status" -Method Get -TimeoutSec 5
    Write-Host "Servidor ONLINE - Empresa: $($status.empresa) | Caja abierta: $($status.cajaAbierta)" -ForegroundColor Green
} catch {
    Write-Host "ERROR: No se pudo conectar a $BaseUrl. Inicia ZyncPOS antes de ejecutar la prueba." -ForegroundColor Red
    exit 1
}

$productos = Invoke-RestMethod -Uri "$BaseUrl/api/productos" -Method Get -TimeoutSec 5
$prodValido = $productos | Where-Object { $_.stock -gt 0 } | Select-Object -First 1
if (-not $prodValido) {
    $prodValido = $productos | Select-Object -First 1
}
if (-not $prodValido) {
    Write-Host "ERROR: No hay productos en el catalogo para simular pedidos." -ForegroundColor Red
    exit 1
}
Write-Host "Producto de prueba: #$($prodValido.id) '$($prodValido.nombre)' (Stock: $($prodValido.stock))" -ForegroundColor Yellow

$pool = [runspacefactory]::CreateRunspacePool(1, $Tablets)
$pool.Open()
$jobs = @()

$scriptBlock = {
    param($Url, $PuestoNum, $Iteraciones, $ProdId, $PinCode, $Cancelar)
    $resultados = @()
    for ($i = 1; $i -le $Iteraciones; $i++) {
        $sw = [System.Diagnostics.Stopwatch]::StartNew()
        try {
            $null = Invoke-RestMethod -Uri "$Url/api/productos?_t=$([DateTimeOffset]::Now.ToUnixTimeMilliseconds())" -Method Get -TimeoutSec 10
            $body = @{
                idVendedor = 1
                puesto = "Puesto $PuestoNum"
                nota = "STRESS_TEST_P${PuestoNum}_${i}"
                pin = $PinCode
                items = @(@{ idProducto = $ProdId; cantidad = 1 })
            } | ConvertTo-Json -Depth 4

            $resp = Invoke-RestMethod -Uri "$Url/api/pedidos" -Method Post -ContentType "application/json; charset=utf-8" -Body ([System.Text.Encoding]::UTF8.GetBytes($body)) -TimeoutSec 10
            $sw.Stop()

            if ($resp.success -and $Cancelar -and $resp.idPedido) {
                $cancelBody = @{ idPedido = $resp.idPedido } | ConvertTo-Json
                $null = Invoke-RestMethod -Uri "$Url/api/pedidos/cancelar" -Method Post -ContentType "application/json; charset=utf-8" -Body ([System.Text.Encoding]::UTF8.GetBytes($cancelBody)) -TimeoutSec 10
            }

            $resultados += [pscustomobject]@{
                Puesto = "Puesto $PuestoNum"
                Iteracion = $i
                Ok = [bool]$resp.success
                IdPedido = $resp.idPedido
                Ms = $sw.ElapsedMilliseconds
                Error = if ($resp.success) { "" } else { $resp.mensaje }
            }
        } catch {
            $sw.Stop()
            $resultados += [pscustomobject]@{
                Puesto = "Puesto $PuestoNum"
                Iteracion = $i
                Ok = $false
                IdPedido = 0
                Ms = $sw.ElapsedMilliseconds
                Error = $_.Exception.Message
            }
        }
    }
    return $resultados
}

for ($t = 1; $t -le $Tablets; $t++) {
    $ps = [powershell]::Create().AddScript($scriptBlock).AddArgument($BaseUrl).AddArgument($t).AddArgument($PedidosPorTablet).AddArgument($prodValido.id).AddArgument($Pin).AddArgument([bool]$CancelarPedidosPrueba)
    $ps.RunspacePool = $pool
    $jobs += [pscustomobject]@{ Pipe = $ps; Handle = $ps.BeginInvoke() }
}

$allResults = @()
foreach ($j in $jobs) {
    $allResults += $j.Pipe.EndInvoke($j.Handle)
    $j.Pipe.Dispose()
}
$pool.Close()
$pool.Dispose()

$total = $allResults.Count
$exitosos = ($allResults | Where-Object { $_.Ok }).Count
$fallidos = $total - $exitosos
$locked = ($allResults | Where-Object { $_.Error -match "locked" }).Count
$latProm = if ($total -gt 0) { [Math]::Round(($allResults | Measure-Object -Property Ms -Average).Average, 1) } else { 0 }

Write-Host ""
Write-Host "================ RESULTADOS ================" -ForegroundColor Cyan
Write-Host "Total solicitudes concurrentes : $total"
Write-Host "Exitosas                       : $exitosos" -ForegroundColor Green
Write-Host "Fallidas                       : $fallidos" -ForegroundColor $(if ($fallidos -eq 0) { "Green" } else { "Red" })
Write-Host "Errores 'database is locked'   : $locked" -ForegroundColor $(if ($locked -eq 0) { "Green" } else { "Red" })
Write-Host "Latencia promedio              : $latProm ms"
Write-Host "============================================" -ForegroundColor Cyan

if ($fallidos -gt 0) {
    $allResults | Where-Object { -not $_.Ok } | Format-Table -AutoSize
    exit 1
}

#Requires -Version 7.0
param([Parameter(Mandatory)] [string]$BaseUrl)

$password = "OrderFlow-dev-2026!"
$storeId  = "0195a1b2-0000-7000-8000-0000000000a1"
$burger   = "0195a1b2-0000-7000-8000-000000000001"
$fries    = "0195a1b2-0000-7000-8000-000000000002"
$soda     = "0195a1b2-0000-7000-8000-000000000003"

function Send-Api {
    param([string]$Method, [string]$Path, $Body, [string]$Token, [hashtable]$Headers = @{}, $Session)
    if ($Token) { $Headers.Authorization = "Bearer $Token" }
    $req = @{ Method = $Method; Uri = "$BaseUrl$Path"; Headers = $Headers; WebSession = $Session; SkipHttpErrorCheck = $true }
    if ($null -ne $Body) { $req.Body = $Body | ConvertTo-Json -Depth 5; $req.ContentType = "application/json" }
    $r = Invoke-WebRequest @req
    [pscustomobject]@{ Status = [int]$r.StatusCode; Body = $r.Content }
}

function Assert-Equal([string]$Name, $Actual, $Expected) {
    if ($Actual -eq $Expected) { Write-Host "[OK]    ${Name}: $Expected" -ForegroundColor Green }
    else { Write-Host "[FALLO] ${Name}: esperado $Expected, recibido $Actual" -ForegroundColor Red }
}

function New-Order($Lines) {
    $body = @{ storeId = $storeId; lines = $Lines }
    $r = Send-Api POST "/api/v1/orders" $body $token @{ "Idempotency-Key" = [guid]::NewGuid().ToString() } -Session $customer
    Assert-Equal "Crear pedido" $r.Status 201
    ($r.Body | ConvertFrom-Json).orderId
}

function Wait-OrderStatus([string]$OrderId, [string]$Expected) {
    $deadline = (Get-Date).AddSeconds(20)
    do {
        $order = (Send-Api GET "/api/v1/orders/$OrderId" -Token $token -Session $customer).Body | ConvertFrom-Json
        if ($order.status -eq $Expected) { break }
        Start-Sleep -Milliseconds 500
    } while ((Get-Date) -lt $deadline)
    $order
}

function Get-Reserved([string]$ProductId) {
    $out = docker compose exec -T postgres psql -U orderflow -d orderflow -At -c "select reserved from inventory.stock_items where product_id = '$ProductId'"
    [int]($out | Out-String).Trim()
}

$customer = [Microsoft.PowerShell.Commands.WebRequestSession]::new()
$manager  = [Microsoft.PowerShell.Commands.WebRequestSession]::new()
$token  = ((Send-Api POST "/api/v1/auth/login" @{ email = "customer@orderflow.dev"; password = $password } -Session $customer).Body | ConvertFrom-Json).accessToken
$mtoken = ((Send-Api POST "/api/v1/auth/login" @{ email = "manager@orderflow.dev"; password = $password } -Session $manager).Body | ConvertFrom-Json).accessToken

Write-Host "`n--- 1. Reserva y compensación (cancelar libera el stock) ---"
$before = Get-Reserved $burger
$a = New-Order @(@{ productId = $burger; quantity = 1 })
Assert-Equal "Inventory reserva y Ordering confirma" (Wait-OrderStatus $a "Confirmed").status "Confirmed"
Assert-Equal "Stock reservado" (Get-Reserved $burger) ($before + 1)
Assert-Equal "Cancelar pedido confirmado" (Send-Api POST "/api/v1/orders/$a/cancel" -Token $token -Session $customer).Status 204
$deadline = (Get-Date).AddSeconds(20)
while ((Get-Reserved $burger) -ne $before -and (Get-Date) -lt $deadline) { Start-Sleep -Milliseconds 500 }
Assert-Equal "Inventory libera el stock" (Get-Reserved $burger) $before

Write-Host "`n--- 2. Sin stock: el pedido se rechaza ---"
$b = New-Order @(@{ productId = $soda; quantity = 5 })
$rejected = Wait-OrderStatus $b "Rejected"
Assert-Equal "Pedido rechazado" $rejected.status "Rejected"
Write-Host "        motivo: $($rejected.rejectionReason)"

Write-Host "`n--- 3. Flujo completo en tienda ---"
$c = New-Order @(@{ productId = $burger; quantity = 1 }, @{ productId = $fries; quantity = 2 })
Assert-Equal "Confirmado" (Wait-OrderStatus $c "Confirmed").status "Confirmed"
Assert-Equal "Preparar" (Send-Api POST "/api/v1/store/orders/$c/start-preparation" -Token $mtoken -Session $manager).Status 204
Assert-Equal "Listo para recoger" (Send-Api POST "/api/v1/store/orders/$c/mark-ready" -Token $mtoken -Session $manager).Status 204
Assert-Equal "Entregado" (Send-Api POST "/api/v1/store/orders/$c/complete-pickup" -Token $mtoken -Session $manager).Status 204
Assert-Equal "Estado final" (Wait-OrderStatus $c "Completed").status "Completed"
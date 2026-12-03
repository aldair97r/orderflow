#Requires -Version 7.0
param([Parameter(Mandatory)] [string]$BaseUrl)

$password = "OrderFlow-dev-2026!"
$storeId  = "0195a1b2-0000-7000-8000-0000000000a1"
$burger   = "0195a1b2-0000-7000-8000-000000000001"

function Send-Api {
    param([string]$Method, [string]$Path, $Body, [string]$Token, [hashtable]$Headers = @{}, $Session)
    if ($Token) { $Headers.Authorization = "Bearer $Token" }
    $req = @{ Method = $Method; Uri = "$BaseUrl$Path"; Headers = $Headers; SkipHttpErrorCheck = $true }
    # Ojo: -WebSession guarda también las cabeceras (incluido Authorization) para las llamadas siguientes.
    # Las pruebas anónimas NO deben usar sesión.
    if ($Session) { $req.WebSession = $Session }
    if ($null -ne $Body) { $req.Body = $Body | ConvertTo-Json -Depth 5; $req.ContentType = "application/json" }
    $r = Invoke-WebRequest @req
    [pscustomobject]@{ Status = [int]$r.StatusCode; Body = $r.Content }
}

function Assert-Equal([string]$Name, $Actual, $Expected) {
    if ($Actual -eq $Expected) { Write-Host "[OK]    ${Name}: $Expected" -ForegroundColor Green }
    else { Write-Host "[FALLO] ${Name}: esperado $Expected, recibido $Actual" -ForegroundColor Red }
}

$customer = [Microsoft.PowerShell.Commands.WebRequestSession]::new()
$manager  = [Microsoft.PowerShell.Commands.WebRequestSession]::new()
$token  = ((Send-Api POST "/api/v1/auth/login" @{ email = "customer@orderflow.dev"; password = $password } -Session $customer).Body | ConvertFrom-Json).accessToken
$mtoken = ((Send-Api POST "/api/v1/auth/login" @{ email = "manager@orderflow.dev"; password = $password } -Session $manager).Body | ConvertFrom-Json).accessToken

Write-Host "`n--- Lado de lectura (Dapper) ---"
Assert-Equal "Productos sin token" (Send-Api GET "/api/v1/products").Status 401

$products = (Send-Api GET "/api/v1/products" -Token $token -Session $customer).Body | ConvertFrom-Json
Assert-Equal "Catálogo" $products.Count 3

$created = Send-Api POST "/api/v1/orders" @{ storeId = $storeId; lines = @(@{ productId = $burger; quantity = 2 }) } $token @{ "Idempotency-Key" = [guid]::NewGuid().ToString() } -Session $customer
$orderId = ($created.Body | ConvertFrom-Json).orderId
Assert-Equal "Crear pedido" $created.Status 201

$mine = (Send-Api GET "/api/v1/orders" -Token $token -Session $customer).Body | ConvertFrom-Json
$row = $mine | Where-Object id -eq $orderId
Assert-Equal "Aparece en mis pedidos" ($null -ne $row) $true
Assert-Equal "Total calculado en SQL" $row.total 19.00

$board = (Send-Api GET "/api/v1/store/orders" -Token $mtoken -Session $manager).Body | ConvertFrom-Json
Assert-Equal "Aparece en el panel de la tienda" ($null -ne ($board | Where-Object id -eq $orderId)) $true

$completed = (Send-Api GET "/api/v1/store/orders?status=Completed" -Token $mtoken -Session $manager).Body | ConvertFrom-Json
Assert-Equal "Filtro por estado" ($null -eq ($completed | Where-Object id -eq $orderId)) $true

Assert-Equal "Cliente no ve el panel de tienda" (Send-Api GET "/api/v1/store/orders" -Token $token -Session $customer).Status 403

Write-Host "`n--- SignalR ---"
Assert-Equal "Negociar sin token" (Send-Api POST "/hubs/orders/negotiate?negotiateVersion=1").Status 401
Assert-Equal "Negociar con token" (Send-Api POST "/hubs/orders/negotiate?negotiateVersion=1" -Token $token -Session $customer).Status 200
Assert-Equal "Token en query fuera de /hubs ignorado" (Send-Api GET "/api/v1/orders?access_token=$token").Status 401
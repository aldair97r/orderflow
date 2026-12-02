#Requires -Version 7.0
param([Parameter(Mandatory)] [string]$BaseUrl)

$password = "OrderFlow-dev-2026!"
$storeId  = "0195a1b2-0000-7000-8000-0000000000a1"
$burger   = "0195a1b2-0000-7000-8000-000000000001"
$fries    = "0195a1b2-0000-7000-8000-000000000002"

function Send-Api {
    param([string]$Method, [string]$Path, $Body, [string]$Token, [hashtable]$Headers = @{}, $Session)
    if ($Token) { $Headers.Authorization = "Bearer $Token" }
    $req = @{ Method = $Method; Uri = "$BaseUrl$Path"; Headers = $Headers; WebSession = $Session; SkipHttpErrorCheck = $true }
    if ($null -ne $Body) { $req.Body = $Body | ConvertTo-Json -Depth 5; $req.ContentType = "application/json" }
    $r = Invoke-WebRequest @req
    [pscustomobject]@{ Status = [int]$r.StatusCode; Body = $r.Content; Headers = $r.Headers }
}

function Assert-Status([string]$Name, $Response, [int]$Expected) {
    if ($Response.Status -eq $Expected) { Write-Host "[OK]    $Name ($Expected)" -ForegroundColor Green }
    else { Write-Host "[FALLO] ${Name}: esperado $Expected, recibido $($Response.Status)`n$($Response.Body)" -ForegroundColor Red }
}

$customer = [Microsoft.PowerShell.Commands.WebRequestSession]::new()
$manager  = [Microsoft.PowerShell.Commands.WebRequestSession]::new()

# --- Login ---
$login = Send-Api POST "/api/v1/auth/login" @{ email = "customer@orderflow.dev"; password = $password } -Session $customer
Assert-Status "Login cliente" $login 200
$token = ($login.Body | ConvertFrom-Json).accessToken

# --- Idempotencia ---
$order = @{ storeId = $storeId; lines = @(@{ productId = $burger; quantity = 2 }, @{ productId = $fries; quantity = 1 }) }
Assert-Status "Pedido sin Idempotency-Key" (Send-Api POST "/api/v1/orders" $order $token -Session $customer) 400

$key = [guid]::NewGuid().ToString()
$first = Send-Api POST "/api/v1/orders" $order $token @{ "Idempotency-Key" = $key } -Session $customer
Assert-Status "Crear pedido" $first 201
$orderId = ($first.Body | ConvertFrom-Json).orderId

$replay = Send-Api POST "/api/v1/orders" $order $token @{ "Idempotency-Key" = $key } -Session $customer
Assert-Status "Repetir con la misma clave" $replay 201
Write-Host "        mismo id: $((($replay.Body | ConvertFrom-Json).orderId) -eq $orderId) | Idempotent-Replayed: $($replay.Headers['Idempotent-Replayed'] -join '')"

$other = @{ storeId = $storeId; lines = @(@{ productId = $burger; quantity = 5 }) }
Assert-Status "Misma clave, otro cuerpo" (Send-Api POST "/api/v1/orders" $other $token @{ "Idempotency-Key" = $key } -Session $customer) 422

# --- Lectura y total calculado en servidor ---
$view = Send-Api GET "/api/v1/orders/$orderId" -Token $token -Session $customer
Assert-Status "Ver pedido" $view 200
Write-Host "        total calculado en servidor: $(($view.Body | ConvertFrom-Json).total) (esperado 22.25)"

# --- Autorización y máquina de estados ---
$mlogin = Send-Api POST "/api/v1/auth/login" @{ email = "manager@orderflow.dev"; password = $password } -Session $manager
$mtoken = ($mlogin.Body | ConvertFrom-Json).accessToken
Assert-Status "Manager prepara un pedido Pending (aún no confirmado)" (Send-Api POST "/api/v1/store/orders/$orderId/start-preparation" -Token $mtoken -Session $manager) 409
Assert-Status "Cliente en endpoint de tienda" (Send-Api POST "/api/v1/store/orders/$orderId/start-preparation" -Token $token -Session $customer) 403

Assert-Status "Cancelar" (Send-Api POST "/api/v1/orders/$orderId/cancel" -Token $token -Session $customer) 204
Assert-Status "Cancelar otra vez" (Send-Api POST "/api/v1/orders/$orderId/cancel" -Token $token -Session $customer) 409

# --- Rotación y detección de reutilización del refresh token ---
$old = $customer.Cookies.GetCookies([Uri]"$BaseUrl/api/v1/auth")["of_refresh"].Value
Assert-Status "Refresh (rota el token)" (Send-Api POST "/api/v1/auth/refresh" -Session $customer) 200

$thief = [Microsoft.PowerShell.Commands.WebRequestSession]::new()
$thief.Cookies.Add([Uri]"$BaseUrl/api/v1/auth", [System.Net.Cookie]::new("of_refresh", $old, "/api/v1/auth"))
Assert-Status "Reutilizar el refresh antiguo" (Send-Api POST "/api/v1/auth/refresh" -Session $thief) 401
Assert-Status "La sesión legítima también queda revocada" (Send-Api POST "/api/v1/auth/refresh" -Session $customer) 401
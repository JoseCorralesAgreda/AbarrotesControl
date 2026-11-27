$ErrorActionPreference = 'Stop'
$runtime = Get-Content -LiteralPath "$PSScriptRoot/../TestResults/runtime.local.json" -Raw | ConvertFrom-Json
$environment = Get-Content -LiteralPath "$PSScriptRoot/../postman/Local.postman_environment.json" -Raw | ConvertFrom-Json
$values = @{ baseUrl='http://127.0.0.1:5189'; adminEmail='administrador@test.local'; almacenEmail='almacen@test.local'; vendedorEmail='vendedor@test.local'; password=$runtime.password }
foreach ($item in $environment.values) { $item.value = $values[$item.key] }
$path = "$PSScriptRoot/../TestResults/postman.local.json"
$environment | ConvertTo-Json -Depth 10 | Set-Content -LiteralPath $path -Encoding utf8
postman collection run "$PSScriptRoot/../postman/AbarrotesControl.postman_collection.json" -e $path --no-report-events -r cli,json --reporter-json-export "$PSScriptRoot/../TestResults/postman-resultados.json"
exit $LASTEXITCODE

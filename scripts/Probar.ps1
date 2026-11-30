param([switch]$UsarConfiguracionLocal)
$ErrorActionPreference = 'Stop'
if ($UsarConfiguracionLocal) {
    $backupPath = "$PSScriptRoot/../AbarrotesControl.Api/appsettings.implementacion.backup-local"
    if (Test-Path -LiteralPath $backupPath) {
        $config = Get-Content -LiteralPath $backupPath -Raw | ConvertFrom-Json
        $env:ABARROTES_TEST_MYSQL = $config.ConnectionStrings.ConnectionMySql
    }
    $secretPath = Join-Path $env:APPDATA 'Microsoft/UserSecrets/d84fa75f-a738-46fb-908e-d880a546f6b6/secrets.json'
    if (Test-Path -LiteralPath $secretPath) {
        $secrets = Get-Content -LiteralPath $secretPath -Raw | ConvertFrom-Json
        if ($secrets.'ConnectionStrings:ConnectionMySql') { $env:ABARROTES_TEST_MYSQL = $secrets.'ConnectionStrings:ConnectionMySql' }
    }
}
if (-not $env:ABARROTES_TEST_MYSQL) { throw 'Configure ABARROTES_TEST_MYSQL con acceso para crear una base de pruebas.' }
dotnet test "$PSScriptRoot/../AbarrotesControl.slnx" --logger 'trx;LogFileName=resultados.trx' --results-directory "$PSScriptRoot/../TestResults"
exit $LASTEXITCODE

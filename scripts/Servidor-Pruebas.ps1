$ErrorActionPreference = 'Stop'
$runtime = Get-Content -LiteralPath "$PSScriptRoot/../TestResults/runtime.local.json" -Raw | ConvertFrom-Json
if ($runtime.connectionString -notmatch 'Database=abarrotes_test_[a-f0-9]+') { throw 'Solo se permiten bases aisladas abarrotes_test_*.' }
$env:ConnectionStrings__ConnectionMySql = $runtime.connectionString
$env:Jwt__Key = $runtime.jwtKey
$env:ASPNETCORE_ENVIRONMENT = 'Development'
$env:ASPNETCORE_URLS = 'http://127.0.0.1:5189'
$env:Logging__LogLevel__Default = 'Warning'
dotnet run --no-build --no-launch-profile --project "$PSScriptRoot/../AbarrotesControl.Api"

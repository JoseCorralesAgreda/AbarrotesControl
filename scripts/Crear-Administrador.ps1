param([string]$Email, [string]$Nombre = 'Administrador')

# Inicialización local interactiva: no guarda ni imprime la contraseña.
$ErrorActionPreference = 'Stop'
if (-not $Email) { $Email = Read-Host 'Correo de la NUEVA cuenta Administrador' }
$password = Read-Host 'Contraseña (12-128 caracteres, mayúscula, minúscula, número y símbolo)' -AsSecureString
$pointer = [IntPtr]::Zero
$previous = @{
    Email = $env:Bootstrap__Email
    Nombre = $env:Bootstrap__Nombre
    Password = $env:Bootstrap__Password
}
try {
    $pointer = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($password)
    $env:Bootstrap__Email = $Email
    $env:Bootstrap__Nombre = $Nombre
    $env:Bootstrap__Password = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($pointer)
    dotnet run --no-build --project "$PSScriptRoot/../AbarrotesControl.Api" --launch-profile http -- --crear-admin
    if ($LASTEXITCODE -ne 0) { throw 'No se creó la cuenta. Revise los datos y la configuración local.' }
    Write-Host 'Administrador creado. Inicie sesión en http://localhost:5171/.'
}
finally {
    $env:Bootstrap__Email = $previous.Email
    $env:Bootstrap__Nombre = $previous.Nombre
    $env:Bootstrap__Password = $previous.Password
    if ($pointer -ne [IntPtr]::Zero) { [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($pointer) }
    $password.Dispose()
}

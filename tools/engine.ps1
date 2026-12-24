# Testa a engine e simula temporadas sem abrir a Unity.
# Uso: powershell -File tools/engine.ps1 testes [--rapidos] [--filtro texto]
#      powershell -File tools/engine.ps1 temporadas [quantas] [--sementes 2026,1,2] [--nucleos N]
$env:DOTNET_CLI_TELEMETRY_OPTOUT = "1"
$env:DOTNET_NOLOGO = "1"
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8

# Usa o .NET 10 (ou mais novo) instalado; senao, o que vem com a Unity.
$dotnet = $null
$installed = Get-Command dotnet -ErrorAction SilentlyContinue
if ($installed) {
    $sdks = & $installed.Source --list-sdks | Where-Object { [int]($_ -split '\.')[0] -ge 10 }
    if ($sdks) { $dotnet = $installed.Source }
}
if (-not $dotnet) {
    $dotnet = Get-ChildItem "C:\Program Files\Unity\Hub\Editor\*\Editor\Data\DotNetSdk\dotnet.exe" -ErrorAction SilentlyContinue |
        Where-Object { Get-ChildItem (Join-Path $_.DirectoryName "sdk") -Directory | Where-Object { $_.Name -match '^\d+' -and [int]($_.Name -split '\.')[0] -ge 10 } } |
        Select-Object -Last 1 -ExpandProperty FullName
}
if (-not $dotnet) { Write-Host "Nao achei o .NET 10 (nem instalado, nem junto da Unity)."; exit 2 }

$project = Join-Path $PSScriptRoot "engine"
$build = & $dotnet build $project -c Release -v quiet
if ($LASTEXITCODE -ne 0) { $build | Write-Host; exit 2 }
& $dotnet (Join-Path $project "bin\Release\net10.0\Engine.dll") @args
exit $LASTEXITCODE

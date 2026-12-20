# Roda os testes EditMode da Unity em modo batch e resume o resultado.
# Uso: powershell -File tools/run-tests.ps1 [-Filter NomeDaClasseDeTeste]
param([string]$Filter = "")

$unity = "C:\Program Files\Unity\Hub\Editor\6000.4.10f1\Editor\Unity.exe"
$root = Split-Path -Parent $PSScriptRoot
$project = Join-Path $root "FutebolRPG"
$outDir = Join-Path $root "TestResults"
$xml = Join-Path $outDir "results.xml"
$log = Join-Path $outDir "unity.log"
New-Item -ItemType Directory -Force $outDir | Out-Null
if (Test-Path $xml) { Remove-Item $xml -Force }

# Sem -quit: o -runTests encerra a Unity sozinho.
$args = @("-batchmode", "-nographics", "-projectPath", $project,
          "-runTests", "-testPlatform", "EditMode",
          "-testResults", $xml, "-logFile", $log)
if ($Filter -ne "") { $args += @("-testFilter", $Filter) }

$proc = Start-Process -FilePath $unity -ArgumentList $args -Wait -PassThru -NoNewWindow

if (-not (Test-Path $xml)) {
    Write-Host "Resultado nao gerado (falha de compilacao?). Erros do log:"
    if (Test-Path $log) { Select-String -Path $log -Pattern "error CS" | ForEach-Object { $_.Line } | Select-Object -Unique }
    exit 1
}

[xml]$doc = Get-Content $xml
$run = $doc."test-run"
$passed = [int]$run.passed
$failed = [int]$run.failed
Write-Host "PASSED $passed / FAILED $failed"
foreach ($c in $doc.SelectNodes("//test-case[@result='Failed']")) {
    Write-Host ("FALHOU: " + $c.fullname)
    if ($c.failure -and $c.failure.message) { Write-Host ("  " + $c.failure.message.InnerText) }
}
if ($failed -eq 0 -and $passed -gt 0) { exit 0 } else { exit 1 }

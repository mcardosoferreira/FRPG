# Roda os testes da Unity em modo batch e resume o resultado.
# Uso: powershell -File tools/run-tests.ps1 [-Filter NomeDaClasseDeTeste] [-Platform EditMode|PlayMode]
param(
    [string]$Filter = "",
    [ValidateSet("EditMode", "PlayMode")][string]$Platform = "EditMode"
)

$unity = "C:\Program Files\Unity\Hub\Editor\6000.4.10f1\Editor\Unity.exe"
$root = Split-Path -Parent $PSScriptRoot
$project = Join-Path $root "FutebolRPG"
$outDir = Join-Path $root "TestResults"
$xml = Join-Path $outDir "results.xml"
$log = Join-Path $outDir "unity.log"
New-Item -ItemType Directory -Force $outDir | Out-Null
if (Test-Path $xml) { Remove-Item $xml -Force }

# Sem -quit: o -runTests encerra a Unity sozinho.
# Caminhos entre aspas: o PowerShell 5.1 junta o array sem aspas e quebraria caminhos com espaco.
$unityArgs = @("-batchmode", "-nographics", "-projectPath", "`"$project`"",
               "-runTests", "-testPlatform", $Platform,
               "-testResults", "`"$xml`"", "-logFile", "`"$log`"")
if ($Filter -ne "") { $unityArgs += @("-testFilter", "`"$Filter`"") }

# WaitForExit em vez de -Wait: o -Wait tambem espera os filhos da Unity, e o servidor do
# compilador C# (VBCSCompiler) fica vivo uns 10 minutos depois de compilar.
# Ler $proc.Handle logo no inicio garante que o ExitCode fica disponivel no PowerShell 5.1.
$proc = Start-Process -FilePath $unity -ArgumentList $unityArgs -PassThru -NoNewWindow
$null = $proc.Handle
$proc.WaitForExit()
$exitCode = $proc.ExitCode
if (-not (Test-Path $xml)) {
    Write-Host "Resultado nao gerado (Unity saiu com codigo $exitCode). Erros do log:"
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
# Codigos da Unity em batch: 0 = ok, 2 = testes falharam, 3 = erro na execucao.
if ($exitCode -ne 0 -and $exitCode -ne 2) {
    Write-Host "ATENCAO: Unity saiu com codigo $exitCode (esperado 0 ou 2); resultado nao confiavel."
    exit 1
}
if ($failed -eq 0 -and $passed -gt 0) { exit 0 } else { exit 1 }

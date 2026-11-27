# Ejecuta un metodo de editor o las pruebas de Unity en modo batch y resume errores del registro.
# Ejemplos:
#   powershell -NoProfile -File tools/unity.ps1 -Method SantaEscape.EditorTools.GameBuilder.BuildAll
#   powershell -NoProfile -File tools/unity.ps1 -Tests PlayMode
param(
    [string]$Method = "",
    [string]$Tests = "",
    [string]$Filter = "",
    [string]$Log = "Logs\unity.log"
)
$ErrorActionPreference = "Stop"
$proj = Split-Path $PSScriptRoot -Parent
$unity = "C:\Program Files\Unity\Hub\Editor\6000.6.2f1\Editor\Unity.exe"
$logPath = Join-Path $proj $Log
New-Item -ItemType Directory -Force (Split-Path $logPath) | Out-Null
if (Test-Path $logPath) { Remove-Item $logPath -Force }

$argList = @("-batchmode", "-projectPath", $proj, "-logFile", $logPath)
if ($Method) { $argList += @("-quit", "-executeMethod", $Method) }
if ($Tests) {
    $xml = Join-Path $proj "Logs\testresults.xml"
    $argList += @("-runTests", "-testPlatform", $Tests, "-testResults", $xml)
    if ($Filter) { $argList += @("-testFilter", $Filter) }
}
$sw = [Diagnostics.Stopwatch]::StartNew()
$p = Start-Process -FilePath $unity -ArgumentList $argList -Wait -PassThru
Write-Host ("Unity termino con codigo {0} en {1:N0} s" -f $p.ExitCode, $sw.Elapsed.TotalSeconds)

$pattern = "error CS|Exception|\[Santa Escape\]|\[Preview\]|\[Test\]|Failed|FAIL|NullReference|Error building"
Select-String -Path $logPath -Pattern $pattern | Where-Object { $_.Line -notmatch "^\s*at |SantaEscape.EditorTools.GameBuilder:|Library/Bee|WriteText" } |
    Select-Object -First 60 | ForEach-Object { $l = $_.Line; if ($l.Length -gt 300) { $l = $l.Substring(0, 300) }; Write-Host $l }
exit $p.ExitCode

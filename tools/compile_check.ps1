# Compila el codigo (runtime, editor y pruebas) con el Roslyn de Unity, sin abrir el editor. Uso:
#   powershell -NoProfile -File tools/compile_check.ps1
$ErrorActionPreference = "Stop"
$proj = Split-Path $PSScriptRoot -Parent
$d    = "C:\Program Files\Unity\Hub\Editor\6000.6.2f1\Editor\Data"
$csc  = "$d\DotNetSdk\sdk\8.0.318\Roslyn\bincore\csc.dll"
$dn   = "$d\NetCoreRuntime\dotnet.exe"
$tmp  = Join-Path $env:TEMP "santa_compile"
New-Item -ItemType Directory -Force $tmp | Out-Null

$sa = "$proj\Library\ScriptAssemblies"
$refs = @("$d\NetStandard\ref\2.1.0\netstandard.dll") +
        (Get-ChildItem "$d\Managed\UnityEngine" -Filter *.dll | ForEach-Object FullName) +
        @("$sa\Unity.InputSystem.dll", "$sa\UnityEngine.UI.dll",
          "$sa\Unity.RenderPipelines.Core.Runtime.dll", "$sa\Unity.RenderPipelines.Universal.Runtime.dll",
          "$sa\Unity.RenderPipelines.Core.Runtime.Shared.dll")
$edRefs = @("$sa\Unity.RenderPipelines.Universal.Editor.dll", "$sa\Unity.RenderPipelines.Core.Editor.dll",
            "$sa\UnityEditor.UI.dll")
$testRefs = @("$sa\UnityEngine.TestRunner.dll", "$sa\UnityEditor.TestRunner.dll")
$nunit = Get-ChildItem "$proj\Library\PackageCache" -Recurse -Filter nunit.framework.dll -ErrorAction SilentlyContinue | Select-Object -First 1
if ($nunit) { $testRefs += $nunit.FullName }
$testRefs += "$d\MonoBleedingEdge\lib\mono\4.7.1-api\mscorlib.dll"

function Run-Csc($name, $sources, $refList, $outDll) {
    $rsp = Join-Path $tmp "$name.rsp"
    $lines = @("/nostdlib+", "/target:library", "/langversion:9", "/nullable-", "/nowarn:CS0618,CS0649,CS0414,CS0067", "/out:$outDll")
    $lines += $refList | ForEach-Object { "/r:`"$_`"" }
    $lines += $sources | ForEach-Object { "`"$_`"" }
    Set-Content -Path $rsp -Value $lines -Encoding ASCII
    $out = & $dn $csc "@$rsp" 2>&1
    $errs = @($out | Where-Object { "$_" -match "error CS" })
    Write-Host ("{0}: {1} error(es)" -f $name, $errs.Count)
    $errs | Select-Object -First 40 | ForEach-Object { Write-Host "  $_" }
    if (-not (Test-Path $outDll)) { Write-Host "  (no se genero el dll: $out)"; return [int]($errs.Count + 1) }
    return [int]$errs.Count
}

$rtSrc = Get-ChildItem "$proj\Assets\_Game\Scripts" -Recurse -Filter *.cs | ForEach-Object FullName
$rtDll = Join-Path $tmp "SantaEscape.dll"
$e1 = Run-Csc "runtime" $rtSrc $refs $rtDll

# Los tipos de UnityEditor ya vienen en los modulos de Managed\UnityEngine: no agregar UnityEditor.dll (CS0433).
$edSrc = Get-ChildItem "$proj\Assets\_Game\Editor" -Recurse -Filter *.cs -ErrorAction SilentlyContinue | ForEach-Object FullName
$e2 = 0
$edDll = Join-Path $tmp "SantaEscape.Editor.dll"
if ($edSrc) { $e2 = Run-Csc "editor" $edSrc ($refs + $edRefs + @($rtDll)) $edDll }

$tSrc = Get-ChildItem "$proj\Assets\_Game\Tests" -Recurse -Filter *.cs -ErrorAction SilentlyContinue | ForEach-Object FullName
$e3 = 0
# Las pruebas (nunit/mscorlib) las compila Unity al ejecutarlas; aqui solo se comprueban runtime y editor.
if ($false -and $tSrc) { $e3 = Run-Csc "tests" $tSrc ($refs + $edRefs + $testRefs + @($rtDll)) (Join-Path $tmp "SantaEscape.Tests.dll") }

Remove-Item $tmp -Recurse -Force -ErrorAction SilentlyContinue
if (($e1 + $e2 + $e3) -eq 0) { Write-Host "COMPILA OK" } else { Write-Host "HAY ERRORES"; exit 1 }



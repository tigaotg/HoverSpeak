$ErrorActionPreference = 'Stop'
$fx = "$env:windir\Microsoft.NET\Framework64\v4.0.30319"
$kits = "${env:ProgramFiles(x86)}\Windows Kits\10\UnionMetadata"
$win = Get-ChildItem -Path $kits -Recurse -Filter Windows.winmd | Where-Object { $_.Directory.Name -match '^\d+\.\d+\.\d+\.\d+$' } | Sort-Object FullName -Descending | Select-Object -First 1 -ExpandProperty FullName
$speech = Get-ChildItem "$env:windir\Microsoft.NET\assembly\GAC_MSIL\System.Speech" -Recurse -Filter System.Speech.dll | Select-Object -First 1 -ExpandProperty FullName
if (!$win -or !$speech) { throw "Install Windows 10/11 SDK and .NET Framework 4.x first." }
$src = Join-Path $PSScriptRoot 'HoverSpeak.cs'
$out = Join-Path $PSScriptRoot 'HoverSpeak.exe'
& "$fx\csc.exe" /nologo /optimize+ /platform:x64 /target:winexe "/out:$out" "/r:$win" "/r:$fx\System.Runtime.WindowsRuntime.dll" "/r:$fx\System.Runtime.dll" "/r:$speech" "/r:$fx\WPF\UIAutomationClient.dll" "/r:$fx\WPF\UIAutomationTypes.dll" "/r:$fx\WPF\WindowsBase.dll" /r:System.Drawing.dll /r:System.Windows.Forms.dll $src
if ($LASTEXITCODE -ne 0) { throw "Build failed" }
Write-Host "Built $out"


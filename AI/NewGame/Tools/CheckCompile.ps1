param([string]$Editor = "C:\Program Files\Unity\Hub\Editor\6000.3.22f1\Editor")
$ErrorActionPreference = "Stop"
$root = Split-Path $PSScriptRoot
$lib = Join-Path $Editor "Data"
$logs = New-Item -ItemType Directory -Force -Path "$root\Logs\Check"
$dotnet = "$lib\NetCoreRuntime\dotnet.exe"
$csc = "$lib\DotNetSdkRoslyn\csc.dll"
$refs = @("$lib\NetStandard\ref\2.1.0\netstandard.dll")
$refs += (Get-ChildItem "$lib\NetStandard\compat\2.1.0\shims" -Recurse -Filter *.dll).FullName
$refs += (Get-ChildItem "$lib\Managed\UnityEngine" -Filter UnityEngine*.dll).FullName
$sources = Get-ChildItem "$root\Assets\LastConvoy" -Filter *.cs -Recurse
foreach($assembly in 'Runtime','Editor') {
    $argsFile = Join-Path $logs "$assembly.rsp"
    if ($assembly -eq 'Editor') {
        $refs += (Get-ChildItem "$lib\Managed\UnityEngine" -Filter UnityEditor*.dll).FullName
        $refs += "$logs\Runtime.dll"
        $defines = 'UNITY_EDITOR,UNITY_EDITOR_WIN,UNITY_STANDALONE_WIN,UNITY_6000_3_OR_NEWER'
    } else { $defines = 'UNITY_STANDALONE_WIN,UNITY_6000_3_OR_NEWER' }
    $lines = @('/nostdlib+', '/target:library', '/langversion:9', '/nologo', '/nowarn:0649', "/define:$defines", "/out:""$logs\$assembly.dll""")
    $lines += $refs | ForEach-Object { "/reference:""$_""" }
    $lines += $sources | Where-Object {$_.FullName -like "*\LastConvoy\$assembly\*"} | ForEach-Object { '"' + $_.FullName + '"' }
    $lines | Set-Content -LiteralPath $argsFile -Encoding UTF8
    & $dotnet $csc /noconfig "@$argsFile"
    if ($LASTEXITCODE -ne 0) {throw "$assembly compile failed"}
    Write-Output "OK $assembly (standalone API compile only)"
}

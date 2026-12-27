param([Parameter(Mandatory=$true)][string]$WebView2Directory)
# Local development fallback. Uses an existing SDK, never downloads or changes OS policy.
$ErrorActionPreference = 'Stop'
Push-Location (Split-Path $PSScriptRoot -Parent)
try {
    $dotnetRoot = Split-Path (Get-Command dotnet).Source -Parent
    function Latest9([string]$path) {
        $item = Get-ChildItem $path -Directory | Where-Object Name -Like '9.*' | Sort-Object { [version]$_.Name } -Descending | Select-Object -First 1
        if (-not $item) { throw "No .NET 9 installation found at $path" }; return $item.FullName
    }
    $sdk = Latest9 (Join-Path $dotnetRoot 'sdk')
    $core = Join-Path (Latest9 (Join-Path $dotnetRoot 'packs\Microsoft.NETCore.App.Ref')) 'ref\net9.0'
    $desktop = Join-Path (Latest9 (Join-Path $dotnetRoot 'packs\Microsoft.WindowsDesktop.App.Ref')) 'ref\net9.0'
    $hostTemplate = Join-Path (Latest9 (Join-Path $dotnetRoot 'packs\Microsoft.NETCore.App.Host.win-x64')) 'runtimes\win-x64\native\apphost.exe'
    $compiler = Join-Path $sdk 'Roslyn\bincore\csc.dll'
    foreach ($name in @('Microsoft.Web.WebView2.Core.dll','Microsoft.Web.WebView2.Wpf.dll','WebView2Loader.dll')) {
        if (-not (Test-Path (Join-Path $WebView2Directory $name))) { throw "Missing $name in SDK directory" }
    }
    $scratch = Join-Path $PWD 'artifacts\compiler'
    $output = Join-Path $PWD 'artifacts\app'
    New-Item -ItemType Directory -Force $scratch,$output | Out-Null
    @('global using System;','global using System.Collections.Generic;','global using System.IO;','global using System.Linq;','global using System.Threading;','global using System.Threading.Tasks;') | Set-Content "$scratch\GlobalUsings.cs" -Encoding UTF8
    $coreRefs = @{}; Get-ChildItem $core -Filter *.dll | ForEach-Object { $coreRefs[$_.Name] = $_.FullName }
    $desktopRefs = $coreRefs.Clone(); Get-ChildItem $desktop -Filter *.dll | ForEach-Object { $desktopRefs[$_.Name] = $_.FullName }
    function Compile([string]$name, [string[]]$sources, [string[]]$references, [string]$target) {
        $lines = @('-nologo',"-target:$target",'-nullable:enable','-optimize+','-langversion:latest',('-out:"' + $output + '\' + $name + '.dll"'),('"' + $scratch + '\GlobalUsings.cs"'))
        if ($name -eq "vsFluid") { $lines += @("-win32icon:src/vsFluid/Assets/vsFluid.ico", "-resource:src/vsFluid/Assets/vsFluid.ico,vsFluid.ico", "-resource:Reference/mcp-tools.json,vsFluid.mcp-tools.json") }
        $lines += $references | ForEach-Object { '-r:"' + $_ + '"' }
        $lines += $sources | ForEach-Object { '"' + $_ + '"' }
        $rsp = "$scratch\$name.rsp"; $lines | Set-Content $rsp -Encoding UTF8
        & dotnet $compiler "@$rsp"; if ($LASTEXITCODE -ne 0) { throw "$name compilation failed" }
    }
    $shared = @(Get-ChildItem src\vsFluid.Core -Filter *.cs | ForEach-Object FullName)
    $browser = @(Get-ChildItem src\vsFluid -Filter *.cs | ForEach-Object FullName)
    $webRefs = @((Join-Path $WebView2Directory 'Microsoft.Web.WebView2.Core.dll'),(Join-Path $WebView2Directory 'Microsoft.Web.WebView2.Wpf.dll'))
    Compile 'vsFluid' ($shared + $browser) (@($desktopRefs.Values) + $webRefs) 'winexe'
    Compile 'vsFluid.Mcp' ($shared + @("$PWD\src\vsFluid.Mcp\Program.cs")) @($coreRefs.Values) 'exe'
    Compile 'CreateAppHost' @("$PWD\scripts\CreateAppHost.cs") (@($coreRefs.Values) + @(Join-Path $sdk 'Microsoft.NET.HostModel.dll')) 'exe'
    $runtime = '{"runtimeOptions":{"tfm":"net9.0","framework":{"name":"Microsoft.NETCore.App","version":"9.0.0"}}}'
    $runtime | Set-Content "$output\vsFluid.Mcp.runtimeconfig.json" -Encoding UTF8
    $runtime | Set-Content "$output\CreateAppHost.runtimeconfig.json" -Encoding UTF8
    '{"runtimeOptions":{"tfm":"net9.0","framework":{"name":"Microsoft.WindowsDesktop.App","version":"9.0.0"}}}' | Set-Content "$output\vsFluid.runtimeconfig.json" -Encoding UTF8
    Copy-Item (Join-Path $sdk 'Microsoft.NET.HostModel.dll') $output
    & dotnet "$output\CreateAppHost.dll" $hostTemplate "$output\vsFluid.exe" 'vsFluid.dll' 'gui' "$output\vsFluid.dll"
    if ($LASTEXITCODE -ne 0) { throw 'Browser app host generation failed' }
    & dotnet "$output\CreateAppHost.dll" $hostTemplate "$output\vsFluid.Mcp.exe" 'vsFluid.Mcp.dll' 'console'
    if ($LASTEXITCODE -ne 0) { throw 'Helper app host generation failed' }
    foreach ($name in @('Microsoft.Web.WebView2.Core.dll','Microsoft.Web.WebView2.Wpf.dll','WebView2Loader.dll')) { Copy-Item (Join-Path $WebView2Directory $name) $output }
    Copy-Item Reference\mcp-tools.json,Reference\defaults.json $output
    Write-Output "Local development build: $output\vsFluid.exe"
} finally { Pop-Location }




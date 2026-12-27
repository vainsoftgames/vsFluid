# Runs the dependency-free checks using the installed SDK compiler, without NuGet restore.
$ErrorActionPreference = 'Stop'
Push-Location (Split-Path $PSScriptRoot -Parent)
try {
    $dotnetRoot = Split-Path (Get-Command dotnet).Source -Parent
    $sdk = Get-ChildItem (Join-Path $dotnetRoot 'sdk') -Directory | Where-Object Name -Like '9.*' | Sort-Object { [version]$_.Name } -Descending | Select-Object -First 1
    $pack = Get-ChildItem (Join-Path $dotnetRoot 'packs\Microsoft.NETCore.App.Ref') -Directory | Where-Object Name -Like '9.*' | Sort-Object { [version]$_.Name } -Descending | Select-Object -First 1
    if (-not $sdk -or -not $pack) { throw '.NET 9 SDK and reference pack are required.' }
    $output = Join-Path $PWD 'artifacts\checks'
    New-Item -ItemType Directory -Force $output | Out-Null
    @('global using System;','global using System.Collections.Generic;','global using System.IO;','global using System.Linq;','global using System.Threading;','global using System.Threading.Tasks;','global using System.Text.Json;') | Set-Content (Join-Path $output 'GlobalUsings.cs') -Encoding UTF8
    $response = @('-nologo','-target:exe','-nullable:enable','-langversion:latest','-out:artifacts/checks/Tests.dll')
    $response += Get-ChildItem (Join-Path $pack.FullName 'ref\net9.0') -Filter *.dll | ForEach-Object { '-r:"' + $_.FullName + '"' }
    $response += @('artifacts/checks/GlobalUsings.cs','src/vsFluid.Core/Models.cs','src/vsFluid.Core/Protocol.cs','src/vsFluid/DemoDocuments.cs','tests/vsFluid.Tests/Program.cs')
    $response | Set-Content (Join-Path $output 'tests.rsp') -Encoding UTF8
    & dotnet (Join-Path $sdk.FullName 'Roslyn\bincore\csc.dll') '@artifacts/checks/tests.rsp'
    if ($LASTEXITCODE -ne 0) { throw 'Test compilation failed.' }
    '{"runtimeOptions":{"tfm":"net9.0","framework":{"name":"Microsoft.NETCore.App","version":"9.0.0"}}}' | Set-Content (Join-Path $output 'Tests.runtimeconfig.json') -Encoding UTF8
    & dotnet artifacts\checks\Tests.dll Reference\mcp-tools.json
    if ($LASTEXITCODE -ne 0) { throw 'Tests failed.' }
} finally { Pop-Location }

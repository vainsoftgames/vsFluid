param([ValidateSet('Debug','Release')][string]$Configuration = 'Release')
$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    $env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
    $env:DOTNET_CLI_HOME = Join-Path $PWD 'artifacts\dotnet'
    $env:NUGET_PACKAGES = Join-Path $PWD 'artifacts\packages'
    $env:NUGET_HTTP_CACHE_PATH = Join-Path $PWD 'artifacts\nuget-cache'
    $projects = @('src\vsFluid\vsFluid.csproj','src\vsFluid.Mcp\vsFluid.Mcp.csproj','tests\vsFluid.Tests\vsFluid.Tests.csproj')
    foreach ($project in $projects) {
        dotnet restore $project --configfile "$PWD\NuGet.Config" '-p:TargetPlatformMoniker=Windows,Version=7.0'
        if ($LASTEXITCODE -ne 0) { throw "Restore failed for $project" }
        dotnet build $project -c $Configuration --no-restore '-p:TargetPlatformMoniker=Windows,Version=7.0'
        if ($LASTEXITCODE -ne 0) { throw "Build failed for $project" }
    }
    dotnet "tests\vsFluid.Tests\bin\$Configuration\net9.0\vsFluid.Tests.dll" "$PWD\Reference\mcp-tools.json"
    if ($LASTEXITCODE -ne 0) { throw 'Tests failed' }
    $output = Join-Path $PWD 'artifacts\app'
    New-Item -ItemType Directory -Force $output | Out-Null
    dotnet publish src\vsFluid\vsFluid.csproj -c $Configuration --no-restore --no-self-contained -o $output '-p:TargetPlatformMoniker=Windows,Version=7.0'
    if ($LASTEXITCODE -ne 0) { throw 'Browser publish failed' }
    dotnet publish src\vsFluid.Mcp\vsFluid.Mcp.csproj -c $Configuration --no-restore --no-self-contained -o $output '-p:TargetPlatformMoniker=Windows,Version=7.0'
    if ($LASTEXITCODE -ne 0) { throw 'Helper publish failed' }
    Write-Output "Built: $output\vsFluid.exe"
} finally { Pop-Location }

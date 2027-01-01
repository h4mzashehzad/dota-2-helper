# Developer launcher. Prefer a private SDK when present, otherwise use the installed .NET CLI.
$ErrorActionPreference = 'Stop'
$cli = Join-Path $env:LOCALAPPDATA 'Dota2HelperDev\dotnet\dotnet.exe'
if (-not (Test-Path -LiteralPath $cli)) { $cli = (Get-Command dotnet.exe).Source }
$project = Join-Path $PSScriptRoot 'apps\windows\Helper.csproj'
& $cli run --project $project --configuration Release -- @args
exit $LASTEXITCODE

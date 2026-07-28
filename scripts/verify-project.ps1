$ErrorActionPreference = "Stop"

$solution = Join-Path $PSScriptRoot "..\StockMarketData.sln"

dotnet restore $solution --force-evaluate
dotnet build $solution --no-restore
dotnet list $solution package --include-transitive --vulnerable

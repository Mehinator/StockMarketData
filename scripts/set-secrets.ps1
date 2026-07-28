param(
    [Parameter(Mandatory = $true)]
    [string]$Token
)

$ErrorActionPreference = "Stop"

$workerProject = Join-Path $PSScriptRoot "..\src\StockMarketData.Worker\StockMarketData.Worker.csproj"
$apiProject = Join-Path $PSScriptRoot "..\src\StockMarketData.Api\StockMarketData.Api.csproj"

dotnet user-secrets set "MarketDataProvider:Token" $Token --project $workerProject
dotnet user-secrets set "MarketDataProvider:Token" $Token --project $apiProject

Write-Host "Token was stored in User Secrets for Worker and Api."

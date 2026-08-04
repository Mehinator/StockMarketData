param(
    [Parameter(Mandatory = $true)]
    [string]$Token
)

$ErrorActionPreference = "Stop"

$workerProject = Join-Path $PSScriptRoot "..\src\StockMarketData.Worker\StockMarketData.Worker.csproj"

# Api و Worker عمداً UserSecretsId مشترک دارند.
dotnet user-secrets set "MarketDataProvider:Token" $Token --project $workerProject

Write-Host "Token was stored in the shared User Secrets store for Api and Worker."

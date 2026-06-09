$ErrorActionPreference = "Stop"

if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    Write-Error "dotnet is required but was not found in PATH."
}

if (-not $env:TRACE_HUB_TOKEN) {
    $env:TRACE_HUB_TOKEN = "local-dev-token"
}

if (-not $env:TRACE_HUB_PORT) {
    $env:TRACE_HUB_PORT = "5057"
}

Write-Host "Starting Agent Trace Hub on http://localhost:$($env:TRACE_HUB_PORT)"
dotnet run --project .\src\TraceHub.Api\TraceHub.Api.csproj


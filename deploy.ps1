# Builds the frontend and backend and uploads them to Azure App Service.
# Usage (from the repo root):  .\deploy.ps1 -App <app-name>
# Needs: Node.js, .NET 9 SDK, Azure CLI (az login done once). Setup steps are in DEPLOY.md.

param(
    [Parameter(Mandatory = $true)][string]$App,
    [string]$Group = "sportmatch-rg"
)

$ErrorActionPreference = "Stop"
$root = $PSScriptRoot

function Check($step) {
    if ($LASTEXITCODE -ne 0) { throw "$step failed (exit code $LASTEXITCODE)" }
}

Write-Host "1/4 Building the frontend..." -ForegroundColor Cyan
Push-Location "$root\Frontend"
try {
    npm ci;        Check "npm ci"
    npm run build; Check "npm run build"
}
finally { Pop-Location }

Write-Host "2/4 Copying the frontend into SportMatch.API\wwwroot..." -ForegroundColor Cyan
$wwwroot = "$root\SportMatch.API\wwwroot"
if (Test-Path $wwwroot) { Remove-Item $wwwroot -Recurse -Force }
Copy-Item "$root\Frontend\dist" $wwwroot -Recurse

Write-Host "3/4 Publishing the backend..." -ForegroundColor Cyan
$publish = "$root\publish"
if (Test-Path $publish) { Remove-Item $publish -Recurse -Force }
dotnet publish "$root\SportMatch.API" -c Release -o $publish; Check "dotnet publish"

# tar.exe (built into Windows 10+) writes / in paths; Compress-Archive in Windows PowerShell
# writes \ and then Linux on Azure can't find the files
$zip = "$root\sportmatch.zip"
if (Test-Path $zip) { Remove-Item $zip -Force }
Push-Location $publish
try {
    $items = Get-ChildItem -Name
    tar.exe -a -c -f $zip @items; Check "zip"
}
finally { Pop-Location }

# wwwroot is only needed inside the zip; removed so local `dotnet run` and tests stay as before
Remove-Item $wwwroot -Recurse -Force

Write-Host "4/4 Uploading to Azure ($App)..." -ForegroundColor Cyan
az webapp deploy --resource-group $Group --name $App --src-path $zip --type zip; Check "az webapp deploy"

Write-Host "Done: https://$App.azurewebsites.net" -ForegroundColor Green

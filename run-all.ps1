<#
.SYNOPSIS
    Khoi dong PetCareHub.Api (cong 5201) va PetCareHub.AppWeb (cong 5202).
.DESCRIPTION
    Script PowerShell 5.1+ de build va khoi chay dong thoi RESTful API va App_Web MVC.
    Mac dinh mo 2 cua so PowerShell rieng biet. Su dung -Background de chay dang PowerShell Jobs.
#>
param(
    [switch]$Background,
    [switch]$NoBuild
)

$ErrorActionPreference = "Stop"
$RootDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$SolutionPath = Join-Path $RootDir "PetCareHub.slnx"
$ApiProj = Join-Path $RootDir "PetCareHub.Api\PetCareHub.Api.csproj"
$WebProj = Join-Path $RootDir "PetCareHub.AppWeb\PetCareHub.AppWeb.csproj"

Write-Host "==================================================" -ForegroundColor Cyan
Write-Host "  PETCARE HUB - KHOI DONG HE THONG (.NET 10)      " -ForegroundColor Cyan
Write-Host "==================================================" -ForegroundColor Cyan

if (-not $NoBuild) {
    Write-Host "[1/3] Dang build solution PetCareHub.slnx..." -ForegroundColor Yellow
    dotnet build $SolutionPath
    if ($LASTEXITCODE -ne 0) {
        Write-Error "Build that bai! Vui long kiem tra lai ma nguon."
        exit 1
    }
}

if ($Background) {
    Write-Host "[2/3] Dang khoi dong PetCareHub.Api (http://localhost:5201)..." -ForegroundColor Green
    $apiJob = Start-Job -Name "PetCareHub.Api" -ScriptBlock {
        param($proj)
        dotnet run --project $proj --no-build --urls "http://localhost:5201"
    } -ArgumentList $ApiProj

    Start-Sleep -Seconds 3

    Write-Host "[3/3] Dang khoi dong PetCareHub.AppWeb (http://localhost:5202)..." -ForegroundColor Green
    $webJob = Start-Job -Name "PetCareHub.AppWeb" -ScriptBlock {
        param($proj)
        dotnet run --project $proj --no-build --urls "http://localhost:5202"
    } -ArgumentList $WebProj

    Write-Host ""
    Write-Host "He thong dang chay duoi dang PowerShell Jobs:" -ForegroundColor Cyan
    Write-Host "  - RESTful API : http://localhost:5201" -ForegroundColor White
    Write-Host "  - Swagger UI  : http://localhost:5201/swagger" -ForegroundColor White
    Write-Host "  - App_Web MVC : http://localhost:5202" -ForegroundColor White
    Write-Host "  - Health Check: http://localhost:5201/api/health" -ForegroundColor White
    Write-Host ""
    Write-Host "De xem log: Receive-Job -Name PetCareHub.Api; Receive-Job -Name PetCareHub.AppWeb" -ForegroundColor DarkGray
    Write-Host "De dung tat ca: Stop-Job -Name PetCareHub.Api,PetCareHub.AppWeb; Remove-Job -Name PetCareHub.Api,PetCareHub.AppWeb" -ForegroundColor DarkGray
}
else {
    Write-Host "[2/3] Dang mo cua so PetCareHub.Api (http://localhost:5201)..." -ForegroundColor Green
    $apiCmd = "`$Host.UI.RawUI.WindowTitle = 'PetCareHub.Api (5201)'; dotnet run --project '$ApiProj' --no-build --urls 'http://localhost:5201'"
    Start-Process powershell -ArgumentList "-NoExit", "-Command", $apiCmd

    Start-Sleep -Seconds 3

    Write-Host "[3/3] Dang mo cua so PetCareHub.AppWeb (http://localhost:5202)..." -ForegroundColor Green
    $webCmd = "`$Host.UI.RawUI.WindowTitle = 'PetCareHub.AppWeb (5202)'; dotnet run --project '$WebProj' --no-build --urls 'http://localhost:5202'"
    Start-Process powershell -ArgumentList "-NoExit", "-Command", $webCmd

    Write-Host ""
    Write-Host "==================================================" -ForegroundColor Green
    Write-Host "  HE THONG DA SAN SANG!                           " -ForegroundColor Green
    Write-Host "  - App_Web (Giao dien chinh): http://localhost:5202" -ForegroundColor White
    Write-Host "  - RESTful API              : http://localhost:5201" -ForegroundColor White
    Write-Host "  - Swagger API Docs         : http://localhost:5201/swagger" -ForegroundColor White
    Write-Host "  - API Health Check         : http://localhost:5201/api/health" -ForegroundColor White
    Write-Host "==================================================" -ForegroundColor Green
}

$ErrorActionPreference = "Stop"

function Step($cmd) {
    Write-Host "> $cmd" -ForegroundColor Cyan
    Invoke-Expression $cmd
    if ($LASTEXITCODE -ne 0) { throw "Falhou: $cmd" }
}

Write-Host "== Nexus passo 4: banco de dados SQLite ==" -ForegroundColor Green
if (-not (Test-Path "src/Nexus.Core")) { throw "Execute este script na pasta raiz do projeto (onde esta a pasta src)." }

# --force: cria o csproj mesmo com os arquivos .cs ja extraidos na pasta
Step "dotnet new classlib -n Nexus.Infrastructure -o src/Nexus.Infrastructure --force"
Remove-Item "src/Nexus.Infrastructure/Class1.cs" -ErrorAction SilentlyContinue

Step "dotnet add src/Nexus.Infrastructure reference src/Nexus.Core"
Step "dotnet add src/Nexus.Infrastructure package Microsoft.EntityFrameworkCore.Sqlite"
Step "dotnet add src/Nexus.Desktop reference src/Nexus.Infrastructure"
Step "dotnet add tests/Nexus.Tests reference src/Nexus.Infrastructure"
Step "dotnet sln add src/Nexus.Infrastructure/Nexus.Infrastructure.csproj"

Step "dotnet build"
Step "dotnet test --no-build"

Write-Host ""
Write-Host "Pronto! Abra o programa:  dotnet run --project src/Nexus.Desktop" -ForegroundColor Green

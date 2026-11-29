$ErrorActionPreference = "Stop"

function Step($cmd) {
    Write-Host "> $cmd" -ForegroundColor Cyan
    Invoke-Expression $cmd
    if ($LASTEXITCODE -ne 0) { throw "Falhou: $cmd" }
}

Write-Host "== Nexus: preparando solucao ==" -ForegroundColor Green
if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    throw "dotnet nao encontrado. Instale o .NET SDK e reabra o terminal."
}
Step "dotnet --version"
Step "dotnet new install Avalonia.Templates"

Step "dotnet new sln -n Nexus"
Step "dotnet new classlib -n Nexus.Core -o src/Nexus.Core"
Step "dotnet new classlib -n Nexus.Discovery -o src/Nexus.Discovery"
Step "dotnet new avalonia.app -n Nexus.Desktop -o src/Nexus.Desktop"
Step "dotnet new xunit -n Nexus.Tests -o tests/Nexus.Tests"
Step "dotnet new gitignore"

Remove-Item "src/Nexus.Core/Class1.cs","src/Nexus.Discovery/Class1.cs","tests/Nexus.Tests/UnitTest1.cs" -ErrorAction SilentlyContinue

# copia o codigo inicial por cima dos projetos criados
Copy-Item -Path "scaffold\*" -Destination "." -Recurse -Force
Remove-Item "scaffold" -Recurse -Force

Step "dotnet add src/Nexus.Discovery reference src/Nexus.Core"
Step "dotnet add src/Nexus.Desktop reference src/Nexus.Core src/Nexus.Discovery"
Step "dotnet add tests/Nexus.Tests reference src/Nexus.Core src/Nexus.Discovery"

Get-ChildItem -Recurse -Filter *.csproj | ForEach-Object {
    Step "dotnet sln add `"$($_.FullName)`""
}

Step "dotnet build"
Step "dotnet test --no-build"

if (Get-Command git -ErrorAction SilentlyContinue) {
    git init | Out-Null
    git add -A
    git commit -m "Fase 0: estrutura inicial do Nexus" | Out-Null
}

Write-Host ""
Write-Host "Pronto! Para abrir o programa:  dotnet run --project src/Nexus.Desktop" -ForegroundColor Green

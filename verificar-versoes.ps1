# Confere se todos os projetos estao em net10.0 e se os pacotes da Microsoft (EF Core, SQLite) sao 10.x.
$bad = 0
Write-Host "== Verificando versoes (.NET 10) ==" -ForegroundColor Green
Write-Host ("SDK instalado: " + (dotnet --version))

Get-ChildItem -Recurse -Filter *.csproj |
    Where-Object { $_.FullName -notmatch '[\\/](bin|obj)[\\/]' } |
    ForEach-Object {
        [xml]$xml = Get-Content $_.FullName
        $tfm = (@($xml.Project.PropertyGroup.TargetFramework) | Where-Object { $_ }) -join ","
        if ($tfm -match '^net10\.0') { $mark = "OK  " } else { $mark = "ERRO"; $bad++ }
        Write-Host ("{0} {1}  ->  {2}" -f $mark, $_.Name, $tfm)

        foreach ($pr in @($xml.Project.ItemGroup.PackageReference)) {
            if ($null -eq $pr -or -not $pr.Include) { continue }
            if ($pr.Include -match '^Microsoft\.(EntityFrameworkCore|Data\.Sqlite|Extensions)') {
                if ("$($pr.Version)" -match '^10\.') { $m = "OK  " } else { $m = "ERRO"; $bad++ }
                Write-Host ("     {0} {1} {2}" -f $m, $pr.Include, $pr.Version)
            }
        }
    }

if ($bad -gt 0) {
    Write-Host ""
    Write-Host "Foram encontradas $bad incompatibilidades. Para fixar o EF Core na linha 10:" -ForegroundColor Yellow
    Write-Host '  dotnet add src/Nexus.Infrastructure package Microsoft.EntityFrameworkCore.Sqlite --version "10.*"'
    exit 1
}
Write-Host "Tudo na linha net10.0 / 10.x." -ForegroundColor Green

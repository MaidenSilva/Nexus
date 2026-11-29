# Nexus - Inicio rapido (Fase 0)

## 1) Instalar uma vez (PowerShell)
    winget install Microsoft.DotNet.SDK.10
    winget install Git.Git
    winget install Microsoft.VisualStudioCode      (depois instale a extensao "C# Dev Kit")
Feche e abra o terminal depois de instalar.

## 2) Criar o projeto
1. Extraia este zip, por exemplo em C:\Dev\Nexus-start
2. Abra o PowerShell DENTRO dessa pasta e rode:
       powershell -ExecutionPolicy Bypass -File .\setup.ps1
   O script cria a solucao, os projetos, copia o codigo, compila e roda os testes.

## 3) Executar
       dotnet run --project src/Nexus.Desktop

## Se algo falhar
Copie a mensagem de erro completa e me envie. No inicio de um novo chat, anexe docs/ESTADO.md.

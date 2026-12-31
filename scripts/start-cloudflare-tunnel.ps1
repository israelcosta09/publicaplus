<#
.SYNOPSIS
    Starts a temporary Cloudflare Quick Tunnel (*.trycloudflare.com) exposing
    Publica+ (Frontend + API Gateway + Keycloak OIDC) over a single HTTPS URL.

.EXAMPLE
    .\scripts\start-cloudflare-tunnel.ps1
#>

$ErrorActionPreference = "Stop"

Write-Host "Iniciando Cloudflare Quick Tunnel para Publica+ (http://localhost:5173)..." -ForegroundColor Cyan
Write-Host "Certifique-se de que o AppHost (.NET Aspire) e o frontend Vite (porta 5173) estejam rodando." -ForegroundColor Yellow

$cloudflared = Get-Command cloudflared -ErrorAction SilentlyContinue
if ($null -ne $cloudflared) {
    & cloudflared tunnel --url http://localhost:5173
} else {
    Write-Host "CLI 'cloudflared' não encontrada no PATH; usando container Docker cloudflare/cloudflared:latest..." -ForegroundColor DarkCyan
    & docker run --rm --add-host=host.docker.internal:host-gateway cloudflare/cloudflared:latest tunnel --url http://host.docker.internal:5173
}

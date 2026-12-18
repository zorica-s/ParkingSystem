# Creates all secrets for local development and saves them in .NET user secrets
# (outside the repository). Run from the project root:
#
#   powershell -ExecutionPolicy Bypass -File scripts\setup-secrets.ps1
#
# API keys between the services are created again on every run (all four together).
# The JWT key and the bank card keys are created only if they don't exist yet,
# because changing them would make existing tokens and saved cards unusable.

$ErrorActionPreference = "Stop"
$root = Split-Path $PSScriptRoot -Parent
$parking = Join-Path $root "Parking.Api"
$psp = Join-Path $root "Psp.Api"
$bank = Join-Path $root "Bank.Api"

function New-Key {
    $bytes = New-Object byte[] 32
    (New-Object System.Security.Cryptography.RNGCryptoServiceProvider).GetBytes($bytes)
    return [Convert]::ToBase64String($bytes)
}

# Same as ApiKeyHasher.Hash in the projects: SHA-256, uppercase hex.
function Get-Hash($value) {
    $sha = [System.Security.Cryptography.SHA256]::Create()
    $hash = $sha.ComputeHash([System.Text.Encoding]::UTF8.GetBytes($value))
    return ([BitConverter]::ToString($hash)).Replace("-", "")
}

function Set-Secret($project, $name, $value) {
    dotnet user-secrets set $name $value --project $project | Out-Null
}

function Test-Secret($project, $name) {
    $list = dotnet user-secrets list --project $project
    return [bool]($list | Where-Object { $_ -like "$name = *" })
}

foreach ($project in @($parking, $psp, $bank)) {
    dotnet user-secrets init --project $project | Out-Null
}

# Keys that must not change once they exist.
if (-not (Test-Secret $parking "Jwt:Key")) { Set-Secret $parking "Jwt:Key" (New-Key) }
if (-not (Test-Secret $bank "Jwt:Key")) { Set-Secret $bank "Jwt:Key" (New-Key) }   # bank mobile app login
foreach ($name in @("Bank:CardEncryptionKey", "Bank:CardHashKey", "Bank:CvvKey")) {
    if (-not (Test-Secret $bank $name)) { Set-Secret $bank $name (New-Key) }
}

# API keys, one per direction (see docs/01-system-design.md, 1.3).
$parkingToPsp = New-Key
$pspToParking = New-Key
$pspToBank = New-Key
$bankToPsp = New-Key

# Parking -> PSP
Set-Secret $parking "Psp:ApiKey" $parkingToPsp
Set-Secret $psp "Clients:0:ApiKeyHash" (Get-Hash $parkingToPsp)

# PSP -> Parking (payment status)
Set-Secret $psp "Clients:0:CallbackKey" $pspToParking
Set-Secret $parking "Psp:CallbackKeyHash" (Get-Hash $pspToParking)

# PSP -> Bank
Set-Secret $psp "Bank:ApiKey" $pspToBank
Set-Secret $bank "Merchants:0:ApiKeyHash" (Get-Hash $pspToBank)

# Bank -> PSP (payment result)
Set-Secret $bank "Psp:CallbackApiKey" $bankToPsp
Set-Secret $psp "Bank:CallbackKeyHash" (Get-Hash $bankToPsp)

Write-Host "Secrets are set. Restart the services so they pick up the new keys."

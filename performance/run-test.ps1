# Performance test: starts the three services on separate databases (*_Perf), runs Locust and checks the result.
#
#   powershell -ExecutionPolicy Bypass -File performance\run-test.ps1
#   ... -Users 500        fewer users
#   ... -SharedCard       all users pay with the same card, which has money for only 1000 parkings
#   ... -SkipBuild        the code and the databases have not changed since the last run
#
# Stop the services first if they are running (the same ports are used).

param([int]$Users = 2000, [switch]$SharedCard, [switch]$SkipBuild, [int]$Workers = 4)

$ErrorActionPreference = "Stop"
$root = Split-Path $PSScriptRoot -Parent
$results = Join-Path $PSScriptRoot "results"
$python = Join-Path $PSScriptRoot ".venv\Scripts\python.exe"
$locust = Join-Path $PSScriptRoot ".venv\Scripts\locust.exe"
$ports = [ordered]@{ Parking = 7174; Psp = 7175; Bank = 7176 }
New-Item -ItemType Directory -Force $results | Out-Null

function Test-Port($port) {
    $client = New-Object System.Net.Sockets.TcpClient
    try { $client.Connect("localhost", $port); return $true } catch { return $false } finally { $client.Dispose() }
}

if ($Users -gt 2000 -or $Users % $Workers -ne 0) {
    throw "Users: at most 2000, and it has to be divisible by the number of workers ($Workers)."
}

foreach ($port in $ports.Values) {
    if (Test-Port $port) {
        throw "Port $port is in use. Stop the running services first."
    }
}

function Get-ConnectionString($name) {
    return "Server=localhost;Database=${name}Db_Perf;Trusted_Connection=True;TrustServerCertificate=True;Max Pool Size=100"
}

function Remove-TestData {
    sqlcmd -S localhost -E -I -b -i "$PSScriptRoot\clean.sql"
    if ($LASTEXITCODE -ne 0) { throw "Old test data was not deleted." }
}

Write-Host "$(Get-Date -Format HH:mm:ss) 1. Build and databases"
if (-not $SkipBuild) {
    dotnet build "$root\ParkingSystem.slnx" -c Release -v q --nologo | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "Build failed." }
    foreach ($name in $ports.Keys) {
        dotnet ef database update --no-build --configuration Release --project "$root\$name.Api" --connection (Get-ConnectionString $name) | Out-Null
        if ($LASTEXITCODE -ne 0) { throw "Database ${name}Db_Perf was not created." }
    }
}
Remove-TestData

# Settings only for the services started here.
$env:ASPNETCORE_ENVIRONMENT = "Development"
$env:Logging__LogLevel__Default = "Warning"
$env:RateLimit__LoginPerMinute = "1000000"      # all test users come from one IP address
$env:PerformanceTest__CardsFile = "$PSScriptRoot\cards.csv"
$env:SHARED_CARD = if ($SharedCard) { "1" } else { "0" }
foreach ($name in $ports.Keys) {
    Set-Item "env:ConnectionStrings__${name}Db" (Get-ConnectionString $name)
}

$processes = @()
try {
    Write-Host "$(Get-Date -Format HH:mm:ss) 2. Start the services"
    foreach ($name in $ports.Keys) {
        $processes += Start-Process "$root\$name.Api\bin\Release\net10.0\$name.Api.exe" `
            -ArgumentList "--urls", "https://localhost:$($ports[$name])" -WorkingDirectory "$root\$name.Api" `
            -RedirectStandardOutput "$results\$name.log" -RedirectStandardError "$results\$name.err.log" -PassThru -WindowStyle Hidden
    }
    foreach ($port in $ports.Values) {
        for ($i = 0; -not (Test-Port $port); $i++) {
            if ($i -gt 60) { throw "The service on port $port didn't start, see performance\results." }
            Start-Sleep -Seconds 1
        }
    }

    # Windows has about 16000 ports for new connections and one test uses more than 6000 of them.
    # A used port is free again after 2 minutes, so a new test waits if the last one was just now.
    while (@([System.Net.NetworkInformation.IPGlobalProperties]::GetIPGlobalProperties().GetActiveTcpConnections() |
            Where-Object { $_.State -eq "TimeWait" }).Count -gt 5000) {
        Write-Host "   waiting for free ports..."
        Start-Sleep -Seconds 10
    }

    Write-Host "$(Get-Date -Format HH:mm:ss) 3. $Users users, $Workers Locust workers"
    $report = if ($SharedCard) { "shared-card-$Users" } else { "users-$Users" }
    # Locust writes messages to stderr, which is not an error.
    $ErrorActionPreference = "Continue"
    $env:PYTHONWARNINGS = "ignore"

    & $python "$PSScriptRoot\prepare.py"
    if ($LASTEXITCODE -ne 0) { throw "The test users were not registered." }

    # The first requests after the start are always slow, so 20 users buy first and are not measured.
    $env:LOCUST_WORKERS = 1
    & $locust -f "$PSScriptRoot\locustfile.py" --headless -u 20 -r 100 --only-summary 2>&1 | Out-Null
    Remove-TestData

    $env:LOCUST_WORKERS = $Workers
    for ($i = 1; $i -le $Workers; $i++) {
        $processes += Start-Process $locust -ArgumentList "-f", "`"$PSScriptRoot\locustfile.py`"", "--worker" `
            -RedirectStandardOutput "$results\worker$i.log" -RedirectStandardError "$results\worker$i.err.log" -PassThru -WindowStyle Hidden
    }
    & $locust -f "$PSScriptRoot\locustfile.py" --headless --master --expect-workers $Workers -u $Users -r 200 --only-summary --html "$results\$report.html"
    $ErrorActionPreference = "Stop"

    Write-Host "$(Get-Date -Format HH:mm:ss) 4. Check the databases"
    Start-Sleep -Seconds 3
    sqlcmd -S localhost -E -W -i "$PSScriptRoot\check.sql"
}
finally {
    $processes | Where-Object { -not $_.HasExited } | Stop-Process -Force
    # So that services started later from the same terminal don't use the test settings.
    Remove-Item env:ConnectionStrings__*, env:RateLimit__LoginPerMinute, env:PerformanceTest__CardsFile, env:Logging__LogLevel__Default
}

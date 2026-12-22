# Run once: creates the database, sets the demo passwords and builds both applications.
#   powershell -ExecutionPolicy Bypass -File setup.ps1
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot

function Assert-Success($message) {
    if ($LASTEXITCODE -ne 0) { throw $message }
}

foreach ($tool in 'dotnet', 'sqllocaldb') {
    if (-not (Get-Command $tool -ErrorAction SilentlyContinue)) {
        throw "$tool was not found. In Visual Studio Installer, add 'ASP.NET and web development' and 'Data storage and processing'."
    }
}

Write-Host '1/4 Building'
dotnet build LostLink.sln --nologo
Assert-Success 'The build failed. See the messages above.'

Write-Host '2/4 Creating the database'
sqllocaldb start MSSQLLocalDB
Assert-Success 'SQL Server LocalDB did not start.'
$script = Get-Content Database/Setup.sql -Raw -Encoding UTF8
$connection = New-Object System.Data.SqlClient.SqlConnection 'Server=(localdb)\MSSQLLocalDB;Integrated Security=true;Connect Timeout=60'
$connection.Open()
try {
    foreach ($batch in [regex]::Split($script, '(?m)^\s*GO\s*$')) {
        if ($batch.Trim()) {
            $command = $connection.CreateCommand()
            $command.CommandText = $batch
            [void]$command.ExecuteNonQuery()
        }
    }
}
finally { $connection.Close() }

Write-Host '3/4 Setting the demo passwords'
do { $password = Read-Host 'Choose one password for the three demo accounts (10 to 128 characters)' }
until ($password.Length -ge 10 -and $password.Length -le 128)
$env:LOSTLINK_DEMO_PASSWORD = $password
try {
    foreach ($account in 'campus-admin', 'campus-student', 'campus-finder') {
        dotnet run --project LostLink.Web --no-build -- --set-demo-password $account
        Assert-Success "Could not set the password for $account."
    }
}
finally { Remove-Item Env:LOSTLINK_DEMO_PASSWORD }

Write-Host '4/4 Trusting the local HTTPS certificate (choose Yes if Windows asks)'
dotnet dev-certs https --trust
Assert-Success 'The certificate is not trusted, so the remote application cannot reach the Web API.'

Write-Host 'Done. Run start.ps1, or open LostLink.sln in Visual Studio.'

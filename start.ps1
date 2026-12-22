# Starts both applications, each in its own window. Close the windows to stop them.
#   powershell -ExecutionPolicy Bypass -File start.ps1
foreach ($project in 'LostLink.Web', 'LostLink.Remote') {
    Start-Process dotnet -ArgumentList 'run', '--project', $project -WorkingDirectory $PSScriptRoot
}
Start-Sleep -Seconds 12
Start-Process 'https://localhost:7165'
Start-Process 'https://localhost:7265'

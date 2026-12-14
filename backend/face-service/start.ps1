$ErrorActionPreference = 'Stop'
$serviceRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
$pythonExe = Join-Path $serviceRoot '.venv\Scripts\python.exe'
if (-not (Test-Path $pythonExe)) { throw 'Run setup.ps1 first.' }
Push-Location $serviceRoot
try { & $pythonExe -m uvicorn app:app --host 127.0.0.1 --port 7210 }
finally { Pop-Location }

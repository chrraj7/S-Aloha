<#
.SYNOPSIS
  Installs the S-Aloha inventory agent on Windows x64 (CFG-63).
.DESCRIPTION
  To run in PowerShell as administrator, from the folder that contains saloha-agent.exe:
    .\install.ps1 -Server https://saloha.example.org -Token sae_... [-CaFile C:\path\ca.pem]
  The "SAlohaAgent" service runs under LocalService. Its configuration and its identity
  (encrypted by the machine's DPAPI) are in %ProgramData%\S-Aloha\Agent, readable only by
  administrators, SYSTEM and LocalService; the enrolment token is cleared from the
  configuration as soon as enrolment succeeds.
  To uninstall: sc.exe stop SAlohaAgent; sc.exe delete SAlohaAgent, then delete
  %ProgramFiles%\S-Aloha\Agent and %ProgramData%\S-Aloha\Agent.
#>
param(
  [Parameter(Mandatory)][string]$Server,
  [Parameter(Mandatory)][string]$Token,
  [string]$CaFile
)
$ErrorActionPreference = 'Stop'

$principal = [Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()
if (-not $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) { throw 'Run as administrator.' }
if (-not $Server.StartsWith('https://')) { throw "S-Aloha HTTPS address required: the agent refuses http://." }
if ($CaFile -and -not (Test-Path $CaFile)) { throw "Authority not found: $CaFile" }

$name = 'SAlohaAgent'
$bin = Join-Path $env:ProgramFiles 'S-Aloha\Agent'
$data = Join-Path $env:ProgramData 'S-Aloha\Agent'
$exe = Join-Path $bin 'saloha-agent.exe'

if (Get-Service $name -ErrorAction SilentlyContinue) {
  Stop-Service $name -ErrorAction SilentlyContinue
  sc.exe delete $name | Out-Null
  Start-Sleep -Seconds 2
}

New-Item -ItemType Directory -Force -Path $bin, $data | Out-Null
Copy-Item (Join-Path $PSScriptRoot 'saloha-agent.exe') $exe -Force

# Data: inheritance cut; Administrators and SYSTEM with full control, LocalService with modify.
icacls $data /inheritance:r /grant:r '*S-1-5-32-544:(OI)(CI)F' '*S-1-5-18:(OI)(CI)F' '*S-1-5-19:(OI)(CI)M' | Out-Null

$config = [ordered]@{ server = $Server; enrollmentToken = $Token }
if ($CaFile) {
  $ca = Join-Path $data 'ca.pem'
  Copy-Item $CaFile $ca -Force
  $config.caFile = $ca
}
$config | ConvertTo-Json | Set-Content -Encoding UTF8 -Path (Join-Path $data 'agent.json')

# Event log source (Application), created here: LocalService cannot do it.
if (-not [Diagnostics.EventLog]::SourceExists('saloha-agent')) { [Diagnostics.EventLog]::CreateEventSource('saloha-agent', 'Application') }

sc.exe create $name binPath= "`"$exe`" run" start= delayed-auto obj= 'NT AUTHORITY\LocalService' DisplayName= "S-Aloha inventory agent" | Out-Null
sc.exe description $name "Envoie l'inventaire du poste à S-Aloha (aucune donnée d'utilisateur)." | Out-Null
sc.exe failure $name reset= 86400 actions= restart/60000/restart/60000/restart/300000 | Out-Null
Start-Service $name

Write-Host "Inventory agent installed and started. Log: Event Viewer, Application, source saloha-agent."

<#
.SYNOPSIS
  Installe l'agent d'inventaire S-Aloha sous Windows x64 (CFG-63).
.DESCRIPTION
  À lancer dans PowerShell en administrateur, depuis le dossier qui contient saloha-agent.exe :
    .\install.ps1 -Server https://saloha.exemple.org -Token sae_... [-CaFile C:\chemin\ca.pem]
  Le service « SAlohaAgent » tourne sous LocalService. Sa configuration et son identité
  (chiffrée par DPAPI de la machine) sont dans %ProgramData%\S-Aloha\Agent, lisibles des seuls
  administrateurs, de SYSTEM et de LocalService ; le jeton d'enrôlement est effacé de la
  configuration dès l'enrôlement réussi.
  Désinstaller : sc.exe stop SAlohaAgent ; sc.exe delete SAlohaAgent, puis supprimer
  %ProgramFiles%\S-Aloha\Agent et %ProgramData%\S-Aloha\Agent.
#>
param(
  [Parameter(Mandatory)][string]$Server,
  [Parameter(Mandatory)][string]$Token,
  [string]$CaFile
)
$ErrorActionPreference = 'Stop'

$principal = [Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()
if (-not $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) { throw 'À lancer en administrateur.' }
if (-not $Server.StartsWith('https://')) { throw "Adresse HTTPS de S-Aloha requise : l'agent refuse http://." }
if ($CaFile -and -not (Test-Path $CaFile)) { throw "Autorité introuvable : $CaFile" }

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

# Données : héritage coupé ; Administrateurs et SYSTEM en contrôle total, LocalService en modification.
icacls $data /inheritance:r /grant:r '*S-1-5-32-544:(OI)(CI)F' '*S-1-5-18:(OI)(CI)F' '*S-1-5-19:(OI)(CI)M' | Out-Null

$config = [ordered]@{ server = $Server; enrollmentToken = $Token }
if ($CaFile) {
  $ca = Join-Path $data 'ca.pem'
  Copy-Item $CaFile $ca -Force
  $config.caFile = $ca
}
$config | ConvertTo-Json | Set-Content -Encoding UTF8 -Path (Join-Path $data 'agent.json')

# Source du journal des événements (Application), créée ici : LocalService ne le peut pas.
if (-not [Diagnostics.EventLog]::SourceExists('saloha-agent')) { [Diagnostics.EventLog]::CreateEventSource('saloha-agent', 'Application') }

sc.exe create $name binPath= "`"$exe`" run" start= delayed-auto obj= 'NT AUTHORITY\LocalService' DisplayName= "Agent d'inventaire S-Aloha" | Out-Null
sc.exe description $name "Envoie l'inventaire du poste à S-Aloha (aucune donnée d'utilisateur)." | Out-Null
sc.exe failure $name reset= 86400 actions= restart/60000/restart/60000/restart/300000 | Out-Null
Start-Service $name

Write-Host "Agent d'inventaire installé et démarré. Journal : Observateur d'événements, Application, source saloha-agent."

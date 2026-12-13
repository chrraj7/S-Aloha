### Ajouté

- **Inventory agent**: a light service for Windows x64 and Linux x64 workstations that
  agentless discovery does not query. Enrolled with a perimeter token (erased afterwards), it
  sends the workstation's inventory (system, vendor, model, serial number, interfaces,
  software, services) to the staging area, at startup then at the perimeter's interval, over
  HTTPS only, on the organisation's network; no user data.
  `saloha-agent inventory` shows what would be sent. Installation scripts provided
  (Windows service under `LocalService`, hardened systemd unit); full documentation in
  the reference, “Inventory agent” page (CFG-63).

# 2026-12-12 — English edition: inventory agent in English

- **What**: the inventory agent (`agent/SAloha.Agent`) was left out of the API messages batch (batch 2): its log
  lines, configuration errors, API failure reasons and command-line messages are now in English (“Report submitted
  (n software, n services); next in x h”, “Enrolment token refused…”, “The agent only talks HTTPS…”). The
  installation scripts (`install.sh`, `install.ps1`), the systemd unit and Windows service names and the README
  attached to the archives follow. The DPAPI entropy constant of the identity store is kept as it is: changing it
  would make the identities already stored on workstations unreadable.
- **Why**: found while translating the inventory agent page (batch 6d), which quotes these messages.
- **Tests**: agent 18/18 (two assertions follow the English messages).

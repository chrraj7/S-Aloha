# 2027-01-01 — Découverte : client des hyperviseurs et de WinRM sans redirection, réponse bornée (CFG-54, CFG-57)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** :
  - `backend/Modules/ServiceConfigurationManagement/Discovery/HypervisorCollectors.cs` : `HypervisorApi` fixe `AllowAutoRedirect = false` et `UseProxy = false` sur son gestionnaire, et `MaxResponseContentBufferSize` à 16 Mio (`HypervisorApi.MaxResponseBytes`) sur son client. Une réponse 3xx est une erreur comme une autre (`SendAsync`, `PostRawAsync`).
  - `tests/Tafarina.Api.Tests/HypervisorTests.cs` : l'hyperviseur factice sert une redirection et une réponse d'un octet au-delà du plafond ; tests `CFG_54_une_redirection_de_l_hote_n_est_pas_suivie` et `CFG_54_une_reponse_au_dela_du_plafond_est_refusee`.
  - `docs/reference/securite.md` § découverte : le comportement du client.
- **Pourquoi** : le client ne doit parler qu'à l'hôte déclaré, dont il vérifie le certificat, et une réponse démesurée ne doit pas occuper la mémoire de l'API.
- **Vérifié** : les deux tests échouent sur `main` (redirection suivie ; réponse lue en entier), passent avec la correction ; `HypervisorTests` et tests WinRM verts (16).
- **Commit** : client des hyperviseurs et de WinRM sans redirection, réponse bornée (CFG-54, CFG-57).

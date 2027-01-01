# 2027-01-01 — Conteneur de l'interface sans privilège

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : le service `web` du compose reçoit les réglages des conteneurs `api`, `features` et
  `mcp` : utilisateur `nginx` de l'image (101), aucune capacité, `no-new-privileges`, système de
  fichiers en lecture seule sauf `/tmp`.
  - **nginx** : fichier de processus (`frontend/Dockerfile`) et fichiers temporaires
    (`frontend/nginx.conf`) déplacés dans `/tmp`, seul répertoire inscriptible.
  - **Port 80 gardé** : `net.ipv4.ip_unprivileged_port_start: "0"`, propre au conteneur, l'ouvre à
    l'utilisateur sans privilège ; `https/Caddyfile`, le mode HTTPS et les proxys amont n'ont rien à
    changer.
  - **Image** : elle démarre encore nginx en `root` quand rien ne le demande, pour ne pas casser un
    déploiement hors de ce compose qui ne donne pas le réglage du port ; l'exploitation dit quoi
    reprendre ailleurs.
- **Vérifié** :
  - `ComposeSecretsTests` : le nouveau test et le compte des conteneurs en lecture seule, rouges
    avant la correction, verts après.
  - **Essai réel** de l'étage nginx, avec les réglages du compose : processus maître et ouvriers
    sous `nginx`, `/` en 200, `/api/…` en 502 sans API, `/internal/…` en 404, un corps de 2 Mo mis
    en tampon dans `/tmp`. Avec la configuration d'avant, nginx refuse de démarrer
    (`mkdir() "/var/cache/nginx/client_temp" failed (30: Read-only file system)`) ; sans le réglage
    du port, aussi (`bind() to 0.0.0.0:80 failed (13: Permission denied)`).
  - La pile complète démarre dans le job « Recette » de la CI.
- **Documentation** : `docs/reference/exploitation.md`, `docs/reference/securite.md`,
  `changelog.d/conteneur-web-sans-privilege.md`
- **Commit** : conteneur de l'interface sans privilège

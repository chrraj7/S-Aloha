# 2027-01-01 — Interface servie compressée et en cache, ancien fichier en 404 (#958, en partie)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : `frontend/nginx.conf` — `location /assets/` : `try_files $uri =404`, `expires 1y`, gzip ;
  `location = /index.html` : `expires -1` (`Cache-Control: no-cache`), gzip ; `location /` : gzip. La compression
  n'est posée que dans ces trois blocs : les réponses de `/api/` et de `/mcp` ne sont pas compressées. Le cache passe
  par `expires`, pas par `add_header`, qui ferait perdre à ces blocs les en-têtes de sécurité du serveur.
- **Pourquoi** : #958 — ni compression ni `Cache-Control`, et un ancien nom de fichier, demandé par un onglet resté
  ouvert pendant une mise à jour, recevait la page HTML (`200 text/html`).
- **Reste** : l'adresse de l'API résolue à chaque requête (`resolver`, comme `/mcp`). Elle n'est pas faite ici :
  `127.0.0.11` est le DNS de Docker. Sous Kubernetes, un `resolver` à cette adresse couperait `/api/`. Il demande
  une adresse propre à chaque installation.
- **Documentation** : `exploitation.md`, tableau des services (`web`).
- **Vérifié** : `frontend/src/security/nginx-static.test.js`, rouge sur `main`, vert avec le changement. nginx
  (`nginx:alpine`) lancé sur ce fichier avec l'interface construite : un script de `/assets/` répond `200`,
  `Content-Encoding: gzip`, `Cache-Control: max-age=31536000`, avec la CSP et `X-Frame-Options`. Le script
  principal pèse 136 443 octets compressé, 378 319 sans compression. `/assets/index-ancien.js` répond `404`. `/` et
  une route de l'interface répondent `200`, `Cache-Control: no-cache`, avec les en-têtes de sécurité. `/api/…` ne
  porte pas de `Content-Encoding`. `/internal/…` répond `404`.
- **Commit** : correction en partie de #958.

# 2027-01-01 — API et serveur web : durcissement de la configuration par défaut

<sub>[← Archives](../readme.md)</sub>

- **Quoi** :
  - `backend/Program.cs` : Swagger/OpenAPI limité à l'environnement de développement (ou `Swagger:Enabled=true`), routes `internal/*` exclues du document ; `ForwardedHeadersOptions` ne vide plus `KnownIPNetworks` ni `KnownProxies` (lecture depuis `ForwardedHeaders:KnownProxies` et `ForwardedHeaders:KnownNetworks`) ; réponse `429` sur `GET /api/directory/search` au-delà de 120 recherches par minute et par compte (`AddRateLimiter`).
  - `backend/Core/Auth/LoginGuard.cs` : échecs de `POST /api/auth/login` comptés par identifiant (10 par minute), essai réservé avant l'appel à l'annuaire ; une réussite ou un annuaire injoignable ne compte pas. Pas de compte par adresse : un reverse proxy devant nginx, ou un bureau derrière une même sortie, la rend commune à beaucoup d'utilisateurs, et la dixième connexion de la minute aurait fermé la porte aux suivantes.
  - `backend/Core/Auth/TrustedProxies.cs` et page Santé (ADM-20) : un proxy qui annonce HTTPS sans être déclaré se lit dans la ligne « HTTPS et proxy » et au journal, une valeur illisible au démarrage.
  - `docker-compose.yml` : déclaration explicite du sous-réseau interne du compose (`${COMPOSE_SUBNET:-10.89.0.0/24}`) dans `ForwardedHeaders__KnownNetworks__0` et `networks.default.ipam` pour relayer `X-Forwarded-Proto` depuis le proxy `web`.
  - `backend/Core/Attachments/AttachmentsController.cs` : lecture du fichier téléversé par flux vers un fichier temporaire `FileOptions.DeleteOnClose` avec calcul SHA-256 incrémental (`IncrementalHash`), sans `MemoryStream` ni `ToArray()`, et plafond de quatre téléversements simultanés (`SemaphoreSlim`).
  - `backend/Modules/ServiceConfigurationManagement/Discovery/WinRmCollector.cs` : méthode `WsManClient.ParseSoap` utilisant `XmlReader` avec `DtdProcessing.Prohibit`, `XmlResolver = null` et `MaxCharactersInDocument` borné à 2 Mio.
  - `frontend/nginx.conf` : `X-Forwarded-For` transmis à l'API (refus d'enrôlement des agents comptés par poste et non pour tous) ; ajout de `X-Frame-Options: DENY` et `Permissions-Policy: camera=(), microphone=(), geolocation=()`.
  - `https/Caddyfile` : ajout de `Strict-Transport-Security "max-age=31536000; includeSubDomains"`.
  - `docs/reference/securite.md` : la ligne « Tentatives de connexion » du tableau de durcissement suit le § Identité (limite par identifiant, rien par adresse) ; elle annonçait encore « aucune limitation » et conseillait une limite par adresse.
- **Pourquoi** : aligner la configuration par défaut sur le moindre privilège, borner la mémoire et le débit des points d'entrée, et refuser toute entité DTD ou en-tête de proxy non déclaré.
- **Vérifié** : chaîne réelle Caddy → nginx → API : cookie `Secure` avec le réseau déclaré, sans `Secure` et avertissement au journal sinon ; `tests/Tafarina.Api.Tests/PlatformHardeningTests.cs` (Swagger absent en production, connexions réussies jamais limitées, échecs limités par identifiant même en rafale, annuaire injoignable non compté, page Santé, refus de DTD dans `WsManClient.ParseSoap`, `X-Forwarded-Proto` ignoré hors proxies déclarés) ; `python3 scripts/check-docs.py`, `python3 scripts/check-hygiene.py`.
- **Commit** : durcissement API et serveur web (Swagger, en-têtes proxy et HTTP, débit, pièces jointes, XML WinRM).

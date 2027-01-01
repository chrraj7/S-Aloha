# 2027-01-01 — API et serveur web : durcissement de la configuration par défaut

<sub>[← Archives](../readme.md)</sub>

- **Quoi** :
  - `backend/Program.cs` : Swagger/OpenAPI limité à l'environnement de développement (ou `Swagger:Enabled=true`), routes `internal/*` exclues du document ; `ForwardedHeadersOptions` ne vide plus `KnownIPNetworks` ni `KnownProxies` (lecture depuis `ForwardedHeaders:KnownProxies` et `ForwardedHeaders:KnownNetworks`) ; limitation de débit intégrée (`AddRateLimiter` / `UseRateLimiter`) sur `POST /api/auth/login` (10 req/min par IP par défaut) et `GET /api/directory/search` (30 req/min par compte par défaut), réponse `429`.
  - `docker-compose.yml` : déclaration explicite du sous-réseau interne du compose (`${COMPOSE_SUBNET:-10.89.0.0/24}`) dans `ForwardedHeaders__KnownNetworks__0` et `networks.default.ipam` pour relayer `X-Forwarded-Proto` depuis le proxy `web`.
  - `backend/Core/Attachments/AttachmentsController.cs` : lecture du fichier téléversé par flux vers un fichier temporaire `FileOptions.DeleteOnClose` avec calcul SHA-256 incrémental (`IncrementalHash`), sans `MemoryStream` ni `ToArray()`, et plafond de quatre téléversements simultanés (`SemaphoreSlim`).
  - `backend/Modules/ServiceConfigurationManagement/Discovery/WinRmCollector.cs` : méthode `WsManClient.ParseSoap` utilisant `XmlReader` avec `DtdProcessing.Prohibit`, `XmlResolver = null` et `MaxCharactersInDocument` borné à 2 Mio.
  - `frontend/nginx.conf` : ajout de `X-Frame-Options: DENY` et `Permissions-Policy: camera=(), microphone=(), geolocation=()`.
  - `https/Caddyfile` : ajout de `Strict-Transport-Security "max-age=31536000; includeSubDomains"`.
- **Pourquoi** : aligner la configuration par défaut sur le moindre privilège, borner la mémoire et le débit des points d'entrée, et refuser toute entité DTD ou en-tête de proxy non déclaré.
- **Vérifié** : `tests/Tafarina.Api.Tests/PlatformHardeningTests.cs` (Swagger absent en production, limitation de débit `429` sur la connexion, refus de DTD dans `WsManClient.ParseSoap`, `X-Forwarded-Proto` ignoré hors proxies déclarés) ; `python3 scripts/check-docs.py`, `python3 scripts/check-hygiene.py`.
- **Commit** : durcissement API et serveur web (Swagger, en-têtes proxy et HTTP, débit, pièces jointes, XML WinRM).

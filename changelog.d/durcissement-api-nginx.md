### Sécurité

- **Connexion** : au-delà de dix échecs par minute pour un même identifiant, l'API répond `429` jusqu'à la minute suivante (`RateLimit:LoginPerMinute`). Les connexions réussies ne comptent pas, et les échecs d'un identifiant ne gênent pas les autres utilisateurs. La recherche dans l'annuaire est limitée à 120 par minute et par compte (`RateLimit:DirectoryPerMinute`).
- **Proxy HTTPS** : `X-Forwarded-Proto` et `X-Forwarded-For` ne sont crus que des proxies déclarés (`ForwardedHeaders:KnownProxies`, `ForwardedHeaders:KnownNetworks`) ; Administration › Santé et le journal signalent un proxy HTTPS oublié.
- **Swagger** : la documentation de l'API n'est plus publiée hors développement (`Swagger:Enabled` pour l'activer) et n'inclut plus les routes internes.
- **Serveur web** : en-têtes `X-Frame-Options: DENY` et `Permissions-Policy` ; HSTS avec `docker-compose.https.yml`.
- **Découverte Windows** : les réponses XML sont lues sans DTD et leur taille est bornée.

### Modifié

- **Pièces jointes** : le fichier envoyé est lu par flux, sans copie entière dans la mémoire de l'API, et quatre envois au plus sont traités en même temps.

### Mise à jour

- **Proxy à déclarer** : avec le `docker-compose.yml` de cette version, rien à faire. Avec un `docker-compose.yml` gardé d'une version précédente, sous Kubernetes ou derrière un autre proxy, déclarer à l'API l'adresse qui l'appelle, par exemple `ForwardedHeaders__KnownNetworks__0=10.1.0.0/16`. Sans cela, la connexion fonctionne mais le cookie de session perd `Secure`. À vérifier après la mise à jour : ouvrir Administration › Santé par l'adresse HTTPS, la ligne « HTTPS et proxy » doit être « OK » ([exploitation § Proxy déclaré](docs/reference/exploitation.md#proxy-déclaré)).
- **Réseau du compose** : il est désormais fixé à `10.89.0.0/24`. S'il est déjà pris sur le serveur ou dans l'organisation, en choisir un autre par `COMPOSE_SUBNET`. Si le démarrage signale que le réseau doit être recréé, `docker compose down` (sans `-v`, qui effacerait les données) puis `docker compose up -d`.
- **Swagger** : une installation qui s'en sert hors développement pose `Swagger__Enabled=true`.

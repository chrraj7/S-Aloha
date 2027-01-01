### Modifié

- **Historique d'une fiche** : l'onglet se lit par pages de 100 entrées, et le filtre par origine porte sur tout l'historique. Dans l'API, `GET /api/audit` accepte `page`, `size` (500 au plus) et `origin`, avec le total dans `X-Total-Count` ; sans `page`, la réponse reste entière (#992).

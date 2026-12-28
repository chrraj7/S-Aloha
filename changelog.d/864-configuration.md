### Mise à jour

- **Configuration renommée** : le projet compose (`tafarina`), la base et son utilisateur (`tafarina`), les groupes d'annuaire par défaut (`GRP-TAFARINA-*`), le compte de service (`svc-tafarina`), le domaine de démonstration (`TAFARINA.LAN`), les variables `TAFARINA_VERSION`, `TAFARINA_HOST` et `TAFARINA_TLS`, la source des traces et des mesures. **Une installation existante ne retrouve ni sa base ni ses utilisateurs si elle reprend la nouvelle configuration telle quelle** : suivre [le guide de migration](docs/reference/exploitation.md#mise-à-jour-dune-installation-s-aloha-vers-tafarina-200), après une sauvegarde de la base.
- **Variables** : `S_ALOHA_VERSION`, `S_ALOHA_HOST` et `S_ALOHA_TLS` restent lues quand les nouvelles sont absentes.

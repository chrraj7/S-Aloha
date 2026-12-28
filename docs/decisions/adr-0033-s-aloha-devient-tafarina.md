# ADR-0033 — S-Aloha devient Tafarina : nouveau nom, nouvel emblème, identifiants renommés en version 1.4.0

<sub>[← Documentation](../readme.md) · [Toutes les décisions](readme.md)</sub>

- **Date** : 2026-12-28
- **Statut** : accepté — supersède en partie [ADR-0021](adr-0021-langage-visuel-v2-sombre-et-nouvel-embleme.md) (emblème, repère de section) et [ADR-0003](adr-0003-plateforme-modulaire-par-processus-itil.md) (noms)
- **Décideur** : Leipa
- **Issue** : [#864](https://github.com/tafarina-project/tafarina/issues/864)

## Contexte

Le produit s'appelle S-Aloha depuis le 2026-10-06. Depuis la version 1.3.0, il se présente par
ce qu'il a de propre : dire à une organisation si elle saurait reconstruire son système
d'information, et l'aider à le prouver. Le nom, lui, parlait d'autre chose : *aloha*, « d'abord »,
le service avant tout. L'emblème en découlait : un « S » et un losange, le « premier point ».

Le mainteneur a décidé le 2026-12-28 de donner au produit un nom qui dise sa promesse.

## Décision

### Le nom

Le produit s'appelle **Tafarina**. Le mot est malgache et signifie « qui s'est relevé ». La page
de connexion l'explique en une phrase : « Tafarina signifie « qui s'est relevé » en malgache :
tomber arrive, se relever se prépare. »

### L'emblème

Un mur que traverse une coche, posé sur un socle en L retourné, montant à droite et pied en bas.
Le mur est ce qui s'est relevé, la coche dit que c'est vérifié ; elle sort du mur par le haut.
Deux encres, sans dégradé, aux couleurs que le produit a déjà : le mur en `#0b1530` sur fond clair
et `#f2f4f8` sur fond sombre, le socle en `#00745c` et `#2fe0b5`. Angles vifs. Le favicon est un
dessin à plat, pour rester net à 16 px. Le repère des sections de la navigation devient un carré
droit. Le reste du langage visuel de l'ADR-0021 ne change pas.

### Les identifiants

Tous les identifiants techniques prennent le nouveau nom. C'est un changement cassant : il se
livre avec un guide de migration, en version **1.4.0**. Le mainteneur a choisi le 2026-12-28 de
rester dans la série 1.x : le produit ne change pas, seul son nom change, et un saut à 2.0.0 aurait
annoncé davantage. La rupture est dite là où elle se lit : en tête de la section du journal des
versions et dans le guide.

| Élément | Avant | Après |
|---|---|---|
| Dépôts | `chrraj7/S-Aloha`, `chrraj7/S-Aloha-mobile` | `tafarina-project/tafarina`, `tafarina-project/tafarina-mobile` |
| Site | `chrraj7.github.io/S-Aloha` | `tafarina-project.github.io/tafarina` |
| Images | `ghcr.io/chrraj7/s-aloha-*` | `ghcr.io/tafarina-project/tafarina-*` |
| Projet compose | `s-aloha` | `tafarina` |
| Base et utilisateur PostgreSQL | `saloha` | `tafarina` |
| Variables du compose | `S_ALOHA_VERSION`, `S_ALOHA_HOST`, `S_ALOHA_TLS` | `TAFARINA_VERSION`, `TAFARINA_HOST`, `TAFARINA_TLS` |
| Groupes d'annuaire par défaut | `GRP-SALOHA-*` | `GRP-TAFARINA-*` |
| Compte de service, domaine de démonstration | `svc-saloha`, `SALOHA.LAN` | `svc-tafarina`, `TAFARINA.LAN` |
| Session | cookie `saloha_session`, émetteur `S-Aloha` | `tafarina_session`, `Tafarina` |
| En-têtes | `X-S-Aloha`, `X-S-Aloha-Proposal`, `X-S-Aloha-Suggestions` | `X-Tafarina`, `X-Tafarina-Proposal`, `X-Tafarina-Suggestions` |
| Stockage du navigateur | `s-aloha-theme`, `s-aloha-nav-*` | `tafarina-theme`, `tafarina-nav-*` |
| Serveur MCP, découverte | `s-aloha`, `S-Aloha-Discovery` | `tafarina`, `Tafarina-Discovery` |
| Agent d'inventaire | `saloha-agent`, `SAlohaAgent`, dossiers `S-Aloha`, dans ce dépôt | `tafarina-agent`, `TafarinaAgent`, dossiers `Tafarina`, dans le dépôt `tafarina-agents` |
| Code | `SAloha.*` | `Tafarina.*` |

### Quatre aides à la migration

Elles ne gardent aucun ancien nom en service ; elles évitent une casse que personne ne verrait.

1. **Agent d'inventaire** : le nouvel agent relit l'identité de l'ancien, et l'installateur
   remplace l'ancien service. Sans cela, chaque poste serait à réenrôler et deux agents
   pourraient tourner côte à côte. Cette aide vit avec l'agent, dans son dépôt.
2. **Version figée** : le compose lit `S_ALOHA_VERSION` quand `TAFARINA_VERSION` est absente. Sans
   cela, une installation figée passerait à `latest` sans prévenir.
3. **Images** : la 1.4.0 n'est publiée que sous les nouveaux noms. Les anciennes images
   s'arrêtent à la 1.3.0 : personne ne bascule vers une version cassante sans le décider.
4. **Navigateur** : le thème et les épinglés sont repris des anciennes clés au premier chargement.

Le reste passe par le guide de migration : base, volumes, groupes d'annuaire, sessions.

### L'agent d'inventaire

Il sort de ce dépôt (décision du 2026-12-28) : son code, ses tests, ses installateurs et sa
distribution vont dans [tafarina-agents](https://github.com/tafarina-project/tafarina-agents), où d'autres agents pourront le
rejoindre. Restent ici le côté serveur (enrôlement, réception des rapports, suivi des agents)
et la description de ce que l'agent envoie.

### L'application mobile

Elle suit : même nom, même emblème, identifiants renommés. Aucune version n'en a été publiée,
rien n'est à migrer.

## Conséquences

- Une installation existante ne peut pas reprendre la configuration de la 1.4.0 telle quelle :
  elle suit le guide de migration, après une sauvegarde de sa base.
- L'ancienne adresse du site répond 404 ; les adresses des dépôts sont redirigées par GitHub.
- Les captures d'écran et l'image de partage sont à refaire.
- Les sessions ouvertes expirent à la mise à jour : chacun se reconnecte.
- Les tableaux de bord et alertes qui filtrent sur les anciens noms de traces sont à adapter.
- Le renommage du code touche plus de 550 fichiers : il se fusionne sans autre PR ouverte.
- Les archives et les versions déjà publiées gardent l'ancien nom.

## Alternatives envisagées

- **Garder les identifiants techniques et ne changer que le nom visible** — écarté par le
  mainteneur : aucune installation n'aurait eu à bouger, mais le produit aurait porté deux noms
  indéfiniment, dans ses fichiers, ses journaux et sa base.
- **Renommer le code, garder les identifiants persistés** — écarté pour la même raison.
- **Garder les dépôts sous le compte du mainteneur** — écarté : ils sont dans l'organisation
  `tafarina-project`. Le nom de compte `tafarina` n'était pas disponible sur GitHub.
- **Un domaine propre pour le site** — écarté pour l'instant : l'adresse suit l'organisation.
- **Garder le losange comme repère de section** — écarté : il venait de l'ancien emblème.
- **Emblèmes écartés** : une lettre « T », trois chevrons (trop proches d'un grade), un cube à
  l'arête centrée.

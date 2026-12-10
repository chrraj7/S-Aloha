# 💛 Soutenir S-Aloha

<sub>[← Documentation](readme.md)</sub>

> **EN:** S-Aloha is free software (AGPLv3). Organisations that use it can fund the
> roadmap through sponsorship, feature sponsoring or services. No feature is ever reserved
> to sponsors.

S-Aloha est un logiciel libre sous [AGPLv3](../LICENSE) : il le reste, sans version
payante ni fonctionnalité réservée. Le soutien financier permet d'avancer plus vite sur
la [feuille de route](plan-action.md#7-feuille-de-route-fonctionnelle) et de maintenir le
projet dans la durée ([ADR-0011](decisions/adr-0011-financement-sponsoring-et-services.md)).

## Comment soutenir

| Moyen | Pour qui | Comment |
|---|---|---|
| **GitHub Sponsors** | Particuliers et organisations, dons ponctuels ou récurrents | Bouton « Sponsor » du dépôt, ou [github.com/sponsors/chrraj7](https://github.com/sponsors/chrraj7) |
| **Sponsoring de fonctionnalité** | Une organisation qui veut accélérer un chantier de la feuille de route | Devis par fonctionnalité ; le résultat est publié sous AGPLv3, pour tous |
| **Services** | Organisations qui déploient en production | Installation, durcissement, formation aux pratiques ITIL |
| **Open Collective** | Organisations qui ont besoin d'une facture et d'une dépense transparente | Ouvert à la première demande |

Pour un sponsoring de fonctionnalité ou des services, ouvrez une
[discussion](https://github.com/chrraj7/S-Aloha/discussions) ou écrivez au
mainteneur depuis son profil GitHub.

## Chantiers à sponsoriser

Des chantiers de la [feuille de route](plan-action.md#7-feuille-de-route-fonctionnelle)
qu'un sponsoring de fonctionnalité peut accélérer :

| Chantier | Ce que l'organisation y gagne |
|---|---|
| **Référentiel NIS 2 configurable** ([conformité NIS 2](reference/processus/conformite-nis2.md)) | Suivre une nouvelle version du ReCyF ou l'adapter sans attendre une version de S-Aloha ; une maturité mesurée par niveaux |
| **Agent d'inventaire** (postes que la découverte sans agent n'interroge pas, sur le réseau de l'organisation, [configuration](reference/processus/gestion-de-la-configuration.md)) | Une CMDB à jour pour les postes fermés aux connexions entrantes, preuves NIS 2 alimentées par la découverte |
| **Exercices et capacité de reconstruction** (suite de la [cartographie et résilience](reference/cartographie-et-resilience.md)) | Suivre les exercices de reprise et de crise exigés par NIS 2, et piloter dans le temps la capacité de l'organisation à reconstruire ses services |
| **Application mobile** ([S-Aloha Mobile](https://github.com/chrraj7/S-Aloha-mobile), iOS et Android) | Traiter les incidents en mobilité : prise en charge, commentaires, notifications push, mode hors ligne |
| **Démonstration en ligne** | Essayer S-Aloha sans l'installer, sur un jeu de données remis à zéro chaque nuit |

Déjà livrés grâce à la feuille de route : tri assisté des tickets, CMDB assistée et serveur
MCP ([fonctionnalités optionnelles](reference/fonctionnalites-optionnelles.md)), cartographie
et résilience ([référence](reference/cartographie-et-resilience.md)), déclarations
réglementaires NIS 2 et RGPD, pièces jointes et notifications par courriel, recherche dans le
texte des pièces jointes, import en masse de la CMDB, tâches d'exécution des demandes.

## Ce que reçoit un sponsor

Les contreparties sont publiques et identiques pour tous à niveau égal.

| Niveau | Par mois | Contrepartie |
|---|---|---|
| Soutien | 5 $ | Nom dans les notes de version |
| Bronze | 25 $ | Logo dans le README et le wiki |
| Argent | 100 $ | Logo et vote sur l'ordre de la feuille de route |
| Or | 500 $ | Logo en tête, point mensuel avec le mainteneur, priorité sur les correctifs |

Les sponsors accélèrent la feuille de route, ils ne l'achètent pas : tout ce qui est
développé est publié sous la même licence, pour tous.

## Contribuer autrement

Le code, la documentation, les retours d'usage et les signalements de bugs comptent
autant : voir le [guide de contribution](../CONTRIBUTING.md).

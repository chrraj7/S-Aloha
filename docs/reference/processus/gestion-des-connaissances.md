# 📚 Gestion des connaissances

> Pratique ITIL *Knowledge management*. Code : `backend/Modules/KnowledgeManagement`,
> `frontend/src/modules/knowledge-management`. Préfixe des règles : **KB**. Socle commun et
> conventions (✅ / 🔜, lots) : [règles métier](../regles-metier.md).

<sub>[← Règles métier](../regles-metier.md) · [Toutes les pratiques](readme.md)</sub>

## 1. Objectif et périmètre

*Objectif ITIL : maintenir et améliorer l'utilisation efficace, efficiente et pratique
de l'information et des connaissances dans toute l'organisation.*

Un **article** capitalise une solution, une procédure, une erreur connue ou une réponse
fréquente, pour qu'elle serve à nouveau (résolution d'incident plus rapide, exécution de
demande homogène). La pratique couvre la rédaction, la validation, la publication, la
revue périodique et le retrait. Hors périmètre : la documentation du projet Tafarina
lui-même.

## 2. Rôles et droits

| Rôle ITIL | Rôle applicatif | Responsabilités |
|---|---|---|
| Rédacteur | User | Rédige et met à jour les brouillons |
| Responsable d'article | Responsable AD | Garant de l'exactitude, conduit les revues |
| Gestionnaire des connaissances | Manager | Valide et publie, archive |

| Action | User | Manager | Admin | Statut |
|---|---|---|---|---|
| Créer, modifier un brouillon | ✔ | ✔ | ✔ | ✅ |
| Publier | ✘ | ✔ | ✔ | ✅ |
| Retoucher un article publié | ✔ (repasse en Brouillon) | ✔ (reste publié) | ✔ | ✅ |
| Changer le responsable d'un article qui en a un (sans responsable : librement) | Responsable | ✔ | ✔ | ✅ KB-03 |
| Soumettre son brouillon à publication | ✔ | — | — | ✅ KB-21 |
| Confirmer à la revue, demander l'archivage | Responsable | ✔ | ✔ | ✅ KB-17 |
| Archiver, réactiver | ✘ | ✔ | ✔ | ✅ KB-18 |
| Supprimer | ✘ | ✘ | ✔ | ✅ |

## 3. Données

Champs communs (référence `KB-AAAA-NNNN`, titre, résumé = description, statut,
responsable AD, créateur, dates) : [socle](../regles-metier.md#5-règles-communes-aux-processus).

| Champ | Type | Oblig. | Valeurs / règle | Statut |
|---|---|---|---|---|
| `ArticleType` | texte 20 | ✔ | Solution, Procédure, Erreur connue, FAQ | ✅ |
| `Content` | texte | à la publication | Contenu en Markdown, rendu sans HTML brut (KB-10) | ✅ |
| `Keywords` | texte 300 | | Mots-clés, séparés par des virgules | ✅ |
| `ReviewDate` | date | | Prochaine revue ; au passage au statut Publié, publication + 12 mois si vide ou passée (KB-11) ; ne se vide pas sur un article publié (KB-03) | ✅ |
| `PublishedBy`, `PublishedAt` | texte, date | auto | Publication (SOC-08) | ✅ |
| `SubmittedAt`, `SubmittedBy` | date, texte | auto | Brouillon soumis à publication, effacé à la publication ou à l'archivage (KB-21) | ✅ |
| `LastReviewedAt`, `LastReviewedBy` | date, texte | auto | Dernière revue confirmée (KB-17) | ✅ |
| `ArchiveRequestedAt`, `ArchiveRequestedBy`, `ArchiveRequestReason` | date, texte, texte 500 | à la demande | Archivage demandé à la revue, soldé par la décision du gestionnaire (KB-17) | ✅ |
| `HelpfulCount`, `NotHelpfulCount` | entier | auto | Retours des lecteurs sur la version publiée, remis à zéro à chaque publication | ✅ KB-13 |
| `Version` | entier | auto | Incrémentée à chaque publication | ✅ KB-15 |
| Versions (`KnowledgeArticleVersions`) | liste | auto | Version, titre, résumé, type, contenu, rédacteurs, publication ; supprimées avec l'article | ✅ KB-15 |
| Votes (`KnowledgeFeedbacks`) | liste | auto | Un vote par lecteur et par article (utile ou non), modifiable | ✅ KB-13 |

## 4. Cycle de vie

```mermaid
stateDiagram-v2
    direction LR
    [*] --> Brouillon
    Brouillon --> Publie : Manager, contenu
    Publie --> Brouillon : retouche par un User
    Publie --> Archive : Manager
    Archive --> Brouillon : réactivation
    Publie : Publié
    Archive : Archivé
```

| De → Vers | Qui | Conditions (400 sinon) | Effets | Statut |
|---|---|---|---|---|
| — → Brouillon | Tous | Titre, type | Référence | ✅ |
| Brouillon → Publié | Manager | Contenu renseigné | `PublishedAt`, `PublishedBy` ; `ReviewDate` par défaut (KB-11) ; soumission soldée ; version + 1, conservée (KB-15) ; quatre yeux (KB-16) | ✅ |
| Publié → Brouillon | Auto | Retouche du titre, résumé, contenu ou type par un User, ou par un gestionnaire non Admin qui en serait le seul rédacteur (KB-16) | Publication effacée | ✅ |
| Publié → Archivé | Manager | | Demande d'archivage soldée ; retiré des suggestions et de la recherche par défaut | ✅ KB-18 |
| Archivé → Brouillon | Manager | | | ✅ KB-18 |
| Brouillon → Archivé | Manager | Abandon d'un brouillon | | ✅ KB-18 |

## 5. Règles de gestion

| ID | Règle | Statut | Lot |
|---|---|---|---|
| KB-01 | Types d'article : Solution, Procédure, Erreur connue, FAQ ; résumé, contenu, mots-clés, date de revue | ✅ | |
| KB-02 | **Publié** : gestionnaire uniquement, contenu obligatoire ; horodate `PublishedAt` / `PublishedBy`, effacés au retour en Brouillon | ✅ | |
| KB-03 | **Retoucher un article publié** (titre, résumé, contenu ou type) le ramène en **Brouillon** ; la retouche par un gestionnaire vaut publication, sauf s'il serait le seul rédacteur de la nouvelle version (KB-16, hors Admin) : l'article repasse alors en Brouillon (décision tacite du 2026-11-09, #215) ; mots-clés et date de revue se modifient librement, la date de revue **sans se vider** sur un article publié (400 ; décision du mainteneur du 2026-12-31, #930) ; le **responsable**, par le responsable en place (ou un membre du groupe responsable) ou par un gestionnaire du périmètre (400 sinon) : un tiers ne se désigne pas pour faire à l'envoi suivant la revue (KB-17) réservée au responsable ; un article **sans responsable** se voit désigner le sien librement (décision du mainteneur du 2026-12-17, #730) | ✅ (date de revue vidée : `KnowledgeTests.KB_03_un_article_publie_ne_se_vide_pas_de_sa_date_de_revue`) | |
| KB-04 | La **recherche** du registre porte sur le titre, la référence, les mots-clés et le contenu, sans tenir compte de la casse ; le registre ne renvoie pas le contenu (SOC-13). En tête du registre, le bloc « **Chercher d'abord** » interroge la **recherche hybride** (mots et sens) sur les articles publiés, problèmes établis et incidents résolus ([RAG-05](../recherche.md)) | ✅ | |
| KB-05 | **Revue échue** : un article Publié dont la date de revue est passée remonte dans « Relances » des gestionnaires | ✅ | |
| KB-10 | Le contenu est rendu en **Markdown** (titres, listes, code, citations, gras, italique, liens http(s) et mailto), sans interpréter de HTML brut ; onglet **Lecture** de la fiche | ✅ | |
| KB-11 | **Au passage au statut Publié**, une date de revue vide **ou passée** est fixée à **publication + 12 mois** (décisions du mainteneur du 2026-12-31, #930, et du 2027-01-02, #1011) | ✅ (une date future choisie à la main est gardée ; `KnowledgeTests.KB_11_une_revue_passee_se_recalcule_a_la_publication`. La republication par la retouche d'un gestionnaire (KB-03, KB-15) ne recalcule pas la date : l'article reste dans les revues échues jusqu'à la confirmation de revue (KB-17) ou une date saisie ; `KnowledgeTests.KB_11_la_republication_par_retouche_garde_une_revue_passee`) | |
| KB-12 | **Article d'erreur connue** créé depuis un problème (PRB-30) : type *Erreur connue*, titre, symptômes (description du problème) et contournement repris, relié au problème ; quand le problème est Clos *Corrigé*, l'article est proposé à l'archivage (Relances des gestionnaires) | ✅ ; brouillon d'article depuis un incident résolu, à la demande : ✅ [rédaction assistée](../redaction-assistee.md) (RED-01, fonctionnalité optionnelle) | |
| KB-13 | **Retour des lecteurs** : « utile / pas utile » sur un article publié, un vote par utilisateur ; 3 « pas utile » de plus que d'« utile » le signalent en relance à son responsable | ✅ (vote modifiable ; signalé : notification au responsable au franchissement du seuil, console du responsable, Mon travail, et des gestionnaires, Relances ; une nouvelle publication repart sans votes) | 3 |
| KB-14 | **Utilisation** : nombre d'incidents et de demandes reliés à l'article (INC-19), affiché sur la fiche | ✅ | |
| KB-15 | **Versions** : chaque publication conserve la version précédente (contenu, auteur, date), consultable sur la fiche | ✅ (chaque publication est gardée : numéro, contenu, rédacteurs, publieur, date ; la retouche d'un article publié par un gestionnaire le republie en nouvelle version ; encadré « Versions publiées » de la fiche) | 3 |
| KB-16 | **Quatre yeux** : un gestionnaire ne publie pas un article dont il est le seul rédacteur, sauf Admin | ✅ (rédacteurs : le créateur et quiconque a modifié le titre, le résumé, le type ou le contenu, d'après le journal d'audit ; 400 sinon ; vaut aussi à chaque republication : la retouche d'un article publié par son seul rédacteur le ramène en Brouillon, KB-03) ; un brouillon de la [rédaction assistée](../redaction-assistee.md) n'y change rien : l'assistance n'est pas un rédacteur (RED-10, ✅) | 3 |
| KB-17 | **Revue** : à la date de revue, le responsable (en personne ou par son groupe AD) ou un gestionnaire confirme l'article (nouvelle date de revue, un an par défaut, sans repasser en Brouillon) ou demande son archivage, motivé ; la demande remonte dans « Décisions » des gestionnaires | ✅ | |
| KB-18 | **Archiver** et réactiver : gestionnaire uniquement ; transitions selon le § 4 (SOC-05) | ✅ | |

## 6. Délais, calculs et alertes

| ID | Règle | Statut | Lot |
|---|---|---|---|
| KB-20 | Notifications (SOC-21) : brouillon soumis à publication → gestionnaires ; publication → rédacteur ; revue échue → responsable | ✅ | |
| KB-21 | **Soumettre à publication** : un User marque son brouillon « prêt » (contenu exigé) ; il remonte dans « Décisions » des gestionnaires | ✅ | |

## 7. Liens avec les autres pratiques

| Lien | Sens | Règle | Statut |
|---|---|---|---|
| Problème → Article | Erreur connue | KB-12, PRB-30 | ✅ |
| Incident → Article | Solution utilisée (lien, compté par KB-14) ; suggestion | INC-19, KB-14 | ✅ (lien, utilisation ; suggestion par les cas similaires, [RAG-06, RAG-09](../recherche.md)) |
| Demande → Article | Procédure d'exécution | Lien manuel | ✅ |
| Changement → Article | Procédure de mise en œuvre | Lien manuel | ✅ |
| Article → Préparation | Un article Publié prouve un point de préparation à la reconstruction ; sa revue échue fait repasser le point « À revoir » | [SCM-41](gestion-de-la-continuite-des-services.md#54-préparation), KB-17 | ✅ (2026-12-21) |

## 8. Console et indicateurs

Console ✅ : articles à revoir et articles d'erreur connue à archiver (Relances,
gestionnaires, KB-12) ; brouillons soumis à publication et archivages demandés (Décisions,
KB-21, KB-17) ; articles jugés peu utiles (Relances des gestionnaires, Mon travail du
responsable, KB-13) ; mes articles (Mon travail).

| Indicateur | Calcul | Statut |
|---|---|---|
| Volumétrie par statut et par type | | ✅ (statut) / 🔜 |
| Articles les plus utilisés | KB-14, top 10 | ✅ KB-30 ([REP-45](../reporting.md#7-conformité-et-métriques)) |
| Part des articles à jour | Publiés dont la revue n'est pas échue | ✅ KB-31 (REP-45) |
| Incidents résolus avec un article | Incidents résolus reliés à un article / incidents résolus | ✅ KB-32 (REP-45) |

## 9. API

| Route | Policy | Rôle |
|---|---|---|
| `GET /api/knowledge` (filtres `status`, `q`, `owner`), `GET /api/knowledge/{id}` | User | Registre (sans contenu), fiche |
| `POST /api/knowledge`, `PUT /api/knowledge/{id}` | User (Publié : Manager ; changer le responsable : responsable en place ou Manager, KB-03) | Rédaction, transitions |
| `DELETE /api/knowledge/{id}` | Admin | Suppression |
| `POST /api/knowledge/{id}/submit` | User | Soumettre un brouillon à publication (KB-21) |
| `POST /api/knowledge/{id}/review` (`{ nextReviewDate }`), `POST /api/knowledge/{id}/archive-request` (`{ reason }`) | Responsable de l'article, Manager | Revue confirmée, archivage demandé (KB-17) |
| `GET /api/knowledge/{id}/usage` | User | Incidents et demandes reliés (KB-14) |
| `GET /api/search/similar?type=incident&id=` | User | Suggestions pour un incident : cas similaires (INC-19, [RAG-06](../recherche.md)) |
| `GET/POST /api/knowledge/{id}/feedback` (`helpful`) | User | Mon vote ; retour utile / pas utile sur un article publié (KB-13) |
| `GET /api/knowledge/{id}/versions` | User | Versions publiées (KB-15) |

## 10. Scénarios d'acceptation

- **KB-02** — *Étant donné* un brouillon sans contenu, *quand* un Manager le publie, *alors* 400 ; un User qui publie, 403.
- **KB-03** — *Étant donné* un article Publié, *quand* un User modifie son contenu, *alors* il repasse Brouillon, `PublishedAt` vide ; s'il ne modifie que les mots-clés, il reste Publié. *Étant donné* un article Publié, *quand* un gestionnaire l'envoie avec une date de revue vide, *alors* 400 et la date reste. *Étant donné* un article Publié dont un gestionnaire non Admin est le seul rédacteur, *quand* il en réécrit le contenu, *alors* il repasse Brouillon sans nouvelle version ; retouché par un autre gestionnaire, il reste Publié avec une version de plus. *Étant donné* un article Publié dont `responsable.x` est responsable, *quand* un User tiers s'en désigne responsable, *alors* 400, et sa revue comme sa demande d'archivage restent refusées (403) ; `responsable.x` passe la main, ou un gestionnaire réaffecte, accepté, l'article reste Publié ; un article sans responsable, le User s'en désigne, accepté.
- **KB-10** — *Étant donné* un contenu « `# Étapes` » et « `<script>` », *alors* la fiche affiche un titre et le texte `<script>` échappé.
- **KB-11** — *Quand* un Manager publie un article sans date de revue le 7 octobre 2026, *alors* sa date de revue est le 7 octobre 2027.
- **KB-17** — *Étant donné* un article Publié dont Fara est responsable, *quand* Fara confirme l'article sans date, *alors* il reste Publié et sa revue passe à dans un an ; un autre User, 403.
- **KB-18** — *Quand* un User archive un article, *alors* 403 ; un Manager, l'article passe Archivé.
- **KB-21** — *Quand* un User soumet un brouillon avec contenu, *alors* il apparaît dans « Décisions » des gestionnaires jusqu'à sa publication.
- **KB-12** — *Étant donné* un problème passé Erreur connue, *quand* on accepte la proposition, *alors* un brouillon *Erreur connue* reprend le contournement et est relié au problème.

# ✍️ Rédaction assistée

> [Fonctionnalité optionnelle](fonctionnalites-optionnelles.md) (clé `assisted-drafting`,
> conteneur commun `features`). À la demande d'un utilisateur, un modèle de langage, dans le
> SI ou hébergé au choix de l'Admin, prépare un **brouillon** : l'article de connaissance d'un
> incident résolu, la revue d'un incident majeur. Le brouillon est une proposition : il se
> relit, se modifie, puis s'accepte ou s'écarte ; ses dates, références et nombres sont
> vérifiés par calcul. Préfixe des règles : **RED**. Décision :
> [ADR-0030](../decisions/adr-0030-redaction-assistee.md).

<sub>[← Fonctionnalités optionnelles](fonctionnalites-optionnelles.md) · [Gestion des connaissances](processus/gestion-des-connaissances.md) · [Gestion des incidents](processus/gestion-des-incidents.md) · [Gestion des problèmes](processus/gestion-des-problemes.md)</sub>

## 1. Objectif

Un incident résolu contient souvent la solution d'un problème qui reviendra, mais l'article
ne s'écrit pas : le technicien est déjà sur le ticket suivant. Après un incident majeur, la
revue se reconstitue à la main depuis l'historique. La rédaction assistée prépare ces deux
textes ; une personne les relit et en reste l'auteur.

Ce qui existe déjà, et qu'elle ne refait pas :

| Existant | Règle |
|---|---|
| Article d'erreur connue créé depuis un problème, par recopie des champs | [KB-12](processus/gestion-des-connaissances.md) |
| Soumission d'un brouillon, quatre yeux à la publication | [KB-21, KB-16](processus/gestion-des-connaissances.md) |
| Incident majeur résolu seulement relié à un problème, où se conduit la revue | [INC-15](processus/gestion-des-incidents.md) |
| Cas similaires et recherche sur le contenu validé | [RAG-05, RAG-06](recherche.md) |
| Discussion libre sur les tickets, avec l'assistant de chacun | [Serveur MCP](serveur-mcp.md) |

## 2. Fonctionnement

```mermaid
sequenceDiagram
    actor U as Utilisateur
    participant A as API
    participant K as features
    participant L as Modèle de langage
    U->>A: « Préparer un brouillon » (tâche, fiche)
    A-)K: événement « brouillon demandé »
    K->>A: sources, dans les périmètres de l'utilisateur (port interne)
    K->>K: pseudonymisation
    K->>L: invite de la tâche, schéma JSON attendu
    L-->>K: réponse
    K->>K: schéma, faits vérifiés, jetons rétablis
    K->>A: proposition (brouillon), trace de l'appel
    A-->>U: brouillon sur la fiche
    U->>A: relit, modifie, accepte ou écarte
```

Une demande est mise en file dans le conteneur (`AssistedDrafting/`). Il lit les sources de la
tâche avec les périmètres de l'utilisateur qui demande (OPT-13), les pseudonymise (OPT-24),
appelle le modèle avec les consignes versionnées et le schéma de la tâche, puis contrôle la
réponse : schéma (OPT-25), faits (RED-07), visibilité (RED-08). Un brouillon conforme est
déposé comme proposition (OPT-14), visible de son seul demandeur (RED-09) ; sinon, un second
essai, puis l'échec avec son motif.

## 3. Règles

Trois tâches de plus sont spécifiées avec la [gestion de la continuité des services](processus/gestion-de-la-continuite-des-services.md#55-assistance) :
scénario d'exercice, point de situation d'une opération en cours, retour d'expérience (SCM-50 ✅ ; SCM-51 🔜 en partie ; leur API
leur préparation par le conteneur et leur interface sont faites ; leur jeu fictif, `demo/donnees/redaction-continuite.json`, et leur mesure sont prêts, la mesure sur un modèle reste à faire). Elles suivent les règles ci-dessous ; tant qu'elles ne sont pas
calibrées, l'Admin ne les trouve pas proposées par défaut.

| ID | Règle | Statut | Lot |
|---|---|---|---|
| RED-01 | **Tâches** : **Article** — depuis un incident Résolu ou Clos dont la résolution est renseignée, un brouillon d'article de connaissance ; **Revue d'incident majeur** — depuis un problème relié à au moins un incident majeur ([INC-15](processus/gestion-des-incidents.md)), une description du problème en quatre parties : symptômes et impact, chronologie, rétablissement, pistes pour l'analyse. Chaque tâche s'active à part (RED-13) | ✅ (API : éligibilité et droits, étape 1 ; conteneur : les deux tâches, étape 2 ; revue aux quatre intertitres « ### Symptômes et impact », « ### Chronologie », « ### Rétablissement », « ### Pistes pour l'analyse », dans l'ordre) | 3 |
| RED-02 | **À la demande** : un brouillon naît d'un clic, jamais d'office. Sur un incident éligible à la tâche Article et sans article relié, une **invite** le propose (« Cet incident résolu n'a pas d'article : préparer un brouillon ») ; elle se calcule sans modèle | ✅ (interface, étape 3 : encadré « Connaissance » de la fiche incident, invite calculée sans modèle, `core/components/AssistedDraft.jsx`) | 3 |
| RED-03 | **Droits** : Article, tout utilisateur qui voit l'incident ; Revue, un utilisateur qui peut modifier le problème ([PER-06](perimetres.md)). Les sources sont lues dans les **périmètres de l'utilisateur** qui demande ([OPT-13](fonctionnalites-optionnelles.md#3-contrat-entre-lapi-et-le-conteneur-des-fonctionnalités)) : un incident enfant, un CI ou un commentaire qu'il ne voit pas n'entre pas dans les sources ; le brouillon n'est donc visible, et ne se décide, que par lui (RED-09) | ✅ (API, étape 1 : droits de la demande, sources lues avec les droits du demandeur gardés à la demande ; conteneur, étape 2 : seuls les incidents majeurs et les enfants qu'il voit) | 3 |
| RED-04 | **Demande** : Demandée, En cours, Terminée ou En échec (motif affiché) ; une seule demande ouverte par tâche et par fiche (409), 20 demandes par utilisateur et par heure au plus (réglage RED-13 ; 429) ; sans compte rendu du conteneur dans le délai réglé (10 minutes par défaut, RED-13), en échec. Le brouillon arrive **entier**, jamais en flux partiel. Dans la file du modèle ([OPT-28](fonctionnalites-optionnelles.md#4-connecteur-de-modèle-de-langage)), une demande passe avant le lot suivant d'une analyse de fond | ✅ (API, étape 1 : états, 409, 429, délai ; conteneur, étape 2 : priorité sur les lots d'une analyse de fond ; affichage du motif, étape 3) | 3 |
| RED-05 | **Données envoyées**, pseudonymisées ([OPT-24](fonctionnalites-optionnelles.md#4-connecteur-de-modèle-de-langage)) : Article — titre, description, résolution et code de résolution, catégorie, service, les 20 derniers commentaires, publics et notes de travail ([SOC-24](regles-metier.md)), 1 000 caractères chacun, 8 000 en tout ; Revue — pour chaque incident majeur relié : titre, description, impact, service, résolution, **chronologie** tirée du journal d'audit (création, déclaration majeure, changements de responsable et de statut, rattachement d'enfants, résolution, avec leurs dates au format `JJ/MM/AAAA HH:mm`, dans le fuseau de l'organisation, nommé, [ORG-12](organisation.md)), incidents enfants (nombre et services), commentaires (mêmes bornes). Ni pièce jointe ni secret | ✅ (conteneur, étape 2 : 10 incidents majeurs et 20 enfants lus par incident au plus ; description et résolution coupées à 4 000 caractères ; les personnes nommées par la fiche et les auteurs des commentaires pseudonymisés comme des comptes ; la date du rattachement d'un enfant est celle de la ligne « incident parent » de son historique, tracée par [INC-16](processus/gestion-des-incidents.md) depuis #539) | 3 |
| RED-06 | **Sortie validée** ([OPT-25](fonctionnalites-optionnelles.md#4-connecteur-de-modèle-de-langage)) contre le schéma de la tâche ; brouillon rédigé en **français**, dates et heures écrites `JJ/MM/AAAA HH:mm` (heure de l'organisation). Article : type (liste de [KB-01](processus/gestion-des-connaissances.md)), titre (200), résumé (500), contenu Markdown ([KB-10](processus/gestion-des-connaissances.md), 8 000), mots-clés (10 au plus), références citées. Revue : texte de la revue en Markdown (8 000) aux quatre parties de RED-01, références citées. Non conforme : écartée, comptée, réessayée une fois | ✅ (conteneur, étape 2 ; mots-clés de 40 caractères chacun, 300 en tout) | 3 |
| RED-07 | **Faits vérifiés** : dans le brouillon, toute **référence** (`INC-…`, `PRB-…`, `CHG-…`…), toute **date** et toute **heure** (à la minute près, dans le fuseau de l'organisation, [ORG-10](organisation.md)), tout **nombre** de deux chiffres ou plus et tout **jeton** de pseudonymisation doivent figurer dans les sources envoyées. Une date ou une heure écrite sous une autre forme (« le 7 décembre », « vers 9 h ») compte comme absente. Sinon le brouillon est écarté et compté (« fait absent des sources »), réessayé une fois. Ce contrôle ne dit pas qu'un texte est juste : une cause ou un diagnostic sans chiffre reste à la relecture. Si le calibrage (RED-12) écarte à tort plus de 10 % des brouillons pour un nombre, la règle des nombres se desserre, et la nouvelle règle est consignée ici | ✅ (conteneur, étape 2 : références listées comprises ; une date « JJ/MM/AAAA » suivie d'une heure se compare en entier ; un fait se cherche entier dans les sources, « 8:47 » n'est pas dans « 08:47 » ; un jour, un mois ou une heure à un chiffre (« 8/12/2026 », « 9:12 »), « 9 heures » et chaque occurrence d'une autre forme sont contrôlés, une autre forme n'étant admise que si les sources l'écrivent ainsi, mot pour mot, #540 ; la règle des nombres reste à mesurer au calibrage, RED-12) | 3 |
| RED-08 | **Visibilité d'un article** : publié, il est lu par toute l'organisation ([PER-05](perimetres.md)) alors que l'incident ne l'était que de son périmètre. Dans un brouillon d'article, les **comptes et courriels ne sont jamais rétablis** (« l'utilisateur », « le technicien ») ; les noms d'hôte, adresses et numéros de série rétablis sont **signalés** à la relecture (« Ce brouillon cite 2 noms d'hôte du périmètre Usine ; publié, l'article sera lu par toute l'organisation »), de même qu'un brouillon qui s'appuie sur des notes de travail (« Ce brouillon s'appuie sur des notes de travail ; publié, l'article sera lu par toute l'organisation ») | ✅ (conteneur, étape 2 : comptes et courriels remplacés par « l'utilisateur » et « son adresse de courriel », avertissements dans les motifs, périmètre nommé ; un compte déclaré n'est remplacé qu'entier, jamais à l'intérieur d'un mot (« administrateur » reste intact), et un nom de forme `prenom.nom` des sources que l'annuaire connaît est déclaré comme compte au lieu d'être pris pour un nom d'hôte ; annuaire injoignable : l'article ne part pas au modèle et la demande passe En échec, à refaire (décision du mainteneur du 2026-12-09), #541 ; interface, étape 3 : affichés au-dessus de la relecture) | 3 |
| RED-09 | **Relecture et décision** ([OPT-15](fonctionnalites-optionnelles.md#3-contrat-entre-lapi-et-le-conteneur-des-fonctionnalités)) : seul le **demandeur** voit son brouillon et le décide ; les sources et le brouillon côte à côte, le brouillon modifiable. Article : « Créer le brouillon d'article » crée un article au statut **Brouillon**, relié à l'incident ([SOC-12](regles-metier.md), [RAG-09](recherche.md)). Revue : la proposition porte le texte de la revue ; « Remplir la description » remplit la description du problème si elle est vide, sinon l'ajoute dessous sous l'intertitre « Revue de l'incident majeur », par la modification du problème (en-tête `X-Tafarina-Proposal`), la description actuelle affichée. Texte gardé tel quel : **acceptée** ; modifié : **corrigée** ; « Écarter » : **rejetée** ; « Refaire » : rejetée, puis une nouvelle demande. Un brouillon n'est **jamais recalculé** : si la fiche a changé depuis la demande (clôture automatique d'un incident, [INC-10](processus/gestion-des-incidents.md), comprise), la relecture le dit (« La fiche a changé depuis ce brouillon ») et propose « Refaire » ; il reste acceptable | ✅ (API, étape 1 ; interface, étape 3 : relecture côte à côte, « Créer le brouillon d'article », « Remplir la description », « Refaire », « Écarter ») | 3 |
| RED-10 | **Auteur et origine** : l'assistance n'est pas un rédacteur. Le créateur de l'article, ou l'auteur de la modification du problème, est l'utilisateur qui accepte ; les quatre yeux de [KB-16](processus/gestion-des-connaissances.md) s'appliquent sans exception ; le journal d'audit porte l'origine « Rédaction assistée » ([OPT-08](fonctionnalites-optionnelles.md#2-activation)) | ✅ | 3 |
| RED-11 | **Mesure** : par tâche, sur 30 et 90 jours, la part des brouillons acceptés tels quels, corrigés (avec la part moyenne du texte modifiée), rejetés et expirés ; les brouillons écartés par la validation (schéma, faits) ; la durée des demandes ; pour les articles, la part publiée dans les 30 jours. Administration › Fonctionnalités optionnelles › Rédaction assistée ; les gestionnaires la lisent dans le reporting pour leurs périmètres ([REP-70](reporting.md#10-fonctionnalités-assistées), comme TRI-15 et CMA-13) | ✅ (étape 4 : `GET /api/admin/assisted-drafting/metrics` ; part modifiée = distance d'édition sur les mots, rapportée au plus long des deux textes ; publication = première version publiée de l'article, KB-15, dans les 30 jours après l'acceptation ; reporting des gestionnaires, REP-70 ; durée habituelle, médiane sur 30 jours, rendue par `GET /api/assisted-drafting/settings`) | 3 |
| RED-12 | **Calibrage** : un jeu fictif (`demo/donnees/redaction-assistee.json`) de 30 incidents résolus, avec leur résolution et leurs commentaires, et de 6 incidents majeurs, avec leur chronologie, porte les **faits attendus** de chacun. Mesure, par tâche, sur au moins un modèle exécutable dans le SI : part des brouillons conformes et sans fait absent des sources (RED-07), part couvrant au moins 80 % des faits attendus, note de relecture sur 10 brouillons ; consignée ici avant l'activation. Une tâche sous 70 % est coupée par défaut ([CMA-11](cmdb-assistee.md#3-règles)) | 🔜 (étape 4 : jeu fictif `demo/donnees/redaction-assistee.json` et mesure prêts, `tests/Tafarina.Features.Tests/DraftingCalibrationTests.cs` ; **mesuré le 2026-12-11** sur qwen2.5:7b, exécuté dans le SI : article, 29 brouillons conformes et sans fait absent sur 30 (96 %), 27 couvrant au moins 80 % des faits attendus (90 %), 1 brouillon écarté pour un fait absent ; revue d'incident majeur, 6 sur 6 (100 %) et 6 sur 6 (100 %), 1 brouillon écarté pour sa forme puis réussi au second essai ; les deux tâches au-dessus de 70 % restent proposées par défaut ; la règle des nombres de RED-07 écarte 3 % des brouillons, sous les 10 % : elle reste telle quelle ; une première mesure du même jour donnait 23 % de couverture aux articles à tort, le brouillon JSON étant lu avec ses accents échappés, corrigé dans la mesure ; reste la note de relecture sur 10 brouillons, par le mainteneur) | 3 |
| RED-13 | **Réglages** (Admin) : tâches proposées, bornes des sources (commentaires, caractères), demandes par utilisateur et par heure (20 par défaut), délai d'une demande (10 minutes par défaut) ; tracés au journal d'audit ([OPT-07](fonctionnalites-optionnelles.md#2-activation)) | ✅ (API, étape 1 : réglages, bornes et traçabilité ; interface, étape 3 : Administration › Fonctionnalités optionnelles › Rédaction assistée) | 3 |
| RED-14 | **Conservation** : celle des propositions ([OPT-17](fonctionnalites-optionnelles.md#3-contrat-entre-lapi-et-le-conteneur-des-fonctionnalités)) ; une demande est gardée 90 jours ; chaque appel au modèle est tracé sans l'invite ni la réponse en clair ([OPT-27](fonctionnalites-optionnelles.md#4-connecteur-de-modèle-de-langage)) | ✅ (API, étape 1 : demandes gardées 90 jours, supprimées avec leur fiche ; conteneur : chaque appel tracé par le connecteur, OPT-27) | 3 |

## 4. Interface

La relecture côte à côte tient dans un cadre à la hauteur de l'écran : les sources et le brouillon
défilent chacun dans le sien.

| Endroit | Contenu | Statut |
|---|---|---|
| Fiche incident (Résolu, Clos) | Encadré « Connaissance » : l'invite de RED-02, ou les articles reliés ; « Préparer un brouillon » (pastille « Assisté ») | ✅ (la tâche proposée par l'Admin, la rédaction assistée activée) |
| Fiche problème relié à un incident majeur | « Préparer la revue de l'incident majeur » (pastille « Assisté »), pour qui peut modifier le problème | ✅ (incidents reliés lus pour savoir si l'un est majeur, 10 au plus) |
| Fiche d'un exercice de continuité | « Préparer le scénario » (exercice Planifié), « Préparer un point de situation » (onglet Conduite, opération En cours), « Préparer le retour d'expérience » (onglet Constats et clôture, exercice Réalisé) ; pastille « Assisté », pour l'organisateur et les gestionnaires du périmètre | ✅ (`modules/service-continuity-management/components/ExerciseDraft.jsx` ; la relecture retouche le brouillon, puis l'accepte, le refait ou l'écarte) |
| Demande en cours (les deux fiches) | « En préparation… », avec la durée habituelle ; on peut quitter la page, le brouillon attend sur la fiche ; En échec : le motif et « Réessayer » | ✅ (demande relue toutes les 3 secondes ; durée habituelle : médiane des demandes terminées sur 30 jours, étape 4) |
| Relecture (le demandeur seul) | Sources à gauche (lecture), brouillon à droite (modifiable, aperçu Markdown), avertissements de RED-08 et « La fiche a changé depuis ce brouillon » au-dessus ; « Créer le brouillon d'article » ou « Remplir la description », « Refaire », « Écarter » | ✅ (ouverte par « Relire le brouillon » ; deux volets qui défilent chacun, l'un sous l'autre sur un écran étroit) |
| Assistance › Rédaction assistée | Réglages et mesure (`/admin/features#assisted-drafting`, Admin) | ✅ (réglages ; mesure, étape 4) |
| Administration › Fonctionnalités optionnelles › Rédaction assistée | Réglages (RED-13), mesure (RED-11) | ✅ (`AssistedDraftingSettings` : réglages ; mesure, étape 4, une tâche surtout rejetée signalée) |

## 5. API

| Route | Policy | Rôle |
|---|---|---|
| `POST /api/assisted-drafting/requests` (`task` : `article`, `review`, ou l'une des trois tâches d'un exercice, `exercise-scenario`, `situation-report`, `exercise-feedback` ; type et identifiant de la fiche) | User, fonctionnalité activée (404 sinon) | Demande (RED-02, RED-04) : 202 et son identifiant ; 403 sans le droit de RED-03 ; 409 demande déjà ouverte ; 429 au-delà de la limite |
| `GET /api/assisted-drafting/requests/{id}` | Celui qui a demandé | État de la demande, motif d'échec, identifiant de la proposition une fois Terminée |
| `GET /api/assisted-drafting/requests?targetType=…&targetId=…` | User | Ses demandes sur une fiche, les plus récentes d'abord (10) : l'état « En préparation… » se retrouve en revenant sur la fiche |
| `GET /api/assisted-drafting/settings` | User | Les tâches que l'Admin propose (RED-13) |
| `GET /api/<pratique>/{id}/proposals` | User | Les propositions de la fiche (existant, OPT-15) ; un brouillon, pour son seul demandeur (RED-09) |
| `POST /api/assisted-drafting/proposals/{id}/article` (`type`, `title`, `summary`, `content`, `keywords`, tels qu'acceptés) | Le demandeur, qui voit l'incident | Crée l'article en Brouillon, dans le périmètre de l'incident et relié à lui (RED-09), par les règles de toute création ; acceptée ou corrigée selon l'écart au brouillon. Le brouillon d'un article ne s'accepte pas par `PUT /api/incidents/{id}` (400) |
| `PUT /api/problems/{id}` avec `X-Tafarina-Proposal` | Droit de modifier le problème | Accepte la revue (RED-09, OPT-15) |
| `POST /api/<pratique>/{id}/proposals/{proposition}/reject` | User | Écarter (existant, OPT-15) |
| `GET /api/admin/assisted-drafting/metrics` | Admin | Mesure (RED-11) |
| `GET /internal/assisted-drafting/requests/{id}` | Jeton du conteneur, port interne | La demande ouverte (tâche, fiche, son périmètre nommé pour RED-08, date), le fuseau de l'organisation (RED-05) et les bornes des sources (RED-13) ; finie : 409 |
| `GET /internal/assisted-drafting/requests/{id}/records/{type}/{recordId}`, `…/comments`, `…/history` | Jeton du conteneur, port interne | Les sources d'une demande ouverte, avec les droits du demandeur gardés à la demande (RED-03, OPT-13) : un incident (vue publique, ses incidents enfants visibles) ou un problème, et leurs liens visibles ; leurs commentaires (publics, et notes de travail s'il y a droit, SOC-24) ; leur chronologie (journal d'audit, du plus ancien au plus récent). Une fiche qu'il ne voit pas : 404 |
| `POST /internal/assisted-drafting/requests/{id}/accounts` (`names`) | Jeton du conteneur, port interne | RED-08 : parmi 50 noms de forme `prenom.nom` relevés dans les sources d'une demande ouverte, ceux qui sont des comptes de l'annuaire (filtre `Ldap:UserFilter`, lu par le compte de service), dans la graphie reçue ; un nom d'une autre forme est ignoré ; plus de 50 : 400 ; annuaire injoignable : 503 ; demande finie : 409 |
| `GET /internal/assisted-drafting/requests/{id}/exercise` | Jeton du conteneur, port interne | Les sources d'une demande ouverte sur un exercice ([SCM-50](processus/gestion-de-la-continuite-des-services.md#55-assistance)) : texte, personnes et composants à pseudonymiser, fiches citables, fuseau ; exercice hors des périmètres du demandeur : 404 ; exercice sorti de l'état que la tâche demande, ou demande finie : 409 |
| `POST /internal/proposals` avec `requestId` | Jeton du conteneur, port interne | Dépose le brouillon d'une demande ouverte, de la même tâche et sur la même fiche (OPT-14) : il porte le demandeur, et termine la demande |
| `POST /internal/assisted-drafting/requests/{id}` (`status`, `reason`, `discardedSchema`, `discardedFacts`) | Jeton du conteneur, port interne | Compte rendu de la demande : En cours (la garde vivante), En échec et motif, brouillons écartés par la validation (RED-11) ; Terminée seulement une fois le brouillon déposé |

## 6. Scénarios d'acceptation

- **RED-02** — *Étant donné* un incident Résolu avec résolution et sans article relié, *quand* on ouvre sa fiche, *alors* l'invite « préparer un brouillon » s'affiche, et aucun appel au modèle n'a eu lieu.
- **RED-03** — *Étant donné* un incident majeur du périmètre Siège dont un incident enfant est du périmètre Usine, *quand* un gestionnaire du seul Siège demande la revue, *alors* le brouillon ne cite pas l'enfant d'Usine.
- **RED-07** — *Étant donné* un modèle qui répond avec une heure de rétablissement absente de l'historique, *quand* le conteneur contrôle la réponse, *alors* le brouillon est écarté, compté « fait absent des sources », et un second essai est fait.
- **RED-07** — *Étant donné* un brouillon qui écrit « rétabli vers 9 h », *quand* le conteneur contrôle la réponse, *alors* l'heure compte comme absente des sources et le brouillon est écarté.
- **RED-09** — *Étant donné* un brouillon d'article demandé par A sur un incident que B voit aussi, *quand* B ouvre la fiche, *alors* il ne voit pas le brouillon ; *quand* l'incident est clos automatiquement avant que A le relise, *alors* le brouillon n'est pas recalculé, A lit « La fiche a changé depuis ce brouillon » et peut encore l'accepter.
- **RED-08** — *Étant donné* un incident dont un commentaire cite le courriel de l'utilisateur, *quand* le brouillon d'article est prêt, *alors* il ne contient ni ce courriel ni le nom du compte.
- **RED-10** — *Étant donné* un gestionnaire qui accepte un brouillon d'article sans autre rédacteur, *quand* il veut le publier, *alors* la publication lui est refusée (KB-16), comme pour un article qu'il aurait écrit seul.
- **OPT-04** — *Étant donné* la fonctionnalité coupée, *quand* on ouvre un incident résolu, *alors* ni invite ni bouton, et `POST /api/assisted-drafting/requests` répond 404.

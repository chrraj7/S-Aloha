# 2026-12-08 — Rédaction assistée, côté conteneur (F17, étape 2)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : `features/SAloha.Features/AssistedDrafting/` — la fonctionnalité `assisted-drafting`
  déclarée par le contrôle de santé, et lue au fil (`drafting.requested`). Une demande Demandée
  est prise (En cours), sa tâche relue contre les réglages de l'Admin, ses sources lues avec les
  droits du demandeur (`DraftingSources`). Article : l'incident, sa résolution et ses derniers
  commentaires, bornés chacun et en tout, notes de travail marquées. Revue : chaque incident
  majeur relié et visible, sa chronologie tirée du journal d'audit (création, déclaration
  majeure, responsable, statuts, résolution, rattachement des enfants), datée `JJ/MM/AAAA HH:mm`
  dans le fuseau de l'organisation, nommé, et ses enfants visibles. Les personnes nommées par la
  fiche et les auteurs des commentaires sont déclarés au pseudonymiseur comme des comptes. Le
  modèle reçoit les consignes versionnées de la tâche (`DraftingTasks`, version 1) et son schéma.
  La sortie est contrôlée : forme (titre et contenu non vides, mots-clés ; revue aux quatre
  intertitres dans l'ordre), puis faits (`Facts`, RED-07 : références, dates, heures à la minute,
  nombres de deux chiffres ou plus, présents dans les sources ; autres formes de date refusées).
  Un brouillon d'article garde ses comptes et courriels en jetons, remplacés par
  « l'utilisateur » et « son adresse de courriel », et porte ses avertissements dans ses motifs.
  Le dépôt (`POST /internal/proposals` avec `requestId`) termine la demande ; le compte rendu
  suivant donne les brouillons écartés par la forme et par les faits. Connecteur : `ModelGate`
  remplace le sémaphore ; une requête à la fois, celles qu'un utilisateur attend avant les lots
  suivants d'une analyse de fond. Écart aux faits compté à part (`RejectedFacts`). L'API rend en
  plus le nom du périmètre de la demande (avertissements de RED-08).
- **Pourquoi** : deuxième étape du chantier F17 ([ADR-0030](../../decisions/adr-0030-redaction-assistee.md)).
- **Incident** : la fusion de la première étape (#534, a2db01b) est arrivée sur `main` sans
  corps ni `Signed-off-by`. Le message de la fusion squash venait d'un fichier qu'une commande
  refusée n'avait pas créé. Le contenu est celui de la PR (26 fichiers, comparés) ; `main` ne se
  réécrit pas (ADR-0010) : le job DCO de `main` est rouge sur ce seul commit, noté ici.
- **Essais** : `tests/SAloha.Features.Tests/AssistedDraftingTests.cs` — faits (présents ; heure
  absente, « vers 9 h », « le 7 décembre », date ISO, référence, nombre, à la minute près ;
  jeton qui n'est pas un nombre) ; sources d'un article (bornes, ordre, notes de travail,
  pseudonymisation des personnes, courriels, hôtes et adresses) ; chronologie d'une revue
  à l'heure de Paris, enfants et rattachements ; lecture d'un article (comptes neutres, hôte
  signalé avec le périmètre, notes de travail, fiches citées) ; forme de la revue ; priorité et
  annulation dans `ModelGate` ; de bout en bout : article déposé après un premier brouillon
  écarté pour une heure absente, revue réduite aux majeurs visibles puis en échec après deux
  faits absents, modèle en panne. `ContainerHostTests` (rédaction assistée déclarée).
  `AssistedDraftingTests` de l'API (nom du périmètre). Toutes les suites du conteneur et de
  l'API.
- **Fichiers** : `features/SAloha.Features/AssistedDrafting/` (`AssistedDrafting.cs`,
  `DraftingSources.cs`, `DraftingTasks.cs`, `Facts.cs`), `LanguageModel/ModelGate.cs`,
  `LanguageModel/LanguageModelClient.cs`, `LanguageModel/Pseudonymizer.cs`, `Host/ApiClient.cs`,
  `Host/ContainerHost.cs`, `backend/Core/Features/AssistedDrafting.cs`, leurs tests
- **Documentation** : `docs/reference/redaction-assistee.md` (RED-01, RED-03 à RED-07, RED-14 ✅ ;
  RED-08 côté conteneur), `docs/reference/fonctionnalites-optionnelles.md` (OPT-28, connecteur),
  `docs/reference/architecture.md`, `docs/reference/processus/readme.md` (480 ✅, 6 🔜),
  `docs/plan-action.md`, note du journal des versions
- **Commit** : F17 étape 2 (#535)

# 🏢 Organisation

> Identité et heure de l'organisation qui emploie Tafarina, réglées par l'Admin
> (Administration › Organisation). Le nom et le logo de l'organisation passent en premier,
> Tafarina reste nommé ; toutes les heures se lisent et se calculent dans le fuseau de
> l'organisation. Préfixe des règles : **ORG**. Décision :
> [ADR-0029](../decisions/adr-0029-identite-et-heure-de-l-organisation.md).

<sub>[← Documentation](../readme.md) · [Administration](administration.md) · [Règles métier](regles-metier.md) · [Frontend](frontend.md) · [Exploitation](exploitation.md)</sub>

## 1. Objectif

Que chacun reconnaisse l'outil de son organisation, et que « aujourd'hui », « en retard » ou
« 09:12 » veuillent dire la même chose pour tous, à Paris comme à Mahajanga ou à Papeete.

## 2. Règles

### Identité

| ID | Règle | Statut | Lot |
|---|---|---|---|
| ORG-01 | **Réglage unique** (Admin) : Administration › Organisation, une seule ligne en base ; chaque modification est tracée au journal d'audit (type `parametre`, référence « Organisation », champ, avant et après ; pour un logo : « remplacé » ou « retiré », jamais son contenu) | ✅ (table `OrganisationSettings` et logos à part, `OrganisationLogos` ; journal : un champ par modification, « remplacé » ou « retiré » pour un logo ; filtre « Organisation » du journal d'audit) | 3 |
| ORG-02 | **Sans réglage, rien ne change** : sans nom, l'interface affiche « Tafarina » et « Gestion des services IT » ; sans logo, l'emblème de Tafarina | ✅ (sans réglage : en-tête, connexion, onglet, courriels et pages d'erreur comme avant) | 3 |
| ORG-03 | **Nom** (100 caractères) et **nom court** (20, le nom par défaut). Ils paraissent dans l'en-tête du panneau de navigation (nom et logo), le titre de l'onglet (« <nom court> · Tafarina », précédé du titre de la page ouverte : « Incidents · <nom court> · Tafarina »), la page de connexion, l'objet des courriels (« <nom court> : 3 nouvelles notifications ») et les pages d'erreur | ✅ (panneau, tiroir et barre mobile ; onglet ; carte de connexion ; objet des courriels, essai compris ; le nom court se rabat sur le nom) | 3 |
| ORG-04 | **Co-marquage** : Tafarina reste nommé (sous le nom de l'organisation dans le panneau, « avec Tafarina » sur la page de connexion) ; le lien « Code source · AGPLv3 » reste sur la page de connexion et au pied de la navigation, sans réglage pour l'ôter ([ADR-0006](../decisions/adr-0006-licence-agplv3.md)) | ✅ (« Tafarina » sous le nom dans le panneau, « avec Tafarina » sur la carte de connexion ; le lien « Code source · AGPLv3 » reste, aucun champ ne l'ôte) | 3 |
| ORG-05 | **Logo** : une version pour le thème clair, une pour le thème sombre (facultative : à défaut, la claire) ; PNG ou WebP, 512 Ko au plus, de 32 à 2 048 pixels de côté ; type reconnu sur la signature du fichier, pas sur son nom ; SVG et tout autre format refusés (400). Gardé en base, servi par l'API avec un type fixe et `X-Content-Type-Options: nosniff` | ✅ (`LogoImage` : signature PNG ou WebP — VP8, VP8L, VP8X —, dimensions lues dans l'en-tête, sans bibliothèque ; type fixe, `nosniff`, cache long avec l'empreinte ; panneau sur fond sombre : version sombre, à défaut la claire ; carte de connexion : celle du thème) | 3 |
| ORG-06 | **Page de connexion** : un message (300 caractères, texte brut) et le **contact du support** (courriel, téléphone, lien http(s)), repris sur les pages d'erreur et au pied des courriels | ✅ (message en texte brut ; courriel, téléphone et lien http(s) vérifiés ; repris sur la carte de connexion, les pages d'erreur et au pied des courriels) | 3 |
| ORG-07 | **Lecture publique** : `GET /api/organisation`, sans connexion, ne rend que le nom, le nom court, la présence et la version des logos, le message, le contact et le fuseau | ✅ (`timeZone`, `name`, `shortName`, `loginMessage`, `support`, `logos` ; rien d'autre, vérifié par les tests) | 3 |

### Heure

| ID | Règle | Statut | Lot |
|---|---|---|---|
| ORG-10 | **Fuseau de l'organisation** : un nom IANA connu du système (400 sinon). À la mise à niveau : `Discovery:TimeZone` s'il est réglé, sinon `Europe/Paris`. Un fuseau devenu introuvable met la page Santé en « Dégradé » avec le motif ; jamais de repli silencieux sur UTC | ✅ (réglage, valeur initiale au démarrage si la ligne manque, nom IANA exigé : un nom Windows est refusé ; Santé : « Heure de l'organisation » ; l'image de l'API porte tzdata, vérifié le 2026-12-07) | 3 |
| ORG-11 | **Instants et dates du calendrier** : un instant (création, résolution, journal d'audit) est stocké en UTC ; une **date du calendrier** (échéance, date de revue, jour férié, dates de validité) n'a pas de fuseau : elle s'affiche telle que saisie, jamais convertie | ✅ (API : comparées à la date du jour de l'organisation, sans conversion ; interface : affichées et saisies telles quelles, `calendarFr` de `core/fields.js` ; l'échéance d'une demande saisie au jour court jusqu'à minuit, heure de l'organisation, une échéance calculée par le délai du modèle reste un instant) | 3 |
| ORG-12 | **Aujourd'hui** : côté serveur, la date du jour, le lendemain d'une échéance (retard, [PRB-19](processus/gestion-des-problemes.md)), les bornes de jour, de semaine et de mois de la console et du reporting, l'année des références ([SOC-01](regles-metier.md)) et la date de revue par défaut ([KB-11](processus/gestion-des-connaissances.md)) se calculent dans le fuseau de l'organisation | ✅ (`OrganisationClock` : console, reporting, retards, échéances des demandes comparées à minuit de l'organisation, bornes du journal d'audit, regroupement par mois, année des références, revue par défaut ; les courbes du reporting avancent de jour en jour dans ce calendrier, un jour de changement d'heure compris, #939) | 3 |
| ORG-13 | **Affichage** : toute heure s'affiche dans le fuseau de l'organisation, pour tous les utilisateurs ; quand le fuseau du poste diffère, le décalage suit l'heure (« 09:12 UTC+1 »). Les exports CSV ([SOC-19](regles-metier.md)) donnent les heures dans ce fuseau et le nomment dans l'en-tête de la colonne | ✅ (`core/fields.js`, fuseau lu sans connexion au chargement de l'application ; décalage affiché quand celui du poste diffère à cet instant ; exports CSV du reporting et du journal d'audit, en-tête « Début (Europe/Paris) ») | 3 |
| ORG-14 | **Saisie** : un champ « date et heure » (formulaires, périodes de gel, prise de connaissance d'un incident) se lit dans le fuseau de l'organisation, quel que soit le poste, et le dit à côté du champ | ✅ (formulaires, périodes de gel, prise de connaissance d'un incident, envoi d'une déclaration : « Heure de Paris » sous le champ ; une heure sautée au passage à l'heure d'été passe une heure plus tard) | 3 |
| ORG-15 | **Services** : un service sans fuseau ([SLM-14](processus/gestion-des-niveaux-de-service.md)) compte ses SLA dans le fuseau de l'organisation, et non plus en UTC | ✅ (les échéances SLA se calculent à la création : un incident antérieur garde les siennes) | 3 |
| ORG-16 | **Calendrier ouvré par défaut** (jours, plage horaire, jours fériés) : il préremplit un nouveau service, sans effet sur les services existants | ✅ (`GET /api/organisation/calendar` ; préremplit le formulaire d'un nouveau service sans remplacer une saisie ; réglé dans Administration › Organisation, carte Heure) | 3 |
| ORG-17 | **Découverte** : les fenêtres de scan ([CFG-46](processus/gestion-de-la-configuration.md)) suivent le fuseau de l'organisation ; `Discovery:TimeZone` ne sert plus qu'à la valeur initiale (ORG-10) | ✅ (fuseau relu à chaque passage du planificateur) | 3 |
| ORG-18 | **Résumé quotidien** ([SOC-22](regles-metier.md#8-notifications)) : envoyé une fois par jour à l'heure réglée (07:30 par défaut), dans le fuseau de l'organisation, avec les notifications reçues depuis le précédent | ✅ (au premier relevé après l'heure réglée, 07:30 par défaut) | 3 |

## 3. Interface

| Endroit | Contenu | Statut |
|---|---|---|
| Administration › Organisation (Admin) | Deux cartes, Identité et Heure ; à côté de l'identité, un **aperçu** de l'en-tête du panneau et de la page de connexion, dans les deux thèmes ; dépôt et retrait des logos ; fuseau choisi dans une liste avec recherche, l'heure actuelle de l'organisation affichée | ✅ (carte Identité : nom, nom court, message, contact, logos clair et sombre, aperçu du panneau et de la carte de connexion en clair et en sombre ; carte Heure) |
| Panneau de navigation | En tête : logo et nom de l'organisation, « Tafarina » dessous ; sans réglage, l'en-tête actuel | ✅ |
| Page de connexion | Logo et nom de l'organisation, « avec Tafarina », message, contact du support ; le panneau de marque et les quatre blocs restent | ✅ |
| Champs « date et heure » | Le fuseau à côté du champ (« heure de Paris ») | ✅ |

![Administration › Organisation, sans réglage, comme la pile de démonstration](../screenshots/30-administration-organisation.png)

## 4. API

| Route | Policy | Rôle |
|---|---|---|
| `GET /api/organisation` | Aucune | Lecture publique (ORG-07) : `timeZone`, `name`, `shortName` (à défaut, le nom), `loginMessage`, `support` (`email`, `phone`, `url`), `logos` (`clair`, `sombre` : empreinte ou null) |
| `GET /api/organisation/calendar` | User | Calendrier ouvré par défaut et fuseau, pour le formulaire d'un nouveau service (ORG-16) |
| `GET /api/organisation/logo?theme=clair\|sombre` | Aucune | Le logo (ORG-05), en cache avec son empreinte ; 404 sans logo |
| `GET/PUT /api/admin/settings/organisation` | Admin | Identité et heure (ORG-01 à ORG-18) : `name`, `shortName`, `loginMessage`, `supportEmail`, `supportPhone`, `supportUrl`, `timeZone`, `defaultWorkingDays`, `defaultOpeningTime`, `defaultClosingTime`, `defaultHolidays`, `digestTime` ; **un champ absent reste inchangé** (chaque carte s'enregistre à part), une valeur vide efface un champ facultatif ; la lecture rend aussi `support`, `logos`, `localNow` (l'heure de l'organisation) et `problem` (fuseau introuvable) ; 400 : nom, nom court ou message trop longs, caractère de contrôle dans un nom, courriel, téléphone ou lien du support invalides, fuseau inconnu ou non IANA, calendrier invalide (règles de SLM-14), heure du résumé hors `HH:mm` |
| `PUT/DELETE /api/admin/settings/organisation/logo?theme=clair\|sombre` | Admin | Dépôt (fichier `file` d'un formulaire) et retrait d'un logo (ORG-05) ; rendent `{ clair, sombre }` ; 400 : thème inconnu, fichier absent, trop lourd, format non reconnu ou dimensions hors bornes |

## 5. Hors de cette version

- **Identité réglementaire** : raison sociale, identifiant légal, catégorie NIS 2 par défaut
  ([NIS-01](processus/conformite-nis2.md)), contacts RSSI et DPO pour les
  [déclarations](processus/declarations-reglementaires.md).
- Préférence de fuseau par utilisateur ; fuseau par périmètre.
- Couleurs de l'organisation : le langage visuel reste celui de Tafarina
  ([ADR-0021](../decisions/adr-0021-langage-visuel-v2-sombre-et-nouvel-embleme.md)).

## 6. Scénarios d'acceptation

- **ORG-02** — *Étant donné* une installation mise à niveau sans réglage, *quand* on ouvre la page de connexion, *alors* elle est identique à celle de la version précédente.
- **ORG-04** — *Étant donné* un nom et un logo réglés, *quand* on ouvre la page de connexion, *alors* le lien « Code source · AGPLv3 » y figure, et aucun réglage ne permet de le retirer.
- **ORG-05** — *Étant donné* un fichier SVG renommé en `.png`, *quand* l'Admin le dépose, *alors* 400 (signature non reconnue).
- **ORG-11** — *Étant donné* une action d'échéance le 7 décembre et un poste réglé sur Pacific/Tahiti, *quand* on l'affiche, *alors* « 07/12/2026 ».
- **ORG-12** — *Étant donné* l'organisation sur Pacific/Tahiti (UTC−10) et une action d'échéance le 7 décembre, *quand* il est 14 h le 7 décembre à Papeete, *alors* l'action n'est pas en retard ; elle l'est le 8 décembre à 00 h 00, heure de Papeete.
- **ORG-13** — *Étant donné* l'organisation sur Europe/Paris et un poste sur Indian/Antananarivo, *quand* on affiche un incident créé à 08:12 UTC en hiver, *alors* « 09:12 UTC+1 ».
- **ORG-15** — *Étant donné* un service ouvert de 08:00 à 18:00, sans fuseau, et l'organisation sur Europe/Paris, *quand* un incident est créé à 17:30 heure de Paris, *alors* son SLA ne compte que 30 minutes avant la fermeture.

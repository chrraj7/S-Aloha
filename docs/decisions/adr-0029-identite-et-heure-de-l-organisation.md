# ADR-0029 — Identité et heure de l'organisation, réglées par l'Admin

<sub>[← Documentation](../readme.md) · [Toutes les décisions](readme.md)</sub>

- **Date** : 2026-12-07
- **Statut** : proposé
- **Décideur** : Leipa

## Contexte

S-Aloha n'a pas de notion d'organisation. Son nom est écrit en dur dans l'interface et dans
les courriels ; aucun logo ne se règle. Le temps vient de quatre sources qui ne s'accordent
pas :

- le serveur calcule « aujourd'hui » en UTC (`DateTime.UtcNow.Date`, une vingtaine
  d'endroits : console, reporting, retard « à partir du lendemain », date de revue d'un
  article, année des références) ;
- l'interface affiche les heures au fuseau du navigateur, et convertit aussi les dates sans
  heure, stockées à minuit UTC : à l'ouest de Greenwich, une échéance s'affiche la veille ;
- un service sans fuseau compte ses SLA en UTC ([SLM-14](../reference/processus/gestion-des-niveaux-de-service.md)) ;
- les fenêtres de la découverte suivent une variable d'environnement (`Discovery:TimeZone`).

À Papeete (UTC−10), une action passe ainsi « en retard » à 14 h le jour même de son échéance ;
dans une équipe entre Paris et Mahajanga, une même heure affichée ne désigne pas le même
instant pour tous. Le résumé quotidien des courriels part 24 heures après le précédent, à une
heure qui dérive.

## Décision

1. **Un réglage de l'Admin**, Administration › Organisation, une seule ligne en base comme la
   messagerie ([ADM-60](../reference/administration.md#7-messagerie-et-stockage)), tracé au
   journal d'audit. Deux blocs dans cette version : **Identité** et **Heure**. Préfixe des
   règles : **ORG**.
2. **Sans réglage, rien ne change à l'écran** : sans nom, l'interface dit « S-Aloha » et
   « Gestion des services IT » ; sans logo, elle montre l'emblème. Le fuseau, lui, prend une
   valeur dès la mise à niveau (point 4).
3. **Co-marquage, pas de marque blanche.** Le nom et le logo de l'organisation passent en
   premier (panneau de navigation, page de connexion, titre de l'onglet, objet des courriels) ;
   « S-Aloha » reste nommé ; le lien « Code source · AGPLv3 » ne se règle pas
   ([ADR-0006](adr-0006-licence-agplv3.md) : section 13, et mentions légales de toute
   interface interactive, section 5 d).
4. **Une heure de référence : celle de l'organisation.** Les instants restent stockés en UTC.
   « Aujourd'hui », les retards, les bornes du reporting, l'année des références, le résumé
   quotidien et les fenêtres de la découverte se calculent dans le fuseau de l'organisation ;
   toutes les heures s'affichent dans ce fuseau, **pour tous les utilisateurs**, avec le
   décalage quand le poste est ailleurs. Une **date du calendrier** (échéance, date de revue,
   jour férié) n'a pas de fuseau : elle n'est jamais convertie. À la mise à niveau, le fuseau
   vaut `Discovery:TimeZone` s'il est réglé, sinon `Europe/Paris`.
5. **Un service sans fuseau suit celui de l'organisation**, et non plus UTC ; le journal des
   versions l'annonce.
6. **Logo sans risque** : PNG ou WebP (jamais SVG, qui peut porter du script), 512 Ko au plus,
   type vérifié sur le contenu ; gardé en base, pas dans le stockage S3 qui est optionnel ;
   servi par l'application, sans changement de la CSP ([ADR-0018](adr-0018-jeton-en-cookie-httponly-et-csp.md)).
7. **Lisible sans connexion** : la page de connexion et l'application mobile lisent le nom, le
   logo, le message et le contact par une route publique, qui ne rend rien d'autre.

## Conséquences

- Une vingtaine d'appels à `DateTime.UtcNow.Date` passent par une horloge de l'organisation ;
  les tests couvrent un fuseau à l'ouest (UTC−10) et un à l'est (UTC+11).
- Toute date affichée passe déjà par `frontend/src/core/fields.js` (constat 93 de F15) : le
  fuseau s'y applique en un seul endroit ; les dates du calendrier y ont leur propre fonction.
- Les champs « date et heure » se saisissent dans le fuseau de l'organisation, quel que soit
  le poste.
- L'image de l'API doit porter la base des fuseaux (tzdata) ; un fuseau introuvable met la
  page Santé en « Dégradé », jamais un repli silencieux sur UTC.
- `Discovery:TimeZone` ne sert plus qu'à la valeur initiale ; il sort de la documentation
  d'exploitation à la version suivante.
- Les SLA d'un service sans fuseau se comptent désormais aux heures de l'organisation.

## Alternatives envisagées

- **Marque blanche complète** (S-Aloha jamais nommé) — écartée par le mainteneur : la licence
  impose de toute façon les mentions légales et l'accès au code ; un fork peut toujours tout
  changer, le réglage n'a pas à le faciliter.
- **Heures au fuseau du poste** (comportement actuel) — écarté : dans une équipe répartie, la
  même heure affichée ne désigne pas le même instant ; les échanges (« rétabli à 09:12 »)
  deviennent ambigus.
- **Une préférence de fuseau par utilisateur** — reportée : à ajouter si un besoin réel
  apparaît ; le décalage affiché suffit à lever l'ambiguïté.
- **Un fuseau par périmètre** (un site, un fuseau) — reporté : les services portent déjà le
  leur pour les SLA ; un second niveau compliquerait chaque calcul de jour.
- **Logo dans le stockage S3** — écarté : le stockage est optionnel, la page de connexion ne
  doit pas en dépendre.
- **SVG accepté après nettoyage** — écarté pour cette version : un nettoyeur de SVG est une
  surface de plus, pour un gain faible.
- **Identité réglementaire** (raison sociale, identifiant légal, catégorie NIS 2 par défaut,
  contacts RSSI et DPO) — reportée à un second lot, avec un besoin réel des évaluations NIS 2
  ou des déclarations.

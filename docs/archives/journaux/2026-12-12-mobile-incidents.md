# 2026-12-12 — L'application mobile traite les incidents

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : [S-Aloha Mobile](https://github.com/chrraj7/S-Aloha-mobile) atteint le jalon « Mobile MVP » de sa
  feuille de route, hors essais sur appareil (S-Aloha Mobile#16 et #17). L'accueil devient le registre des
  incidents : recherche par référence ou titre, vues (tous, les miens, majeurs, SLA en risque), filtre de
  statut, appliqués par l'API, une page de 20 à la fois. La fiche montre l'état et le SLA, l'affectation, la
  classification, les heures, la résolution et les commentaires, et propose ce que le graphe des statuts de
  l'API permet : prendre en charge, démarrer, mettre en attente avec son motif, reprendre, résoudre avec la
  résolution et son code, rouvrir avec un motif, clore ; l'ajout d'un commentaire, public ou note de travail.
  L'API n'ayant pas de modification partielle, la fiche est relue juste avant l'écriture et tous les autres
  champs sont renvoyés tels quels. Les heures s'affichent au fuseau de l'organisation, suivies du décalage
  quand l'appareil est ailleurs (ORG-11, ORG-13).
- **Défauts corrigés au passage** dans le client : appels sans délai d'attente, réponse non JSON signalée
  comme une erreur de syntaxe, erreurs 403 et 404 sans message lisible, registre entier téléchargé pour vingt
  lignes, écran de connexion non défilable, connexion envoyée avec un identifiant vide.
- **Vérifié** : contrôles du dépôt mobile verts (types, 35 tests unitaires, dépendances, export) ; client
  exécuté par Node.js contre la pile de démonstration de `main` et, pour la lecture, contre les images
  publiées de la v1.1.1, avec les trois comptes de démonstration ; une modification sans changement de chaque
  incident ouvert ne déplace que la date de mise à jour ; écrans déroulés dans un navigateur sans écran en
  390 × 844. Les écrans n'ont pas été lancés sur un appareil.
- **Suite, le même jour** (S-Aloha Mobile#18 et #19) : déclaration d'un incident (titre, description, impact,
  urgence, marque sécurité, et les services, catégories, canal et périmètre proposés par l'organisation) ;
  affectation à une personne ou à un groupe trouvés dans l'annuaire, le passage à un autre groupe exigeant son
  motif (INC-17) ; modification des champs d'un incident ouvert, où seuls les champs changés sont écrits sur
  la fiche relue juste avant. Éprouvé sur le laboratoire (`main` du 2026-12-09) par le client et par les
  écrans, avec des incidents d'essai supprimés ensuite.
- **Suite, l'après-midi et le soir** (S-Aloha Mobile#20 à #33) : demandes de service, problèmes et changements
  (registre avec recherche, « les miens », statut et tri ; fiche et commentaires) ; traitement d'une demande
  (approuver, rejeter avec son motif, prendre, satisfaire, contester, confirmer, annuler), ses tâches et son
  enquête de satisfaction, sa soumission depuis le catalogue, pour soi ou pour une personne de l'annuaire ;
  utilisateur affecté d'un incident ; compteurs en tête de l'accueil, chacun ouvrant sa liste filtrée ;
  historique d'un enregistrement (journal d'audit) ; écran du compte, avec le rôle sur chaque périmètre ;
  liens d'un enregistrement (incident parent et enfants, enregistrements reliés dans les deux sens), lier et
  délier par référence, rattacher un incident ouvert à un parent ou l'en détacher (INC-16) ; incident majeur
  déclaré ou retiré par un gestionnaire, dès la déclaration ou ensuite, avec ce qu'il implique (INC-13,
  INC-15) ; modification d'un incident résolu, ou clos par un gestionnaire (SOC-15) ; retrait de son propre
  commentaire ; vues cumulables du registre des incidents, filtre par personne ou par équipe, tri par
  priorité, statut ou échéance selon le registre. Le tri (`sort`) n'existe pas dans la v1.1.1 : l'application
  contrôle l'ordre de la page reçue et dit que le registre reste du plus récent au plus ancien plutôt que
  d'afficher un ordre qu'il n'a pas.
- **Décision** (mainteneur, le soir) : **pas d'évolution de l'API pour le mobile**. Le client s'en tient aux
  routes existantes ; ce qui demanderait une évolution (notifications push, qui supposent d'enregistrer
  l'appareil auprès du serveur ; filtres par priorité, catégorie ou période ; tri des incidents par échéance ;
  renouvellement du jeton) n'est pas prévu.
- **Vérifié** (#20 à #33) : contrôles du dépôt mobile verts à chaque PR (types, 102 tests unitaires en fin de
  journée, dépendances, export) ; #20 à #25 éprouvées sur le laboratoire (`main` du 2026-12-09) par le client et
  par les écrans, données d'essai supprimées ensuite ; #26 à #33 déroulées dans un navigateur sans écran,
  depuis l'export web, contre une API simulée reprenant les formes, les règles et les messages lus dans le code
  de S-Aloha, et pour le tri contre une API qui l'ignore comme la v1.1.1. Aucun écran lancé sur un appareil.
- **Suite, la nuit** (S-Aloha Mobile#34 à #47) : la feuille de route du mobile s'aligne sur la décision (section
  « Out of Scope » : ce qui demanderait une route nouvelle ou modifiée) ; notifications que S-Aloha garde pour
  l'utilisateur, avec le compteur de non-lues sur l'accueil, à la place des notifications push ; avertissement dans
  les 30 dernières minutes de la session, l'échéance lue dans le jeton lui-même ; articles de connaissance, éléments
  de configuration et services en lecture, ouverts aussi depuis un lien ; recherche par référence ou par mots ;
  requalification d'une demande en incident ou en changement (REQ-12) et tâche confiée à une personne ou à une équipe ;
  un gestionnaire fait avancer un problème (analyse, erreur connue et contournement, résolution avec la cause racine,
  clôture avec son code, réouverture) ; un changement s'évalue avec ses plans, s'autorise ou se rejette, se planifie
  avec des heures saisies au fuseau de l'organisation (ORG-13), se met en œuvre et se clôt avec son résultat et, au
  besoin, sa revue post-implémentation ; cas similaires à relier ; indicateurs des 30 derniers jours (santé, chiffres
  clés, volume, travail ouvert par priorité) et compteurs des problèmes à qualifier et des changements à autoriser ;
  prise en charge depuis le registre ; écran couvert dès que l'application quitte le premier plan ; test de
  connexion ; choix du serveur S-Aloha, gardé dans le stockage sécurisé.
- **Vérifié** (#34 à #47) : contrôles du dépôt mobile verts à chaque PR (136 tests unitaires en fin de nuit) ; chaque
  écran déroulé dans un navigateur sans écran, depuis l'export web, contre des API simulées tirées du code de S-Aloha,
  refus compris. Ni laboratoire, ni appareil.
- **Puis** (S-Aloha Mobile#48 à #50) : filtres et ordre de chaque registre gardés d'une session à l'autre, rattachés
  au serveur ; tablettes et paysage (largeur de lecture centrée, jusqu'à cinq compteurs par ligne, orientation de
  l'appareil suivie) ; thèmes clair et sombre, selon l'apparence du système au lancement ou le choix de l'écran du
  compte, le thème clair, nouveau, gardant un contraste d'au moins 4,5:1 (WCAG AA) vérifié par les tests. Contrôles
  verts (144 tests unitaires), écrans déroulés dans un navigateur sans écran ; ni laboratoire, ni appareil.
- **Enfin** (S-Aloha Mobile#51 et #52) : enregistrements épinglés et récemment consultés, sur un écran à eux, gardés
  sur l'appareil par serveur et sous les 2 048 octets que certains Android acceptent par valeur ; relecture des données
  au retour au premier plan après 30 secondes d'absence (appel, autre application, écran verrouillé), et heure de la
  dernière mise à jour sur les registres. Contrôles verts (149 tests unitaires), écrans déroulés dans un navigateur
  sans écran ; ni laboratoire, ni appareil.
- **Et encore** (S-Aloha Mobile#53 et #54) : « My work », les listes de la console web (ce qui est confié à
  l'utilisateur ou attendu de lui ; le pilotage pour un gestionnaire), cinq lignes et le total de chacune ; recherche des
  personnes et des équipes dans l'annuaire, et passage d'un nom (ou du responsable d'un incident) à ses incidents.
  Contrôles verts (152 tests unitaires), écrans déroulés dans un navigateur sans écran ; ni laboratoire, ni appareil.
- **Reste** : essais sur iOS et Android ; ce qui demande un module natif (pièces jointes, mode hors ligne, alertes
  locales, biométrie, blocage des captures, certificats auto-signés) ; accessibilité éprouvée au lecteur d'écran ;
  changement de thème sans redémarrage ; publication dans les magasins.
- **Documentation** : `docs/plan-action.md` (état, actions en attente, feuille de route), `docs/reference/produit.md`,
  `README.md` ; la suite du soir dans une seule PR de documentation, à la demande du mainteneur, puis celle de la nuit
  (#34 à #47) dans une seconde, #48 à #50 dans une troisième, #51 et #52 dans une quatrième, #53 et #54 dans une cinquième
- **Commit** : L'application mobile traite les incidents

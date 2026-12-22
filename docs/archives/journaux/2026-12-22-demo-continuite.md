# 2026-12-22 — Mode démonstration : la continuité des services chargée avec le reste

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : `demo/donnees/charger.py` charge un scénario de continuité (F20), par l'API comme le reste.
  - **L'histoire** : l'organisation a prouvé qu'elle sait rétablir son accès distant ; sa messagerie ne
    tient pas son objectif, et un exercice se prépare pour le vérifier.
  - **Cinq exercices, dans leurs cinq états** : une reprise de l'accès distant, simulation réalisée en
    1,9 h pour un RTO de 2 h, deux constats avec leur suite (une amélioration, une acceptation), close ;
    une crise sur table réalisée, dont le retour d'expérience est attendu ; une reprise de la messagerie
    Préparée, plan dressé ; une reprise de l'ERP planifiée ; une bascule de l'impression annulée.
  - **Le reste** : un objectif de l'indice à 75, à six mois ; onze points de préparation tenus sur
    vingt-sept (neuf prouvés par un article, deux points sensibles par une mention) ; le dossier hors
    ligne produit ; l'état de la résilience joint à une exigence de continuité de l'évaluation NIS 2.
  - **De vraies procédures** : cinq articles de type Procédure, publiés, reliés aux fiches du pare-feu,
    de la passerelle VPN, de la baie, du serveur de messagerie et de la base de l'ERP. Jusqu'ici, toute
    fiche « avec procédure » renvoyait au premier article publié, sans rapport avec le composant.
  - **Durées revues** : pare-feu 0,5 h et passerelle 1 h, au site de secours, pour que l'accès distant
    tienne son RTO de 2 h sur le papier (1,5 h), condition du niveau Préparé.
- **Ce que la pile neuve affiche** (mesuré sur une pile locale de `main` `999230f6` : base, annuaire,
  API) : indice 58 sur 100, 70 pour les services de criticité Élevée ; accès distant au niveau 5,
  Éprouvé ; messagerie et ERP au niveau 2, Cadré (durées estimées de 12 h et 13 h au-delà des RTO de
  6 h et 8 h, procédures manquantes) ; impression au niveau 1. Préparation : 40,7 %.
- **Par l'API seule** (décision du mainteneur du 2026-12-22) : rien n'est antidaté. Les exercices sont
  datés du chargement ; la courbe d'évolution est vide jusqu'au premier relevé du lundi ; aucune
  opération n'est laissée en cours, elle afficherait vite une durée sans rapport avec son RTO.
- **À savoir** : l'accès distant sort « preuve à confirmer », l'incident majeur du VPN chargé le même
  jour l'ayant touché depuis l'épreuve (SCM-37) ; son temps de reprise mesuré (1,9 h) dépasse la durée
  estimée (1,5 h), écart signalé sans blocage (SCM-20).
- **Recette** : `scripts/recette.py` n'est pas touché, c'est un outillage de vérification ; lui faire
  attendre au moins cinq exercices est une suite possible, à la main du mainteneur.
- **Non fait** : les captures d'écran restent celles d'avant ; le tri assisté n'a pas été rechargé sur
  la pile d'essai (conteneur des fonctionnalités non démarré).
- **Documentation** : `docs/reference/exploitation.md` (§ Mode démonstration), `changelog.d/demo-continuite.md`
- **Commit** : Mode démonstration, scénario de continuité

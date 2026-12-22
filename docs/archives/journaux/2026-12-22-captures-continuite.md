# 2026-12-22 — Captures de la continuité reprises sur les données de la démonstration

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : huit captures, en 1440 × 900, thème par défaut, navigateur lancé en français.
  - **Reprises** : 31 (carte de la messagerie), 32 (plan de reconstruction), 33 (résilience), 34
    (capacité de reconstruction), 35 (conduite d'une opération), 36 (programme annuel).
  - **Nouvelles** : 37 (Pratiques › Continuité › Préparation) et 38 (dossier hors ligne, contenu à
    imprimer affiché), que l'étape 8 de F20 n'avait pas pu prendre, la préparation étant vide.
- **Où** : sur une pile de démonstration locale neuve (`docker-compose.demo.yml` : base, annuaire, API
  et interface de `main` `1da819a9`), chargée par `demo/donnees/charger.py` avec son scénario de
  continuité. **Aucune retouche en base**, à la différence des captures de l'étape 8.
  - 34 : indice 58, objectif 75 à six mois, écart −17, préparation 40,7 %, dossier produit le jour même.
  - 35 : l'exercice préparé de la messagerie, démarré par l'API ; son départ est reculé de 2 h 40 par
    la saisie après coup (SCM-18), ce que la page dit (« saisi après coup ») ; une étape faite, une en
    cours, deux entrées au journal.
  - 36 : pris après ce départ, l'exercice de la messagerie y est donc En cours.
  - 31 à 33 : compte `demo.admin`, comme à l'origine ; 34 à 38 : compte `demo.manager`.
- **Relecture** : chaque image relue ; aucun enregistrement d'essai, aucune adresse interne, aucune
  erreur JavaScript ; les dates s'écrivent à la française, champ de l'échéance compris.
- **Vu au passage** : sur 35, la reprise projetée tombe le lendemain et s'affiche « 03:21 », sans son
  jour (défaut mineur déjà confié, #801).
- **Non fait** : le README et l'accueil du site citent toujours les mêmes fichiers ; les captures 37
  et 38 n'y figurent pas encore, elles viendront avec la refonte des textes.
- **Documentation** : `docs/reference/processus/gestion-de-la-continuite-des-services.md` (§ 5.4)
- **Commit** : Captures de la continuité reprises sur la démonstration

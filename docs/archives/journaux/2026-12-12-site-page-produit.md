# 2026-12-12 — Site : page produit, documentation d'usage seulement

<sub>[← Archives](../readme.md)</sub>

Demande du mainteneur : un site soigné, transparent sans tout exposer ; les décisions et
le reste du fonctionnement interne n'ont pas à y figurer.

- **Périmètre du site** : il publie la documentation d'usage (référence, pratiques ITIL,
  installation, sécurité, architecture) et la page de soutien. Les décisions (ADR) et le
  plan d'action rejoignent les archives et le protocole parmi les pages non publiées
  (`exclude_docs`). Elles restent dans le dépôt : rien n'est retiré ni déplacé.
- **Liens** : sur le site, un lien vers une page non publiée devient du texte (« ADR-0031 »
  sans lien) au lieu de mener au dépôt ; un lien vers un fichier hors de `docs/` (README,
  licence) mène toujours au dépôt. Le bouton « modifier cette page » est retiré.
- **Accueil** : la page d'accueil du site est une page produit, sans l'index de
  `docs/readme.md` (qui reste celui du dépôt) : premier écran sombre avec la console, les
  trois aides (tri assisté, CMDB assistée, serveur MCP) chacune avec sa capture, la
  cartographie et la résilience, les pratiques, « chez vous et libre », l'essai en deux
  commandes, les suites (installer, sécurité, contribuer, soutenir).
- **Notes internes** (demande du mainteneur après relecture de l'aperçu) : la référence
  sert aussi de suivi à qui contribue (codes de chantier, étapes, dates de décision,
  numéros de PR, renvois aux décisions, colonne « Lot »). Le site ne les montre plus ; les
  fichiers du dépôt les gardent, et aucun énoncé de règle n'est modifié. Le crochet les
  retire à la construction, par formes sûres (une parenthèse faite de ces seules notes,
  une note dans une parenthèse, une phrase « Décision : … ») ; les passages de prose
  réservés au dépôt (avancement, mode d'emploi pour implémenter, détail de l'intégration
  continue) sont encadrés de `<!-- site:hors -->` dans les sources. La pratique abandonnée
  (évaluations sur référentiels importés) n'est plus publiée. Trois mentions périmées
  (« à venir » pour la cartographie) sont corrigées dans les sources. Mesure sur les pages
  construites : plus aucun code de chantier, numéro de PR, renvoi à une décision ni
  décision datée ; restent le mot « mainteneur » dans six phrases publiques et l'en-tête
  « lot » du tableau des pratiques.
- **Documentation** : `docs/readme.md` et le README renvoient au site comme point d'entrée
  pour découvrir le produit ; la mention « à venir » de la cartographie (faite) est retirée
  de l'index.
- **Vérifié sur le nœud d'essai** : construction sans erreur, 35 pages, liens internes et
  ancres contrôlés, aucun mort ; aucune adresse de décision, de plan ou d'archive dans les
  pages ni dans le plan du site ; accueil relu en clair, en sombre et en largeur de téléphone.
- **Limite dite au mainteneur** : ces pages restent lisibles dans le dépôt public ; les en
  retirer serait une autre décision (ADR-0002).

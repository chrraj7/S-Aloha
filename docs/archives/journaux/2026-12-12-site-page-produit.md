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
- **Documentation** : `docs/readme.md` et le README renvoient au site comme point d'entrée
  pour découvrir le produit ; la mention « à venir » de la cartographie (faite) est retirée
  de l'index.
- **Vérifié sur le nœud d'essai** : construction sans erreur, 36 pages, liens internes et
  ancres contrôlés, aucun mort ; aucune adresse de décision, de plan ou d'archive dans les
  pages ni dans le plan du site ; accueil relu en clair, en sombre et en largeur de téléphone.
- **Limite dite au mainteneur** : ces pages restent lisibles dans le dépôt public ; les en
  retirer serait une autre décision (ADR-0002).

# 2026-12-12 — Site de documentation : liens réparés, vitrine, référencement

<sub>[← Archives](../readme.md)</sub>

- **Constat** : le site publié (`https://chrraj7.github.io/S-Aloha/`) répondait, mais 39
  adresses y étaient mortes : les liens vers les archives et le protocole (non publiés),
  les quatre captures d'écran de la référence (dossier exclu), et tous les liens qui
  sortent de `docs/` (`README.md`, `LICENSE`, workflows, scripts). L'accueil était l'index
  de la documentation, sans menu organisé ; toutes les pages sans en-tête partageaient la
  même description ; aucune balise de partage ; le titre de l'accueil répétait le nom du site.
- **Liens** : `scripts/mkdocs-accueil.py` réécrit, à la construction, tout lien relatif qui
  sort du site vers le dépôt sur GitHub (`blob/main/…`, `tree/main/…` pour un dossier), et
  un lien vers un dossier de `docs/` vers sa page d'accueil. Les fichiers de `docs/` ne
  changent pas : ils restent justes sur GitHub. Les captures d'écran sont publiées.
- **Menu** : `nav` dans `mkdocs.yml`, en six onglets (Découvrir, Pratiques ITIL, Installer
  et administrer, Technique, Décisions, Projet) ; une entrée `dossier/*` se déplie en
  toutes les pages du dossier, pour qu'un nouvel ADR entre au menu sans y toucher.
- **Accueil** : une vitrine (`docs/assets/site/accueil.html`) précède l'index : accroche,
  capture de la console, six cartes (tri assisté, CMDB assistée, serveur MCP, cartographie
  et résilience, pratiques ITIL, NIS 2), essai en deux commandes. Le site prend les
  couleurs et l'emblème de la marque (ADR-0021), en thème clair ou sombre selon le système.
- **Référencement** : une description par page (son premier paragraphe quand l'en-tête
  n'en donne pas), balises Open Graph et image de partage sur toutes les pages, données
  structurées `SoftwareApplication` sur l'accueil, un seul `<h1>` par page, nom de site
  court (« Page - S-Aloha »). Le README renvoie au site.
- **Diagrammes** : les blocs Mermaid sont dessinés (ils sortaient en code).
- **Vérifié en local** : `mkdocs build` sans avertissement ; 69 pages, 9 453 liens
  internes et ancres contrôlés, aucun mort ; chaque lien réécrit vers le dépôt désigne un
  fichier qui existe ; accueil relu en clair, en sombre et en largeur de téléphone.
- **Non traité** : l'adresse en minuscules (`/s-aloha`) répond 404, GitHub Pages
  respectant la casse du nom du dépôt ; la déclaration du site auprès des moteurs de
  recherche revient au mainteneur.

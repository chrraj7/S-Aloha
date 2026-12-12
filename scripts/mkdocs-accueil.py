"""Crochet MkDocs : un `readme.md` est la page d'accueil de son dossier.

MkDocs ne traite ainsi que `index.md` et `README.md` (en majuscules). La documentation
du dépôt nomme ces pages `readme.md` : sans ce crochet, `docs/readme.md` est publié sous
`/readme/` et la racine du site répond 404. Le crochet les publie comme des `index.md`,
sans renommer un fichier ni toucher un lien : GitHub continue d'afficher ces pages à
l'ouverture du dossier.

Déclaré dans `mkdocs.yml` (`hooks`).
"""
import posixpath


def on_files(files, config):
    for fichier in files:
        if not fichier.is_documentation_page() or fichier.name != 'readme':
            continue
        dossier = posixpath.dirname(fichier.src_uri)
        fichier.name = 'index'
        fichier.dest_uri = posixpath.join(dossier, 'index.html')
        fichier.abs_dest_path = posixpath.join(config['site_dir'], fichier.dest_uri)
        fichier.url = f'{dossier}/' if dossier else './'
    return files

"""Crochets MkDocs du site de documentation (déclarés dans `mkdocs.yml`, `hooks`).

Le site se construit depuis `docs/` sans y renommer un fichier ni y réécrire un lien :
GitHub reste le premier lecteur de ces pages. Ce que le site demande en plus se fait ici.

1. Un `readme.md` est la page d'accueil de son dossier. MkDocs ne traite ainsi que
   `index.md` et `README.md` (en majuscules) : sans ce crochet, `docs/readme.md` est publié
   sous `/readme/` et la racine du site répond 404.
2. Une entrée de navigation `dossier/*` se déplie en toutes les pages du dossier, son
   `readme.md` en tête : une nouvelle page entre au menu sans toucher `mkdocs.yml`.
3. Un lien vers un fichier du dépôt hors de `docs/` (README, licence, code) pointe vers
   le dépôt sur GitHub au lieu de répondre 404. Un lien vers une page de `docs/` qui n'est
   pas publiée (décisions, plan d'action, archives : `exclude_docs`) devient du texte : le
   site présente le produit, ces pages restent dans le dépôt pour qui contribue.
4. La page d'accueil du site est la vitrine (`docs/assets/site/accueil.html`) ; l'index
   de `docs/readme.md` reste celui du dépôt.
5. Chaque page a sa propre description (son premier paragraphe, si l'en-tête n'en donne
   pas), ses balises de partage (Open Graph) et, pour l'accueil, ses données structurées.
6. La feuille de style du site est appelée avec l'empreinte de son contenu, pour qu'un
   navigateur ne garde pas l'ancienne en cache.
"""
import hashlib
import html
import json
import pathlib
import posixpath
import re

VITRINE = 'assets/site/accueil.html'
IMAGE_PARTAGE = 'screenshots/partage-1280x640.png'
STYLE = 'assets/site/site.css'
BRANCHE = 'main'
SANS_LIEN = object()  # cible non publiée : le lien devient du texte

LIEN = re.compile(r'(?<!!)\[((?:[^\]\[]|\[[^\]]*\])*)\]\(([^)\s]+)((?:\s+"[^"]*")?)\)')
BLOC_CODE = re.compile(r'(^```.*?^```[^\n]*$|^~~~.*?^~~~[^\n]*$)', re.M | re.S)


def on_config(config):
    docs = pathlib.Path(config['docs_dir'])

    def deplier(entrees):
        resultat = []
        for entree in entrees:
            if isinstance(entree, str) and entree.endswith('/*'):
                dossier = entree[:-2]
                pages = sorted(p.name for p in (docs / dossier).glob('*.md'))
                pages.sort(key=lambda nom: nom != 'readme.md')  # l'accueil du dossier en tête
                resultat += [f'{dossier}/{nom}' for nom in pages]
            elif isinstance(entree, dict):
                resultat.append({titre: deplier(valeur) if isinstance(valeur, list) else valeur
                                 for titre, valeur in entree.items()})
            else:
                resultat.append(entree)
        return resultat

    if config['nav']:
        config['nav'] = deplier(config['nav'])
    return config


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


def _vers_depot(cible, page, config):
    """Adresse GitHub d'une cible relative qui n'existe pas dans le site, sinon None."""
    if re.match(r'[a-z][a-z0-9+.-]*:|#|/', cible, re.I):
        return None
    chemin, _, ancre = cible.partition('#')
    if not chemin:
        return None
    exclus = config.get('exclude_docs')  # dans docs/ sans être publié
    resolu = posixpath.normpath(posixpath.join(posixpath.dirname(page.file.src_uri), chemin))
    if resolu.startswith('../'):
        dans_depot = resolu[3:]
        if dans_depot.startswith('../'):
            return None
    elif exclus and (exclus.match_file(resolu) or exclus.match_file(resolu + '/')):
        return SANS_LIEN
    elif pathlib.Path(config['docs_dir'], resolu).is_dir():
        # Un dossier de docs/ : sa page d'accueil s'il en a une, sinon le dépôt.
        if pathlib.Path(config['docs_dir'], resolu, 'readme.md').is_file():
            return posixpath.join(chemin, 'readme.md') + (f'#{ancre}' if ancre else '')
        dans_depot = posixpath.join('docs', resolu)
    else:
        return None
    racine = pathlib.Path(config['docs_dir']).parent
    genre = 'tree' if (racine / dans_depot).is_dir() else 'blob'
    adresse = f"{config['repo_url'].rstrip('/')}/{genre}/{BRANCHE}/{dans_depot}"
    return f'{adresse}#{ancre}' if ancre else adresse


def _description(markdown):
    """Le premier paragraphe de la page, en texte nu, 160 caractères au plus."""
    for bloc in re.split(r'\n\s*\n', BLOC_CODE.sub('', markdown)):
        bloc = bloc.strip()
        if not bloc or bloc[0] in '#|<!-`' or bloc.startswith(('---', '===')):
            continue
        texte = re.sub(r'^>\s?', '', bloc, flags=re.M)
        texte = re.sub(r'!\[[^\]]*\]\([^)]*\)', '', texte)
        texte = re.sub(r'\[([^\]]*)\]\([^)]*\)', r'\1', texte)
        texte = re.sub(r'[*_`]+', '', texte)
        texte = re.sub(r'\s+', ' ', texte).strip()
        if len(texte) < 40:
            continue
        if len(texte) > 160:
            texte = texte[:157].rsplit(' ', 1)[0].rstrip(' ,;:') + '…'
        return texte
    return None


def on_page_markdown(markdown, page, config, files):
    def reecrire(m):
        adresse = _vers_depot(m.group(2), page, config)
        if adresse is SANS_LIEN:
            return m.group(1)
        return f'[{m.group(1)}]({adresse}{m.group(3)})' if adresse else m.group(0)

    morceaux = BLOC_CODE.split(markdown)
    markdown = ''.join(m if i % 2 else LIEN.sub(reecrire, m) for i, m in enumerate(morceaux))

    if not page.meta.get('description'):
        description = _description(markdown)
        if description:
            page.meta['description'] = description

    if page.is_homepage:
        vitrine = pathlib.Path(config['docs_dir'], VITRINE)
        if vitrine.is_file():
            # Pleine largeur, sans menu latéral ni sommaire : la vitrine fait toute la page.
            page.meta.setdefault('hide', ['navigation', 'toc'])
            markdown = vitrine.read_text(encoding='utf-8')
    return markdown


def on_post_page(output, page, config):
    site = config['site_url'].rstrip('/') + '/'
    nom = config['site_name']
    titre = page.meta.get('title') or page.title or nom
    description = page.meta.get('description') or config['site_description']
    description = re.sub(r'\s+', ' ', description).strip()
    adresse = page.canonical_url or site
    image = site + IMAGE_PARTAGE

    if page.is_homepage:  # « Titre - S-Aloha » : le nom y est déjà
        output = output.replace(f'<title>{html.escape(titre)} - {html.escape(nom)}</title>',
                                f'<title>{html.escape(titre)}</title>', 1)

    balises = [
        ('property', 'og:type', 'website' if page.is_homepage else 'article'),
        ('property', 'og:site_name', nom),
        ('property', 'og:locale', 'fr_FR'),
        ('property', 'og:title', titre),
        ('property', 'og:description', description),
        ('property', 'og:url', adresse),
        ('property', 'og:image', image),
        ('property', 'og:image:width', '1280'),
        ('property', 'og:image:height', '640'),
        ('name', 'twitter:card', 'summary_large_image'),
        ('name', 'twitter:title', titre),
        ('name', 'twitter:description', description),
        ('name', 'twitter:image', image),
    ]
    tete = ''.join(f'<meta {attribut}="{cle}" content="{html.escape(valeur, quote=True)}">\n'
                   for attribut, cle, valeur in balises)
    if page.is_homepage:
        donnees = {
            '@context': 'https://schema.org',
            '@type': 'SoftwareApplication',
            'name': nom,
            'description': description,
            'url': site,
            'image': image,
            'applicationCategory': 'BusinessApplication',
            'applicationSubCategory': 'ITSM',
            'operatingSystem': 'Linux, Docker',
            'inLanguage': 'fr',
            'license': 'https://www.gnu.org/licenses/agpl-3.0.html',
            'codeRepository': config['repo_url'],
            'offers': {'@type': 'Offer', 'price': '0', 'priceCurrency': 'EUR'},
        }
        tete += ('<script type="application/ld+json">'
                 + json.dumps(donnees, ensure_ascii=False).replace('</', '<\\/')
                 + '</script>\n')
    # La feuille de style porte l'empreinte de son contenu : un navigateur qui a gardé
    # l'ancienne en cache charge la nouvelle dès qu'elle change.
    style = pathlib.Path(config['docs_dir'], STYLE)
    if style.is_file():
        empreinte = hashlib.sha256(style.read_bytes()).hexdigest()[:10]
        output = output.replace(f'{STYLE}"', f'{STYLE}?v={empreinte}"', 1)
    return output.replace('</head>', tete + '</head>', 1)

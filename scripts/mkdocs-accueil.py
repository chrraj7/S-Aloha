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
   Les notes de suivi des contributeurs (codes de chantier, étapes, dates de décision,
   numéros de PR, colonne « Lot ») ne paraissent pas non plus sur le site.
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
BRANCHE = 'pub/en'  # links leaving the site point to the English edition's files
SANS_LIEN = object()  # cible non publiée : le lien devient du texte

# --- Notes internes -------------------------------------------------------------------
# La référence sert aussi de suivi aux contributeurs : codes de chantier, étapes, dates de
# décision, numéros de PR, renvois aux décisions. Le site ne les montre pas ; les fichiers
# du dépôt les gardent. Le nettoyage ne retire que des formes sûres : une parenthèse faite
# de ces seules notes, une note dans une parenthèse, une phrase « Décision : … », la colonne
# « Lot » d'un tableau, et ce qu'un auteur encadre de `<!-- site:hors -->` … `<!-- /site:hors -->`.
MARQUE_O, MARQUE_F = '\x02', '\x03'   # texte d'un lien vers une page non publiée
HORS = re.compile(r'<!--\s*site:hors\s*-->.*?<!--\s*/site:hors\s*-->[ \t]*', re.S)
CODE_EN_LIGNE = re.compile(r'`[^`\n]+`')
LIEN_OU_IMAGE = re.compile(r'!?\[(?:[^\]\[]|\[[^\]]*\])*\]\([^)\s]+(?:\s+"[^"]*")?\)')
TICKET_LIE = re.compile(r'\[(#\d+)\]\(https://github\.com/[^)\s]+\)')
DATE = r'\d{4}-\d\d-\d\d'
NOTE = re.compile(
    r'\x02[^\x03]*\x03'
    r'|\bADR-\d{4}\b'
    r'|(?<![\w&/])#\d{2,4}\b'
    r'|\b(?:PR|issues?)\s+\d{2,4}\b'
    r'|\b(?:(?:du|au|le)\s+)?chantiers?\s+[A-Z]\d{1,2}\b'
    r'|\bF\d{1,2}\b'
    r'|\blots?\s+\d\b'
    r'|\bconstats?\s+C?\d+(?:\s+et\s+C?\d+)?\b'
    r'|\bdécisions?\s+du\s+mainteneur(?:\s+du\s+' + DATE + r')?'
    r'|\bdécisions?\s+du\s+' + DATE + r'(?:\s+et\s+du\s+' + DATE + r')?'
    r'|\bdécidée?s?\s+le\s+' + DATE +
    # Édition anglaise : les mêmes notes, écrites en anglais.
    r'|\b(?:(?:the|of)\s+)?work\s+streams?\s+[A-Z]\d{1,2}\b'
    r'|\bbatch(?:es)?\s+\d\b'
    r'|\bfindings?\s+C?\d+(?:\s+and\s+C?\d+)?\b'
    r"|\b(?:the\s+)?maintainer'?s\s+decisions?(?:\s+of\s+" + DATE + r')?'
    r'|\bdecisions?\s+of\s+' + DATE + r'(?:\s+and\s+(?:of\s+)?' + DATE + r')?'
    r'|\bdecided\s+on\s+' + DATE,
    re.I)
SUITE_DE_NOTE = re.compile(
    r'\b(?:étapes?|steps?|phases?|parties?|parts?)\s+\d+[a-z]?(?:-\d)?(?:\s+(?:à|to)\s+\d+[a-z]?)?|' + DATE, re.I)
PARENTHESE = re.compile(r'(✅|🔜)?([ \t]*)\(([^()]{0,900})\)')
LIEN_DE_CHANTIER = re.compile(r'\[F\d{1,2}\](?=\()')
# Hors parenthèse, les seules notes qui se retirent sans casser la phrase.
NOTE_NUE = re.compile(
    r'\s*[,;—–]?\s*(?<![\w&/])#\d{2,4}\b'
    r'|\s*[,;·—–]?\s*\bADR-\d{4}\b(?:\s+D\d+\b)?'
    r'|\s*,?\s*\bchantier\s+[A-Z]\d{1,2}\b'
    r'|\s*,?\s*\bF\d{1,2}\s+étape\s+\d+[a-z]?'
    r'|\s*,?\s*\bF\d{1,2},\s+constats?\s+\d+(?:\s+et\s+\d+)?'
    r'|\b[Dd]écisions?\s+du\s+mainteneur(?:\s+du\s+' + DATE + r')?\s*:?'
    r'|\b[Dd]écisions?\s+du\s+' + DATE + r'\s*:?'
    r'|\s*,?\s*\bwork\s+stream\s+[A-Z]\d{1,2}\b'
    r'|\s*,?\s*\bF\d{1,2}\s+step\s+\d+[a-z]?'
    r'|\s*,?\s*\bF\d{1,2},\s+findings?\s+\d+(?:\s+and\s+\d+)?'
    r"|\b(?:[Tt]he\s+)?[Mm]aintainer'?s\s+decisions?(?:\s+of\s+" + DATE + r')?\s*:?'
    r'|\b[Dd]ecisions?\s+of\s+' + DATE + r'\s*:?', re.I)
RENVOI_SEUL = re.compile(r'(?<=[.!?])[\s>]+[^.!?:()\n]{0,80}:[\s>]*'
                         r'(?:\x02[^\x03]*\x03(?:[\s>]|,|\bet\b)*)+\.')
MOT_VIDE = {'de', 'du', 'des', 'la', 'le', 'les', 'et', 'au', 'aux', 'en', 'voir', 'puis', 'avec',
            'sur', 'par', 'un', 'une', 'ce', 'cf', 'même', 'jour', 'depuis', 'venir',
            'of', 'the', 'and', 'to', 'in', 'on', 'by', 'with', 'see', 'then', 'an', 'this', 'same', 'day', 'since', 'come'}
DECISION = re.compile(r'[ \t]*;?[ \t]*\b(?:[Dd]écisions?|[Dd]ecisions?)\s*:(?:[\s>]|,|\bet\b)*'
                      r'(?:\x02[^\x03]*\x03(?:[\s>]|,|\bet\b)*)+\.?')
AVIS_D_ADR = re.compile(r'\x03\s*\((?:proposée?|acceptée?|rejetée?|proposed|accepted|rejected)\)')
DU_CHANTIER = re.compile(r'\s+(?:du|au)\s+chantier\s+\x02?[A-Z]\d{1,2}\x03?|\s+(?:of|from)\s+work\s+stream\s+\x02?[A-Z]\d{1,2}\x03?')


def _parenthese(m, gardes):
    statut, espace, corps = m.group(1) or '', m.group(2), m.group(3)
    if '\n\n' in corps:
        return m.group(0)
    if NOTE.search(corps) or (statut and re.search(DATE, corps)):   # une date seule ne gêne que dans un statut
        reste = SUITE_DE_NOTE.sub('', NOTE.sub('', corps))
        reste = re.sub(r'[ \t]+', ' ', reste)
        reste = re.sub(r'\s*([,;:])(?:\s*[,;:])+', r'\1', reste)    # « a, , b » → « a, b »
        reste = re.sub(r"\s+(?:de l'|du|de|au|le|la|et|of|the|and|to|:)\s*(?=[,;]|$)", '', reste)
        reste = reste.strip(' ,;:·/—-\n>')
        mots = [x for x in re.findall(r'[^\W\d_]{2,}|[\x04\x06\x08]', reste)
                if x.lower() not in MOT_VIDE]
        if not mots:
            return statut                                            # rien d'autre que des notes
        corps = reste
    # Mise de côté : la parenthèse qui l'entoure devient la plus intérieure au tour suivant.
    gardes.append(f'({corps})')
    return f'{statut}{espace}\x08{len(gardes) - 1}\x09'


def _colonne_lot(texte):
    """Retire la colonne « Lot » (la dernière) des tableaux de règles."""
    def cellules(ligne):
        return re.split(r'(?<!\\)\|', ligne.strip().strip('|'))

    lignes, sortie, i = texte.split('\n'), [], 0
    while i < len(lignes):
        j = i
        while j < len(lignes) and lignes[j].lstrip().startswith('|'):
            j += 1
        if j == i:
            sortie.append(lignes[i])
            i += 1
            continue
        bloc = lignes[i:j]
        if len(bloc) >= 2 and cellules(bloc[0])[-1].strip() in ('Lot', 'Batch'):
            n = len(cellules(bloc[0]))
            if all(len(cellules(ligne)) == n for ligne in bloc):
                bloc = ['| ' + ' | '.join(c.strip() for c in cellules(ligne)[:-1]) + ' |'
                        for ligne in bloc]
        sortie += bloc
        i = j
    return '\n'.join(sortie)


def _sans_notes_internes(texte):
    texte = TICKET_LIE.sub(r'\1', texte)
    texte = LIEN_DE_CHANTIER.sub('[details]', texte)
    gardes = []

    def garder(m, marque):
        gardes.append(m.group(0))
        return f'{marque}{len(gardes) - 1}{chr(ord(marque) + 1)}'

    texte = CODE_EN_LIGNE.sub(lambda m: garder(m, '\x06'), texte)     # le code n'est pas relu
    texte = LIEN_OU_IMAGE.sub(lambda m: garder(m, '\x04'), texte)     # ni la cible d'un lien
    texte = AVIS_D_ADR.sub('\x03', texte)
    texte = DECISION.sub('', texte)
    texte = RENVOI_SEUL.sub('', texte)
    for _ in range(4):                                                # de l'intérieur vers l'extérieur
        texte = PARENTHESE.sub(lambda m: _parenthese(m, gardes), texte)
    texte = DU_CHANTIER.sub('', texte)
    texte = texte.replace(MARQUE_O, '').replace(MARQUE_F, '')
    texte = NOTE_NUE.sub('', texte)
    texte = _colonne_lot(texte)
    for _ in range(6):                                                # mises de côté imbriquées
        texte = re.sub(r'[\x04\x06\x08](\d+)[\x05\x07\x09]', lambda m: gardes[int(m.group(1))], texte)
    texte = re.sub(r'[ \t]*\(\s*[,;:·]?\s*\)', '', texte)             # parenthèse vidée
    return re.sub(r'\(\s*[,;:]\s*', '(', texte)


LIEN = re.compile(r'(?<!!)\[((?:[^\]\[]|\[[^\]]*\])*)\]\(([^)\s]+)((?:\s+"[^"]*")?)\)')
BLOC_CODE = re.compile(r'(^```.*?^```[^\n]*$|^~~~.*?^~~~[^\n]*$)', re.M | re.S)


def on_config(config):
    docs = pathlib.Path(config['docs_dir'])

    def deplier(entrees):
        resultat = []
        for entree in entrees:
            if isinstance(entree, str) and entree.endswith('/*'):
                dossier = entree[:-2]
                exclus = config.get('exclude_docs')
                pages = sorted(p.name for p in (docs / dossier).glob('*.md')
                               if not (exclus and exclus.match_file(f'{dossier}/{p.name}')))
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
            return f'{MARQUE_O}{m.group(1)}{MARQUE_F}'
        return f'[{m.group(1)}]({adresse}{m.group(3)})' if adresse else m.group(0)

    markdown = HORS.sub('', markdown)        # ce qu'un auteur réserve au dépôt
    morceaux = BLOC_CODE.split(markdown)
    markdown = ''.join(m if i % 2 else _sans_notes_internes(LIEN.sub(reecrire, m))
                       for i, m in enumerate(morceaux))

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

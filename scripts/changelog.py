#!/usr/bin/env python3
"""Changelog notes, one per file.

Each PR drops its note in `changelog.d/<identifier>.md` instead of writing in
`CHANGELOG.md`: two PRs open at the same time no longer get in each other's way. The file starts
with the section, followed by the note's bullets; a note can carry several sections,
each followed by its bullets, and each piece is poured under its own (#485):

    ### Changed

    - **Console**: five rows per list, with their total.

    ### Fixed

    - **CSV exports**: a cell with a carriage return is put in quotes (REP-08).

    python3 scripts/changelog.py              # checks the pending notes
    python3 scripts/changelog.py --assembler  # pours them into "Unreleased", then deletes them

Non-zero exit if a note is malformed.
"""
import pathlib
import re
import sys

REPO = pathlib.Path(__file__).resolve().parents[1]
NOTES = REPO / 'changelog.d'
CHANGELOG = REPO / 'CHANGELOG.md'

# Sections of "Unreleased", in the changelog's order.
RUBRIQUES = ('Added', 'Changed', 'Fixed', 'Security', 'Removed', 'Upgrading')

NOM = re.compile(r'^[a-z0-9][a-z0-9-]*\.md$')


def notes():
    return sorted(p for p in NOTES.glob('*.md') if p.name != 'readme.md')


def lire(p):
    """[(section, body), …] of a note, in its order, or (None, error message)."""
    if not NOM.match(p.name):
        return None, 'expected name: identifier in lower case, digits and hyphens, then .md'
    lignes = p.read_text(encoding='utf-8').strip().split('\n')
    if not re.match(r'^### ', lignes[0]):
        return None, f'expected first line: "### <section>", among {", ".join(RUBRIQUES)}'
    morceaux = []
    for ligne in lignes:
        m = re.match(r'^### (.+)$', ligne)
        if m:
            rubrique = m.group(1).strip()
            if rubrique not in RUBRIQUES:
                return None, f'unknown section "{rubrique}": expected among {", ".join(RUBRIQUES)}'
            morceaux.append((rubrique, []))
        else:
            morceaux[-1][1].append(ligne)
    sections = []
    for rubrique, corps in morceaux:
        corps = '\n'.join(corps).strip()
        if not corps.startswith('- '):
            return None, f'under "### {rubrique}", the note is a bulleted list'
        sections.append((rubrique, corps))
    return sections, None


def assembler(lues):
    texte = CHANGELOG.read_text(encoding='utf-8')
    debut = texte.index('\n## Unreleased\n')
    fin = texte.index('\n## ', debut + 1)
    section = texte[debut:fin]
    for rubrique in reversed(RUBRIQUES):
        corps = [c for _, sections in lues for r, c in sections if r == rubrique]
        if not corps:
            continue
        titre = f'\n### {rubrique}\n'
        if titre not in section:
            # Missing section: it is added at its place in the order of RUBRIQUES.
            suivantes = [s for s in RUBRIQUES[RUBRIQUES.index(rubrique) + 1:] if f'\n### {s}\n' in section]
            pos = section.index(f'\n### {suivantes[0]}\n') if suivantes else len(section)
            section = section[:pos] + titre + section[pos:]
        pos = section.index(titre) + len(titre)
        section = section[:pos] + '\n' + '\n\n'.join(corps) + '\n' + section[pos:]
    CHANGELOG.write_text(texte[:debut] + section + texte[fin:], encoding='utf-8')
    for p, _ in lues:
        p.unlink()


def main(argv):
    lues, problemes = [], []
    for p in notes():
        sections, erreur = lire(p)
        if sections is None:
            problemes.append(f'changelog.d/{p.name}  {erreur}')
        else:
            lues.append((p, sections))
    for pb in problemes:
        print(pb)
    if problemes:
        print(f'✖ {len(problemes)} malformed note(s)')
        return 1
    if '--assembler' in argv:
        assembler(lues)
        print(f'✔ {len(lues)} note(s) poured into "Unreleased" of CHANGELOG.md')
    else:
        print(f'✔ {len(lues)} pending note(s), well formed')
    return 0


if __name__ == '__main__':
    sys.exit(main(sys.argv[1:]))

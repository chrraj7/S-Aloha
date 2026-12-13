#!/usr/bin/env python3
"""Guard rails of a pull request: what it must not weaken.

Three checks on the BASE...HEAD diff:

  1. tests      a deleted test file, fewer tests or assertions in a
                changed file, a disabled test (Skip, .skip, .only, xit);
  2. tooling    a file that checks the others (workflows, check scripts,
                test configuration) changed without the `outillage` label;
  3. risk       the class of the PR according to its paths: `risque-doc`, `risque-code`
                or `risque-sensible` (shown, and set as a label by the workflow).

    python3 scripts/garde-fous.py BASE HEAD [--etiquettes a,b] [--auteur LOGIN]
    python3 scripts/garde-fous.py BASE HEAD --risque     # shows only the class

Non-zero exit if a guard rail is crossed.
"""
import argparse
import fnmatch
import re
import subprocess
import sys

TESTS = ('tests/*.cs', 'tests/**/*.cs', 'frontend/src/**/*.test.js', 'frontend/src/**/*.test.jsx',
         'frontend/src/*.test.js', 'frontend/src/*.test.jsx')

# What checks the rest: changing it requires the maintainer's agreement (`outillage`).
OUTILLAGE = ('.github/*', '.github/**', 'scripts/check-*.py', 'scripts/recette.py',
             'scripts/garde-fous.py', 'scripts/preuve.py', 'scripts/changelog.py',
             'tests/SAloha.Api.Tests/ApiFixture.cs', 'tests/SAloha.Api.Tests/*.csproj',
             'frontend/vite.config.js', 'frontend/package.json')

# Paths where a mistake is costly: authentication, data, vault, exposure,
# dependencies, build chain. A PR that touches one stays with the maintainer.
SENSIBLE = ('backend/Core/Auth/**', 'backend/Program.cs', 'backend/Core/Data/Migrations/**',
            'backend/Core/Data/AppDbContext.cs', 'backend/Core/Perimeters/**',
            'backend/Modules/ServiceConfigurationManagement/Discovery/CredentialVault.cs',
            'backend/Core/Attachments/**', 'backend/appsettings.json', 'backend/*.csproj',
            'backend/Dockerfile', 'frontend/Dockerfile', 'frontend/nginx.conf',
            'frontend/package.json', 'frontend/package-lock.json', 'docker-compose*.yml',
            '.github/**', 'scripts/publier-images.sh', 'garage/**', 'demo/annuaire/**') + OUTILLAGE
# The verification tooling is sensitive too: changing it goes through the double key,
# never through an automatic merge of class `risque-doc` or `risque-code`.

DOC = ('docs/**', 'changelog.d/*', '*.md', 'docs/*')

DOTNET_TESTS = re.compile(r'\[(?:Fact|Theory)\b')
DOTNET_ASSERT = re.compile(r'\bAssert\.\w+\(')
DOTNET_SKIP = re.compile(r'\[(?:Fact|Theory)\s*\([^)]*\bSkip\s*=')
JS_TESTS = re.compile(r'(?<![\w.])(?:it|test)(?:\.each\([^)]*\))?\s*\(')
JS_ASSERT = re.compile(r'(?<![\w.])expect\s*\(')
JS_SKIP = re.compile(r'(?<![\w])(?:(?:it|test|describe)\.(?:skip|only|todo)|xit|xdescribe|fit|fdescribe)\s*\(')


def git(*args):
    return subprocess.run(['git', *args], capture_output=True, text=True, check=True).stdout


def match(path, motifs):
    return any(fnmatch.fnmatchcase(path, m) for m in motifs)


def contenu(rev, path):
    r = subprocess.run(['git', 'show', f'{rev}:{path}'], capture_output=True, text=True)
    return r.stdout if r.returncode == 0 else ''


def compter(texte, cs):
    if cs:
        return len(DOTNET_TESTS.findall(texte)), len(DOTNET_ASSERT.findall(texte)), len(DOTNET_SKIP.findall(texte))
    return len(JS_TESTS.findall(texte)), len(JS_ASSERT.findall(texte)), len(JS_SKIP.findall(texte))


def changements(base, head):
    out = []
    for ligne in git('diff', '--name-status', '-M', f'{base}...{head}').splitlines():
        parts = ligne.split('\t')
        statut = parts[0][0]
        if statut == 'R':
            out.append(('D', parts[1]))
            out.append(('A', parts[2]))
        else:
            out.append((statut, parts[1]))
    return out


def risque(chemins):
    if any(match(p, SENSIBLE) for p in chemins):
        return 'risque-sensible'
    if chemins and all(match(p, DOC) for p in chemins):
        return 'risque-doc'
    return 'risque-code'


def main(argv):
    ap = argparse.ArgumentParser()
    ap.add_argument('base')
    ap.add_argument('head')
    ap.add_argument('--etiquettes', default='')
    ap.add_argument('--auteur', default='')
    ap.add_argument('--risque', action='store_true')
    a = ap.parse_args(argv)

    base = git('merge-base', a.base, a.head).strip()
    ch = changements(base, a.head)
    chemins = sorted({p for _, p in ch})
    classe = risque(chemins)
    if a.risque:
        print(classe)
        return 0

    etiquettes = {e.strip() for e in a.etiquettes.split(',') if e.strip()}
    problemes = []

    # 1. Tests
    for statut, p in ch:
        if not match(p, TESTS):
            continue
        cs = p.endswith('.cs')
        if statut == 'D':
            avant = compter(contenu(base, p), cs)
            if avant[0]:
                problemes.append(f'{p}  fichier de test supprimé ({avant[0]} test(s))')
            continue
        avant = compter(contenu(base, p), cs) if statut == 'M' else (0, 0, 0)
        apres = compter(contenu(a.head, p), cs)
        if apres[0] < avant[0]:
            problemes.append(f'{p}  tests : {avant[0]} → {apres[0]}')
        if apres[1] < avant[1]:
            problemes.append(f'{p}  assertions : {avant[1]} → {apres[1]}')
        if apres[2] > avant[2]:
            problemes.append(f'{p}  test désactivé ou isolé (Skip, .skip, .only, xit…)')

    # 2. Tooling (the Dependabot updates change only pinned versions)
    if 'outillage' not in etiquettes and a.auteur != 'dependabot[bot]':
        for p in chemins:
            if match(p, OUTILLAGE):
                problemes.append(f'{p}  outillage de vérification modifié sans l\'étiquette `outillage`')

    for pb in problemes:
        print(f'::error::{pb}')
    print(f'{len(chemins)} fichier(s) · classe : {classe}')
    print('✔ aucun garde-fou franchi' if not problemes else f'✖ {len(problemes)} garde-fou(s) franchi(s)')
    return 1 if problemes else 0


if __name__ == '__main__':
    sys.exit(main(sys.argv[1:]))

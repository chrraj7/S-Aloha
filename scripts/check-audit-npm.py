#!/usr/bin/env python3
"""Vulnerable dependencies of the interface: `npm audit`, with dated exceptions.

    python3 scripts/check-audit-npm.py                      # runs npm audit in frontend/
    python3 scripts/check-audit-npm.py --rapports FULL SHIPPED [--date YYYY-MM-DD]

Two audits: `npm audit` (all dependencies) and `npm audit --omit=dev` (those of the
shipped package). Non-zero exit if a high or critical advisory:

- affects a shipped dependency: no exception applies to it;
- affects the build and test tooling without appearing in EXCEPTIONS, or with an
  expired exception.

An exception covers a single advisory (GHSA identifier), until a date at most: it
waits for a fixed version, it does not ignore it. This file is verification
tooling: adding, extending or removing an exception requires the `outillage` label.
A pointless exception (advisory no longer reported) is flagged, without failing: remove it.

`--rapports` reads two `npm audit --json` outputs already produced (tests of the script).
"""
import datetime
import json
import pathlib
import subprocess
import sys

FRONTEND = pathlib.Path(__file__).resolve().parents[1] / 'frontend'
GRAVES = ('high', 'critical')

# GHSA identifier: (last day of validity, reason).
EXCEPTIONS = {}


def audit(*options):
    p = subprocess.run(['npm', 'audit', '--json', *options], cwd=FRONTEND,
                       capture_output=True, text=True)
    return p.stdout


def avis(texte, origine):
    """{GHSA: description} of the high or critical advisories of an `npm audit --json` output."""
    try:
        rapport = json.loads(texte)
    except json.JSONDecodeError:
        sys.exit(f'::error::npm audit ({origine}) : sortie illisible.')
    if 'error' in rapport or 'vulnerabilities' not in rapport:
        erreur = rapport.get('error', {}).get('summary', 'rapport sans « vulnerabilities »')
        sys.exit(f'::error::npm audit ({origine}) a échoué : {erreur}')
    trouves = {}
    for paquet in rapport['vulnerabilities'].values():
        for v in paquet['via']:
            # A string names the intermediate package; the advisory itself is an object.
            if isinstance(v, dict) and v.get('severity') in GRAVES:
                ghsa = v['url'].rstrip('/').rsplit('/', 1)[-1]
                trouves[ghsa] = f"{v['name']} {v['range']}, {v['severity']} : {v['title']}"
    return trouves


def main():
    args = sys.argv[1:]
    aujourdhui = datetime.date.today()
    if '--date' in args:
        aujourdhui = datetime.date.fromisoformat(args[args.index('--date') + 1])
    if '--rapports' in args:
        i = args.index('--rapports')
        complet, livre = (pathlib.Path(f).read_text(encoding='utf-8') for f in args[i + 1:i + 3])
    else:
        complet, livre = audit(), audit('--omit=dev')
    tous, livres = avis(complet, 'complet'), avis(livre, '--omit=dev')

    problemes = 0
    for ghsa, d in sorted(livres.items()):
        print(f'::error::{ghsa} ({d}) touche une dépendance livrée : aucune exception possible.')
        problemes += 1
    for ghsa, d in sorted(tous.items()):
        if ghsa in livres:
            continue
        if ghsa not in EXCEPTIONS:
            print(f'::error::{ghsa} ({d}) : outillage de build ou de test vulnérable, sans exception.')
            problemes += 1
            continue
        fin, raison = EXCEPTIONS[ghsa]
        if aujourdhui > datetime.date.fromisoformat(fin):
            print(f'::error::{ghsa} ({d}) : exception échue le {fin}, à revoir (version corrigée ?).')
            problemes += 1
        else:
            print(f'::notice::{ghsa} excepté jusqu\'au {fin} : {raison}')
    for ghsa in sorted(set(EXCEPTIONS) - set(tous)):
        print(f'::warning::Exception {ghsa} sans objet (avis plus relevé) : la retirer de scripts/check-audit-npm.py.')

    print(f'{len(tous)} avis haut ou critique, dont {len(livres)} sur le paquet livré ; '
          f'{problemes} problème(s).')
    return 1 if problemes else 0


if __name__ == '__main__':
    sys.exit(main())

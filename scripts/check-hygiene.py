#!/usr/bin/env python3
"""Hygiene of a pull request: commit trailers and reserved terms.

    python3 scripts/check-hygiene.py <base> <head> [--strict]

- A commit carries only one trailer: `Signed-off-by` (ADR-0010). Any other trailer
  (co-author, session link…) is flagged. This rule applies to the project's commits:
  an external contribution (pull request from a fork, read in the GitHub event of
  GITHUB_EVENT_PATH) keeps its trailers, only noted (decision of 2026-12-07).
- The reserved terms (names, internal addresses… that the public repository must not contain)
  are read from the HYGIENE_TERMES environment variable: one regular expression per
  line, case-insensitive. They are searched in the author, the commit messages and the added
  lines. A term is never shown: only its number.

Output: GitHub `::warning` annotations; exit code 0, except with --strict (code 1 if a
problem is found).
"""
import json
import os
import re
import subprocess
import sys

TRAILER = re.compile(r'^([A-Za-z][A-Za-z-]*): .+$')


def git(*args):
    return subprocess.run(['git', *args], check=True, capture_output=True, text=True).stdout


def termes():
    lignes = [l.strip() for l in os.environ.get('HYGIENE_TERMES', '').splitlines()]
    return [re.compile(l, re.I) for l in lignes if l and not l.startswith('#')]


def trouve(motifs, texte):
    return [i + 1 for i, m in enumerate(motifs) if m.search(texte)]


def contribution_externe():
    """True if the GitHub event is a pull request from a fork."""
    chemin = os.environ.get('GITHUB_EVENT_PATH')
    if not chemin or not os.path.isfile(chemin):
        return False
    with open(chemin, encoding='utf-8') as f:
        pr = json.load(f).get('pull_request') or {}
    if not pr:
        return False
    tete = (pr.get('head') or {}).get('repo')
    base = (pr.get('base') or {}).get('repo') or {}
    # A fork deleted since leaves `head.repo` empty: the PR stays external.
    return not tete or tete.get('full_name') != base.get('full_name')


def main():
    base, head = sys.argv[1], sys.argv[2]
    strict = '--strict' in sys.argv
    motifs = termes()
    externe = contribution_externe()
    if externe:
        print('::notice::Contribution externe (fork) : ses trailers sont notés, pas refusés.')
    if not motifs:
        print('::notice::HYGIENE_TERMES absent (pull request d\'un fork ?) : seuls les trailers sont contrôlés.')
    problemes = 0

    for sha in git('rev-list', '--no-merges', f'{base}..{head}').split():
        court = sha[:7]
        message = git('log', '-1', '--format=%B', sha).rstrip().splitlines()
        bloc = []
        for ligne in reversed(message):
            if not ligne.strip():
                break
            bloc.append(ligne)
        for ligne in bloc:
            m = TRAILER.match(ligne)
            if m and m.group(1).lower() != 'signed-off-by':
                if externe:
                    print(f'::notice::Commit {court} : trailer « {m.group(1)} » d\'une contribution externe, admis.')
                    continue
                print(f'::warning::Commit {court} : trailer « {m.group(1)} » non admis (seul Signed-off-by l\'est).')
                problemes += 1
        identite = git('log', '-1', '--format=%an <%ae> / %cn <%ce>', sha)
        for n in trouve(motifs, identite):
            print(f'::warning::Commit {court} : auteur ou commiteur contenant le terme réservé n° {n}.')
            problemes += 1
        for n in trouve(motifs, '\n'.join(message)):
            print(f'::warning::Commit {court} : message contenant le terme réservé n° {n}.')
            problemes += 1

    fichier, numero = None, 0
    for ligne in git('diff', '--unified=0', '--no-color', f'{base}...{head}').splitlines():
        if ligne.startswith('+++ '):
            fichier = ligne[6:] if ligne.startswith('+++ b/') else None
        elif ligne.startswith('@@'):
            numero = int(re.search(r'\+(\d+)', ligne).group(1))
        elif ligne.startswith('+') and fichier:
            for n in trouve(motifs, ligne[1:]):
                print(f'::warning file={fichier},line={numero}::Terme réservé n° {n}.')
                problemes += 1
            numero += 1

    print(f'Hygiène : {problemes} problème(s).')
    return 1 if strict and problemes else 0


sys.exit(main())

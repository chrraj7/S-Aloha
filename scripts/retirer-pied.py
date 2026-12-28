#!/usr/bin/env python3
"""Retire un pied de page automatique d'un texte publié sur GitHub.

Lancé par .github/workflows/commentaires.yml. Le motif vient de la variable PIED
(secret PIED_A_RETIRER) : toute ligne qui le contient est retirée, ainsi que le
séparateur « --- » qui la précède.

- Sur un événement, le texte concerné est traité aussitôt. Un commentaire d'issue ou de PR
  est supprimé puis republié propre, pour que l'ancien texte ne reste pas dans son
  historique ; le texte d'une issue, une description de PR, une revue ou un commentaire de
  ligne est modifié.
- Chaque jour (`schedule`) ou à la main, les textes modifiés depuis JOURS jours sont relus.
  Tous sont alors modifiés sur place, commentaires compris : republier un commentaire ancien
  changerait sa date et sa place dans la discussion. `--essai` les nomme sans rien écrire.

Un texte est toujours relu juste avant d'être corrigé : celui de l'événement peut être
dépassé, et l'écrire effacerait une modification faite entre-temps.

Sans motif, ou si le texte ne le contient pas, rien n'est fait. Seuls les textes du compte
du mainteneur sont touchés (variable AUTEUR, posée par le workflow ; à défaut, le
propriétaire du dépôt) : le texte d'un autre auteur (description de sa PR modifiée par le
mainteneur, par exemple) reste tel quel (décision du 2026-12-07). Le compte est nommé
depuis le 2026-12-28 : le dépôt appartient à une organisation, et son propriétaire n'est
plus l'auteur d'aucun texte (#872).

Contrôle partagé CTL-2 (retrait du pied), version 2 : le même, en anglais, dans tafarina-mobile
(scripts/remove-footer.py, lancé par comments.yml). Une modification s'y reporte, et la version
augmente des deux côtés.
"""
import datetime
import json
import os
import sys
import urllib.error
import urllib.request

API = os.environ.get('GITHUB_API_URL', 'https://api.github.com')
DEPOT = os.environ.get('GITHUB_REPOSITORY', '')
JOURS = 3


def nettoyer(texte, motif):
    lignes = [l for l in texte.split('\n') if motif not in l]
    while lignes and not lignes[-1].strip():
        lignes.pop()
    if lignes and lignes[-1].strip() == '---':
        lignes.pop()
        while lignes and not lignes[-1].strip():
            lignes.pop()
    return '\n'.join(lignes)


def appel(methode, chemin, corps=None):
    req = urllib.request.Request(API + chemin, method=methode,
                                 data=json.dumps(corps).encode() if corps is not None else None)
    req.add_header('Authorization', f'Bearer {os.environ["GH_TOKEN"]}')
    req.add_header('Accept', 'application/vnd.github+json')
    with urllib.request.urlopen(req, timeout=30) as r:
        return json.loads(r.read() or b'null')


def pages(chemin):
    n = 1
    while True:
        lot = appel('GET', f'{chemin}{"&" if "?" in chemin else "?"}per_page=100&page={n}')
        yield from lot
        if len(lot) < 100:
            return
        n += 1


def corriger(methode, chemin, motif, proprietaire, republier=None, essai=False):
    """Relit le texte, le corrige s'il porte le motif. Rend ce qui a été fait, ou None."""
    try:
        objet = appel('GET', chemin)
    except urllib.error.HTTPError as e:
        if e.code == 404:   # supprimé entre-temps
            return None
        raise
    texte = objet.get('body') or ''
    if (objet.get('user') or {}).get('login') != proprietaire or motif not in texte:
        return None
    if essai:
        return f'à corriger : {chemin}'
    corps = {'body': nettoyer(texte, motif) or '.'}
    if republier:
        appel('POST', republier, corps)
        appel('DELETE', chemin)
        return f'republié : {chemin}'
    appel(methode, chemin, corps)
    return f'corrigé : {chemin}'


def de_l_evenement(evenement, donnees):
    """(méthode, chemin, republier) du texte que l'événement annonce."""
    depot = f'/repos/{DEPOT}'
    if evenement == 'issue_comment':
        return ('PATCH', f'{depot}/issues/comments/{donnees["comment"]["id"]}',
                f'{depot}/issues/{donnees["issue"]["number"]}/comments')
    if evenement == 'pull_request_review':
        return ('PUT', f'{depot}/pulls/{donnees["pull_request"]["number"]}'
                f'/reviews/{donnees["review"]["id"]}', None)
    if evenement == 'pull_request_review_comment':
        return 'PATCH', f'{depot}/pulls/comments/{donnees["comment"]["id"]}', None
    if evenement == 'issues':
        return 'PATCH', f'{depot}/issues/{donnees["issue"]["number"]}', None
    return 'PATCH', f'{depot}/pulls/{donnees["pull_request"]["number"]}', None


def recents(motif):
    """(méthode, chemin) des textes modifiés depuis JOURS jours qui portent le motif."""
    depot = f'/repos/{DEPOT}'
    debut = datetime.datetime.now(datetime.timezone.utc) - datetime.timedelta(days=JOURS)
    depuis = f'since={debut:%Y-%m-%dT%H:%M:%SZ}'
    porte = lambda o: motif in (o.get('body') or '')
    for sorte in ('issues', 'pulls'):
        for c in pages(f'{depot}/{sorte}/comments?{depuis}'):
            if porte(c):
                yield 'PATCH', f'{depot}/{sorte}/comments/{c["id"]}'
    for i in pages(f'{depot}/issues?state=all&{depuis}'):   # issues et PR
        sorte = 'pulls' if 'pull_request' in i else 'issues'
        if porte(i):
            yield 'PATCH', f'{depot}/{sorte}/{i["number"]}'
        if sorte == 'pulls':
            for r in pages(f'{depot}/pulls/{i["number"]}/reviews'):
                if porte(r):
                    yield 'PUT', f'{depot}/pulls/{i["number"]}/reviews/{r["id"]}'


def main():
    motif = os.environ.get('PIED', '').strip()
    if not motif:
        print('Secret PIED_A_RETIRER absent : rien à faire.')
        return
    evenement = os.environ['GITHUB_EVENT_NAME']
    proprietaire = os.environ.get('AUTEUR', '').strip() or DEPOT.split('/')[0]
    if evenement not in ('schedule', 'workflow_dispatch'):
        with open(os.environ['GITHUB_EVENT_PATH']) as f:
            methode, chemin, republier = de_l_evenement(evenement, json.load(f))
        print(corriger(methode, chemin, motif, proprietaire, republier) or 'Rien à retirer.')
        return
    faits, echecs = 0, 0
    for methode, chemin in recents(motif):
        try:
            fait = corriger(methode, chemin, motif, proprietaire, essai='--essai' in sys.argv)
        except urllib.error.HTTPError as e:   # un refus n'arrête pas les autres
            print(f'::error::{chemin} : HTTP {e.code}')
            echecs += 1
            continue
        if fait:
            print(fait)
            faits += 1
    print(f'{faits} texte(s) des {JOURS} derniers jours, {echecs} refus.')
    if echecs:
        sys.exit(1)


if __name__ == '__main__':
    try:
        main()
    except urllib.error.HTTPError as e:
        sys.exit(f'GitHub a refusé la correction : HTTP {e.code} {e.read().decode()[:200]}')

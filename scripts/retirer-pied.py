#!/usr/bin/env python3
"""Removes an automatic footer from a text published on GitHub.

Run by .github/workflows/commentaires.yml. The pattern comes from the PIED variable
(secret PIED_A_RETIRER): every line that contains it is removed, together with the
"---" separator before it. An issue or PR comment is deleted then
published again clean, so that the old text does not stay in its history; a
PR description, a review or a line comment is edited.

Without a pattern, or if the text does not contain it, nothing is done. Only the texts of the
repository owner are touched: another author's text (description of their PR
edited by the owner, for example) stays as it is (decision of 2026-12-07).
"""
import json
import os
import sys
import urllib.error
import urllib.request

API = os.environ.get('GITHUB_API_URL', 'https://api.github.com')
DEPOT = os.environ.get('GITHUB_REPOSITORY', '')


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
        return r.status


def main():
    motif = os.environ.get('PIED', '').strip()
    if not motif:
        print('Secret PIED_A_RETIRER absent : rien à faire.')
        return
    evenement = os.environ['GITHUB_EVENT_NAME']
    donnees = json.load(open(os.environ['GITHUB_EVENT_PATH']))
    if evenement == 'issue_comment':
        objet = donnees['comment']
    elif evenement == 'pull_request_review':
        objet = donnees['review']
    elif evenement == 'pull_request_review_comment':
        objet = donnees['comment']
    else:
        objet = donnees['pull_request']
    auteur = (objet.get('user') or {}).get('login')
    proprietaire = donnees['repository']['owner']['login']
    if auteur != proprietaire:
        print(f'Texte de {auteur}, pas du propriétaire : laissé tel quel.')
        return
    texte = objet.get('body') or ''
    if motif not in texte:
        print('Aucun pied de page.')
        return
    propre = nettoyer(texte, motif)
    if evenement == 'issue_comment':
        numero = donnees['issue']['number']
        appel('POST', f'/repos/{DEPOT}/issues/{numero}/comments', {'body': propre})
        appel('DELETE', f'/repos/{DEPOT}/issues/comments/{objet["id"]}')
        print(f'Commentaire de #{numero} republié sans pied de page.')
    elif evenement == 'pull_request_review':
        numero = donnees['pull_request']['number']
        appel('PUT', f'/repos/{DEPOT}/pulls/{numero}/reviews/{objet["id"]}', {'body': propre or '.'})
        print(f'Revue de #{numero} corrigée.')
    elif evenement == 'pull_request_review_comment':
        appel('PATCH', f'/repos/{DEPOT}/pulls/comments/{objet["id"]}', {'body': propre})
        print('Commentaire de ligne corrigé.')
    else:
        appel('PATCH', f'/repos/{DEPOT}/pulls/{objet["number"]}', {'body': propre})
        print(f'Description de #{objet["number"]} corrigée.')


if __name__ == '__main__':
    try:
        main()
    except urllib.error.HTTPError as e:
        sys.exit(f'GitHub a refusé la correction : HTTP {e.code} {e.read().decode()[:200]}')

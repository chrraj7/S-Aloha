#!/usr/bin/env python3
"""Calibrage du tri assisté des tickets (TRI-12), sur une pile de démonstration chargée.

    python3 demo/donnees/calibrer-tri.py http://localhost:8080 [--embeddings http://localhost:11434]

Le jeu d'essai (tri-assiste.json) est fictif. Deux mesures :

- **vote** (TRI-03) : les 30 essais, formulés autrement que les incidents résolus chargés,
  passent par la saisie (POST /api/triage/suggest) pour 5, 10 et 15 voisins. Pour chaque
  champ, la précision (suggestions justes parmi les suggestions) et la couverture (essais qui
  reçoivent une suggestion) ;
- **corrélation par le sens** (TRI-06) : les similarités cosinus bge-m3 entre incidents
  ouverts d'une même panne, et entre incidents sans rapport (ouverts isolés, résolus de thèmes
  différents), pour situer le seuil.

Le script remet les réglages du tri à leurs valeurs d'avant. Sortie en Markdown.
"""
import argparse
import itertools
import json
import math
import os
import time
import urllib.error
import urllib.request

ICI = os.path.dirname(os.path.abspath(__file__))


def appel(base, methode, chemin, jeton=None, corps=None):
    req = urllib.request.Request(base + chemin, method=methode, data=json.dumps(corps).encode() if corps is not None else None)
    req.add_header('Content-Type', 'application/json')
    if jeton:
        req.add_header('Authorization', f'Bearer {jeton}')
    with urllib.request.urlopen(req, timeout=60) as r:
        texte = r.read().decode()
        return json.loads(texte) if texte else None


def connexion(base, nom, mdp):
    return appel(base, 'POST', '/api/auth/login', corps={'username': nom, 'password': mdp, 'returnToken': True})['token']


def vecteurs(url, textes):
    req = urllib.request.Request(url.rstrip('/') + '/api/embed', method='POST',
                                 data=json.dumps({'model': 'bge-m3', 'input': textes}).encode())
    req.add_header('Content-Type', 'application/json')
    with urllib.request.urlopen(req, timeout=300) as r:
        vs = json.loads(r.read().decode())['embeddings']
    return [[x / (math.sqrt(sum(y * y for y in v)) or 1) for x in v] for v in vs]


def cosinus(a, b):
    return sum(x * y for x, y in zip(a, b))


def mesure_vote(base, admin, agent, jeu, voisins):
    reglages = appel(base, 'GET', '/api/admin/features/assisted-ticket-triage/settings', admin)
    appel(base, 'PUT', '/api/admin/features/assisted-ticket-triage/settings', admin, {**reglages, 'neighbours': voisins})
    time.sleep(65)   # le conteneur relit ses réglages une fois par minute au plus
    champs = {'category': 'category', 'serviceId': 'service', 'owner': 'group'}
    compte = {c: {'suggested': 0, 'right': 0} for c in champs}
    for essai in jeu['trials']:
        attendu = jeu['themes'][essai['theme']]
        reponse = appel(base, 'POST', '/api/triage/suggest', agent, {'title': essai['title'], 'description': essai['description']})
        for s in reponse['suggestions']:
            if s['field'] in champs:
                compte[s['field']]['suggested'] += 1
                valeur = s['label'] if s['field'] == 'serviceId' else s['value']
                compte[s['field']]['right'] += valeur == attendu[champs[s['field']]]
    return reglages, compte


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument('base', nargs='?', default='http://localhost:8080')
    ap.add_argument('--embeddings', default='http://localhost:11434')
    a = ap.parse_args()
    base = a.base.rstrip('/')
    with open(os.path.join(ICI, 'tri-assiste.json'), encoding='utf-8') as f:
        jeu = json.load(f)
    admin = connexion(base, 'demo.admin', 'Demo-Admin-2026')
    agent = connexion(base, 'demo.manager', 'Demo-Manager-2026')

    print('## Neighbours vote (TRI-03)\n')
    print(f'{len(jeu["trials"])} trials, {len(jeu["resolved"])} resolved incidents loaded.\n')
    print('| Neighbours | Field | Suggested | Right | Precision | Coverage |')
    print('|---|---|---|---|---|---|')
    initiaux = None
    try:
        for n in (5, 10, 15):
            reglages, compte = mesure_vote(base, admin, agent, jeu, n)
            initiaux = initiaux or reglages
            for champ, c in compte.items():
                precision = f'{100 * c["right"] / c["suggested"]:.0f}%' if c['suggested'] else '—'
                print(f'| {n} | {champ} | {c["suggested"]} | {c["right"]} | {precision} | {100 * c["suggested"] / len(jeu["trials"]):.0f}% |')
    finally:
        if initiaux:
            appel(base, 'PUT', '/api/admin/features/assisted-ticket-triage/settings', admin, initiaux)

    print('\n## Correlation by meaning (TRI-06)\n')
    ouverts = jeu['open']
    textes = [f'{o["title"]}\n{o["description"]}' for o in ouverts]
    vs = vecteurs(a.embeddings, textes)
    memes, autres = [], []
    for (i, x), (j, y) in itertools.combinations(enumerate(ouverts), 2):
        (memes if x['outage'] and x['outage'] == y['outage'] else autres).append(cosinus(vs[i], vs[j]))
    resolus = jeu['resolved']
    vr = vecteurs(a.embeddings, [f'{r["title"]}\n{r["description"]}' for r in resolus])
    sans_rapport = [cosinus(vr[i], vr[j]) for i, j in itertools.combinations(range(len(resolus)), 2)
                    if resolus[i]['theme'] != resolus[j]['theme']]
    print(f'- Same outage: {len(memes)} pairs, from {min(memes):.2f} to {max(memes):.2f} (median {sorted(memes)[len(memes) // 2]:.2f}).')
    print(f'- Unrelated open incidents: {len(autres)} pairs, from {min(autres):.2f} to {max(autres):.2f}.')
    print(f'- Resolved incidents of different themes: {len(sans_rapport)} pairs, from {min(sans_rapport):.2f} to {max(sans_rapport):.2f}.\n')
    print('| Threshold | Outage pairs found | Unrelated pairs wrongly linked (open, resolved) |')
    print('|---|---|---|')
    for k in range(40, 96, 5):
        seuil = k / 100
        vrais = sum(c >= seuil for c in memes)
        faux = sum(c >= seuil for c in autres), sum(c >= seuil for c in sans_rapport)
        print(f'| {seuil:.2f} | {vrais} / {len(memes)} | {faux[0]} / {len(autres)}, {faux[1]} / {len(sans_rapport)} |')


if __name__ == '__main__':
    main()

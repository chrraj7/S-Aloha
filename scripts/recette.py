#!/usr/bin/env python3
"""Recette de la pile de démonstration, une fois les données d'exemple chargées.

    python3 scripts/recette.py http://localhost [--fonctionnalites] [--mcp]

Passe par l'interface (nginx, port 80) comme un navigateur : page d'accueil servie,
connexion de chaque rôle de démonstration, refus de l'annuaire et lecture de ses comptes,
scan de ses comptes d'ordinateur par une tâche de découverte,
jeu de données complet lu par l'API, santé de la plateforme vue par l'Admin. Avec
--fonctionnalites (pile lancée avec le profil « fonctionnalites ») : le conteneur « features »
doit être joignable par l'API, jeton reconnu. Avec --mcp (profil « mcp ») : /mcp répond 404
tant que l'Admin n'a pas activé le serveur MCP ; activé, un jeton personnel liste par nginx les
huit outils de lecture et en appelle un ; coupé de nouveau, 404. Code 1 au premier écart. Lancé
par le job Recette de la CI (docs/reference/architecture.md § Intégration continue).
"""
import json
import sys
import time
import urllib.error
import urllib.request

BASE = (sys.argv[1] if len(sys.argv) > 1 else 'http://localhost').rstrip('/')
FONCTIONNALITES = '--fonctionnalites' in sys.argv[2:]
MCP = '--mcp' in sys.argv[2:]
COMPTES = {
    'admin': ('demo.admin', 'Demo-Admin-2026'),
    'manager': ('demo.manager', 'Demo-Manager-2026'),
    'user': ('demo.user', 'Demo-User-2026'),
}
# Compte de service de l'annuaire (docker-compose.demo.yml) : mot de passe juste, aucun groupe de rôle.
COMPTE_SANS_ROLE = ('svc-tafarina', 'Demo-Service-2026')
# Nom du contrôleur de domaine de la démonstration (docker-compose.demo.yml, « hostname »).
CONTROLEUR = 'dc01'
# Au moins ce que charge demo/donnees/charger.py (docs/reference/exploitation.md § Mode démonstration).
ATTENDU = {
    '/api/services': 5, '/api/agreements': 4, '/api/configuration-items': 9, '/api/incidents': 7,
    '/api/problems': 4, '/api/changes': 4, '/api/requests': 3, '/api/knowledge': 4,
    '/api/improvements': 3,
}
# Composants qui doivent être « OK » sur une pile neuve ; les autres peuvent être dégradés
# (pas de service d'embeddings dans la recette, tâches de fond pas encore passées).
ESSENTIELS = ('Base de données', 'Annuaire')
CONTENEUR = 'Conteneur « features »'
CONTENEUR_MCP = 'Conteneur « mcp »'
# MCP-05 ; CAR-21 : la carte d'un service ou d'un CI (cartographie, F19) ; SCM-52 : la capacité de reconstruction (F20).
OUTILS_MCP = {'search', 'get_record', 'similar_cases', 'my_work', 'ci_impact', 'triage_suggestions', 'service_map', 'reconstruction_capacity'}
ecarts = []


def appel(chemin, jeton=None, corps=None, methode=None, entetes=None):
    req = urllib.request.Request(BASE + chemin, method=methode or ('POST' if corps is not None else 'GET'),
                                 data=json.dumps(corps).encode() if corps is not None else None)
    req.add_header('Content-Type', 'application/json')
    if jeton:
        req.add_header('Authorization', f'Bearer {jeton}')
    for nom, valeur in (entetes or {}).items():
        req.add_header(nom, valeur)
    with urllib.request.urlopen(req, timeout=30) as r:
        texte = r.read().decode()
        return texte if 'json' not in r.headers.get('Content-Type', '') else json.loads(texte)


def mcp(jeton, methode, params=None):
    """Une requête du protocole MCP sur /mcp, par nginx ; la réponse (JSON ou flux SSE) décodée."""
    corps = {'jsonrpc': '2.0', 'id': 1, 'method': methode, 'params': params or {}}
    texte = appel('/mcp', jeton, corps, entetes={'Accept': 'application/json, text/event-stream'})
    if isinstance(texte, dict):
        return texte
    donnees = [ligne[len('data:'):].strip() for ligne in texte.splitlines() if ligne.startswith('data:')]
    return json.loads(donnees[-1])


def code_mcp(jeton=None):
    try:
        mcp(jeton, 'tools/list')
        return 200
    except urllib.error.HTTPError as e:
        return e.code


def recette_mcp(jetons):
    """MCP-01, MCP-03, MCP-05 : coupé, 404 ; activé, les huit outils par un jeton personnel ; recoupé, 404."""
    controle('/mcp absent tant que le serveur MCP est coupé', code_mcp() == 404)
    try:
        appel('/api/admin/features/mcp-server', jetons['admin'], {'enabled': True}, methode='PUT')
        controle('Serveur MCP activé par l\'Admin', True)
    except urllib.error.HTTPError as e:
        controle('Serveur MCP activé par l\'Admin', False, f'HTTP {e.code} : {e.read().decode()[:200]}')
        return
    secret = appel('/api/me/tokens', jetons['user'], {'name': 'Recette', 'days': 1})['secret']
    controle('/mcp sans jeton : 401', code_mcp() == 401)
    outils = {o['name'] for o in mcp(secret, 'tools/list')['result']['tools']}
    controle(f'/mcp : {len(outils)} outil(s) de lecture', outils == OUTILS_MCP, ', '.join(sorted(outils)))
    resultat = mcp(secret, 'tools/call', {'name': 'search', 'arguments': {'query': 'messagerie'}})['result']
    controle('Outil search appelé avec le jeton personnel', not resultat.get('isError'),
             resultat['content'][0]['text'][:200] if resultat.get('isError') else '')
    sante = appel('/api/admin/health', jetons['admin'])
    etat = next((c for c in sante['components'] if c['name'] == CONTENEUR_MCP), None)
    controle(f'Santé : {CONTENEUR_MCP} OK', etat is not None and etat['state'] == 'OK', etat['message'] if etat else 'absent')
    appel('/api/admin/features/mcp-server', jetons['admin'], {'enabled': False}, methode='PUT')
    controle('/mcp absent de nouveau une fois le serveur MCP coupé', code_mcp(secret) == 404)


def code_connexion(nom, mdp):
    try:
        appel('/api/auth/login', corps={'username': nom, 'password': mdp})
        return 200
    except urllib.error.HTTPError as e:
        return e.code


def recette_annuaire(jetons):
    """Ce que les tests de l'API, branchés sur un double, ne prouvent pas : les refus d'un vrai
    Active Directory, puis la lecture de ses comptes et de ses groupes."""
    nom, mdp = COMPTES['admin']
    for cas, compte, secret, attendu in (
            ('mot de passe faux', nom, mdp + 'x', 401),
            # Un AD accepte une liaison sans mot de passe comme anonyme : elle ne doit jamais partir.
            ('mot de passe vide', nom, '', 400),
            ('compte inconnu', 'demo.absent', mdp, 401),
            # Sans échappement, ce filtre LDAP trouverait demo.admin.
            ('joker dans l\'identifiant', nom[:-2] + '*', mdp, 401),
            ('compte hors des groupes de rôle', *COMPTE_SANS_ROLE, 401)):
        code = code_connexion(compte, secret)
        controle(f'Connexion refusée, {cas}', code == attendu, f'HTTP {code}, {attendu} attendu')
    session = appel('/api/auth/login', corps={'username': nom.upper(), 'password': mdp})
    controle('Connexion sans égard à la casse, sous le nom de l\'annuaire', session['username'] == nom, session['username'])

    attendus = {COMPTES[r][0]: r.capitalize() for r in COMPTES}
    lus = {u['username']: u['role'] for u in appel('/api/admin/users', jetons['admin'])['users']}
    controle('Utilisateurs de l\'annuaire, chacun à son rôle', lus == attendus, ', '.join(f'{n} {r}' for n, r in sorted(lus.items())))
    trouves = {(e['id'], e['type']) for e in appel('/api/directory/search?q=demo.', jetons['user'])}
    controle('Recherche de comptes', trouves == {(n, 'User') for n in attendus}, ', '.join(sorted(i for i, _ in trouves)))
    groupes = [e for e in appel('/api/directory/search?q=GRP-TAFARINA', jetons['user']) if e['type'] == 'Group']
    controle(f'Recherche de groupes : {len(groupes)}', len(groupes) == 3)


def scan_annuaire(admin, nom, base):
    """Crée une tâche de découverte Active Directory, la lance et rend son état final ; la tâche est supprimée."""
    tache = appel('/api/discovery/jobs', admin, corps={
        'name': nom, 'scanType': 'ActiveDirectory', 'targetRange': base, 'frequencyHours': 0,
        'windowStart': '', 'windowEnd': ''})
    try:
        appel(f"/api/discovery/jobs/{tache['id']}/run", admin, corps={})
        for _ in range(60):
            etat = appel(f"/api/discovery/jobs/{tache['id']}", admin)
            if etat['lastStatus'] not in ('En file', 'En cours'):
                break
            time.sleep(1)
        return etat
    finally:
        try:
            appel(f"/api/discovery/jobs/{tache['id']}", admin, methode='DELETE')
        except urllib.error.HTTPError:
            pass   # encore en cours après une minute : l'état rendu le dit déjà


def recette_decouverte_annuaire(jetons):
    """Le collecteur Active Directory n'a aucun test dans l'API (il lui faut un annuaire) : ici il
    lit les comptes d'ordinateur du vrai contrôleur, et un scan sur une base absente échoue en le disant."""
    admin = jetons['admin']
    etat = scan_annuaire(admin, 'Recette : ordinateurs de l\'annuaire', '')
    controle('Scan de l\'annuaire : tâche réussie', etat['lastStatus'] == 'Réussie',
             f"{etat['lastStatus']} {etat.get('lastError') or ''}".strip())
    controle(f"Scan de l'annuaire : {etat.get('lastFoundCount')} ordinateur(s)", (etat.get('lastFoundCount') or 0) >= 1)
    vus = [a for a in appel('/api/discovery/staging?source=ActiveDirectory', admin)
           if (a.get('hostname') or '').startswith(CONTROLEUR + '.')]
    controle('Contrôleur de domaine au sas, connu de l\'annuaire', len(vus) == 1 and vus[0]['inDirectory'] is True,
             ', '.join(f"{a.get('hostname')} ({a.get('sources')})" for a in vus) or 'absent')

    etat = scan_annuaire(admin, 'Recette : base absente de l\'annuaire', 'OU=Absente,DC=tafarina,DC=lan')
    controle('Scan d\'une base absente : échec dit', etat['lastStatus'] == 'En échec' and bool(etat.get('lastError')),
             f"{etat['lastStatus']} {etat.get('lastError') or ''}".strip())


def controle(libelle, ok, detail=''):
    print(('✔ ' if ok else '✖ ') + libelle + (f' — {detail}' if detail else ''))
    if not ok:
        ecarts.append(libelle)


def main():
    accueil = appel('/')
    controle('Interface servie', '<div id="root"' in accueil)
    # OPT-11 : les routes internes n'existent que sur le port interne de l'API, jamais par nginx.
    try:
        appel('/internal/events')
        controle('Routes internes absentes de l\'interface', False, '/internal/events répond 200')
    except urllib.error.HTTPError as e:
        controle('Routes internes absentes de l\'interface', e.code == 404, f'/internal/events : HTTP {e.code}')

    jetons = {}
    for role, (nom, mdp) in COMPTES.items():
        try:
            jetons[role] = appel('/api/auth/login', corps={'username': nom, 'password': mdp, 'returnToken': True})['token']
            controle(f'Connexion {nom}', True)
        except urllib.error.HTTPError as e:
            controle(f'Connexion {nom}', False, f'HTTP {e.code}')
    if len(jetons) < len(COMPTES):
        sys.exit(1)

    recette_annuaire(jetons)
    recette_decouverte_annuaire(jetons)

    for chemin, minimum in ATTENDU.items():
        liste = appel(chemin, jetons['manager'])
        n = len(liste if isinstance(liste, list) else liste.get('items', []))
        controle(f'{chemin} : {n} enregistrement(s)', n >= minimum, f'au moins {minimum} attendu(s)')

    for role in ('user', 'admin'):
        try:
            appel('/api/incidents', jetons[role])
            controle(f'Lecture des incidents par {role}', True)
        except urllib.error.HTTPError as e:
            controle(f'Lecture des incidents par {role}', False, f'HTTP {e.code}')

    sante = appel('/api/admin/health', jetons['admin'])
    if FONCTIONNALITES:
        present = any(c['name'] == CONTENEUR for c in sante['components'])
        controle(f'Santé : {CONTENEUR} contrôlé par l\'API', present, '' if present else 'FEATURES_URL fourni à l\'API ?')
    for c in sante['components']:
        essentiel = c['name'] in ESSENTIELS or (FONCTIONNALITES and c['name'] == CONTENEUR)
        controle(f"Santé : {c['name']} {c['state']}", c['state'] == 'OK' or (not essentiel and c['state'] != 'Hors service'),
                 c['message'])

    if MCP:
        recette_mcp(jetons)

    if ecarts:
        sys.exit(f'Recette : {len(ecarts)} écart(s).')
    print('Recette : aucun écart.')


if __name__ == '__main__':
    main()

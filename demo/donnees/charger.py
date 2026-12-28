#!/usr/bin/env python3
"""Charge un jeu de données de démonstration dans Tafarina, par l'API.

Passer par l'API (et non par la base) garantit que les données respectent les mêmes
règles que celles saisies dans l'interface : références, priorités, droits, statuts.
Toutes les données sont fictives.

Lancé par le service `donnees` de docker-compose.demo.yml ; utilisable seul :

    python3 demo/donnees/charger.py http://localhost

Idempotent : ne fait rien si des problèmes existent déjà.
"""
import json
import os
import sys
import time
import urllib.error
import urllib.request
from datetime import datetime, timedelta, timezone

BASE = (sys.argv[1] if len(sys.argv) > 1 else 'http://api:8080').rstrip('/')
COMPTES = {
    'admin': ('demo.admin', 'Demo-Admin-2026'),
    'manager': ('demo.manager', 'Demo-Manager-2026'),
    'user': ('demo.user', 'Demo-User-2026'),
}
MARC = {'ownerType': 'User', 'ownerId': 'demo.manager', 'ownerDisplayName': 'Marc Manager'}
URSULA = {'ownerType': 'User', 'ownerId': 'demo.user', 'ownerDisplayName': 'Ursula Utilisatrice'}
MAINTENANT = datetime.now(timezone.utc).replace(microsecond=0)
DSI = {'technicalOwnerType': 'User', 'technicalOwnerId': 'demo.manager', 'technicalOwnerDisplayName': 'Marc Manager'}
# Identification des CI (CFG-43 : portefeuille applicatif ; CFG-44 : actifs matériels). Valeurs fictives.
DETAILS_CI = {
    'VPN-GW-01': {'vendor': 'Fortinet', 'model': 'FortiGate 100F', 'serialNumber': 'FGT1HF-DEMO-0001', 'ipAddress': '10.0.0.1'},
    'FW-SIEGE-01': {'vendor': 'Fortinet', 'model': 'FortiGate 200F', 'serialNumber': 'FGT2HF-DEMO-0002', 'ipAddress': '10.0.0.254'},
    'SRV-MAIL-01': {'operatingSystem': 'Microsoft Windows Server 2016 Standard', 'ipAddress': '10.0.1.10'},
    'SAN-01': {'vendor': 'Synology', 'model': 'RackStation RS3621xs+', 'serialNumber': 'SYN-DEMO-0003', 'ipAddress': '10.0.1.20'},
    'SW-MAHAJANGA-01': {'vendor': 'Cisco', 'model': 'Catalyst 1000', 'serialNumber': 'FOC-DEMO-0004', 'ipAddress': '10.20.0.2'},
    'APP-EXCHANGE': {'appCode': 'MSG', 'businessUnit': 'Secrétariat général', 'criticality': 'Majeure', 'rtoHours': 8,
                     'rpoHours': 4, 'gdprSensitive': True, 'nis2Scope': True, **DSI, 'businessOwnerType': 'User',
                     'businessOwnerId': 'demo.user', 'businessOwnerDisplayName': 'Ursula Utilisatrice'},
    'APP-ERP': {'appCode': 'ERP', 'businessUnit': 'Direction financière', 'criticality': 'Vitale', 'rtoHours': 4,
                'rpoHours': 1, 'gdprSensitive': True, 'nis2Scope': True, **DSI, 'businessOwnerType': 'User',
                'businessOwnerId': 'demo.user', 'businessOwnerDisplayName': 'Ursula Utilisatrice'},
}


def jour(delta):
    return (MAINTENANT + timedelta(days=delta)).isoformat().replace('+00:00', 'Z')


def appel(methode, chemin, jeton=None, corps=None):
    req = urllib.request.Request(BASE + chemin, method=methode,
                                 data=json.dumps(corps).encode() if corps is not None else None)
    req.add_header('Content-Type', 'application/json')
    if jeton:
        req.add_header('Authorization', f'Bearer {jeton}')
    try:
        with urllib.request.urlopen(req, timeout=30) as r:
            texte = r.read().decode()
            return json.loads(texte) if texte else None
    except urllib.error.HTTPError as e:
        sys.exit(f'✖ {methode} {chemin} → {e.code} {e.read().decode()[:300]}')


def connexion(role):
    nom, mdp = COMPTES[role]
    for _ in range(60):  # l'API et l'annuaire peuvent encore démarrer
        try:
            return appel('POST', '/api/auth/login', corps={'username': nom, 'password': mdp, 'returnToken': True})['token']
        except (urllib.error.URLError, ConnectionError, OSError):
            time.sleep(5)
    sys.exit('✖ API injoignable')


def creer(jeton, chemin, corps, statut=None, par=None):
    """Crée un enregistrement, puis lui donne son statut. Les transitions sont
    contrôlées par l'API (SOC-05) : `statut` peut être une liste d'étapes, et `par`
    le jeton de qui les fait quand ce n'est pas l'auteur (quatre yeux)."""
    e = appel('POST', chemin, jeton, corps)
    for etape in ([statut] if isinstance(statut, str) else statut or []):
        e = appel('PUT', f'{chemin}/{e["id"]}', par or jeton, {**corps, 'status': etape})
    return e


def lier(jeton, type_, id_, reference):
    appel('POST', '/api/links', jeton, {'fromType': type_, 'fromId': id_, 'toReference': reference})


def main():
    m, u = connexion('manager'), connexion('user')
    # CHG-21 : le demandeur n'autorise pas son propre changement ; l'Admin autorise ceux du gestionnaire.
    a = connexion('admin')
    if appel('GET', '/api/problems', m):
        print('Données déjà présentes : rien à faire.')
        return

    # --- Catalogue des services et niveaux de service ---------------------------
    messagerie = creer(m, '/api/services', {**MARC, 'title': 'Messagerie',
        'description': 'Courriel et calendriers de toute l’organisation.',
        'criticality': 'Élevée', 'serviceHours': '24 h/24, 7 j/7'}, 'En service')
    vpn = creer(m, '/api/services', {**MARC, 'title': 'Accès distant (VPN)',
        'description': 'Connexion sécurisée au réseau interne depuis l’extérieur.',
        'criticality': 'Élevée', 'serviceHours': 'Jours ouvrés, 7 h – 20 h'}, 'En service')
    erp = creer(m, '/api/services', {**MARC, 'title': 'ERP Finances',
        'description': 'Comptabilité, achats et paie.',
        'criticality': 'Moyenne', 'serviceHours': 'Jours ouvrés, 8 h – 18 h'}, 'En service')
    creer(m, '/api/agreements', {**MARC, 'title': 'SLA Accès distant — Directions régionales',
        'description': 'Engagement de disponibilité et de résolution du VPN.',
        'serviceId': vpn['id'], 'customer': 'Directions régionales', 'availabilityTarget': 99.5,
        'resolutionHoursP1': 4, 'resolutionHoursP2': 8, 'resolutionHoursP3': 24, 'resolutionHoursP4': 72,
        'validFrom': jour(-90), 'validTo': jour(275), 'reviewDate': jour(-3)}, 'En vigueur')

    # --- Configuration (CMDB) ----------------------------------------------------
    def ci(titre, type_, desc):
        return creer(m, '/api/configuration-items', {**MARC, 'title': titre, 'description': desc,
            'ciType': type_, 'environment': 'Production', 'location': 'Salle serveurs — siège',
            **DETAILS_CI.get(titre, {})})
    passerelle = ci('VPN-GW-01', 'Réseau', 'Passerelle VPN principale.')
    parefeu = ci('FW-SIEGE-01', 'Réseau', 'Pare-feu périmétrique du siège.')
    mail = ci('SRV-MAIL-01', 'Serveur', 'Serveur de messagerie.')
    bdd = ci('BDD-ERP-01', 'Base de données', 'Base PostgreSQL de l’ERP.')
    for source, cible, type_ in [(passerelle, parefeu, 'Dépend de'), (mail, parefeu, 'Dépend de'),
                                 (bdd, parefeu, 'Se connecte à')]:
        appel('POST', f'/api/configuration-items/{source["id"]}/relations', m,
              {'targetReference': cible['reference'], 'type': type_})
    lier(m, 'ci', passerelle['id'], vpn['reference'])
    lier(m, 'ci', mail['id'], messagerie['reference'])
    lier(m, 'ci', bdd['id'], erp['reference'])

    # --- Incidents ---------------------------------------------------------------
    # Incident majeur : déclaré par un gestionnaire, responsable nominatif (INC-13).
    inc_vpn = creer(m, '/api/incidents', {**MARC, 'title': 'VPN inaccessible pour les directions régionales',
        'description': 'Depuis 8 h, aucune connexion VPN n’aboutit hors du siège.',
        'impact': 'Élevé', 'urgency': 'Élevée', 'category': 'Réseau',
        'affectedService': 'Accès distant (VPN)', 'isMajor': True, 'resolution': None}, 'En cours')
    lier(m, 'incident', inc_vpn['id'], passerelle['reference'])
    inc_vpn2 = creer(u, '/api/incidents', {**URSULA, 'title': 'Coupures VPN toutes les 20 minutes',
        'description': 'Les sessions VPN tombent régulièrement à Toamasina.',
        'impact': 'Moyen', 'urgency': 'Moyenne', 'category': 'Réseau',
        'affectedService': 'Accès distant (VPN)', 'isMajor': False,
        'resolution': 'Redémarrage de la passerelle : contournement en attendant l’analyse.',
        'resolutionCode': 'Contournement'}, 'Résolu')
    creer(u, '/api/incidents', {**URSULA, 'title': 'Messagerie lente le matin',
        'description': 'Ouverture des boîtes aux lettres très lente entre 8 h et 9 h.',
        'impact': 'Faible', 'urgency': 'Moyenne', 'category': 'Messagerie',
        'affectedService': 'Messagerie', 'isMajor': False, 'resolution': None})

    # --- Problèmes, analyse, actions ---------------------------------------------
    def probleme(titre, desc, impact, urgence, categorie, service):
        return appel('POST', '/api/problems', u, {'title': titre, 'description': desc, 'impact': impact,
            'urgency': urgence, 'category': categorie, 'affectedService': service,
            'status': None, 'knownErrorWorkaround': None, 'rootCause': None})

    p_vpn = probleme('Coupures récurrentes du VPN',
        'Plusieurs incidents de coupure VPN depuis la mise à jour du mois dernier.',
        'Élevé', 'Moyenne', 'Réseau', 'Accès distant (VPN)')
    # PRB-20 : un problème réactif passe en analyse une fois relié à un incident.
    lier(u, 'problem', p_vpn['id'], inc_vpn['reference'])
    lier(u, 'problem', p_vpn['id'], inc_vpn2['reference'])
    appel('POST', f'/api/problems/{p_vpn["id"]}/analyses', u, {'method': 'FIVE_WHYS',
        'dataJson': json.dumps({'problem': 'Les sessions VPN tombent toutes les 20 minutes',
            'whys': ['La passerelle renégocie les clés de session',
                     'La durée de vie des clés est passée de 8 h à 20 min',
                     'La mise à jour du firmware a réinitialisé la configuration',
                     'La configuration n’était pas sauvegardée avant la mise à jour',
                     'Aucune procédure de changement ne l’exigeait'],
            'rootCause': 'Mise à jour du firmware sans sauvegarde préalable de la configuration'},
            ensure_ascii=False),
        'conclusion': 'Mise à jour du firmware sans sauvegarde préalable de la configuration'})
    appel('PUT', f'/api/problems/{p_vpn["id"]}', m, {'title': p_vpn['title'],
        'description': p_vpn['description'], 'status': 'Erreur connue', 'impact': 'Élevé',
        'urgency': 'Moyenne', 'category': 'Réseau', 'affectedService': 'Accès distant (VPN)',
        'knownErrorWorkaround': 'Redémarrer la passerelle VPN-GW-01 ; les sessions tiennent ensuite plusieurs heures.',
        'rootCause': 'Mise à jour du firmware sans sauvegarde préalable de la configuration'})
    raci = [{'role': 'R', 'assigneeType': 'User', 'assigneeId': 'demo.user', 'assigneeDisplayName': 'Ursula Utilisatrice'},
            {'role': 'A', 'assigneeType': 'User', 'assigneeId': 'demo.manager', 'assigneeDisplayName': 'Marc Manager'},
            {'role': 'I', 'assigneeType': 'Group', 'assigneeId': 'GRP-TAFARINA-USERS', 'assigneeDisplayName': 'GRP-TAFARINA-USERS'}]
    appel('POST', f'/api/problems/{p_vpn["id"]}/actions', u, {'title': 'Restaurer la durée de vie des clés à 8 h',
        'description': 'Corriger la configuration de VPN-GW-01.', 'status': None, 'dueDate': jour(-2), 'raci': raci})
    appel('POST', f'/api/problems/{p_vpn["id"]}/actions', u, {'title': 'Sauvegarder la configuration avant toute mise à jour',
        'description': 'Ajouter l’étape au modèle de changement des équipements réseau.', 'status': None,
        'dueDate': jour(10), 'raci': raci})
    lier(u, 'problem', p_vpn['id'], passerelle['reference'])

    probleme('Échecs intermittents des sauvegardes nocturnes',
        'La sauvegarde de BDD-ERP-01 échoue une nuit sur trois.', 'Moyen', 'Moyenne',
        'Stockage', 'ERP Finances')

    # --- Changement lié au problème ----------------------------------------------
    chg = {**MARC, 'title': 'Corriger la configuration de la passerelle VPN',
        'description': 'Restaurer la durée de vie des clés et sauvegarder la configuration.',
        'changeType': 'Normal', 'risk': 'Moyen', 'plannedStart': jour(5), 'plannedEnd': jour(5),
        'implementationPlan': '1. Sauvegarder la configuration\n2. Corriger la durée de vie des clés\n3. Tester depuis une direction régionale',
        'backoutPlan': 'Restaurer la configuration sauvegardée.', 'outcome': None}
    changement = creer(m, '/api/changes', chg)
    # Un CI relié avant l'évaluation : l'analyse d'impact en part.
    lier(m, 'change', changement['id'], p_vpn['reference'])
    lier(m, 'change', changement['id'], passerelle['reference'])
    appel('PUT', f'/api/changes/{changement["id"]}', m, {**chg, 'status': 'Évalué'})
    appel('PUT', f'/api/changes/{changement["id"]}', a, {**chg, 'status': 'Autorisé'})
    appel('PUT', f'/api/changes/{changement["id"]}', m, {**chg, 'status': 'Planifié'})
    # Un changement standard naît d'un modèle du catalogue, préautorisé.
    modele = appel('POST', '/api/standard-changes', m, {'name': 'Boîte aux lettres partagée',
        'description': 'Création d’une boîte partagée pour un service.', 'implementationPlan': 'Procédure standard.',
        'backoutPlan': 'Supprimer la boîte.', 'risk': 'Faible'})
    creer(u, '/api/changes', {**URSULA, 'title': 'Ajout d’une boîte aux lettres partagée « Achats »',
        'description': 'Changement standard du catalogue.', 'changeType': 'Standard', 'risk': 'Faible',
        'plannedStart': jour(2), 'plannedEnd': jour(2), 'implementationPlan': 'Procédure standard.',
        'backoutPlan': 'Supprimer la boîte.', 'outcome': None, 'standardModelId': modele['id']})

    # --- Demandes ----------------------------------------------------------------
    creer(u, '/api/requests', {**URSULA, 'title': 'Accès VPN pour une nouvelle arrivante',
        'description': 'Prise de poste lundi à la direction régionale de Mahajanga.',
        'requestedItem': 'Compte VPN', 'requestedFor': 'demo.user',
        'requestedForDisplayName': 'Ursula Utilisatrice', 'dueDate': jour(4)})
    creer(m, '/api/requests', {**URSULA, 'title': 'Ordinateur portable pour le service Achats',
        'description': 'Remplacement d’un poste en panne.', 'requestedItem': 'Ordinateur portable',
        'requestedFor': 'demo.user', 'requestedForDisplayName': 'Ursula Utilisatrice',
        'dueDate': jour(7)}, 'Approuvée')

    # --- Connaissances -----------------------------------------------------------
    article = creer(m, '/api/knowledge', {**MARC, 'title': 'Rétablir une session VPN qui coupe',
        'description': 'Contournement de l’erreur connue sur VPN-GW-01.', 'articleType': 'Erreur connue',
        'content': 'Symptôme : la session VPN tombe toutes les 20 minutes.\n\nContournement : redémarrer la passerelle VPN-GW-01 depuis la console d’administration, puis demander aux utilisateurs de se reconnecter.\n\nCorrection définitive : changement planifié.',
        'keywords': 'vpn, coupure, passerelle', 'reviewDate': jour(60)}, 'Publié', par=a)
    lier(m, 'article', article['id'], p_vpn['reference'])

    # --- Amélioration continue ---------------------------------------------------
    creer(m, '/api/improvements', {**MARC, 'title': 'Réduire le délai de résolution des incidents P2',
        'description': 'Les incidents P2 dépassent souvent la cible de 8 h.', 'step': 2, 'priority': 'Élevée',
        'benefit': 'Respect du SLA Accès distant', 'baseline': '11 h en moyenne', 'target': '6 h',
        'outcome': None, 'dueDate': jour(45), 'value': 3, 'effort': 2}, 'Validée')

    complements(m, u, a, messagerie, erp, mail, bdd, parefeu)
    piliers(m, u, a)
    continuite(m, a)
    tri_assiste(m, a)
    print('✔ Données de démonstration chargées.')


def complements(m, u, a, messagerie, erp, mail, bdd, parefeu):
    """Second jeu : de quoi remplir registres, reporting et captures d'écran."""
    # --- Services et SLA ---------------------------------------------------------
    impression = creer(m, '/api/services', {**MARC, 'title': 'Impression',
        'description': 'Impression et numérisation sur les sites.',
        'criticality': 'Faible', 'serviceHours': 'Jours ouvrés, 8 h – 17 h'}, 'En service')
    creer(m, '/api/services', {**MARC, 'title': 'Téléphonie IP',
        'description': 'Postes téléphoniques et standard.', 'criticality': 'Moyenne',
        'serviceHours': '24 h/24, 7 j/7'}, 'En conception')
    sla = {**MARC, 'resolutionHoursP1': 4, 'resolutionHoursP2': 8, 'resolutionHoursP3': 24,
           'resolutionHoursP4': 72, 'validFrom': jour(-180), 'validTo': jour(185)}
    creer(m, '/api/agreements', {**sla, 'title': 'SLA Messagerie — toutes directions',
        'description': 'Disponibilité et résolution de la messagerie.', 'serviceId': messagerie['id'],
        'customer': 'Toutes directions', 'availabilityTarget': 99.5, 'reviewDate': jour(120)}, 'En vigueur')
    creer(m, '/api/agreements', {**sla, 'title': 'SLA ERP — Direction financière',
        'description': 'Engagement renforcé pendant les clôtures.', 'serviceId': erp['id'],
        'customer': 'Direction financière', 'availabilityTarget': 99.8, 'reviewDate': jour(60)}, 'En vigueur')
    creer(m, '/api/agreements', {**sla, 'title': 'SLA Impression — sites régionaux',
        'description': 'En cours de négociation.', 'serviceId': impression['id'],
        'customer': 'Sites régionaux', 'availabilityTarget': 98, 'reviewDate': None})

    # --- Configuration -----------------------------------------------------------
    def ci(titre, type_, lieu, desc, statut=None):
        corps = {**MARC, 'title': titre, 'description': desc, 'ciType': type_,
                 'environment': 'Production', 'location': lieu, **DETAILS_CI.get(titre, {})}
        if statut:
            corps['status'] = statut
        return appel('POST', '/api/configuration-items', m, corps)
    exchange = ci('APP-EXCHANGE', 'Application', 'Salle serveurs — siège', 'Messagerie Exchange.')
    san = ci('SAN-01', 'Stockage', 'Salle serveurs — siège', 'Baie de stockage partagée.')
    app_erp = ci('APP-ERP', 'Application', 'Salle serveurs — siège', 'Application ERP.')
    imp = ci('IMP-TOAMASINA-01', 'Autre', 'Agence de Toamasina', 'Imprimante multifonction.', 'Hors service')
    ci('SW-MAHAJANGA-01', 'Réseau', 'Agence de Mahajanga', 'Commutateur d’agence.')
    for source, cible, type_ in [(exchange, mail, 'Dépend de'), (mail, san, 'Dépend de'),
                                 (app_erp, bdd, 'Dépend de'), (bdd, san, 'Dépend de'),
                                 (imp, parefeu, 'Se connecte à')]:
        appel('POST', f'/api/configuration-items/{source["id"]}/relations', m,
              {'targetReference': cible['reference'], 'type': type_})
    lier(m, 'ci', exchange['id'], messagerie['reference'])
    lier(m, 'ci', app_erp['id'], erp['reference'])
    # CFG-47 : fin de support étendu de Windows Server 2016 (12 janvier 2027), pour l'inventaire.
    appel('POST', '/api/discovery/end-of-life', m, {'product': 'Windows Server 2016', 'endOfSupport': '2027-01-12',
          'notes': 'Fin du support étendu Microsoft.'})
    lier(m, 'ci', imp['id'], impression['reference'])

    # --- Incidents ---------------------------------------------------------------
    def incident(titre, desc, impact, urgence, cat, service, statut=None, resolution=None, par=None, **autres):
        return creer(u, '/api/incidents', {**URSULA, 'title': titre, 'description': desc,
            'impact': impact, 'urgency': urgence, 'category': cat, 'affectedService': service,
            'isMajor': False, 'resolution': resolution,
            'resolutionCode': 'Correctif appliqué' if resolution else None, **autres}, statut, par)
    incident('ERP inaccessible pendant la clôture mensuelle', 'Erreur de connexion à la base.',
             'Élevé', 'Élevée', 'Application', 'ERP Finances', 'Résolu',
             'Redémarrage du service de base de données ; surveillance renforcée.')
    incident('Imprimante de Toamasina hors ligne', 'Plus aucune impression depuis ce matin.',
             'Faible', 'Moyenne', 'Matériel', 'Impression', ['En cours', 'En attente'],
             onHoldReason='Attente fournisseur')
    incident('Boîte aux lettres pleine', 'Réception bloquée pour un utilisateur.',
             'Faible', 'Faible', 'Messagerie', 'Messagerie', ['Résolu', 'Clos'], 'Archivage et quota relevé.',
             par=m)  # INC-10 : la clôture revient au gestionnaire
    inc_erp = incident('Lenteurs ERP en fin de journée', 'Temps de réponse supérieurs à 10 s.',
                       'Moyen', 'Moyenne', 'Application', 'ERP Finances')

    # --- Problèmes ---------------------------------------------------------------
    def probleme(titre, desc, impact, urgence, cat, service):
        return appel('POST', '/api/problems', u, {'title': titre, 'description': desc,
            'impact': impact, 'urgency': urgence, 'category': cat, 'affectedService': service,
            'status': None, 'knownErrorWorkaround': None, 'rootCause': None})
    p_erp = probleme('Lenteurs récurrentes de l’ERP en fin de journée',
        'Temps de réponse dégradés chaque soir depuis trois semaines.', 'Moyen', 'Moyenne',
        'Application', 'ERP Finances')
    lier(u, 'problem', p_erp['id'], inc_erp['reference'])  # PRB-20
    appel('POST', f'/api/problems/{p_erp["id"]}/analyses', u, {'method': 'ISHIKAWA',
        'dataJson': json.dumps({'categories': {
            'Méthode': ['Traitements par lots lancés à 17 h'], 'Matériel': ['Baie SAN saturée en écriture'],
            'Main-d’œuvre': [], 'Milieu': ['Pic de saisie avant la clôture'],
            'Matière': ['Index manquant sur les écritures'], 'Mesure': ['Pas de supervision des temps de réponse']},
            'rootCause': ''}, ensure_ascii=False), 'conclusion': None})
    p_mail = probleme('Boîtes aux lettres saturées', 'Quotas atteints sans alerte préalable.',
        'Faible', 'Moyenne', 'Messagerie', 'Messagerie')
    appel('PUT', f'/api/problems/{p_mail["id"]}', m, {'title': p_mail['title'],
        'description': p_mail['description'], 'status': 'Clos', 'impact': 'Faible', 'urgency': 'Moyenne',
        'category': 'Messagerie', 'affectedService': 'Messagerie', 'knownErrorWorkaround': None,
        'rootCause': 'Aucune alerte de quota configurée sur le serveur de messagerie.',
        'closureCode': 'Non retenu'})

    # --- Changements -------------------------------------------------------------
    chg = {**MARC, 'title': 'Mise à jour du serveur de messagerie', 'description': 'Correctifs de sécurité mensuels.',
        'changeType': 'Normal', 'risk': 'Moyen', 'plannedStart': jour(-12), 'plannedEnd': jour(-12),
        'implementationPlan': 'Appliquer les correctifs, redémarrer, vérifier les flux.',
        'backoutPlan': 'Désinstaller les correctifs.', 'outcome': None}
    c = creer(m, '/api/changes', chg)
    lier(m, 'change', c['id'], mail['reference'])
    appel('PUT', f'/api/changes/{c["id"]}', m, {**chg, 'status': 'Évalué'})
    appel('PUT', f'/api/changes/{c["id"]}', a, {**chg, 'status': 'Autorisé'})
    appel('PUT', f'/api/changes/{c["id"]}', m, {**chg, 'status': 'Planifié'})
    # Début et fin réels exigés pour la mise en œuvre et la clôture.
    chg = {**chg, 'actualStart': jour(-12), 'actualEnd': jour(-12)}
    appel('PUT', f'/api/changes/{c["id"]}', m, {**chg, 'status': 'Mis en œuvre'})
    appel('PUT', f'/api/changes/{c["id"]}', m, {**chg, 'status': 'Clos', 'outcome': 'Réussi'})
    ajout = creer(u, '/api/changes', {**URSULA, 'title': 'Ajout d’un index sur les écritures comptables',
        'description': 'Correctif des lenteurs de l’ERP.', 'changeType': 'Normal', 'risk': 'Faible',
        'plannedStart': jour(7), 'plannedEnd': jour(7), 'implementationPlan': 'Créer l’index hors production, puis en production.',
        'backoutPlan': 'Supprimer l’index.', 'outcome': None})
    lier(u, 'change', ajout['id'], p_erp['reference'])
    lier(u, 'change', ajout['id'], bdd['reference'])
    appel('PUT', f'/api/changes/{ajout["id"]}', m, {**URSULA, 'title': ajout['title'], 'description': ajout['description'],
        'changeType': 'Normal', 'risk': 'Faible', 'plannedStart': jour(7), 'plannedEnd': jour(7),
        'implementationPlan': ajout['implementationPlan'], 'backoutPlan': ajout['backoutPlan'],
        'outcome': None, 'status': 'Évalué'})

    # --- Demandes, connaissances, amélioration -----------------------------------
    creer(u, '/api/requests', {**URSULA, 'title': 'Accès à l’ERP pour le contrôle de gestion',
        'description': 'Profil lecture seule.', 'requestedItem': 'Habilitation ERP',
        'requestedFor': 'demo.user', 'requestedForDisplayName': 'Ursula Utilisatrice', 'dueDate': jour(3)})
    for titre, type_, contenu in [
        ('Configurer la messagerie sur un téléphone', 'Procédure', 'Paramètres du compte, serveur et authentification.'),
        ('Que faire si l’ERP est lent ?', 'FAQ', 'Vérifier l’heure : les traitements par lots tournent à 17 h.'),
        ('Libérer de l’espace dans sa boîte aux lettres', 'Solution', 'Archiver les messages de plus d’un an.')]:
        creer(m, '/api/knowledge', {**MARC, 'title': titre, 'description': '', 'articleType': type_,
            'content': contenu, 'keywords': '', 'reviewDate': jour(200)}, 'Publié', par=a)
    for titre, etape, priorite, statut in [
        ('Superviser les temps de réponse des applications', 4, 'Élevée', 'Validée'),
        ('Former les agences à la résolution de premier niveau', 1, 'Moyenne', None)]:
        creer(m, '/api/improvements', {**MARC, 'title': titre, 'description': '', 'step': etape,
            'priority': priorite, 'benefit': 'Moins d’incidents escaladés', 'baseline': 'À mesurer',
            'target': 'À définir', 'outcome': None, 'dueDate': jour(60), 'value': 3, 'effort': 2}, statut)



def piliers(m, u, a):
    """Ce que le README met en avant, présent dès la démonstration : la résilience (cibles de continuité, données,
    fiches de reconstruction, tests de restauration), la conformité NIS 2 (une auto-évaluation renseignée aux trois
    cinquièmes), un incident de sécurité notifié à l'autorité, et deux projets."""
    # --- Résilience (CAR) : cibles des services, deux jeux de données, fiches, tests de restauration ----------------
    services = {s['title']: s for s in appel('GET', '/api/services', m)}
    for titre, rto, rpo in [('Messagerie', 6, 1), ('ERP Finances', 8, 4), ('Accès distant (VPN)', 2, 24)]:
        s = appel('GET', f"/api/services/{services[titre]['id']}", m)
        corps = {k: s.get(k) for k in ['title', 'description', 'status', 'ownerType', 'ownerId', 'ownerDisplayName',
                 'criticality', 'serviceHours', 'perimeterId', 'workingDays', 'openingTime', 'closingTime', 'holidays', 'timeZone']}
        appel('PUT', f"/api/services/{s['id']}", m, {**corps, 'rtoHours': rto, 'rpoHours': rpo})
    cis = {c['title']: c for c in appel('GET', '/api/configuration-items', m)}
    for titre, desc, rto, rpo in [('Boîtes aux lettres', 'Boîtes aux lettres et calendriers de l’organisation.', 4, 2),
                                  ('Comptabilité générale', 'Écritures, tiers et paie de l’ERP.', 6, 4)]:
        cis[titre] = appel('POST', '/api/configuration-items', m, {**MARC, 'title': titre, 'description': desc,
            'ciType': 'Données', 'environment': 'Production', 'location': 'Salle serveurs — siège', 'status': 'En service',
            'rtoHours': rto, 'rpoHours': rpo, 'gdprSensitive': True})
    for source, type_, cible in [('APP-EXCHANGE', 'Possède', 'Boîtes aux lettres'), ('Boîtes aux lettres', 'Dépend de', 'SAN-01'),
                                 ('APP-ERP', 'Possède', 'Comptabilité générale'), ('Comptabilité générale', 'Dépend de', 'BDD-ERP-01')]:
        appel('POST', f"/api/configuration-items/{cis[source]['id']}/relations", m,
              {'targetReference': cis[cible]['reference'], 'type': type_})
    # Une procédure de reconstruction par composant qui en a une : un article Publié, revu chaque année (CAR-15).
    # KB-04 : la publication revient à un autre que l'auteur, ici l'Admin.
    procedures = {}
    for titre, cible, contenu in [
            ('Reconstruire le pare-feu du siège', 'FW-SIEGE-01',
             'Matériel de rechange au site de secours.\n\n1. Monter le boîtier de rechange et le relier aux deux opérateurs.\n2. Restaurer la dernière sauvegarde de configuration.\n3. Ressaisir les règles NAT, absentes de la sauvegarde, depuis la fiche jointe.\n4. Vérifier la sortie vers Internet et l’accès de la passerelle VPN.'),
            ('Reconstruire la passerelle VPN', 'VPN-GW-01',
             'Après le pare-feu.\n\n1. Démarrer la passerelle de secours.\n2. Restaurer la configuration et les certificats.\n3. Ouvrir une session depuis un poste d’agence, puis prévenir les directions régionales.'),
            ('Restaurer la baie de stockage', 'SAN-01',
             'Au site de secours.\n\n1. Mettre la baie de secours sous tension et contrôler les disques.\n2. Restaurer les volumes depuis la copie hors ligne de la veille.\n3. Contrôler l’intégrité des volumes avant de les présenter aux serveurs.'),
            ('Reconstruire le serveur de messagerie', 'SRV-MAIL-01',
             'Après la baie de stockage.\n\n1. Déployer le serveur par le modèle Terraform.\n2. Rattacher les volumes restaurés.\n3. Vérifier la remise d’un message interne et d’un message externe.'),
            ('Reconstruire la base de l’ERP', 'BDD-ERP-01',
             'Après la baie de stockage.\n\n1. Jouer le playbook Ansible de la base.\n2. Restaurer la dernière sauvegarde et rejouer les journaux.\n3. Faire valider le dernier lot comptable par la direction financière.')]:
        procedures[cible] = creer(m, '/api/knowledge', {**MARC, 'title': titre, 'description': f'Procédure de reconstruction de {cible}.',
            'articleType': 'Procédure', 'content': contenu, 'keywords': 'reconstruction, reprise, continuité', 'reviewDate': jour(300)},
            'Publié', par=a)
    secours = 'Site de secours de Toamasina'
    for titre, heures, site, auto, outil, confiance in [
            ('SAN-01', 6, secours, 'Partielle', 'Scripts de restauration', 'Moyen'),
            ('SRV-MAIL-01', 3, secours, 'Complète', 'Terraform', 'Élevé'),
            ('APP-EXCHANGE', 2, secours, 'Partielle', 'Scripts PowerShell', 'Moyen'),
            ('Boîtes aux lettres', 4, secours, 'Aucune', None, 'Faible'),
            # Pare-feu puis passerelle : 1,5 h de bout en bout, dans le RTO de 2 h de l'accès distant (SCM-34, niveau 3).
            ('FW-SIEGE-01', 0.5, secours, 'Complète', 'Sauvegarde de configuration', 'Élevé'),
            ('BDD-ERP-01', 2, secours, 'Partielle', 'Ansible', 'Moyen'),
            ('APP-ERP', 3, secours, 'Partielle', 'Ansible', 'Moyen'),
            ('Comptabilité générale', 2, secours, 'Aucune', None, 'Moyen'),
            ('VPN-GW-01', 1, secours, 'Complète', 'Sauvegarde de configuration', 'Élevé')]:
        appel('PUT', f"/api/configuration-items/{cis[titre]['id']}/reconstruction", m, {
            'rebuildHours': heures, 'recoverySite': site, 'automation': auto, 'automationTool': outil, 'confidence': confiance,
            'procedureArticleId': procedures[titre]['id'] if titre in procedures else None})
    # Un test de plus de 12 mois et un test échoué : la page Résilience en relance deux (CAR-18).
    for titre, jours, resultat, commentaire in [
            ('SAN-01', 21, 'Réussi', 'Restauration complète de la baie en 5 h 40.'),
            ('SRV-MAIL-01', 45, 'Réussi', 'Serveur reconstruit sur le site de secours.'),
            ('BDD-ERP-01', 400, 'Réussi', ''),
            ('FW-SIEGE-01', 9, 'Échoué', 'Configuration restaurée incomplète : règles NAT absentes.')]:
        appel('POST', f"/api/configuration-items/{cis[titre]['id']}/restoration-tests", m,
              {'testedOn': jour(-jours)[:10], 'result': resultat, 'comment': commentaire})

    # --- Conformité NIS 2 : une auto-évaluation renseignée aux trois cinquièmes --------------------------------------
    corps = {**MARC, 'title': 'Évaluation NIS 2 — SI interne 2026', 'entityCategory': 'Entité essentielle',
             'description': 'Auto-évaluation sur le référentiel embarqué, avant l’audit de mars.'}
    e = appel('POST', '/api/assessments', m, corps)
    e = appel('PUT', f'/api/assessments/{e["id"]}', m, {**corps, 'status': 'En cours'})
    q = appel('GET', f'/api/assessments/{e["id"]}/questionnaire', m)
    exigences = [r for o in q['objectives'] for t in o['themes'] for r in t['requirements']]
    for i, r in enumerate(exigences[:len(exigences) * 3 // 5]):
        rep = ({'score': None, 'notApplicable': True, 'justification': 'Aucun système concerné dans ce périmètre.'} if i % 11 == 10
               else {'score': (i * 7) % 4, 'notApplicable': False, 'justification': 'Constat de l’auto-évaluation.'})
        appel('PUT', f'/api/assessments/{e["id"]}/responses/{r["id"]}', m, rep)

    # --- Incident de sécurité (INC-40) et sa notification à l'autorité, à déclarer (DRG) -------------------------------
    cyber = creer(m, '/api/incidents', {**MARC, 'title': 'Compte de messagerie compromis : hameçonnage envoyé aux partenaires',
        'description': 'Un compte de la comptabilité a envoyé 400 messages d’hameçonnage à des fournisseurs en une heure.',
        'impact': 'Élevé', 'urgency': 'Élevée', 'category': 'Sécurité', 'affectedService': 'Messagerie',
        'isMajor': False, 'isSecurity': True, 'resolution': None}, 'En cours')
    note = {**MARC, 'title': 'Compromission d’un compte de messagerie', 'incidentId': cyber['id'], 'regime': 'NIS 2',
            'description': 'Hameçonnage envoyé depuis un compte interne à des partenaires extérieurs.',
            'summary': 'Identifiants d’un compte de la comptabilité dérobés ; 400 messages d’hameçonnage envoyés à des fournisseurs.',
            'impact': 'Partenaires exposés à l’hameçonnage ; compte bloqué, sessions révoquées.',
            'suspectedMalicious': True, 'crossBorderImpact': False}
    creer(m, '/api/regulatory-notifications', note, 'À déclarer')

    # --- Projets : un Scrum mené par un non-gestionnaire (PRJ-04), un Kanban --------------------------------------------
    p = creer(m, '/api/projects', {**URSULA, 'method': 'Scrum', 'title': 'Portail libre-service v2',
        'description': 'Refonte du portail de demandes : catalogue, suivi, notifications.',
        'startDate': jour(-42), 'targetEndDate': jour(48), 'budget': 60000, 'actualCost': 31000}, 'En cours')
    sprint = appel('POST', f'/api/projects/{p["id"]}/sprints', u, {'name': 'Sprint 2', 'goal': 'Déposer et suivre une demande',
        'startDate': jour(-7), 'endDate': jour(6), 'status': 'Actif'})
    for rang, (titre, points, statut) in enumerate([('Déposer une demande depuis le catalogue', 8, 'Terminé'),
            ('Suivre l’avancement de ma demande', 5, 'En revue'), ('Notification à chaque changement de statut', 3, 'En cours'),
            ('Pièce jointe à la demande', 3, 'À faire')]):
        appel('POST', f'/api/projects/{p["id"]}/workitems', u, {'type': 'User story', 'title': titre, 'description': f'{titre}.',
            'points': points, 'rank': rang, 'acceptanceCriteria': 'Vérifié en recette par le demandeur.', 'sprintId': sprint['id'],
            'status': statut, 'assigneeId': 'demo.user', 'assigneeDisplayName': 'Ursula Utilisatrice'})
    k = creer(m, '/api/projects', {**MARC, 'method': 'Kanban', 'title': 'Industrialisation du poste de travail',
        'description': 'Flux continu d’améliorations du master et du déploiement des postes.',
        'startDate': jour(-60), 'targetEndDate': jour(120)}, 'En cours', par=a)  # PRJ-08 : Marc le pilote, l'Admin le valide
    for rang, (titre, statut, type_) in enumerate([('Master Windows 11 24H2', 'Terminé', 'Tâche'),
            ('Déploiement automatique des pilotes', 'En revue', 'Tâche'), ('Profil itinérant trop lent à l’ouverture', 'En cours', 'Bogue'),
            ('Inventaire automatique vers la CMDB', 'À faire', 'User story')]):
        appel('POST', f'/api/projects/{k["id"]}/workitems', m, {'type': type_, 'title': titre, 'description': f'{titre}.',
            'points': None, 'rank': rang, 'acceptanceCriteria': '', 'sprintId': None, 'status': statut,
            'assigneeId': 'demo.manager' if statut != 'À faire' else None,
            'assigneeDisplayName': 'Marc Manager' if statut != 'À faire' else None})


def continuite(m, a):
    """La continuité des services, telle que la démonstration la raconte : l'accès distant est éprouvé, la messagerie ne
    tient pas son objectif et un exercice se prépare pour le vérifier. Un objectif de l'indice, cinq exercices dans leurs
    cinq états, onze points de préparation tenus, le dossier hors ligne produit, la preuve jointe à l'évaluation NIS 2.
    Tout passe par l'API, qui n'antidate rien : les exercices sont datés du chargement, et l'évolution de l'indice
    commence au premier relevé du lundi (SCM-32)."""
    E = '/api/continuity-exercises'
    svc = {s['title']: s for s in appel('GET', '/api/services', m)}
    organisation = next(p['id'] for p in appel('GET', '/api/admin/perimeters', a) if p['name'] == 'Organisation')
    equipe = [{'principalType': 'User', 'principalId': 'demo.manager', 'principalDisplayName': 'Marc Manager'},
              {'principalType': 'User', 'principalId': 'demo.user', 'principalDisplayName': 'Ursula Utilisatrice'}]

    def presences(absents=()):
        return [{'principalType': 'User', 'principalId': p['principalId'], 'present': p['principalId'] not in absents} for p in equipe]

    def exercice(titre, type_, format_, nature, dans, services, scenario=None, objectifs=None):
        """Planifie l'exercice ; avec un scénario, dresse le plan d'une Reprise mesurée (SCM-12) et le déclare Préparé."""
        corps = {**MARC, 'title': titre, 'type': type_, 'format': format_, 'scenarioKind': nature, 'plannedOn': jour(dans),
                 'perimeterId': organisation, 'serviceIds': [svc[s]['id'] for s in services]}
        e = appel('POST', E, m, corps)
        plan = None
        if scenario:
            if type_ == 'Reprise' and format_ != 'Sur table':
                plan = appel('POST', f"{E}/{e['id']}/plan", m)
            e = appel('PUT', f"{E}/{e['id']}", m, {**corps, 'scenario': scenario, 'objectives': objectifs, 'participants': equipe, 'status': 'Préparé'})
        return e, corps, plan

    # Objectif de l'indice : six mois pour passer de l'état chargé à 75 (SCM-35).
    appel('PUT', f'/api/continuity/capacity/target?perimeter={organisation}', m, {'index': 75, 'dueOn': jour(180)})

    # 1. L'accès distant, éprouvé : une simulation réalisée dans le RTO, deux constats avec leur suite, close.
    #    Chaque étape Faite écrit un test de restauration réussi (SCM-06) : le service passe Éprouvé (SCM-34).
    e, _, plan = exercice('Reprise de l’accès distant après la perte de la passerelle', 'Reprise', 'Simulation', 'Panne matérielle majeure', 0,
                          ['Accès distant (VPN)'],
                          'La passerelle VPN du siège tombe en panne un lundi matin ; les directions régionales n’ont plus accès au réseau interne.',
                          'Rétablir l’accès distant sur la passerelle de secours dans le RTO de 2 h, et vérifier la procédure du pare-feu.')
    appel('POST', f"{E}/{e['id']}/realization", m, {
        'performedOn': jour(0), 'durationHours': 2.5, 'result': 'Atteint', 'presences': presences(),
        'services': [{'serviceId': svc['Accès distant (VPN)']['id'], 'recoveryHours': 1.9, 'dataLossHours': 0}],
        'steps': [{'stepId': s['id'], 'outcome': 'Faite'} for s in plan['steps']]})
    majeur = appel('POST', f"{E}/{e['id']}/findings", m, {'severity': 'Majeur',
        'text': 'Les règles NAT du pare-feu ne figurent pas dans la sauvegarde de configuration : elles ont été ressaisies à la main.'})
    appel('POST', f"{E}/{e['id']}/findings/{majeur['id']}/improvement", m)
    mineur = {'severity': 'Mineur', 'text': 'Le numéro d’astreinte de l’opérateur n’était pas à jour dans la procédure.'}
    constat = appel('POST', f"{E}/{e['id']}/findings", m, mineur)
    appel('PUT', f"{E}/{e['id']}/findings/{constat['id']}", m, {**mineur, 'accepted': True,
          'acceptanceReason': 'Corrigé en séance dans l’article de la procédure.'})
    appel('POST', f"{E}/{e['id']}/closure", m, {'feedback': 'Accès distant rétabli en 1 h 54, dans le RTO de 2 h. La passerelle de secours a '
          'démarré sans difficulté ; le pare-feu a demandé une ressaisie des règles NAT, qui fait l’objet d’une amélioration.'})

    # 2. Une crise sur table, réalisée : son retour d'expérience est attendu (SCM-22).
    e, _, _ = exercice('Rançongiciel : décider d’isoler le siège', 'Crise', 'Sur table', 'Rançongiciel ou destruction logique', 0, [],
                       'Un rançongiciel chiffre des postes du siège ; la direction doit décider d’isoler le site du reste du réseau.',
                       'Éprouver la chaîne de décision et la communication vers les directions régionales.')
    appel('POST', f"{E}/{e['id']}/realization", m, {'performedOn': jour(0), 'durationHours': 3, 'result': 'Partiellement atteint',
          'presences': presences(absents=('demo.user',))})

    # 3. La messagerie, à vérifier : exercice Préparé, plan dressé. Le visiteur le démarre lui-même (SCM-13) :
    #    une opération laissée en cours afficherait vite une durée sans rapport avec son RTO.
    exercice('Reprise de la messagerie après un rançongiciel', 'Reprise', 'Simulation', 'Rançongiciel ou destruction logique', 7, ['Messagerie'],
             'Le serveur de messagerie et sa baie de stockage sont chiffrés ; la messagerie se reconstruit sur le site de secours.',
             'Mesurer le temps de reprise de la messagerie face à son RTO de 6 h, et la perte de données constatée.')

    # 4 et 5. Le programme à venir, et un exercice annulé, qui reste au registre avec son motif (SCM-09).
    exercice('Reprise de l’ERP sur le site de secours', 'Reprise', 'Grandeur réelle', "Perte d'un site", 60, ['ERP Finances'])
    e, corps, _ = exercice('Bascule de l’impression', 'Reprise', 'Sur table', "Défaillance d'un fournisseur ou d'un opérateur", 21, ['Impression'])
    appel('PUT', f"{E}/{e['id']}", m, {**corps, 'status': 'Annulé',
          'cancellationReason': 'Le contrat d’impression change de prestataire ; l’exercice sera replanifié ensuite.'})

    # Préparation (SCM-41) : onze points tenus. Un point ordinaire se prouve par un article Publié,
    # un point sensible par une mention lue des seuls gestionnaires.
    kit = creer(m, '/api/knowledge', {**MARC, 'title': 'Kit de continuité : où trouver quoi', 'articleType': 'Procédure',
        'description': 'Ce que la cellule de reconstruction doit retrouver sans le système d’information.',
        'content': 'Classeur de la salle de crise, mis à jour chaque trimestre : annuaire de crise, cartographies imprimées, '
                   'contrats et contacts des prestataires, médias d’installation, plan de reconstruction de chaque service.',
        'keywords': 'continuité, crise, kit', 'reviewDate': jour(300)}, 'Publié', par=a)
    points = appel('GET', f'/api/continuity/preparation?perimeter={organisation}', m)['points']
    for p in [x for x in points if not x['sensitive']][:9]:
        appel('PUT', f"/api/continuity/preparation/{p['pointId']}?perimeter={organisation}", m, {**MARC, 'status': 'Prêt', 'articleIds': [kit['id']]})
    for p in [x for x in points if x['sensitive']][:2]:
        appel('PUT', f"/api/continuity/preparation/{p['pointId']}?perimeter={organisation}", m, {**MARC, 'status': 'Prêt',
              'note': 'Enveloppe scellée au coffre de la salle de crise ; voir le responsable de la continuité.'})

    # Dossier de reconstruction hors ligne (SCM-42) : produit une fois, la production est tracée.
    appel('POST', f'/api/continuity/offline-kit?perimeter={organisation}&format=json', m)

    # Preuve NIS 2 (CAR-19, SCM-24) : l'état de la résilience, figé à sa date, joint à une exigence de continuité.
    evaluation = next(x for x in appel('GET', '/api/assessments', m) if 'SI interne' in x['title'])
    q = appel('GET', f"/api/assessments/{evaluation['id']}/questionnaire", m)
    exigence = next((r for o in q['objectives'] for t in o['themes'] if 'ontinuité et reprise' in t['theme']
                     for r in t['requirements']), None)
    if exigence:
        appel('POST', f"/api/assessments/{evaluation['id']}/responses/{exigence['id']}/resilience-evidence", m)


def activer_tri(admin):
    """Active le tri assisté (OPT-03) dès que le conteneur « features » répond : il peut démarrer après l'API."""
    for _ in range(36):
        req = urllib.request.Request(BASE + '/api/admin/features/assisted-ticket-triage', method='PUT',
                                     data=json.dumps({'enabled': True}).encode())
        req.add_header('Content-Type', 'application/json')
        req.add_header('Authorization', f'Bearer {admin}')
        try:
            with urllib.request.urlopen(req, timeout=30):
                return True
        except urllib.error.HTTPError as e:
            if e.code != 400:
                return False
        except (urllib.error.URLError, OSError):
            pass
        time.sleep(5)
    return False


def attendre_index(admin, minimum):
    """Les voisins du vote sont les incidents résolus de l'index de recherche (RAG-03), tenu en tâche de fond :
    on attend qu'il les contienne, vecteurs compris quand le service d'embeddings répond, 3 minutes au plus."""
    for _ in range(36):
        etat = appel('GET', '/api/search/status', admin)
        incidents = next((s for s in etat['sources'] if s['type'] == 'incident'), None)
        if incidents and incidents['records'] >= minimum and (not etat['embeddings']['reachable']
                                                             or incidents['withVector'] >= incidents['passages']):
            return
        time.sleep(5)


def tri_assiste(m, a):
    """Mode démonstration du tri assisté (ADR-0023) : ses voisins (incidents résolus du jeu d'essai de TRI-12), le
    tri activé, puis une panne probable de quatre incidents ouverts. Sans conteneur « features » joignable, le tri
    reste coupé et seule la première partie est chargée."""
    with open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'tri-assiste.json'), encoding='utf-8') as f:
        jeu = json.load(f)
    services = {s['title']: s['id'] for s in appel('GET', '/api/services', m)}
    def corps(titre, desc, theme, groupe=True):
        t = jeu['themes'][theme] if theme else {}
        return {'title': titre, 'description': desc, 'impact': 'Moyen', 'urgency': 'Moyenne', 'isMajor': False,
                'category': t.get('categorie', ''), 'serviceId': services.get(t.get('service')),
                **({'ownerType': 'Group', 'ownerId': t['groupe'], 'ownerDisplayName': t['groupe']} if groupe and t else {})}
    for r in jeu['resolus']:
        creer(m, '/api/incidents', {**corps(r['titre'], r['description'], r['theme']), 'resolution': r['resolution'],
                                    'resolutionCode': 'Correctif appliqué'}, 'Résolu')
    if not activer_tri(a):
        print('Tri assisté non activé : conteneur « features » injoignable (profil « fonctionnalites »).')
        return
    attendre_index(a, len(jeu['resolus']))
    # Après l'activation seulement : un événement n'est inscrit au fil que si une fonctionnalité le lit (OPT-12).
    # La panne porte son service ; les incidents isolés n'en ont pas, pour ne rien relier par les règles.
    for o in jeu['ouverts']:
        c = corps(o['titre'], o['description'], o['theme'] if o['panne'] else None, groupe=False)
        if o['panne'] is None:
            c['category'] = ''
        creer(m, '/api/incidents', c)
    print('Tri assisté activé : voisins chargés, panne probable en formation.')


if __name__ == '__main__':
    main()

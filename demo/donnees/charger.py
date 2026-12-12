#!/usr/bin/env python3
"""Charge un jeu de données de démonstration dans S-Aloha, par l'API.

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
URSULA = {'ownerType': 'User', 'ownerId': 'demo.user', 'ownerDisplayName': 'Ursula User'}
MAINTENANT = datetime.now(timezone.utc).replace(microsecond=0)
DSI = {'technicalOwnerType': 'User', 'technicalOwnerId': 'demo.manager', 'technicalOwnerDisplayName': 'Marc Manager'}
# Identification des CI (CFG-43 : portefeuille applicatif ; CFG-44 : actifs matériels). Valeurs fictives.
DETAILS_CI = {
    'VPN-GW-01': {'vendor': 'Fortinet', 'model': 'FortiGate 100F', 'serialNumber': 'FGT1HF-DEMO-0001', 'ipAddress': '10.0.0.1'},
    'FW-HQ-01': {'vendor': 'Fortinet', 'model': 'FortiGate 200F', 'serialNumber': 'FGT2HF-DEMO-0002', 'ipAddress': '10.0.0.254'},
    'SRV-MAIL-01': {'operatingSystem': 'Microsoft Windows Server 2016 Standard', 'ipAddress': '10.0.1.10'},
    'SAN-01': {'vendor': 'Synology', 'model': 'RackStation RS3621xs+', 'serialNumber': 'SYN-DEMO-0003', 'ipAddress': '10.0.1.20'},
    'SW-MAHAJANGA-01': {'vendor': 'Cisco', 'model': 'Catalyst 1000', 'serialNumber': 'FOC-DEMO-0004', 'ipAddress': '10.20.0.2'},
    'APP-EXCHANGE': {'appCode': 'MSG', 'businessUnit': 'General secretariat', 'criticality': 'Major', 'rtoHours': 8,
                     'rpoHours': 4, 'gdprSensitive': True, 'nis2Scope': True, **DSI, 'businessOwnerType': 'User',
                     'businessOwnerId': 'demo.user', 'businessOwnerDisplayName': 'Ursula User'},
    'APP-ERP': {'appCode': 'ERP', 'businessUnit': 'Finance department', 'criticality': 'Vital', 'rtoHours': 4,
                'rpoHours': 1, 'gdprSensitive': True, 'nis2Scope': True, **DSI, 'businessOwnerType': 'User',
                'businessOwnerId': 'demo.user', 'businessOwnerDisplayName': 'Ursula User'},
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
    sys.exit('✖ API unreachable')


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
        print('Data already present: nothing to do.')
        return

    # --- Catalogue des services et niveaux de service ---------------------------
    messagerie = creer(m, '/api/services', {**MARC, 'title': 'Email',
        'description': 'Email and calendars for the whole organisation.',
        'criticality': 'High', 'serviceHours': '24 h/24, 7 j/7'}, 'In service')
    vpn = creer(m, '/api/services', {**MARC, 'title': 'Remote access (VPN)',
        'description': 'Secure connection to the internal network from outside.',
        'criticality': 'High', 'serviceHours': 'Working days, 7 am – 8 pm'}, 'In service')
    erp = creer(m, '/api/services', {**MARC, 'title': 'Finance ERP',
        'description': 'Accounting, purchasing and payroll.',
        'criticality': 'Medium', 'serviceHours': 'Working days, 8 am – 6 pm'}, 'In service')
    creer(m, '/api/agreements', {**MARC, 'title': 'Remote access SLA — Regional offices',
        'description': 'Availability and resolution commitment for the VPN.',
        'serviceId': vpn['id'], 'customer': 'Regional offices', 'availabilityTarget': 99.5,
        'resolutionHoursP1': 4, 'resolutionHoursP2': 8, 'resolutionHoursP3': 24, 'resolutionHoursP4': 72,
        'validFrom': jour(-90), 'validTo': jour(275), 'reviewDate': jour(-3)}, 'Active')

    # --- Configuration (CMDB) ----------------------------------------------------
    def ci(titre, type_, desc):
        return creer(m, '/api/configuration-items', {**MARC, 'title': titre, 'description': desc,
            'ciType': type_, 'environment': 'Production', 'location': 'Server room — headquarters',
            **DETAILS_CI.get(titre, {})})
    passerelle = ci('VPN-GW-01', 'Network', 'Main VPN gateway.')
    parefeu = ci('FW-HQ-01', 'Network', 'Headquarters perimeter firewall.')
    mail = ci('SRV-MAIL-01', 'Server', 'Mail server.')
    bdd = ci('DB-ERP-01', 'Database', 'PostgreSQL database of the ERP.')
    for source, cible, type_ in [(passerelle, parefeu, 'Depends on'), (mail, parefeu, 'Depends on'),
                                 (bdd, parefeu, 'Connects to')]:
        appel('POST', f'/api/configuration-items/{source["id"]}/relations', m,
              {'targetReference': cible['reference'], 'type': type_})
    lier(m, 'ci', passerelle['id'], vpn['reference'])
    lier(m, 'ci', mail['id'], messagerie['reference'])
    lier(m, 'ci', bdd['id'], erp['reference'])

    # --- Incidents ---------------------------------------------------------------
    # Incident majeur : déclaré par un gestionnaire, responsable nominatif (INC-13).
    inc_vpn = creer(m, '/api/incidents', {**MARC, 'title': 'VPN unavailable for the regional offices',
        'description': 'Since 8 am, no VPN connection gets through outside headquarters.',
        'impact': 'High', 'urgency': 'High', 'category': 'Network',
        'affectedService': 'Remote access (VPN)', 'isMajor': True, 'resolution': None}, 'In progress')
    lier(m, 'incident', inc_vpn['id'], passerelle['reference'])
    inc_vpn2 = creer(u, '/api/incidents', {**URSULA, 'title': 'VPN dropping every 20 minutes',
        'description': 'VPN sessions keep dropping in Toamasina.',
        'impact': 'Medium', 'urgency': 'Medium', 'category': 'Network',
        'affectedService': 'Remote access (VPN)', 'isMajor': False,
        'resolution': 'Gateway restart: workaround pending the analysis.',
        'resolutionCode': 'Workaround'}, 'Resolved')
    creer(u, '/api/incidents', {**URSULA, 'title': 'Email slow in the morning',
        'description': 'Mailboxes very slow to open between 8 am and 9 am.',
        'impact': 'Low', 'urgency': 'Medium', 'category': 'Email',
        'affectedService': 'Email', 'isMajor': False, 'resolution': None})

    # --- Problèmes, analyse, actions ---------------------------------------------
    def probleme(titre, desc, impact, urgence, categorie, service):
        return appel('POST', '/api/problems', u, {'title': titre, 'description': desc, 'impact': impact,
            'urgency': urgence, 'category': categorie, 'affectedService': service,
            'status': None, 'knownErrorWorkaround': None, 'rootCause': None})

    p_vpn = probleme('Recurring VPN outages',
        'Several VPN outage incidents since last month\'s update.',
        'High', 'Medium', 'Network', 'Remote access (VPN)')
    # PRB-20 : un problème réactif passe en analyse une fois relié à un incident.
    lier(u, 'problem', p_vpn['id'], inc_vpn['reference'])
    lier(u, 'problem', p_vpn['id'], inc_vpn2['reference'])
    appel('POST', f'/api/problems/{p_vpn["id"]}/analyses', u, {'method': 'FIVE_WHYS',
        'dataJson': json.dumps({'problem': 'VPN sessions drop every 20 minutes',
            'whys': ['The gateway renegotiates the session keys',
                     'The key lifetime went from 8 h to 20 min',
                     'The firmware update reset the configuration',
                     'The configuration was not backed up before the update',
                     'No change procedure required it'],
            'rootCause': 'Firmware update without a prior backup of the configuration'},
            ensure_ascii=False),
        'conclusion': 'Firmware update without a prior backup of the configuration'})
    appel('PUT', f'/api/problems/{p_vpn["id"]}', m, {'title': p_vpn['title'],
        'description': p_vpn['description'], 'status': 'Known error', 'impact': 'High',
        'urgency': 'Medium', 'category': 'Network', 'affectedService': 'Remote access (VPN)',
        'knownErrorWorkaround': 'Restart the VPN-GW-01 gateway; the sessions then hold for several hours.',
        'rootCause': 'Firmware update without a prior backup of the configuration'})
    raci = [{'role': 'R', 'assigneeType': 'User', 'assigneeId': 'demo.user', 'assigneeDisplayName': 'Ursula User'},
            {'role': 'A', 'assigneeType': 'User', 'assigneeId': 'demo.manager', 'assigneeDisplayName': 'Marc Manager'},
            {'role': 'I', 'assigneeType': 'Group', 'assigneeId': 'GRP-SALOHA-USERS', 'assigneeDisplayName': 'GRP-SALOHA-USERS'}]
    appel('POST', f'/api/problems/{p_vpn["id"]}/actions', u, {'title': 'Restore the key lifetime to 8 h',
        'description': 'Correct the configuration of VPN-GW-01.', 'status': None, 'dueDate': jour(-2), 'raci': raci})
    appel('POST', f'/api/problems/{p_vpn["id"]}/actions', u, {'title': 'Back up the configuration before any update',
        'description': 'Add the step to the network equipment change model.', 'status': None,
        'dueDate': jour(10), 'raci': raci})
    lier(u, 'problem', p_vpn['id'], passerelle['reference'])

    probleme('Intermittent failures of the nightly backups',
        'The backup of DB-ERP-01 fails one night in three.', 'Medium', 'Medium',
        'Storage', 'Finance ERP')

    # --- Changement lié au problème ----------------------------------------------
    chg = {**MARC, 'title': 'Correct the configuration of the VPN gateway',
        'description': 'Restore the key lifetime and back up the configuration.',
        'changeType': 'Normal', 'risk': 'Medium', 'plannedStart': jour(5), 'plannedEnd': jour(5),
        'implementationPlan': '1. Back up the configuration\n2. Correct the key lifetime\n3. Test from a regional office',
        'backoutPlan': 'Restore the backed-up configuration.', 'outcome': None}
    changement = creer(m, '/api/changes', chg)
    # Un CI relié avant l'évaluation : l'analyse d'impact en part.
    lier(m, 'change', changement['id'], p_vpn['reference'])
    lier(m, 'change', changement['id'], passerelle['reference'])
    appel('PUT', f'/api/changes/{changement["id"]}', m, {**chg, 'status': 'Assessed'})
    appel('PUT', f'/api/changes/{changement["id"]}', a, {**chg, 'status': 'Authorised'})
    appel('PUT', f'/api/changes/{changement["id"]}', m, {**chg, 'status': 'Scheduled'})
    # Un changement standard naît d'un modèle du catalogue, préautorisé.
    modele = appel('POST', '/api/standard-changes', m, {'name': 'Shared mailbox',
        'description': 'Creation of a shared mailbox for a department.', 'implementationPlan': 'Standard procedure.',
        'backoutPlan': 'Delete the mailbox.', 'risk': 'Low'})
    creer(u, '/api/changes', {**URSULA, 'title': 'Addition of a shared mailbox “Purchasing”',
        'description': 'Standard change from the catalogue.', 'changeType': 'Standard', 'risk': 'Low',
        'plannedStart': jour(2), 'plannedEnd': jour(2), 'implementationPlan': 'Standard procedure.',
        'backoutPlan': 'Delete the mailbox.', 'outcome': None, 'standardModelId': modele['id']})

    # --- Demandes ----------------------------------------------------------------
    creer(u, '/api/requests', {**URSULA, 'title': 'VPN access for a new starter',
        'description': 'Starting on Monday at the Mahajanga regional office.',
        'requestedItem': 'VPN account', 'requestedFor': 'demo.user',
        'requestedForDisplayName': 'Ursula User', 'dueDate': jour(4)})
    creer(m, '/api/requests', {**URSULA, 'title': 'Laptop for the Purchasing department',
        'description': 'Replacement of a broken workstation.', 'requestedItem': 'Laptop',
        'requestedFor': 'demo.user', 'requestedForDisplayName': 'Ursula User',
        'dueDate': jour(7)}, 'Approved')

    # --- Connaissances -----------------------------------------------------------
    article = creer(m, '/api/knowledge', {**MARC, 'title': 'Restore a VPN session that keeps dropping',
        'description': 'Workaround for the known error on VPN-GW-01.', 'articleType': 'Known error',
        'content': 'Symptom: the VPN session drops every 20 minutes.\n\nWorkaround: restart the VPN-GW-01 gateway from the administration console, then ask the users to reconnect.\n\nPermanent fix: scheduled change.',
        'keywords': 'vpn, outage, gateway', 'reviewDate': jour(60)}, 'Published', par=a)
    lier(m, 'article', article['id'], p_vpn['reference'])

    # --- Amélioration continue ---------------------------------------------------
    creer(m, '/api/improvements', {**MARC, 'title': 'Reduce the resolution time of P2 incidents',
        'description': 'P2 incidents often exceed the 8 h target.', 'step': 2, 'priority': 'High',
        'benefit': 'Meeting the Remote access SLA', 'baseline': '11 h on average', 'target': '6 h',
        'outcome': None, 'dueDate': jour(45), 'value': 3, 'effort': 2}, 'Validated')

    complements(m, u, a, messagerie, erp, mail, bdd, parefeu)
    piliers(m, u)
    tri_assiste(m, a)
    print('✔ Demo data loaded.')


def complements(m, u, a, messagerie, erp, mail, bdd, parefeu):
    """Second jeu : de quoi remplir registres, reporting et captures d'écran."""
    # --- Services et SLA ---------------------------------------------------------
    impression = creer(m, '/api/services', {**MARC, 'title': 'Printing',
        'description': 'Printing and scanning on the sites.',
        'criticality': 'Low', 'serviceHours': 'Working days, 8 am – 5 pm'}, 'In service')
    creer(m, '/api/services', {**MARC, 'title': 'IP telephony',
        'description': 'Desk phones and switchboard.', 'criticality': 'Medium',
        'serviceHours': '24 h/24, 7 j/7'}, 'In design')
    sla = {**MARC, 'resolutionHoursP1': 4, 'resolutionHoursP2': 8, 'resolutionHoursP3': 24,
           'resolutionHoursP4': 72, 'validFrom': jour(-180), 'validTo': jour(185)}
    creer(m, '/api/agreements', {**sla, 'title': 'Email SLA — all departments',
        'description': 'Availability and resolution of email.', 'serviceId': messagerie['id'],
        'customer': 'All departments', 'availabilityTarget': 99.5, 'reviewDate': jour(120)}, 'Active')
    creer(m, '/api/agreements', {**sla, 'title': 'ERP SLA — Finance department',
        'description': 'Stronger commitment during the closings.', 'serviceId': erp['id'],
        'customer': 'Finance department', 'availabilityTarget': 99.8, 'reviewDate': jour(60)}, 'Active')
    creer(m, '/api/agreements', {**sla, 'title': 'Printing SLA — regional sites',
        'description': 'Under negotiation.', 'serviceId': impression['id'],
        'customer': 'Regional sites', 'availabilityTarget': 98, 'reviewDate': None})

    # --- Configuration -----------------------------------------------------------
    def ci(titre, type_, lieu, desc, statut=None):
        corps = {**MARC, 'title': titre, 'description': desc, 'ciType': type_,
                 'environment': 'Production', 'location': lieu, **DETAILS_CI.get(titre, {})}
        if statut:
            corps['status'] = statut
        return appel('POST', '/api/configuration-items', m, corps)
    exchange = ci('APP-EXCHANGE', 'Application', 'Server room — headquarters', 'Exchange mail.')
    san = ci('SAN-01', 'Storage', 'Server room — headquarters', 'Shared storage array.')
    app_erp = ci('APP-ERP', 'Application', 'Server room — headquarters', 'ERP application.')
    imp = ci('PRN-TOAMASINA-01', 'Other', 'Toamasina branch', 'Multifunction printer.', 'Out of service')
    ci('SW-MAHAJANGA-01', 'Network', 'Mahajanga branch', 'Branch switch.')
    for source, cible, type_ in [(exchange, mail, 'Depends on'), (mail, san, 'Depends on'),
                                 (app_erp, bdd, 'Depends on'), (bdd, san, 'Depends on'),
                                 (imp, parefeu, 'Connects to')]:
        appel('POST', f'/api/configuration-items/{source["id"]}/relations', m,
              {'targetReference': cible['reference'], 'type': type_})
    lier(m, 'ci', exchange['id'], messagerie['reference'])
    lier(m, 'ci', app_erp['id'], erp['reference'])
    # CFG-47 : fin de support étendu de Windows Server 2016 (12 janvier 2027), pour l'inventaire.
    appel('POST', '/api/discovery/end-of-life', m, {'product': 'Windows Server 2016', 'endOfSupport': '2027-01-12',
          'notes': 'End of Microsoft extended support.'})
    lier(m, 'ci', imp['id'], impression['reference'])

    # --- Incidents ---------------------------------------------------------------
    def incident(titre, desc, impact, urgence, cat, service, statut=None, resolution=None, par=None, **autres):
        return creer(u, '/api/incidents', {**URSULA, 'title': titre, 'description': desc,
            'impact': impact, 'urgency': urgence, 'category': cat, 'affectedService': service,
            'isMajor': False, 'resolution': resolution,
            'resolutionCode': 'Fix applied' if resolution else None, **autres}, statut, par)
    incident('ERP unavailable during the month-end closing', 'Database connection error.',
             'High', 'High', 'Application', 'Finance ERP', 'Resolved',
             'Database service restarted; closer monitoring.')
    incident('Toamasina printer offline', 'Nothing has printed since this morning.',
             'Low', 'Medium', 'Hardware', 'Printing', ['In progress', 'On hold'],
             onHoldReason='Awaiting supplier')
    incident('Mailbox full', 'Reception blocked for one user.',
             'Low', 'Low', 'Email', 'Email', ['Resolved', 'Closed'], 'Archiving and quota raised.',
             par=m)  # INC-10 : la clôture revient au gestionnaire
    inc_erp = incident('ERP slowdowns at the end of the day', 'Response times above 10 s.',
                       'Medium', 'Medium', 'Application', 'Finance ERP')

    # --- Problèmes ---------------------------------------------------------------
    def probleme(titre, desc, impact, urgence, cat, service):
        return appel('POST', '/api/problems', u, {'title': titre, 'description': desc,
            'impact': impact, 'urgency': urgence, 'category': cat, 'affectedService': service,
            'status': None, 'knownErrorWorkaround': None, 'rootCause': None})
    p_erp = probleme('Recurring ERP slowdowns at the end of the day',
        'Response times degraded every evening for three weeks.', 'Medium', 'Medium',
        'Application', 'Finance ERP')
    lier(u, 'problem', p_erp['id'], inc_erp['reference'])  # PRB-20
    appel('POST', f'/api/problems/{p_erp["id"]}/analyses', u, {'method': 'ISHIKAWA',
        'dataJson': json.dumps({'categories': {
            'Method': ['Batch jobs started at 5 pm'], 'Machine': ['SAN array saturated on writes'],
            'Manpower': [], 'Milieu': ['Data entry peak before the closing'],
            'Material': ['Missing index on the accounting entries'], 'Measurement': ['No monitoring of response times']},
            'rootCause': ''}, ensure_ascii=False), 'conclusion': None})
    p_mail = probleme('Mailboxes full', 'Quotas reached without any prior alert.',
        'Low', 'Medium', 'Email', 'Email')
    appel('PUT', f'/api/problems/{p_mail["id"]}', m, {'title': p_mail['title'],
        'description': p_mail['description'], 'status': 'Closed', 'impact': 'Low', 'urgency': 'Medium',
        'category': 'Email', 'affectedService': 'Email', 'knownErrorWorkaround': None,
        'rootCause': 'No quota alert configured on the mail server.',
        'closureCode': 'Not pursued'})

    # --- Changements -------------------------------------------------------------
    chg = {**MARC, 'title': 'Mail server update', 'description': 'Monthly security patches.',
        'changeType': 'Normal', 'risk': 'Medium', 'plannedStart': jour(-12), 'plannedEnd': jour(-12),
        'implementationPlan': 'Apply the patches, restart, check the mail flows.',
        'backoutPlan': 'Uninstall the patches.', 'outcome': None}
    c = creer(m, '/api/changes', chg)
    lier(m, 'change', c['id'], mail['reference'])
    appel('PUT', f'/api/changes/{c["id"]}', m, {**chg, 'status': 'Assessed'})
    appel('PUT', f'/api/changes/{c["id"]}', a, {**chg, 'status': 'Authorised'})
    appel('PUT', f'/api/changes/{c["id"]}', m, {**chg, 'status': 'Scheduled'})
    # Début et fin réels exigés pour la mise en œuvre et la clôture.
    chg = {**chg, 'actualStart': jour(-12), 'actualEnd': jour(-12)}
    appel('PUT', f'/api/changes/{c["id"]}', m, {**chg, 'status': 'Implemented'})
    appel('PUT', f'/api/changes/{c["id"]}', m, {**chg, 'status': 'Closed', 'outcome': 'Successful'})
    ajout = creer(u, '/api/changes', {**URSULA, 'title': 'Addition of an index on the accounting entries',
        'description': 'Fix for the ERP slowdowns.', 'changeType': 'Normal', 'risk': 'Low',
        'plannedStart': jour(7), 'plannedEnd': jour(7), 'implementationPlan': 'Create the index outside production, then in production.',
        'backoutPlan': 'Drop the index.', 'outcome': None})
    lier(u, 'change', ajout['id'], p_erp['reference'])
    lier(u, 'change', ajout['id'], bdd['reference'])
    appel('PUT', f'/api/changes/{ajout["id"]}', m, {**URSULA, 'title': ajout['title'], 'description': ajout['description'],
        'changeType': 'Normal', 'risk': 'Low', 'plannedStart': jour(7), 'plannedEnd': jour(7),
        'implementationPlan': ajout['implementationPlan'], 'backoutPlan': ajout['backoutPlan'],
        'outcome': None, 'status': 'Assessed'})

    # --- Demandes, connaissances, amélioration -----------------------------------
    creer(u, '/api/requests', {**URSULA, 'title': 'ERP access for management control',
        'description': 'Read-only profile.', 'requestedItem': 'ERP authorisation',
        'requestedFor': 'demo.user', 'requestedForDisplayName': 'Ursula User', 'dueDate': jour(3)})
    for titre, type_, contenu in [
        ('Set up email on a phone', 'Procedure', 'Account settings, server and authentication.'),
        ('What to do if the ERP is slow?', 'FAQ', 'Check the time: the batch jobs run at 5 pm.'),
        ('Free up space in your mailbox', 'Solution', 'Archive the messages older than one year.')]:
        creer(m, '/api/knowledge', {**MARC, 'title': titre, 'description': '', 'articleType': type_,
            'content': contenu, 'keywords': '', 'reviewDate': jour(200)}, 'Published', par=a)
    for titre, etape, priorite, statut in [
        ('Monitor the response times of the applications', 4, 'High', 'Validated'),
        ('Train the branches in first-level resolution', 1, 'Medium', None)]:
        creer(m, '/api/improvements', {**MARC, 'title': titre, 'description': '', 'step': etape,
            'priority': priorite, 'benefit': 'Fewer escalated incidents', 'baseline': 'To be measured',
            'target': 'To be defined', 'outcome': None, 'dueDate': jour(60), 'value': 3, 'effort': 2}, statut)



def piliers(m, u):
    """Ce que le README met en avant, présent dès la démonstration : la résilience (cibles de continuité, données,
    fiches de reconstruction, tests de restauration), la conformité NIS 2 (une auto-évaluation renseignée aux trois
    cinquièmes), un incident de sécurité notifié à l'autorité, et deux projets."""
    # --- Résilience (CAR) : cibles des services, deux jeux de données, fiches, tests de restauration ----------------
    services = {s['title']: s for s in appel('GET', '/api/services', m)}
    for titre, rto, rpo in [('Email', 6, 1), ('Finance ERP', 8, 4), ('Remote access (VPN)', 2, 24)]:
        s = appel('GET', f"/api/services/{services[titre]['id']}", m)
        corps = {k: s.get(k) for k in ['title', 'description', 'status', 'ownerType', 'ownerId', 'ownerDisplayName',
                 'criticality', 'serviceHours', 'perimeterId', 'workingDays', 'openingTime', 'closingTime', 'holidays', 'timeZone']}
        appel('PUT', f"/api/services/{s['id']}", m, {**corps, 'rtoHours': rto, 'rpoHours': rpo})
    cis = {c['title']: c for c in appel('GET', '/api/configuration-items', m)}
    for titre, desc, rto, rpo in [('Mailboxes', 'Mailboxes and calendars of the organisation.', 4, 2),
                                  ('General accounting', 'Entries, third parties and payroll of the ERP.', 6, 4)]:
        cis[titre] = appel('POST', '/api/configuration-items', m, {**MARC, 'title': titre, 'description': desc,
            'ciType': 'Data', 'environment': 'Production', 'location': 'Server room — headquarters', 'status': 'In service',
            'rtoHours': rto, 'rpoHours': rpo, 'gdprSensitive': True})
    for source, type_, cible in [('APP-EXCHANGE', 'Owns', 'Mailboxes'), ('Mailboxes', 'Depends on', 'SAN-01'),
                                 ('APP-ERP', 'Owns', 'General accounting'), ('General accounting', 'Depends on', 'DB-ERP-01')]:
        appel('POST', f"/api/configuration-items/{cis[source]['id']}/relations", m,
              {'targetReference': cis[cible]['reference'], 'type': type_})
    article = next((x for x in appel('GET', '/api/knowledge', m) if x['status'] == 'Published'), None)
    secours = 'Toamasina recovery site'
    for titre, heures, site, auto, outil, confiance, procedure in [
            ('SAN-01', 6, secours, 'Partial', 'Restore scripts', 'Medium', True),
            ('SRV-MAIL-01', 3, secours, 'Full', 'Terraform', 'High', True),
            ('APP-EXCHANGE', 2, secours, 'Partial', 'PowerShell scripts', 'Medium', False),
            ('Mailboxes', 4, secours, 'None', None, 'Low', False),
            ('FW-HQ-01', 1, None, 'Full', 'Configuration backup', 'High', False),
            ('DB-ERP-01', 2, secours, 'Partial', 'Ansible', 'Medium', True),
            ('APP-ERP', 3, secours, 'Partial', 'Ansible', 'Medium', False),
            ('General accounting', 2, secours, 'None', None, 'Medium', False),
            ('VPN-GW-01', 1.5, None, 'Full', 'Configuration backup', 'High', False)]:
        appel('PUT', f"/api/configuration-items/{cis[titre]['id']}/reconstruction", m, {
            'rebuildHours': heures, 'recoverySite': site, 'automation': auto, 'automationTool': outil, 'confidence': confiance,
            'procedureArticleId': article['id'] if procedure and article else None})
    # Un test de plus de 12 mois et un test échoué : la page Résilience en relance deux (CAR-18).
    for titre, jours, resultat, commentaire in [
            ('SAN-01', 21, 'Successful', 'Full restore of the array in 5 h 40.'),
            ('SRV-MAIL-01', 45, 'Successful', 'Server rebuilt on the recovery site.'),
            ('DB-ERP-01', 400, 'Successful', ''),
            ('FW-HQ-01', 9, 'Failed', 'Incomplete configuration restored: NAT rules missing.')]:
        appel('POST', f"/api/configuration-items/{cis[titre]['id']}/restoration-tests", m,
              {'testedOn': jour(-jours)[:10], 'result': resultat, 'comment': commentaire})

    # --- Conformité NIS 2 : une auto-évaluation renseignée aux trois cinquièmes --------------------------------------
    corps = {**MARC, 'title': 'NIS 2 assessment — internal IT 2026', 'entityCategory': 'Essential entity',
             'description': 'Self-assessment against the built-in framework, before the March audit.'}
    e = appel('POST', '/api/assessments', m, corps)
    e = appel('PUT', f'/api/assessments/{e["id"]}', m, {**corps, 'status': 'In progress'})
    q = appel('GET', f'/api/assessments/{e["id"]}/questionnaire', m)
    exigences = [r for o in q['objectives'] for t in o['themes'] for r in t['requirements']]
    for i, r in enumerate(exigences[:len(exigences) * 3 // 5]):
        rep = ({'score': None, 'notApplicable': True, 'justification': 'No system concerned in this perimeter.'} if i % 11 == 10
               else {'score': (i * 7) % 4, 'notApplicable': False, 'justification': 'Finding of the self-assessment.'})
        appel('PUT', f'/api/assessments/{e["id"]}/responses/{r["id"]}', m, rep)

    # --- Incident de sécurité (INC-40) et sa notification à l'autorité, à déclarer (DRG) -------------------------------
    cyber = creer(m, '/api/incidents', {**MARC, 'title': 'Compromised mail account: phishing sent to partners',
        'description': 'An accounting account sent 400 phishing messages to suppliers in one hour.',
        'impact': 'High', 'urgency': 'High', 'category': 'Security', 'affectedService': 'Email',
        'isMajor': False, 'isSecurity': True, 'resolution': None}, 'In progress')
    note = {**MARC, 'title': 'Compromise of a mail account', 'incidentId': cyber['id'], 'regime': 'NIS 2',
            'description': 'Phishing sent from an internal account to outside partners.',
            'summary': 'Credentials of an accounting account stolen; 400 phishing messages sent to suppliers.',
            'impact': 'Partners exposed to phishing; account blocked, sessions revoked.',
            'suspectedMalicious': True, 'crossBorderImpact': False}
    creer(m, '/api/regulatory-notifications', note, 'To declare')

    # --- Projets : un Scrum mené par un non-gestionnaire (PRJ-04), un Kanban --------------------------------------------
    p = creer(m, '/api/projects', {**URSULA, 'method': 'Scrum', 'title': 'Self-service portal v2',
        'description': 'Redesign of the request portal: catalogue, tracking, notifications.',
        'startDate': jour(-42), 'targetEndDate': jour(48), 'budget': 60000, 'actualCost': 31000}, 'In progress')
    sprint = appel('POST', f'/api/projects/{p["id"]}/sprints', u, {'name': 'Sprint 2', 'goal': 'Submit and track a request',
        'startDate': jour(-7), 'endDate': jour(6), 'status': 'Active'})
    for rang, (titre, points, statut) in enumerate([('Submit a request from the catalogue', 8, 'Done'),
            ('Track the progress of my request', 5, 'In review'), ('Notification at every status change', 3, 'In progress'),
            ('Attachment to the request', 3, 'To do')]):
        appel('POST', f'/api/projects/{p["id"]}/workitems', u, {'type': 'User story', 'title': titre, 'description': f'{titre}.',
            'points': points, 'rank': rang, 'acceptanceCriteria': 'Checked in acceptance testing by the requester.', 'sprintId': sprint['id'],
            'status': statut, 'assigneeId': 'demo.user', 'assigneeDisplayName': 'Ursula User'})
    k = creer(m, '/api/projects', {**MARC, 'method': 'Kanban', 'title': 'Workstation industrialisation',
        'description': 'Continuous flow of improvements to the master image and the workstation deployment.',
        'startDate': jour(-60), 'targetEndDate': jour(120)}, 'In progress')
    for rang, (titre, statut, type_) in enumerate([('Windows 11 24H2 master image', 'Done', 'Task'),
            ('Automatic driver deployment', 'In review', 'Task'), ('Roaming profile too slow to open', 'In progress', 'Bug'),
            ('Automatic inventory into the CMDB', 'To do', 'User story')]):
        appel('POST', f'/api/projects/{k["id"]}/workitems', m, {'type': type_, 'title': titre, 'description': f'{titre}.',
            'points': None, 'rank': rang, 'acceptanceCriteria': '', 'sprintId': None, 'status': statut,
            'assigneeId': 'demo.manager' if statut != 'To do' else None,
            'assigneeDisplayName': 'Marc Manager' if statut != 'To do' else None})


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
        return {'title': titre, 'description': desc, 'impact': 'Medium', 'urgency': 'Medium', 'isMajor': False,
                'category': t.get('category', ''), 'serviceId': services.get(t.get('service')),
                **({'ownerType': 'Group', 'ownerId': t['group'], 'ownerDisplayName': t['group']} if groupe and t else {})}
    for r in jeu['resolved']:
        creer(m, '/api/incidents', {**corps(r['title'], r['description'], r['theme']), 'resolution': r['resolution'],
                                    'resolutionCode': 'Fix applied'}, 'Resolved')
    if not activer_tri(a):
        print('Assisted triage not enabled: container “features” unreachable (profile “fonctionnalites”).')
        return
    attendre_index(a, len(jeu['resolved']))
    # Après l'activation seulement : un événement n'est inscrit au fil que si une fonctionnalité le lit (OPT-12).
    # La panne porte son service ; les incidents isolés n'en ont pas, pour ne rien relier par les règles.
    for o in jeu['open']:
        c = corps(o['title'], o['description'], o['theme'] if o['outage'] else None, groupe=False)
        if o['outage'] is None:
            c['category'] = ''
        creer(m, '/api/incidents', c)
    print('Assisted triage enabled: neighbours loaded, probable outage forming.')


if __name__ == '__main__':
    main()

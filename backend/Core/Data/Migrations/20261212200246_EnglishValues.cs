using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SAloha.Api.Core.Data.Migrations
{
    /// <summary>
    /// English edition: the values the code stores (statuses, types, codes, levels, audit actions…) move from French
    /// to English. Each listed column is converted by exact match against the table below; free text (titles,
    /// categories, locations, descriptions) is never touched. The audit log keeps its history, translated only
    /// where the changed field is one of these values. The NIS 2 framework keeps its texts until its own batch.
    /// One way only: several French values share one English value (Moyen, Moyenne → Medium), so Down() restores
    /// the schema but not the French values; going back means restoring a backup.
    /// </summary>
    public partial class EnglishValues : Migration
    {
        private static readonly (string Fr, string En)[] Values =
        [
        ("Nouveau", "New"),
        ("En cours", "In progress"),
        ("En attente", "On hold"),
        ("Résolu", "Resolved"),
        ("Clos", "Closed"),
        ("Close", "Closed"),
        ("Soumise", "Submitted"),
        ("Approuvée", "Approved"),
        ("Rejetée", "Rejected"),
        ("Rejeté", "Rejected"),
        ("Annulée", "Cancelled"),
        ("Satisfaite", "Fulfilled"),
        ("En analyse", "Under analysis"),
        ("Erreur connue", "Known error"),
        ("Demandé", "Requested"),
        ("Évalué", "Assessed"),
        ("Autorisé", "Authorised"),
        ("Planifié", "Scheduled"),
        ("Mis en œuvre", "Implemented"),
        ("Brouillon", "Draft"),
        ("Publié", "Published"),
        ("Archivé", "Archived"),
        ("À faire", "To do"),
        ("Terminée", "Done"),
        ("Terminé", "Done"),
        ("Cadrage", "Scoping"),
        ("Suspendu", "Suspended"),
        ("Clôturé", "Closed"),
        ("Abandonné", "Abandoned"),
        ("Abandonnée", "Abandoned"),
        ("À produire", "To produce"),
        ("Livré", "Delivered"),
        ("Validé", "Validated"),
        ("Validée", "Validated"),
        ("À venir", "Upcoming"),
        ("En revue", "In review"),
        ("En vigueur", "Active"),
        ("Expiré", "Expired"),
        ("Expirée", "Expired"),
        ("Réalisée", "Completed"),
        ("Proposée", "Proposed"),
        ("Acceptée", "Accepted"),
        ("Écartée", "Dismissed"),
        ("Corrigée", "Corrected"),
        ("Ouverte", "Open"),
        ("Ouvert", "Open"),
        ("Actif", "Active"),
        ("Épuisé", "Exhausted"),
        ("Révoqué", "Revoked"),
        ("En file", "Queued"),
        ("En échec", "Failed"),
        ("Demandée", "Requested"),
        ("Réussie", "Succeeded"),
        ("Réussi", "Successful"),
        ("Échoué", "Failed"),
        ("Jamais lancée", "Never run"),
        ("Ignoré", "Ignored"),
        ("Rapproché", "Reconciled"),
        ("À rapprocher", "To reconcile"),
        ("Retiré", "Retired"),
        ("Retirée", "Retired"),
        ("Supporté", "Supported"),
        ("Non renseigné", "Not specified"),
        ("Dégradé", "Degraded"),
        ("Hors service", "Out of service"),
        ("En service", "In service"),
        ("Indisponible", "Unavailable"),
        ("Coupée", "Off"),
        ("Activée", "On"),
        ("À qualifier", "To qualify"),
        ("Non requise", "Not required"),
        ("À déclarer", "To declare"),
        ("Dans la cible", "On target"),
        ("À surveiller", "To watch"),
        ("Hors tolérance", "Out of tolerance"),
        ("Sans objet", "Not applicable"),
        ("Sans SLA", "No SLA"),
        ("SLA dépassé", "SLA breached"),
        ("SLA en risque", "SLA at risk"),
        ("Dans le SLA", "Within SLA"),
        ("Fin de support dépassée", "End of support passed"),
        ("Expire bientôt", "Expiring soon"),
        ("Aucun", "None"),
        ("Aucune", "None"),
        ("Immédiat", "Immediate"),
        ("Résumé quotidien", "Daily digest"),
        ("Dans le SI", "On-premises"),
        ("Hébergé hors du SI", "Hosted outside"),
        ("Entité essentielle", "Essential entity"),
        ("Entité importante", "Important entity"),
        ("CI d'un autre périmètre", "CI in another perimeter"),
        ("Action d'un autre périmètre", "Action in another perimeter"),
        ("Article d'un autre périmètre", "Article in another perimeter"),
        ("Enregistrement d'un autre périmètre", "Record in another perimeter"),
        ("Transition forcée", "Forced transition"),
        ("Lien ajouté", "Link added"),
        ("Lien retiré", "Link removed"),
        ("Création", "Creation"),
        ("Modèle de langage", "Language model"),
        ("système", "system"),
        ("Saisie", "Manual"),
        ("Tri assisté des tickets", "Assisted ticket triage"),
        ("CMDB assistée", "Assisted CMDB"),
        ("Rédaction assistée", "Assisted drafting"),
        ("Modèle standard (pré-autorisé)", "Standard model (pre-authorised)"),
        ("non conforme", "non-conforming"),
        ("Faible", "Low"),
        ("Moyen", "Medium"),
        ("Moyenne", "Medium"),
        ("Élevé", "High"),
        ("Élevée", "High"),
        ("Vitale", "Vital"),
        ("Majeure", "Major"),
        ("Mineure", "Minor"),
        ("Modérée", "Moderate"),
        ("Importante", "Significant"),
        ("Critique", "Critical"),
        ("Correctif appliqué", "Fix applied"),
        ("Contournement", "Workaround"),
        ("Résolu sans action", "Resolved without action"),
        ("Non reproductible", "Not reproducible"),
        ("Doublon", "Duplicate"),
        ("Portail", "Portal"),
        ("Téléphone", "Phone"),
        ("Courriel", "Email"),
        ("Supervision", "Monitoring"),
        ("Sur place", "On site"),
        ("Attente utilisateur", "Awaiting user"),
        ("Attente fournisseur", "Awaiting supplier"),
        ("Attente changement", "Awaiting change"),
        ("Corrigé", "Fixed"),
        ("Erreur connue acceptée", "Known error accepted"),
        ("Non retenu", "Not pursued"),
        ("Réactif", "Reactive"),
        ("Proactif", "Proactive"),
        ("Procédure", "Procedure"),
        ("Étape", "Step"),
        ("Démarrage", "Starting up"),
        ("Initialisation", "Initiation"),
        ("Livraison 1", "Delivery 1"),
        ("Gouvernance", "Governance"),
        ("Défense", "Defence"),
        ("Résilience", "Resilience"),
        ("Confidentialité", "Confidentiality"),
        ("Intégrité", "Integrity"),
        ("Disponibilité", "Availability"),
        ("Éviter", "Avoid"),
        ("Réduire", "Reduce"),
        ("Transférer", "Transfer"),
        ("Partager", "Share"),
        ("Accepter", "Accept"),
        ("Retour client", "Customer feedback"),
        ("Problème", "Problem"),
        ("Serveur", "Server"),
        ("Base de données", "Database"),
        ("Réseau", "Network"),
        ("Stockage", "Storage"),
        ("Poste de travail", "Workstation"),
        ("Logiciel", "Software"),
        ("Autre", "Other"),
        ("Recette", "Acceptance"),
        ("Développement", "Development"),
        ("Étude", "Study"),
        ("Homologation", "Accreditation"),
        ("En production", "In production"),
        ("Dépréciée", "Deprecated"),
        ("Possède", "Owns"),
        ("Lit", "Reads"),
        ("Écrit", "Writes"),
        ("Données", "Data"),
        ("Partielle", "Partial"),
        ("Complète", "Full"),
        ("Héberge", "Hosts"),
        ("Se connecte à", "Connects to"),
        ("Dépend de", "Depends on"),
        ("Fait partie de", "Part of"),
        ("Suppression", "Deletion"),
        ("Basse", "Low"),
        ("Bon", "Good"),
        ("Cycle en V", "V-model"),
        ("Hybride", "Hybrid"),
        ("Spécifications", "Specifications"),
        ("Conception générale", "High-level design"),
        ("Conception détaillée", "Detailed design"),
        ("Tests unitaires", "Unit testing"),
        ("Tests d'intégration", "Integration testing"),
        ("Mise en production", "Go-live"),
        ("parametre", "setting"),
        ("Fonctionnalités", "Features"),
        ("valide", "valid"),
        ("délai", "timeout"),
        ("erreur", "error"),
        ("Demande de changement", "Request for change"),
        ("Hors spécification", "Off-specification"),
        ("Problème ou préoccupation", "Problem or concern"),
        ("Niveaux", "Levels"),
        ("Seuils", "Thresholds"),
        ("En conflit", "In conflict"),
        ("clair", "light"),
        ("sombre", "dark"),
        ("Fin de support proche", "End of support near"),
        ("Sous garantie", "Under warranty"),
        ("incident parent", "parent incident"),
        ("En conception", "In design"),
        ("En traitement", "In progress"),
        ("Tâche", "Task"),
        ("Bogue", "Bug"),
        ("Fusion", "Merge"),
        ("SLA suspendu", "SLA suspended"),
        ("SLA respecté", "SLA met"),
        ("SLA non respecté", "SLA missed"),
        ("Alerte précoce envoyée", "Early warning sent"),
        ("Notification envoyée", "Notification sent"),
        ("Rapport final envoyé", "Final report sent"),
        ("RGPD", "GDPR"),
        ("Périmètre par défaut : toute l'organisation.", "Default perimeter: the whole organisation.")
        ];

        private static readonly (string Table, string Column)[] Columns =
        [
        ("Actions", "Status"), ("Agreements", "Status"), ("Assessments", "EntityCategory"),
        ("Assessments", "Status"), ("AssistedCmdbAnalyses", "Status"), ("AssistedDraftingRequests", "Status"),
        ("AuditEntries", "Action"), ("AuditEntries", "Origin"), ("AuditEntries", "EntityType"),
        ("AuditEntries", "Reference"), ("Changes", "ChangeType"), ("Changes", "Outcome"),
        ("Changes", "Risk"), ("Changes", "Status"), ("CiRelationships", "Type"),
        ("ConfigurationItems", "AppLifecycle"), ("ConfigurationItems", "CiType"), ("ConfigurationItems", "Criticality"),
        ("ConfigurationItems", "Environment"), ("ConfigurationItems", "RebuildAutomation"), ("ConfigurationItems", "RebuildConfidence"),
        ("ConfigurationItems", "Status"), ("Deliverables", "Status"), ("DiscoveredAssets", "DetectedType"),
        ("DiscoveredAssets", "Status"), ("DiscoveryJobs", "LastStatus"), ("Improvements", "Priority"),
        ("Improvements", "Source"), ("Improvements", "Status"), ("Incidents", "Channel"),
        ("Incidents", "Impact"), ("Incidents", "OnHoldReason"), ("Incidents", "ResolutionCode"),
        ("Incidents", "Status"), ("Incidents", "Urgency"), ("KnowledgeArticles", "ArticleType"),
        ("KnowledgeArticles", "Status"), ("KnowledgeArticleVersions", "ArticleType"), ("LanguageModelCalls", "Location"),
        ("LanguageModelCalls", "Outcome"), ("LanguageModelSettings", "Location"), ("MailPreferences", "Mode"),
        ("MailSettings", "Security"), ("NamingConventions", "CiType"), ("OrganisationLogos", "Theme"),
        ("Problems", "ClosureCode"), ("Problems", "Impact"), ("Problems", "Source"),
        ("Problems", "Status"), ("Problems", "Urgency"), ("ProjectIssues", "Severity"),
        ("ProjectIssues", "Status"), ("ProjectIssues", "Type"), ("ProjectPhases", "Kind"),
        ("ProjectPhases", "Name"), ("ProjectPhases", "Status"), ("ProjectRisks", "Response"),
        ("ProjectRisks", "Status"), ("Projects", "Method"), ("Projects", "Status"),
        ("Proposals", "Status"), ("RegulatoryNotifications", "BreachNature"), ("RegulatoryNotifications", "Regime"),
        ("RegulatoryNotifications", "Severity"), ("RegulatoryNotifications", "Status"), ("RelationProposals", "Status"),
        ("RelationProposals", "Type"), ("RequestTasks", "Status"), ("RestorationTests", "Result"),
        ("SearchPassages", "Status"), ("SecurityObjectives", "Pillar"), ("ServiceRequests", "Status"),
        ("Services", "Criticality"), ("Services", "Status"), ("Sprints", "Status"),
        ("StandardChangeModels", "Risk"), ("WorkItems", "Status"), ("WorkItems", "Type")
        ];

        /// <summary>Audit fields (property names in camelCase) whose old and new values are stored values.</summary>
        private static readonly string[] AuditFields = ["status", "impact", "urgency", "risk", "changeType", "outcome", "resolutionCode", "closureCode", "channel", "onHoldReason", "source", "articleType", "ciType", "environment", "appLifecycle", "criticality", "type", "kind", "severity", "response", "rebuildAutomation", "rebuildConfidence", "result", "method", "regime", "breachNature", "entityCategory", "basis", "mode", "security", "location", "theme", "priority", "detectedType", "lastStatus"];

        private static string Quote(string s) => "'" + s.Replace("'", "''") + "'";

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_AssistedDraftingRequests_Task_TargetType_TargetId",
                table: "AssistedDraftingRequests");

            migrationBuilder.DropIndex(
                name: "IX_AssistedCmdbAnalyses_PerimeterId",
                table: "AssistedCmdbAnalyses");

            migrationBuilder.Sql("CREATE TEMP TABLE english_values (fr text PRIMARY KEY, en text NOT NULL) ON COMMIT DROP;");
            migrationBuilder.Sql("INSERT INTO english_values (fr, en) VALUES "
                + string.Join(", ", Values.Select(v => $"({Quote(v.Fr)}, {Quote(v.En)})")) + ";");
            foreach (var (table, column) in Columns)
                migrationBuilder.Sql($"""UPDATE "{table}" t SET "{column}" = m.en FROM english_values m WHERE t."{column}" = m.fr;""");
            var fields = string.Join(", ", AuditFields.Select(Quote));
            foreach (var column in new[] { "OldValue", "NewValue" })
                migrationBuilder.Sql($"""
                    UPDATE "AuditEntries" t SET "{column}" = m.en FROM english_values m
                    WHERE t."Field" IN ({fields}) AND t."{column}" = m.fr;
                    """);
            // A creation keeps the initial status in its new value, with no field.
            migrationBuilder.Sql("""
                UPDATE "AuditEntries" t SET "NewValue" = m.en FROM english_values m
                WHERE t."Action" = 'Creation' AND t."Field" IS NULL AND t."NewValue" = m.fr;
                """);

            // Values outside the shared table: the change type, the basis of a probable outage, the last PRINCE2
            // stage, and the audit fields of the organisation's logos and of a parent incident.
            migrationBuilder.Sql("""UPDATE "Changes" SET "ChangeType" = 'Emergency' WHERE "ChangeType" = 'Urgent';""");
            migrationBuilder.Sql("""UPDATE "AuditEntries" SET "OldValue" = 'Emergency' WHERE "Field" = 'changeType' AND "OldValue" = 'Urgent';""");
            migrationBuilder.Sql("""UPDATE "AuditEntries" SET "NewValue" = 'Emergency' WHERE "Field" = 'changeType' AND "NewValue" = 'Urgent';""");
            migrationBuilder.Sql("""UPDATE "ProbableOutages" SET "Basis" = 'meaning' WHERE "Basis" = 'sens';""");
            migrationBuilder.Sql("""UPDATE "ProjectPhases" SET "Name" = 'Closing' WHERE "Name" = 'Clôture' AND "Kind" = 'Step';""");
            migrationBuilder.Sql("""
                UPDATE "AuditEntries" SET "Field" = CASE "Field" WHEN 'logoClair' THEN 'logoLight' WHEN 'logoSombre' THEN 'logoDark'
                    ELSE 'parent incident' END
                WHERE "Field" IN ('logoClair', 'logoSombre', 'incident parent');
                """);
            // Column defaults left by earlier migrations for rows that existed then.
            migrationBuilder.Sql("""ALTER TABLE "Problems" ALTER COLUMN "Source" SET DEFAULT 'Proactive';""");
            migrationBuilder.Sql("""ALTER TABLE "Improvements" ALTER COLUMN "Source" SET DEFAULT 'Suggestion';""");
            migrationBuilder.Sql("""ALTER TABLE "AuditEntries" ALTER COLUMN "Origin" SET DEFAULT 'Manual';""");

            migrationBuilder.UpdateData(
                table: "Perimeters",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "CreatedBy", "Description" },
                values: new object[] { "system", "Default perimeter: the whole organisation." });

            migrationBuilder.CreateIndex(
                name: "IX_AssistedDraftingRequests_Task_TargetType_TargetId",
                table: "AssistedDraftingRequests",
                columns: new[] { "Task", "TargetType", "TargetId" },
                unique: true,
                filter: "\"Status\" IN ('Requested', 'In progress')");

            migrationBuilder.CreateIndex(
                name: "IX_AssistedCmdbAnalyses_PerimeterId",
                table: "AssistedCmdbAnalyses",
                column: "PerimeterId",
                unique: true,
                filter: "\"Status\" IN ('Queued', 'In progress')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_AssistedDraftingRequests_Task_TargetType_TargetId",
                table: "AssistedDraftingRequests");

            migrationBuilder.DropIndex(
                name: "IX_AssistedCmdbAnalyses_PerimeterId",
                table: "AssistedCmdbAnalyses");

            migrationBuilder.UpdateData(
                table: "Perimeters",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "CreatedBy", "Description" },
                values: new object[] { "système", "Périmètre par défaut : toute l'organisation." });

            migrationBuilder.CreateIndex(
                name: "IX_AssistedDraftingRequests_Task_TargetType_TargetId",
                table: "AssistedDraftingRequests",
                columns: new[] { "Task", "TargetType", "TargetId" },
                unique: true,
                filter: "\"Status\" IN ('Demandée', 'En cours')");

            migrationBuilder.CreateIndex(
                name: "IX_AssistedCmdbAnalyses_PerimeterId",
                table: "AssistedCmdbAnalyses",
                column: "PerimeterId",
                unique: true,
                filter: "\"Status\" IN ('En file', 'En cours')");
        }
    }
}

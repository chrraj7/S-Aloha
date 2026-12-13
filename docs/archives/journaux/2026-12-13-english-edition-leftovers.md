# 2026-12-13 — English edition: last French words in the code

- **What**: strings that batches 2 and 3 had left in French, because a detector of French words misses short words, words shared
  with English and strings built in several pieces. API: the NIS 2 step “Rapport final” (now “Final report”, with the
  `EnglishNotificationSteps` migration for the versions already frozen), “CAB : …”, “Reprise : …”, “Joignable”,
  “Propose : … aucune fonctionnalité”, “sans extension”, “réponse illisible”, and French spacing before colons and
  semicolons. Interface: the “already exists” test of the link button, the severity rubric key, the short labels of the
  resilience page, the common status badges, the record actions' verbs, the “Reading” tab and the OUI import button.
- **Why**: found while translating the practice pages (batch 6g), which cite these texts in English; three of them
  changed behaviour (the link button showed an error, the resilience labels were long, two badges lost their colour).
- **Tests**: API 573/573, interface 30/30 in the touched files; each new assertion fails on `pub/en` before the fix.

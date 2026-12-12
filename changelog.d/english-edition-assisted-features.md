### Modifié

- **English edition**: the assisted features work in English: instructions to the language model, response schemas, assisted triage and assisted CMDB reasons, drafts (knowledge articles and major incident reviews, whose four headings are “Symptoms and impact”, “Timeline”, “Recovery” and “Leads for the analysis”) and the messages of the `features` container. The pseudonymisation tokens become `HOST_n`, `SERIAL_n`, `ACCOUNT_n` and `EMAIL_n`; the drafting and CMDB prompt versions move to 2. The language model test is traced under the task name `test` (`EnglishEssayTask` migration).

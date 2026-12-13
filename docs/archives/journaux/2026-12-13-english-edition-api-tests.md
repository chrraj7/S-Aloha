# 2026-12-13 — English edition: the .NET tests in English (batch 7c)

<sub>[← Archives](../readme.md)</sub>

- **What**: in `tests/` (API, `features` and `mcp` containers, inventory agent), 605 test method names renamed into
  English snake case, rule identifier first (`INC_16_resolving_the_parent_resolves_its_children_with_the_same_resolution`),
  and about 1,460 comment blocks translated, with the comments of the `features` and agent test projects. The action
  plan and the business rules quoted four test names (PRB-02, PRB-11 to PRB-14, PRB-17, PRB-18, SOC-20): they follow.
- **Unchanged**: test data — perimeter, service and account names stay as they are (Siège, Usine, Messagerie,
  lova.rabe) — and every assertion; the archives keep the old names, as written at the time.
- **Left to batch 7f** (`outillage`): `ApiFixture.cs` and `SAloha.Api.Tests.csproj`, which Garde-fous protects.
- **How**: method names extracted from their declaration, renamed only where the name appears once in its file, with
  a check that no new name repeats in a file; comments with the batch 7b tools. A comment that quoted the JSON escape
  `é` was restored by hand after the bundle had decoded it.
- **Verified**: the three test projects build; `dotnet format whitespace` finds nothing; the `features` tests (99)
  and the agent tests (18) pass; the 572 API tests are all discovered (the CI runs them, with their database).

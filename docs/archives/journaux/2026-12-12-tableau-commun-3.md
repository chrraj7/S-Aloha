# 2026-12-12 — Common table, third batch

<sub>[← Archives](../readme.md)</sub>

- **What**: six more tables go through `DataTable`: the CMDB map as a table, the request
  catalogue, the tasks of a request, the agreements of a service, the restore tests of a CI,
  the assignments of a perimeter (whose removal button receives a name read by screen
  readers).
- **Why**: continuation of the migration requested by the maintainer (design audit of
  2026-12-11, finding A22). Above 640 px, nothing changes; on a phone, these tables take the
  card per row.
- **Verified**: interface test suite, including the map as a table (headers and position of
  the cells). On the laboratory, no page error on the records and pages concerned at
  1,440 and 390 px; the records opened there carried no data for these tables, which were
  therefore not seen filled in.
- **Remaining**: the tables with their own structure — network discovery, staging area,
  comparisons, questionnaire, console, categories, NIS 2 settings, lists without headers.

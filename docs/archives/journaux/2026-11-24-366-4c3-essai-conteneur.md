# 2026-11-24 — Trial of the model and handing over of traces, container side (F14 step 4c-3, OPT-26, OPT-27)

<sub>[← Archives](../readme.md)</sub>

- **What**: the `features` container's part in the trial and the trace.
  - **Trial** (OPT-26): `POST /language-model/test` receives the saved settings, even
    disabled, without a feature enabled, and goes through the path of a task:
    pseudonymisation, call, schema. The model must answer “ready” and copy back the token of a
    host name; restored, this token gives back the original name, which never left. The route returns
    the trace of the call, which the API will keep (4c-2).
  - **Trace** (OPT-27): after each call of a feature, the connector hands its trace to
    the API (`POST /internal/language-model/calls`, 4c-1), without the prompt or the response; a trace
    not handed over is logged, the task continues. The trial hands over nothing: the API keeps its trace.
- **Why**: 4c, the trial, the trace and the page, exceeds ten files; it is split into
  four PRs: 4c-1 traces table (migration), 4c-2 trial and counters API side, 4c-3 this
  container, 4c-4 the page.
- **Proof**: 2 container tests (`OPT_27_…`: trace handed over without the prompt or the response, and
  not for the trial; `OPT_26_…`: token required, valid trial without leaking the host name, token not
  copied back refused). They fail on `main`.
- **Files**: `features/SAloha.Features/LanguageModel/LanguageModelEssay.cs`,
  `LanguageModelClient.cs`, `Host/ApiClient.cs`, `Host/ContainerHost.cs`
- **Documentation**: optional features (OPT-26, OPT-27 in progress; § 6, § 7),
  architecture
- **Commit**: #366

<div align="center">

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="assets/hero-dark.svg">
  <source media="(prefers-color-scheme: light)" srcset="assets/hero-light.svg">
  <img src="assets/hero-light.svg" alt="dotnet-ai-adapter-kit — C# / .NET 8 enterprise AI adapter and grounded local fallback" width="1000">
</picture>

<br/>

[![CI](https://github.com/lois4801/dotnet-ai-adapter-kit/actions/workflows/ci.yml/badge.svg?style=flat-square)](https://github.com/lois4801/dotnet-ai-adapter-kit/actions/workflows/ci.yml)
![.NET](https://img.shields.io/badge/.NET-8.0%20LTS-1D4ED8?style=flat-square)
![Tests](https://img.shields.io/badge/xUnit-13%20passing-0284C7?style=flat-square)
![License](https://img.shields.io/badge/license-MIT-334155?style=flat-square)
[![Live App](https://img.shields.io/badge/Live%20App-DealerOS-1D4ED8?style=flat-square)](https://jay-lois-dealeros-production.up.railway.app/overview)

<p>Clean C# / .NET 8 enterprise modernization blueprint for <strong>vendor-agnostic Artificial Intelligence (AI) routing, automatic retry and circuit-breaker failover, grounded local fallback, legacy Dealership Management System (DMS) Data Transfer Object (DTO) adaptation, and Priority 1 (P1) escalation</strong>.</p>

</div>

<img src="assets/divider.svg" alt="" width="100%">

> [!TIP]
> **Recruiter quick check:** review the 4 scoped merged [Pull Requests](https://github.com/lois4801/dotnet-ai-adapter-kit/pulls?q=is%3Apr+is%3Amerged), confirm Continuous Integration (CI) is green on .NET 8.0, then open [DealerOS](https://jay-lois-dealeros-production.up.railway.app/overview) to see this modernization pattern in production.

## What Is This Repository For? (Plain-English Overview)

Enterprise organizations running legacy C# and .NET backends cannot afford downtime when an external cloud model endpoint slows down or returns errors—nor can they send raw, unmasked Vehicle Identification Numbers (VINs) or cryptic legacy status codes straight into a language model.

**`dotnet-ai-adapter-kit`** demonstrates how to modernize a legacy enterprise backend cleanly:
1. **Vendor-Agnostic `IAiProvider` Contract**: Decouples business logic from any specific model vendor so providers can be swapped or tested deterministically.
2. **Retry & Circuit-Breaker Resilience**: Retries transient failures with exponential backoff, opens the circuit after repeated failures, and automatically fails over to `GroundedLocalFallbackProvider` with verified playbook citations.
3. **Legacy DMS DTO Adapter**: Translates fixed-code legacy payloads (`SAFETY_RECALL`, `TOW_IN`, `VIP_WAIT`) into canonical tickets, masks full VINs (`***004352`), and triggers the `IP1EscalationHook` for safety-critical cases.
4. **Immutable Audit Trail**: Emits Newline-Delimited JSON (NDJSON) records capturing every routed call, failover decision, and P1 escalation ID.

## Animated Workflow Process

<div align="center">
  <img src="assets/workflow-process.gif" alt="Resilient .NET 8 Enterprise AI Adapter Workflow Process" width="850">
</div>

**Plain-English Explanation:** When a legacy Dealership Management System (DMS) submits a fixed-code ticket (Step 01), `LegacyDmsAdapter` masks the Vehicle Identification Number (VIN) and maps urgency codes into P1–P4 priorities (Step 02). `ResilientAiRouter` calls the primary `IAiProvider` with bounded retries and a circuit breaker (Step 03). If the cloud provider fails, `GroundedLocalFallbackProvider` answers immediately from verified local playbooks with citation IDs (Step 04), while `IP1EscalationHook` and `AdapterAuditLogger` alert the Service Director and record an immutable NDJSON audit entry for **DealerOS** and **SLAGuard** (Step 05).

## Architecture & Data Flow

<div align="center">
  <img src="assets/architecture-data-flow.gif" alt=".NET 8 Modernization Architecture and Data Flow" width="850">
</div>

**Plain-English Explanation:** This diagram shows the four clean layers of the modernization stack: raw legacy DMS/Enterprise Resource Planning (ERP) payloads enter at the top, pass through the decoupled .NET 8 `IAiProvider` and circuit-breaker core, emit structured P1 alerts and NDJSON telemetry in the third layer, and feed cleanly into **DealerOS**, **Wayline**, and **SLAGuard** without exposing private business logic.

> [!IMPORTANT]
> This public repository is a 100% standalone, zero-private-IP engineering blueprint. All production credentials, proprietary dealership workflows, and private Lodeeka source code remain strictly off GitHub.

## Quick Start

```bash
dotnet restore DotnetAiAdapterKit.sln
dotnet test DotnetAiAdapterKit.sln --configuration Release --verbosity normal
dotnet run --project src/DotnetAiAdapterKit.Cli/DotnetAiAdapterKit.Cli.csproj -- --simulate-outage
```

<details>
<summary><strong>Click to expand sample CLI outage-failover JSON output</strong></summary>

```json
{
  "mode": "outage-failover-demo",
  "ticket": {
    "ticketId": "TKT-DMS-4091",
    "tenantId": "DLR-ATLANTIC",
    "redactedVin": "***091234",
    "priority": 1,
    "requiresP1Escalation": true
  },
  "aiResponse": {
    "providerId": "grounded-local-fallback",
    "usedFallback": true,
    "groundedCitationIds": ["KB-SAFETY-001"]
  }
}
```

</details>

## Design Decisions, Tradeoffs & Known Limitations

- **Zero External Runtime Dependencies**: Built strictly on the .NET 8 Base Class Library (BCL) with `TreatWarningsAsErrors` enabled, avoiding heavy third-party resilience wrappers while remaining easy to audit.
- **Deterministic Grounded Fallback Over Hallucination**: During upstream outages, the fallback provider returns curated playbook entries with explicit citation IDs rather than ungrounded free-form text.
- **Injectable Clock for Deterministic Testing**: `ResilientAiRouter` accepts a `Func<DateTimeOffset>` clock so `Closed → Open → HalfOpen` circuit-breaker transitions are verified in milliseconds without flaky `Thread.Sleep` tests.
- **Known Scope Boundary**: Uses an in-memory `InMemoryP1EscalationHook` and local playbook list; production deployments bind `IP1EscalationHook` to message queues or incident management APIs.

## Scoped Pull Request History

| PR | Branch | Scope |
|---|---|---|
| [#1](https://github.com/lois4801/dotnet-ai-adapter-kit/pull/1) | `feat/core-schemas` | `IAiProvider` contract, immutable AI models, and legacy DMS DTO schemas + xUnit tests |
| [#2](https://github.com/lois4801/dotnet-ai-adapter-kit/pull/2) | `feat/core-engine` | `ResilientAiRouter` (retry/circuit breaker), `GroundedLocalFallbackProvider`, `LegacyDmsAdapter`, and `IP1EscalationHook` |
| [#3](https://github.com/lois4801/dotnet-ai-adapter-kit/pull/3) | `feat/cli-and-audit` | `AdapterAuditLogger` (NDJSON), outage-simulation CLI, and end-to-end integration tests |
| [#4](https://github.com/lois4801/dotnet-ai-adapter-kit/pull/4) | `docs/animated-readme-and-architecture` | Dark/Light animated SVG hero banners, 2 studio-grade animated GIFs, and executive `README.md` |

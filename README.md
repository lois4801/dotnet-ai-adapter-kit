<div align="center">

<img src="assets/hero-banner.svg" alt="dotnet-ai-adapter-kit — Imperial Aubergine & Silver Violet" width="1000">

<br/>

[![CI](https://github.com/lois4801/dotnet-ai-adapter-kit/actions/workflows/ci.yml/badge.svg?style=flat-square)](https://github.com/lois4801/dotnet-ai-adapter-kit/actions/workflows/ci.yml)
![.NET](https://img.shields.io/badge/.NET-8.0-140E24?style=flat-square&labelColor=A78BFA)
![Dependencies](https://img.shields.io/badge/dependencies-.NET%208%20BCL-1E293B?style=flat-square)
![Tests](https://img.shields.io/badge/tests-11%20xUnit%20tests-10B981?style=flat-square)
![License](https://img.shields.io/badge/license-MIT-334155?style=flat-square)

<p><strong>.NET AI Adapter & Resilient Router Kit</strong> — Typed C#/.NET 8 AI provider contracts, legacy DMS adapter integration, resilient fallback routing, P1 escalation hooks, and structured audit logging.</p>

</div>

---

## 1. Architecture & Workflow Visuals

### Visual 1: Architecture Data Flow

<div align="center">
  <img src="assets/architecture-data-flow.gif" alt="dotnet-ai-adapter-kit — Architecture Data Flow" width="940">
</div>

**What this visual shows and why it matters:** Shows legacy enterprise records entering the .NET Legacy DMS Adapter, routing through the Resilient AI Router with Grounded Local Fallback, and emitting P1 escalation and audit events.

### Visual 2: Workflow Process

<div align="center">
  <img src="assets/workflow-process.gif" alt="dotnet-ai-adapter-kit — Workflow Process" width="940">
</div>

**What this visual shows and why it matters:** Demonstrates primary provider failure detection, automatic fallback switching, and zero-downtime response delivery in .NET 8.

---

## 2. Why This Matters

Enterprise organizations running core workloads on .NET and legacy management systems need a clean, testable boundary to integrate modern AI providers without rewriting legacy backends. This .NET 8 solution delivers strongly typed provider interfaces, deterministic local fallback routing, P1 escalation hooks, and JSON audit trails.

---

## 3. Module & Capability Matrix

| Module | Core Primitives | Guarantees & Failure Modes Handled |
| --- | --- | --- |
| `Contracts/IAiProvider.cs` | IAiProvider, AiRequest, AiResponse | Provider-agnostic async contracts decoupled from vendor SDKs |
| `Resilience/ResilientAiRouter.cs` | ResilientAiRouter | Deterministic primary-to-fallback routing with timeout and failure isolation |
| `Adapters/LegacyDmsAdapter.cs` | LegacyDmsAdapter | Translates legacy enterprise records into clean AI-ready payloads |
| `Escalation/ & Audit/` | P1EscalationHook, AdapterAuditLogger | Automated P1 escalation routing and structured compliance audit logging |
| `DotnetAiAdapterKit.Cli` | Program.cs | Runnable .NET 8 CLI demonstrating end-to-end routing and fallback verification |

---

## 4. Quickstart & Runnable Walkthrough

```bash
dotnet restore DotnetAiAdapterKit.sln
dotnet build DotnetAiAdapterKit.sln --configuration Release
dotnet test DotnetAiAdapterKit.sln --verbosity normal
dotnet run --project src/DotnetAiAdapterKit.Cli
```

---

## 5. Verification & Quality Summary

| Check | Status | Details |
| --- | --- | --- |
| Automated Test Suite | Passing (`11` tests) | Covers core paths, boundary conditions, failure/recovery, adversarial inputs, and CLI smoke tests |
| Visual Identity | Bespoke Luxury Theme | `Imperial Aubergine & Silver Violet` animated SVG hero (`assets/hero-banner.svg`) + animated workflow visual(s) |
| Runtime Footprint | `.NET 8 BCL` | Deterministic, local-first execution with reproducible seeds |
| Security & IP Hygiene | Verified (`0` leaks) | Zero secrets, zero private URLs, zero external credentials — see [`SECURITY.md`](SECURITY.md) |

---

## 6. Security & Scope Boundary

This repository is strictly a **standalone, synthetic open-source reference kit** designed for reproducible engineering verification, architecture evaluation, and CI testing. It contains **no production credentials, no private endpoints, and no proprietary application internals**. See [`SECURITY.md`](SECURITY.md) for responsible disclosure guidelines and [`LICENSE`](LICENSE) for MIT licensing terms.

# CLI command `version` — report the CLI version and the CLI contract number

## 1. Summary

`shade-kit version [--json]` reports the version of the installed CLI and the number of the CLI contract it
implements. The CLI contract is the set of commands, options, JSON envelopes, codes, and exit codes that the skills
rely on. The skills already call `version` (concept §3.1, §8), so this spec makes the command exist. The command needs
no repository and changes nothing.

## 2. Goals / Non-Goals

**Goals**

- A skill or a human can read the CLI version and the contract number with one call, as text or as one JSON envelope
  (P2).
- The CLI starts and reports a version even when its assembly has no informational version.
- One shared rule removes the SemVer build metadata, for `version` and for `initializedWith` in `config.json`.

**Non-Goals**

- No contract handshake by the skills and no `--expect-contract` option (see §8). The skill side stays **Proposed** in
  concept §8.
- No `install` or `update`.
- No changes to the skills in `skills/` (the CLI calls tables stay as they are, spec cli-phase-commands FR-72).
  README.md and the concept are updated to describe `version` (decision D-7 of the implementation run).
- No git side effects (P7).

## 3. Context

- **Concept** (`docs/shade-kit-initial-concept.md`): §3.1 lists `version` as "Version of the CLI and of the CLI
  contract the skills check" (Proposed). §8 says skills check once at their start that the CLI supports their contract
  through `shade-kit version --json` (Proposed). With this spec, the concept marks `version` in §3.1 as **Decided**
  and notes in §8 that `version` reports the contract number; the skill-side check in §8 stays **Proposed**.
- **Code base (FACT, verified 2026-12-04):**
  - `ShadeKitApp.CliInformationalVersion` read the `AssemblyInformationalVersionAttribute` of the CLI assembly and
    threw `InvalidOperationException` when it was missing. `CliInfo` carries the value into the commands.
  - `ShadeKitConfig.CreateDefault` stripped the build metadata with a private helper for `initializedWith`
    (spec cli-init-command).

## 4. Functional Requirements

- **FR-1** `shade-kit version` takes only the option `--json`. An unknown option or a positional argument is a usage
  error: exit code `2`, reported by the usage-error boundary like for every other command
  (`[Options(AllArgsMustMatch = true)]`).
- **FR-2** The reported version is the informational version of the CLI assembly up to the first `+`, that is SemVer
  without build metadata (`1.2.0-beta.1`, not `1.2.0-beta.1+abc123`). A version without `+` is reported unchanged.
- **FR-3** The reported contract number is `CliContract.Current`, which is `1`.
- **FR-4** With `--json`, the command writes exactly one envelope to stdout: `ok` is `true`, `data` holds `version`
  and `contract` in this order, `warnings` is empty, and `error` is `null`. The exit code is `0`.
- **FR-5** Without `--json`, the command prints exactly two lines, `shade-kit <version>` and `CLI contract <contract>`,
  and ends with exit code `0`.
- **FR-6** The command has no domain error. It works in any directory, inside or outside a git repository, does not
  run git, and reads or writes no file.
- **FR-7** `ShadeKitApp.CliVersion` never throws. When the CLI assembly has no
  `AssemblyInformationalVersionAttribute`, or the part of its value before the first `+` is empty or consists only of
  white-space characters (for example `+abc`), it returns the constant version `0.0.1`. The fallback is applied after
  the build metadata is removed.
- **FR-8** The CLI version is normalized once, at the composition root: `ShadeKitApp.CliVersion` removes the build
  metadata with the Core helper `BuildMetadata.Strip` and applies the fallback of FR-7. `ICliInfo.Version` carries the
  result to the commands, so `version` and `ShadeKitConfig.CreateDefault` (`initializedWith`) receive the same
  SemVer and do not strip it again. The value of `initializedWith` does not change, except that an informational
  version without a part before the first `+` now gives `0.0.1` instead of an empty string.

## 5. Design / Data / API

### 5.1 Command

```
shade-kit version [--json]
```

Core: `CreativeCoders.ShadeKit.Core.Versions` with `CliContract`, `BuildMetadata`, `VersionData`, and
`VersionService.GetVersion(string cliVersion)`, which returns `Envelope<VersionData>` and reports the version
unchanged. CLI: `CreativeCoders.ShadeKit.Cli.Versions.VersionCommand` passes `ICliInfo.Version` to the service and
writes the envelope as JSON or through `VersionTextRenderer`.

### 5.2 JSON output (`--json`)

```json
{
  "ok": true,
  "data": {
    "version": "1.2.0",
    "contract": 1
  },
  "warnings": [],
  "error": null
}
```

### 5.3 Text output

```
shade-kit 1.2.0
CLI contract 1
```

### 5.4 Exit codes

| Situation | Exit code |
|---|---|
| Success, with or without `--json` | `0` |
| Unknown option or positional argument | `2` (`usage-error`; with `--json` as the only envelope on stdout, otherwise one line on stderr) |

`version` never ends with exit code `1`.

## 6. Acceptance Criteria

- **AC-1** (FR-1 to FR-5) `shade-kit version [--json]` reports the CLI version (SemVer without build metadata, the
  informational version up to the first `+`) and the CLI contract number `1`; the text output is the two lines
  `shade-kit <version>` and `CLI contract 1`; the exit code is `0`; an unknown option or a positional argument ends
  with exit code `2`.
- **AC-2** (FR-7) `ShadeKitApp.CliVersion` never throws; without an `AssemblyInformationalVersionAttribute`, or when
  the part before the first `+` is empty or whitespace, it returns `0.0.1`.
- **AC-3** (FR-8) The build metadata is removed once, in `ShadeKitApp.CliVersion` through the Core helper
  `BuildMetadata`; `VersionService` and `ShadeKitConfig.CreateDefault` take the normalized version unchanged;
  `initializedWith` behaves as before, except for the FR-7 fallback.

## 7. Open Points

- The skills' contract handshake (concept §8), including an option such as `--expect-contract <n>` that would let the
  CLI refuse a mismatch, is out of scope and stays **Proposed**. Until then, a caller reads `data.contract` and
  compares it itself.
- When `CliContract.Current` changes is not yet defined beyond "a change that breaks skills written for the old
  number"; this belongs to the release process of the CLI, which embeds the skills (spec `cli-skill-install`).

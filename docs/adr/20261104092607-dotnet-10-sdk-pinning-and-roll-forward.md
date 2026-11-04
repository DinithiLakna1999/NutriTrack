# .NET 10 SDK pinning and roll-forward policy

- Status: Accepted
- Date: 2026-11-04

## Context

Reproducible builds across developer machines and CI require a pinned SDK baseline. The projects target `net10.0`, so an older SDK cannot build them, while an exact patch pin on every machine would create unnecessary upgrade friction.

## Decision

`global.json` pins `10.0.100` as the minimum SDK, uses `rollForward: latestFeature`, and sets `allowPrerelease: false`. Developer machines and CI may use a later 10.0 feature-band SDK, but not a preview or an older major/minor. `Directory.Build.props` enables implicit usings, nullable reference types, warnings-as-errors, deterministic builds, and continuous-integration build settings when `CI` is set. The GitHub Actions workflow installs the SDK from `global.json`.

## Consequences

- The repository builds with SDK 10.0.100 and later 10.0 feature bands.
- SDK 9 and earlier, and prerelease .NET 11 SDKs, are rejected by `global.json`.
- A new SDK feature band can be adopted without editing `global.json`, while the 10.0 baseline remains enforced.
- Any warning fails the build locally and in CI.

---
name: wirenook-assets
description: Shared wirenook.net palette, materials, menu icons, sounds and prefab-building editor helpers for VRChat avatar packages
---

# wirenook-assets

Unity 2022.3 project at the repository root (the "main project", which is the
dev harness) with redistributable VPM packages as directories under
`Packages/`. The VRChat SDK arrives through the vendored bootstrapper on first
editor open and never enters git. Code is AGPL-3.0-or-later with the
VRChat/Unity linking exception in `LICENSE_ADDENDUM`.

## Repo Map

- `Assets/` — the development harness project's own content; nothing shipped lives here.
- `Packages/net.wirenook.assets/` — the shared assets and editor helpers; see README. `tools/` holds the palette, icon and sound generators and the Blender prop library.
- `Packages/com.vrchat.core.bootstrap/` — VRChat's resolver bootstrapper, vendored byte-for-byte. Don't touch.
- `Packages/vpm-manifest.json` — the main project's VPM dependencies (by default the VRChat Avatars SDK, lilToon, and Modular Avatar; NDMF and `com.vrchat.base` are locked as their dependencies). MA and NDMF don't compile without the SDK, because it ships the `System.Collections.Immutable` and Harmony they use. Edit it with a VPM client (ALCOM / `vrc-get`), not by hand.
- `Packages/.gitignore` — allowlist inversion keeping resolver-installed packages out of git. Load-bearing.
- `ProjectSettings/` — pinned Unity project configuration (`ProjectVersion.txt` names the editor build).
- `scripts/` — the checks and builds; CI runs these same scripts, nothing else.
- `.github/workflows/ci-cd.yml` — lint-and-test on push/PR, package publish on release.
- `.githooks/pre-commit` — the fast checks; opt in with `scripts/setup-git.sh`, which also sets the filter that keeps a setting the editor flips on its own out of `ProjectSettings.asset` diffs. It refuses a scene with NDMF's hidden activator in it; `Assets/DevTools/Editor/SceneSaveTidy.cs` keeps that object out of saved scenes.
- `Website/index.html` — placeholder package page; unthemed, unpublished, awaiting a future pass.
- `CREDITS.md` — intake ledger for everything third-party.

## Commands

```bash
scripts/check-meta.sh          # every visible file has a committed .meta
scripts/check-manifests.py     # package.json sanity across Packages/
scripts/format.sh --check      # dotnet-format over the CI-visible C#
scripts/test.sh                # headless NUnit run of Runtime/Core + Tests
scripts/build-packages.sh      # VPM .zip + .unitypackage per package -> dist/
```

## The SDK Boundary

- The VRChat SDK and Unity are proprietary; the repository must stay clonable,
  checkable, and testable without either installed.
- `Packages/*/Runtime/Core/` is engine-free C#. `scripts/test.sh` compiles it
  with plain dotnet against NUnit alone, so a `using UnityEngine` in Core is a
  CI failure, not a style nit. Engine and SDK glue lives outside Core and is
  exercised in the editor instead.
- Tests use classic NUnit asserts only: the same files must pass `dotnet test`
  and the editor's Test Runner, and the classic API is the overlap.
- Never weaken the `Packages/.gitignore` allowlist; it is what makes committing
  non-redistributable material structurally impossible.

## House Rules

- A colour the wearer chooses is the signature colour (`WirenookSignature`, README): paint in `#73f3ff` and its shades, mask the texels or declare `_WirenookSignature` in the shader, and the build drives it from `WN/Signature`. Never a second hue parameter, and never a renderer path: the stand-in spreads it.
- Whether a renderer is enabled is animated in one place: the stand-in `WirenookAvatarRenderers`, by the invisible switch of net.wirenook.adventure-tools. A renderer marked `WirenookApart` is left out of it (something set down in the world), and whoever marked it shows and hides it by other means; world-sync's anchors and placers mark what is built on them (`withChildren`), and the spectre's properties (`_WirenookSpectral`, `_WirenookSpectralLook`) stop at a marked renderer too. A feature that hides the wearer for a while does not hide anything itself: it writes a signal (`WN/Hidden`, `WN/Vanished`) and the invisible switch's layer does it. A scale curve on a humanoid bone hides nothing: the humanoid animator does not apply it. Never animate `m_Enabled` on a renderer by path; show and hide by scale. A material swap through that stand-in is marked for mobile only unless the avatar can afford to lose its merged mesh on PC.
- On a rig marked `WirenookFreeHead`, nothing may hang under the humanoid head bone or be weighted to it: features move it. Attach to the head by a Modular Avatar bone proxy with the Head bone reference, which the build redirects.
- Every asset gets a `CREDITS.md` line at intake — source, author, license, URL. CC0 first.
- Nothing proprietary and nothing licence-incompatible enters this repository; generate or draw it instead.
- Unity editor stays on 2022.3.22f1, the version VRChat supports. Runtime Unity packages in `Packages/manifest.json` (Timeline, TextMeshPro, AI Navigation, uGUI) stay at the versions the VRChat client ships. Only editor-only tooling (IDE integrations, Test Framework) tracks the latest.
- Version lives in `package.json`; a release publishes every package whose version matches the tag.
- `main` is the only long-lived branch. Commit to it; work that runs beside other work (a cloud session, a parallel task) goes on a short-lived branch of its own and comes back by pull request, and GitHub deletes the branch once it is merged.
- The linking exception in `LICENSE_ADDENDUM` is load-bearing legal text. Don't reword it casually.

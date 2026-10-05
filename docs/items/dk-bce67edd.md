---
id: dk-bce67edd
type: task
created: 2026-08-22
status: done
since: 2026-08-22
area:
priority: P0
rank: n
parent:
fixes: []
blocked_by: []
relates: []
---
# Unify the 11 `pack.ps1` copies

From docs/BACKLOG.md (P0)
- [x] **Unify the 11 `pack.ps1` copies.** **Done 2026-08-22.** `pack.ps1` is now generic (derives
      everything at runtime) and lives in `tools/pack.template.ps1`, distributed byte-identical to
      every mod by `tools/sync-mod-files.ps1` (`-Check` = CI drift guard). Verified end-to-end by packing
      ModNook. Fixed a latent standalone-clone bug in the ChestLabels-style copies as a bonus.

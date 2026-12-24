---
id: dk-1fc123ee
type: task
created: 2026-12-23
status: todo
since: 2026-12-23
area:
priority: P2
rank: zn
parent:
fixes: []
blocked_by: []
relates: [dk-4546815c]
---
# tools/ review follow-ups: share the run loop and sync list, fix stale docs

From the 2026-12-23 structure review (all P2): (1) test-mods.ps1 repeats mod-runner.ps1's loop; run it through Invoke-ModRun with a required-names parameter. (2) The shared-file list is declared in both status-mods.ps1 and sync-mod-files.ps1. (3) FEATURES.md says two synced files and omits test-mods.ps1; pack.template.ps1:16-17 says there is no test project (needs a re-sync to every mod); GOTCHAS.md:8-9 is stale; DECISIONS.md has no entry for the copied test checker. (4) pack-all.ps1:30-37 duplicates pack.ps1's zip naming. (5) docs/plans/*.md.{events.jsonl,job.json,stderr.log} are planner output to untrack and ignore.

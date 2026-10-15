---
name: nexus-publish
description: Publish or update a Moonlight Peaks mod on Nexus by driving Chrome — upload a new file version, restyle a description, or deploy a new mod page. Use when the user asks to publish, deploy, upload, push, or update a mod on Nexus, or to fix/restyle a mod page.
---

# Publishing to Nexus

You drive the user's real Chrome (`mcp__claude-in-chrome__*`) against their logged-in Nexus
account. Everything you write here is **public content on a live listing**.

Argument, if given, is the mod name or ID (e.g. `Chest Labels`, `119`). If absent, ask which
mod and which mode.

---

## 0. Read these first — do not skip

Working directory: `~\Moonlight Peaks`

| File | What it settles |
|---|---|
| `13-nexus-page-standard.md` | Section boilerplate, the edit form's behaviour, formatting rules |
| `14-description-review.md` | Section order, where Mod Nook belongs, decisions already made |
| `15-page-style.md` | **Palette, element vocabulary, per-mod emoji, and the `[line]` trap** |
| `12-versioning-and-release.md` | Version rules — the number moves only when publishing |
| `mods/<ModName>/CHANGELOG.md` | What actually changed in this version |
| `mods/<ModName>/RELEASING.md` | That mod's pre-release checklist |

`mods/<ModName>/nexus-paste.md` files are **superseded** and carry a banner saying so. They
hold pre-style BBCode. The **live page is the source of truth** — read its current BBCode out
of the edit form and modify that.

## Live mod IDs

| Mod | ID | Config GUID suffix |
|---|---|---|
| Chest Labels | 119 | `chestlabels` |
| Plant Peek | 120 | `plantpeek` |
| Coffin Break | 121 | `coffinbreak` |
| Last Swing | 122 | `lastswing` |
| Transplant | 126 | `transplant` |
| Mod Nook | 127 | `modnook` |
| Purrtastic Palette | 142 | `purrtasticpalette` |
| Dead Reckoning | 144 | `deadreckoning` |

Config files are `BepInEx/config/com.dirtyredz.moonlightpeaks.<suffix>.cfg`.
Fangtastic Palette is published too — **fill its ID here when you next touch it**
(not captured yet). This table has been stale before; confirm the ID from the mod's edit URL.

---

## 1. Get a browser

```
ToolSearch: select:mcp__claude-in-chrome__tabs_context_mcp,mcp__claude-in-chrome__navigate,mcp__claude-in-chrome__javascript_tool,mcp__claude-in-chrome__computer,mcp__claude-in-chrome__find,mcp__claude-in-chrome__file_upload
```

Then `tabs_context_mcp{createIfEmpty:true}` and navigate to
`https://www.nexusmods.com/games/moonlightpeaks/mods/119/edit/general`.

If the page says "Please log in" or the extension is not connected: **stop and ask the user to
sign in themselves.** You must never enter credentials. The in-app Browser pane
(`mcp__Claude_Browser__*`) is a *different* browser and is not logged in — it is fine for
reading public pages, useless for editing.

Edit tabs: `/edit/general`, `/edit/media`, `/edit/files`, `/edit/requirements`,
`/edit/permissions`.

---

## 2. How the form actually works — four traps

These have each caused a silent failure. Do not trust the editor.

### The description is BBCode behind SCEditor

The visible editor is an iframe; the real value is a hidden `<textarea>` holding BBCode.
**Writing to the textarea directly does nothing** — SCEditor overwrites it on submit. Go
through the instance:

```js
const ta = [...document.querySelectorAll('textarea')]
  .find(t => t.parentElement.className.includes('bbcode-editor'));
const current = ta._sceditor.val();          // read the live BBCode
ta._sceditor.val(newDoc);                     // write
ta._sceditor.updateOriginal();
ta._sceditor.valueChanged();                  // required, see below
```

### Save is disabled unless a React-controlled field differs

The description textarea is uncontrolled, so changing it does **not** mark the form dirty —
Save stays greyed out and clicking does nothing. The dirty check is a real value comparison,
so setting a field to its existing value does not help either.

If the edit also changes the short description, name or category, that dirties it naturally.
For a **description-only** edit, pad and restore across two saves:

```js
const save = () => [...document.querySelectorAll('button')]
  .filter(b => /^\s*Save\s*$/.test(b.innerText))
  .forEach(b => { if (!b.disabled) b.click(); });
const sd = document.getElementById('short-description');
const set = (el,v) => { Object.getOwnPropertyDescriptor(el.constructor.prototype,'value')
  .set.call(el,v); el.dispatchEvent(new Event('input',{bubbles:true})); };

set(sd, sd.value.replace(/\s+$/,'') + ' ');   // pad → dirty
save(); await new Promise(r=>setTimeout(r,3500));
set(sd, sd.value.replace(/\s+$/,''));          // restore
save(); await new Promise(r=>setTimeout(r,3000));
```

Then assert `!/\s$/.test(sd.value)` — never leave the padding space saved.

### `[hr]` is silently destroyed

SCEditor rewrites `[hr]` to `[line]`, renders a rule in the editor, and **Nexus strips
`[line]` from the public page.** Use the character rule from `15-page-style.md`:

```
[color=#7A6A9B]────────────────────────────────────────[/color]
```

### Uploading a file — never click the upload control (it freezes the tab)

Clicking the **"Add file"/"Update"** button or the drop zone opens the **native OS file dialog**,
which lives outside the page. Browser automation cannot see or drive it, and the tab's renderer
**freezes** — `computer` screenshots start timing out — until the dialog is dismissed. This is the
"you can't upload files" wall. Do **not** click it. Set the file straight onto the hidden
`<input type=file>` instead:

1. `find` the archive input to get its ref — the "Add file" input, `accept=".rar,.zip,.7z,.exe,.omod"`.
2. `mcp__claude-in-chrome__file_upload{ ref, paths:["…/mods/<Mod>/dist/<Mod>-<ver>.zip"] }` — this
   injects the file via CDP `setFileInputFiles` and fires the `change` event, with **no dialog**.

Requirements: a real `<input type=file>` to target, and a **local path the session can read** (the
packed zip in `dist/`). The file-details form then appears in-page — fill it per Mode A. This is *the*
way to upload; the native picker is otherwise a hard wall. (`javascript_tool` DOM reads keep working
even while the renderer won't screenshot, so drive/verify the form fields through the DOM if needed.)

---

## 3. Verify on the live page. Always.

The editor is not a preview. After every save, fetch the public page and assert:

```js
const r = await fetch(`https://www.nexusmods.com/moonlightpeaks/mods/${id}?cb=${Date.now()}`,
  {credentials:'include', cache:'no-store'});
const t = await r.text();
const d = new DOMParser().parseFromString(t,'text/html')
  .querySelector('.mod_description_container');
({ lists: d.querySelectorAll('ul,ol').length,
   panels: d.querySelectorAll('blockquote').length,
   rules: /────/.test(t),
   modMenuAbsent: !/Mod Menu/.test(t) })
```

A save that appears to succeed can persist only *some* fields — this has happened. If an
assertion fails, say so plainly rather than reporting success.

Reading large values back can trip a content filter (`[BLOCKED: ...]`). Return counts,
booleans and short slices instead of dumping raw HTML or full field values.

---

## 4. Mode A — update an existing mod (new file version)

> ⚡ **PRIORITY — capture the upload API payloads on the NEXT upload, before anything else.** The fast
> path (in-page `fetch`, see below) is blocked only on not knowing the request bodies, and they vanish
> on navigation, so they must be grabbed *live* during a real upload — there is no other way to get them.
> **Do this as the very first thing when an upload starts, and do not skip it:**
> 1. `read_network_requests{clear:true}` right before you touch the form.
> 2. Do the `file_upload`, then **immediately** `read_network_requests{urlPattern:"v3/uploads", limit:30}`
>    — look for the `PUT` that carries the bytes (and any create-session `POST`), not just the `OPTIONS`.
> 3. Fill the form, click **Save file**, then **before navigating anywhere** call
>    `read_network_requests{urlPattern:"flamework/mods/save", limit:30}` and grab the `POST` — its request
>    body is the commit shape (version + category + changelog + update-existing-file binding).
> 4. Record each request's **method, URL, and full payload** into the "Fast path" section below, then
>    implement the in-page-`fetch` fast path. Only after capture is done, proceed with the normal flow.
>
> Prior runs only ever caught the CORS `OPTIONS` preflights because the log was read too late / after a
> navigation. Read with a **method/URL filter, before navigating**, or they're lost again.

1. **Confirm the version.** `<Version>` in the csproj and `PluginVersion` in `Plugin.cs` must
   match, and the number moves only for a release (`12-versioning-and-release.md`). The
   archive in `dist/` is named from the csproj.
2. **Confirm the archive exists** in `dist/` and its layout is
   `BepInEx/plugins/<ModName>/<ModName>.dll`.
3. Go to `/edit/files`. Attach the `dist/` zip by setting it on the file input, **not** by clicking
   the upload control — see §2 "Uploading a file" (native picker freezes the tab).
4. Fill the file-details form. For a version bump, choose **Upload type → "Update existing file"** and
   pick the current file in its dropdown (this keeps auto-updates seamless); or "Add as new file" for
   an independent file. Then set **category** (`Main` for a normal release) and **version**. Gotchas
   that have bitten:
   - Selecting the existing-file-to-update **overwrites the display name back to the old file's name** —
     re-set the display name to the new version afterwards.
   - Tick **"Update mod version to match this file's version"** or the mod page keeps the old version.
   - **"Archive existing file"** is optional: leave it unchecked to keep the previous version
     downloadable (rollback); check it to hide the old file.
   - The form uses custom controls (headless-UI combobox, custom checkboxes) that ignore synthetic
     `.click()`. Use real `computer` clicks for those; use the React value-setter + `input`
     event only for plain text/textarea fields. **`find`→`ref` can map to the wrong adjacent
     control** (a ref labelled "update mod version" toggled "archive" instead) — after every toggle
     click, re-read `aria-checked` on the specific node and retry.
   - The **file-version field mis-parses** the archive name — it filled `1` from `LastSwing-1.0.1.zip`.
     Set it explicitly to the full csproj version and verify it reads e.g. `1.0.1`, not `1`.
   - For "Update existing file", the **"Select existing file" combobox is required**: **Save file stays
     disabled** until you bind the update to the existing file. Selecting it is also what overwrites
     the display name (above), so fix the name *after* picking the target.

   **Known-good sequence for Mode A (verified 2026-08-23 on Purrtastic 142 → 1.1.1).** The whole
   file-details form is React/headless-UI and the renderer freezes for screenshots mid-flow, so drive
   it through the DOM. `file_upload` on the "Add file" input (`accept=".rar,.zip,.7z,.exe,.omod"`)
   makes the form appear with **"Update existing file" already selected**; then:
   1. **Open the "Select existing file" combobox — clicks do NOT open it.** Real `computer` left_clicks
      on it did nothing (`aria-expanded` stayed false). What worked: `document.getElementById('<combo>').focus()`
      via `javascript_tool`, then a `computer` **key `Down`** (ArrowDown opens the headless-UI listbox),
      then read `[role=option]` — the current file (`"<Mod> X.Y.Z (X.Y.Z)"`) is auto-highlighted — then
      `computer` key `Return` to select it.
   2. **Selecting the existing file resets two fields** (not just the display name): it puts the display
      name back to the OLD file's name **and silently unchecks "Update mod version to match".** After
      selecting, re-set the display name (React value-setter) AND re-check "update mod version" — verify
      `aria-checked === "true"` on that specific node.
   3. **Set `display-name` and `file-version`** with the React value-setter
      (`Object.getOwnPropertyDescriptor(el.constructor.prototype,'value').set.call(el,v)` + `input`+`change`
      events); assert `el.value === 'X.Y.Z'` by **boolean** (reading a bare version string back returns
      `[BLOCKED: JWT token]` — the harness's token filter, see §3).
   4. **Toggle the checkbox with the keyboard — most reliable (verified 2026-08-23, DR 144 → 1.2.0).**
      `document.getElementById('<control>').focus()` (the headless-UI control is a focusable `<span
      role=checkbox>`), then `computer` key **`Space`** — it flips `aria-checked` cleanly. This beats
      coordinate clicking, which **missed twice** here: the page silently scrolls between the screenshot
      and the click (a survey popup re-flowed the layout), so a coordinate read off one screenshot is
      stale by the next call, and `getBoundingClientRect` disagreed with the visible position by ~100px.
      *Fallback* if Space ever fails: screenshot pixel = page coord × `(screenshotWidth / innerWidth)`
      (~0.919 at innerWidth 1707), `left_click` the `getBoundingClientRect` center, re-read `aria-checked`.
      Same focus+`Space`/`Enter` pattern drives the "Select existing file" combobox (focus → `Down` →
      `Return`) — keyboard is the reliable path through this whole React/headless-UI form.
   5. **Category** shows as a headless listbox button already reading `Main` for a normal release — leave it.
5. Add the player-facing changelog. Describe the **symptom**, not the Harmony patch —
   `mods/<ModName>/CHANGELOG.md` is written for us, the Nexus changelog is for players. Click
   **"Add changelog"** — it reveals a **plain `<textarea id="file-changelog-text">`** (NOT the SCEditor
   BBCode field; no `_sceditor` dance needed). Set it with the React value-setter + `input` event.
6. Update the description only if the release changes what it says.
7. Verify per §3, then confirm the new file shows on the public Files tab. **`fetch()` of a full
   public page can come back stripped to `{}`** (content filter on large HTML) — instead **navigate
   the tab** to `?tab=files` / `?tab=description` and read `document.body.innerText`, returning only
   booleans (a bare `1.0.1` in a return value can itself trip `[BLOCKED: JWT token]`). Confirm the
   Main file version, the mod headline version, and that the old file is gone from Main. Note the
   editor's `Page.captureScreenshot` intermittently times out mid-flow — when it does, drive and
   verify entirely through JS DOM reads rather than waiting on screenshots.
   - **The single most reliable final check is a `computer` screenshot of the PUBLIC mod page**
     (`/mods/<id>`). The editor freezes for screenshots, but the **public page screenshots fine** — it
     shows the header "Version X.Y.Z" and "Last updated <today>" plainly. Use this to confirm the number,
     because reading the version as *text* returns `[BLOCKED: JWT token]` (§3) and can't be trusted.
   - On `?tab=files`, a boolean like `/1\.1\.0/.test(bodyText)` is **ambiguous** — the old file is still
     listed there (you didn't archive it), so it matches even on a correct release. Read the version off
     the **main page header** (one "Version" stat) or the screenshot, not the files list.
   - "Some files not scanned" on the fresh file is normal — Nexus's async virus scan clears on its own.

**Ask before uploading.** A new file is public distribution. Show the user the archive path,
version and changelog text, and wait for a clear yes.

### Fast path (experimental) — in-page API instead of clicking the form

> Blocked only on capturing the request payloads — that is the ⚡ PRIORITY step at the top of Mode A.
> Do the capture on the next real upload, fill in the shapes here, then this path replaces the clicking.

The clicking flow above works but is ~15 fiddly calls (combobox-won't-open, coordinate checkbox
clicks, screenshot freezes). A faster path exists and is worth developing on the next release.

**What the upload actually hits.** Setting the file on the input fires the app's own upload to
`https://api.nexusmods.com/v3/uploads/{uuid}` (an **internal** API, not the documented public
API-key API — that one has *no* file-upload endpoint). Auth is the session's **httpOnly cookie + a
Bearer JWT** for `v3`.

**The safe way to go faster — call from *inside* the page, never extract the token.** A `fetch()` run
via `javascript_tool` executes *as* the logged-in page, so its cookie/JWT auth rides along
automatically and you never read or handle the token. Do **not** try to pull the JWT out to call the
API "from outside": the harness deliberately returns `[BLOCKED: JWT token]` for token-shaped reads,
and lifting auth tokens out of a browser is off-limits regardless. In-page fetch sidesteps all of that.

**Two constraints keep it a hybrid, not pure-API:**
1. **File bytes still need to enter the browser.** Page JS can't read a local disk path, so keep
   CDP-injecting the zip with `file_upload` (as today). Only the *metadata → associate → commit* step
   (the part that's annoying to click) becomes a direct in-page `fetch`.
2. **The exact request shapes aren't captured yet.** On the 2026-08-23 run the network log caught only
   the `OPTIONS` preflight to `v3/uploads/{uuid}` and a tracking `POST` (page reads clear on navigation,
   and the PUT/commit weren't recorded).

**Endpoints observed (2026-08-23, DR 144 → 1.2.0).** Two hosts are involved:
- **File bytes → `api.nexusmods.com/v3/uploads/{uuid}`** — fired by `file_upload` setting the input.
  (Only the `OPTIONS` preflight was captured; the PUT of bytes still eluded the network reader.)
- **Metadata commit → `POST next.nexusmods.com/api/flamework/mods/save`** — fired by the **"Save file"**
  button; this is the call that carries version + category + changelog + update-existing-file binding.
  (Captured the `OPTIONS` 204 preflight; the POST body still not captured.)

**Why bodies keep eluding capture:** `read_network_requests` here surfaced mostly the CORS **preflights**,
not the real PUT/POST with payloads. **Confirmed again 2026-08-24 (DR 144 → 1.2.1) with correct timing:**
cleared the log immediately before "Save file", read immediately after the click and again 3s later,
no navigation in between — the reader showed only a tracking POST; the `flamework/mods/save` POST (and
the `v3/uploads` PUT) never appeared at all. This reader appears simply not to surface those calls, so
timing tweaks won't fix it. **Next run, capture differently:** monkey-patch from inside the page *before*
clicking Save — `const of = window.fetch; window.fetch = (u,o) => (window.__cap ??= []).push({u:String(u),
m:o?.method, b:o?.body}) && of(u,o);` (and the same for `XMLHttpRequest.prototype.send`/`open` if fetch
shows nothing) — then click Save and read `window.__cap` via `javascript_tool`.

**Form-driving shortcut (verified 2026-08-24, DR 144 → 1.2.1):** synthetic `KeyboardEvent`s dispatched
via `javascript_tool` drive the whole headless-UI form reliably — no `computer` clicks or focus/key
round-trips needed. `.click()` is ignored but keyboard events are not: open the combobox with
`el.dispatchEvent(new KeyboardEvent('keydown',{key:'ArrowDown',keyCode:40,bubbles:true,cancelable:true}))`,
select with an `Enter` keydown; flip a checkbox with `focus()` + keydown/keyup of `{key:' ',code:'Space',
keyCode:32}` on the control (re-read `aria-checked` after). The `computer` key path (focus, then a
separate key call) failed here — focus is lost between tool calls.

**The fast path once the `save` body is known:** run an in-page `fetch('https://next.nexusmods.com/api/
flamework/mods/save', {method:'POST', credentials:'include', body:...})` via `javascript_tool` — it
executes *as the logged-in page*, so its cookie + Bearer JWT ride along automatically and you **never read
or handle the token** (token-shaped reads return `[BLOCKED: JWT token]` by design, and lifting auth out of
the browser is off-limits). File bytes still enter via `file_upload` (page JS can't read a local path);
only the metadata *commit* becomes the direct fetch, skipping the combobox/checkbox/Save-file clicking.
Keep the click-driven Mode A above as the fallback when the payload shape drifts.

## Mode B — restyle or fix a description

Read the current BBCode out of the editor, modify it, write it back. Follow
`15-page-style.md` exactly — palette, per-mod emoji, promise panel, at-a-glance strip.

**Preserve the user's prose.** Description paragraphs and Main features bullet wording are
theirs. You may restructure, reformat and re-order; you may not rewrite their sentences into
your own. This has gone wrong before.

## Mode C — deploy a new mod page

⚠️ **Unverified flow — no new mod has been created this way yet.** The "Upload" control in
the header is a JS button, not a link, so discover the flow rather than assuming it. Expect
the same five tabs: General → Media → Files → Requirements → Permissions.

Work through the sections using `15-page-style.md` for the description, then **stop before
publishing** and show the user the fully staged page. Creating a public listing is not
something to do on your own initiative.

---

## 5. Standing decisions — do not relitigate

- **Never rename a mod** to add a keyword subtitle. Tried, rejected.
- **Never recommend Mod Menu.** Mod Nook is the companion, and it belongs in the
  **Configuration** section — not Requirements, not a "more from me" plug.
- **No AI-disclosure line** on any page.
- Nexus **tags are a fixed per-game vocabulary**; free text like `afk` cannot be added.
- Structured requirements: `/edit/requirements` offers file-to-file (on-Nexus files and DLC
  only) or **mod requirements (legacy)** for external files. BepInEx is off-site, so legacy is
  the only route — currently unset on all six, deliberately.
- Do not copy another author's page identity. See the "what we deliberately do not do"
  section of `15-page-style.md`.

## 6. Report honestly

State per mod what changed and what you verified against the live page. If something was
skipped, blocked, or failed an assertion, say which and why. Do not report success on the
strength of the editor looking right.

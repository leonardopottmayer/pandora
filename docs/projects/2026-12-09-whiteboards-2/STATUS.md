# Whiteboards 2 — handoff

Context of the session that closed Whiteboards and opened this project (2026-12-09), for the next session to pick up.
Not committed on purpose.

## Where things are

- **Branch `feat/whiteboards`** (no push, no PR yet): Q1–Q7 built, plus
  - `75ccbc5c` docs(whiteboards): move Q10 (OData sets) to the OData project
  - `c21b5113` docs(whiteboards): stable module docs (Q11)
  - The project [Whiteboards](../2026-12-06-whiteboards/README.md) is **done**. Q8/Q9 (diagrams from code, Mermaid)
    postponed: no Mermaid in Pandora for now, neither library nor syntax. Q10 (OData sets) moved to the
    [OData project](../2026-12-06-odata/README.md) as step O7 (Pandora has no OData at all yet; Projects did the same).
  - Q11 wrote `docs/modules/whiteboards/` (README + `en/` and `pt-BR/`: overview, architecture with "how to extend",
    data model, API reference, implementation status), updated `docs/README.md`, the MCP server doc (351 tools in
    total, 15 in Whiteboards) and the project indexes.
- **Branch `feat/whiteboards-2`** (created from `feat/whiteboards`, because it needs that unmerged code):
  - `64b8eb3c` docs(whiteboards): open the Whiteboards 2 project — this folder's README (en + pt-BR), steps W1–W6.
  - `0d259a30` docs(whiteboards): W1 contract - everyday basics (D3 = B: every sticky goes `auto`; rest = A).
  - `35c23fc7` feat(whiteboards): W1 - everyday basics (backend, migration `20261216120013` applied to the local DB,
    MCP tool `whiteboards_update_board_settings` → 352 tools, engine, web, docs, measurements). Checked in the browser
    (dark theme only): text tool, auto sticky, lock, background, frame presets, new shapes, opacity, hand font.
    Not checked by hand: copy/paste style, swap ends, initial view, size label (unit tests cover them).
  - `b6d42645` docs(whiteboards): W2 contract - faster connecting (D1–D4 = A).
  - `21701b4f` feat(whiteboards): W2 - faster connecting (quick add, `waypoints`, `board.lineJumps`; no new MCP tool,
    `_add/_update_items` take waypoints, `_update_board_settings` takes lineJumps). Checked in the browser (dark theme
    only): quick add with preview, bending straight and elbow, routing change clears bends, line jumps, reload keeps
    it all. Not checked by hand: curved bends, double-click removal, "Remove the bends", export with jumps, light theme
    (unit tests cover the first three). Bench drag of the whole board is ~70 ms with or without W2 (README).
  - `8c482637` docs(whiteboards): W3 contract - mind maps and trees (D1–D6 = A).
  - `a184a787` feat(whiteboards): W3 - mind maps and trees (`treeParent`, `treeLayout`, `collapsed`; layout shared by
    backend `BoardTrees` and engine `tree.ts`; History settle hook relays trees in the same undo step; Tab/Enter
    while editing queue keys typed between editors; turning a root to `both` splits its children; MCP add/update take
    the tree fields; bench board has a 500-node mind map; `window.__board` exposed in bench mode only). Checked in
    the browser (dark; light at a glance): Tab/Enter flow typed fast, collapse circle with count and reload, the three
    layouts, drop to reparent, drag out, delete subtree + undo. Not checked by hand: copy/paste of a subtree, export
    with branches, MCP against the running app (integration tests cover it).
  - `86cbebd2` docs(whiteboards): W4 contract - system design (D1–D5 = A).
  - `346acf30` feat(whiteboards): W4 - icons, logos and system design diagrams (`icon` type; Lucide 2,181 + 333
    curated Simple Icons logos in `client-web/scripts/board-logos.txt`, regenerate with
    `node scripts/build-board-icons.mjs`, which also writes backend `Domain/IconSets/icons.json` and checks its own
    rounding; libraries dfd/vsm/ai; 7 templates; MCP icon with close-name hints; bench +300 icons). Checked in the
    browser (dark and light): cloud-architecture template, panel search and placing a logo, logo color and brand
    color reset, the three libraries in the panel, all 7 templates open, SVG export. Not checked by hand: PNG/PDF
    export, editing an icon label, connecting to an icon by hand (template connectors and unit tests cover them).
    Noticed, not W4: toolbar shape glyphs keep the old theme color until a reload; one web Vitest test failed once
    and passed 3 runs after (flaky).
  - W5 (big boards) built: contract 92a8ec60, build 92a7cfc0 (2026-12-09), no push.
  - W6 (code block, grid, flip card) built: contract 3cc5e52f (D1-D5 = A), build 7d786f21 (2026-12-09), no push.
    Not checked in the browser: the light theme (the app's mode is a saved account setting).
  - W7 skipped (user, 2026-12-09).
  - W8 (version history) built: contract 665536d9 (D1-D5 = A), build 1a270cdb (2026-12-10), no push. Checked in the
    browser (dark): named version, preview read-only, restore keeps the restored-over state. Not checked: light theme.
  - W9 (stable docs) built: 354faf4b (2026-12-10), no push. Project done.
  - Next: the single PR of `feat/whiteboards-2` when the user asks.
  - Pre-existing failures, not ours: `npm run build` (Channels dayjs types) and one Channels Vitest test.
  - This STATUS.md, uncommitted.
- Unrelated and never to be staged: `backend/src/Host/Pottmayer.Pandora.Host/appsettings.json` (local secrets), `.claude/`.
- Pre-existing broken link, not ours: `docs/projects/README.pt-BR.md` links `../README.pt-BR.md`, which does not exist.

## Plan (decided 2026-12-09)

- The whiteboard stays inside Pandora for now; spinning it off as a product is for later (see below).
- Steps W1–W9 in [README.md](README.md), inventory in [backlog.md](backlog.md). **One PR at the end** (user chose B).

## Next

1. Open the PR of `feat/whiteboards` when the user asks (merge commit, per the project-branch convention).
2. Whiteboards 2 done (W7 skipped); the PR waits for the user.
3. Every step: contract first, MCP tools, the 60 fps / 5,000-item budget; commit per step on the project branch.

## Miro research (outside the repo)

- The Miro survey (features, 23 shape packs / 4,697 shapes, 1,225 diagram templates in 30 kinds, 66 screenshots) lives
  in **`G:/dev/miro-research/`**, deliberately **not** in this repo: the screenshots and the scraped template list are
  third-party material. Never bring it back here; specs describe features in our own words.
- Legal take given to the user (not legal advice): diagram kinds, notations (UML/BPMN are open OMG standards) and
  features are free to reimplement; do not copy Miro's icons, shape art, template content, names or look. Tech logos
  are trademarks: use open-license sets (e.g. Simple Icons, CC0) and the official AWS/Azure/GCP architecture icons
  under their terms, without implying endorsement.
- Gaps found and already-present features were checked against Q1–Q7 (crow's foot ends, swimlanes, sections,
  templates already exist). Tables/kanban/timeline as views over records were left out: that belongs to Projects and
  the planned Databases module.

## Spinning the whiteboard off as its own product (open)

- The engine already imports nothing from the app and the backend module depends on no other module (spec decision),
  so it can be split out.
- **Name: not decided.** The user likes the "Atlas" line (international, mythological, short) and rejected Portuguese
  words (Lousa, Mapa, Plano…) and long coinages (Planisfera, Pangea Board…).
  - Atlas itself: atlas.* taken almost everywhere; free: `atlascanvas.dev`, `atlasdraw.dev`, `atlas-board.com`,
    `atlas-board.app`, `atlaswhiteboard.com/.app`. Trademark risk: MongoDB Atlas (software class), Atlassian.
    Suggested "Atlas Canvas" + `atlascanvas.dev`.
  - Greek alternatives liked best: **Pinax** (painted board; Anaximander's world map) → `pinaxhq.com`, `trypinax.com`,
    `usepinax.app`; **Abax** (sand board for geometry, root of "abacus") → `abaxboard.com`, `useabax.com`;
    **Topos** ("place") → `toposboard.com`; Stoa → `stoaboard.app`. Known clashes: Eidos (Square Enix), Argo (Argo CD),
    Talos (Talos Linux), Agora (Agora.io), Pinax (old Django framework, minor), Abax (Norwegian fleet tracking, other
    field).
  - Lost Canvas gold saints checked: Regulus, Kardia, Dégel, Shion, Aldebaran taken on .com/.app/.dev; free: Asmita
    (.app), Defteros (.app/.dev), Albafica (.app/.dev).
  - Not checked yet: .io and .ai (the registry rate-limited every query), trademarks (INPI classes 9 and 42, USPTO),
    GitHub/npm names.
  - How domains were checked: RDAP, 404 = not registered. Servers from `https://data.iana.org/rdap/dns.json`
    (.com Verisign, .app/.dev Google, .ai/.studio/.tools Identity Digital, .com.br `rdap.registro.br`); go slowly,
    Identity Digital answers 429 fast.
- **Company structure** (user owns `exodyas.com` and other domains): advice given — one CNPJ (Exodyas) can hold many
  products as brands; `exodyas.com` as the company site, own domains for products meant to grow, subdomains fine for
  internal ones; register each product's brand at INPI in the company's name; assign the code written as a person to
  the company (cessão); per-product terms and privacy policy with Exodyas as controller. Separate CNPJ or a holding
  only when there are different partners, investment or a sale of one product, high legal risk, or the Simples cap
  nears. Recommended to confirm CNAE and taxes with an accountant.

## Working rules the user set (also in memory and CLAUDE.md)

- Talk in pt-BR; code, commits and docs in English. Decisions with ≥ 2 options and ⭐ on the recommended one.
- Project branch with a commit per step without asking; never push or open a PR unasked; never a Co-Authored-By
  trailer; show the message after each commit.
- No subagents; build sequentially in the session. No Mermaid for now.

## Rework plan (2026-12-10, not started)

PR #113 (`feat/whiteboards-2` → dev) is open, not to be merged by Claude. The user did not review Q1–W8 as they were
built and finds the result hard to follow, so the plan is to rebuild it on a new branch from `dev`, one piece at a time:
Claude ports one piece, the user reviews, Claude commits. Starting with the database structure. Nothing started yet;
wait for the user's go.

Decisions so far:
- Backend item types as registered pieces (`IBoardItemType` per type: type, valid fields, check, create, apply, guide
  text), MCP takes common fields + the type's fields, no 55-parameter records: **A, confirmed**.
- Templates out of `wbd001`: the user likes A (built-in templates as JSON in code with an id and a revision; user
  templates in their own table) but **not confirmed**: they want a preview of each template, built-in ones included, in
  the new-board gallery; how to get it is open.
- Board picture in a child table, the item format (reserved core fields, namespaced plugin types, format migration)
  and packs (icons, shapes, templates): **not understood, explain again simply**, nothing decided.
- Code split (`Engine.ts`, `BoardPage.tsx`) and header UI: not discussed yet.
- Text has bugs the user saw; ask which.

## Session 2026-12-10/11 (MCP field test + homelab)

### Boards drawn through the local MCP (`pandora-local`), on branch `feat/whiteboards-2`

A field test of the whiteboard MCP tools: three boards created in the local DB, nothing in the repo changed.

| Board | Id | What it shows |
|---|---|---|
| Whiteboards — modelo do banco | `01a260e4-707d-777b-ae04-6cf6ae26c9ab` | ER of `wbd001`–`wbd005` (`er.entity` shapes with attribute sections, crow's-foot connectors) |
| Devkit — workflow de desenvolvimento com IA | `01a260e7-672b-7314-9fab-813a9a91e173` | The devkit flow: `main`/`dev`, `<type>/<desc>` squash into `dev`, `dev`→`main` merge = release, release bot (semantic-release → publish/deploy → `main`→`dev` sync PR), hotfix, skills (59 items) |
| System design — plataforma de vídeo (estilo entrevista) | `01a260f1-18d7-709a-b95a-15928601b522` | Interview-style video platform: frames 1 Requisitos, 2 Estimativas (grid), 3 Arquitetura (DNS/CDN/LB/gateway, 6 services, Postgres + replicas, Redis, Elasticsearch, Kafka + Flink + Cassandra, RabbitMQ, transcoding to HLS, Prometheus/Grafana), 4 Trade-offs (6 flip cards, question/answer) |

What the test taught (input for the rework):
- None of the three was ever checked visually: `whiteboards_get_board_picture` only has a picture after the board is
  opened in the web app. Open each one and fix crowded connectors (system design: "status = pronto", "vídeo
  publicado", "CDC", CDN→storage) and text cut with "…" in boxes with long text.
- Every icon name tried was accepted at once (`simple:cloudflare`, `nginx`, `redis`, `postgresql`, `elasticsearch`,
  `apachekafka`, `apacheflink`, `apachecassandra`, `rabbitmq`, `prometheus`, `grafana`; `lucide:monitor`,
  `smartphone`, `globe`, `hard-drive`).
- `update_items` by id is easy to aim at the wrong item (it happened once on the devkit board and was repaired by
  reading the board back). Read the board and copy the id before every update; a text/label hint in the tool's result
  would help.
- `key` in `add_items` (referencing items of the same call as `parent` or connector ends) worked well.
- At the end of the session the local MCP refused connections (`ECONNREFUSED`): the local backend was down.

### Homelab move to Proxmox (open, not Pandora code, but Pandora prod/staging run on that machine)

Machine: i5-10400F (no integrated GPU: needs a video card to install, maybe to boot), 48 GB DDR4, SATA SSD, maybe an
M.2, a 20 TB HDD. Today Windows Pro running Pandora prod (`8730`), staging (`8731`), backups in `F:/Backups Pandora`,
and the iDrive client backing the HDD up to the cloud.

Advice given (nothing decided or done):
- Proxmox VE on bare metal ⭐ (others offered: keep Windows + Hyper-V; Unraid/TrueNAS SCALE).
- SATA SSD = Proxmox, M.2 = VM/LXC disks, HDD = backups + existing files. RAM: host ~4 GB, Docker VM 16 GB, Windows VM
  8 GB, ~20 GB free. Docker inside a Linux VM, not on the host. VirtIO drivers for the Windows VM.
- Installing Proxmox wipes the system disk: before it, take DB dumps and volume copies **off the machine**, write down
  containers, ports and env vars; Pandora will be down during the move.
- HDD + iDrive, user still has to choose:
  - **A ⭐** pass the whole HDD to the Windows VM: stays NTFS, iDrive keeps its client and paths (no 20 TB re-upload);
    Windows shares a folder over SMB, Proxmox `vzdump` and the Docker VM's `pg_dump` cron write there. The Windows VM
    must stay on.
  - **B** format the HDD on the host (ext4/XFS) and run the iDrive Linux client in an LXC: cleaner, but the HDD must be
    emptied first and iDrive probably re-scans or re-uploads.
  - Pending question to the user: is the HDD NTFS today and how full? If full, A is the only practical way.
- Flow either way: nightly `vzdump` (zstd, keep 7 daily / 4 weekly / 3 monthly) + daily `pg_dump` per DB with rotation
  → HDD folder → iDrive to the cloud. Check the iDrive quota; maybe send only DB dumps and the Docker VM.
- Claude can drive it over SSH (`qm`, `pct`, `pvesh`, `docker compose`) once the user gives it a key; the install
  itself (USB, BIOS) is the user's. Destructive actions always confirmed first.

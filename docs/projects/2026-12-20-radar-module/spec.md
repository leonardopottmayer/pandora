# Radar module — spec

[Summary](README.md) · [Resumo](README.pt-BR.md)

> Replaces the 2026-11-07 [product plan](../../modules/radar/en/product-plan.md) as the design to build.
> The module docs in `docs/modules/radar` are rewritten from this spec as the steps land.

## 1. What it does

Radar brings to the user what is worth reading or watching on the internet, without manual curation.
The user creates **radars** (for example "Tech", "News", "Markets"). Each radar follows **sources** (a
YouTube channel, a Medium profile or tag, a blog, a GitHub repository's releases, a news site's section)
and runs **topics** (searches such as "lançamento .NET" across the plugins that can search). New items go
through a cheap filter and then an AI that scores **relevance** to the radar's interest profile and,
for the relevant ones, **quality** (the anti-slop score) after reading the full text. Each item has a
short summary and a one-line reason. Items reach the user in three ways, chosen per source or topic:
**right away** (Telegram, the bell), in the radar's **digest**, or **only in the feed**.

Main goals: keep up with technical releases (AI, .NET, Node, Microsoft), relevant Medium posts without
clickbait, new videos from followed channels, and the news.

### What it is not

- **Not an RSS reader that keeps everything.** Items are kept for scoring, the feed and the digest, then
  deleted after a retention period unless saved or rated.
- **Not a data collector.** Numbers from APIs (quotes, weather) are out of scope (D1). The plugin contract
  has an output kind so another kind can be added later without touching the item plugins (§3.4).
- **Not a custom scraper.** Plugins are code that Pandora ships. A user-defined source is a later idea.

## 2. Decisions

| # | Decision | Chosen | Instead of |
|---|---|---|---|
| D1 | Scope | Content to read only; the plugin contract has an output kind for later | Also collecting numeric series (the old "Vortex") |
| D2 | Organization | Several radars, each with its own sources, topics, interest profile and digest | One radar with categories |
| D3 | What the AI reads | Two steps: relevance from title and excerpt; full text only for relevant items, then quality | Title only; full text of everything |
| D4 | Order | Tech end to end first (R1–R3), then topics and news (R4) | News first |
| D5 | YouTube search credential | One Pandora API key in configuration; importing the user's subscriptions through Integrations OAuth is an R5 extra | OAuth now; a key per user |

Taken without asking (technical): plugins declare their config fields and the screen renders the form;
news grouping happens in the scoring call against the last 48 hours of stories; "right away" goes
through Channels; an item in two radars is stored once and scored per radar.

## 3. Plugins

### 3.1 The contract

`IRadarPlugin`, registered in DI and resolved by its key. One class per plugin.

| Member | What it does |
|---|---|
| `Key` | Stored kind, with hyphens: `rss`, `youtube`, `medium`, `github-releases`, `reddit`, `hacker-news`, `google-news` |
| `Output` | `item` for every plugin now (§3.4) |
| `CanFollow`, `CanSearch` | What the plugin supports |
| `Fields` | The config fields: key, label key, type (`text`, `number`, `bool`, `select`), required, options, default. Returned by the API; the front renders the form |
| `ResolveAsync(input)` | Follow only: what the user pasted (URL, `@handle`, `owner/repo`) → config + display name + icon URL, or a validation error |
| `FetchAsync(config, state)` | Follow only: items since the last fetch + new fetch state (ETag, `Last-Modified`, last id) |
| `SearchAsync(query, options, state)` | Search only: items for a topic since the last run |
| `GetContentAsync(item)` | Optional: the full text when the plugin has a better way than the generic reader (Medium's feed body) |

A fetched item has: external id, canonical URL, title, author, published at, excerpt (plain text, cut),
content (full text when the feed carries it), thumbnail URL, and `extra` by plugin (video duration, is
Short, is live, points, comments, member-only).

### 3.2 Plugins by step

| Plugin | Follow | Search | Under the hood | Step |
|---|---|---|---|---|
| `rss` | feed URL, or site URL with `<link rel="alternate">` | — | RSS/Atom | R1 |
| `youtube` | channel URL or `@handle` | topic | follow: `feeds/videos.xml?channel_id=`; search: Data API `search.list` with the Pandora key (D5) | R1 follow, R4 search |
| `medium` | profile, publication, tag | — | `medium.com/feed/...` (body usually included) | R1 |
| `github-releases` | `owner/repo` | — | `releases.atom` | R1 |
| `reddit` | subreddit, min score | term | `.rss` / `search.rss` | R1 follow, R4 search |
| `google-news` | — | topic, language, country | `news.google.com/rss/search` | R4 |
| `hacker-news` | top stories, min points | term | Firebase API / Algolia | R4 |
| news sites (BBC, CNN, G1…) | section feed | — | presets over `rss` (a list of known feeds in the add dialog) | R4 |

The YouTube channel id is read once from the channel page when resolving. Shorts are detected by
duration (≤ 60 s) or the `/shorts/` URL; lives by the feed's live marker.

### 3.3 Fetching

- A background job takes the sources and topics that are due (source default 60 min, min 15; topic
  default 180 min, min 60), with `If-None-Match`/`If-Modified-Since`.
- Items are deduplicated per user by the hash of the canonical URL (tracking parameters removed). An
  item already known is only linked to the new radar.
- Items older than the first fetch of a source are skipped, so following a source does not pour its
  archive into the feed.
- After 5 failures in a row a source or topic is paused and shows the last error.
- Search quota: the YouTube key has ~10,000 units/day (a search costs 100). The job counts units in
  memory per day and skips YouTube searches above `Pandora:Radar:YouTube:DailySearchLimit` (default 80).

### 3.4 Later output kinds

`Output` is an enum with one value, `Item`. A future kind (for example `Metric` for a plugin that calls an
API and stores numbers) gets its own storage and screens; the fetch job dispatches by output kind.
Nothing for it is built now.

## 4. The pipeline

```
source / topic ──► fetch ──► dedupe ──► cheap filter ──► relevance (AI, batch) ──┬─► below threshold: feed only (hidden by default)
                                                                                 └─► full text ──► quality (AI) ──► delivery
                                                                                                    (+ story, R4)   now / digest / feed
```

### 4.1 Cheap filter (no AI)

Per source or topic: no Shorts, no lives, min and max duration, languages; per radar: blocked words.
A filtered item is kept with `status = filtered` and `filter_reason`, so the user can see why.
Must-have words of the radar mark the item for the digest whatever the score.

### 4.2 Relevance (R2)

- Input: the radar's interest profile (free text), the titles of its last 20 👍 and 20 👎, and up to 20
  items per call (title, source, author, excerpt, duration).
- Output per item, JSON: `relevance` 0–100, `summary` (2–3 sentences in the user's language), `reason`
  (one line), `tags` (up to 5).
- AI through `Assistant.Abstractions.ITextCompletion` (the user's Assistant profile), as in Career. A
  failed item is retried once in the next run.

### 4.3 Full text and quality (R2)

- Only items with `relevance >= radar.min_relevance` (default 60).
- Full text: the plugin's `GetContentAsync`, else the item's `content`, else the page through a generic
  reader (HTTP with timeout and size cap, main-text extraction). Videos use title, description, duration
  and channel; transcripts are a later extra.
- Output, JSON: `quality` 0–100 and `quality_reason`. The prompt asks for: real substance versus filler,
  clickbait title versus content, AI-generated slop, repeated content, member-only paywall.
- Text is cut to `Pandora:Radar:Ai:MaxContentChars` (default 12,000) before sending.

### 4.4 Stories (R4)

For radars with `group_stories = true` (news), the quality call also receives the titles of the radar's
stories from the last 48 hours and returns `story`: the id of an existing one or a new title. A story
shows once in the feed and the digest, with all its sources.

### 4.5 Cost limits

Options per user per day: `MaxRelevanceItemsPerDay` (default 400), `MaxQualityItemsPerDay` (default 120),
`BatchSize` (20). Above a limit items wait for the next day and the radar shows "waiting for AI quota".
With the `radar.ai` flag off, items skip both scores and the digest sends the newest.

## 5. Delivery

### 5.1 Modes

Each source and topic has `delivery`: `now`, `digest` (default) or `feed`.

- **now:** after scoring, an item at or above the radar's thresholds goes out at once through Channels
  (`NotifyUserRequested`, category `radar.now`). For `now` the quality step runs right away instead of
  waiting for the batch; if the radar has no AI, it goes out on fetch.
- **digest:** waits for the radar's digest.
- **feed:** never notifies.

### 5.2 Digest (R3)

- Per radar: frequency (`daily`, `weekly`, `off`), time, weekday, max items (default 10), min relevance
  and min quality, all in the user's time zone.
- Content: items not yet sent, above both thresholds, plus must-have items, best score first; one
  "discovery" slot share (R5).
- Sent through `NotifyUserRequested`, category `radar.digest`, template `radar-digest`. Each item:
  number, title (link), source, AI summary. Telegram buttons per item (`👍 3`, `👎 3`) with
  `NotificationButton("radar", "feedback-up|down", …, radarItemId)` come back as feedback.
- Nothing above the thresholds: no message.
- Preview: the digest that would go out now, without sending.

### 5.3 Daily briefing (R4)

Per radar, optional (`briefing = true`): at the digest time, the AI writes "what happened" in 5–10
points from the day's stories, each point linking its sources. Category `radar.briefing`.

## 6. Data model

Schema `radar`, prefix `rdr`, PK `uuid_generate_v7()`, enum values with hyphens.

| Table | What | Main columns |
|---|---|---|
| `rdr001_radar` | A radar | `id`, `user_id`, `name`, `icon`, `color`, `position`, `interest_profile`, `must_have text[]`, `blocked text[]`, `min_relevance`, `min_quality`, `group_stories`, `briefing`, `digest_frequency` (`daily`/`weekly`/`off`), `digest_time`, `digest_weekday`, `digest_max_items`, `discovery_share`, `archived_at`, timestamps |
| `rdr002_source` | A followed source | `id`, `user_id`, `radar_id`, `plugin`, `name`, `icon_url`, `config jsonb`, `filters jsonb`, `delivery` (`now`/`digest`/`feed`), `interval_minutes`, `status` (`active`/`paused`/`failing`), `fetch_state jsonb`, `last_fetched_at`, `last_error`, `failure_count`, `first_fetched_at`, timestamps |
| `rdr003_topic` | A search (R4) | `id`, `user_id`, `radar_id`, `query`, `language`, `plugins text[]`, `filters jsonb`, `delivery`, `interval_minutes`, `status`, `fetch_state jsonb` (per plugin), `last_fetched_at`, `last_error`, `failure_count`, timestamps |
| `rdr004_item` | A fetched item, once per user | `id`, `user_id`, `plugin`, `external_id`, `url`, `url_hash`, `title`, `author`, `published_at`, `excerpt`, `content`, `content_fetched_at`, `thumbnail_url`, `extra jsonb`, timestamps |
| `rdr005_radar_item` | An item in a radar | `id`, `user_id`, `radar_id`, `item_id`, `source_id`, `topic_id`, `story_id`, `status` (`new`/`filtered`/`scored`/`failed`), `filter_reason`, `relevance`, `quality`, `summary`, `reason`, `quality_reason`, `tags text[]`, `must_have`, `discovery`, `feedback` (`up`/`down`), `saved`, `read_at`, `notified_at`, `digested_at`, `attempts`, timestamps |
| `rdr006_story` | A news story (R4) | `id`, `user_id`, `radar_id`, `title`, `first_seen_at`, `last_seen_at`, `item_count` |
| `rdr007_delivery` | A digest or briefing sent | `id`, `user_id`, `radar_id`, `kind` (`digest`/`briefing`), `sent_at`, `radar_item_ids uuid[]`, `body jsonb`, `correlation_id` |
| `rdr008_suggestion` | A suggested source (R5) | `id`, `user_id`, `radar_id`, `plugin`, `config jsonb`, `name`, `reason`, `status` (`open`/`accepted`/`dismissed`), timestamps |

Unique: `rdr004 (user_id, url_hash)`, `rdr005 (radar_id, item_id)`. Indexes: `rdr005 (radar_id,
created_at desc)` for the feed, `rdr005 (status) where status = 'new'` for the scoring queue, `rdr002/rdr003 (status, last_fetched_at)` for the due list.

Retention (`RetentionDays`, default 90): a daily job deletes `rdr005` rows not saved and without
feedback, then `rdr004` rows no longer linked. `content` is cleared after 14 days (`ContentRetentionDays`).

## 7. Jobs

| Job | Runs | Does |
|---|---|---|
| Fetch | Every minute | Due sources and topics → plugin → dedupe → link to radar → cheap filter |
| Score | Every 2 minutes | `new` items per radar in batches → relevance → full text → quality (→ story), within limits; `now` items first |
| Deliver | Every 2 minutes | `now` items scored and not notified; digests and briefings whose time came |
| Cleanup | Daily | Retention (§6) |

Background services in Infrastructure, like `MarketQuotesBackgroundService` in Finances.

## 8. Flags and permissions

| Kind | Key | Guards |
|---|---|---|
| Feature | `radar` | The module |
| Feature | `radar.ai` | Both scores, stories, briefing |
| Feature | `radar.digest` | Digests and briefings |
| Permission | `radar.radars.{read,create,update,delete}` | Radars |
| Permission | `radar.sources.{read,create,update,delete}` | Sources and topics |
| Permission | `radar.items.{read,update}` | The feed; feedback, saved, read |

The `user` role gets all of them.

## 9. API (sketch)

Base `/api/v1/radar`, JWT.

| Method | Route | What |
|---|---|---|
| `GET` | `/plugins` | Plugins with capabilities and fields |
| `GET/POST` | `/radars` | List, create |
| `PUT/DELETE` | `/radars/{id}` | Update (profile, thresholds, digest), archive |
| `POST` | `/sources/resolve` | Pasted input + plugin → config, name, icon, before saving |
| `GET/POST` | `/sources` | List (by radar), follow |
| `PUT/DELETE` | `/sources/{id}` | Update (name, filters, delivery, interval, pause, radar), unfollow |
| `POST` | `/sources/{id}/fetch` | Fetch now |
| `GET/POST`, `PUT/DELETE` | `/topics`, `/topics/{id}` | Topics (R4) |
| `GET` | `/items` | Feed: radar, source, topic, tag, min scores, unread, saved, show filtered/low; paged |
| `PATCH` | `/items/{id}` | Feedback, saved, read |
| `POST` | `/radars/{id}/digest/preview` | The digest that would go out now |
| `GET/POST` | `/suggestions` | Suggested sources, accept or dismiss (R5) |

MCP tools (R1 read and follow, more per step): `radar_list_radars`, `radar_list_items`, `radar_follow`,
`radar_set_feedback`, `radar_save_item`; `radar_create_topic` in R4.

## 10. Screens

Route `/radar`, menu entry "Radar". Follows `client-web/DESIGN.md`.

- **Feed** (`/radar`, `/radar/:radarId`): radar tabs; cards with source icon, thumbnail (videos), title,
  AI summary, relevance and quality badges with the reasons on hover, tags, 👍/👎, save, open. Filters on
  top; "show filtered and low scores" off by default. Stories (R4) show as one card with its sources.
- **Sources and topics** (`/radar/:radarId/sources`): a table per kind with plugin, name, delivery,
  status, last fetch and error. "Follow" opens a dialog: pick plugin (or paste and let it guess), the
  form from the plugin's fields, the resolve result, then filters and delivery.
- **Radar settings** (`/radar/:radarId/settings`): name, icon, interest profile, must-have and blocked
  words, thresholds, digest (frequency, time, weekday, max items), stories, briefing, digest preview.
- **Releases** (R5): a view over `github-releases` items and items tagged as a release, across radars.

## 11. Extension points

| Point | How | Example |
|---|---|---|
| `IRadarPlugin` | A new class | dev.to, Bluesky, podcasts, a user-defined source |
| Output kind | A new `Output` value with its storage | A plugin that calls an API and stores numbers |
| Content | `GetContentAsync` or a step before quality | YouTube transcripts |
| Scorer | Another scorer with the same outputs | Embeddings and similarity to 👍 items |
| Delivery | Another Channels template or category | A weekly best-of |
| Integration events | `RadarItemSaved` when a consumer exists | Save to Notes, cards in Study |

## 12. Steps

| Step | Delivers | Done when |
|---|---|---|
| **R1 Base** | Radars, follow plugins (`rss`, `youtube` follow, `medium`, `github-releases`, `reddit` follow), resolve, fetch job, dedupe, cheap filter, feed, sources and radar screens (without AI fields), flags and permissions, MCP read and follow | Following Mano Deyvin, Lucas Montano and a blog fills the feed with new items only, and Shorts are filtered when chosen |
| **R2 AI** | Relevance, full text, quality, summary and reasons, 👍/👎, interest profile and thresholds, daily limits | A clickbait Medium post gets a low quality score and says why; 👎 items stop topping the feed after some days |
| **R3 Delivery** | Delivery modes, `now` through Channels, digest per radar, Telegram 👍/👎 buttons, preview | A new video from a `now` channel reaches Telegram within minutes; the digest arrives at its time |
| **R4 Topics and news** | Topics, search in `youtube`/`reddit`/`google-news`/`hacker-news`, news-site presets, stories, daily briefing | The topic "lançamento .NET" brings items from several plugins, and the same news from BBC and G1 is one story |
| **R5 Discovery and links** | Discovery share, suggested sources, Releases view, save to Notes, cards in Study, newsletters from Communications, YouTube subscriptions import through Integrations | One at a time, each with its own short plan |
| Later | Transcripts, the metric output kind, user-defined sources, embeddings | — |

> ponytail: items are per user, so two users following the same feed fetch it twice; share fetches
> only if Pandora ever has many users on the same sources.

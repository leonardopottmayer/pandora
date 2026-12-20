# Radar Module

> News and posts from the sources the user follows, in themed feeds, inside the Pandora modular monolith.
> **Language:** English is the primary documentation. 🇧🇷 [Versão em português](pt-BR/README.md).
>
> **Status: R1 to R5 built** (R5 partly; see below). R1: radars, the follow plugins (`rss`, `youtube`, `medium`, `github-releases`,
> `reddit`), resolve, the fetch job, dedupe, the cheap filter, the feed, sources and settings screens, MCP.
> R2: AI relevance in batches, full text and quality (anti-clickbait), summaries, reasons and tags, 👍/👎 as
> examples, interest profile and thresholds, daily limits. R3: delivery right away and digests through
> Channels, 👍/👎 buttons on Telegram, digest preview, retention. R4: topics (searches) on `google-news`,
> `hacker-news`, `reddit` and `youtube`, the Hacker News front page, known news feeds, stories and the daily briefing.
> R5: the digest's discovery share, the Releases view, save to Notes and the YouTube subscriptions import. Not built:
> suggested sources (`rdr008`), cards in Study (go through the saved Notes page) and newsletters from Communications
> (Communications has no read port for other modules yet).
> See the [project](../../projects/2026-12-20-radar-module/README.md) and its [spec](../../projects/2026-12-20-radar-module/spec.md).

A **radar** is a themed feed (Tech, News...). A radar follows **sources**; each source belongs to a
**plugin** that knows how to turn an address into a feed and how to read it. What a fetch brings is an
**item** (stored once per user, by its canonical URL) linked to each radar that got it (**radar item**:
the feed card, with its marks). New items pass a **cheap filter** (Shorts, lives, duration, language,
blocked words) and must-have words mark them.

## Quick facts

- **Backend:** `Pottmayer.Pandora.Modules.Radar.*` (Abstractions, Domain, Application, Persistence,
  Infrastructure, Presentation), schema `radar`, tables `rdr001` to `rdr007` and
  the outbox `radar.tars_outbox_message` (relay `radar`). Infrastructure holds the plugins, the page reader and the
  jobs (`RadarFetchBackgroundService`, `RadarScoreBackgroundService`, `RadarDeliverBackgroundService`,
  `RadarCleanupBackgroundService`, all on `RadarTickService`).
- **Events:** publishes `NotifyUserRequested` (categories `radar.now`, `radar.digest` and `radar.briefing`, templates
  `radar-now`, `radar-digest` and `radar-briefing`); handles `InboundInteractionReceived` for its own buttons (`radar`, `feedback-up|down`).
- **AI boundary:** `ITextCompletion` (`Assistant.Abstractions`, the user's own Assistant profile). Only titles,
  excerpts, the radar's profile, the titles of 👍/👎 items and an item's text (cut to `MaxContentChars`) go to the model.
- **Frontend:** `client-web/src/modules/radar` — Feed (`/radar`, `/radar/{radarId}`), Sources
  (`/radar/{radarId}/sources`, with the follow dialog, its known news feeds, and the topics) and Settings
  (`/radar/{radarId}/settings`, with stories, the briefing, the digest and its preview). The feed shows a story as one
  card with "also in" links. The three categories show in the Channels notification preferences.
- **Permissions:** CRUD on `radar.radars` and `radar.sources` (topics use the sources' permissions), plus `radar.items.read|update`, under the
  `radar` feature flag; `radar.ai` gates the scores, stories and the briefing, `radar.digest` the digests and briefings. Members get `radar.*`.
- **Config:** `Pandora:Radar` (`RadarOptions`): `RetentionDays` (90), `ContentRetentionDays` (14), the YouTube
  Data API key (`YouTube:ApiKey`, only for YouTube topics, up to `YouTube:DailySearchLimit` searches a day, 80 by default), the AI limits (`Ai`) and the optional Reddit app. Nothing is required.
- **MCP:** `radar_list_radars`, `radar_create_radar`, `radar_update_radar`, `radar_delete_radar`,
  `radar_list_plugins`, `radar_list_sources`, `radar_follow` (takes an address and guesses the plugin),
  `radar_update_source`, `radar_unfollow`, `radar_fetch_source`, `radar_list_items`, `radar_set_feedback`,
  `radar_save_item`, `radar_preview_digest`, `radar_list_topics`, `radar_create_topic`, `radar_update_topic`,
  `radar_delete_topic`, `radar_save_to_notes`, `radar_import_youtube_subscriptions` (`radar_list_items` takes
  `releasesOnly`); guide topic `radar`.

## Plugins

`IRadarPlugin` (Domain) is the extension point: a key, the fields of its follow form, `Recognizes` (does a
pasted address look like mine), `ResolveAsync` (address → config, name, icon) and `FetchAsync` (config and
the last state → items and the new state). A plugin that `CanSearch` also answers `SearchAsync` (query, language,
state → items) for topics. A new plugin is one class registered with `AddHttpClient`.

| Plugin | Follow field | Reads | Notes |
|---|---|---|---|
| `rss` | Site or feed address | RSS 2.0, RDF, Atom | A web page is searched for its `<link rel="alternate">` feed, else tried at `feed/`, `rss.xml`, `atom.xml`... |
| `youtube` | Channel link or `@handle` | The channel's Atom feed | Shorts and lives come from the `UUSH`/`UULV` playlist feeds, so they are marked without the Data API. Search needs the Data API key; searched videos have no Shorts mark |
| `medium` | `@user`, `tag/x`, publication or `user.medium.com` | Medium's feeds | The body comes as plain text |
| `github-releases` | `owner/repo` | `releases.atom` | Name `owner/repo`, owner avatar as icon |
| `hacker-news` | Minimum points (100) | Algolia's `front_page` | Search: Algolia stories by term. A link-less post (Ask HN) points to the discussion |
| `google-news` | — (search only) | `news.google.com/rss/search` | Edition by language (`pt` → Brazil, else US), last 7 days. Links are Google's redirects, so the same article from another plugin is grouped as a story, not deduped |
| `reddit` | `r/name` and minimum score | `hot.json` | JSON, not RSS, because only it has the score; stickied posts are skipped. Reddit blocks anonymous reads from many hosts (403): set `Pandora:Radar:Reddit:ClientId` and `ClientSecret` (an app from reddit.com/prefs/apps) to read through `oauth.reddit.com`. Search: `search.json`, newest of the week |

The follow dialog also offers known news feeds (BBC, CNN, G1, Folha, The Guardian, NYT, The Verge, Ars
Technica, Tecnoblog...) as presets over `rss`.

All fetches send a conditional GET (ETag, Last-Modified), stop at 5 MB and wait 20 s at most. Plugins
never run in automated tests against real sites: the tests read recorded fixtures.

## Pipeline

1. **Fetch.** Every minute the job takes up to 30 sources due (`last_fetched_at + interval`), not paused,
   and fetches each outside any transaction.
2. **First fetch.** Only items published in the last day come in; the archive is skipped. Items without a
   date come in only from the second fetch on.
3. **Dedupe.** The URL is made canonical (no `utm_*`, `fbclid` and similar, no fragment, lower-case host,
   no `www.`, `youtu.be` → `youtube.com/watch`) and hashed; an item with the same hash for the user is
   reused, and linked to the radar only if it is not there yet.
4. **Cheap filter.** Shorts or lives when the source skips them, too short or too long, another
   language, a blocked word: the radar item is stored with status `filtered` and the reason, and the feed
   hides it unless "show filtered" is on. A must-have word marks it.
5. **Failures.** A failing fetch keeps the error; after 5 in a row the source is paused. Resuming clears it.
   **Topics (R4)** run in the same job, up to 5 per tick: each due topic (interval 60–1440 min, default 180)
   searches each of its plugins, keeping a state per plugin; their items go through the same steps and carry the
   topic instead of a source. A topic fails only when all its plugins fail.

6. **Relevance (R2).** Every 2 minutes, `new` items of the last 3 days (sources delivered `now` first) go to
   the AI in batches of up to `BatchSize` (20) per radar, with the radar's interest profile and the titles of
   its last 20 👍 and 20 👎. Each comes back with relevance 0–100, a 2–3 sentence summary in the user's
   language, a one-line reason and up to 5 tags; status becomes `scored`.
7. **Quality (R2).** Items at or above the radar's minimum relevance get their text: the feed's body when it
   has 500+ characters, else the page through the reader (`<article>`, `<main>` or the body without
   navigation; kept in `content`), never for YouTube (the description stands). The AI returns quality 0–100
   and a reason (substance versus filler, clickbait, AI slop, repeats, paywall).
8. **Hiding.** The feed hides items under the radar's minimum relevance or quality, unless they are
   must-have; "show filtered" brings them back.
8b. **Stories (R4).** In a radar with stories on, the quality call also gets the radar's stories of the last
   48 h (up to 30) and answers whether the item joins one or starts one (titled by the AI); opinion pieces and
   tutorials join none. The feed and the digest show a story once, led by its best item, with the other sources.
9. **Limits and failures.** Per user per UTC day: `MaxRelevanceItemsPerDay` (400) and `MaxQualityItemsPerDay`
   (120); above them items wait. A failed call (no Assistant profile, unreadable answer) is retried once; a new
   item then becomes `failed` and shows unscored. With the `radar.ai` flag off nothing is scored.

## Delivery

Each source has a delivery: `now`, `digest` (default) or `feed`. An item is ready once it passes the radar's
thresholds (or is must-have, or the AI gave up on it); with `radar.ai` off every unfiltered item is ready.

- **Right away.** Every 2 minutes the deliver job sends each ready item of a `now` source created in the last day
  and not notified yet: one `NotifyUserRequested` (`radar.now`) with title, source, summary or excerpt, link and
  👍/👎 buttons. The item is marked in the same transaction, through the outbox.
- **Digest.** Per radar: daily or weekly (weekday) at a time in the user's zone, up to `digestMaxItems` (1–50).
  When the slot passes and no digest went since, the job picks the ready items of `digest` sources not sent
  yet (last 2 days, 8 for weekly): must-have first, then relevance plus quality. One `radar.digest` message
  numbers them (title, source, summary, link) with `👍 n` / `👎 n` buttons; Telegram lays more than five buttons
  four to a row. Each run is recorded in `rdr007`, an empty one too, so a slot never sends twice and an empty
  digest sends nothing.
  Items of the same story are one entry, listing its sources.
- **Briefing (R4).** With the radar's briefing on, every day at the digest time (even when the digest is weekly or
  off) the AI reads the day's best entries (up to 30, by story) and writes 5 to 10 points with `[n]` references,
  sent as `radar.briefing` with the numbered links. It is recorded in `rdr007` as `briefing`; a failed AI call
  spends the day's briefing. Needs both `radar.ai` and `radar.digest`.
- **Discovery (R5).** With `discoveryShare` (0–50 %) and the AI on, that share of the digest's slots goes to items
  scored up to 20 points under the radar's minimum relevance, best first; they are marked `discovery` and shown with 🔭.
- **Buttons.** A tap comes back as `InboundInteractionReceived`; the handler sets the item's feedback, which the
  next relevance call learns from.
- **Preview.** `POST radars/{id}/digest/preview` returns what the digest would send now, marking nothing.
- **Retention.** Once a day: radar items older than `RetentionDays` leave unless saved or with feedback, items no
  radar holds go with them, and full texts older than `ContentRetentionDays` are dropped.

## Links (R5)

- **Releases.** `GET items?releases=true` (the feed's Releases view) keeps `github-releases` items and items the AI
  tagged `release`, across radars.
- **Save to Notes.** `POST items/{id}/notes` sends title, link and summary to Notes' capture (`INoteCapture`, the same
  inbox the Assistant writes to) and saves the item. The radar item id is the capture id, so a second save writes
  nothing new. From that page, Study can turn it into cards.
- **YouTube subscriptions.** `POST radars/{id}/import/youtube` (`accountId`, `delivery`) reads
  `subscriptions?mine=true` with a Google account of Integrations that has `youtube.readonly`, and follows each channel
  not followed yet; the fetch job reads them on its next tick. The Sources screen asks for the scope through the usual
  "grant access" of the account picker. Setup: the YouTube Data API enabled in the Google Cloud project, and
  `youtube.readonly` allowed on its OAuth consent screen.

## Data

| Table | Holds |
|---|---|
| `rdr001_radar` | Name, icon, color, position, interest profile, must-have and blocked words (≤30 each), AI thresholds, digest settings, stories, briefing, discovery share, archived at |
| `rdr002_source` | Radar (deleted with it), plugin, name, icon, config (jsonb), filters (jsonb), delivery (`now`, `digest`, `feed`), interval (15–1440 min), status (`active`, `paused`, `failing`), fetch state, last fetch, last error, failures, first fetch |
| `rdr003_topic` | Radar (deleted with it), query (≤200), language, plugins, filters, delivery, interval (60–1440 min), status, state per plugin, last fetch, last error, failures |
| `rdr004_item` | Per user and canonical URL hash (unique): plugin, URL, title, author, published at, excerpt, content, thumbnail, extra (duration, short, live, points, comments, language) |
| `rdr005_radar_item` | Radar and item (unique pair), source or topic (set null when removed), story, status (`new`, `filtered`, `scored`, `failed`), filter reason, must-have, relevance, quality, summary, reasons, tags, feedback (`up`, `down`), saved, read at, attempts, scored at, quality at, notified at, digested at |
| `rdr006_story` | A news story of a radar (deleted with it): title, first and last seen, item count |
| `rdr007_delivery` | A digest or briefing a radar ran: user, radar (deleted with it), kind (`digest`, `briefing`), sent at, the radar items sent, correlation id |

Deleting a radar archives it and pauses its sources. Unfollowing a source deletes it; its items stay.

## API

Base `/api/v1/radar`: `GET plugins`; `GET|POST radars`, `PUT|DELETE radars/{id}`; `GET sources?radarId`,
`POST sources/resolve`, `POST sources`, `PUT|DELETE sources/{id}`, `POST sources/{id}/fetch`;
`GET items` (`radarId`, `sourceId`, `unread`, `saved`, `showHidden`, `skip`, `take` ≤ 100) and
`PATCH items/{id}` (`feedback` `up|down|none`, `saved`, `read`); `POST radars/{id}/digest/preview`;
`GET topics?radarId`, `POST topics`, `PUT|DELETE topics/{id}`; `POST items/{id}/notes`; `POST radars/{id}/import/youtube`. Feed items carry `topicId` and `storyId`.

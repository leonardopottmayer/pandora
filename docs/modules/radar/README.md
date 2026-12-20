# Radar Module

> News and posts from the sources the user follows, in themed feeds, inside the Pandora modular monolith.
> **Language:** English is the primary documentation. 🇧🇷 [Versão em português](pt-BR/README.md).
>
> **Status: R1 and R2 built.** R1: radars, the follow plugins (`rss`, `youtube`, `medium`, `github-releases`,
> `reddit`), resolve, the fetch job, dedupe, the cheap filter, the feed, sources and settings screens, MCP.
> R2: AI relevance in batches, full text and quality (anti-clickbait), summaries, reasons and tags, 👍/👎 as
> examples, interest profile and thresholds, daily limits.
> See the [project](../../projects/2026-12-20-radar-module/README.md) and its [spec](../../projects/2026-12-20-radar-module/spec.md).

A **radar** is a themed feed (Tech, News...). A radar follows **sources**; each source belongs to a
**plugin** that knows how to turn an address into a feed and how to read it. What a fetch brings is an
**item** (stored once per user, by its canonical URL) linked to each radar that got it (**radar item**:
the feed card, with its marks). New items pass a **cheap filter** (Shorts, lives, duration, language,
blocked words) and must-have words mark them.

## Quick facts

- **Backend:** `Pottmayer.Pandora.Modules.Radar.*` (Abstractions, Domain, Application, Persistence,
  Infrastructure, Presentation), schema `radar`, tables `rdr001`, `rdr002`, `rdr004`, `rdr005`. No outbox
  and no events yet. Infrastructure holds the plugins, the page reader and the jobs (`RadarFetchBackgroundService`,
  `RadarScoreBackgroundService`, both on `RadarTickService`).
- **AI boundary:** `ITextCompletion` (`Assistant.Abstractions`, the user's own Assistant profile). Only titles,
  excerpts, the radar's profile, the titles of 👍/👎 items and an item's text (cut to `MaxContentChars`) go to the model.
- **Frontend:** `client-web/src/modules/radar` — Feed (`/radar`, `/radar/{radarId}`), Sources
  (`/radar/{radarId}/sources`, with the follow dialog) and Settings (`/radar/{radarId}/settings`).
- **Permissions:** CRUD on `radar.radars` and `radar.sources`, plus `radar.items.read|update`, under the
  `radar` feature flag (with `radar.ai` and `radar.digest` defined for later steps). Members get `radar.*`.
- **Config:** `Pandora:Radar` (`RadarOptions`): retention days, the YouTube API key (used from R4), the
  AI limits (`Ai`) and the optional Reddit app. Nothing is required for R1.
- **MCP:** `radar_list_radars`, `radar_create_radar`, `radar_update_radar`, `radar_delete_radar`,
  `radar_list_plugins`, `radar_list_sources`, `radar_follow` (takes an address and guesses the plugin),
  `radar_update_source`, `radar_unfollow`, `radar_fetch_source`, `radar_list_items`, `radar_set_feedback`,
  `radar_save_item`; guide topic `radar`.

## Plugins

`IRadarPlugin` (Domain) is the extension point: a key, the fields of its follow form, `Recognizes` (does a
pasted address look like mine), `ResolveAsync` (address → config, name, icon) and `FetchAsync` (config and
the last state → items and the new state). A new plugin is one class registered with `AddHttpClient`.

| Plugin | Follow field | Reads | Notes |
|---|---|---|---|
| `rss` | Site or feed address | RSS 2.0, RDF, Atom | A web page is searched for its `<link rel="alternate">` feed, else tried at `feed/`, `rss.xml`, `atom.xml`... |
| `youtube` | Channel link or `@handle` | The channel's Atom feed | Shorts and lives come from the `UUSH`/`UULV` playlist feeds, so they are marked without the Data API |
| `medium` | `@user`, `tag/x`, publication or `user.medium.com` | Medium's feeds | The body comes as plain text |
| `github-releases` | `owner/repo` | `releases.atom` | Name `owner/repo`, owner avatar as icon |
| `reddit` | `r/name` and minimum score | `hot.json` | JSON, not RSS, because only it has the score; stickied posts are skipped. Reddit blocks anonymous reads from many hosts (403): set `Pandora:Radar:Reddit:ClientId` and `ClientSecret` (an app from reddit.com/prefs/apps) to read through `oauth.reddit.com` |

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
9. **Limits and failures.** Per user per UTC day: `MaxRelevanceItemsPerDay` (400) and `MaxQualityItemsPerDay`
   (120); above them items wait. A failed call (no Assistant profile, unreadable answer) is retried once; a new
   item then becomes `failed` and shows unscored. With the `radar.ai` flag off nothing is scored.

## Data

| Table | Holds |
|---|---|
| `rdr001_radar` | Name, icon, color, position, interest profile, must-have and blocked words (≤30 each), AI thresholds, digest settings, stories, briefing, discovery share, archived at |
| `rdr002_source` | Radar (deleted with it), plugin, name, icon, config (jsonb), filters (jsonb), delivery (`now`, `digest`, `feed`), interval (15–1440 min), status (`active`, `paused`, `failing`), fetch state, last fetch, last error, failures, first fetch |
| `rdr004_item` | Per user and canonical URL hash (unique): plugin, URL, title, author, published at, excerpt, content, thumbnail, extra (duration, short, live, points, comments, language) |
| `rdr005_radar_item` | Radar and item (unique pair), source (set null when unfollowed), status (`new`, `filtered`, `scored`, `failed`), filter reason, must-have, relevance, quality, summary, reasons, tags, feedback (`up`, `down`), saved, read at, attempts, scored at, quality at |

Deleting a radar archives it and pauses its sources. Unfollowing a source deletes it; its items stay.

## API

Base `/api/v1/radar`: `GET plugins`; `GET|POST radars`, `PUT|DELETE radars/{id}`; `GET sources?radarId`,
`POST sources/resolve`, `POST sources`, `PUT|DELETE sources/{id}`, `POST sources/{id}/fetch`;
`GET items` (`radarId`, `sourceId`, `unread`, `saved`, `showHidden`, `skip`, `take` ≤ 100) and
`PATCH items/{id}` (`feedback` `up|down|none`, `saved`, `read`).

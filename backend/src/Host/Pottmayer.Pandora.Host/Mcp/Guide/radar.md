# Radar: feeds the user follows

A **radar** is a themed feed (Tech, News...). Each radar follows **sources**, and every source belongs to
one plugin: `youtube`, `medium`, `github-releases`, `reddit`, `hacker-news` or `rss` (any site with a feed).
A radar can also run **topics**: searches on `google-news`, `hacker-news`, `reddit` or `youtube`.

## Following

- `radar_list_radars` first; create one with `radar_create_radar` if the user has none for the theme.
- `radar_follow` takes what the user would paste (a channel link, `@handle`, `owner/repo`, `r/dotnet`,
  a blog address) and guesses the plugin; pass `plugin` when it is ambiguous. It fetches once, so new
  items show up right away. Only items from the last day come in on the first fetch: the archive is skipped.
- `delivery`: `now` (a notification per item), `digest` (in the radar's summary) or `feed` (only on the screen).
- `intervalMinutes` is between 15 and 1440. `noShorts` and `noLives` only matter for YouTube.

## Topics

- `radar_create_topic` takes a `query` (as typed in the site's search), `plugins` (only those whose
  `canSearch` is true in `radar_list_plugins`), an optional `language` (`pt` reads Google News Brazil),
  `delivery` and `intervalMinutes` (60–1440, default 180). Use a topic for news on a subject; follow a source
  for a site or channel. `youtube` needs the server's YouTube API key and is limited to a daily number of searches (80 by default).
- Items found by a topic carry `topicId`, and the topic's query as `sourceName`.

## Reading

- `radar_list_items` lists newest first; `radarId`, `sourceId`, `unread` and `saved` narrow it.
  Items the filter hid (shorts, blocked words...) come only with `showHidden`, with `filterReason` set.
- `radar_set_feedback` (`up`, `down`, `none`) teaches the radar what the user likes; `radar_save_item`
  keeps an item for later. The same article followed in two radars is one item with two entries.

## Scores

With AI on, each item gets `relevance` (0–100, against the radar's `interestProfile` and the user's 👍/👎),
a `summary`, a `reason` and `tags`; relevant ones also get `quality` (0–100) and `qualityReason`
(clickbait, filler, AI slop, paywall score low). The feed hides items under the radar's `minRelevance` or
`minQuality`; `showHidden` brings them. To tune a radar, change its `interestProfile` and thresholds with
`radar_update_radar`, and give feedback on items.
With `groupStories`, the same news from several sources gets one `storyId`; show it once. With `briefing`,
the radar also sends a daily briefing (5–10 points) at `digestTime` on `radar.briefing`.

## Delivery

A source's `delivery` decides how its items reach the user: `now` (a notification each, once it passes the
thresholds), `digest` (in the radar's digest: `digestFrequency`, `digestTime`, `digestWeekday`,
`digestMaxItems`) or `feed` (no notification). `radar_preview_digest` shows what the digest would send now.
A story counts once. The user picks the channels of `radar.now`, `radar.digest` and `radar.briefing` in the
notification preferences.

## Links

- `radar_list_items` with `releasesOnly` lists releases (GitHub releases and items tagged `release`).
- `radar_save_to_notes` puts an item in the Notes inbox and saves it; from there Study can make cards.
- `radar_import_youtube_subscriptions` follows the channels a Google account subscribes to. The account
  (`integrations_list_accounts`) needs the `youtube.readonly` scope; if it lacks it, send the user to the radar's
  Sources screen, "Import YouTube", which asks for it.
- With `discoveryShare` above 0, part of the digest goes to items just under the relevance bar (`discovery`).

## Failures

A source that fails five times in a row is paused with `lastError` set. Fix the address with
`radar_update_source` or resume it with `paused: false`.

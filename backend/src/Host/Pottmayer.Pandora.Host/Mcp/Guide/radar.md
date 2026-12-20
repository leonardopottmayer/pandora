# Radar: feeds the user follows

A **radar** is a themed feed (Tech, News...). Each radar follows **sources**, and every source belongs to
one plugin: `youtube`, `medium`, `github-releases`, `reddit` or `rss` (any site with a feed).

## Following

- `radar_list_radars` first; create one with `radar_create_radar` if the user has none for the theme.
- `radar_follow` takes what the user would paste (a channel link, `@handle`, `owner/repo`, `r/dotnet`,
  a blog address) and guesses the plugin; pass `plugin` when it is ambiguous. It fetches once, so new
  items show up right away. Only items from the last day come in on the first fetch: the archive is skipped.
- `delivery`: `now` (a notification per item), `digest` (in the radar's summary) or `feed` (only on the screen).
- `intervalMinutes` is between 15 and 1440. `noShorts` and `noLives` only matter for YouTube.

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

## Failures

A source that fails five times in a row is paused with `lastError` set. Fix the address with
`radar_update_source` or resume it with `paused: false`.

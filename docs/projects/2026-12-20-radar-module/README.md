# Radar module

[Projects](../README.md) · [Português](README.pt-BR.md) · [Spec](spec.md)

> **Status:** in progress: R1 and R2 built. Replaces the 2026-11-07 product plan (removed; in git history). The stable description is the [module README](../../modules/radar/README.md).

## Goal

Bring to the user what is worth reading or watching (tech releases, Medium posts without clickbait, new
videos from followed channels, the news) without manual curation: radars with followed sources and
search topics, an AI that scores relevance and quality, and delivery right away, in a digest or only
in the feed.

## Decisions

- **Content to read only**; the plugin contract has an output kind so an API/metric plugin can come later (D1).
- **Several radars**, each with its own sources, topics, interest profile and digest (D2).
- **Two AI steps**: relevance from title and excerpt; full text and a quality (anti-slop) score only for relevant items (D3).
- **Tech end to end first**, then topics and news (D4).
- **YouTube search with one Pandora API key**; subscriptions import through Integrations OAuth later (D5).

## Steps

| Step | What | State |
|---|---|---|
| R1 | Radars, follow plugins, fetch, dedupe, cheap filter, feed and sources screens | done |
| R2 | Relevance, full text, quality, feedback, limits | done |
| R3 | Delivery modes, instant notices, digest per radar, Telegram buttons | planned |
| R4 | Topics and search plugins, news sites, stories, daily briefing | planned |
| R5 | Discovery, suggested sources, Releases view, Notes/Study links, newsletters, YouTube subscriptions | planned |

## Outcome

Filled when done.

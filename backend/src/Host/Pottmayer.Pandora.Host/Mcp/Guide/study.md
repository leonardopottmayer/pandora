# Study

## The model

topic → **sources** (Notes folders or pages it studies) and **cards** → **reviews** (every answer, append-only).

- `study_create_topic`, then `study_add_source` with a Notes folder or page id (`notes_list_folders`,
  `notes_list_pages`). A folder covers the pages added to it later. Notes owns the pages: create and edit
  them with the `notes_*` tools.
- A topic reviews with one method (`study_get_catalog` lists them; `fsrs` by default). Changing it on
  `study_update_topic` rebuilds every card's schedule from its review log; nothing is lost.

## Cards

`study_create_card` with a `kind` and its `content`:

| kind | content | grader by default |
|---|---|---|
| `basic` | `{ "front": "...", "back": "..." }` | `self` |
| `multiple-choice` | `{ "question": "...", "options": ["...", "..."], "correct": [0], "explanation": "..." }` | `exact` |
| `short-answer` | `{ "question": "...", "answer": "...", "accept": ["other spelling"] }` | `ai` |
| `explain` | `{ "prompt": "...", "keyPoints": ["...", "..."] }` | `ai` |

- `correct` holds option indexes (from 0); more than one makes it a "pick all that apply" card.
- Text is plain with light markdown (code spans and blocks, lists).
- A new card is due at once. `study_set_card_status`: `suspended` leaves the reviews for now,
  `archived` keeps it without ever showing it.

## Generating cards from pages

- `study_list_sources` gives each source's pages with `changed`: true when the page was edited after cards
  were last generated from it or it was marked as seen.
- `study_generate_cards` with a page id, the kinds and about how many cards: the user's Assistant writes
  them as **drafts** (`status: draft`), which never enter the reviews. Show them to the user, then
  `study_accept_drafts` the ones they keep and `study_discard_drafts` the rest. Edit a draft with
  `study_update_card` before accepting it.
- Generating marks the page as seen; `study_mark_pages_seen` does it without generating.
- When you can read the page yourself (`notes_get_page`), you may write the cards with
  `study_create_card` instead; they are active at once.

## Reviewing with the user

1. `study_get_today`: the session in order. Each card has a `prompt` (never the answer), `kind` and
   `grader`. Ask the user the prompt.
2. `study_check_answer` with what the user answered (multiple-choice: the option indexes, `"0,2"`;
   basic: nothing). It returns a `suggestedRating` (or null), `feedback` and the whole card. Show the
   answer and the feedback. The `ai` grader (short answer and explain) asks the user's Assistant; a short
   answer that matches exactly is `good` without asking. `graderFailed: true` means the Assistant is off
   or failed: the user rates alone.
3. The user confirms a rating: `again` (forgot), `hard`, `good`, `easy`. `study_answer_card` stores
   it with the `suggestedRating` and `feedback`; the next due date comes back. Never pick the rating
   for the user. After `again`, `study_get_card_source` gives the blocks the card comes from (empty
   for a card written by hand) and its page: go over them with the user.
4. `study_undo_review` with the review id undoes the card's last answer.

`again` brings the card back in 10 minutes, within the same session; the other ratings move it by days.

## Settings and the daily reminder

`study_get_settings` / `study_update_settings`: the daily reminder (on or off, local time "HH:mm" in the
user's time zone) and the limits a topic created without its own starts with. The reminder says how many
cards today's session has, once a day, through the user's channels (category `study.reminder` in
`channels_list_preferences`); on a day with nothing to review it does not go out.

## The topic tree and what to study next

Topics form a tree: `parentId` in `study_create_topic` / `study_update_topic` (omitting it in an update
moves the topic to the top). `study_list_topics` gives each topic's `parentId` and `mastered` (cards whose
interval reached 21 days); a topic with no cards is a gap still to study. When the user asks what to study
next, call `study_suggest_topics` (with `parentId` for subtopics of one topic), show the suggestions and
create only what the user picks; `study_write_starter_page` then drafts a first page in Notes for it and
adds it to the topic's sources.

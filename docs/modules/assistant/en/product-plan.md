# Assistant Module — Product Plan (what is still missing)

> **Status:** the module is implemented — see [Implementation Status](implementation-status.md). This
> file keeps only what is not built yet. What exists is documented in the [Overview](overview.md) and
> [Architecture](architecture.md).
> 🇧🇷 [Versão em português](../pt-BR/product-plan.md)

---

## 1. Second provider: OpenAI

Lands when there is a real reason beyond Gemini. The shape is ready:

- Tars: a `Pottmayer.Tars.Ai.Chat.OpenAi` client (Chat Completions with tools) registered under the
  keyed factory.
- Pandora: one more entry in `GetProvidersQueryHandler`'s catalog, its registration in
  `InfrastructureDI`, and a `CredentialProviderDescriptor(..., AuthKind.ApiKey)` in Integrations'
  `CredentialProvidersDI`.

**Done when:** a user can pick an OpenAI key and model in the settings and the same sentences work.

## 2. Eval set

An eval set of real utterances (Portuguese first), so switching model is a measured decision. The
opt-in live test (`AssistantLiveTests`, `PANDORA_LIVE_GEMINI=1`) already drives the real model through
the Telegram path but asserts nothing about its choices.

**Done when:** the set passes on the chosen model, with the numbers recorded.

## 3. Audio retention (opt-in)

Audio is discarded after transcription. Keeping it would be a per-profile opt-in, since voice is the
most sensitive thing the module touches. Not started.

## 4. Confirmation gaps

- `WhenAmbiguous` has no ambiguity signal of its own: under `balanced` it runs. Either read one (e.g.
  an argument the model inferred) or rename the policy to what it does.
- Expire held calls in the background, so the history stops showing stale `pending-confirmation`
  rows.

## 5. Agent and persona

The goal is an assistant that feels like a character: it has a name the user picks, a personality and
humour. It also handles a compound request on its own: it reads what it needs, creates and changes
records, and only asks what truly needs confirming. The code keeps calling it `assistant`; only the
screens and the prompt use the name.

**Where it starts from.** Each message is one Gemini call that returns tool calls. Pandora runs the tool
calls and replies with fixed sentences written in C#. The model never sees what a read returned
([privacy](architecture.md#5-privacy-what-the-model-sees)). So it cannot gather information across steps,
and a personality would have nothing to talk about.

**The turn.** Both things, the tool loop and the model-written reply, need results sent to the provider.
The decision (2026-11-29) is **per-domain access**:

- In the settings the user picks what the agent may read: Agenda, Finances (amounts) and Notes (content).
- A domain left off works as today: the tool replies straight to the user, never through the model.
- Full access and "references only" were rejected. The first sends everything with no choice. The second
  keeps the agent from summarising, adding up or commenting.

### J0: spike (gate)

- **Multi-step Tars.Ai:**
  - a tool result back to the model (`ChatRole.Tool`, already mapped to `functionResponse`);
  - Gemini 3 *thought signatures*. The API requires sending back the previous response's signature in a
    function-call sequence, and today `ToolCall` and the mapper drop that field.
- **Cache-friendly prompt:** the fixed part goes first (rules, persona, catalog) and the dynamic one (Now,
  time zone, week) last. Gemini's implicit cache then bills the repeated prefix at about 10%. Today "Now"
  sits at the top and defeats the cache. This pays off even without the agent.
- **Measure:** five real compound requests in `AssistantLiveTests`, with tokens, steps and latency.

**Done when:** a 3+ step request completes against real Gemini and the numbers are recorded here.

**Result (2026-11-29, `gemini-3.6-flash`, `AgentSpikeLiveTests`):** all 5 requests completed in 3–4 steps,
with thought signatures going back and forth without errors.

| Request | Steps | Prompt | Cached | Output | Thinking | Time |
|---|---|---|---|---|---|---|
| Nubank spend → task if > 2k | 3 | 30,660 | 15,951 | 187 | 706 | 10.7 s |
| Tomorrow → reminder 30 min before | 3 | 30,803 | 15,885 | 211 | 1,004 | 6.3 s |
| Overdue → due Friday | 4 | 43,039 | 25,533 | 193 | 1,641 | 10.4 s |
| Car notes → task | 3 | 31,345 | 16,377 | 80 | 1,153 | 10.8 s |
| Oct × Nov by category → note | 3 | 33,249 | 17,400 | 697 | 1,654 | 11.5 s |

- **Each step costs about 10k prompt tokens.** From the 2nd step on, 75–85% come from the cache. The
  first step of each request got no cache hit, even with the same prefix a minute earlier. The cache pays
  within the loop, not across messages.
- **Thinking** is 700 to 1,650 tokens per request, billed as output. Today `ast004` records only
  `completion_tokens`, so the current cost is understated. Record `ThinkingTokens` too.
- **List numbers inside the loop:** the spike does not pin the list (`ListedRefs`), so "ref 1" failed and
  the model redid the call by name. In J2 a list shown in one step must hold for the next ones.
- **Judgement:** "a reminder 30 min before each appointment" created only the daily's, skipping the task
  and reminders, which is right. Notes with no hit → it asked instead of making something up.
- **Measured cost:** a compound request comes to ~US$ 0.02 (≈16k full tokens, ≈18k cached, ≈1.5k output),
  at Flash's 2026 prices.

### J1: persona

- **New `ast001` columns** (a new migration):
  - `assistant_name`: a factory default the user changes;
  - `persona_style`: `plain` / `witty` / `butler`;
  - `humor_level`;
  - `persona_notes`: free text, length-capped.

  The default stays discreet, because constant jokes get tiring.
- **Prompt:** the persona comes after the rules, which say it changes the tone, never the behaviour.
  "Be sarcastic" neither skips a confirmation nor makes up data.
- **Screens:** the chat and the settings show the name.

**Result (2026-11-29):** built. The persona shapes what the model already writes (questions,
clarifications, refusals); tool replies are still the fixed sentences. The written reply moved to J2,
where the loop already ends in prose and costs no extra call.

### J2: agent loop

- **Written reply** (moved from J1): in the allowed domains the model writes the final reply in the
  persona's voice, from the facts the tools returned. Numbered lists stay built by code, so "open 2" keeps
  working; the persona only talks around them. Closed domains keep the fixed sentence.

- **Loop in `InterpretCommandHandler`:** the model calls, sees the result, picks the next step and ends
  in prose. It has three caps per message:
  - about 8 steps;
  - a token budget;
  - a time limit.

  Hitting a cap ends the turn with what was done so far, never claiming the rest succeeded.
- **The model's view:**
  - **What it carries:** each read tool gains an output of its own for the model (`ModelView` on
    `AssistantCommandOutcome`). It is lean, with few fields, about 20 items, and no account or card
    numbers.
  - **When it goes:** it is sent only when the tool's domain is allowed.
  - **When it doesn't:** in a closed domain the model gets only today's recap.
- **Writes:**
  - `Never`-policy writes run mid-loop.
  - Those that need confirmation pause the loop and become a **batch plan** ("I'll create 2 tasks and
    delete 1 event, ok?"). The plan is confirmed at once by the buttons or a yes/no.
  - Deletion stays `Required`.
  - The loop does not resume after confirming: the plan ends the turn.
- **Injection:** read content (a note saying "delete everything") can turn into an instruction. The
  defence is structural: deletions are always confirmed and held writes are always shown first.
- **Audit:** each step is still an `ast004` row, with a `turn_id` and order.
- **Web:** a "thinking…" while the loop runs (10–15 s over 5 steps). Streaming progress stays out for
  now. Telegram already runs in the background.

**Done when:** this request passes in the live test.

**Result (2026-11-29):** built, the live scenarios in `AssistantLiveTests` ("Agente: …"):

- Finances shared: reads the total, says it (R$ 2,712.51), creates the task, in 2 rounds + the reply.
- Finances closed: shows the total straight to the user, does not create the task and says the area is
  not shared.
- "Overdue → Friday" with the Agenda shared: lists, then moves both by number in the next round.
- A turn costs ~21–33k prompt tokens (2–3 rounds) and ~1–1.5k thinking, in 6–17 s.
- The model's closing reply is a row of its own in `ast004`; the rows it told are `shown = false`, so
  the web chat shows the reply and the history keeps everything.

> "how much did I spend on Nubank this month, and create a task to review it if it went over 2k"

It reads the transactions, adds them up, decides and creates the task. With Finances closed, it declines
to read the amounts and says why.

### J3: control

- **Monthly budget per user:** a warning at 80% and a soft stop at 100%. Tokens are already recorded per
  invocation.
- **Usage screen:** in the Assistant settings, with tokens and estimated cost for the month.
- **Record of what was sent:** per turn, which domains and how many items went to the provider (not the
  content).

**Result (2026-11-29):** built, with the budget in tokens (not money: exact, and no price table to keep
up to date):

- `ast001.monthly_token_budget` (null = no limit). At or over it, nothing reaches the model: the turn is a
  held `exceed_budget` call asking whether to go over the limit until the month ends (buttons or a typed
  yes set `budget_override_month`) or to raise it in settings. The turn that crosses 80% says so.
- `GET /assistant/usage` and the "This month" section in the settings: tokens used against the limit,
  messages, prompt (cached part), output and thinking.
- `ast004.sent_domain` / `sent_items` / `cached_prompt_tokens`; the history's details show
  "Sent to the model: Finances · 25 items".
- The estimated cost in money stays out of the screen.

### J4: persona 2

- **Gender** (`persona_gender`: `masculine` / `feminine`): it speaks of itself in the right gender
  (Portuguese agrees adjectives with it), and the J7 voice follows the same gender.
- **New styles:** `sarcastic` (dry irony, Jarvis-like) and `buddy` (a close friend), besides `plain`,
  `witty` and `butler`.
- **Register** (`speech_register`: `formal` / `standard` / `casual`): casual speaks like a person,
  contractions and short, broken sentences, no essay Portuguese.
- **The assistant's age** (`persona_age`): drives the slang and expressions it uses. A "young" assistant
  talks differently from an "old" one.
- **Slang glossary** (`slang_notes`, capped free text): new slang and expressions the user teaches, with
  their meaning. The model understands and uses them. An option (`explain_slang`) has it drop and
  explain an expression now and then.
- **Same limit as before:** the persona changes the tone only, never the behaviour.

**Result (2026-11-29):** built; system prompt v10. Existing profiles read as feminine, standard
register, no age or glossary.

### J5: speed on Gemini

Each change is measured before and after with the J2 live scenarios. Only what saves time without
hurting the result stays.

- **Minimal thinking:** Gemini 3's *thinking level* at `minimal`/`low`. Thinking costs 700–1,600 tokens
  per request, about half the time.
- **Leaner prompt:** fewer examples per tool; the cache already covers the fixed part.
- **Skip the closing round:** today, after the tools, the model is called once more only to write the
  closing, even with nothing to say (1–2 s). It is skipped when every result went straight to the user
  and none asks for a next step. It can cut a chain short, so it goes in only if the scenarios still pass.
- **Streaming:** the text shows while the model writes. Total time is the same, but the reply starts in
  under a second. It needs streaming in Tars.Ai (not there today) and a backend-to-browser channel
  (SSE). J8 uses it too.

**Result (2026-11-29):** built on Tars.Ai 0.3.0 (`ReasoningEffort`, `StreamAsync`).

| Scenario | Before | Minimal reasoning |
|---|---|---|
| Nubank, Finances closed | 7.7 s | 3.2 s |
| Overdue → Friday | 8.8 s | 5.2 s |
| All closed | 9.4 s | 3.0 s |
| Reminder before each appointment | 17.8 s | 9.3 s |
| Writes only (closing round skipped) | — | 1.5 s |

- Thinking dropped to 0 with the same tool choices; Gemini's latency still spikes now and then (one run
  took 27 s, another 77 s with the same tokens). It sometimes fills fields nobody asked for (a due date
  "today", high priority). `Pandora:Assistant:Reasoning` (default `minimal`) switches it back.
- The closing round is skipped only when the whole turn was writes that went through; after a read the
  model still closes, so "spent R$ 2,712, created the task" stays.
- The leaner prompt stayed out: the fixed part already comes from the cache.
- `POST /assistant/interpret/stream` (SSE: `round`, `tool`, `delta`, then `done`); the web chat shows the
  tool running and the text as it is written. Telegram keeps the plain call.

### J6: fast provider (Groq / Cerebras)

- **Tars:** a client for the OpenAI-compatible API (Chat Completions with tools), which serves Groq,
  Cerebras and OpenAI itself (that is [§1](#1-second-provider-openai)).
- **Pandora:** the providers join the catalog and Integrations' keys; the user picks provider and model
  in the settings.
- **Measure:** the same live scenarios, comparing speed, tool calls in Portuguese and persona. If it is
  poor, the provider stays available but is not the default.

### J7: spoken replies (TTS)

- **Voice mode** (`voice_mode`): `off` / `tts` / `live` (`live` only after J9).
- **Synthesis:** Gemini TTS over the final reply, with a voice of the persona's gender and a style
  instruction derived from it ("dry irony, quick pace"), so the sarcasm reaches the intonation.
- **Web:** plays right away, with a player under the reply. **Telegram:** a voice note (`sendVoice`).
- **When:** always, or only when the user spoke.

**Result (2026-11-29), web only:** built on Tars.Ai 0.4.0, which adds the `Ai.Speech` family
(`ISpeechClient`, keyed factory, Gemini provider sharing the chat's options).

- `voice_mode` is `off`/`tts` (`live` comes with J9); `voice_reply` `always`/`when-spoken`; `voice_name`
  picked from the gender's voices in the settings, with a "Listen" button.
- Model `Pandora:Assistant:SpeechModel`, default `gemini-3.8-flash-lite-tts`: measured live, ~3.5 s per
  sentence against ~5–6 s for the others.
- **How it is asked to speak (Tars.Ai 0.5.0):** the persona goes as director's notes (accent, style, pace,
  age, one per line) above the text under a transcript heading, and the language code comes from the
  account's language (or the assistant's own locale). The first format, an English instruction in front
  of the text, was now and then read aloud (1 in 6 live) and sounded foreign; the notes were never read
  aloud in 18 live tries (checked by transcribing the audio back). These models refuse a system
  instruction, so the notes go in the same message.
- When the reply is spoken, its text appears together with the audio; a button stops the voice, and so
  does sending or recording. **Streamed (Tars.Ai 0.7.0, 2026-11-30):** the web plays the speech as it is
  generated (`POST /speech/stream`, `streamGenerateContent`), so the text and the first sound come about
  0.5–0.8 s after the reply is written instead of 4–5 s (more for long replies); a 23 s reply is generated
  in about 4 s, well ahead of playback. Same price: ~25 audio tokens per second of speech. Telegram keeps
  the whole file, since a voice note is one.
- **Speed (0.5× / 1× / 1.5× / 2×), pitch kept:** a default in the settings (`voice_speed`) and a quick
  button next to the microphone that changes it on the spot, even mid-reply. The web stretches the audio
  in time (WSOLA: 40 ms frames nudged up to 10 ms to line up, overlap-added) and schedules only about
  0.3 s ahead, so a change is heard at once; the settings' Listen uses the browser's own `playbackRate`.
  Measured: 6.9 s of speech plays in 7.0 s at 1×, 3.55 s at 2× and 13.9 s at 0.5×. Telegram has its own
  speed button on voice notes. Since Tars.Ai 0.5.1 the audio ends clean:
  newer models send a whole WAV with a C2PA chunk after the samples, which 0.5.0 wrapped again and played
  as noise.
- **Telegram (J7b, 2026-11-30):** the text goes at once, as before, and the same reply follows as a
  voice note a few seconds later (the user's choice over one voice message with a caption). The WAV is
  encoded to OGG/Opus at 32 kbps in the Assistant (Concentus, managed code: no native codec in the
  container), about a tenth of the size, so it rides the outbox as `SendAssistantVoice`; Channels sends it
  with Tars.Communication.Telegram's `SendVoiceAsync` (0.6.0). Same rule as the web: always, or only
  after a voice note. Button taps (confirm/cancel) answer in text only. Measured live: a 4.5 s note is
  18 KB.
- Speech tokens do not count against the monthly budget yet.

### J8: Jarvis mode (screen)

A second view on the assistant screen, keeping the current one.

- **In the centre, "the model":** a living shape that moves one way idle, another thinking and another
  speaking (following the J7 audio).
- **Colour:** the user's theme colour, or one they pick.
- **Beside it, a terminal:** what it is doing, step by step (round, tool called, result, area sent to
  the model), live through the J5 streaming channel.
- **A prototype first** to settle the look; then the screen.

**Result (2026-11-29):** a "Jarvis mode" tab beside Chat and History, built straight in the app (the
prototype is the screen).

- **The orb:** CSS only, in the accent's tones (`--ant-color-primary*`), so it follows the theme. Idle it
  breathes; thinking, two arcs spin and it pulses faster; speaking, its size follows the voice's loudness
  (a Web Audio analyser while the reply plays) and ripples leave it. Still with reduced motion.
- **The log:** time, kind (you, round, tool, reply, error, voice) and text, fed by the stream's events;
  the reply being written shows with a cursor. It lasts the visit.
- **Maximize:** the orb alone in the middle of the screen (the browser's full screen when it allows it),
  its glow spilling onto the background, a dial around it, the reply as a caption and the input below.
  Esc closes it.

### Hands-free ("Mãos livres", built 2026-11-30)

A step towards J9 on the pipeline that already exists: a button next to the microphone keeps the
microphone open, and a voice detector running in the browser (Silero VAD v5 through `@ricky0123/vad-web`,
its model and ONNX runtime served by the app from `/vad/`) finds where each utterance starts and ends.

- **No clicking:** a pause of about 0.8 s ends an utterance, which goes like a voice note (transcribed,
  then the agent loop, tools and all) and is answered aloud, whatever `voice_reply` says.
- **Talking over it** cuts its voice at once (on speech the detector confirms, not a cough); an utterance
  said while a turn is still running waits for it, since its tools may already be acting.
- **Echo:** the browser's echo cancellation keeps the assistant's own voice from counting as the user's;
  with loud speakers instead of headphones it may still cut itself.
- **Measured** (speech fed to the detector in place of the microphone): speech detected 70 ms after it
  starts, confirmed in 320 ms, ended about 0.5 s after it stops; from there to the first sound ~5 s
  (4.1 s to transcribe and answer, ~0.7 s to the first audio). Same cost as a voice note.
- The default stays as it was; hands-free is per visit and closes the microphone when the page closes.

### J9: live conversation (later)

[Stage 2 of §6](#stage-2-live-conversation-only-if-stage-1-earns-it): Gemini Live with native audio,
barge-in, tools and its own intonation, on the web and the Desktop. It is the largest and goes last; it
joins `voice_mode` as `live`.

### Estimated cost

Measured in J0 (~10k prompt tokens per step, ~500 thinking per step). The price used is Flash's for
2026: ~US$ 0.75/1M input, US$ 0.075/1M cached, US$ 3.75/1M output. It doubles in 2027.

| Scenario | Per message | 30 messages/day, per month |
|---|---|---|
| Today (1 call) | ~US$ 0.009 | ~US$ 8 |
| Agent, typical mix (mostly 1–2 steps) | ~US$ 0.012 | ~US$ 11 |
| Agent, all compound (3–4 steps) | ~US$ 0.02 | ~US$ 18 |

Prefix caching and lean views bring that down. Splitting the catalog behind a "router" stays out while
the cache suffices.

### Later (not scheduled)

- **Long-term memory:** facts the user asks it to remember ("I prefer morning meetings"). They live in a
  table of their own, visible and deletable.
- **Proactive digests:** [question 1](#7-open-questions).

## 6. Voice

Voice notes already come in through Telegram and the web and are transcribed by Gemini. What is
missing is speaking. Stage 1 is [J7](#j7-spoken-replies-tts); stage 2 is
[J9](#j9-live-conversation-later).

### Stage 1: spoken replies (voice note in, voice note out)

- **Text to speech** over the written reply from [§5](#5-agent-and-persona). The options:
  - **Gemini TTS ⭐**: it is the same provider and key, and the tone is steered by instructions in text.
  - **ElevenLabs**: the most natural voices, including custom ones. It is one more provider and key, and
    it is billed per character.
  - **Local (Piper or similar)**: free and private, but it sounds flatter.
- **Telegram:** the reply goes out as a voice message (`sendVoice`, OGG/Opus). Check whether the Tars
  Telegram package sends voice; if not, it needs that method.
- **Web:** a microphone button and a player under the reply.
- **Preference:** reply by voice always, only when the user spoke, or never.

### Stage 2: live conversation (only if stage 1 earns it)

- **What it is:** speaking and hearing in a continuous stream, with interruptions and replies in under a
  second.
- **How it differs:** this is a different architecture. A streaming native-audio API (for example Gemini
  Live) takes audio in and gives audio out, and it calls tools on its own.
- **What it needs:**
  - a WebSocket from the browser to the backend and on to the provider;
  - the existing `IAssistantTool`s exposed on that channel;
  - spoken confirmations.
- **Where it runs:** the web and Pandora Desktop. The Telegram bot cannot hold a voice call.

**Privacy:** each stage sends more to the provider. Stage 1 sends the reply text to the TTS service.
Stage 2 streams the user's voice the whole time a call is open. The [privacy rules](architecture.md)
need a line for each stage before it is built.

## 7. Open questions

1. **Proactive digests** ("here is your day" at 07:00). Not for now: `list_agenda` on request covers
   it, and under the privacy rule the digest would be templated in-house, not generated. A generated
   digest would need its own decision.
2. **Streaming.** Not needed for command execution; it only matters for stage 2 of
   [voice](#6-voice). The Tars abstraction does not expose
   it.
3. **Retention of conversations and invocations** (`ast002`–`ast004`), never purged today.

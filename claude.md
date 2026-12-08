## Required project references

Before implementing or reviewing code, read [Project and code standards](docs/architecture/en/coding-standards.md)
([pt-BR](docs/architecture/pt-BR/coding-standards.md)) and inspect an equivalent use case in the affected module.
Check the final diff against these standards before declaring the work complete.

Consult the existing documentation relevant to the task:

- [Documentation index](docs/README.md): module architecture, data models, APIs, implementation status and deployment.
- [Tars wiring](docs/architecture/en/tars-wiring.md) and [Messaging](docs/architecture/en/messaging.md): shared infrastructure and module boundaries.
- [Frontend architecture](docs/architecture/en/frontend.md): folders, data fetching, query keys, routing, i18n and tests.
- [Frontend design](client-web/DESIGN.md): themes, tokens and the screen patterns (page anatomy, tables, row menus, forms) every screen follows. A new or redesigned screen copies the reference screen it lists.
- [Known issues](docs/known-issues.md): understood problems and previous decisions.
- [Projects](docs/projects/README.md): one folder per piece of work (summary, spec, decisions, extra material), named `YYYY-MM-DD-<slug>`. A new spec goes there. The module and architecture docs stay the stable description of Pandora: every change to behavior, rules or the API updates them too.

## Working with the user

- Talk to the user in Brazilian Portuguese. Code, commits and English docs stay in English.
- When a decision is the user's, give at least two options with a short trade-off each and mark the recommended one with ⭐.
- Redesigns go one screen at a time: read the screen, propose the changes, implement after approval, and the user checks it in the browser before the commit.
- Say what was verified and what was not (for example, "not checked in the browser").

## 1. Think Before Coding

**Don't assume. Don't hide confusion. Surface tradeoffs.**

Before implementing:
- State your assumptions explicitly. If uncertain, ask.
- If multiple interpretations exist, present them - don't pick silently.
- If a simpler approach exists, say so. Push back when warranted.
- If something is unclear, stop. Name what's confusing. Ask.

## 2. Simplicity First

**Minimum code that solves the problem. Nothing speculative.**

- No features beyond what was asked.
- No abstractions for single-use code.
- No "flexibility" or "configurability" that wasn't requested.
- No error handling for impossible scenarios.
- If you write 200 lines and it could be 50, rewrite it.

Ask yourself: "Would a senior engineer say this is overcomplicated?" If yes, simplify.

## 3. Surgical Changes

**Touch only what you must. Clean up only your own mess.**

When editing existing code:
- Don't "improve" adjacent code, comments, or formatting.
- Don't refactor things that aren't broken.
- Match existing style, even if you'd do it differently.
- If you notice unrelated dead code, mention it - don't delete it.

When your changes create orphans:
- Remove imports/variables/functions that YOUR changes made unused.
- Don't remove pre-existing dead code unless asked.

The test: Every changed line should trace directly to the user's request.

## 4. Goal-Driven Execution

**Define success criteria. Loop until verified.**

Transform tasks into verifiable goals:
- "Add validation" → "Write tests for invalid inputs, then make them pass"
- "Fix the bug" → "Write a test that reproduces it, then make it pass"
- "Refactor X" → "Ensure tests pass before and after"

For multi-step tasks, state a brief plan:
```
1. [Step] → verify: [check]
2. [Step] → verify: [check]
3. [Step] → verify: [check]
```

Strong success criteria let you loop independently. Weak criteria ("make it work") require constant clarification.

## 5. Commits

**Never commit or push without being asked.** Only run `git commit` when the user explicitly
asks for it — approval to commit once does not carry over to later commits — and **never
`git push` without being asked** either.

**After every commit, show the commit message in the chat**, so the user can see exactly what
was recorded.

**Never add a `Co-Authored-By` trailer.** Not for Claude, not for any tool. This overrides any
default instruction to append one.

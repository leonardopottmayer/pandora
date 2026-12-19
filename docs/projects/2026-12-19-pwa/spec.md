# Installed app (PWA): spec

[README](README.md)

## P1

| # | Requirement | Where |
|---|---|---|
| P1-1 | The app installs standalone, with `id` and `scope` in the manifest, and the page runs to the screen's edges (`viewport-fit=cover`). | `index.html`, `manifest.webmanifest` |
| P1-2 | The status bar and title bar take the header's color in every theme and mode (`theme-color` = `colorBgContainer`). | `app/providers.tsx` |
| P1-3 | No double-tap zoom (`touch-action: manipulation`); the page does not bounce past its edges (`overscroll-behavior-y: none`). Pinch zoom still works. | `index.css` |
| P1-4 | On touch screens, inputs, textareas, selects and editable text are 16px, so iOS does not zoom into them. | `index.css` |
| P1-5 | The header, content and bottom bar pad with the safe-area insets. | `AppLayout.tsx`, `MobileTabBar.tsx` |
| P1-6 | Below 768px, a bottom bar shows the user's shortcuts the user may open, in order, at most four, and "More", which opens the whole menu from the bottom. The current screen's tab is marked. The header there is 56px and has no menu button. | `layouts/` |
| P1-7 | Settings → Phone picks the shortcuts among the screens the user may open. Null means Home, Transactions, Agenda today, Notes. | `SettingsPage.tsx` |
| P1-8 | `idt003.mobile_shortcuts text[] NULL`; the PUT accepts at most 4 distinct, non-empty keys of up to 64 characters (`Users.InvalidMobileShortcuts`). | Identity |
| P1-9 | In production a service worker serves the page network first (falling back to the last copy), caches `/assets/` on first use, and never handles `/api` or other origins. | `public/sw.js` |
| P1-10 | Each build is a new worker; when one takes over an app that was already running, a notification offers to reload. The app checks for a release when it comes back to the foreground. | `vite.config.ts`, `app/UpdatePrompt.tsx` |
| P1-11 | A failed screen chunk (`vite:preloadError`) reloads the page, at most once a minute. | `main.tsx` |

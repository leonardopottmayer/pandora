# Whiteboard icon sets

Path data generated from pinned versions of the packages below (paths rounded to two decimals on their 24-unit grid);
do not edit the JSON files by hand. The backend's system packs (`lucide`, `simple-icons`, `aws`, `azure`, `gcp`,
`kubernetes`) list the same names.

| Set | File | Version | License | Source |
|---|---|---|---|---|
| Lucide (general icons, all 2,181) | `lucide.json` | lucide-static 1.89.0 | ISC | https://lucide.dev, https://github.com/lucide-icons/lucide/blob/main/LICENSE |
| Simple Icons (333 technology logos) | `simple.json` | simple-icons 16.40.0 | CC0 1.0 | https://simpleicons.org, https://github.com/simple-icons/simple-icons/blob/develop/LICENSE.md |
| AWS Architecture Icons (767: service icons at 64 px, light resource icons) | `aws.json` | Icon package 07/31/2026 | AWS terms for architecture icons | https://aws.amazon.com/architecture/icons/ |
| Azure public service icons (644) | `azure.json` | V25 | Microsoft terms of use (in the package) | https://learn.microsoft.com/azure/architecture/icons/ |
| Google Cloud icons (45: product and category icons) | `gcp.json` | core-products-icons + category-icons, 2026-12-11 | Google's terms for its brand icons | https://cloud.google.com/icons |
| Kubernetes resource icons (31, unlabeled) | `kubernetes.json` | kubernetes/community `icons/svg/resources/unlabeled`, 2026-12-11 | CC BY 4.0 | https://github.com/kubernetes/community/tree/master/icons |
| Twemoji (1,892 emoji, the stickers) | `emoji.json` | jdecked/twemoji v17.0.3 `assets/svg` | Graphics CC BY 4.0 (code MIT) | https://github.com/jdecked/twemoji, https://creativecommons.org/licenses/by/4.0/ |

`catalog.json` groups them for the icons panel: the logos in groups made by hand, the general icons in the categories
Lucide's source (tag 1.89.0, `icons/*.json`, inherited categories resolved) gives them, with lucide-static's
`tags.json` as search words.

Simple Icons' drawings are CC0, but the logos are trademarks of their owners: CC0 does not grant any right to the
marks. Using a logo to name a technology in a diagram is the use they are meant for; see
https://github.com/simple-icons/simple-icons/blob/develop/DISCLAIMER.md.

The cloud sets are whole SVG pictures (`{slug: [title, svg]}`), cleaned when generated: no scripts, `foreignObject`,
styles (class rules are copied onto the elements), editor metadata or external links; numbers rounded to two decimals.
`catalog.json`'s `cloud` section groups them by vendor and the vendor's own categories. The vendors' icons are for
drawing architecture diagrams of their services, as their terms describe; they stay the vendors' trademarks.

The emoji are Twemoji's drawings, Copyright Twitter, Inc. and other contributors (graphics licensed under CC BY 4.0);
`emoji.json` keeps those with a name in `emoji-picker-react` 5.1.4's data (MIT), whose English and Portuguese names
and categories fill `catalog.json`'s `emoji` and `emojiWords`. Nothing is fetched from Twemoji at run time.

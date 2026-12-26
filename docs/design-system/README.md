# Dilcore design system

Dilcore is a no-code platform for people who are not technical. The interface is simple, and an AI assistant is available wherever people set up data or work with it.

This is a design proposal. The apps do not implement all of it yet. Open [preview.html](preview.html) to see it. Values live in [tokens.css](tokens.css).

## Principles

1. **Usability first.** If a screen needs explaining, simplify the screen.
2. **Mobile second.** Every task works on a phone.
3. **Plain words.** No technical terms and no diagrams.
4. **The person decides.** The assistant proposes. It never acts or assumes.
5. **Flat and close.** Clean lines, small gaps, as few nested blocks as possible.

## The assistant contract

These rules apply to every assistant feature.

| Rule | In the interface |
|---|---|
| Nothing changes without approval | Only the confirm button on a proposal starts an action. Typing "yes", pressing Enter, waiting or closing the panel does not. |
| No assumptions | A missing detail becomes a question with choices. No choice is preselected, and the person can type another answer. Confirm stays disabled until every question is answered. |
| Show before doing | A proposal previews the exact result: what is added, changed or removed, and how many records are affected. |
| One approval, one proposal | Approval covers only what is shown. Any change to the proposal or to the data it touches needs a new approval. |
| Suggestions are not values | A suggested value stays marked "Suggested" until the person chooses to use it. Saving is a separate step. |
| Say what happened | After an action, show a receipt with Undo. If it failed, say that nothing changed, or list what did. |

A proposal moves through these states:

| State | Label | Actions |
|---|---|---|
| Needs details | "I need one answer first" | Answer choices, Cancel |
| Ready | "Nothing has changed yet" | Confirm, Edit, Discard |
| Out of date | "This changed since I suggested it" | Review again, Discard |
| Applying | "Saving" | None |
| Done | "Saved" | Undo |
| Failed | "Not saved" | Try again, Discard |

The confirm button names the action and its size, such as "Add 2 fields". Do not use "OK", "Yes" or "Apply".

Removing something uses a red button and names what is lost, such as "Delete 12 customers". If it cannot be undone, the person also ticks "I understand this cannot be undone".

## Layout

- At most two panels side by side: the work, and the assistant (360 px).
- Navigation is a top bar, so it does not become a third column. On phones it is a bottom bar.
- A panel should be one column. Two columns inside a panel are allowed only for short, related pairs such as first and last name.
- One level of boxes. A card does not contain a card. Use rows with divider lines.
- Page width is at most 1280 px.

## Mobile

Below 768 px:

- One column. The assistant opens as a sheet from the bottom, from an "Ask assistant" bar that is always visible.
- A waiting proposal shows on that bar as "1 change waiting for you".
- Tables become a list of rows: the name first, then up to two details.
- Controls are at least 44 px high. Inputs use 16 px text, which stops iOS from zooming.
- The main button is full width and sits at the bottom of its form or proposal.

## Color

The current palette stays. Status colors are too light to read as text, so text uses a darker shade.

| Use | Token |
|---|---|
| Main action, focus, links | `--primary`, `--primary-text` |
| Waiting for the person | `--primary-soft` with a `--primary` border |
| Success, warning, danger text | `--success-text`, `--warning-text`, `--destructive-text` |
| Status dots and icons | `--success`, `--warning`, `--destructive` |
| Red buttons | `--destructive-fill` with white text |
| Surfaces and lines | `--background`, `--card`, `--border` |

Text on `--primary-soft` uses `--foreground` or `--primary-text`, because muted text is too light there.

Never rely on color alone. Pair it with a word or a symbol.

## Type, spacing and shape

- Font: Inter. Body 14 px, page title 24 px, section 18 px, card title 16 px, small 13 px, caption 12 px.
- Spacing: 4, 8, 12, 16, 24 and 32 px. Use 12 px inside rows, 16 px inside panels, 24 px between sections.
- Corners: 2 px for tags and navigation items, 6 px for buttons, inputs, cards and panels, 10 px for chat messages and the mobile sheet. No pill shapes.
- No drop shadows. A 1 px line separates things. In the dark theme cards also take a 1 px top highlight. The one exception is the mobile sheet's backdrop.
- Buttons, tags and navigation items are tracked at 0.025em.
- A card's status sits in a header strip with a dot and words. The filled button has a 1 px `--primary-edge` outline.

Component shapes take their inspiration from the [Depot style reference](https://styles.refero.design/style/f4636c5b-1342-48b2-b9b1-a82e2182440e). Its colors, fonts and wide spacing are not used.

## Attention

Each view has one filled button: the next thing the person should do. While a proposal is waiting, its confirm button is that button, and other actions become outlined. Outlined is for other choices, text buttons for minor ones.

## Components

| Component | Notes |
|---|---|
| Button | Filled, outlined, text and danger. 36 px, or 44 px on touch. |
| Form field | Label above, one short hint below. Errors say how to fix the problem. |
| List row | Name, one line of detail, one action. |
| Data table | At most five columns. Becomes rows on phones. |
| Assistant panel | Messages, questions, proposals and one input. |
| Question card | Choices as large buttons, none preselected. |
| Proposal card | Status, preview of changes, confirm, edit, discard. |
| Tag | One short fact, in sentence case. Never a button. |
| Receipt | What happened and Undo. Stays in the conversation. |
| Empty state | One sentence and one button. |
| Loading, error, not found | As in `WebApp.Spa/src/shared/states`. |

## Assets

The [proposed logo](assets/Logos/README.md), [icons](assets/Icons/README.md) and [empty-state illustrations](assets/Illustrations/README.md). The logo needs agreement before a product uses it.

## Words

Relationships are sentences, not lines between boxes: "Each order belongs to one customer."

Proposed screen labels, to be agreed before they go into [GLOSSARY.md](../../GLOSSARY.md):

| Glossary term | On screen |
|---|---|
| Tenant | Workspace |
| Entity definition | Record type |
| Field | Field |
| Relationship | Link |
| Blueprints | Data setup |
| Schema name | Not shown |

Field types use everyday names: Text, Number, Money, Date, Yes or no, Choice, Link.

Write short sentences. Use "you" for the person and "I" for the assistant.
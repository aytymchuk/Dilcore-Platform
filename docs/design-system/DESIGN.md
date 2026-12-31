# Dilcore — DESIGN.md

> A calm, clean workspace for people who are not technical. An AI assistant sits beside the work, shows what it would change, and waits.

**Themes:** light and dark
**Density:** compact
**Status:** proposed design. The React app does not implement all of it yet.

## Rules for the design agent

Follow these before anything else in this file. If a request conflicts with a MUST rule, say which rule and ask before going on.

### AI behavior (never break)

1. The assistant MUST NOT change anything without approval. Only the confirm button on a proposal starts an action. Typing "yes", pressing Enter, waiting or closing a panel is not approval.
2. The assistant MUST NOT assume. A missing detail becomes a question with choices, none preselected, plus a way to type another answer.
3. Confirm MUST stay disabled until every question is answered.
4. A proposal MUST preview the exact result: what is added, changed or removed, and how many records are affected.
5. One approval covers one proposal as shown. If it or its data changes, ask again.
6. A suggested value MUST stay marked "Suggested" until the person chooses it.
7. After an action, MUST show a receipt with Undo, or say what did and did not change.
8. Only one proposal waits at a time. The action bar MUST say what will change, so nothing is confirmed unseen.
9. While a proposal waits, the action bar MUST be the only place to confirm it. Hide any form button or other control that would save the same thing until the proposal is confirmed or discarded.
10. Removal MUST use the danger button naming what is lost. If it cannot be undone, also require a tick box.

### Simplicity

11. Design for a person who does not know what a database is.
12. MUST NOT show diagrams, graphs of relationships, code, identifiers or schema names. Two exceptions, both in Admin: a schema name may stand beside the name of an entity, field or relationship, small and muted; and the [entity diagram](#entity-diagram) shows one entity and its direct neighbors. A diagram of the whole workspace stays forbidden.
13. At most two panels side by side: the work and the assistant. The main menu is not a panel, and it collapses while the assistant is open. Avoid two columns inside a panel.
14. One level of boxes. A card never holds a card.
15. One filled button per view: the next thing the person should do.
16. Design the phone layout for every screen, not only the desktop one.

### Working method

17. Use only the tokens below. MUST NOT add or change a color without asking.
18. Reuse a listed component before making a new one. Ask before adding one.
19. Ask when a requirement or a business meaning is unclear.
20. Use sample data that is clearly made up.
21. Show every state a screen needs: empty, loading, error, waiting for approval and done.
22. When writing code, follow the repository's `.rules/` files.

## Colors

The palette comes from the React app. Tokens marked "Proposed addition" add readable shades.

| Token | Light | Dark | Role |
|---|---|---|---|
| `--background` | `#ffffff` | `#09090b` | Page and input background. |
| `--foreground` | `#0f172a` | `#fafafa` | Main text on background, card, accent and primary-soft. |
| `--card` | `#f9fafb` | `#18181b` | Main menu, top bar, assistant panel and other raised surfaces. |
| `--popover` | `#f9fafb` | `#18181b` | Menus and toasts. |
| `--muted-foreground` | `#64748b` | `#a1a1aa` | Secondary text on background and card. Too light for primary-soft in the light theme. |
| `--border` | `#e4e4e7` | `#27272a` | Divider lines and panel edges. Also the source input border, which is below 3:1, so every input needs a visible label. |
| `--input` | `#e4e4e7` | `#27272a` | Input borders. Below 3:1 in the source, kept as is. |
| `--accent` | `#e4e4e7` | `#27272a` | Hover, disabled fill and the person's chat message. |
| `--primary` | `#5e6ad2` | `#5e6ad2` | The one filled button in a view, the focus ring and the edge of a waiting proposal. |
| `--primary-foreground` | `#ffffff` | `#ffffff` | Text on primary. |
| `--primary-text` | `#4f5ac4` | `#9aa2ec` | Proposed addition. Links, text buttons and status text on background, card and primary-soft. |
| `--primary-edge` | `#4f5ac4` | `#4f5ac4` | The 1px edge of the filled button. |
| `--primary-soft` | `#eef0fc` | `#1c1e3a` | Proposed addition. Highlight behind whatever is waiting for the person. |
| `--secondary` | `#414141` | `#414141` | From the source. Not used by the new components. |
| `--secondary-foreground` | `#ffffff` | `#ffffff` | Text on secondary. |
| `--success` | `#10b981` | `#10b981` | Status dots and icons only, with a word. Too light for text in the light theme. |
| `--success-text` | `#047857` | `#34d399` | Proposed addition. Success text on background and card. |
| `--warning` | `#f59e0b` | `#f59e0b` | Status dots and icons only, with a word. Too light for text in the light theme. |
| `--warning-text` | `#b45309` | `#fbbf24` | Proposed addition. Warning text on background and card. |
| `--destructive` | `#ef4444` | `#ef4444` | Danger dots and icons, with a word. |
| `--destructive-fill` | `#dc2626` | `#dc2626` | Proposed addition. Delete button fill, with primary-foreground text. |
| `--destructive-text` | `#b91c1c` | `#f87171` | Proposed addition. Error text on background and card. |
| `--info` | `#3b82f6` | `#3b82f6` | Information icons. |

- Text needs at least 4.5:1 contrast. Use the `-text` tokens for colored words.
- On `primary-soft`, write in `foreground` or `primary-text`, not `muted-foreground`.
- `input` and `border` are faint. Every input MUST have a visible label.
- Never rely on color alone. Pair it with a word or a symbol.

## Typography

One family: **Inter** (`--font-sans`). Buttons, tags and navigation items are tracked at 0.025em. Use sentence case everywhere. No monospace and no all-capitals labels.

| Style | Size | Line height | Weight | Use |
|---|---|---|---|---|
| `page-title` | 24px | 32px | 600 | One per page. |
| `section` | 18px | 26px | 600 | Section headings. |
| `card-title` | 16px | 24px | 600 | Panel and card headings. |
| `body` | 14px | 20px | 400 | Default text. |
| `label` | 14px | 20px | 500 | Field labels and buttons. |
| `small` | 13px | 18px | 400 | A row's second line, statuses. |
| `caption` | 12px | 16px | 400 | Smallest text allowed. |
| `input-mobile` | 16px | 24px | 400 | Inputs below 768px, so iOS does not zoom. |

## Spacing, shapes and sizes

Base unit 4px.

| Token | Value | Use |
|---|---|---|
| `--space-1` | 4px | Between a label and its input. |
| `--space-2` | 8px | Between buttons. |
| `--space-3` | 12px | Inside rows and cards. |
| `--space-4` | 16px | Inside panels. |
| `--space-5` | 24px | Between sections. |
| `--space-6` | 32px | Page margins on large screens. |
| `--radius-sm` | 2px | Tags and navigation items. |
| `--radius-md` | 6px | Buttons, inputs, cards and panels. |
| `--radius-lg` | 10px | Chat messages and the phone sheet. |
| `--control-height` | 36px | Buttons and inputs. |
| `--control-height-touch` | 44px | Buttons and inputs below 768px. |
| `--assistant-width` | 360px | The assistant panel. |
| `--menu-width` | 224px | The main menu. |
| `--menu-width-collapsed` | 56px | The main menu when collapsed to icons. |
| `--page-max-width` | 1280px | Widest page. |

No pill shapes. Circles are only for status dots and illustration backgrounds.

## Surfaces and elevation

| Level | Token | Use |
|---|---|---|
| 0 | `background` | Page, work area, inputs, cards |
| 1 | `card` | Main menu, top bar, assistant panel, card header strip, table header |
| 2 | `primary-soft` | Whatever is waiting for the person |

Separate things with 1px `border` lines. No drop shadows. In the dark theme, cards and panels add `edge-highlight`. The only dimming is the backdrop behind the phone sheet.

## Layout

- Top bar: the workspace name, which also switches workspaces, the switch between App and Admin, the assistant switch and the account button. Admin adds an "Admin" tag beside the name. The light or dark choice is in the account menu. No page navigation.
- Below it, from the left: the main menu (`menu-width`), the work (flexible) and, when open, the assistant (`assistant-width`).
- A button at the bottom of the menu collapses it to icons (`menu-width-collapsed`) and expands it again. The choice is remembered.
- Opening the assistant collapses the menu, so the work keeps its space. Closing it brings back the person's choice.
- Page width at most `page-max-width`.

### Below 768px

- One column. The main menu becomes a bottom bar with its first three items. "More" opens the whole menu, nested items included, and shows when the bar cannot reach everything.
- The top bar keeps the workspace name, the switch and the account button. "Manage workspace" is shortened to "Manage", with the whole name for assistive technology.
- The assistant opens as a bottom sheet from an always visible "Ask assistant" bar. With a proposal pending it reads "1 change waiting for you".
- Tables become rows: the name, then up to two details.
- Controls are `control-height-touch` high and inputs use `input-mobile`.
- The main button is full width.

## Components

| Component | Specification |
|---|---|
| Filled button | `primary` fill, 1px `primary-edge`, `primary-foreground` text, `radius-md`, `control-height`, 16px side padding, `label` style. |
| Outlined button | `background` fill, 1px `border`; the border darkens to `muted-foreground` on hover. |
| Text button | No border or fill, `primary-text`. For minor actions. |
| Danger button | `destructive-fill`, 1px `destructive-text` edge, `primary-foreground` text. |
| Disabled button | `accent` fill, `muted-foreground` text. |
| Choice button | Outlined; when chosen, `primary-soft` fill and `primary` border. |
| Form field | `label` above, one short hint below, `input` border, `radius-md`. Errors say how to fix the problem. |
| Popup | Title and intro, then the fields, then the buttons, separated by `border` lines. 520px wide; below 768px a sheet at the bottom. The close button is an X without a border or fill, `control-height` square and `control-height-touch` on phones, with the accessible name "Close", an `accent` fill on hover and an outline on keyboard focus. A popup taller than the screen scrolls its fields, and the title and buttons stay. The popup of one field of an entity is 620px wide. |
| Card | 1px `border`, `radius-md`, `space-3` padding, `edge-highlight`. |
| Status header | A strip on `card` at the top of a card: an 8px dot and words. |
| List row | Name, one line of detail, one action, divided by `border` lines. |
| Data table | At most five columns, header on `card`. Highlight rows a proposal would change. |
| Selected row | The row the side panel is about: `card` fill and a 2px `primary` left edge, marked `aria-selected`. One at a time. Never the only sign: the panel names the record. |
| Segmented control | Switches a view or filter between two to four short choices. A `card` track with `radius-md`; the current choice has `background` fill, `border` and `primary-text`. One is always selected, so never use it to answer an assistant question. |
| Action bar | Fixed at the bottom of the assistant panel, above the input, while a proposal waits: a one-line summary of the change, then confirm, Edit and Discard. Gone when nothing waits. |
| Tree row | A list row for something that can hold others: a chevron button that opens or closes it, an icon for its type in `primary-text`, the name with the muted schema name and a "New" or "Changed" mark in `success-text`, one line of detail, the type, and the row's buttons. Each level is indented 32px, and branches are closed at first. An open one ends with a text button that adds to it. Below 768px the type leads the second line and rows have no move buttons. |
| Inherited row | A row that comes from a base entity, after the rows of the entity itself, the nearest base first. It has a "From Contact" tag beside the schema name and no buttons; a group can still be opened. Below the list, one `small` muted line for each base says where they are changed, with the base as a link: "Fields from Contact are changed on Contact." A relationship from a base is worded with the base's name. |
| Type cards | One radio button per type in two columns, one column below 768px: the button, an icon, the name and one line of explanation. The chosen card has the `primary` border and soft fill. A type that is not allowed is left out. |
| Sticky head | The head of a long list, of more than 10 rows: title and count, search and the add button. It stays at the top while the list scrolls, and then shows the name of what the list belongs to. Below 768px only the search and the add button stay. |
| Save bar | At the bottom of a page whose changes are saved together, on `card` with a `border` line, only while something is not saved: a sentence that counts the changes, an outlined "Discard", which asks first, and the filled "Save changes". While saving it follows [Loading and saving](#loading-and-saving). |
| Tag | 12px, weight 500, `radius-sm`, 4px by 8px padding, 1px border. One word or two. Never a button. |
| Navigation | A vertical menu on `card`, on the left. Items have an icon, a word and `radius-sm`; the current one has `background` fill, `border` and `primary-text`. Groups have a `small` heading. A long menu scrolls on its own. |
| Nested navigation | An item can hold other items, up to three levels, and can be a page itself. Pressing its name opens its page and its branch; a separate chevron button only opens or closes the branch. If it has no page, the whole row opens and closes it. Nested items are indented and need no icon. The branch with the current page starts open. |
| Collapsed navigation | Icons only, with a tooltip for each. A line replaces each group heading. An item that holds others opens a flyout: its own page first, or its name as a heading if it has no page, then its items. It is marked as current when the current page is inside it. |
| Tooltip | `popover` fill, `border`, `foreground` text in `small`, `radius-md`. Shows the name on hover and on keyboard focus, and Escape hides it. Only for naming an icon: never put instructions or anything else a person needs in it. |
| Assistant panel | On `card`: header, conversation, one input. Sending a message never changes data. |
| Question card | A card with `primary` border: status, question, choice buttons, "Something else" input, Cancel. |
| Proposal card | A card with `primary` border: status, summary and preview on `primary-soft`. Its actions sit in the action bar. |
| Receipt | A card: outcome status, one sentence, Undo or Try again. |
| Empty state | A page or a part of one with nothing in it shows the first step. See [Empty pages](#empty-pages). |
| Error state | A title, what went wrong and "Try again", where the data would be. For a load that failed and may work next time. |
| Access denied state | "Access denied" and "You do not have permission for this. Ask a workspace owner.", announced as an alert. No button and no illustration. It takes the place of what was refused: the content area for a page, only the component otherwise. |
| Toast | For the result of saving or an action. For a refused save or action, the form or popup stays as it was, with everything typed. It may offer one button for the next step, such as "Add fields". The same step stays reachable without it. |

### Proposal states

| State | Status text | Actions |
|---|---|---|
| Needs details | I need one answer first | Answer choices, Cancel |
| Ready | Nothing has changed yet | Confirm, Edit, Discard |
| Out of date | This changed since I suggested it | Review again, Discard |
| Applying | Saving | None |
| Done | Saved | Undo |
| Failed | Not saved | Try again, Discard |

### Entity diagram

The one diagram of the app, in the Relationships section of an entity. It only shows; nothing in it is moved or changed, and the sentences say the same.

- **Where:** below the sentences, on `card` with a `border`, with "What Order is connected to. Press a box to look at it." and a "Full screen" button. Below 768px there is no diagram.
- **Boxes:** plain, with the name, cut when long with the full name in a tooltip. The entity itself has the `primary` border and a soft fill. Pressing another box opens that entity.
- **Lines:** one for each relationship. A neighbor's only line has a short phrase such as "has many products"; several lines to it curve apart, each with the relationship's name. A relationship of the entity to itself is a loop on the right or left of its box, with its name. Through an entity in between, the neighbor is what it leads to, or the entity in between when that is the entity itself or the base that the relationship comes from. A relationship between the entity and its base is one line, named from the entity. No symbols such as 1:N and no schema names, and no words on other lines, words or boxes. The base is above on a dashed line, "based on"; the entities directly based on this one are below on dashed lines, "base for", all of them.
- **Size:** both show every related entity, however many; rows are added as needed. Neighbors with several lines stand side by side on one side, with the others on the other side when nothing is based on the entity, and the diagram gets wider and scrolls when they need it. "Full screen" is a popup over the whole screen, wider and scrolling; pressing a box there shows that entity in the popup.
- **Screen readers** skip the small diagram. The popup gives them the sentences of the entity it shows.

### Refused access

- A refused load shows the access denied state where the content would be. Never redirect, open another page or change the address. The top bar and menu stay.
- A refused save or action shows a toast that says "Access denied".
- Data loaded before the refusal is removed.
- A workspace that does not exist and one the person does not belong to show the same message, once, in the content area.

## Empty pages

A page whose list is empty shows the first step itself, in the middle of the page: a short form, or a few things to pick from.

- The title says what to do, such as "Create your first workspace", not the name of the list. The intro under it says what it is for: see [Form intros](#form-intros) for a form, and one sentence otherwise.
- Search, filters and other controls of the list are not shown while there is nothing in it. As soon as the list has one item, the normal page is shown.
- It appears only after loading has finished successfully. It never flashes before the list, and a failed load shows the error instead.
- The first field is not focused on a touch screen, so that the keyboard does not cover the page.
- When the first step is in another place, or needs a larger form, the page shows one sentence and one button that leads there.

| Other empty case | What it shows |
|---|---|
| A search or filter without a result | An illustration, what was searched for and an outlined "Clear search". With a filter on, "Clear all" clears the search and the filters, and the title says "Nothing matches these filters" when nothing was typed. The controls stay. It never offers to create the first item. |
| A person who may not create anything | An illustration, a title and a short explanation of who can. No form and no button. |
| An empty part of a page that has other content | One line and an outlined button, without a picture. |

## Form intros

Every form that asks the person to do something has an intro under its title: in a popup, on a page and on the first step of an empty page.

- One or two short sentences that say what to do or why it matters.
- It does not repeat the title, explain how the system works or use technical words.
- It says what cannot be changed later, when there is such a thing.
- Advice about one field stays in the hint below that field.
- In a popup that asks to confirm, the message about what will happen is the intro.
- Search, filters and single switches need none.
- It stays readable while the form is locked, and screen readers read it with the title.

## Loading and saving

| Waiting for | Show |
|---|---|
| The app or a workspace, before any page can be shown, and the first page after opening or reloading | Full-screen loader: the product or workspace name above a thin moving line |
| Content inside a page, after that | Gray placeholders where the content will be. The menu and top bar stay |
| A change the person asked for | A spinning circle beside the button's text |

- The full-screen loader appears only after 200ms and then stays at least 400ms. After 4 seconds it says that the server is waking up and offers Cancel.
- While a change is being saved, the whole form or popup is locked, and the button keeps its width. After 4 seconds Cancel becomes available again, and a note in the form says that the server is waking up and that the change may still be saved if you cancel.
- On success a toast confirms it and the form closes; a form that is a page of its own stays. On failure a toast says what did not happen and, below it, why, and everything typed stays. An error about one field is shown next to it instead.
- With reduced motion nothing moves, and the words still say what is happening.

## Content

- Short sentences. "You" is the person, "I" is the assistant.
- Name the action and its size: "Add 2 fields", "Delete 12 customers". Never "OK", "Yes" or "Apply".
- Say relationships as sentences: "Each order belongs to one customer."
- Never say "many-to-many". Say "Each order can have many products, and the other way round", explain the entity in between before it is created, and then say "through Order product".
- Field types: Text, Number, Yes or no, Date and time, File, ID or code, Group of fields, List of items.
- Screen words: Workspace (tenant) is a glossary synonym. Entity (entity definition), Relationship and Data setup (Blueprints) are in [GLOSSARY.md](../../GLOSSARY.md). Schema names show only as rule 12 allows.

## Assets

- **Logo:** a proposal, in [assets/Logos](assets/Logos/README.md). Agree it before using it in a product.
- **Icons:** Lucide, in [assets/Icons](assets/Icons/README.md). `lucide-react` in code. Always beside a word, except in the collapsed menu, where a tooltip and an accessible name give the word.
- **Illustrations:** for a search without a result, a person who may not create, an error state and an empty assistant panel, in [assets/Illustrations](assets/Illustrations/README.md). A first step has none.
- No stock photos, 3D renders or decorative gradients.

## Do and don't

| Do | Don't |
|---|---|
| Show a preview before any change | Apply a change and offer to reverse it instead |
| Ask one short question with choices | Guess a default |
| Keep one filled button in view | Compete for attention with several |
| Use rows and lines | Nest cards or boxes |
| Write "Each order belongs to one customer" | Draw boxes joined by lines, except in the entity diagram |
| Keep gaps small and even | Use large marketing-style spacing |

## Agent prompt guide

Use these as starting prompts.

1. **Data setup screen:** "An entity called Customer as a list of field rows, with an 'Add field' outlined button and the assistant panel at the right. The assistant shows a question card with no choice selected."
2. **Data screen:** "A customer table with search. The assistant shows a proposal to update two customers, both rows highlighted on primary-soft, and an 'Update 2 customers' button."
3. **Phone:** "The same screen at 390px: rows instead of a table, the assistant as a bottom sheet, and the main menu as a bottom bar."

Before delivering, check:

- [ ] Nothing happens without a confirm button.
- [ ] No choice or value is preselected by the assistant.
- [ ] One filled button, at most two panels, no nested cards, no diagrams but the entity diagram.
- [ ] Works at 390px and in both themes.
- [ ] Only listed tokens and components.

## Quick start

### CSS custom properties

```css
:root {
  --background: #ffffff;
  --foreground: #0f172a;
  --card: #f9fafb;
  --popover: #f9fafb;
  --muted-foreground: #64748b;
  --border: #e4e4e7;
  --input: #e4e4e7;
  --accent: #e4e4e7;
  --primary: #5e6ad2;
  --primary-foreground: #ffffff;
  --primary-text: #4f5ac4;
  --primary-edge: #4f5ac4;
  --primary-soft: #eef0fc;
  --secondary: #414141;
  --secondary-foreground: #ffffff;
  --success: #10b981;
  --success-text: #047857;
  --warning: #f59e0b;
  --warning-text: #b45309;
  --destructive: #ef4444;
  --destructive-fill: #dc2626;
  --destructive-text: #b91c1c;
  --info: #3b82f6;

  --space-1: 4px;
  --space-2: 8px;
  --space-3: 12px;
  --space-4: 16px;
  --space-5: 24px;
  --space-6: 32px;
  --radius-sm: 2px;
  --radius-md: 6px;
  --radius-lg: 10px;
  --control-height: 36px;
  --control-height-touch: 44px;
  --assistant-width: 360px;
  --menu-width: 224px;
  --menu-width-collapsed: 56px;
  --page-max-width: 1280px;
  --edge-highlight: none;
  --font-sans: 'Inter Variable', Inter, system-ui, sans-serif;
  color-scheme: light;
}

.dark {
  --background: #09090b;
  --foreground: #fafafa;
  --card: #18181b;
  --popover: #18181b;
  --muted-foreground: #a1a1aa;
  --border: #27272a;
  --input: #27272a;
  --accent: #27272a;
  --primary: #5e6ad2;
  --primary-foreground: #ffffff;
  --primary-text: #9aa2ec;
  --primary-edge: #4f5ac4;
  --primary-soft: #1c1e3a;
  --secondary: #414141;
  --secondary-foreground: #ffffff;
  --success: #10b981;
  --success-text: #34d399;
  --warning: #f59e0b;
  --warning-text: #fbbf24;
  --destructive: #ef4444;
  --destructive-fill: #dc2626;
  --destructive-text: #f87171;
  --info: #3b82f6;
  --edge-highlight: rgba(255, 255, 255, 0.06) 0px 1px 0px 0px inset;
  color-scheme: dark;
}
```

### Tailwind v4

```css
@theme inline {
  --color-background: var(--background);
  --color-foreground: var(--foreground);
  --color-card: var(--card);
  --color-popover: var(--popover);
  --color-muted-foreground: var(--muted-foreground);
  --color-border: var(--border);
  --color-input: var(--input);
  --color-accent: var(--accent);
  --color-primary: var(--primary);
  --color-primary-foreground: var(--primary-foreground);
  --color-primary-text: var(--primary-text);
  --color-primary-edge: var(--primary-edge);
  --color-primary-soft: var(--primary-soft);
  --color-secondary: var(--secondary);
  --color-secondary-foreground: var(--secondary-foreground);
  --color-success: var(--success);
  --color-success-text: var(--success-text);
  --color-warning: var(--warning);
  --color-warning-text: var(--warning-text);
  --color-destructive: var(--destructive);
  --color-destructive-fill: var(--destructive-fill);
  --color-destructive-text: var(--destructive-text);
  --color-info: var(--info);

  --font-sans: 'Inter Variable', Inter, system-ui, sans-serif;
  --radius-sm: 2px;
  --radius-md: 6px;
  --radius-lg: 10px;
  --shadow-edge: var(--edge-highlight);
}
```

## Source

Structure and component shapes take their inspiration from the [Depot style reference](https://styles.refero.design/style/f4636c5b-1342-48b2-b9b1-a82e2182440e). Its colors, fonts, dark-only theme and wide spacing are not used. The action bar, selected row and segmented control follow patterns from the Romer SaaS Dashboard project in Stitch.
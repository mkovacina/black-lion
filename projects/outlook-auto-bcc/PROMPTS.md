# Auto BCC Self — Prompts & Decisions Log

---

## 2026-12-05 — Initial implementation

**Prompt:**
> Let's create an outlook (new) plugin that automatically adds the sending email to the bcc line

**What was built:**
- `manifest.xml`: add-in only XML manifest with an `OnMessageSend` launch event
- `commands.html` / `commands.js`: event-based handler that BCCs the From address
- `index.html`: install page, also the entry on the GitHub Pages index
- `assets/icon-*.png`: generated icons

**Notable decisions:**
- **Web add-in, not COM/VSTO.** New Outlook only runs Office.js web add-ins.
- **On send, not on compose.** `OnNewMessageCompose` would put the BCC in every
  draft, where it can be removed per message, but it goes stale if the From
  address changes. `OnMessageSend` always uses the final From address. The cost
  is a short delay on send and no per-message opt-out.
- **Never block sends.** The handler always allows the send. `SoftBlock` means
  a load failure also lets the message through. Losing a BCC is better than
  blocking mail.
- **XML manifest rather than the unified JSON manifest.** Both work in new
  Outlook. XML can be sideloaded straight from aka.ms/olksideload without
  packaging.
- **Dedupe.** No BCC when the sender is already on To, Cc or Bcc.
- **Hosting.** GitHub Pages through the existing deploy workflow, so there is
  no new infrastructure.

---

## 2026-12-30 — Install from file

**Prompt:**
> i can't add from url but i can add from a file

**Changes:**
- `index.html`: Add from File is now the main install route; Add from URL is the fallback.

**Notable decisions:**
- **No change to the manifest.** A manifest added from a file still loads the
  add-in's code from its hosted URLs, so the GitHub Pages deployment must be
  live (merged to `main`) before the add-in can run.

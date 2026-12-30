# Auto BCC Self — Outlook add-in

An Outlook (new) add-in that automatically adds the sending address to the BCC
line of outgoing messages.

## Behaviour

- runs on send (`OnMessageSend`), not on compose, so the BCC always matches the
  final From address and no visible recipient sits in the draft
- the address added is the message's From address (`item.from`); if that can't
  be read, it falls back to the mailbox owner (`userProfile.emailAddress`)
- no BCC is added when that address is already in To, Cc or Bcc (case-insensitive)
- the send is never blocked: the handler always completes with `allowEvent: true`
- `SendMode="SoftBlock"`: if the add-in can't load, the message still sends
- messages only; meeting requests are out of scope

## Tech

- Office.js web add-in, event-based activation, Mailbox requirement set 1.12
- add-in only XML manifest (`manifest.xml`)
- `commands.html` is the runtime for new Outlook, web and Mac; it loads
  `commands.js`. Classic Outlook on Windows loads `commands.js` directly via the
  JavaScript runtime override, so it uses no DOM APIs.
- no build step, no frameworks, no dependencies besides Office.js from Microsoft's CDN

## Deployment

- published by the repo's GitHub Pages workflow at
  `https://mkovacina.github.io/black-lion/outlook-auto-bcc/`
- every URL in `manifest.xml` points there; change them all to host elsewhere
- `index.html` is the install page and the project's entry on the site index
- install: sideload via https://aka.ms/olksideload with Add from File (Add from URL
  is not available on every account),
  or an admin deploys it through the Microsoft 365 admin center

## Known limits

- Outlook adds a short delay on send while the handler runs
- users in tenants that block custom add-ins need an admin deployment
- the manifest has not been run through Microsoft's online validator
  (`npx office-addin-manifest validate manifest.xml`)

## Workflow
- After each logical change, update PROMPTS.md with the prompt and any
  notable decisions, then git add and commit with a descriptive message
- Keep commits atomic: one logical change per commit
- As decisions are made, update spec.md

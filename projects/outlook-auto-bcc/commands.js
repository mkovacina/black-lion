/*
 * Auto BCC Self — event-based handler.
 *
 * On send, adds the message's From address to the BCC line, unless that
 * address is already a recipient (To, Cc or Bcc).
 *
 * The send is never blocked: whatever happens, the handler finishes with
 * allowEvent: true. A failure only means this one message goes out without
 * the BCC.
 *
 * This file runs in two runtimes:
 *   - new Outlook on Windows, Outlook on the web, Mac: loaded by commands.html
 *   - classic Outlook on Windows: loaded directly (JS-only runtime, no DOM)
 * so it sticks to plain ES2017 and touches nothing but Office.js.
 */

/* global Office */

function callAsync(invoke) {
  return new Promise(function (resolve, reject) {
    invoke(function (result) {
      if (result.status === Office.AsyncResultStatus.Succeeded) {
        resolve(result.value);
      } else {
        reject(result.error);
      }
    });
  });
}

function normalize(address) {
  return (address || "").trim().toLowerCase();
}

async function getSenderAddress(item) {
  // item.from reflects the From picker (shared mailbox, alias, etc.).
  try {
    const from = await callAsync(function (cb) { item.from.getAsync(cb); });
    if (from && from.emailAddress) {
      return from;
    }
  } catch (e) {
    console.warn("Auto BCC Self: from.getAsync failed, using mailbox owner.", e);
  }
  const profile = Office.context.mailbox.userProfile;
  return { emailAddress: profile.emailAddress, displayName: profile.displayName };
}

async function addSenderToBcc() {
  const item = Office.context.mailbox.item;
  const sender = await getSenderAddress(item);
  const target = normalize(sender.emailAddress);
  if (!target) {
    return;
  }

  const lists = await Promise.all([
    callAsync(function (cb) { item.to.getAsync(cb); }),
    callAsync(function (cb) { item.cc.getAsync(cb); }),
    callAsync(function (cb) { item.bcc.getAsync(cb); }),
  ]);
  const alreadyThere = lists.some(function (recipients) {
    return recipients.some(function (r) { return normalize(r.emailAddress) === target; });
  });
  if (alreadyThere) {
    return;
  }

  await callAsync(function (cb) {
    item.bcc.addAsync(
      [{ emailAddress: sender.emailAddress, displayName: sender.displayName || sender.emailAddress }],
      cb
    );
  });
}

function onMessageSendHandler(event) {
  addSenderToBcc()
    .catch(function (e) {
      console.error("Auto BCC Self: could not add sender to BCC.", e);
    })
    .then(function () {
      event.completed({ allowEvent: true });
    });
}

Office.actions.associate("onMessageSendHandler", onMessageSendHandler);

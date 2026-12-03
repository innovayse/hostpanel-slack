# Slack notifications: operator guide

This page explains how to create the Slack credentials the plugin needs, how to configure it, and how to choose which
events it sends. The plugin posts staff messages to one Slack channel. It does not message clients.

## 1. Create the credentials in Slack

You need a Slack app in your workspace, then **one** of the two ways to post. Both are secrets: anyone who has them can
post to your channel.

1. Open [api.slack.com/apps](https://api.slack.com/apps), choose **Create New App**, then **From scratch**, give it a name
   (for example `Hostpanel`) and pick your workspace.

### Option A: an incoming webhook (simplest)

2. In the app, open **Incoming Webhooks** and turn **Activate Incoming Webhooks** on.
3. Choose **Add New Webhook to Workspace**, pick the channel the messages go to, and allow it.
4. Copy the **Webhook URL**. It looks like `https://hooks.slack.com/services/T.../B.../...`; the last part is the secret.
   A webhook always posts to the channel chosen in step 3.

### Option B: a bot token and a channel id

2. In the app, open **OAuth & Permissions** and, under **Bot Token Scopes**, add `chat:write`.
3. Choose **Install to Workspace** and allow it. Copy the **Bot User OAuth Token**; it starts with `xoxb-`.
4. In Slack, open the channel, type `/invite @Hostpanel` (your app's name) so the bot is a member, then open the
   channel details and copy the **Channel ID** at the bottom (for example `C0123456789`).

A bot token lets Test Connection check the token without posting, and posts to any channel the bot was invited to.

## 2. Configure the plugin

Open **Integrations**, then **Slack**, in the admin panel. Fill in option A **or** option B, not both.

| Setting | When | What to enter |
|---|---|---|
| Incoming webhook address | option A | The webhook URL from step 4. Only `https://hooks.slack.com/services/...` is accepted. Stored encrypted, never shown again and never written to a log. |
| Bot token | option B | The `xoxb-` token from step 3. Stored encrypted, never shown again and never written to a log. |
| Channel id | option B | The channel id from step 4. |
| Message | optional | The template of a message. Default: `{text} {link}`. |

A template knows three tokens: `{text}` (the message the panel wrote for the event), `{number}` (the order, invoice or
ticket number) and `{link}` (the admin panel link). Nothing else from the order, invoice or ticket can reach a message.
The values are escaped, so text such as `<!channel>` written by a client in a ticket is shown as written and never
notifies anyone. The template itself may use Slack formatting, for example `*New event* {number}: {text} {link}` or a
leading `<!here>` if you want the channel notified. The plugin removes the webhook address, the token or anything that
looks like a card number from a message before it is posted, and cuts a message at 4,000 characters.

## Choose the events

The plugin does not decide which events it sends. In the host admin panel, open the notification channels page, pick
**Slack** and choose the staff events it gets: a new order, a paid invoice, an overdue invoice, a new ticket or a ticket
reply, a suspended service, a failed provisioning, a failed domain registration, a contact form message, and the channel
test. Client events are not posted to Slack.

## 3. Test it

- **Test Connection** on the Integrations page checks a bot token with Slack's `auth.test`; it posts nothing. A wrong or
  revoked token shows as unavailable. An incoming webhook cannot be checked without posting, so it shows as configured
  when the address is well formed.
- **Send a test message** with an admin call to the plugin's `POST /test` route. It posts a fixed test text to the
  configured channel and answers `slack_refused` with Slack's error code (for example `no_service` for a removed
  webhook, `not_in_channel` when the bot was not invited) or `slack_busy` when Slack is rate limiting.

## Delivery rules

- **Once per event.** Each message is posted at most once: when the host delivers the same message again (it does,
  until it is settled), nothing is posted twice.
- **Rate limits.** Slack allows about one message per second per channel. When Slack answers 429 (too many requests),
  503 or `ratelimited`, the plugin waits a few seconds at most (1, then 2 seconds, or as long as Slack asks in
  `Retry-After` when that is 5 seconds or less) and tries again, up to three times. If Slack is still busy, or asks for a
  longer wait, the plugin tells the host to retry later; the host schedules the next delivery and counts the attempts.
- **Refused.** When Slack refuses a message for good (for example `channel_not_found`, `channel_is_archived`,
  `not_in_channel`, `invalid_auth`, `no_service`), the message is marked failed in the host with the reason
  `slack_<error>` and is not retried. Fix the setting and the next events are posted.
- **Unknown outcome.** When Slack answers with a server error or the connection drops, Slack may already have posted the
  message, so it is marked failed with the reason `outcome_unknown` and not posted again.
- **Never blocking.** A slow or failed message never stops the order, payment, ticket or provisioning that raised the
  event: the host delivers from its own queue.
- **Privacy.** The webhook address, the token and the message text never appear in a log, an error, a reason or a
  response.

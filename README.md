# Hostpanel Slack plugin

[Hostpanel](https://github.com/innovayse/hostpanel) |
[Documentation](https://hostpanel.innovayse.com/docs/) |
[Operator guide](docs/operator-guide.md) |
[Discord](https://discord.gg/NfqTkyTgD)

A Slack notification channel for [Hostpanel](https://github.com/innovayse/hostpanel), owned and published by Innovayse.
It implements the SDK's optional notification channel contract (`INotificationChannelPlugin`, capability
`notificationChannel`): the host decides which business events (a new order, a paid invoice, a ticket, a failed
provisioning, a contact form message, ...) go to the channel, writes each message to its own outbox and delivers it from a
background queue; the plugin posts the staff message to a Slack channel. It is an external plugin: a separate .NET class
library that references only the published `Hostpanel.Sdk` package and is never added to the host.

- Plugin id: `slack`, type `App`, manifest version 2, capabilities `endpoints` and `notificationChannel`.
- SDK: `Hostpanel.Sdk` **3.19.0** from nuget.org, pinned in `Directory.Packages.props`. Minimum host 0.12.0.
- Target: `net8.0`.
- License: proprietary, all rights reserved by Innovayse (see `LICENSE`).

## What it does

| Operation | Slack API | Notes |
|---|---|---|
| Deliver a message (`DeliverAsync`), webhook mode | `POST https://hooks.slack.com/services/...` | JSON `{"text", "unfurl_links": false, "unfurl_media": false}`. Slack answers `ok` as plain text, or an error code as plain text with a 4xx or 5xx status. |
| Deliver a message, bot token mode | `POST https://slack.com/api/chat.postMessage` | `Authorization: Bearer xoxb-...`, JSON `{"channel", "text", ...}`. Slack answers `{"ok": true, "ts": ...}` or `{"ok": false, "error": ...}`. |
| Test message (`POST /test`, admin) | same as delivery | Posts a fixed test text to the configured destination. |
| Test Connection | `POST https://slack.com/api/auth.test` (bot token only) | Checks the token; posts nothing. An incoming webhook has no check that does not post, so it is reported as configured and the test message is the real check. |

Only staff messages are posted. A client message is answered `Skipped` (`audience_not_supported`): the host gives no
Slack address for a client, and a client message must never land in the staff channel.

The text is the operator's template, rendered with `{text}` (the host's message), `{number}` (the record number) and
`{link}` (the admin panel link, written as a Slack link `<https://...>`). The default is `{text} {link}`. Every value is
escaped (`&`, `<`, `>`), so the host's text cannot become `<!channel>` or a disguised link; the template itself may use
Slack formatting. An event kind the plugin does not know is still posted, from `{text}`.

What the host is answered:

| Situation | Answer |
|---|---|
| Slack posted the message, or an earlier delivery of the same event id did | `Delivered` |
| Slack answered 429, 503, `ratelimited` or `service_unavailable` and the short in-call back off (1 s, 2 s; only when Slack asks for 5 s or less) did not help, or another delivery holds the message, or the plugin is not configured | `RetryLater`, with Slack's `Retry-After` wait when it sent one |
| Slack refused the message (another 4xx, or a Web API error such as `channel_not_found`, `not_in_channel`, `invalid_auth`), or the outcome is unknown (timeout, dropped connection, another 5xx, `fatal_error`, `internal_error`) | `Failed`, reason `slack_<error>`, `refused`, `outcome_unknown` or `unreadable_answer`; never posted again |
| Client message | `Skipped`, reason `audience_not_supported` |

Neither an incoming webhook nor `chat.postMessage` takes an idempotency key, so the plugin keeps a marker per event id
and destination in the plugin store. A posted or failed message is never posted again. Reasons are short codes, never
Slack's text or a credential.

The plugin receives nothing from Slack (no Events API, no interactivity), so it declares no callback route and needs no
signing secret. If one is ever added, it must check `X-Slack-Signature` (HMAC-SHA256 of `v0:{timestamp}:{body}` with the
signing secret) and refuse a `X-Slack-Request-Timestamp` older than five minutes.

The settings and how to create the credentials are in the [operator guide](docs/operator-guide.md). Which events are sent
is chosen in the host admin panel under notification channels, not in the plugin.

## Assumptions to verify

Checked against Slack's public documentation (incoming webhooks, `chat.postMessage`, `auth.test`, rate limits, text
formatting); the points below could not be confirmed against a live workspace and should be checked before release:

- An incoming webhook answers a success with HTTP 200 and the body `ok` exactly, and a failure with the error code as the
  whole plain text body (`no_service`, `channel_not_found`, `channel_is_archived`, `action_prohibited`, `invalid_payload`,
  `rollup_error`, ...). The media type of that body is not relied on.
- An incoming webhook address always has the form `https://hooks.slack.com/services/<team>/<hook>/<secret>` with
  alphanumeric segments. GovSlack (`hooks.slack-gov.com`) and workflow trigger addresses (`/triggers/...`) are refused on
  purpose.
- An incoming webhook accepts `unfurl_links` and `unfurl_media` in the JSON body, as `chat.postMessage` does.
- A rate limited call answers HTTP 429 with `Retry-After` in seconds (incoming webhooks and `chat.postMessage` allow about
  one message per second per channel, with short bursts). The plugin also reads `ratelimited` in an HTTP 200 Web API
  answer as a rate limit.
- `service_unavailable` means Slack did not process the call (retried), while `fatal_error` and `internal_error` may have
  posted (never retried).
- A conversation id is `C`, `G` or `D` followed by 8 to 20 upper case letters or digits, and a bot token starts with
  `xoxb-`.
- Slack recommends at most 4,000 characters for `text`; the plugin cuts the text there.

## Marketplace listing

The cover and three screenshots are in `screenshots/` (1600 by 1000, WebP) and ship in the package; their editable SVG
sources are in `design/`. They are mockups of this plugin's own Hostpanel settings and message flow. Only generic example
data is shown.

## Brand assets

The plugin icon, the cover and the screenshots show the official Slack logo, unaltered, as Slack publishes it for the
press and partners on its own brand page (`https://slack.com/media-kit`; the file is
`https://salesforce.widencollective.com/c/yn6bxnam`). The icon is that file with only `role="img"` and a `<title>` added to the root. The
design sources in `design/` use its path data and colors character for character inside a group whose `transform` only
sets position and size, and the cover and the screenshots are rendered from them at 1600 by 1000. `BrandAssetsTests` pins
the path data and the colors. The Slack name and logo belong to their owner and are used here only to identify the
service this plugin connects to; they are not licensed under this repository's license.

## Layout

See [rules/plugin.md](rules/plugin.md). `src/` holds the plugin in `Domain/`, `Application/` and `Infrastructure/`;
`tests/` mirrors it, with `StubHttpServer` answering the reply bodies of Slack's documentation.

## Building and releasing

Build and test in a container (see [rules/testing.md](rules/testing.md)). CI (`.github/workflows/ci.yml`) builds with
warnings as errors, runs the tests and stages the package. A version tag `vX.Y.Z` runs `release.yml`, which signs the
package in the protected `release` environment and uploads it to the marketplace (see
[rules/plugin.md](rules/plugin.md#signing-and-release)).

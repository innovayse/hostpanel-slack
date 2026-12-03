# Changelog

All notable changes to this plugin are documented here. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the plugin follows
[Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

## [1.0.0] - 2026-12-02

### Added

- Slack notification channel (`slack`, type `App`) built on `Hostpanel.Sdk` 3.19.0 through the SDK notification channel
  contract (`INotificationChannelPlugin`, capability `notificationChannel`); minimum host 0.12.0. The host chooses which
  events go to the channel and calls `DeliverAsync` from its outbox.
- Posts staff messages to one Slack channel through an incoming webhook, or through `chat.postMessage` with a bot token
  (`chat:write`) and a channel id. Client messages are skipped (`audience_not_supported`): a Slack channel is a staff
  channel.
- Each message is rendered from the operator's template with `{text}`, `{number}` and `{link}` (the admin panel link);
  every value is escaped for Slack, so the host's text can never notify a whole channel or disguise a link.
- Each event is posted once, keyed by the event id and the destination in the plugin store. A 429, 503, `ratelimited`
  or `service_unavailable` is waited out when Slack asks for 5 seconds or less, otherwise answered as a retry with
  Slack's `Retry-After`. A refusal fails the message with `slack_<error>`; an unknown outcome (timeout, dropped
  connection, other 5xx, `fatal_error`) fails it with `outcome_unknown` and is never posted again.
- `POST /test` (admin) posts a real test message; Test Connection checks a bot token with `auth.test` without posting.
- The webhook address and the bot token are secret settings, never logged and never posted; the webhook address must be
  `https://hooks.slack.com/services/...`.

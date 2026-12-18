# Blog.Notifications

A standalone service that reacts to events published by `Blog.API`
over RabbitMQ — the first real, independently-deployed service split out
of the `blog` monolith. Consumes `NewCommentNotification` messages and
pushes them live to the post author's browser over SignalR (hub path:
`/notification`). Only users logged in through Keycloak can connect.

## Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- A reachable RabbitMQ instance — normally provided by `../blog/docker-compose.yml`,
  which runs this service alongside the rest of the backend. See
  `../blog/README.md`.
- Keycloak, at `http://localhost:8180` by default — also provided by that
  Compose file. Needed to validate the tokens of connecting browsers.

## Getting started

```bash
cd Blog.Notifications
RabbitMQ__Host=localhost dotnet run --urls http://localhost:8081
```

Stop the Compose `notifications` service first: it uses the same port, and
both would consume from the same queue. The Compose gateway can't reach a
service started this way, so to test from the browser, run `blog-gateway`
from source too.

Without `RabbitMQ:Host` configured, this falls back to MassTransit's
in-memory transport — the process starts fine, but nothing outside it
ever publishes a message for it to consume.

## Learn more

Part of the same running C#/.NET learning series as `blog` and
`blog-blazor` — see `../learning-notes/` (`./build.sh` there generates a
PDF of the whole thing).

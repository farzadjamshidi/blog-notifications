<!-- bmad:context -->
<!-- Verified 2026-12-18 against d4a6e35. Managed by bmad-project-context; edits inside this block are replaced on refresh. Keep anything you want preserved outside the markers. -->

## blog-notifications

ASP.NET Core 8 service that consumes events from RabbitMQ with MassTransit and pushes them to browsers over SignalR. It has no database. Part of the `blog-bmad` workspace, whose `AGENTS.md` holds the rules shared with the other repos, including the message contract.

## Policy

- Never push to `master`; use a branch and a PR with code review.
- Keep `[Authorize]` on the hub, and accept only tokens with the `blog-notifications` audience, never `blog-api`.
- Send notifications only to their recipient with `Clients.User(...)`, never to all clients.

## Where things are

- Event handling: `Blog.Notifications/Consumers/`; message contracts in `Blog.Notifications/Contracts/`
- Browser connection: `Blog.Notifications/Hubs/`, served at `/notification`
- User routing by Keycloak `sub`: `Blog.Notifications/SignalR/SubjectUserIdProvider.cs`

## Running and verifying

- To run from source, stop the Compose `notifications` container first; otherwise both share one queue and each gets only some messages. Then, in `Blog.Notifications/`, use `RabbitMQ__Host=localhost dotnet run --urls http://localhost:8081`.
- The Compose gateway only reaches the Compose container. To test a source run from the browser, run `blog-gateway` from source too.
- Without `RabbitMQ__Host` the service starts normally but never receives a message.
- There are no tests, CI or `/health` endpoint here. Verify a change by commenting on another user's post while its author has that post open.

## Conventions that differ from defaults

- Put any data a notification needs into the message. Do not add a database or call `Blog.API` to look it up.
- `IMessageHubClient` method names and parameters must match the `On<...>("NewComment", ...)` handler in `blog-blazor`'s `PostDetail.razor`. Change both together; the compiler cannot catch a mismatch.
- Skip messages without a `RecipientSubject` instead of throwing; that user has never logged in through Keycloak.
- Keep `CloseOnAuthenticationExpiration` on. Connections close when the token expires, and `blog-blazor` reconnects with a new one.
- Do not add `UseHttpsRedirection()`; the container serves HTTP only.

## Known pitfalls

- Notifications sent while a browser is reconnecting are lost; there is no replay. Do not use them as the only source of important data.

<!-- /bmad:context -->

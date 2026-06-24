# Async Pub/Sub — Content Publishing API

A small ASP.NET Core service demonstrating the **publish/subscribe** pattern with
**asynchronous, background processing**. Publishing a piece of content returns
immediately, while the slow downstream work runs on a background worker — the same
idea as a job queue with a worker (e.g. BullMQ), built in pure C# with no external
infrastructure.

## How it works

When content is published, the caller shouldn't have to wait while every downstream
system updates. The API returns immediately (`202 Accepted`), and the slow work —
warming the delivery cache, reindexing search, and sending a notification email —
happens on a background worker.

```
POST /content/publish {id, title, body, language}    1. INPUT      (ContentDraft)
        │  ContentRenderer.Transform                   2. TRANSFORM  (slug, HTML, word count)
        ▼
   broker.Publish(PublishedContent)   →  returns 202 instantly
        │  background worker delivers to a set of subscribers:   3. TRANSPORT
        ├─ DeliveryCacheSubscriber       (warm the delivery cache)
        ├─ SearchIndexSubscriber         (reindex for search)
        └─ EmailNotificationSubscriber   (notify by email, after publish)
GET /content/activity                                 4. DISPLAY    (what each subscriber did)
```

The email notification is just another subscriber — it reacts *after* publish, on the
background worker, so the caller never waits for the slow email.

## Endpoints

| Method & path | What it does |
|---|---|
| `POST /content/publish` | Renders the draft, publishes it, returns **202 Accepted** immediately |
| `GET /content/activity` | Shows what the subscribers did with the published content |
| `GET /` | Help / endpoint list |

## Run it

```bash
dotnet run --project src/PubSub.Api      # serves http://localhost:5080
```

Then publish a draft and watch the background work land:

1. `POST /content/publish` with:
   ```json
   { "id": "page-001", "title": "Welcome to the Blog", "body": "This is our first post.\nThanks for reading.", "language": "en" }
   ```
   Returns `202` in a few ms, already showing the computed `slug` (`welcome-to-the-blog`).
2. `GET /content/activity` right away → `{"count":0,"activity":[]}` — subscribers still working.
3. `GET /content/activity` again after a moment → three entries (`cache`, `search`, `email`),
   each with a timestamp later than the publish — the work ran in the background.

Fire these with the Postman collection (`PubSubAsync.postman_collection.json`) or the
`src/PubSub.Api/PubSub.Api.http` file in VS Code. The background latency is configurable:
`PublishLatencyMs=2000 dotnet run --project src/PubSub.Api`.

## Test

```bash
dotnet test
```

19 tests covering each part in isolation: the transform (`ContentRendererTests`), the broker
(`BackgroundBrokerTests`, including a proof that `Publish` is non-blocking), the subscribers
(`SubscriberTests`), and the pipeline end-to-end (`PipelineEndToEndTests`).

## Structure

| Project | Purpose |
|---|---|
| `src/PubSub.Core` | The pipeline parts: abstractions, `BackgroundBroker<T>`, and the content domain (renderer, subscribers, activity log) |
| `src/PubSub.Api`  | ASP.NET Core API (controllers) that drives the pipeline over HTTP |
| `tests/PubSub.Tests` | xUnit tests for each part |

## Design

- **One interface per stage** — `ITransformer<TIn,TOut>` (transform), `IMessageBroker<T>`
  (transport), `IAsyncSubscriber<T>` (subscriber) — so each part can be swapped or tested
  in isolation, and the API depends on the interfaces, not the concrete classes.
- **The broker is the only thing publishers and subscribers share** — they never reference
  each other. That decoupling is the core of pub/sub.
- **Asynchronous delivery** — `Publish` enqueues to an in-memory `Channel<T>` and returns;
  a single background worker drains the queue and `await`s each subscriber, so slow I/O
  never blocks the caller.
- **Error isolation** — one subscriber throwing doesn't stop the others.
- **Graceful shutdown** — on stop, the broker drains queued work before exiting.
- **Testability** — the transform is a pure function with the clock injected via
  `TimeProvider`; the broker and subscribers are exercised with small fakes.

> The in-memory queue is **not durable** — if the process crashes, queued work is lost.
> A production system would back it with Redis / RabbitMQ / Azure Service Bus / Kafka.

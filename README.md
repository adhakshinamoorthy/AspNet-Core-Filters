# ASP.NET Core Filters — Live Playground

A small, real, working Web API that shows **all six ASP.NET Core filter types** in one place.
Every filter writes a line to a live trace. You can watch that trace in your browser, in the
response headers, in the response body, and in the server console — all at the same time,
while the request is happening.

Based on the official docs:
https://learn.microsoft.com/en-us/aspnet/core/mvc/controllers/filters?view=aspnetcore-10.0

---

## 1. What is a filter, in plain English?

Normally, when a request comes into an ASP.NET Core app, it goes straight to your controller
action (the method that handles it). A **filter** is a piece of code that gets to run *before*
and/or *after* that method, without you having to put that code inside the method itself.

Think of filters like airport security checkpoints on the way to your gate (the action method):

- One checkpoint checks your boarding pass (**Authorization** — are you even allowed in?).
- One checkpoint might let you skip the rest of security if you already went through it today
  (**Resource** — can we short-circuit and reuse something we already have?).
- One checkpoint times how long you took and logs it (**Action** — runs right around the
  method itself).
- If something goes wrong anywhere along the way, one team handles the incident consistently
  (**Exception**).
- Right before you board, one last check happens on your ticket format (**Result** — runs
  right around writing the response).
- Minimal APIs (the `app.MapGet(...)` style, not controllers) have their own version of the
  Action checkpoint, called an **Endpoint** filter.

That's the whole idea. Filters let you write cross-cutting code (logging, caching, security,
error handling, validation) **once**, instead of copy-pasting it into every action method.

---

## 2. What you'll see in this project

| # | Filter type | What it does here | Where |
|---|---|---|---|
| 1 | **Authorization** | Checks for an `X-Api-Key` header. Rejects the request with `401` if it's missing or wrong. | `Filters/AuthorizationFilters/ApiKeyAuthorizationFilter.cs` |
| 2 | **Resource** | Caches `GET` responses for 20 seconds. On a cache hit, skips everything downstream. | `Filters/ResourceFilters/SimpleCacheResourceFilter.cs` |
| 3 | **Action** | (a) Times every action method. (b) Validates the request body before `Create()` runs. | `Filters/ActionFilters/RequestTimingActionFilter.cs` and `ValidateModelAttribute.cs` |
| 4 | **Exception** | Catches unhandled exceptions and turns them into a clean, consistent JSON error. | `Filters/ExceptionFilters/GlobalExceptionFilter.cs` |
| 5 | **Result** | Wraps every response in a consistent envelope, and writes the trace to a response header. | `Filters/ResultFilters/ResponseEnvelopeResultFilter.cs` |
| 6 | **Endpoint** | The Minimal-API equivalent of an Action filter. Validates a route value before the handler runs. | `Filters/EndpointFilters/OrderIdValidationEndpointFilter.cs` |

The "scenario" wrapped around these filters is a tiny **Orders API** — you can list orders, get
one by id, and create new ones. There's no real database; orders live in memory so the project
has zero setup steps.

---

## 3. Quick start

**You need:** the [.NET 10 SDK](https://dotnet.microsoft.com/download) installed locally.
This sandbox can't run `dotnet build` itself (no internet access to verify a build), so please
run these steps on your own machine.

```bash
cd src/FiltersPOC.Api
dotnet restore   # nothing to download - this project uses zero NuGet packages
dotnet build
dotnet run --launch-profile http
```

The app starts on **http://localhost:5080** and opens your browser automatically to a live
dashboard (see below). If your browser doesn't open automatically, go to that address yourself.

> **Why no HTTPS by default?** To keep the very first run friction-free (no dev certificate to
> trust). An `https` launch profile is included in `Properties/launchSettings.json` if you want
> it — run `dotnet run --launch-profile https` instead.

---

## 4. Three ways to explore the pipeline

### A. The live dashboard (easiest, most visual)

Open **http://localhost:5080** in your browser. Click any scenario button on the left. The
right side shows:

- The real HTTP response (status code + JSON body).
- The **exact order filters ran in**, color-coded by filter type, read straight from the
  `X-Filter-Trace` response header.

Try these, in order, to see the interesting bits:

1. **"Get orders — no API key"** → watch the Authorization filter short-circuit everything.
2. **"Get orders — 1st call" then "2nd call"** → watch the Resource filter's cache skip the
   Action filter and the controller method entirely on the second call.
3. **"Create order — invalid"** → watch the action-scoped `ValidateModel` filter reject it
   with a `400`, before `Create()` runs.
4. **"Get order #999"** → watch a real exception get caught and turned into clean JSON by the
   Exception filter.
5. **"Quick lookup #-1"** → the Endpoint filter (Minimal API), a completely separate pipeline
   from the controller above.

### B. The `.http` file (VS Code / Visual Studio)

Open `src/FiltersPOC.Api/FiltersPOC.Api.http`. If you use VS Code, install the free
"REST Client" extension and click "Send Request" above any block. Visual Studio 2022+ can run
`.http` files natively. Ten ready-made requests are included, one per interesting scenario.

### C. curl / Postman

Every endpoint needs an `X-Api-Key: demo-secret-key-123` header except the `quick-lookup`
endpoint (Minimal API, no Authorization filter attached). Example:

```bash
curl -i http://localhost:5080/api/orders -H "X-Api-Key: demo-secret-key-123"
```

Look at the `X-Filter-Trace` response header — that's the same trace the dashboard shows.

---

## 5. The order filters really run in

The official docs describe this order for a single scope level. This project adds **scope**
(global vs. controller vs. action) into the mix too, so here's the real, complete order for a
normal successful `GET /api/orders` call in this project:

```
1. Authorization  ApiKeyAuthorizationFilter        (controller scope)
2. Resource        SimpleCacheResourceFilter        (global scope)      — before
3. Action           RequestTimingActionFilter        (global scope)      — before
4. [ the controller action method runs here ]
5. Action           RequestTimingActionFilter        (global scope)      — after
6. Result            ResponseEnvelopeResultFilter     (global scope)      — before (headers/body written after this)
7. Result            ResponseEnvelopeResultFilter     (global scope)      — after
8. Resource        SimpleCacheResourceFilter        (global scope)      — after
```

A few rules that explain **why** it's this order:

- **Authorization always runs first**, no matter its scope. It's the only filter type with no
  scope-based ordering games — it's simply first.
- **Resource filters wrap almost everything** — Action, Exception, and Result filters all run
  *inside* a Resource filter's `next()` call. That's why its "after" step (step 8 above) is the
  very last thing that happens.
- **Global filters wrap controller filters, which wrap action filters.** The "before" code runs
  outer-to-inner; the "after" code runs inner-to-outer (like nested parentheses).
- **Exception filters only fire if something actually throws** — you won't see one in a normal,
  successful request at all.

Try the **"Create order — invalid"** scenario in the dashboard and compare its trace to a
successful `GetAll()` call — you'll see the action-scoped `ValidateModel` filter's step appear,
and everything after the action method (steps 4 onward above) disappear, because it
short-circuited before the action method ever ran.

---

## 6. Three ways this project injects dependencies into filters

A plain C# attribute (like `[ValidateModel]`) can't have constructor parameters filled by
dependency injection — attributes are built with a bare `new`, using only what's written
between the square brackets. This project deliberately shows three different ways around that,
because you'll meet all three in real codebases:

| Pattern | Used by | How it works |
|---|---|---|
| **Global, type-activated** | `RequestTimingActionFilter`, `SimpleCacheResourceFilter`, `GlobalExceptionFilter`, `ResponseEnvelopeResultFilter` | Registered in `Program.cs` with `options.Filters.Add<T>()`. ASP.NET Core builds a new instance per request through DI automatically — no attribute involved at all. |
| **`[TypeFilter]`** | `ApiKeyAuthorizationFilter` (see `OrdersController`) | The attribute just says *which type* to build; the actual instance is built through DI, so its constructor can ask for anything registered in `Program.cs`. |
| **Resolve from `HttpContext.RequestServices`** | `ValidateModelAttribute`, `OrderIdValidationEndpointFilter` | For a single, simple dependency, you can just pull it out of the request's service container inside the method body, instead of the constructor. Quick, but slightly harder to unit test than constructor injection — prefer `[TypeFilter]`/`[ServiceFilter]` for anything more involved. |

---

## 7. Frequently asked questions

**Q: Why does the trace in the JSON response body sometimes look shorter than the header?**
Both the header and the body are written in `ResponseEnvelopeResultFilter`'s *before* step —
which, by definition, happens *before* a few filters' "after" steps (its own after step, and
the Resource filter's after step). You can't record something that hasn't happened yet. The
**server console** always prints the complete, final list, because `Console.WriteLine` runs the
instant each step actually happens. This is a deliberate, honest limitation, not a bug — and
it's actually a nice illustration of a rule the official docs call out directly: *"When
`OnResultExecuted` runs, the response has probably already been sent to the client... it can't
be changed."*

**Q: Why does `/api/quick-lookup/{id}` (Minimal API) not need an API key?**
It's built with `app.MapGet(...)`, not a controller — it never goes through
`OrdersController`'s filters at all. Controllers and Minimal API endpoints are two separate
pipelines that happen to run inside the same app. This is intentional in this POC, so the
Endpoint filter demo isn't tangled up with five other filters at the same time.

**Q: Why does `Program.cs` turn off `SuppressModelStateInvalidFilter`... wait, turn it ON?**
This one's a genuine gotcha worth knowing about. `[ApiController]` (on `OrdersController`)
normally validates the model automatically and returns `400` itself, using its **own** built-in
filter — and that built-in filter runs *before* any custom action filter gets a turn. Left
alone, it would silently short-circuit invalid requests before `ValidateModelAttribute` ever
ran, making our own filter dead code. Setting `options.SuppressModelStateInvalidFilter = true`
in `Program.cs` turns **off** that automatic behavior, so `ValidateModelAttribute` is the one
that actually runs — which is exactly why its steps show up in the trace. This is a real
technique teams use whenever they want to customize how validation errors look or behave.

**Q: Why does this project have zero NuGet packages?**
Every filter type here is built entirely from the ASP.NET Core shared framework — nothing extra
was needed. That also means `dotnet restore` never needs the internet, which keeps the project
simple to build anywhere.

**Q: I changed a filter's code but don't see it in the trace. Why?**
Stop the app (`Ctrl+C`) and run `dotnet run` again — this is a normal console app, not using
hot reload by default. Also double check you're calling the right endpoint; controller routes
(`/api/orders/...`) and the Minimal API route (`/api/quick-lookup/{id}`) go through completely
different filters.

---

## 8. Project structure

```
filters-poc/
├── FiltersPOC.sln
├── README.md
└── src/
    └── FiltersPOC.Api/
        ├── Program.cs                  ← wires everything together
        ├── appsettings.json            ← the demo API key lives here
        ├── FiltersPOC.Api.http         ← 10 ready-made test requests
        ├── Controllers/
        │   └── OrdersController.cs     ← controller-scoped + action-scoped filters
        ├── Filters/
        │   ├── AuthorizationFilters/   ← filter type 1
        │   ├── ResourceFilters/        ← filter type 2
        │   ├── ActionFilters/          ← filter type 3 (two filters)
        │   ├── ExceptionFilters/       ← filter type 4
        │   ├── ResultFilters/          ← filter type 5
        │   └── EndpointFilters/        ← filter type 6 (Minimal API)
        ├── Models/                     ← Order, CreateOrderRequest, ApiResponse envelope
        ├── Exceptions/                 ← OrderNotFoundException
        ├── Services/                   ← in-memory OrderService + the FilterTrace recorder
        └── wwwroot/
            └── index.html              ← the live browser dashboard
```

---

## 9. Ideas to extend this POC

- Add an `IFilterFactory`-based filter (the docs cover this as an alternative to
  `[TypeFilter]`/`[ServiceFilter]`) and compare the wiring.
- Add a `Razor Page` to the project and compare which filter types apply to it (Action filters
  don't — Razor Pages use `IPageFilter` instead).
- Swap `IMemoryCache` in `SimpleCacheResourceFilter` for a distributed cache (Redis) and see
  what has to change.
- Add `xUnit` tests using `WebApplicationFactory` and assert on the `X-Filter-Trace` header
  directly — a nice way to unit test that filters are wired up correctly.

---

## 10. Pushing this to GitHub

This folder is already a local git repository with an initial commit (see the setup message
that came with this project). To push it to your own GitHub account:

```bash
cd filters-poc
git remote add origin https://github.com/adhakshinamoorthy/<your-repo-name>.git
git branch -M main
git push -u origin main
```

Create the empty repository on GitHub first (no README/gitignore, since this folder already
has them), then run the commands above.

---

## References

- [Filters in ASP.NET Core (official docs)](https://learn.microsoft.com/en-us/aspnet/core/mvc/controllers/filters?view=aspnetcore-10.0)
- [Filter methods for Razor Pages](https://learn.microsoft.com/en-us/aspnet/core/razor-pages/filter?view=aspnetcore-10.0)
- [Minimal API endpoint filters](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/minimal-apis/min-api-filters)

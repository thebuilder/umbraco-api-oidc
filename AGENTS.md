# AGENTS

An Umbraco package that lets workloads (Vercel, GitHub Actions, Azure, Google Cloud, AWS and other OIDC issuers)
authenticate to the Content Delivery API, and to custom endpoints that opt in, with their OIDC token instead
of the shared Delivery API key.

## Layout

- `src/TheBuilder.ApiOidc/` - the package. No backoffice UI; it is configured from appsettings.
  - `Configuration/` - `ApiOidcOptions`, bound from `ApiOidc`, and `TrustedIssuerResolver`, which expands the
    Vercel, GitHub Actions, GitLab, Google Cloud and Azure presets into issuer, audience and claim rules. Add a
    new preset there.
  - `Tokens/` - JWT validation against each issuer's published keys, then the issuer entry's claim rules.
  - `DeliveryApi/` - the middleware that validates the token, and the `IApiAccessService` replacement.
  - `Authentication/` - the authentication scheme, policies, `[RequireOidcToken]` and
    `[RequireDeliveryApiAccess]` for custom endpoints.
  - `Composition/` - the composer that wires it all up.
- `tests/TheBuilder.ApiOidc.Tests/` - xunit v3. Tokens are minted locally with a throwaway RSA key.
- `samples/TheBuilder.ApiOidc.Example/` - an Umbraco site for trying the package by hand.
- `apps/docs/` - the documentation site, built with Blume and `@thebuilder/umbraco-docs`. Its pages
  follow the README, so a change to one belongs in the other.

## Commands

```sh
dotnet build TheBuilder.ApiOidc.slnx -c Release
dotnet test TheBuilder.ApiOidc.slnx -c Release
dotnet pack src/TheBuilder.ApiOidc/TheBuilder.ApiOidc.csproj -c Release -o artifacts
pnpm install && pnpm docs:build
```

`TreatWarningsAsErrors` is on everywhere, NuGet audit warnings included, so a vulnerable transitive
dependency fails the build. Lift it with a floor in `Directory.Packages.props` plus a `PackageReference`
in the package csproj, as the existing MailKit and MessagePack floors do.

## Rules

- Never weaken Umbraco's own rules in `OidcApiAccessService`. A token adds a way in; it must not
  change what public access or the API key do.
- A refused token must never end the request. Log it and let Umbraco answer.
- Never log the token itself.
- A custom issuer must require at least one claim. Issuer and audience alone often admit anyone.

## Releasing

A GitHub Release publishes to nuget.org through `.github/workflows/publish-nuget.yml`; `RELEASE.md` has
the setup and steps. Never publish by hand. The Umbraco Marketplace listing comes from
`umbraco-marketplace.json` and `umbraco-marketplace-readme.md` at the root, plus the `umbraco-marketplace`
tag on the package.

## UI and copy

These rules cover the backoffice UI, the docs site and the README. Every flourish has to tell the
reader something: where they are, what changed, or what to do next. If it only makes the page look
busier or more "modern", cut it. Source: [LLM UI Smells](https://gist.github.com/birep/bb865b2799d3f86d55fde62d7911afbb).

- No eyebrows. No small uppercase labels, `//` prefixes or `01`/`02` kicker numbers above headings
  or cards. A section starts with its gradient line and its heading.
- Write plain, literal copy about the reader's task. No marketing verbs (elevate, supercharge,
  unleash, seamless, empower), no slogans, and no "not just X, it's Y". Don't repeat the same
  heading formula ("Built for…") across pages.
- Don't leak how it was built. Copy explains what the package does for the site, not the tech stack,
  the prompt or the server's internal state.
- Keep panels short. One plain sentence per panel, short labels, and explanations in a tooltip or
  behind a toggle. Never a bare number without context.
- Badges and status pills are for states that need attention (failed, disconnected, syncing).
  Don't show one for the normal state, and only animate one while work is running.
- One accent colour for actions: the family violet (`DOCS_ACCENT` in `@thebuilder/umbraco-docs`).
  Links that navigate use it; secondary actions stay grey until hover. The blue-violet-pink gradient
  belongs to the logos and the line above section headings. Don't add other gradients, glows or
  background blobs to decorate a page.
- Separate content with spacing, type and dividers, not cards inside cards.
- No emoji in UI, headings or buttons. Use the Umbraco icon set in the backoffice.
- Motion has to follow something: a state change, or the reader's own scrolling.

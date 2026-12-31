# Day90

[![Build and deploy](https://github.com/gulshan4688/ProjectAma/actions/workflows/development_projectama-4688.yml/badge.svg?branch=development)](https://github.com/gulshan4688/ProjectAma/actions/workflows/development_projectama-4688.yml)

A 90-day tracker for DSA interview preparation. It plans what to solve each day, brings solved questions back for
revision before you forget them, and shows how far you are.

**[Open the live site](https://projectama-4688-hghmh2b4hjdbefcu.centralindia-01.azurewebsites.net)**
(it runs on free plans, so the first visit after a pause can take a minute)

![The dashboard with the day of the plan, solved questions, revisions due and the streak](ProjectAma.Web/wwwroot/img/dashboard-dark.webp)

## What it does

- **Three plans:** Just starting (189 questions), Interview ready (252) and Pro (126). Visitors see each roadmap before registering.
- **916 questions** with search, filters, notes and companies, and room for your own
- **Spaced revision:** gaps of 1, 3, 7, 14 and 30 days that grow when you remember and start again when you forget
- **Dashboard:** current day, pace against the plan, streak, daily and weekly targets
- **Starter practice:** 82 questions with examples and C++ and Java code that leaves one function to write
- **Ask Claude:** a hint, an explanation or a code review that streams to the page. It needs an API key and is off without one.
- **Your data is yours:** export, import, or delete everything

## How it is built

.NET 10, ASP.NET Core MVC, EF Core, SQL Server, ASP.NET Core Identity, JavaScript, CSS, xUnit, GitHub Actions, Azure.

| Project | What it holds |
|---|---|
| `ProjectAma.core` | Entities, interfaces and the plan and revision rules. No packages. |
| `ProjectAma.Infrastructure` | EF Core, migrations, seed data, services, the Claude client |
| `ProjectAma.Web` | Controllers, Razor views, CSS and JavaScript |
| `ProjectAma.Tests` | 74 tests: the rules, the services on SQLite, and the running site |

- **Rules without a database:** the calendar and the revision gaps are plain C#, so they are tested on their own.
- **Continuous deployment:** a push to `development` is built, tested and then published to Azure App Service.
- **No stored passwords:** GitHub signs in to Azure with a short-lived token, and the site reaches Azure SQL with its managed identity.
- **Security:** every query for personal data is limited to the logged-in user, antiforgery tokens on all forms, account lockout,
  limits on sign-ups and logins, and a Content Security Policy.
- **Own design system:** colours, type, spacing and motion are variables in one stylesheet, with a dark and a light theme.
  Animations stop for people who ask their device for less motion.

`ProjectAma` is the code name of the project.

## Run it

You need the .NET 10 SDK (or newer) and SQL Server LocalDB, which comes with Visual Studio.

```powershell
dotnet run --project ProjectAma.Web --launch-profile https
```

The first start creates the database and fills it. Open https://localhost:7163.

To switch on "Ask Claude", store an API key outside the code:

```powershell
dotnet user-secrets set "Claude:ApiKey" "<your key>" --project ProjectAma.Web
```

Run the tests with `dotnet test`. How to host it is in [DEPLOYMENT.md](DEPLOYMENT.md).

## Credits

Icons from [Lucide](https://lucide.dev) (ISC), fonts Figtree and Geist Mono (Open Font License), animations with
[GSAP](https://gsap.com). Parts of the code and the design were made with the help of Claude Code.

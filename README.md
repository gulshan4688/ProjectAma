# Day90

The code name of the project is ProjectAma.

A 90-day tracker for DSA interview preparation, built with ASP.NET Core MVC.

It has a 90-day plan for each of three levels, brings each solved question back for revision with
spaced repetition, and asks Claude for a hint, an explanation or a code review.

## Features

- **Three levels:** Just starting (189 questions), Interview ready (252) and Pro (126). A visitor sees each roadmap before registering.
- **Starter practice:** 82 questions with examples and copy-ready C++ and Java code that leaves one function to write
- **Dashboard:** plan progress, pace, streak, daily and weekly targets
- **90-Day Plan:** Monday fundamentals, Tuesday to Saturday new questions, Sunday revision
- **Questions:** 916 questions with search, filters, notes, and your own questions
- **Revision:** gaps of 1, 3, 7, 14 and 30 days that grow when you remember and start again when you forget
- **Companies and Topics:** the same bank by company and by topic
- **Ask Claude:** answers stream to the page, limited to 20 an hour for each user
- **Accounts:** register, log in, export, import, delete everything

## Built with

.NET 10, ASP.NET Core MVC, EF Core with SQL Server, ASP.NET Core Identity, the Anthropic C# SDK,
own CSS and JavaScript, GSAP, jQuery validation, xUnit.

| Project | What it holds |
|---|---|
| `ProjectAma.core` | Entities, interfaces and the plan and revision rules. No packages. |
| `ProjectAma.Infrastructure` | EF Core, migrations, seed data, services, the Claude client |
| `ProjectAma.Web` | Controllers, views, CSS and JavaScript |
| `ProjectAma.Tests` | Unit tests, service tests on SQLite, and tests of the running site |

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

## Design

All colours, sizes and motion are variables at the top of `ProjectAma.Web/wwwroot/css/site.css`, with the house rules
above them. The shared parts:

| Part | Where |
|---|---|
| Floating navigation, theme button, account menu | `Views/Shared/_Nav.cshtml` |
| Footer, level cards, question list, practice code | `Views/Shared/_Footer`, `_LevelPicker`, `_QuestionList`, `_Practice` |
| Icons (Lucide, ISC licence) | `Services/Icons.cs` |
| Theme, navigation, ticks, dialog | `wwwroot/js/site.js` |
| Animations | `wwwroot/js/motion.js` |
| Product pictures on the landing page, dark and light | `wwwroot/img` |

## Test it

```powershell
dotnet test
```

## Deploy it

See [DEPLOYMENT.md](DEPLOYMENT.md).

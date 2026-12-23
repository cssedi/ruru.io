# ruru

A health and fitness app for tracking workouts and the nutrition from your meals, on one screen.

The repo has two parts:

| Part | Stack | Path |
| --- | --- | --- |
| Web app | React 19, TypeScript, Vite | [`frontend/ruru-frontend`](frontend/ruru-frontend) |
| API | ASP.NET Core (.NET 10), EF Core, PostgreSQL, ASP.NET Identity, JWT | [`backend/ruru-api`](backend/ruru-api) ([architecture](backend/ruru-api/README.md)) |

## Project status

- **Auth:** register and log in are wired end to end (React form, then API, then Identity). The web app stores the returned token and sends it as a bearer token.
- **Onboarding:** after first sign-in, users see a POPIA consent notice, an 18-question setup and a short walkthrough of the app. Answers are stored on `UserProfile`.
- **Workouts:** log sets against the 500-exercise catalogue, save the session, and see or delete past ones. The unfinished workout is kept in the browser, so a refresh doesn't lose it.
- **AI training plan:** optional, limited to 5 plans per person every 30 days, and off until an Anthropic API key is set.
- **Settings:** see and change setup answers, and withdraw either consent.
- **Food:** hidden behind `FOOD_ENABLED` in `src/features.ts` until meals can be saved. There's no API or database for it yet.

## Repository layout

```
ruru.io/
├── backend/ruru-api/
│   ├── Program.cs            # service registration, auth, CORS, Swagger
│   ├── Migrations/           # EF Core migrations
│   └── src/
│       ├── controller/       # API controllers (Auth, Workout)
│       ├── services/         # business logic
│       ├── repositories/     # data access
│       ├── model/            # EF Core entities (User, Workout, Exercise, WorkoutExercise)
│       ├── data/             # RuruDbContext
│       ├── DTOs/             # request/response shapes
│       └── common/           # shared types (Result)
├── frontend/ruru-frontend/   # React web app
├── deploy/                   # containers and the script that updates the server
├── infra/                    # Terraform for AWS (see infra/README.md)
└── docs/rurugileERD.drawio   # database ERD (open with diagrams.net)
```

## Getting started

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- Node.js 20.19+ or 22.12+
- PostgreSQL running locally
- EF Core CLI: `dotnet tool install --global dotnet-ef`

### 1. Run the API

```bash
cd backend/ruru-api

# Keep secrets out of appsettings.json and in .NET user secrets
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=ruru;Username=<user>;Password=<password>"
dotnet user-secrets set "Api:Key" "<a long random signing key>"

dotnet ef database update            # create/upgrade the database
dotnet run --launch-profile http     # serves http://localhost:5266
```

In Development, Swagger UI is at <http://localhost:5266/swagger> and the OpenAPI document at `/openapi/v1.json`.

On startup the API creates any missing roles from the `UserRole` enum (`Admin`, `User`).

### 2. Run the web app

```bash
cd frontend/ruru-frontend
npm install
npm run dev
```

Vite forwards requests on `/api` to the API at `http://localhost:5266` (see `vite.config.ts`), so start the API first.

## API endpoints

| Method | Route | Purpose |
| --- | --- | --- |
| `POST` | `/api/Auth/register` | Create an account |
| `POST` | `/api/Auth/login` | Sign in and receive a token |
| `POST` | `/api/Auth/forgot-password` | Email a password reset link |
| `POST` | `/api/Auth/reset-password` | Set a new password from the emailed link |
| `GET` | `/api/Workout` | The signed-in user's workouts with their sets, newest first, 20 at a time; `before` (a date) gets older ones |
| `POST` | `/api/Workout` | Save a finished workout |
| `DELETE` | `/api/Workout/{id}` | Delete a workout |
| `GET` | `/api/Exercise` | The exercise catalogue; optional `equipmentGroup` and `search` filters |
| `GET` | `/api/Onboarding` | The signed-in user's consent status, onboarding status and answers |
| `PUT` | `/api/Onboarding` | Save answers (replaces all of them; needs consent) |
| `POST` | `/api/Onboarding/complete` | Check the required answers and finish onboarding |
| `POST` | `/api/Onboarding/skip` | Finish onboarding without saving health details |
| `POST` | `/api/Onboarding/consent` | Record consent to process health details |
| `DELETE` | `/api/Onboarding/consent` | Withdraw consent and delete the stored answers |

Everything except `/api/Auth` needs a bearer token from register or login.

Swagger has the full request and response shapes.

## Database migrations

Run these from `backend/ruru-api`:

```bash
dotnet ef migrations add <Name>    # after changing entities in src/model
dotnet ef database update
```

## Conventions

- **Frontend routing** is a small hash router in `src/App.tsx`: `#/`, `#/login`, `#/signup`, `#/forgot`, `#/reset`, `#/app`, `#/settings`.
- **Frontend forms** use React 19 actions (`useActionState`); see `src/pages/Auth.tsx`.

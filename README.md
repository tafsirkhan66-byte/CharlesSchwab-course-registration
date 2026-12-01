# Course registration: one-offering waitlist

A minimal .NET console app for enrollment, drops, status checks, prerequisite validation, and FIFO waitlist promotion for one course offering. State is held in memory and resets when the process exits.

## Requirements

- .NET 10 SDK

## Run

```sh
dotnet run --project src/CourseRegistration
```

The sample offers IDs `ST-101`–`ST-106` for `DS-204` (with `ST-104` missing the prerequisite).

Choose a numbered option: **1** enroll, **2** drop or cancel a waitlist request, **3** check learner status, **4** view enrollment and the ordered waitlist, or **0** exit. For options 1-3, enter the learner ID when prompted. The menu shows filled seats, available seats, and the number waiting.

Text commands still work: `enroll ST-101`, `status ST-101`, `drop ST-101`, and `quit`.

## Test

```sh
dotnet test CourseRegistration.slnx
```

## Structure

The console project separates `Presentation` (menu and commands), `Application` (service and repository contracts), `Domain` (results and snapshots), and `Infrastructure` (in-memory repository). `Program.cs` wires singleton dependencies through .NET's dependency-injection container. Business rules, storage, and interaction are separate; no database is required.

This design supports extension and testing through interfaces. It remains a single-process prototype, not a distributed or persistent system; see the design notes for scaling limitations.

See [docs/design.md](docs/design.md) for behavior and assumptions, and [docs/ai-use.md](docs/ai-use.md) for the AI-use and verification record.

# Design specification

## Boundary and data

The application uses logical layers within one console project:

- **Presentation:** `RegistrationConsole` displays menus and reads input; `EnrollmentCommandHandler` translates commands and formats results. Injected `TextReader` and `TextWriter` allow console interactions to be tested without a real terminal.
- **Application:** `CourseRegistrationService` implements `IRegistrationService` and owns eligibility checks, capacity rules, deduplication, and promotion. It accesses storage through `IRegistrationRepository`, not concrete collections.
- **Domain:** result enums, response records, and snapshots describe the service contract without console or storage dependencies.
- **Infrastructure:** `MemoryRegistrationRepository` implements the repository contract and owns the offering's capacity, learner prerequisite status, enrollment set, and ordered waitlist.

`Program.cs` is the composition root. It registers repository, service, command handler, and console as singletons with `Microsoft.Extensions.DependencyInjection`, validates the registrations, and resolves them through the container. Constructor injection connects the layers. One repository instance represents one offering for the lifetime of the console session.

`Enroll`, `Drop`, and `GetStatus` return explicit outcomes; waitlist positions and promotion details are included where relevant. Snapshots contain copies, not live storage collections.

## Rules and invariants

- Learner IDs must not be null, empty, or whitespace.
- A learner must be known and have a completed prerequisite before joining the offering or waitlist. Unknown learners and known learners missing the prerequisite are reported separately.
- A learner can be enrolled or waitlisted at most once.
- Enrolled count never exceeds capacity; available seats equal capacity minus enrolled count.
- When full, eligible learners join at the back of the queue.
- A successful drop opens a seat and scans the queue from the front. The first learner whose prerequisite is still complete is promoted.
- **Eligibility policy:** a waitlisted learner who is ineligible when promotion is attempted is skipped for that promotion attempt but stays in the queue at their original position. Eligibility is rechecked when a later seat opens.
- Dropping an enrolled learner opens a seat and promotes the earliest eligible learner. A learner may also drop their own waitlist request without affecting capacity.
- Invalid requests and drops for learners not enrolled or waiting return explicit results without changing registration state.

## Concurrency and persistence

The application service uses the repository's `ExecuteExclusively` boundary for each complete synchronous workflow, including eligibility checks and drop/promotion. The in-memory implementation owns a private lock; individual repository methods also synchronize on it. Multiple services using the same repository therefore share synchronization rather than overbooking through independent locks. Snapshots are taken under the same lock. Exceptions propagate; exclusive execution does not promise rollback.

This prototype is single-process and in-memory: it does not persist across restarts or coordinate multiple application instances. A database implementation would need transactional isolation, uniqueness constraints, failure rollback, and a review of the synchronous repository contract; simply changing the DI registration is not enough for distributed scaling. No database or generic repository framework has been added.

## SOLID and extensibility

- **Single responsibility:** presentation handles interaction, the application service handles registration rules, and the repository handles stored state and synchronization.
- **Open/closed and dependency inversion:** the service depends on `IRegistrationRepository`, while presentation depends on `IRegistrationService`. Alternative implementations can be injected without embedding infrastructure choices in those clients.
- **Liskov substitution:** replacements must preserve result semantics, snapshot isolation, FIFO order, and exclusive workflow execution. Current tests verify the in-memory implementation, not hypothetical future adapters.
- **Interface segregation:** the interfaces cover this offering's workflow and storage needs rather than exposing generic CRUD, database connections, or unrelated features.

These are logical layers in one project, not separately compiled modules. The design supports extension and testability, not unlimited throughput: writes for one offering are serialized for correctness, queue scans are linear, and all state resides in memory.

## Tradeoffs and limits

The known learner set and prerequisite status stand in for the starter project's data model, which was not present. There is no course catalog, identity integration, frontend, database, or multi-offering behavior. If an ineligible learner later becomes eligible while a seat is already available, a new eligible learner can take it first; this prototype does not add a separate fairness policy for that edge case.

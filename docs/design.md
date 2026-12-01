# Design specification

## Boundary and data

`CourseRegistrationService` owns the state and operations for one offering. It accepts a positive capacity, tracks known learners' prerequisite status, enrollments, and a FIFO waitlist. `Enroll`, `Drop`, and `GetStatus` return explicit outcomes; waitlist positions and promotion details are included where relevant. `GetSnapshot` returns a copy of the offering state. `EnrollmentCommandHandler` translates console commands into service calls and readable results.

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

All state reads and transitions use one private lock, so enrollment, drop/promotion, eligibility updates, and snapshots are atomic within this process. This prototype is single-process and in-memory: it does not persist across restarts or coordinate multiple application instances. A production implementation would require durable storage and transactional or equivalent concurrency control.

## Tradeoffs and limits

The known learner set and prerequisite status stand in for the starter project's data model, which was not present. There is no course catalog, identity integration, frontend, database, or multi-offering behavior. If an ineligible learner later becomes eligible while a seat is already available, a new eligible learner can take it first; this prototype does not add a separate fairness policy for that edge case.

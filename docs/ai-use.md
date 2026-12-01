# AI-assisted engineering record

## Prompts and contribution

1. **Prompt:** The supplied assessment document, followed by “can we create this in .net”.  
   **Response summary:** Confirmed that .NET is suitable and that the assessment needs only a small runnable service or CLI, focused tests, and no frontend/database unless required by a starter.  
   **Decision:** Accepted. This shaped the implementation as a minimal console demonstration with an in-memory service and tests.

2. **Prompt:** “please go ahead complete this project with minimal changes and as per the docuemnt”.  
   **Response summary:** The workspace was empty, so the fallback implementation was selected; prerequisites are explicit, ineligible waitlisted learners are skipped and removed, and state transitions are locked.  
   **Decision:** Accepted with review and implementation details refined in code: result enums make duplicate/invalid operations explicit, snapshots copy state, and prerequisite status is rechecked during promotion. No starter-specific patterns could be reused because no starter files were present.

3. **Reference reviewed:** [CharlesSchwabAIAssement](https://github.com/Sriram496/CharlesSchwabAIAssement).  
   **Response summary:** The reference demonstrates useful console behavior, including status lookup, waitlist cancellation, unknown-learner handling, queue positions, and promotion feedback.  
   **Decision:** Implemented those user-facing capabilities with this project's own types, files, and in-memory logic. The service and handler names, internal data structures, and file organization are distinct; the example offering and learner identifiers are also different. No source code was copied. Larger storage abstractions and unrelated infrastructure were not adopted because the task is scoped to one in-memory offering.

4. **Prompt:** “it should have all the feauture but it should not copy the exact file name and class” and “make sure our project shouldn't be seems like it is exact copy of the git projects”.  
   **Response summary:** Keep the reference's user-facing feature coverage, but ensure the implementation is independently structured and recognizable as this project.  
   **Decision:** Added status and waitlist cancellation operations, explicit unknown-learner outcomes, and queue/promotion feedback. Kept our own service/handler types, file layout, sample offering, and data. For ineligible waitlisted learners, the policy is to skip promotion but retain their queue position; tests verify it.

5. **Prompt:** "can we ask and display input and output more user friendly".  
   **Response summary:** Add a numbered menu, separate learner-ID prompts, seat counts, an ordered waitlist view, and clearly labeled results.  
   **Decision:** Implemented in `Program.cs` without changing the domain rules or removing text commands. Verification uses the existing tests and scripted console sessions covering menu actions, invalid input, promotion, and end-of-input.

6. **Prompts:** "but atleast we should also follow the layered architecture", "or try repository design pattern", and "and use dependency injection".
   **Response summary:** Separate presentation, application rules, domain contracts, and infrastructure; inject a repository into the service and a service interface into the command handler.
   **Decision:** Implemented logical layers in the existing project and used the .NET dependency-injection container at startup. The repository owns synchronization so separate service instances cannot accidentally use independent locks over the same state. Added focused tests for shared-repository concurrency and snapshot isolation; retained the existing behavior tests. Earlier decisions not to add storage abstractions were superseded by this explicit request. No database, generic repository framework, or extra application projects were added.

7. **Prompt:** "it should be scalable, and follow solid principles".
   **Response summary:** Keep the business layer dependent on abstractions, encapsulate synchronization behind exclusive repository execution, and separate console interaction from dependency wiring. Do not equate extensibility with production-scale guarantees.
   **Decision:** Added an injectable console with testable input/output and kept the repository lock private. Documented the SOLID mapping and the remaining single-process, linear-queue, in-memory limitations. Did not add distributed infrastructure or a configurable policy engine because those exceed the assessment scope.

## Files and verification

AI-assisted implementation informed `src/CourseRegistration/`, `tests/CourseRegistration.Tests/`, `README.md`, and this design/use record. The implementation and tests should be reviewed as ordinary code; the assessment's core behaviors are verified with:

```sh
dotnet test CourseRegistration.slnx
dotnet run --project src/CourseRegistration
```

Tests cover capacity, waitlist deduplication and cancellation, FIFO promotion, rechecking and skipping an ineligible learner, prerequisite rejection, unknown and invalid learners, status and queue positions, invalid and repeated drops, invalid capacity, and concurrent duplicate enrollment. No credentials or sensitive data were used.

After the layered/repository/DI refactor, `dotnet test CourseRegistration.slnx` passed all 18 tests. These include two services sharing a repository under concurrent enrollment, snapshot isolation, injectable console interactions, and end-of-input handling. A separate scripted `dotnet run --no-build --project src/CourseRegistration` session verified DI container startup, a full offering, queue order, waitlist cancellation, promotion feedback, status lookup, rejected prerequisites, missing IDs, and unknown learners. These are AI-run checks; the candidate's independent review is still required.

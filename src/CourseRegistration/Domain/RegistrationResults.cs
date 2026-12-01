namespace CourseRegistration.Domain;

public enum EnrollmentResult
{
    Enrolled,
    Waitlisted,
    AlreadyEnrolled,
    AlreadyWaitlisted,
    PrerequisiteNotMet,
    UnknownLearner,
    InvalidLearnerId
}

public sealed record EnrollmentResponse(
    EnrollmentResult Result,
    int? WaitlistPosition = null);

public enum DropResult
{
    Dropped,
    RemovedFromWaitlist,
    NotEnrolled,
    UnknownLearner,
    InvalidLearnerId
}

public sealed record DropResponse(
    DropResult Result,
    string? PromotedLearnerId = null);

public enum RegistrationState
{
    Enrolled,
    Waitlisted,
    NotRegistered,
    UnknownLearner,
    InvalidLearnerId
}

public sealed record RegistrationStatus(
    RegistrationState State,
    int? WaitlistPosition = null);

public enum PrerequisiteUpdateResult
{
    Updated,
    InvalidLearnerId
}

public sealed record RegistrationSnapshot(
    int Capacity,
    IReadOnlyList<string> EnrolledLearners,
    IReadOnlyList<string> WaitlistedLearners)
{
    public int AvailableSeats => Capacity - EnrolledLearners.Count;
}

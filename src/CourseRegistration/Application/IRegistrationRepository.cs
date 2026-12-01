namespace CourseRegistration.Application;

public interface IRegistrationRepository
{
    // Serializes a complete synchronous workflow against other operations on this offering.
    // Exceptions propagate; this contract does not promise rollback.
    T ExecuteExclusively<T>(Func<T> operation);
    int Capacity { get; }
    int EnrolledCount { get; }
    bool? GetPrerequisiteStatus(string learnerId);
    void SetPrerequisiteStatus(string learnerId, bool completed);
    bool IsEnrolled(string learnerId);
    void AddEnrollment(string learnerId);
    bool RemoveEnrollment(string learnerId);
    void AddToWaitlist(string learnerId);
    bool RemoveFromWaitlist(string learnerId);
    IReadOnlyList<string> GetEnrollments();
    IReadOnlyList<string> GetWaitlist();
}

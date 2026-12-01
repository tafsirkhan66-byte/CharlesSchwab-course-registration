namespace CourseRegistration;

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

public sealed class CourseRegistrationService
{
    private readonly object _gate = new();
    private readonly int _capacity;
    private readonly HashSet<string> _enrolled = new(StringComparer.Ordinal);
    private readonly List<string> _waitlist = [];
    private readonly HashSet<string> _waitlisted = new(StringComparer.Ordinal);
    private readonly Dictionary<string, bool> _prerequisiteStatus = new(StringComparer.Ordinal);

    public CourseRegistrationService(int capacity)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);
        _capacity = capacity;
    }

    public PrerequisiteUpdateResult SetPrerequisiteStatus(string learnerId, bool completed)
    {
        if (string.IsNullOrWhiteSpace(learnerId))
        {
            return PrerequisiteUpdateResult.InvalidLearnerId;
        }

        lock (_gate)
        {
            _prerequisiteStatus[learnerId] = completed;
            return PrerequisiteUpdateResult.Updated;
        }
    }

    public EnrollmentResponse Enroll(string learnerId)
    {
        if (string.IsNullOrWhiteSpace(learnerId))
        {
            return new EnrollmentResponse(EnrollmentResult.InvalidLearnerId);
        }

        lock (_gate)
        {
            if (!_prerequisiteStatus.TryGetValue(learnerId, out var completed))
            {
                return new EnrollmentResponse(EnrollmentResult.UnknownLearner);
            }

            if (_enrolled.Contains(learnerId))
            {
                return new EnrollmentResponse(EnrollmentResult.AlreadyEnrolled);
            }

            if (_waitlisted.Contains(learnerId))
            {
                return new EnrollmentResponse(
                    EnrollmentResult.AlreadyWaitlisted,
                    _waitlist.IndexOf(learnerId) + 1);
            }

            if (!completed)
            {
                return new EnrollmentResponse(EnrollmentResult.PrerequisiteNotMet);
            }

            if (_enrolled.Count < _capacity)
            {
                _enrolled.Add(learnerId);
                return new EnrollmentResponse(EnrollmentResult.Enrolled);
            }

            _waitlist.Add(learnerId);
            _waitlisted.Add(learnerId);
            return new EnrollmentResponse(EnrollmentResult.Waitlisted, _waitlist.Count);
        }
    }

    public DropResponse Drop(string learnerId)
    {
        if (string.IsNullOrWhiteSpace(learnerId))
        {
            return new DropResponse(DropResult.InvalidLearnerId);
        }

        lock (_gate)
        {
            if (!_prerequisiteStatus.ContainsKey(learnerId))
            {
                return new DropResponse(DropResult.UnknownLearner);
            }

            if (_enrolled.Remove(learnerId))
            {
                return new DropResponse(DropResult.Dropped, PromoteNextEligibleLearner());
            }

            var waitlistIndex = _waitlist.IndexOf(learnerId);
            if (waitlistIndex >= 0)
            {
                _waitlist.RemoveAt(waitlistIndex);
                _waitlisted.Remove(learnerId);
                return new DropResponse(DropResult.RemovedFromWaitlist);
            }

            return new DropResponse(DropResult.NotEnrolled);
        }
    }

    public RegistrationStatus GetStatus(string learnerId)
    {
        if (string.IsNullOrWhiteSpace(learnerId))
        {
            return new RegistrationStatus(RegistrationState.InvalidLearnerId);
        }

        lock (_gate)
        {
            if (!_prerequisiteStatus.ContainsKey(learnerId))
            {
                return new RegistrationStatus(RegistrationState.UnknownLearner);
            }

            if (_enrolled.Contains(learnerId))
            {
                return new RegistrationStatus(RegistrationState.Enrolled);
            }

            var waitlistIndex = _waitlist.IndexOf(learnerId);
            return waitlistIndex >= 0
                ? new RegistrationStatus(RegistrationState.Waitlisted, waitlistIndex + 1)
                : new RegistrationStatus(RegistrationState.NotRegistered);
        }
    }

    public RegistrationSnapshot GetSnapshot()
    {
        lock (_gate)
        {
            return new RegistrationSnapshot(
                _capacity,
                _enrolled.ToArray(),
                _waitlist.ToArray());
        }
    }

    private string? PromoteNextEligibleLearner()
    {
        for (var index = 0; index < _waitlist.Count; index++)
        {
            var learnerId = _waitlist[index];
            if (!_prerequisiteStatus.TryGetValue(learnerId, out var completed) || !completed)
            {
                continue;
            }

            _waitlist.RemoveAt(index);
            _waitlisted.Remove(learnerId);
            _enrolled.Add(learnerId);
            return learnerId;
        }

        return null;
    }
}

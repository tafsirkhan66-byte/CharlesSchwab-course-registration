using CourseRegistration.Application;

namespace CourseRegistration.Infrastructure;

public sealed class MemoryRegistrationRepository : IRegistrationRepository
{
    private readonly object _gate = new();
    private readonly HashSet<string> _enrolled = new(StringComparer.Ordinal);
    private readonly List<string> _waitlist = [];
    private readonly Dictionary<string, bool> _prerequisiteStatus = new(StringComparer.Ordinal);

    public MemoryRegistrationRepository(int capacity)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);
        Capacity = capacity;
    }

    public int Capacity { get; }

    public T ExecuteExclusively<T>(Func<T> operation)
    {
        ArgumentNullException.ThrowIfNull(operation);
        lock (_gate)
        {
            return operation();
        }
    }

    public int EnrolledCount
    {
        get
        {
            lock (_gate)
            {
                return _enrolled.Count;
            }
        }
    }

    public bool? GetPrerequisiteStatus(string learnerId)
    {
        lock (_gate)
        {
            return _prerequisiteStatus.TryGetValue(learnerId, out var completed) ? completed : null;
        }
    }

    public void SetPrerequisiteStatus(string learnerId, bool completed)
    {
        lock (_gate)
        {
            _prerequisiteStatus[learnerId] = completed;
        }
    }

    public bool IsEnrolled(string learnerId)
    {
        lock (_gate)
        {
            return _enrolled.Contains(learnerId);
        }
    }

    public void AddEnrollment(string learnerId)
    {
        lock (_gate)
        {
            if (!_enrolled.Add(learnerId))
            {
                throw new InvalidOperationException($"Learner '{learnerId}' is already enrolled.");
            }
        }
    }

    public bool RemoveEnrollment(string learnerId)
    {
        lock (_gate)
        {
            return _enrolled.Remove(learnerId);
        }
    }

    public void AddToWaitlist(string learnerId)
    {
        lock (_gate)
        {
            if (_waitlist.Contains(learnerId))
            {
                throw new InvalidOperationException($"Learner '{learnerId}' is already waitlisted.");
            }
            _waitlist.Add(learnerId);
        }
    }

    public bool RemoveFromWaitlist(string learnerId)
    {
        lock (_gate)
        {
            return _waitlist.Remove(learnerId);
        }
    }

    public IReadOnlyList<string> GetEnrollments()
    {
        lock (_gate)
        {
            return _enrolled.ToArray();
        }
    }

    public IReadOnlyList<string> GetWaitlist()
    {
        lock (_gate)
        {
            return _waitlist.ToArray();
        }
    }
}

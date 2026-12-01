using CourseRegistration.Domain;

namespace CourseRegistration.Application;

public sealed class CourseRegistrationService : IRegistrationService
{
    private readonly IRegistrationRepository _repository;

    public CourseRegistrationService(IRegistrationRepository repository)
    {
        ArgumentNullException.ThrowIfNull(repository);
        _repository = repository;
    }

    public PrerequisiteUpdateResult SetPrerequisiteStatus(string learnerId, bool completed)
    {
        if (string.IsNullOrWhiteSpace(learnerId))
        {
            return PrerequisiteUpdateResult.InvalidLearnerId;
        }

        return _repository.ExecuteExclusively(() =>
        {
            _repository.SetPrerequisiteStatus(learnerId, completed);
            return PrerequisiteUpdateResult.Updated;
        });
    }

    public EnrollmentResponse Enroll(string learnerId)
    {
        if (string.IsNullOrWhiteSpace(learnerId))
        {
            return new EnrollmentResponse(EnrollmentResult.InvalidLearnerId);
        }

        return _repository.ExecuteExclusively(() =>
        {
            var completed = _repository.GetPrerequisiteStatus(learnerId);
            if (completed is null)
            {
                return new EnrollmentResponse(EnrollmentResult.UnknownLearner);
            }

            if (_repository.IsEnrolled(learnerId))
            {
                return new EnrollmentResponse(EnrollmentResult.AlreadyEnrolled);
            }

            var waitlist = _repository.GetWaitlist();
            var waitlistPosition = FindPosition(waitlist, learnerId);
            if (waitlistPosition is not null)
            {
                return new EnrollmentResponse(
                    EnrollmentResult.AlreadyWaitlisted,
                    waitlistPosition);
            }

            if (completed is false)
            {
                return new EnrollmentResponse(EnrollmentResult.PrerequisiteNotMet);
            }

            if (_repository.EnrolledCount < _repository.Capacity)
            {
                _repository.AddEnrollment(learnerId);
                return new EnrollmentResponse(EnrollmentResult.Enrolled);
            }

            _repository.AddToWaitlist(learnerId);
            return new EnrollmentResponse(EnrollmentResult.Waitlisted, waitlist.Count + 1);
        });
    }

    public DropResponse Drop(string learnerId)
    {
        if (string.IsNullOrWhiteSpace(learnerId))
        {
            return new DropResponse(DropResult.InvalidLearnerId);
        }

        return _repository.ExecuteExclusively(() =>
        {
            if (_repository.GetPrerequisiteStatus(learnerId) is null)
            {
                return new DropResponse(DropResult.UnknownLearner);
            }

            if (_repository.RemoveEnrollment(learnerId))
            {
                return new DropResponse(DropResult.Dropped, PromoteNextEligibleLearner());
            }

            if (_repository.RemoveFromWaitlist(learnerId))
            {
                return new DropResponse(DropResult.RemovedFromWaitlist);
            }

            return new DropResponse(DropResult.NotEnrolled);
        });
    }

    public RegistrationStatus GetStatus(string learnerId)
    {
        if (string.IsNullOrWhiteSpace(learnerId))
        {
            return new RegistrationStatus(RegistrationState.InvalidLearnerId);
        }

        return _repository.ExecuteExclusively(() =>
        {
            if (_repository.GetPrerequisiteStatus(learnerId) is null)
            {
                return new RegistrationStatus(RegistrationState.UnknownLearner);
            }

            if (_repository.IsEnrolled(learnerId))
            {
                return new RegistrationStatus(RegistrationState.Enrolled);
            }

            var position = FindPosition(_repository.GetWaitlist(), learnerId);
            return position is not null
                ? new RegistrationStatus(RegistrationState.Waitlisted, position)
                : new RegistrationStatus(RegistrationState.NotRegistered);
        });
    }

    public RegistrationSnapshot GetSnapshot()
    {
        return _repository.ExecuteExclusively(() =>
        {
            return new RegistrationSnapshot(
                _repository.Capacity,
                _repository.GetEnrollments(),
                _repository.GetWaitlist());
        });
    }

    private string? PromoteNextEligibleLearner()
    {
        foreach (var learnerId in _repository.GetWaitlist())
        {
            if (_repository.GetPrerequisiteStatus(learnerId) is not true)
            {
                continue;
            }

            _repository.RemoveFromWaitlist(learnerId);
            _repository.AddEnrollment(learnerId);
            return learnerId;
        }

        return null;
    }

    private static int? FindPosition(IReadOnlyList<string> waitlist, string learnerId)
    {
        for (var index = 0; index < waitlist.Count; index++)
        {
            if (waitlist[index] == learnerId)
            {
                return index + 1;
            }
        }
        return null;
    }
}

using CourseRegistration.Domain;

namespace CourseRegistration.Application;

public interface IRegistrationService
{
    PrerequisiteUpdateResult SetPrerequisiteStatus(string learnerId, bool completed);
    EnrollmentResponse Enroll(string learnerId);
    DropResponse Drop(string learnerId);
    RegistrationStatus GetStatus(string learnerId);
    RegistrationSnapshot GetSnapshot();
}

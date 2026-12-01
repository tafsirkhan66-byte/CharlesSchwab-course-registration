using CourseRegistration.Application;
using CourseRegistration.Domain;

namespace CourseRegistration.Presentation;

public sealed class EnrollmentCommandHandler(IRegistrationService registration)
{
    public string Handle(string commandLine)
    {
        ArgumentNullException.ThrowIfNull(commandLine);
        var parts = commandLine.Split((char[]?)null, 2, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0)
        {
            return "Unknown command. Use: enroll <learnerId>, drop <learnerId>, status <learnerId>, quit.";
        }

        var learnerId = parts.Length > 1 ? parts[1].Trim() : string.Empty;
        return parts[0].ToLowerInvariant() switch
        {
            "enroll" => FormatEnroll(learnerId, registration.Enroll(learnerId)),
            "drop" => FormatDrop(learnerId, registration.Drop(learnerId)),
            "status" => FormatStatus(learnerId, registration.GetStatus(learnerId)),
            _ => "Unknown command. Use: enroll <learnerId>, drop <learnerId>, status <learnerId>, quit."
        };
    }

    private static string FormatEnroll(string learnerId, EnrollmentResponse response) => response.Result switch
    {
        EnrollmentResult.Enrolled => $"{learnerId} is enrolled.",
        EnrollmentResult.Waitlisted => $"{learnerId} joined the waitlist at position {response.WaitlistPosition}.",
        EnrollmentResult.AlreadyEnrolled => $"{learnerId} is already enrolled. No change.",
        EnrollmentResult.AlreadyWaitlisted => $"{learnerId} is already on the waitlist at position {response.WaitlistPosition}. No change.",
        EnrollmentResult.PrerequisiteNotMet => $"Rejected: {learnerId} has not met the prerequisite.",
        EnrollmentResult.UnknownLearner => $"Rejected: unknown learner '{learnerId}'.",
        EnrollmentResult.InvalidLearnerId => "Rejected: provide a learner ID.",
        _ => throw new InvalidOperationException($"Unhandled enrollment result: {response.Result}.")
    };

    private static string FormatDrop(string learnerId, DropResponse response) => response.Result switch
    {
        DropResult.Dropped when response.PromotedLearnerId is null => $"{learnerId} is dropped. No eligible learner was promoted.",
        DropResult.Dropped => $"{learnerId} is dropped. {response.PromotedLearnerId} was promoted.",
        DropResult.RemovedFromWaitlist => $"{learnerId} was removed from the waitlist.",
        DropResult.NotEnrolled => $"Rejected: {learnerId} is not enrolled or waitlisted.",
        DropResult.UnknownLearner => $"Rejected: unknown learner '{learnerId}'.",
        DropResult.InvalidLearnerId => "Rejected: provide a learner ID.",
        _ => throw new InvalidOperationException($"Unhandled drop result: {response.Result}.")
    };

    private static string FormatStatus(string learnerId, RegistrationStatus status) => status.State switch
    {
        RegistrationState.Enrolled => $"{learnerId} is enrolled.",
        RegistrationState.Waitlisted => $"{learnerId} is waitlisted at position {status.WaitlistPosition}.",
        RegistrationState.NotRegistered => $"{learnerId} is not enrolled or waitlisted.",
        RegistrationState.UnknownLearner => $"Rejected: unknown learner '{learnerId}'.",
        RegistrationState.InvalidLearnerId => "Rejected: provide a learner ID.",
        _ => throw new InvalidOperationException($"Unhandled registration state: {status.State}.")
    };
}

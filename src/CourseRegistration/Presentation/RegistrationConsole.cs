using CourseRegistration.Application;

namespace CourseRegistration.Presentation;

public sealed class RegistrationConsole(
    IRegistrationService registration,
    EnrollmentCommandHandler commands,
    TextReader input,
    TextWriter output)
{
    public void Run(string offeringId, IReadOnlyList<(string Id, bool PrerequisiteMet)> learners)
    {
        output.WriteLine("=== Course Registration ===");
        output.WriteLine($"Offering: {offeringId}");
        output.WriteLine("Sample learners:");
        foreach (var (learnerId, prerequisiteMet) in learners)
        {
            output.WriteLine($"  {learnerId} - Prerequisite {(prerequisiteMet ? "completed" : "not completed")}");
        }
        output.WriteLine("Data is kept only until you exit.");

        while (true)
        {
            var snapshot = registration.GetSnapshot();
            output.WriteLine();
            output.WriteLine($"Seats: {snapshot.EnrolledLearners.Count}/{snapshot.Capacity} filled | Available: {snapshot.AvailableSeats} | Waiting: {snapshot.WaitlistedLearners.Count}");
            output.WriteLine("1. Enroll a learner");
            output.WriteLine("2. Drop enrollment or cancel a waitlist request");
            output.WriteLine("3. Check a learner's status");
            output.WriteLine("4. View enrolled learners and waitlist");
            output.WriteLine("0. Exit");
            output.Write("Choose an option (or enter a command such as 'enroll ST-101'): ");
            var line = input.ReadLine();
            if (line is null || line.Trim() == "0" || line.Trim().Equals("quit", StringComparison.OrdinalIgnoreCase))
            {
                break;
            }

            var choice = line.Trim();
            if (choice == "4")
            {
                output.WriteLine();
                output.WriteLine($"Enrolled: {(snapshot.EnrolledLearners.Count == 0 ? "None" : string.Join(", ", snapshot.EnrolledLearners.Order()))}");
                output.WriteLine("Waitlist (first in line shown first):");
                if (snapshot.WaitlistedLearners.Count == 0)
                {
                    output.WriteLine("  No learners waiting.");
                }
                for (var index = 0; index < snapshot.WaitlistedLearners.Count; index++)
                {
                    output.WriteLine($"  {index + 1}. {snapshot.WaitlistedLearners[index]}");
                }
                continue;
            }

            var command = choice switch
            {
                "1" => "enroll",
                "2" => "drop",
                "3" => "status",
                _ => null
            };

            if (command is not null)
            {
                output.Write("Enter learner ID (for example ST-101): ");
                var learnerId = input.ReadLine();
                if (learnerId is null)
                {
                    break;
                }
                line = $"{command} {learnerId}";
            }

            output.WriteLine();
            output.WriteLine($"Result: {commands.Handle(line)}");
        }

        output.WriteLine("Goodbye! Session data has not been saved.");
    }
}

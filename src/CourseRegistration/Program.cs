using CourseRegistration;

var offeringId = "DS-204";
var registration = new CourseRegistrationService(capacity: 3);
var learners = new (string Id, bool PrerequisiteMet)[]
{
    ("ST-101", true), ("ST-102", true), ("ST-103", true),
    ("ST-104", false), ("ST-105", true), ("ST-106", true)
};

foreach (var (learnerId, prerequisiteMet) in learners)
{
    registration.SetPrerequisiteStatus(learnerId, prerequisiteMet);
}

var commands = new EnrollmentCommandHandler(registration);
Console.WriteLine("=== Course Registration ===");
Console.WriteLine($"Offering: {offeringId}");
Console.WriteLine("Sample learners:");
foreach (var (learnerId, prerequisiteMet) in learners)
{
    Console.WriteLine($"  {learnerId} - Prerequisite {(prerequisiteMet ? "completed" : "not completed")}");
}
Console.WriteLine("Data is kept only until you exit.");

while (true)
{
    var snapshot = registration.GetSnapshot();
    Console.WriteLine();
    Console.WriteLine($"Seats: {snapshot.EnrolledLearners.Count}/{snapshot.Capacity} filled | Available: {snapshot.AvailableSeats} | Waiting: {snapshot.WaitlistedLearners.Count}");
    Console.WriteLine("1. Enroll a learner");
    Console.WriteLine("2. Drop enrollment or cancel a waitlist request");
    Console.WriteLine("3. Check a learner's status");
    Console.WriteLine("4. View enrolled learners and waitlist");
    Console.WriteLine("0. Exit");
    Console.Write("Choose an option (or enter a command such as 'enroll ST-101'): ");
    var line = Console.ReadLine();
    if (line is null || line.Trim() == "0" || line.Trim().Equals("quit", StringComparison.OrdinalIgnoreCase))
    {
        break;
    }

    var choice = line.Trim();
    if (choice == "4")
    {
        Console.WriteLine();
        Console.WriteLine($"Enrolled: {(snapshot.EnrolledLearners.Count == 0 ? "None" : string.Join(", ", snapshot.EnrolledLearners.Order()))}");
        Console.WriteLine("Waitlist (first in line shown first):");
        if (snapshot.WaitlistedLearners.Count == 0)
        {
            Console.WriteLine("  No learners waiting.");
        }
        for (var index = 0; index < snapshot.WaitlistedLearners.Count; index++)
        {
            Console.WriteLine($"  {index + 1}. {snapshot.WaitlistedLearners[index]}");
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
        Console.Write("Enter learner ID (for example ST-101): ");
        var learnerId = Console.ReadLine();
        if (learnerId is null)
        {
            break;
        }
        line = $"{command} {learnerId}";
    }

    Console.WriteLine();
    Console.WriteLine($"Result: {commands.Handle(line)}");
}

Console.WriteLine("Goodbye! Session data has not been saved.");

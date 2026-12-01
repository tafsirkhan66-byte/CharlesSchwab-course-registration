using CourseRegistration.Application;
using CourseRegistration.Domain;
using CourseRegistration.Infrastructure;
using CourseRegistration.Presentation;

namespace CourseRegistration.Tests;

public class RegistrationConsoleTests
{
    [Fact]
    public void MenuPromptsAndCommandsUseTheSameRegistrationService()
    {
        var service = new CourseRegistrationService(new MemoryRegistrationRepository(capacity: 1));
        var learners = new[] { (Id: "ST-101", PrerequisiteMet: true), (Id: "ST-102", PrerequisiteMet: true) };
        foreach (var (learnerId, prerequisiteMet) in learners)
        {
            service.SetPrerequisiteStatus(learnerId, prerequisiteMet);
        }
        using var input = new StringReader("1\nST-101\nenroll ST-102\n4\n2\nST-101\n3\nST-102\n0\n");
        using var output = new StringWriter();
        var console = new RegistrationConsole(service, new EnrollmentCommandHandler(service), input, output);

        console.Run("DS-204", learners);

        Assert.Equal(RegistrationState.Enrolled, service.GetStatus("ST-102").State);
        Assert.Contains("Enter learner ID", output.ToString());
        Assert.Contains("1. ST-102", output.ToString());
        Assert.Contains("ST-102 was promoted.", output.ToString());
        Assert.Contains("Result: ST-102 is enrolled.", output.ToString());
    }

    [Theory]
    [InlineData("")]
    [InlineData("1\n")]
    public void EndOfInputExitsWithoutChangingRegistration(string text)
    {
        var service = new CourseRegistrationService(new MemoryRegistrationRepository(capacity: 1));
        using var input = new StringReader(text);
        using var output = new StringWriter();
        var console = new RegistrationConsole(service, new EnrollmentCommandHandler(service), input, output);

        console.Run("DS-204", []);

        Assert.Contains("Goodbye!", output.ToString());
        Assert.Empty(service.GetSnapshot().EnrolledLearners);
    }
}

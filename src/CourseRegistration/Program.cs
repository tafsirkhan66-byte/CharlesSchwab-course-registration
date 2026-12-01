using CourseRegistration.Application;
using CourseRegistration.Infrastructure;
using CourseRegistration.Presentation;
using Microsoft.Extensions.DependencyInjection;

var offeringId = "DS-204";
var services = new ServiceCollection();
services.AddSingleton<IRegistrationRepository>(_ => new MemoryRegistrationRepository(capacity: 3));
services.AddSingleton<IRegistrationService, CourseRegistrationService>();
services.AddSingleton<EnrollmentCommandHandler>();
services.AddSingleton<TextReader>(Console.In);
services.AddSingleton<TextWriter>(Console.Out);
services.AddSingleton<RegistrationConsole>();
using var provider = services.BuildServiceProvider(new ServiceProviderOptions
{
    ValidateOnBuild = true,
    ValidateScopes = true
});
var registration = provider.GetRequiredService<IRegistrationService>();
var learners = new (string Id, bool PrerequisiteMet)[]
{
    ("ST-101", true), ("ST-102", true), ("ST-103", true),
    ("ST-104", false), ("ST-105", true), ("ST-106", true)
};

foreach (var (learnerId, prerequisiteMet) in learners)
{
    registration.SetPrerequisiteStatus(learnerId, prerequisiteMet);
}

provider.GetRequiredService<RegistrationConsole>().Run(offeringId, learners);

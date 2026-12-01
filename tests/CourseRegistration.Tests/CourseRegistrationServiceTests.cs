using CourseRegistration;

namespace CourseRegistration.Tests;

public class CourseRegistrationServiceTests
{
    [Fact]
    public void EnrollsEligibleLearnerWhenCapacityIsAvailable()
    {
        var service = CreateService(capacity: 2, "learner-1");

        var result = service.Enroll("learner-1");

        Assert.Equal(EnrollmentResult.Enrolled, result.Result);
        Assert.Equal(new[] { "learner-1" }, service.GetSnapshot().EnrolledLearners);
        Assert.Equal(1, service.GetSnapshot().AvailableSeats);
    }

    [Fact]
    public void QueuesEligibleLearnerOnceWhenCourseIsFull()
    {
        var service = CreateService(capacity: 1, "learner-1", "learner-2");
        service.Enroll("learner-1");

        Assert.Equal(EnrollmentResult.Waitlisted, service.Enroll("learner-2").Result);
        Assert.Equal(1, service.Enroll("learner-2").WaitlistPosition);
        Assert.Equal(EnrollmentResult.AlreadyWaitlisted, service.Enroll("learner-2").Result);
        Assert.Equal(new[] { "learner-2" }, service.GetSnapshot().WaitlistedLearners);
    }

    [Fact]
    public void DropPromotesEarliestEligibleLearner()
    {
        var service = CreateService(capacity: 1, "learner-1", "learner-2", "learner-3");
        service.Enroll("learner-1");
        service.Enroll("learner-2");
        service.Enroll("learner-3");

        var result = service.Drop("learner-1");
        var snapshot = service.GetSnapshot();

        Assert.Equal(DropResult.Dropped, result.Result);
        Assert.Equal("learner-2", result.PromotedLearnerId);
        Assert.Equal(new[] { "learner-2" }, snapshot.EnrolledLearners);
        Assert.Equal(new[] { "learner-3" }, snapshot.WaitlistedLearners);
        Assert.Equal(0, snapshot.AvailableSeats);
    }

    [Fact]
    public void SkipsButRetainsWaitlistedLearnerWhosePrerequisiteIsNoLongerMet()
    {
        var service = CreateService(capacity: 1, "learner-1", "learner-2", "learner-3");
        service.Enroll("learner-1");
        service.Enroll("learner-2");
        service.Enroll("learner-3");
        service.SetPrerequisiteStatus("learner-2", completed: false);

        service.Drop("learner-1");
        var snapshot = service.GetSnapshot();

        Assert.Equal(new[] { "learner-3" }, snapshot.EnrolledLearners);
        Assert.Equal(new[] { "learner-2" }, snapshot.WaitlistedLearners);

        service.SetPrerequisiteStatus("learner-2", completed: true);
        var nextDrop = service.Drop("learner-3");

        Assert.Equal("learner-2", nextDrop.PromotedLearnerId);
    }

    [Fact]
    public void LeavesSeatOpenWhenAllWaitlistedLearnersAreIneligible()
    {
        var service = CreateService(capacity: 1, "learner-1", "learner-2");
        service.Enroll("learner-1");
        service.Enroll("learner-2");
        service.SetPrerequisiteStatus("learner-2", completed: false);

        var result = service.Drop("learner-1");
        var snapshot = service.GetSnapshot();

        Assert.Null(result.PromotedLearnerId);
        Assert.Equal(1, snapshot.AvailableSeats);
        Assert.Equal(new[] { "learner-2" }, snapshot.WaitlistedLearners);
    }

    [Fact]
    public void RejectsLearnerWhoHasNotCompletedPrerequisite()
    {
        var service = new CourseRegistrationService(capacity: 1);
        service.SetPrerequisiteStatus("learner-1", completed: false);

        Assert.Equal(EnrollmentResult.PrerequisiteNotMet, service.Enroll("learner-1").Result);
        Assert.Empty(service.GetSnapshot().EnrolledLearners);
        Assert.Empty(service.GetSnapshot().WaitlistedLearners);
    }

    [Fact]
    public void HandlesEnrollmentAndRejectsUnknownCommand()
    {
        var service = CreateService(capacity: 1, "learner-1", "learner-2");
        var handler = new EnrollmentCommandHandler(service);

        Assert.Contains("enrolled", handler.Handle("enroll learner-1"));
        Assert.Contains("position 1", handler.Handle("enroll learner-2"));
        Assert.Contains("position 1", handler.Handle("status learner-2"));
        Assert.Contains("waitlist", handler.Handle("drop learner-2"));
        Assert.StartsWith("Unknown command", handler.Handle("register learner-1"));
    }

    [Fact]
    public void RejectsUnknownLearnersWithClearResult()
    {
        var service = new CourseRegistrationService(capacity: 1);

        Assert.Equal(EnrollmentResult.UnknownLearner, service.Enroll("unknown").Result);
        Assert.Equal(DropResult.UnknownLearner, service.Drop("unknown").Result);
        Assert.Equal(RegistrationState.UnknownLearner, service.GetStatus("unknown").State);
    }

    [Fact]
    public void DroppingWaitlistedLearnerRemovesOnlyTheirQueueEntry()
    {
        var service = CreateService(capacity: 1, "learner-1", "learner-2", "learner-3");
        service.Enroll("learner-1");
        service.Enroll("learner-2");
        service.Enroll("learner-3");

        Assert.Equal(DropResult.RemovedFromWaitlist, service.Drop("learner-2").Result);

        var snapshot = service.GetSnapshot();
        Assert.Equal(new[] { "learner-1" }, snapshot.EnrolledLearners);
        Assert.Equal(new[] { "learner-3" }, snapshot.WaitlistedLearners);
        Assert.Equal(0, snapshot.AvailableSeats);
    }

    [Fact]
    public void InvalidEnrollmentAndDropDoNotChangeState()
    {
        var service = CreateService(capacity: 1, "learner-1");
        service.SetPrerequisiteStatus("learner-2", completed: true);
        service.Enroll("learner-1");

        Assert.Equal(EnrollmentResult.InvalidLearnerId, service.Enroll(" ").Result);
        Assert.Equal(DropResult.InvalidLearnerId, service.Drop("").Result);
        Assert.Equal(DropResult.NotEnrolled, service.Drop("learner-2").Result);
        Assert.Equal(new[] { "learner-1" }, service.GetSnapshot().EnrolledLearners);
        Assert.Equal(0, service.GetSnapshot().AvailableSeats);
    }

    [Fact]
    public void RepeatedDropDoesNotChangeStateOrCapacity()
    {
        var service = CreateService(capacity: 1, "learner-1");
        service.Enroll("learner-1");

        Assert.Equal(DropResult.Dropped, service.Drop("learner-1").Result);
        Assert.Equal(DropResult.NotEnrolled, service.Drop("learner-1").Result);
        Assert.Equal(1, service.GetSnapshot().AvailableSeats);
        Assert.Empty(service.GetSnapshot().EnrolledLearners);
    }

    [Fact]
    public void ConcurrentDuplicateEnrollmentsCreateOnlyOneRegistration()
    {
        var service = CreateService(capacity: 1, "learner-1");
        var results = new EnrollmentResponse[32];

        Parallel.For(0, results.Length, index => results[index] = service.Enroll("learner-1"));

        Assert.Single(results, result => result.Result == EnrollmentResult.Enrolled);
        Assert.Equal(results.Length - 1, results.Count(result => result.Result == EnrollmentResult.AlreadyEnrolled));
        Assert.Single(service.GetSnapshot().EnrolledLearners);
    }

    [Fact]
    public void RejectsNonPositiveCapacity()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new CourseRegistrationService(0));
    }

    private static CourseRegistrationService CreateService(int capacity, params string[] eligibleLearners)
    {
        var service = new CourseRegistrationService(capacity);
        foreach (var learnerId in eligibleLearners)
        {
            service.SetPrerequisiteStatus(learnerId, completed: true);
        }

        return service;
    }
}

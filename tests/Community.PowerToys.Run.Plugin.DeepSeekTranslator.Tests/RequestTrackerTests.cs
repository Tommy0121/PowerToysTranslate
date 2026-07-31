using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Community.PowerToys.Run.Plugin.DeepSeekTranslator.Tests;

[TestClass]
public sealed class RequestTrackerTests
{
    [TestMethod]
    public void CancelAndComplete_WhenConcurrent_DoNotRaceWithDisposal()
    {
        for (var iteration = 0; iteration < 500; iteration++)
        {
            var tracker = new RequestTracker();
            var request = tracker.BeginRequest();
            Assert.IsNotNull(request);

            Parallel.Invoke(
                tracker.CancelActive,
                () => tracker.Complete(request));
        }
    }

    [TestMethod]
    public void CancelAllAndMarkDisposed_WaitsForInflightRequestBeforeClientDisposal()
    {
        var tracker = new RequestTracker();
        var request = tracker.BeginRequest();
        Assert.IsNotNull(request);

        Assert.IsFalse(tracker.CancelAllAndMarkDisposed());
        Assert.IsTrue(tracker.Complete(request));
        Assert.IsNull(tracker.BeginRequest());
    }
}

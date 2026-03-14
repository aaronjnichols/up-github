using System.Reflection;
using UnifiedPlatform.Models.TitleResearchSchema;
using UnifiedPlatform.Service.Workers;

namespace UnifiedPlatform.Test.Service;

[TestClass]
public class TitleResearchWorkerTests
{
    [TestMethod]
    public void GetNotificationUsername_WhenRequestWasModifiedByAdmin_PrefersRequestOwner()
    {
        var request = new TitleResearchRequest
        {
            CreatedBy = "owner",
            ModifiedBy = "admin",
            Name = "Request 1",
            Status = "COMPLETED"
        };

        var result = InvokePrivateStatic<string?>(nameof(TitleResearchWorker), "GetNotificationUsername", request);

        Assert.AreEqual("owner", result);
    }

    [TestMethod]
    public void BuildReviewReadyEmailBody_WhenRequestCompleted_DoesNotPromiseImmediateRunsheetDownload()
    {
        const string requestLink = "https://portal.atwell.com/title-research/requests/42";

        var body = InvokePrivateStatic<string>(nameof(TitleResearchWorker), "BuildReviewReadyEmailBody", requestLink);

        StringAssert.Contains(body, "Your Request Is Ready to Review");
        StringAssert.Contains(body, "Review My Request");
        StringAssert.Contains(body, "The Excel runsheet will be available after all reviewable files are marked as reviewed.");
        Assert.IsFalse(body.Contains("runsheet is now available for download", StringComparison.OrdinalIgnoreCase));
        Assert.IsFalse(body.Contains("download the Excel runsheet", StringComparison.OrdinalIgnoreCase));
    }

    private static T InvokePrivateStatic<T>(string typeName, string methodName, params object[] parameters)
    {
        var method = typeof(TitleResearchWorker).GetMethod(methodName, BindingFlags.NonPublic | BindingFlags.Static);

        Assert.IsNotNull(method, $"Unable to find private static method '{typeName}.{methodName}'.");

        var result = method.Invoke(null, parameters);
        return (T)result!;
    }
}

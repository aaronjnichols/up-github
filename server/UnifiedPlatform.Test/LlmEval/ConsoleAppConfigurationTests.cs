using UnifiedPlatform.LlmEval.Models;
using UnifiedPlatform.LlmEval.Services;

namespace UnifiedPlatform.Test.LlmEval;

[TestClass]
public class ConsoleAppConfigurationTests
{
    [TestMethod]
    public void GetRunConfigurationEditableFields_IncludesVisionImageRootWhenSuiteContainsVisionTask()
    {
        var suite = new TaskSuiteDefinition
        {
            Tasks =
            [
                new TaskDefinition
                {
                    Id = "patch-task",
                    Kind = TaskKinds.Patch
                },
                new TaskDefinition
                {
                    Id = "opt-in-vision-task",
                    Kind = TaskKinds.VisionExtraction,
                    IncludeInDefaultRun = false
                }
            ]
        };

        var fields = ConsoleApp.GetRunConfigurationEditableFields(suite);

        CollectionAssert.Contains(fields.ToList(), "Vision image root");
    }

    [TestMethod]
    public void GetRunConfigurationEditableFields_ExcludesVisionImageRootWhenSuiteHasNoVisionTasks()
    {
        var suite = new TaskSuiteDefinition
        {
            Tasks =
            [
                new TaskDefinition
                {
                    Id = "patch-task",
                    Kind = TaskKinds.Patch
                }
            ]
        };

        var fields = ConsoleApp.GetRunConfigurationEditableFields(suite);

        CollectionAssert.DoesNotContain(fields.ToList(), "Vision image root");
    }
}

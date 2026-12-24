using AsyncHypotheek.Developer.Features.Developer;

namespace AsyncHypotheek.Developer.Tests;

public class DeveloperWorkflowTests
{
    [Test]
    public async Task WorkflowJsonUsesWebContract()
    {
        var json = DeveloperWorkflowJson.Serialize(new DeveloperWorkflowQuery("some-action", "Pending", null, 10));

        await Assert.That(json).Contains("\"actionKey\":\"some-action\"");
        await Assert.That(json).Contains("\"status\":\"Pending\"");
        await Assert.That(json).Contains("\"limit\":10");
    }
}

using AsyncHypotheek.Developer.Features.Developer;

namespace AsyncHypotheek.Developer.Tests;

public class DeveloperWorkflowTests
{
    [Test]
    public async Task AdviseurActionKeepsExistingContract()
    {
        var action = await Assert.That(DeveloperWorkflowService.Actions.Single()).IsNotNull();

        await Assert.That(action.Key).IsEqualTo("adviseur-aanmaken");
        await Assert.That(action.Version).IsEqualTo("1");
        await Assert.That(action.Fields.Select(x => x.Name))
            .IsEquivalentTo(["voornaam", "achternaam", "email"]);
    }

    [Test]
    public async Task WorkflowJsonUsesWebContract()
    {
        var json = DeveloperWorkflowJson.Serialize(new StartAdviseurAanmakenRequest("Ada", "Lovelace", "ada@example.com", null));

        await Assert.That(json).Contains("\"voornaam\":\"Ada\"");
        await Assert.That(json).Contains("\"achternaam\":\"Lovelace\"");
        await Assert.That(json).Contains("\"email\":\"ada@example.com\"");
    }
}

using AsyncHypotheek.Features.Channels;
using Microsoft.AspNetCore.Mvc;

namespace AsyncHypotheek.Developer.Features.Developer;

public static class DeveloperWorkflowEndpoints
{
    public const string ActionsRoute = "/actions";
    public const string StartRoute = "/actions/adviseur-aanmaken";
    public const string RecentRoute = "/workflows";
    public const string DetailRoute = "/workflows/{workflowId:guid}";
    public const string ReconcileRoute = "/workflows/{workflowId:guid}/reconcile";
    public const string CleanupRoute = "/workflows/cleanup";
    public const string RealtimeRoute = "/workflows/realtime";

    public static IResult Actions() => Results.Ok(DeveloperWorkflowService.Actions);

    public static async Task<IResult> StartAsync([FromServices] DeveloperWorkflowService service,
        [FromBody] StartAdviseurAanmakenRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var workflow = await service.StartAdviseurAanmakenAsync(request, cancellationToken);
            return Results.Accepted($"/api/developer/workflows/{workflow.WorkflowId}",
                new StartAdviseurAanmakenResponse(workflow.ActionId, workflow.WorkflowId, workflow.Status));
        }
        catch (DeveloperWorkflowValidationException ex)
        {
            return Results.ValidationProblem(ex.Errors.ToDictionary(x => x.Key, x => new[] { x.Value }));
        }
    }

    public static async Task<IResult> RecentAsync([FromServices] DeveloperWorkflowService service,
        [AsParameters] DeveloperWorkflowQuery query, CancellationToken cancellationToken) =>
        Results.Ok(await service.RecentAsync(query, cancellationToken));

    public static async Task<IResult> DetailAsync([FromServices] DeveloperWorkflowService service,
        Guid workflowId, CancellationToken cancellationToken)
    {
        var workflow = await service.FindAsync(workflowId, cancellationToken);
        return workflow is null ? Results.NotFound() : Results.Ok(workflow);
    }

    public static async Task<IResult> ReconcileAsync([FromServices] DeveloperWorkflowService service,
        Guid workflowId, CancellationToken cancellationToken)
    {
        var workflow = await service.ReconcileAsync(workflowId, cancellationToken);
        return workflow is null ? Results.NotFound() : Results.Ok(workflow);
    }

    public static async Task<IResult> CleanupAsync([FromServices] DeveloperWorkflowService service,
        CancellationToken cancellationToken) =>
        Results.Ok(new { Deleted = await service.CleanupAsync(cancellationToken) });

    public static IResult Realtime([FromServices] EventChannel<DeveloperWorkflowUpdate> stream,
        CancellationToken cancellationToken) =>
        Results.ServerSentEvents(stream.Subscribe(cancellationToken), eventType: "developer-workflow");
}

using PINGWorks.SitecoreAI.BlazorSDK.Webhooks;

namespace BlazorStarter.Webhooks;

/// <summary> Registered for the webhook "PageApproval". Enable it with the "Webhooks:PageApproval" example in appsettings.json. </summary>
public sealed class ExampleWorkflowValidator : IWorkflowValidator
{
	public Task<WorkflowValidationResult> ValidateAsync( WorkflowActionRequest request, CancellationToken cancellationToken )
	{
		cancellationToken.ThrowIfCancellationRequested();

		var hasComment = request.Comments.Any( c => !string.IsNullOrWhiteSpace( c.Value ) );
		var result = request.NextState?.FinalState == true && !hasComment
			? new WorkflowValidationResult( false, "Add a comment before moving to the final state." )
			: new WorkflowValidationResult( true, null );

		return Task.FromResult( result );
	}
}

using PINGWorks.SitecoreAI.BlazorSDK.Webhooks;

namespace BlazorStarter.Webhooks;

/// <summary> Registered for the webhook "EdgeContent". Enable it with the "Webhooks:EdgeContent" example in appsettings.json. </summary>
public sealed class ExampleWebhookSubscriber( ILogger<ExampleWebhookSubscriber> logger ) : IWebhookSubscriber
{
	public Task OnChangeAsync( ChangeSet changes, CancellationToken cancellationToken )
	{
		foreach ( var item in changes.Items )
			logger.LogInformation( "Webhook {Webhook}: {Operation} {Identifier}", changes.Webhook, item.Operation, item.Identifier );

		return Task.CompletedTask;
	}
}

using BlazorStarter.Apis.Webhooks;
using BlazorStarter.UI;
using BlazorStarter.Webhooks;
using PINGWorks.SitecoreAI.BlazorSDK.Components;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services
	.AddSitecoreBlazorSDK( builder.Configuration )
	.AddStarterKit()
	.AddRazorComponents()
	.AddInteractiveServerComponents();

// Examples for the Webhooks / UserCaches sections in appsettings.json. Each is registered only when its section exists.
if ( builder.Configuration.GetSection( "Webhooks:EdgeContent" ).Exists() )
	builder.Services.AddWebhookSubscriber<ExampleWebhookSubscriber>( "EdgeContent" );
if ( builder.Configuration.GetSection( "Webhooks:PageApproval" ).Exists() )
	builder.Services.AddWorkflowValidator<ExampleWorkflowValidator>( "PageApproval" );
if ( builder.Configuration.GetSection( "UserCaches:Products" ).Exists() )
	builder.Services.AddUserCache<ExampleDatasetCache>( "Products" );

var app = builder.Build();

// Configure the HTTP request pipeline.
if ( !app.Environment.IsDevelopment() )
{
	app.UseExceptionHandler( "/status-500", createScopeForErrors: true );
	app.UseHsts();
}

app.UseStatusCodePagesWithReExecute( "/status-{0}", createScopeForStatusCodePages: true );    // Customise the status code pages, like 404 and 500
app.UseHttpsRedirection();
app.UseRequestLocalization();
app.UseAntiforgery();

app.MapStaticAssets().ShortCircuit();                                                         // Abort additional pipelines for static assets
app.MapRazorComponents<App>()
	.AddInteractiveServerRenderMode( opt => opt.ContentSecurityFrameAncestorsPolicy = null )  // Sitecore BlazorSDK will write its own CSP policies
		.AddAdditionalAssemblies( typeof( SitecorePage ).Assembly );                          // Sitecore BlazorSDK adds default route handling

app.UseSitecoreBlazorSDK();                                                                   // Register Sitecore routes and middleware

// Webhook for receiving form data. Implement IFormProcessor to act on submitted data.
app.MapPost( "/api/webhooks/form-data", FormReceiver.ReceiveData ).DisableAntiforgery();

await app.RunAsync();

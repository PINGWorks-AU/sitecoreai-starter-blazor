using PINGWorks.SitecoreAI.BlazorSDK.Settings;
using PINGWorks.SitecoreAI.BlazorSDK.UserCaches;
using PINGWorks.SitecoreAI.BlazorSDK.Webhooks;

namespace BlazorStarter.Webhooks;

public sealed record ExampleProduct( string Id, string Name );

/// <summary> Registered as user cache "Products". Enable it with the "UserCaches:Products" example in appsettings.json. </summary>
public sealed class ExampleDatasetCache : DatasetCache<ExampleProduct>
{
	protected override string KeyOf( ExampleProduct item )
		=> item.Id;

	protected override Task BuildAsync( DatasetBuilder<ExampleProduct> builder, BuildReason reason, CancellationToken ct )
	{
		// Replace with a query against your own data source or Experience Edge.
		builder.Add( new ExampleProduct( "1", "Example product" ) );
		return Task.CompletedTask;
	}

	protected override Task OnChangeAsync( ChangeSet changes, DatasetEditor<ExampleProduct> editor, CancellationToken ct )
	{
		if ( changes.Overflowed )
			return editor.RequestRebuildAsync( BuildReason.ChangeFeed );

		foreach ( var item in changes.Items )
		{
			if ( item.Operation == ChangeOperation.Delete && item.Id is { } id )
				editor.Delete( id.ToString() );
			else
				return editor.RequestRebuildAsync( BuildReason.ChangeFeed );
		}

		return Task.CompletedTask;
	}
}

#nullable enable
using System;
using System.Linq;
using UnityEngine.UIElements;

/// <summary>Instance actions of the sidebar.</summary>
public class InstanceActions
{
	public Action<string>? Join;
	public Action? Leave;

	/// <summary>Creates a new instance.</summary>
	public Action? Add;
	public Action<string>? Remove;
	public Action<string>? Clear;
}

/// <summary>
/// Sidebar: connection, instances, module creation and one folder per module ( GUIRegistry ).
/// Port of GUIController.js over the SyncModulesTUI UI Toolkit folders ( GLB import is not ported yet ).
/// </summary>
public class GUIController
{
	private readonly GUIFolder _gui = new ( "Controls" );

	private ModulesRegistry? _modulesRegistry;
	private GUIRegistry? _guiRegistry;
	private GUIFolder? _modulesControls;

	/// connection panel
	private string _url = "ws://localhost";
	private string _port = "3000";
	private Action<string, string>? _connect;
	private Action? _disconnect;

	/// instance panel
	private string _joined = "none";
	private string _selected = "";
	private TextController? _joinedController;
	private DropdownController? _selectedController;
	private InstanceActions _instanceActions = new ( );

	/// <param name="container">sidebar element the root folder is added to</param>
	public GUIController ( VisualElement container )
	{
		container.Add( _gui.Element );

		AddConnectionPanel( );
		AddInstancePanel( );
	}

	/// <summary>Root folder.</summary>
	public GUIFolder Gui => _gui;

	private void AddConnectionPanel ( )
	{
		var folder = _gui.AddFolder( "Connection Controls" );
		folder.AddText( "url", ( ) => _url, url => _url = url );
		folder.AddText( "port", ( ) => _port, port => _port = port );
		folder.AddButton( "connect", ( ) => _connect?.Invoke( _url, _port ) );
		folder.AddButton( "disconnect", ( ) => _disconnect?.Invoke( ) );
	}

	private void AddInstancePanel ( )
	{
		var folder = _gui.AddFolder( "Instances" );

		_joinedController = folder.AddText( "joined", ( ) => _joined, _ => { } );
		_joinedController.Disable( );
		_selectedController = folder.AddDropdown( "instance", ( ) => _selected, selected => _selected = selected, Array.Empty<string>( ) );
		folder.AddButton( "join", ( ) => _instanceActions.Join?.Invoke( _selected ) );
		folder.AddButton( "leave", ( ) => _instanceActions.Leave?.Invoke( ) );
		folder.AddButton( "new instance", ( ) => _instanceActions.Add?.Invoke( ) );
		folder.AddButton( "remove instance", ( ) => _instanceActions.Remove?.Invoke( _selected ) );
		folder.AddButton( "clear instance", ( ) => _instanceActions.Clear?.Invoke( _selected ) );
	}

	private void AddModulesControlPanel ( )
	{
		_modulesControls = _gui.AddFolder( "Modules Controls" );

		string[] moduleTypesOptions = ModuleTypes.List;
		string selectedType = moduleTypesOptions.FirstOrDefault( ) ?? "";
		_modulesControls.AddDropdown( "type", ( ) => selectedType, type => selectedType = type, moduleTypesOptions );
		_modulesControls.AddButton( "addModule", ( ) =>
			_modulesRegistry?.AddModule( selectedType, Guid.NewGuid( ), true ) );
	}

	/// <summary>Adds the module creation panel and the module folders.</summary>
	public ModulesRegistry? ModulesRegistry
	{
		get => _modulesRegistry;
		set
		{
			if ( value == null || _modulesRegistry != null )
				return;
			_modulesRegistry = value;

			AddModulesControlPanel( );

			_guiRegistry = new GUIRegistry( value, _gui );
		}
	}

	/// <param name="connectFn">function( url, port )</param>
	/// <param name="disconnectFn">function( )</param>
	public void SetNetworkCallbacks ( Action<string, string> connectFn, Action disconnectFn )
	{
		_connect = connectFn;
		_disconnect = disconnectFn;
	}

	/// <param name="actions">instance actions</param>
	public void SetInstanceCallbacks ( InstanceActions actions )
	{
		_instanceActions = actions;
	}

	/// <summary>Updates the instance choices, keeping the selection when it still exists.</summary>
	public void SetInstancesList ( string[] instancesList )
	{
		_selected = instancesList.Contains( _selected )
			? _selected
			: _joined != "none" && instancesList.Contains( _joined )
				? _joined
				: instancesList.FirstOrDefault( ) ?? "";

		_selectedController?.Options( instancesList.Select( i => new System.Collections.Generic.KeyValuePair<string, string>( i, i ) ) );
	}

	/// <param name="instanceUUID">joined instance, null when none</param>
	public void SetCurrentInstance ( string? instanceUUID )
	{
		_joined = instanceUUID ?? "none";
		_joinedController?.UpdateDisplay( );

		if ( instanceUUID != null )
		{
			_selected = instanceUUID;
			_selectedController?.UpdateDisplay( );
		}
	}
}

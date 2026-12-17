#nullable enable
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// Entry point of the Unity TUI client. Port of index.js: session, stage, input, the synced camera
/// module, the editor app and the sidebar. Needs a UIDocument on the same GameObject.
/// </summary>
[RequireComponent( typeof( UIDocument ) )]
public class ClientBootstrap : MonoBehaviour
{
	/// <summary>Server url, without port.</summary>
	public string Url = "ws://localhost";

	public string Port = "3000";

	/// <summary>Connects on start ( the JS client waits for the connect button ).</summary>
	public bool ConnectOnStart;

	/// <summary>Sidebar width, pixels.</summary>
	public float SidebarWidth = 400;

	/// <summary>Sidebar stylesheet, Assets/Resources/Sidebar.uss.</summary>
	private const string SIDEBAR_STYLE = "Sidebar";

	private static readonly MouseBindings MOUSE_BINDINGS = new ( )
	{
		Click = "select",
		Keys = new Dictionary<string, string>
		{
			{ "n", "spawn" }, { "Delete", "delete" }, { "c", "duplicate" }, { "m", "cycleMode" }, { "p", "cyclePrimitive" }
		},
	};

	private ClientSession? _session;
	private Stage? _stage;
	private EditorApp? _editorApp;
	private GUIController? _guiController;
	private VisualElement? _sidebar;
	private VisualElement? _root;

	/// Debug
	public ClientSession? Session => _session;
	public Stage? Stage => _stage;
	public EditorApp? EditorApp => _editorApp;
	public GUIController? GUIController => _guiController;

	private void Start ( )
	{
		_root = GetComponent<UIDocument>( ).rootVisualElement;
		BuildLayout( _root );

		_session = new ClientSession( );
		_stage = new Stage( _session, Camera.main, new StageOptions { Debug = true } );
		_stage.Controls.PointerBlocked = PointerOverUI;

		var mouseInput = new MouseInput( _stage.Camera, MOUSE_BINDINGS ) { PointerBlocked = PointerOverUI, Typing = Typing };
		var input = new InputRouter( new[ ] { mouseInput }, _stage );

		/// client camera, synced, not shown here
		var cameraModule = _session.AddModule<CameraModule>( CameraModule.ModuleType, true, true )!;
		_stage.SetViewVisible( cameraModule, false );
		_stage.Controls.SetModule( cameraModule );

		_editorApp = new EditorApp( new AppContext( _session, _stage, input ) );
		_editorApp.Start( );
		_stage.Start( );

		_guiController = new GUIController( _sidebar! );
		_guiController.ModulesRegistry = _session.ModulesRegistry;

		var session = _session;
		var guiController = _guiController;
		guiController.SetNetworkCallbacks(
			( url, port ) => session.Connect( url, port ),
			( ) => session.Disconnect( )
		);
		guiController.SetInstanceCallbacks( new InstanceActions
		{
			Join   = instanceUUID => session.JoinInstance( instanceUUID ),
			Leave  = ( ) => session.LeaveInstance( ),
			Add    = ( ) => session.AddInstance( ),
			Remove = instanceUUID => session.RemoveInstance( instanceUUID ),
			Clear  = instanceUUID => session.ClearInstance( instanceUUID ),
		} );
		session.SetInstanceCallbacks( new InstanceCallbacks
		{
			OnInstancesList  = instancesList => guiController.SetInstancesList( instancesList ),
			OnInstanceChange = instanceUUID => guiController.SetCurrentInstance( instanceUUID ),
		} );

		if ( ConnectOnStart )
			session.Connect( Url, Port );
	}

	/// <summary>Sidebar on the right with a toggle button ( index.html #sidebar, #btn-sidebar ).</summary>
	private void BuildLayout ( VisualElement root )
	{
		root.style.flexDirection = FlexDirection.Row;
		root.pickingMode = PickingMode.Ignore;

		var viewport = new VisualElement { name = "viewport", pickingMode = PickingMode.Ignore };
		viewport.style.flexGrow = 1;
		root.Add( viewport );

		var styleSheet = Resources.Load<StyleSheet>( SIDEBAR_STYLE );
		if ( styleSheet != null )
			root.styleSheets.Add( styleSheet );
		else
			Debug.LogWarning( $"ClientBootstrap: Resources/{SIDEBAR_STYLE}.uss not found, sidebar unstyled" );

		/// position and look in Sidebar.uss ( #btn-sidebar, top right like #toolbar )
		var toggle = new Button { text = "☰", name = "btn-sidebar" };
		viewport.Add( toggle );

		var scroll = new ScrollView( ScrollViewMode.Vertical ) { name = "sidebar" };
		scroll.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
		scroll.style.width = SidebarWidth;
		scroll.style.flexShrink = 0;
		root.Add( scroll );
		_sidebar = scroll;

		toggle.clicked += ( ) => scroll.style.display = scroll.style.display == DisplayStyle.None ? DisplayStyle.Flex : DisplayStyle.None;
	}

	/// <returns>true when the mouse is over an element of the sidebar</returns>
	private bool PointerOverUI ( )
	{
		var mouse = UnityEngine.InputSystem.Mouse.current;
		var panel = _root?.panel;
		if ( mouse == null || panel == null )
			return false;

		Vector2 screen = mouse.position.ReadValue( );
		screen.y = Screen.height - screen.y;
		Vector2 position = RuntimePanelUtils.ScreenToPanel( panel, screen );
		var picked = panel.Pick( position );
		return picked != null && picked != _root;
	}

	/// <returns>true while a text field has the focus</returns>
	private bool Typing ( )
	{
		var focused = _root?.panel?.focusController?.focusedElement as VisualElement;
		for ( var element = focused; element != null; element = element.parent )
		{
			if ( element is TextField || element is TextElement && element.focusable )
				return true;
		}
		return false;
	}

	private void OnApplicationQuit ( )
	{
		/// owned modules leave the instance ( beforeunload )
		_session?.BeforeUnload( );
		_session?.Disconnect( );
	}

	private void OnDestroy ( )
	{
		_editorApp?.Dispose( );
		_session?.Disconnect( );
	}
}

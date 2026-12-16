#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// Editor of the TUI client: creates, selects, moves, duplicates and deletes primitives. Port of
/// EditorApp.js ( glTF node editing waits for the GLTF view and SceneGraphController ).
///
/// Actions: select ( with a ray ), spawn, delete, duplicate, cycleMode, cyclePrimitive.
/// </summary>
public class EditorApp : App
{
	private ToolSet? _tools;

	/// <param name="context">session, stage and input, all required</param>
	public EditorApp ( AppContext context ) : base( context ) { }

	/// <summary>Transform gizmos, null before Start.</summary>
	public ToolSet? Tools => _tools;

	/// <summary>
	/// Types the editor can select: primitives, glTFs, ObjectModule and every registered type extending it.
	/// Read when picking: types registered later are included.
	/// </summary>
	private static string[] PickableTypes ( )
	{
		var objectTypes = ModuleTypes.List.Where( type =>
		{
			var moduleClass = ModuleTypes.Get( type );
			return moduleClass != null && typeof( ObjectModule ).IsAssignableFrom( moduleClass );
		} );

		return new[ ] { PrimitiveModule.ModuleType, "GLTFModule" }.Concat( objectTypes ).ToArray( );
	}

	public override void Start ( )
	{
		base.Start( );

		var session = Session;
		var input = Input!;
		_tools = new ToolSet( Stage! );

		/// a selected module removed by a peer
		var registry = session.ModulesRegistry;
		Listen( registry, ModulesRegistry.Commands.removeModule, data =>
		{
			if ( _tools.Module?.UUID == ViewCore.UUIDOf( data ) )
				_tools.Select( null );
		} );

		Track( input.OnPointer( @event =>
		{
			if ( @event.Source != "mouse" )
				_tools.Pointer( @event );
		} ) );
		Track( input.OnAction( "select", @event => Select( @event ) ) );
		Track( input.OnAction( "spawn", @event => Spawn( @event ) ) );
		Track( input.OnAction( "delete", _ => Delete( ) ) );
		Track( input.OnAction( "duplicate", _ => Duplicate( ) ) );
		Track( input.OnAction( "cycleMode", _ => _tools.CycleMode( ) ) );
		Track( input.OnAction( "cyclePrimitive", _ => CyclePrimitive( ) ) );
	}

	/// <returns>picked module, null if none</returns>
	private PickResult? Pick ( ActionEvent @event )
	{
		if ( @event.Ray == null )
			return null;

		return Stage!.Pick( @event.Ray.Value, new PickFilter { Types = PickableTypes( ), SkipLocked = true } );
	}

	private void Select ( ActionEvent @event )
	{
		if ( @event.Source == "mouse" && _tools!.Busy )
			return;

		_tools!.Select( Pick( @event )?.Module );
	}

	/// <summary>New primitive 2 m in front of the camera.</summary>
	private void Spawn ( ActionEvent @event )
	{
		var camera = Stage!.Camera.transform;
		double[] translation = Coords.FromPosition( camera.position + camera.forward * 2 );

		var primitive = Session.AddModule<PrimitiveModule>( PrimitiveModule.ModuleType, true, false );
		if ( primitive == null )
			return;
		primitive.UpdateTransform( new TransformData( translation, null, new double[ ] { 0.1, 0.1, 0.1 } ), true );
		_tools!.Select( primitive );
	}

	private void Delete ( )
	{
		var module = SelectedPrimitive( );
		if ( module == null )
			return;

		_tools!.Select( null );
		Session.RemoveModule( module.UUID, true );
	}

	private void Duplicate ( )
	{
		var source = SelectedPrimitive( );
		if ( source == null )
			return;

		var primitive = Session.AddModule<PrimitiveModule>( PrimitiveModule.ModuleType, true, false );
		if ( primitive == null )
			return;
		primitive.UpdateTransform( source.Transform, true );
		primitive.UpdatePrimitive( source.Primitive, true );
		primitive.UpdateColor( source.Color, true );
		_tools!.Select( primitive );
	}

	/// <summary>Sphere -> Cube -> Cone -> Cylinder -> Capsule -> Sphere</summary>
	private void CyclePrimitive ( )
	{
		var primitive = SelectedPrimitive( );
		if ( primitive == null )
			return;

		string[] cycle =
		{
			PrimitiveModule.PrimitiveTypes.Sphere, PrimitiveModule.PrimitiveTypes.Cube, PrimitiveModule.PrimitiveTypes.Cone,
			PrimitiveModule.PrimitiveTypes.Cylinder, PrimitiveModule.PrimitiveTypes.Capsule
		};
		string next = cycle[ ( Array.IndexOf( cycle, primitive.Primitive ) + 1 ) % cycle.Length ];
		primitive.UpdatePrimitive( next, true );
	}

	/// <returns>selected PrimitiveModule, null otherwise</returns>
	private PrimitiveModule? SelectedPrimitive ( )
	{
		return _tools?.Module as PrimitiveModule;
	}
}

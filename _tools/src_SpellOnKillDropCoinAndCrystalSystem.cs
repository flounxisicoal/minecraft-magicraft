using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine.Scripting;

[CompilerGenerated]
public class SpellOnKillDropCoinAndCrystalSystem : SystemBase
{
	public struct Require : IBufferElementData
	{
		public float3 Position;

		public int ItemId;
	}

	[StructLayout(LayoutKind.Sequential, Size = 1)]
	private struct TypeHandle
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public void __AssignHandles(ref SystemState state)
		{
		}
	}

	private TypeHandle __TypeHandle;

	private EntityQuery __query_814670346_0;

	[Preserve]
	protected override void OnCreate()
	{
		base.EntityManager.CreateSingletonBuffer<Require>();
	}

	[Preserve]
	protected override void OnUpdate()
	{
		DynamicBuffer<Require> singletonBuffer = __query_814670346_0.GetSingletonBuffer<Require>();
		if (singletonBuffer.Length == 0)
		{
			return;
		}
		using NativeArray<Require> nativeArray = singletonBuffer.ToNativeArray(Allocator.Temp);
		singletonBuffer.Clear();
		foreach (Require item in nativeArray)
		{
			QuickCreateSystem.Inst.CreateItem(LevelMgr.Inst.CurrentRoomMapPos, new ItemInfo(ItemType.Resource, item.ItemId), Tool2D.GetNavMeshPointIngoreZ(item.Position + (float3)(Tool2D.GetDir() * 0.02f)), isStore: false, fromEnemyDeath: true);
		}
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private void __AssignQueries(ref SystemState state)
	{
		EntityQueryBuilder entityQueryBuilder = new EntityQueryBuilder(Allocator.Temp);
		EntityQueryBuilder entityQueryBuilder2 = entityQueryBuilder.WithAllRW<Require>();
		entityQueryBuilder2 = entityQueryBuilder2.WithOptions(EntityQueryOptions.IncludeSystems);
		__query_814670346_0 = entityQueryBuilder2.Build(ref state);
		entityQueryBuilder.Reset();
		entityQueryBuilder.Dispose();
	}

	protected override void OnCreateForCompiler()
	{
		base.OnCreateForCompiler();
		__AssignQueries(ref base.CheckedStateRef);
		__TypeHandle.__AssignHandles(ref base.CheckedStateRef);
	}

	[Preserve]
	public SpellOnKillDropCoinAndCrystalSystem()
	{
	}
}
You are not using the latest version of the tool, please update.
Latest version is '11.3.0.10298' (yours is '9.0.0.7889')

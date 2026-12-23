using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Unity.Collections;
using Unity.Entities;
using Unity.Entities.Internal;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Physics.Extensions;
using Unity.Transforms;
using UnityEngine;
using UnityEngine.Scripting;

[CompilerGenerated]
public class QuickCreateSystem : SystemBase
{
	private struct TypeHandle
	{
		public ComponentLookup<LocalTransform> __Unity_Transforms_LocalTransform_RW_ComponentLookup;

		public ComponentLookup<Item> __Item_RW_ComponentLookup;

		public ComponentLookup<ItemDrop> __ItemDrop_RW_ComponentLookup;

		public ComponentLookup<LevelReward> __LevelReward_RW_ComponentLookup;

		[ReadOnly]
		public ComponentLookup<Monster335_Dots> __Monster335_Dots_RO_ComponentLookup;

		[ReadOnly]
		public ComponentLookup<PhysicsCollider> __Unity_Physics_PhysicsCollider_RO_ComponentLookup;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public void __AssignHandles(ref SystemState state)
		{
			__Unity_Transforms_LocalTransform_RW_ComponentLookup = state.GetComponentLookup<LocalTransform>();
			__Item_RW_ComponentLookup = state.GetComponentLookup<Item>();
			__ItemDrop_RW_ComponentLookup = state.GetComponentLookup<ItemDrop>();
			__LevelReward_RW_ComponentLookup = state.GetComponentLookup<LevelReward>();
			__Monster335_Dots_RO_ComponentLookup = state.GetComponentLookup<Monster335_Dots>(isReadOnly: true);
			__Unity_Physics_PhysicsCollider_RO_ComponentLookup = state.GetComponentLookup<PhysicsCollider>(isReadOnly: true);
		}
	}

	public static QuickCreateSystem Inst;

	private const float CoinLandingDelay = 0.66f;

	private TypeHandle __TypeHandle;

	private EntityQuery __query_47382477_0;

	private EntityQuery __query_47382477_1;

	private EntityQuery __query_47382477_2;

	private EntityQuery __query_47382477_3;

	[Preserve]
	protected override void OnCreate()
	{
		Inst = this;
	}

	[Preserve]
	protected override void OnUpdate()
	{
	}

	public int AttractExistingEndlessCoins(Vector2Int roomMapPos, float3 playerPoint)
	{
		using EntityQuery entityQuery = base.EntityManager.CreateEntityQuery(ComponentType.ReadOnly<Item>(), ComponentType.ReadOnly<LocalTransform>());
		using NativeArray<Entity> nativeArray = entityQuery.ToEntityArray(Allocator.Temp);
		int num = 0;
		foreach (Entity item in nativeArray)
		{
			Item componentData = base.EntityManager.GetComponentData<Item>(item);
			if (!(componentData.belongRoomMapPos != roomMapPos) && !componentData.isStore && !componentData.onPick && componentData.info.type == ItemType.Resource && !base.EntityManager.HasComponent<EndlessItemPick>(item) && ResourceConfig.dic.TryGetValue(componentData.info.id, out var value) && value.abilityType == ResourceAbilityType.Coin)
			{
				float landingDelay = (componentData.isInitialized ? 0f : 0.66f);
				if (componentData.isInitialized && base.EntityManager.HasComponent<ItemDelayActiveTriggerData>(item) && base.EntityManager.IsComponentEnabled<ItemDelayActiveTriggerData>(item))
				{
					landingDelay = math.max(0f, base.EntityManager.GetComponentData<ItemDelayActiveTriggerData>(item).DelayTimer);
				}
				float3 position = base.EntityManager.GetComponentData<LocalTransform>(item).Position;
				base.EntityManager.AddComponentData(item, CreateCoinPick(position, playerPoint, landingDelay));
				num++;
			}
		}
		return num;
	}

	private static EndlessItemPick CreateCoinPick(float3 position, float3 playerPoint, float landingDelay)
	{
		EndlessItemPick result = default(EndlessItemPick);
		result.startPoint = position;
		result.startLerpTime = landingDelay;
		result.lerpTime = math.min(Tool2D.IgnoreZDistance(position, playerPoint) / 10f, UnityEngine.Random.Range(0.7f, 1.5f));
		return result;
	}

	internal static bool IsEnemyCoinSource(UnitType type)
	{
		if (type != UnitType.Monster && type != UnitType.Elite)
		{
			return type == UnitType.Boss;
		}
		return true;
	}

	internal static EndlessItemPick? GetLateKillCoinPick(Vector2Int roomMapPos, ItemInfo info, float3 position)
	{
		if (!GameMgr.InEndlessMode || info.type != ItemType.Resource || ResourceConfig.dic[info.id].abilityType != ResourceAbilityType.Coin)
		{
			return null;
		}
		RoomController currentRoomCtrller = LevelMgr.Inst.CurrentRoomCtrller;
		if (!currentRoomCtrller || currentRoomCtrller.MapPos != roomMapPos || SpecialObj301EndlessMonsterSpawner.Inst?.CoinAttractionRoom != currentRoomCtrller)
		{
			return null;
		}
		return CreateCoinPick(position, PlayerMgr.Inst.PlayerPointIgnoreZ, 0.66f);
	}

	public Entity CreateItem(Vector2Int roomMapPos, ItemInfo info, float3 worldPos, bool isStore = false, bool fromEnemyDeath = false)
	{
		AllMixedEtt singleton = __query_47382477_0.GetSingleton<AllMixedEtt>();
		Entity entity = base.EntityManager.Instantiate(singleton.map["Item"]);
		InternalCompilerInterface.GetComponentRWAfterCompletingDependency(ref __TypeHandle.__Unity_Transforms_LocalTransform_RW_ComponentLookup, ref base.CheckedStateRef, entity).ValueRW.Position = worldPos;
		RefRW<Item> componentRWAfterCompletingDependency = InternalCompilerInterface.GetComponentRWAfterCompletingDependency(ref __TypeHandle.__Item_RW_ComponentLookup, ref base.CheckedStateRef, entity);
		componentRWAfterCompletingDependency.ValueRW.belongRoomMapPos = roomMapPos;
		if (info.type == ItemType.Spell)
		{
			info.id = SpellConfig.ResolveCurrentModeID(info.id);
		}
		componentRWAfterCompletingDependency.ValueRW.info = info;
		componentRWAfterCompletingDependency.ValueRW.isStore = isStore;
		if (fromEnemyDeath && !isStore)
		{
			EndlessItemPick? lateKillCoinPick = GetLateKillCoinPick(roomMapPos, info, worldPos);
			if (lateKillCoinPick.HasValue)
			{
				EndlessItemPick valueOrDefault = lateKillCoinPick.GetValueOrDefault();
				base.EntityManager.AddComponentData(entity, valueOrDefault);
			}
		}
		if (info.type == ItemType.Wand)
		{
			base.EntityManager.GetComponentObject<WandConfigComponent>(entity).cfg = WandConfig.GetConfig(info.id);
		}
		return entity;
	}

	public int CopyResources(Vector2Int roomMapPos)
	{
		using NativeList<ItemInfo> nativeList = new NativeList<ItemInfo>(Allocator.Temp);
		using NativeList<float3> nativeList2 = new NativeList<float3>(Allocator.Temp);
		using NativeList<int> nativeList3 = new NativeList<int>(Allocator.Temp);
		using NativeList<float3> nativeList4 = new NativeList<float3>(Allocator.Temp);
		int num = 0;
		long num2 = 0L;
		float3 zero = float3.zero;
		using EntityQuery entityQuery = base.EntityManager.CreateEntityQuery(typeof(Item), typeof(LocalTransform));
		using NativeArray<Entity> nativeArray = entityQuery.ToEntityArray(Allocator.Temp);
		foreach (Entity item in nativeArray)
		{
			Item componentData = base.EntityManager.GetComponentData<Item>(item);
			if (componentData.belongRoomMapPos != roomMapPos || componentData.onPick || componentData.info.type != ItemType.Resource)
			{
				continue;
			}
			ResourceConfig resourceConfig = ResourceConfig.dic[componentData.info.id];
			switch (resourceConfig.abilityType)
			{
			case ResourceAbilityType.Coin:
			case ResourceAbilityType.Key:
			case ResourceAbilityType.HP:
			case ResourceAbilityType.Shield:
			{
				float3 value = base.EntityManager.GetComponentData<LocalTransform>(item).Position;
				nativeList.Add(in componentData.info);
				nativeList2.Add(in value);
				if (resourceConfig.abilityType == ResourceAbilityType.Coin)
				{
					num++;
					num2 += resourceConfig.int1;
					zero += value;
				}
				break;
			}
			default:
				Debug.LogError(ResourceConfig.dic[componentData.info.id].abilityType);
				break;
			case ResourceAbilityType.MagicCrystal:
			case ResourceAbilityType.AcientBlood:
			case ResourceAbilityType.ChaosCore:
			case ResourceAbilityType.Gear:
			case ResourceAbilityType.Chip:
				break;
			}
		}
		using EntityQuery entityQuery2 = base.EntityManager.CreateEntityQuery(typeof(Spell10201Coin), typeof(LocalTransform));
		using NativeArray<Entity> nativeArray2 = entityQuery2.ToEntityArray(Allocator.Temp);
		foreach (Entity item2 in nativeArray2)
		{
			Spell10201Coin componentData2 = base.EntityManager.GetComponentData<Spell10201Coin>(item2);
			if (!(componentData2.belongRoomMapPos != roomMapPos) && !componentData2.onPick)
			{
				float3 value2 = base.EntityManager.GetComponentData<LocalTransform>(item2).Position;
				nativeList3.Add(in componentData2.coinCount);
				nativeList4.Add(in value2);
				num2 += componentData2.coinCount;
				zero += value2;
			}
		}
		int num3 = num + nativeList3.Length;
		bool flag = num3 > 100;
		if (flag)
		{
			int num4 = 0;
			for (int i = 0; i < nativeList.Length; i++)
			{
				if (ResourceConfig.dic[nativeList[i].id].abilityType != ResourceAbilityType.Coin)
				{
					nativeList.ElementAt(num4) = nativeList[i];
					nativeList2.ElementAt(num4) = nativeList2[i];
					num4++;
				}
			}
			nativeList.ResizeUninitialized(num4);
			nativeList2.ResizeUninitialized(num4);
			nativeList3.Clear();
			nativeList4.Clear();
			nativeList3.Add((int)System.Math.Min(num2, 2147483647L));
			nativeList4.Add((float3)Tool2D.GetNavMeshPointIngoreZ(zero / num3 + (float3)Tool2D.GetDir() * 0.5f));
		}
		else
		{
			for (int j = 0; j < nativeList4.Length; j++)
			{
				nativeList4.ElementAt(j) = Tool2D.GetNavMeshPointIngoreZ(nativeList4[j] + (float3)Tool2D.GetDir() * 0.5f);
			}
		}
		AllMixedEtt singleton = __query_47382477_0.GetSingleton<AllMixedEtt>();
		if (nativeList.Length > 0)
		{
			using NativeArray<Entity> nativeArray3 = base.EntityManager.Instantiate(singleton.map["Item"], nativeList.Length, Allocator.Temp);
			for (int k = 0; k < nativeArray3.Length; k++)
			{
				LocalTransform componentData3 = base.EntityManager.GetComponentData<LocalTransform>(nativeArray3[k]);
				componentData3.Position = nativeList2[k];
				base.EntityManager.SetComponentData(nativeArray3[k], componentData3);
				Item componentData4 = base.EntityManager.GetComponentData<Item>(nativeArray3[k]);
				componentData4.belongRoomMapPos = roomMapPos;
				componentData4.info = nativeList[k];
				base.EntityManager.SetComponentData(nativeArray3[k], componentData4);
			}
		}
		if (nativeList3.Length > 0)
		{
			using NativeArray<Entity> nativeArray4 = base.EntityManager.Instantiate(singleton.map["Spell10201Coin"], nativeList3.Length, Allocator.Temp);
			for (int l = 0; l < nativeArray4.Length; l++)
			{
				LocalTransform componentData5 = base.EntityManager.GetComponentData<LocalTransform>(nativeArray4[l]);
				componentData5.Position = nativeList4[l];
				base.EntityManager.SetComponentData(nativeArray4[l], componentData5);
				Spell10201Coin componentData6 = base.EntityManager.GetComponentData<Spell10201Coin>(nativeArray4[l]);
				componentData6.belongRoomMapPos = roomMapPos;
				componentData6.coinCount = nativeList3[l];
				componentData6.needFlyHigh = flag;
				base.EntityManager.SetComponentData(nativeArray4[l], componentData6);
			}
		}
		return nativeList.Length + nativeList3.Length;
	}

	public Entity CreateItem(Vector2Int roomMapPos, WandConfig wandCfg, float3 worldPos, bool isStore = false)
	{
		AllMixedEtt singleton = __query_47382477_0.GetSingleton<AllMixedEtt>();
		Entity entity = base.EntityManager.Instantiate(singleton.map["Item"]);
		InternalCompilerInterface.GetComponentRWAfterCompletingDependency(ref __TypeHandle.__Unity_Transforms_LocalTransform_RW_ComponentLookup, ref base.CheckedStateRef, entity).ValueRW.Position = worldPos;
		RefRW<Item> componentRWAfterCompletingDependency = InternalCompilerInterface.GetComponentRWAfterCompletingDependency(ref __TypeHandle.__Item_RW_ComponentLookup, ref base.CheckedStateRef, entity);
		componentRWAfterCompletingDependency.ValueRW.belongRoomMapPos = roomMapPos;
		componentRWAfterCompletingDependency.ValueRW.info = new ItemInfo(ItemType.Wand, wandCfg.id);
		componentRWAfterCompletingDependency.ValueRW.isStore = isStore;
		WandConfigComponent componentObject = base.EntityManager.GetComponentObject<WandConfigComponent>(entity);
		componentObject.cfg = (GameMgr.InEndlessMode ? wandCfg.Copy() : wandCfg);
		componentObject.cfg.ApplyCurrentModeSpellReplacements();
		return entity;
	}

	public Entity CreateItemDrop(Vector2Int roomMapPos, BlobAssetReference<BlobArray<ItemInfo>> infos, float3 worldPos, float dropRadius, float dropInterval = 0.1f, bool fromEnemyDeath = false)
	{
		AllMixedEtt singleton = __query_47382477_0.GetSingleton<AllMixedEtt>();
		Entity entity = base.EntityManager.Instantiate(singleton.map["ItemDrop"]);
		InternalCompilerInterface.GetComponentRWAfterCompletingDependency(ref __TypeHandle.__Unity_Transforms_LocalTransform_RW_ComponentLookup, ref base.CheckedStateRef, entity).ValueRW.Position = worldPos;
		RefRW<ItemDrop> componentRWAfterCompletingDependency = InternalCompilerInterface.GetComponentRWAfterCompletingDependency(ref __TypeHandle.__ItemDrop_RW_ComponentLookup, ref base.CheckedStateRef, entity);
		componentRWAfterCompletingDependency.ValueRW.belongRoomMapPos = roomMapPos;
		componentRWAfterCompletingDependency.ValueRW.infoArray = infos;
		componentRWAfterCompletingDependency.ValueRW.dropRadius = dropRadius;
		componentRWAfterCompletingDependency.ValueRW.dropInterval = dropInterval;
		componentRWAfterCompletingDependency.ValueRW.fromEnemyDeath = fromEnemyDeath;
		return entity;
	}

	public Entity CreateItemDrop(Vector2Int roomMapPos, DynamicBuffer<LevelRewardInfoBED> infos, float3 worldPos, float dropRadius, float dropInterval = 0.1f)
	{
		BlobAssetReference<BlobArray<ItemInfo>> infos2 = default(BlobAssetReference<BlobArray<ItemInfo>>);
		using (BlobBuilder blobBuilder = new BlobBuilder(Allocator.Temp))
		{
			BlobBuilderArray<ItemInfo> blobBuilderArray = blobBuilder.Allocate(ref blobBuilder.ConstructRoot<BlobArray<ItemInfo>>(), infos.Length);
			for (int i = 0; i < infos.Length; i++)
			{
				blobBuilderArray[i] = infos[i].info;
			}
			infos2 = blobBuilder.CreateBlobAssetReference<BlobArray<ItemInfo>>(Allocator.Persistent);
		}
		return CreateItemDrop(roomMapPos, infos2, worldPos, dropRadius, dropInterval);
	}

	public Entity CreateLevelReward(LevelRewardType rewardType, List<ItemInfo> itemInfoList, float3 worldPos)
	{
		AllMixedEtt singleton = __query_47382477_0.GetSingleton<AllMixedEtt>();
		Entity entity = base.EntityManager.Instantiate(singleton.map["LevelReward"]);
		InternalCompilerInterface.GetComponentRWAfterCompletingDependency(ref __TypeHandle.__Unity_Transforms_LocalTransform_RW_ComponentLookup, ref base.CheckedStateRef, entity).ValueRW.Position = worldPos;
		InternalCompilerInterface.GetComponentRWAfterCompletingDependency(ref __TypeHandle.__LevelReward_RW_ComponentLookup, ref base.CheckedStateRef, entity).ValueRW.rewardType = rewardType;
		DynamicBuffer<LevelRewardInfoBED> buffer = base.EntityManager.GetBuffer<LevelRewardInfoBED>(entity);
		for (int i = 0; i < itemInfoList.Count; i++)
		{
			buffer.Add(new LevelRewardInfoBED(itemInfoList[i].type, itemInfoList[i].id));
		}
		return entity;
	}

	public Entity CreateUnit(int id, float3 worldPos, bool useConfiguredSpawnHeight = true)
	{
		AllUnitEtt singleton = __query_47382477_1.GetSingleton<AllUnitEtt>();
		Entity entity = base.EntityManager.Instantiate(singleton.map[id]);
		if (useConfiguredSpawnHeight && InternalCompilerInterface.GetComponentLookup(ref __TypeHandle.__Monster335_Dots_RO_ComponentLookup, ref base.CheckedStateRef).TryGetComponent(entity, out var componentData) && componentData.Config.IsCreated)
		{
			worldPos.z = 0f - componentData.Config.Value.SpawnHeight;
		}
		InternalCompilerInterface.GetComponentRWAfterCompletingDependency(ref __TypeHandle.__Unity_Transforms_LocalTransform_RW_ComponentLookup, ref base.CheckedStateRef, entity).ValueRW.Position = worldPos;
		if (InternalCompilerInterface.HasComponentAfterCompletingDependency(ref __TypeHandle.__Unity_Physics_PhysicsCollider_RO_ComponentLookup, ref base.CheckedStateRef, entity))
		{
			PhysicsCollider collider = InternalCompilerInterface.GetComponentAfterCompletingDependency(ref __TypeHandle.__Unity_Physics_PhysicsCollider_RO_ComponentLookup, ref base.CheckedStateRef, entity);
			collider.MakeUnique(in entity, base.EntityManager);
		}
		return entity;
	}

	public Entity CreateSpecialObj(int id, float3 worldPos)
	{
		AllSpecialObjEtt singleton = __query_47382477_2.GetSingleton<AllSpecialObjEtt>();
		Entity entity = base.EntityManager.Instantiate(singleton.map[id]);
		InternalCompilerInterface.GetComponentRWAfterCompletingDependency(ref __TypeHandle.__Unity_Transforms_LocalTransform_RW_ComponentLookup, ref base.CheckedStateRef, entity).ValueRW.Position = worldPos;
		return entity;
	}

	public Entity CreateMixedEtt(FixedString128Bytes name, float3 worldPos)
	{
		AllMixedEtt singleton = __query_47382477_0.GetSingleton<AllMixedEtt>();
		Entity entity = base.EntityManager.Instantiate(singleton.map[name]);
		InternalCompilerInterface.GetComponentRWAfterCompletingDependency(ref __TypeHandle.__Unity_Transforms_LocalTransform_RW_ComponentLookup, ref base.CheckedStateRef, entity).ValueRW.Position = worldPos;
		return entity;
	}

	public void CreateTextFloat(BigDouble number, UITextFloatType type, float3 worldPos)
	{
		__query_47382477_3.GetSingletonBuffer<TextFloatRequestBED>().Add(new TextFloatRequestBED
		{
			number = number,
			type = type,
			worldPos = worldPos
		});
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private void __AssignQueries(ref SystemState state)
	{
		EntityQueryBuilder entityQueryBuilder = new EntityQueryBuilder(Allocator.Temp);
		EntityQueryBuilder entityQueryBuilder2 = entityQueryBuilder.WithAll<AllMixedEtt>();
		entityQueryBuilder2 = entityQueryBuilder2.WithOptions(EntityQueryOptions.IncludeSystems);
		__query_47382477_0 = entityQueryBuilder2.Build(ref state);
		entityQueryBuilder.Reset();
		entityQueryBuilder2 = entityQueryBuilder.WithAll<AllUnitEtt>();
		entityQueryBuilder2 = entityQueryBuilder2.WithOptions(EntityQueryOptions.IncludeSystems);
		__query_47382477_1 = entityQueryBuilder2.Build(ref state);
		entityQueryBuilder.Reset();
		entityQueryBuilder2 = entityQueryBuilder.WithAll<AllSpecialObjEtt>();
		entityQueryBuilder2 = entityQueryBuilder2.WithOptions(EntityQueryOptions.IncludeSystems);
		__query_47382477_2 = entityQueryBuilder2.Build(ref state);
		entityQueryBuilder.Reset();
		entityQueryBuilder2 = entityQueryBuilder.WithAllRW<TextFloatRequestBED>();
		entityQueryBuilder2 = entityQueryBuilder2.WithOptions(EntityQueryOptions.IncludeSystems);
		__query_47382477_3 = entityQueryBuilder2.Build(ref state);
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
	public QuickCreateSystem()
	{
	}
}
You are not using the latest version of the tool, please update.
Latest version is '11.3.0.10298' (yours is '9.0.0.7889')

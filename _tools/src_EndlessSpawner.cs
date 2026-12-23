using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Rendering;
using Unity.Transforms;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;

public class SpecialObj301EndlessMonsterSpawner : InteractiveObj, IRoomObjExtraData
{
	private struct UnitSpawnSize
	{
		public float effectSize;

		public float radius;

		public bool isMonster313;
	}

	private class EnemySpeaker
	{
		public Entity entity;

		public Transform anchor;

		public bool speaking;
	}

	[Header("交互相关")]
	public UnityEngine.CapsuleCollider CC;

	public SpriteRenderer outline;

	[Header("通关地面提示")]
	public Text text_StageClear;

	private float stageClearTextFadeTime = -1f;

	private Vector3 roomCenter;

	private float roomWidth;

	private float roomHeight;

	private Boss58DuoController.ArenaBoundary spawnBoundary;

	private float spawnCornerRadius;

	private Vector3 spawnBoundaryOrigin;

	private EndlessTerrain.Plan? spawnContour;

	public static SpecialObj301EndlessMonsterSpawner Inst;

	private SpecialObj319EndlessExplorerDoor explorerDoor;

	private EndlessPortalSkin portalSkin;

	private bool hasNextWaveDoor;

	private static readonly Dictionary<int, UnitSpawnSize> unitSpawnSizes = new Dictionary<int, UnitSpawnSize>();

	private const float MonsterSpawnWallMargin = 0.1f;

	private EntityManager entityManager;

	public int unpickedCoinCount;

	public AnimaEvent animaEvent;

	public Animator anima;

	public SpriteRenderer sr_BossIcon;

	public Sprite sprite_BossWave;

	public Sprite sprite_NormalWave;

	public float bossFightDuration;

	[Header("精英候选ID")]
	public List<int> eliteIDs;

	[Tooltip("第101波起，每次生成精英时改为特殊精英306401的概率；0为不生成，1为必定生成。")]
	[Range(0f, 1f)]
	public float specialEliteChance;

	private List<UnitProperty> existingBosses = new List<UnitProperty>();

	private List<UnitProperty> existingElites = new List<UnitProperty>();

	[Header("刷怪相关")]
	public EndlessBattleSpawnInfo.StageSpawnInfo currentStageSpawnInfo;

	[Header("过关给钱")]
	public int finishLevelBaseDropCount;

	[Header("精英金币掉落数量")]
	public int eliteDropCount;

	[Header("敌人喊话")]
	public VariableFloat dialogueInterval;

	[Tooltip("相对血条显示位置的垂直偏移：表中血条高度 × 单位缩放 + 此偏移。")]
	public float dialogueHeight;

	public float dialogueDuration = 3.5f;

	private float dialogueTimer;

	private readonly List<EnemySpeaker> enemySpeakers = new List<EnemySpeaker>();

	[Header("队列飞行器 刷怪参数（刷一排怪）")]
	public bool useSpawnDir;

	public Vector2 monster318SpawnDir;

	public float monster318SpawnOffsetDistance;

	public float monster318DeathOffset;

	public int monster318SpawnCount;

	public float monster318SpawnSpacing;

	public float monster318FlashSpacing;

	public float monster318FlashSpeed = 1f;

	[Header("特殊飞行器测试")]
	public bool testSpawnMonster318;

	public bool testSpawnMonster331;

	[Header("聚合飞行器 刷怪参数（刷一圈怪）")]
	public int monster331SpawnCount;

	public float monster331SpawnStartDistance;

	private EndlessBattleSpawnInfo.EndlessUnitType nextSpawnID;

	private int nextSpawnWeight;

	private int[] spawnID;

	private float[] spawnChances;

	private int remainingSpawnWeight;

	private int pendingSpawnWeight;

	private int pendingSpawnCount;

	private int activeSpawnWeight;

	private float timedSpawnRemainingTime;

	private int initialEliteCount;

	private int remainingEliteCount;

	private EndlessBattleSpawnInfo.SpawnChance removedEliteHeavyShooterChance;

	private EndlessBattleSpawnInfo.SpawnChance removedEliteHeavyMeleeChance;

	private EndlessBattleSpawnInfo.SpawnChance removedEliteNormalShooterChance;

	private bool hasRemovedEliteHeavyShooterChance;

	private bool hasRemovedEliteHeavyMeleeChance;

	private bool hasRemovedEliteNormalShooterChance;

	private readonly List<Entity> waveMonsters = new List<Entity>();

	private readonly HashSet<Entity> livingWaveMonsters = new HashSet<Entity>();

	private const int EliteMonsterWeight = 30;

	private float stageTimer;

	private float bossFightWeakenRemainTime;

	private Entity interactiveEntity;

	private bool frame1Initialized;

	private bool frame2Initialized;

	private bool isStaticWave;

	private int eliteSpawnCount;

	private bool isGroupUnitWave;

	private bool fromSaveLoad;

	private const float SpecialMonsterSpawnDelay = 5f;

	private List<int> specialMonsterSpawnIDs = new List<int>();

	private List<Vector3> randomSummonPoints = new List<Vector3>();

	private bool HasSpawnBoundary
	{
		get
		{
			if (!spawnContour.HasValue && spawnBoundary == null)
			{
				return spawnCornerRadius > 0f;
			}
			return true;
		}
	}

	public static int CurrentLevel => BattleMgr.Inst.CurrentLevel;

	public static int CurrentStage => BattleMgr.Inst.EndlessCurrentStage;

	public bool HaveSpellProcessor => nextIsBossFight;

	public bool HaveSpellCombiner
	{
		get
		{
			if (!HaveSpellProcessor)
			{
				return PlayerMgr.Inst.ItemCtrller.relicCfg_AdvancedCraftsman != null;
			}
			return true;
		}
	}

	private int SpawnDensityEliteCount
	{
		get
		{
			if (initialEliteCount != 3)
			{
				return remainingEliteCount;
			}
			return initialEliteCount;
		}
	}

	public bool WaveStarted => frame1Initialized;

	public int TotalMonsterWeight { get; private set; }

	public int RemainingMonsterWeight
	{
		get
		{
			if (!StageFinished)
			{
				return remainingSpawnWeight + pendingSpawnWeight + activeSpawnWeight + remainingEliteCount * 30;
			}
			return 0;
		}
	}

	public bool StageFinished { get; private set; }

	internal RoomController CoinAttractionRoom { get; private set; }

	public float ElapsedTime => stageTimer;

	public float BossFightWeakenRemainTime
	{
		get
		{
			if (!StageFinished)
			{
				return bossFightWeakenRemainTime;
			}
			return 0f;
		}
	}

	public BigDouble PercentDamageMultiplier => GameConstManaged.GetEndlessPercentDamageMultiplier(CurrentLevel);

	public bool isEliteFight { get; private set; }

	private static TestController testCtrller => ScriptableObjMgr.staticTestCtrller;

	public static bool isBossFight => testCtrller.GetEndlessStageType(CurrentLevel) == TestController.EndlessTestType.Boss;

	private static bool nextIsBossFight => testCtrller.GetEndlessStageType(CurrentLevel + 1) == TestController.EndlessTestType.Boss;

	public int weakenStage
	{
		get
		{
			return DataMgr.selectedWorldData.battleData11.endlessWeakenStage;
		}
		private set
		{
			DataMgr.selectedWorldData.battleData11.endlessWeakenStage = value;
		}
	}

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ClearUnitSpawnSizes()
	{
		unitSpawnSizes.Clear();
	}

	private void InitializeMonsterBudget()
	{
		initialEliteCount = (isEliteFight ? Mathf.Clamp(eliteSpawnCount, 1, 3) : 0);
		remainingEliteCount = initialEliteCount;
		int spawnBudget = currentStageSpawnInfo.spawnBudget;
		spawnBudget = ((initialEliteCount != 3 || spawnBudget <= 0) ? ScaleSpawnParameterForElites(spawnBudget, initialEliteCount) : Mathf.Max(1, Mathf.RoundToInt((float)spawnBudget * 0.1f)));
		remainingSpawnWeight = Mathf.Max(0, spawnBudget);
		TotalMonsterWeight = remainingSpawnWeight + initialEliteCount * 30;
		pendingSpawnWeight = (pendingSpawnCount = (activeSpawnWeight = 0));
	}

	private static int ScaleSpawnParameterForElites(int value, int eliteCount)
	{
		if (value <= 0 || (eliteCount != 1 && eliteCount != 2))
		{
			return value;
		}
		float num = ((eliteCount == 1) ? 0.85f : 0.6f);
		return Mathf.Max(1, Mathf.RoundToInt((float)value * num));
	}

	public override void OnEnable()
	{
		base.OnEnable();
		EventMgr.PlayerDead = (Action)Delegate.Combine(EventMgr.PlayerDead, new Action(OnPlayerDead));
		EventMgr.LanguageChange = (Action)Delegate.Combine(EventMgr.LanguageChange, new Action(RefreshStageClearText));
		animaEvent.DoAction = AnimaAction;
		sr_BossIcon.enabled = true;
		sr_BossIcon.sprite = (nextIsBossFight ? sprite_BossWave : sprite_NormalWave);
	}

	private void OnDisable()
	{
		EventMgr.PlayerDead = (Action)Delegate.Remove(EventMgr.PlayerDead, new Action(OnPlayerDead));
		EventMgr.LanguageChange = (Action)Delegate.Remove(EventMgr.LanguageChange, new Action(RefreshStageClearText));
		ClearEnemyDialogue();
	}

	private void RefreshStageClearText()
	{
		text_StageClear.text = 1007201.GetText().AddZeroSpaceIfLanguageNeed();
	}

	private void ShowStageClearText()
	{
		text_StageClear.gameObject.SetActive(value: true);
		text_StageClear.CrossFadeAlpha(0f, 0f, ignoreTimeScale: true);
		text_StageClear.CrossFadeAlpha(1f, 0.5f, ignoreTimeScale: true);
		stageClearTextFadeTime = Time.unscaledTime + 10f;
	}

	private void OnDestroy()
	{
		GameUISingletonMono<UIEndlessBattle>.HideIfInited();
	}

	private void AnimaAction(string animaName)
	{
		if (animaName == "OpenFinish")
		{
			SetDotsObjLayer(interactiveEntity, isOpen: true);
			anima.Play("EndlessPortalOpenFinish");
		}
		else
		{
			Debug.LogError(animaName);
		}
	}

	public void SetExtraData(float data1, float data2, float data3)
	{
		int num;
		if (data1 != 0f)
		{
			RoomController componentInParent = GetComponentInParent<RoomController>(includeInactive: true);
			num = (((object)componentInParent == null || !componentInParent.IsReplayingEndlessWave) ? 1 : 0);
		}
		else
		{
			num = 0;
		}
		bool stageFinished = (byte)num != 0;
		StageFinished = stageFinished;
		fromSaveLoad = stageFinished;
	}

	public void OnPlayerDead()
	{
		base.gameObject.SetActive(value: false);
	}

	public BigDouble GetEndlessBossWeakenRatio()
	{
		if (StageFinished || !base.isActiveAndEnabled)
		{
			return 1.0;
		}
		if (weakenStage == 0)
		{
			return 1.0;
		}
		return BigDouble.Pow(2.0, weakenStage);
	}

	private void Start()
	{
		RoomController componentInParent = GetComponentInParent<RoomController>();
		WorldData selectedWorldData = DataMgr.selectedWorldData;
		if (GameMgr.InEndlessMode && !fromSaveLoad && ((object)componentInParent == null || !componentInParent.IsReplayingEndlessWave) && (selectedWorldData.endless_LevelOfMaxHP > 0 || selectedWorldData.endless_LevelOfMaxMP > 0 || selectedWorldData.endless_LevelOfMPRecovery > 0 || selectedWorldData.endless_LevelOfCriticalChance > 0 || selectedWorldData.endless_LevelOfDamage > 0) && PlayerMgr.Inst.ItemCtrller.relic_EndlessBodyModification == null)
		{
			PlayerMgr.Inst.ItemCtrller.RelicAdd(1000, addGallery: false);
		}
		if (CurrentLevel == 0)
		{
			StageFinished = true;
			weakenStage = 0;
		}
		bossFightWeakenRemainTime = 45f;
		RoomController currentRoomCtrller = LevelMgr.Inst.CurrentRoomCtrller;
		isStaticWave = componentInParent != null && componentInParent.IsEndlessStaticWave;
		if (isStaticWave)
		{
			StageFinished = false;
		}
		portalSkin = componentInParent?.EndlessPortalSkin;
		EndlessPortalSkin.Apply(portalSkin, anima, outline);
		roomCenter = currentRoomCtrller.CenterPoint;
		roomWidth = currentRoomCtrller.RoomScale.x;
		roomHeight = currentRoomCtrller.RoomScale.y;
		BattleData battleData = selectedWorldData.battleData11;
		outline.enabled = false;
		anima.transform.position = Tool2D.GetLayerPoint(base.transform, StageFinished ? LayerCorrectType.T6Door : LayerCorrectType.AccessOpen);
		hasNextWaveDoor = !battleData.IsEasyEndlessFinalLevel;
		if (hasNextWaveDoor)
		{
			InteractiveObjType type = ((CurrentLevel == 0) ? InteractiveObjType.SpecialObj301EndlessMonsterSpawnerLevel0 : InteractiveObjType.SpecialObj301EndlessMonsterSpawner);
			interactiveEntity = RegisterDotsInteractiveObj(CC, type);
		}
		else
		{
			anima.gameObject.SetActive(value: false);
			CC.enabled = false;
		}
		Inst = this;
		entityManager = World.DefaultGameObjectInjectionWorld.EntityManager;
		dialogueTimer = 1.5f;
		GameUISingletonMono<UIEndlessBattle>.ShowInit();
		RefreshStageClearText();
		Transform parent = text_StageClear.transform.parent;
		parent.localPosition = new Vector3(0f, -4f, parent.localPosition.z);
		RelicConfig relicConfig = battleData.relicCfgs.Find((RelicConfig cfg) => cfg.abilityType == RelicAbilityType.ExtraDoor);
		if (hasNextWaveDoor && relicConfig != null)
		{
			SpawnExplorerDoor(relicConfig, StageFinished);
		}
		if (StageFinished && CurrentLevel > 0)
		{
			ShowStageClearText();
		}
		else
		{
			text_StageClear.gameObject.SetActive(value: false);
		}
		if (CurrentLevel >= 41)
		{
			SpecialObj312EndlessExit component = UnityEngine.Object.Instantiate(ABResources.LoadAsset<GameObject>("Prefabs/SpecialObjs/31201"), currentRoomCtrller.tsf_Thing).GetComponent<SpecialObj312EndlessExit>();
			EndlessPortalSkin.Apply(portalSkin, component.anima, component.outline, EndlessPortalSkin.Signal.Return);
		}
		if (CurrentLevel == 0)
		{
			DataMgr.selectedWorldData.battleData11.endlessMonsterIDs.Clear();
		}
		if (!StageFinished && hasNextWaveDoor)
		{
			anima.Play("EndlessPortalClose");
			SetDotsObjLayer(interactiveEntity, isOpen: false);
		}
		if (isStaticWave)
		{
			EndlessSpawnEffectSystem.CancelPendingSpawns(entityManager);
			return;
		}
		battleData.PrepareEndlessSpecialWaves(CurrentStage, StageFinished);
		List<int> endlessEliteAppearLevel = battleData.endlessEliteAppearLevel;
		isEliteFight = testCtrller.GetEndlessStageType(CurrentLevel, endlessEliteAppearLevel.Contains(CurrentLevel)) == TestController.EndlessTestType.Elite;
		eliteSpawnCount = (isEliteFight ? Mathf.Max(1, battleData.GetEndlessEliteCount(CurrentLevel)) : 0);
		isGroupUnitWave = !testCtrller.UseEndlessTestType && battleData.endlessGroupUnitAppearLevel.Contains(CurrentLevel);
		if (StageFinished)
		{
			currentRoomCtrller.MaskFinish();
			if (hasNextWaveDoor)
			{
				anima.Play("EndlessPortalOpenFinish");
				SetDotsObjLayer(interactiveEntity, isOpen: true);
			}
		}
		else if (!isBossFight)
		{
			int normalWaveIndex = EndlessWaveConfig.GetNormalWaveIndex(CurrentLevel);
			EndlessBattleSpawnInfo.StageSpawnInfo originSpawnInfo = EndlessBattleSpawnInfo.IDListToSpawnInfo(DataMgr.selectedWorldData.battleData11.endlessMonsterIDs, CurrentLevel);
			currentStageSpawnInfo = EndlessWaveConfig.rawSpawnInfoList[normalWaveIndex].GetEndlessWaveConfig(originSpawnInfo);
			if (testCtrller.TryCopyEndlessTestWave(out var wave))
			{
				currentStageSpawnInfo = wave;
			}
			else
			{
				DataMgr.selectedWorldData.battleData11.endlessMonsterIDs = EndlessBattleSpawnInfo.SpawnInfoToIDList(currentStageSpawnInfo);
			}
		}
		else
		{
			currentStageSpawnInfo = new EndlessBattleSpawnInfo.StageSpawnInfo
			{
				duration = testCtrller.GetEndlessTestWaveDuration(bossFightDuration)
			};
		}
	}

	public void Frame1Initialze()
	{
		if (StageFinished || isStaticWave)
		{
			return;
		}
		RoomController currentRoomCtrller = LevelMgr.Inst.CurrentRoomCtrller;
		spawnContour = currentRoomCtrller.roomCfg.EndlessContour;
		if (spawnContour.HasValue)
		{
			spawnBoundaryOrigin = currentRoomCtrller.CenterPoint;
		}
		else if (currentRoomCtrller.roomCfg.themeType.IsEndlessWalled() || (currentRoomCtrller.roomCfg.themeType.IsEndlessIsland() && currentRoomCtrller.roomCfg.theme8CornerRadius == 0f))
		{
			spawnBoundary = new Boss58DuoController.ArenaBoundary(currentRoomCtrller.roomCfg, roomCenter, new Vector2(roomWidth, roomHeight), currentRoomCtrller.transform.position + currentRoomCtrller.TileGridOffset);
			spawnBoundary.RefreshWallPlanes();
		}
		else if (currentRoomCtrller.roomCfg.themeType.IsEndlessIsland())
		{
			spawnCornerRadius = Mathf.Min(currentRoomCtrller.roomCfg.theme8CornerRadius, Mathf.Min(roomWidth, roomHeight) * 0.5f);
			spawnBoundaryOrigin = currentRoomCtrller.transform.position;
		}
		InitializeMonsterBudget();
		timedSpawnRemainingTime = UnityEngine.Random.Range(1f, 5f);
		removedEliteHeavyShooterChance = default(EndlessBattleSpawnInfo.SpawnChance);
		removedEliteHeavyMeleeChance = default(EndlessBattleSpawnInfo.SpawnChance);
		removedEliteNormalShooterChance = default(EndlessBattleSpawnInfo.SpawnChance);
		hasRemovedEliteHeavyShooterChance = false;
		hasRemovedEliteHeavyMeleeChance = false;
		hasRemovedEliteNormalShooterChance = false;
		waveMonsters.Clear();
		if (!isBossFight && (bool)PlayerMgr.Inst && (bool)PlayerMgr.Inst.ItemCtrller && PlayerMgr.Inst.ItemCtrller.relic_CertainlyHaveRRO)
		{
			Vector3 point = roomCenter + new Vector3(roomWidth * UnityEngine.Random.Range(-0.25f, 0.25f), roomHeight * UnityEngine.Random.Range(-0.25f, 0.25f));
			RelicConfig relicConfig = PlayerMgr.Inst.ItemCtrller.GetRelicConfig(67);
			SummonSupplyBoxes(point, relicConfig.int1.result);
		}
		FOJBHAPLBIJ.ReportStageStarted(DataMgr.selectedWorldData.battleData11, CurrentLevel, isBossFight, isBossFight ? currentStageSpawnInfo.duration : 0f);
		RefreshSpawnChanceCache();
		if (isBossFight)
		{
			LevelMgr.Inst.CurrentRoomCtrller.MaskNoFinish();
		}
		specialMonsterSpawnIDs.Clear();
		if (testSpawnMonster318)
		{
			specialMonsterSpawnIDs.Add(131801);
		}
		if (testSpawnMonster331)
		{
			specialMonsterSpawnIDs.Add(133101);
		}
		if (!testSpawnMonster318 && !testSpawnMonster331 && isGroupUnitWave)
		{
			specialMonsterSpawnIDs.Add((UnityEngine.Random.value < 0.5f) ? 131801 : 133101);
		}
		if (isEliteFight)
		{
			for (int i = 0; i < initialEliteCount; i++)
			{
				int num = testCtrller.GetEndlessEliteOverrideID();
				if (num == 0 && CurrentLevel > 100 && UnityEngine.Random.value < specialEliteChance)
				{
					num = 306401;
				}
				bool useEndlessTestType = testCtrller.UseEndlessTestType;
				int id = TakeEliteFromPool((num != 0 && useEndlessTestType) ? null : PlayerMgr.Inst.BaData.endlessEliteIDPool, eliteIDs, num, useEndlessTestType);
				Vector3 vector = LevelMgr.Inst.CurrentRoomCtrller.CenterPoint;
				if (initialEliteCount > 1)
				{
					vector = GetMonsterSpawnPoint(vector + Vector3.right * ((float)i - (float)(initialEliteCount - 1) * 0.5f) * 5f);
				}
				SummonSingle(id, vector, 0f, 2.5f);
			}
			ApplyEliteSpawnRestrictions(currentStageSpawnInfo, initialEliteCount);
			RefreshSpawnChanceCache();
		}
		EventMgr.EndlessStageStart();
		StageFinished = false;
		if (!isBossFight && currentStageSpawnInfo.spawnChances.Count > 0)
		{
			GetNextSummon();
			int weightToSpawn = ScaleSpawnParameterForElites(currentStageSpawnInfo.initialSpawnCount, initialEliteCount);
			ReplenishMonsters(weightToSpawn);
		}
	}

	internal static int TakeEliteFromPool(List<int> pool, List<int> candidates, int overrideID, bool forceTestStage)
	{
		if (overrideID == 0 || !forceTestStage)
		{
			if (pool.Count == 0)
			{
				pool.AddRange(candidates);
				pool.Upset();
			}
			if (overrideID == 0)
			{
				overrideID = pool[0];
			}
			pool.RemoveAt(0);
		}
		return overrideID;
	}

	private void ApplyEliteSpawnRestrictions(EndlessBattleSpawnInfo.StageSpawnInfo spawnInfo, int eliteCount)
	{
		bool flag = false;
		bool flag2 = eliteCount < 3;
		bool flag3 = eliteCount < 2;
		for (int i = 0; i < spawnInfo.spawnChances.Count; i++)
		{
			EndlessBattleSpawnInfo.EndlessUnitGroup unitGroup = spawnInfo.spawnChances[i].unitGroup;
			if (!flag && unitGroup == EndlessBattleSpawnInfo.EndlessUnitGroup.ShooterHeavy)
			{
				flag = true;
				removedEliteHeavyShooterChance = spawnInfo.spawnChances[i];
				hasRemovedEliteHeavyShooterChance = true;
				spawnInfo.spawnChances.RemoveAt(i--);
			}
			else if (!flag2 && unitGroup == EndlessBattleSpawnInfo.EndlessUnitGroup.MeleeHeavy)
			{
				flag2 = true;
				removedEliteHeavyMeleeChance = spawnInfo.spawnChances[i];
				hasRemovedEliteHeavyMeleeChance = true;
				spawnInfo.spawnChances.RemoveAt(i--);
			}
			else if (!flag3 && unitGroup == EndlessBattleSpawnInfo.EndlessUnitGroup.ShooterNormal)
			{
				flag3 = true;
				removedEliteNormalShooterChance = spawnInfo.spawnChances[i];
				hasRemovedEliteNormalShooterChance = true;
				spawnInfo.spawnChances.RemoveAt(i--);
			}
			if (flag && flag2 && flag3)
			{
				break;
			}
		}
	}

	private void RestoreEliteSpawnChancesAfterDeath()
	{
		if (remainingEliteCount < initialEliteCount)
		{
			bool num = remainingEliteCount <= 2;
			bool flag = remainingEliteCount <= 1;
			bool flag2 = remainingEliteCount == 0;
			bool flag3 = false;
			if (num && hasRemovedEliteNormalShooterChance)
			{
				currentStageSpawnInfo.spawnChances.Add(removedEliteNormalShooterChance);
				hasRemovedEliteNormalShooterChance = false;
				flag3 = true;
			}
			if (flag && hasRemovedEliteHeavyMeleeChance)
			{
				currentStageSpawnInfo.spawnChances.Add(removedEliteHeavyMeleeChance);
				hasRemovedEliteHeavyMeleeChance = false;
				flag3 = true;
			}
			if (flag2 && hasRemovedEliteHeavyShooterChance)
			{
				currentStageSpawnInfo.spawnChances.Add(removedEliteHeavyShooterChance);
				hasRemovedEliteHeavyShooterChance = false;
				flag3 = true;
			}
			if (flag3)
			{
				RefreshSpawnChanceCache();
				GetNextSummon();
			}
		}
	}

	private void RefreshSpawnChanceCache()
	{
		List<EndlessBattleSpawnInfo.SpawnChance> list = currentStageSpawnInfo.spawnChances;
		spawnID = new int[list.Count];
		spawnChances = new float[list.Count];
		for (int i = 0; i < list.Count; i++)
		{
			spawnID[i] = (int)list[i].unitType;
			spawnChances[i] = list[i].chance;
		}
	}

	public void RegisterBoss(UnitProperty boss)
	{
		if (!existingBosses.Contains(boss))
		{
			existingBosses.Add(boss);
			if (!(boss.UnitBas is Boss54_Spawner))
			{
				StartBossSpawnDialogue(boss);
			}
		}
	}

	public void StartBossSpawnDialogue(UnitProperty boss)
	{
		int textID = UnityEngine.Random.Range(914001, 914011);
		StartCoroutine(ShowSpawnDialogueWhenReady(boss, textID));
	}

	public void SpawnElite(EndlessSpawnEffectSystem.CreateEndlessMonsterRequest request)
	{
		UnitProperty component = ObjPoolMgr.Inst.GetGO("Prefabs/Units/" + request.monsterID, request.monsterPosition).GetComponent<UnitProperty>();
		existingElites.Add(component);
		LevelMgr.Inst.CurrentRoomCtrller.MaskNoFinish();
		if (existingElites.Count == initialEliteCount)
		{
			UnitProperty unit = existingElites[UnityEngine.Random.Range(0, existingElites.Count)];
			int textID = UnityEngine.Random.Range(913001, 913016);
			StartCoroutine(ShowSpawnDialogueWhenReady(unit, textID));
		}
	}

	public void UnlockGalleryOnEncounter(int unitID)
	{
		if (UnitConfig.map.TryGetValue(unitID, out var item) && item.inGallery)
		{
			GalleryCategory category;
			bool flag;
			switch (item.unitType)
			{
			default:
				return;
			case UnitType.Monster:
			case UnitType.WillAttack:
			case UnitType.NotAttack:
				category = GalleryCategory.Monster;
				flag = DataMgr.selectedWorldData.galleryUnlockedMonsters.Contains(unitID);
				break;
			case UnitType.Elite:
			case UnitType.Boss:
				category = GalleryCategory.Boss;
				flag = DataMgr.selectedWorldData.galleryUnlockedBosses.Contains(unitID);
				break;
			}
			if (!flag)
			{
				DataMgr.selectedWorldData.GalleryUnlock(category, unitID);
			}
		}
	}

	public override void Select()
	{
		outline.enabled = true;
	}

	public override void Unselect()
	{
		outline.enabled = false;
	}

	public override void Interact()
	{
		DoorBase_Dots doorBase = default(DoorBase_Dots);
		doorBase.rewardType = LevelRewardType.None;
		SpecialObj301EndlessStoreCtrller.Inst.PrepareForLevelTransition();
		BattleMgr.Inst.PlayerEnterDoor(doorBase);
		SetDotsObjLayer(interactiveEntity, isOpen: false);
	}

	internal void SpawnExplorerDoor(RelicConfig explorerHat, bool useSavedTarget)
	{
		if (CurrentLevel == 0 || !hasNextWaveDoor || !base.isActiveAndEnabled || !UnitDotsSyncSystem.EntityIsValid(interactiveEntity))
		{
			return;
		}
		if (explorerDoor != null)
		{
			explorerHat.intTimer = explorerDoor.TargetLevel;
			return;
		}
		BattleData battleData = DataMgr.selectedWorldData.battleData11;
		explorerHat.intTimer = battleData.GetEndlessShortcutTargetLevel(explorerHat.int1.result, explorerHat.int2.result, useSavedTarget ? new int?(explorerHat.intTimer) : ((int?)null));
		if (explorerHat.intTimer > CurrentLevel)
		{
			Vector3 position = base.transform.position;
			base.transform.position = position + Vector3.left * 2f;
			LocalTransform componentData = entityManager.GetComponentData<LocalTransform>(interactiveEntity);
			componentData.Position = base.transform.position;
			entityManager.SetComponentData(interactiveEntity, componentData);
			anima.transform.position = Tool2D.GetLayerPoint(base.transform, StageFinished ? LayerCorrectType.T6Door : LayerCorrectType.AccessOpen);
			explorerDoor = UnityEngine.Object.Instantiate(ABResources.LoadAsset<GameObject>("Prefabs/SpecialObjs/31901"), position + Vector3.right * 2f, base.transform.rotation, base.transform.parent).GetComponent<SpecialObj319EndlessExplorerDoor>();
			EndlessPortalSkin.Apply(portalSkin, explorerDoor.anima, explorerDoor.outline, EndlessPortalSkin.Signal.Explorer);
			explorerDoor.Initialize(explorerHat.intTimer, StageFinished);
			text_StageClear.transform.parent.localPosition += Vector3.right * 2f;
		}
	}

	public void OnStageFinish(Vector3 position)
	{
		if (!isStaticWave)
		{
			RoomController currentRoomCtrller = LevelMgr.Inst.CurrentRoomCtrller;
			EndlessSpawnEffectSystem.CancelPendingSpawns(entityManager);
			bool num = weakenStage > 0;
			if (num)
			{
				weakenStage--;
			}
			if (PlayerMgr.Inst.ItemCtrller.relicCfg_Alchemy != null)
			{
				CoinAttractionRoom = currentRoomCtrller;
				QuickCreateSystem.Inst.AttractExistingEndlessCoins(currentRoomCtrller.MapPos, PlayerMgr.Inst.PlayerPointIgnoreZ);
			}
			FOJBHAPLBIJ.ReportStageCleared(DataMgr.selectedWorldData.battleData11, CurrentLevel, isBossFight, stageTimer, isBossFight ? currentStageSpawnInfo.duration : 0f);
			if (currentRoomCtrller.roomCfg.overrideThemeColor == Vector4Data.Zero)
			{
				LevelMgr.Inst.ChangeGlobalLightColor(currentRoomCtrller.roomCfg.themeType);
			}
			else
			{
				LevelMgr.Inst.ChangeGlobalLightColor(currentRoomCtrller.roomCfg.overrideThemeColor.GetColor());
			}
			if (isBossFight)
			{
				ClearBossWaveTargets(currentRoomCtrller);
			}
			waveMonsters.Clear();
			currentRoomCtrller.OnRoomFinish(position);
			if (hasNextWaveDoor)
			{
				anima.transform.position = Tool2D.GetLayerPoint(base.transform, LayerCorrectType.T6Door);
				anima.Play("EndlessPortalOpen");
			}
			ShowStageClearText();
			Debug.Log("EndlessStage" + BattleMgr.Inst.CurrentLevel + "Finish!!!");
			SteamAchievementMgr.RecordEndlessWaveCleared(CurrentLevel);
			EventMgr.EndlessStageClear();
			if (num)
			{
				GameUISingletonMono<UIEndlessBattle>.Inst.WeakenHint(levelDecreased: true);
			}
			if (CurrentLevel == 3)
			{
				Story_EndlessStore.Create(base.transform, 9112);
			}
			StartCoroutine(DelayAddCoin());
		}
	}

	public int GetFinishLevelCoinCount(int enteringShortcutLevels = 0)
	{
		decimal num = (decimal)finishLevelBaseDropCount + (decimal)DataMgr.selectedWorldData.GetEndlessFinishCoinCount();
		PlayerItemController itemCtrller = PlayerMgr.Inst.ItemCtrller;
		RelicConfig relicConfig = itemCtrller.GetRelicConfig(1010);
		decimal num2 = (decimal)(itemCtrller.relicCfg_Collector?.int1.result ?? 0) + (decimal)(itemCtrller.relicCfg_MoreCoinOutput?.int1.result ?? 0) + (decimal)(relicConfig?.int1.result ?? 0);
		RelicConfig relicConfig2 = itemCtrller.GetRelicConfig(1006);
		decimal num3 = ((enteringShortcutLevels > 0) ? GameConstManaged.GetEndlessShortcutRewardMultiplier((relicConfig2?.level ?? 0) + enteringShortcutLevels, relicConfig2) : (1m + (decimal)(relicConfig2?.int1.result ?? 0) / 100m));
		decimal d = num * (1m + num2 / 100m) * num3;
		return (int)System.Math.Min(2147483647m, decimal.Ceiling(d));
	}

	private IEnumerator DelayAddCoin()
	{
		yield return new WaitForSeconds(0.3f);
		int finishLevelCoinCount = GetFinishLevelCoinCount();
		PlayerMgr.Inst.AddCoinReward(finishLevelCoinCount);
	}

	private void GetNextSummon()
	{
		if (currentStageSpawnInfo.spawnChances.Count != 0)
		{
			nextSpawnID = currentStageSpawnInfo.spawnChances[GeneralTool.GetWeightRandom(spawnChances)].unitType;
			nextSpawnWeight = EndlessUnitConfig.dic[(int)nextSpawnID].spawnWeight;
		}
	}

	private int ReserveMonsterWeight(int requestedWeight)
	{
		if (remainingSpawnWeight <= 0)
		{
			return 0;
		}
		int num = Mathf.Min(requestedWeight, remainingSpawnWeight);
		remainingSpawnWeight -= num;
		pendingSpawnWeight += num;
		pendingSpawnCount++;
		return num;
	}

	public void RegisterWaveMonster(Entity entity, int weight)
	{
		pendingSpawnWeight -= weight;
		pendingSpawnCount--;
		activeSpawnWeight += weight;
		waveMonsters.Add(entity);
	}

	internal static int CollectLivingWaveMonsters(EntityManager manager, List<Entity> roomMonsters, List<Entity> trackedMonsters, HashSet<Entity> livingMonsters)
	{
		livingMonsters.Clear();
		Collect(roomMonsters);
		Collect(trackedMonsters);
		return livingMonsters.Count;
		void Collect(List<Entity> monsters)
		{
			foreach (Entity monster in monsters)
			{
				if (IsLivingWaveTarget(manager, monster) || IsMonster333DeathPending(manager, monster))
				{
					livingMonsters.Add(monster);
				}
			}
		}
	}

	private static bool IsMonster333DeathPending(EntityManager manager, Entity entity)
	{
		if (manager.HasComponent<Monster333_Dots>(entity))
		{
			return manager.GetComponentData<Monster333_Dots>(entity).DeathPending;
		}
		return false;
	}

	private bool HasPendingMonster333Deaths()
	{
		foreach (Entity livingWaveMonster in livingWaveMonsters)
		{
			if (IsMonster333DeathPending(entityManager, livingWaveMonster))
			{
				return true;
			}
		}
		return false;
	}

	internal static bool CanFinishNormalWave(int remainingWeight, int pendingCount, int eliteCount, int specialGroupCount, int livingMonsterCount, int remainPass)
	{
		if (remainingWeight == 0 && pendingCount == 0 && eliteCount == 0 && specialGroupCount == 0)
		{
			return livingMonsterCount <= Mathf.Max(0, remainPass);
		}
		return false;
	}

	internal static void ClearRemainingWaveMonsters(EntityManager manager, HashSet<Entity> livingMonsters)
	{
		foreach (Entity livingMonster in livingMonsters)
		{
			if (IsLivingWaveTarget(manager, livingMonster))
			{
				ClearWaveTarget(manager, livingMonster);
			}
		}
	}

	private static bool IsLivingWaveTarget(EntityManager manager, Entity entity, bool includeBossTargets = false)
	{
		if (!manager.HasComponent<UnitProperty_Dots>(entity))
		{
			return false;
		}
		UnitProperty_Dots componentData = manager.GetComponentData<UnitProperty_Dots>(entity);
		if (componentData.isDead)
		{
			return false;
		}
		UnitType unitType = componentData.unitCfg.unitType;
		bool flag = unitType == UnitType.WillAttack && componentData.id != 132001;
		if (unitType != UnitType.Monster && (!includeBossTargets || !(unitType == UnitType.Elite || unitType == UnitType.Boss || flag)))
		{
			return false;
		}
		if (manager.HasComponent<UnitPptReference>(entity))
		{
			UnitProperty unitPpt = manager.GetComponentObject<UnitPptReference>(entity).unitPpt;
			if ((bool)unitPpt && !unitPpt.AlreadyDead)
			{
				return !unitPpt.UnitBas.deadStayed;
			}
			return false;
		}
		return true;
	}

	private static void ClearWaveTarget(EntityManager manager, Entity entity)
	{
		UnitProperty_Dots componentData = manager.GetComponentData<UnitProperty_Dots>(entity);
		componentData.unitCfg.triggerDeadEvent = false;
		componentData.deadDropItemInfos = default(BlobAssetReference<BlobArray<ItemInfo>>);
		componentData.voidExplosionData = default(Spell3129VoidExplosion.VoidExplosionData_Dots);
		componentData.CanTouch = (componentData.CanBeTarget = false);
		if (manager.HasComponent<EndlessMonsterTag>(entity))
		{
			EndlessMonsterTag componentData2 = manager.GetComponentData<EndlessMonsterTag>(entity);
			componentData2.clearedWithWave = true;
			manager.SetComponentData(entity, componentData2);
		}
		TakeDamageInfo_Dots info_Dots = TakeDamageInfo_Dots.NewInfo(AttackerType.NothingSpecial);
		info_Dots.isTargetDead = true;
		componentData.AnnouncedDeath(info_Dots, entity);
		manager.SetComponentData(entity, componentData);
	}

	private void ClearBossWaveTargets(RoomController room)
	{
		CollectLivingWaveMonsters(entityManager, room.monsterEttList, waveMonsters, livingWaveMonsters);
		foreach (Entity targetableEtt in room.targetableEttList)
		{
			if (IsLivingWaveTarget(entityManager, targetableEtt, includeBossTargets: true))
			{
				livingWaveMonsters.Add(targetableEtt);
			}
		}
		foreach (Entity livingWaveMonster in livingWaveMonsters)
		{
			if (entityManager.HasComponent<UnitPptReference>(livingWaveMonster))
			{
				entityManager.GetComponentObject<UnitPptReference>(livingWaveMonster).unitPpt.gameObject.SetActive(value: false);
				room.UnitUnregister(livingWaveMonster);
				if (entityManager.Exists(livingWaveMonster))
				{
					entityManager.DestroyEntity(livingWaveMonster);
				}
			}
			else
			{
				ClearWaveTarget(entityManager, livingWaveMonster);
			}
		}
	}

	internal static int AdvanceTimedSpawn(ref float timeRemaining, float deltaTime, int minimum, int maximum, int eliteCount)
	{
		if (deltaTime <= 0f)
		{
			return 0;
		}
		timeRemaining -= deltaTime;
		if (timeRemaining > 0f)
		{
			return 0;
		}
		timeRemaining = UnityEngine.Random.Range(1f, 5f);
		minimum = Mathf.Max(0, minimum);
		maximum = Mathf.Max(minimum, maximum);
		return ScaleSpawnParameterForElites(UnityEngine.Random.Range(minimum - 1, maximum) + 1, eliteCount);
	}

	private void ReplenishMonsters(int weightToSpawn)
	{
		Vector3 point;
		while (weightToSpawn > 0 && remainingSpawnWeight > 0 && waveMonsters.Count + pendingSpawnCount < 200 && TryGetRandomMonsterSpawnPoint(out point))
		{
			int num = ((!GameConstManaged.endlessGroupSummonType.Contains(nextSpawnID)) ? 1 : ((int)Mathf.Clamp(UnityEngine.Random.value * (float)CurrentLevel / 2f * currentStageSpawnInfo.GetSummonChance(nextSpawnID), 1f, 10f)));
			RandomizeSummonPoints(num, point);
			for (int i = 0; i < num; i++)
			{
				if (weightToSpawn <= 0)
				{
					break;
				}
				if (remainingSpawnWeight <= 0)
				{
					break;
				}
				if (waveMonsters.Count + pendingSpawnCount >= 200)
				{
					break;
				}
				int id = (int)nextSpawnID;
				int num2 = ReserveMonsterWeight(nextSpawnWeight);
				Vector3 point2 = randomSummonPoints[i];
				float delay = UnityEngine.Random.Range(0f, 0.5f);
				int waveWeight = num2;
				SummonSingle(id, point2, delay, null, waveWeight);
				weightToSpawn -= num2;
				GetNextSummon();
			}
		}
	}

	private IEnumerator CreateEliteDrop(UnitProperty elite)
	{
		Vector3 position = elite.transform.position;
		yield return new WaitUntil(() => elite.AlreadyDead);
		remainingEliteCount--;
		RestoreEliteSpawnChancesAfterDeath();
		Vector3 navMeshPointIngoreZ = Tool2D.GetNavMeshPointIngoreZ(position);
		QuickCreateSystem.Inst.CreateItem(LevelMgr.Inst.CurrentRoomMapPos, OutputMgr.GetEndlessSupplyBox(), navMeshPointIngoreZ);
		List<ItemInfo> list = new List<ItemInfo>();
		for (int i = 0; i < eliteDropCount; i++)
		{
			list.Add(new ItemInfo(ItemType.Resource, 11));
		}
		QuickCreateSystem.Inst.CreateItemDrop(LevelMgr.Inst.CurrentRoomMapPos, DTool.ListToBlobArray(list), navMeshPointIngoreZ, 1f, 0.1f, fromEnemyDeath: true);
	}

	private IEnumerator CreateBossDrop(Vector3 position)
	{
		yield return new WaitForSeconds(2f);
		if (!StageFinished && HasLivingPlayer())
		{
			QuickCreateSystem.Inst.CreateItemDrop(LevelMgr.Inst.CurrentRoomMapPos, OutputMgr_Dots.GetEliteOrBossItemInfos(), position, 1f);
			bossFightWeakenRemainTime = 0f;
			StageFinished = true;
			OnStageFinish(position);
			MusicMgr.Inst.UpdateThemeMusic();
		}
	}

	internal static bool CanSpawnSupplyBoxes(bool isBossFight, bool stageFinished, int weakenStage)
	{
		if (!isBossFight && !stageFinished)
		{
			return weakenStage <= 0;
		}
		return false;
	}

	private void UpdateSupplyBox(float combatDeltaTime)
	{
		if (CanSpawnSupplyBoxes(isBossFight, StageFinished, weakenStage) && GameMgr.InEndlessMode && DataMgr.selectedWorldData.endless_LevelOfSupplyBox > 0 && !(bossFightWeakenRemainTime <= combatDeltaTime))
		{
			int num = DataMgr.selectedWorldData.battleData11.AdvanceEndlessSupplyTimer(combatDeltaTime);
			for (int i = 0; i < num; i++)
			{
				Vector3 point = roomCenter + new Vector3(roomWidth * UnityEngine.Random.Range(-0.5f, 0.5f), roomHeight * UnityEngine.Random.Range(-0.5f, 0.5f));
				SummonSupplyBoxes(point, 1);
			}
		}
	}

	private void SummonSupplyBoxes(Vector3 point, int count)
	{
		if (CanSpawnSupplyBoxes(isBossFight, StageFinished, weakenStage))
		{
			count += PlayerMgr.Inst.ItemCtrller.relicCfg_SuperSupply?.int1.result ?? 0;
			Vector3[] circleDancePoints = Tool2D.GetCircleDancePoints(Vector3.zero, count, 0.75f);
			Vector3 monsterSpawnPoint = GetMonsterSpawnPoint(point, 2f + circleDancePoints[0].magnitude);
			for (int i = 0; i < count; i++)
			{
				SummonSingle(132001, monsterSpawnPoint + circleDancePoints[i], 0f, null);
			}
		}
	}

	private bool HasLivingPlayer()
	{
		if ((bool)PlayerMgr.Inst && PlayerMgr.Inst.TryGetPlayerPpt(out var playerPpt) && !playerPpt.isDead)
		{
			return playerPpt.unitCfg.currentHP > 0.0;
		}
		return false;
	}

	private void Update()
	{
		if (!GameMgr.InEndlessMode)
		{
			return;
		}
		if (stageClearTextFadeTime >= 0f && Time.unscaledTime >= stageClearTextFadeTime)
		{
			text_StageClear.CrossFadeAlpha(0f, 0.5f, ignoreTimeScale: true);
			stageClearTextFadeTime = -1f;
		}
		UpdateEnemyDialogue();
		if (StageFinished || isStaticWave || GameUISingletonMono<UIBossShow>.StaticIsOpen || UIMgr.Inst.uiFade.IsOpen)
		{
			return;
		}
		if (!frame1Initialized)
		{
			if (!(LevelMgr.Inst.CurrentRoomCtrller.nms_Ground.navMeshData == null) && SpecialObj301EndlessStoreCtrller.Inst.InitializeStore())
			{
				Frame1Initialze();
				frame1Initialized = true;
			}
		}
		else
		{
			if (!HasLivingPlayer())
			{
				return;
			}
			dialogueTimer -= Time.deltaTime;
			stageTimer += Time.deltaTime;
			if (!isBossFight)
			{
				UpdateSupplyBox(Time.deltaTime);
			}
			bossFightWeakenRemainTime -= Time.deltaTime;
			while (bossFightWeakenRemainTime <= 0f)
			{
				weakenStage++;
				GameUISingletonMono<UIEndlessBattle>.Inst.WeakenHint();
				LevelMgr.Inst.ChangeGlobalLightColor(new Color(0.8f, 0f, 0f));
				bossFightWeakenRemainTime += 30f;
			}
			if (!isBossFight)
			{
				if (isEliteFight && existingElites.Count > 0)
				{
					for (int num = existingElites.Count - 1; num >= 0; num--)
					{
						if (existingElites[num].UnitBas.deadStayed)
						{
							StartCoroutine(CreateEliteDrop(existingElites[num]));
							existingElites.RemoveAt(num);
						}
					}
				}
				activeSpawnWeight = 0;
				for (int num2 = waveMonsters.Count - 1; num2 >= 0; num2--)
				{
					Entity entity = waveMonsters[num2];
					if (!entityManager.HasComponent<UnitProperty_Dots>(entity) || entityManager.GetComponentData<UnitProperty_Dots>(entity).isDead)
					{
						waveMonsters.RemoveAt(num2);
					}
					else
					{
						activeSpawnWeight += entityManager.GetComponentData<EndlessMonsterTag>(entity).waveWeight;
					}
				}
				int spawnDensityEliteCount = SpawnDensityEliteCount;
				int num3 = ScaleSpawnParameterForElites(currentStageSpawnInfo.spawnThreshold, spawnDensityEliteCount);
				int a = ScaleSpawnParameterForElites(currentStageSpawnInfo.replenishSpawnCount, spawnDensityEliteCount);
				if (currentStageSpawnInfo.spawnChances.Count > 0 && remainingSpawnWeight > 0 && activeSpawnWeight + pendingSpawnWeight < num3)
				{
					int weightToSpawn = Mathf.Max(a, num3 - activeSpawnWeight - pendingSpawnWeight + 1);
					ReplenishMonsters(weightToSpawn);
				}
				if (remainingSpawnWeight > 0 && currentStageSpawnInfo.spawnChances.Count > 0)
				{
					int num4 = AdvanceTimedSpawn(ref timedSpawnRemainingTime, Time.deltaTime, currentStageSpawnInfo.timedSpawnCountMin, currentStageSpawnInfo.timedSpawnCountMax, spawnDensityEliteCount);
					if (num4 > 0)
					{
						ReplenishMonsters(num4);
					}
				}
				if (specialMonsterSpawnIDs.Count > 0 && stageTimer >= 5f)
				{
					for (int num5 = specialMonsterSpawnIDs.Count - 1; num5 >= 0; num5--)
					{
						if (specialMonsterSpawnIDs[num5] == 131801)
						{
							SpawnMonster318Group();
						}
						else
						{
							SpawnMonster331Group();
						}
					}
					specialMonsterSpawnIDs.Clear();
				}
				if (remainingSpawnWeight == 0 && pendingSpawnCount == 0 && remainingEliteCount == 0 && specialMonsterSpawnIDs.Count == 0)
				{
					int livingMonsterCount = CollectLivingWaveMonsters(entityManager, LevelMgr.Inst.CurrentRoomCtrller.monsterEttList, waveMonsters, livingWaveMonsters);
					if (CanFinishNormalWave(remainingSpawnWeight, pendingSpawnCount, remainingEliteCount, specialMonsterSpawnIDs.Count, livingMonsterCount, currentStageSpawnInfo.remainPass) && !HasPendingMonster333Deaths())
					{
						StageFinished = true;
						ClearRemainingWaveMonsters(entityManager, livingWaveMonsters);
						OnStageFinish(PlayerMgr.Inst.PlayerPointIgnoreZ);
						return;
					}
				}
			}
			if (!isBossFight || existingBosses.Count <= 0)
			{
				return;
			}
			bool flag = false;
			Vector3 point = Vector3.zero;
			for (int num6 = existingBosses.Count - 1; num6 >= 0; num6--)
			{
				if (existingBosses[num6].UnitBas.deadStayed)
				{
					flag = true;
					point = existingBosses[num6].transform.position;
					existingBosses.RemoveAt(num6);
				}
			}
			if (flag && existingBosses.Count == 0)
			{
				Vector3 doorToWalkablePoint = LevelMgr.Inst.CurrentRoomCtrller.GetDoorToWalkablePoint(point);
				StartCoroutine(CreateBossDrop(doorToWalkablePoint));
			}
		}
	}

	private void ClearEnemyDialogue()
	{
		foreach (EnemySpeaker enemySpeaker in enemySpeakers)
		{
			if (enemySpeaker.speaking)
			{
				GameUISingletonMono<UIDialogueMgr>.Inst.SDUnregister(enemySpeaker.anchor);
				enemySpeaker.speaking = false;
			}
		}
	}

	private Vector3 GetEnemyDialoguePoint(Entity entity)
	{
		UnitProperty_Dots componentData = entityManager.GetComponentData<UnitProperty_Dots>(entity);
		LocalTransform componentData2 = entityManager.GetComponentData<LocalTransform>(entity);
		Vector3 result = Tool2D.GetLayerPoint(componentData2.Position);
		float num = componentData2.Scale;
		if (entityManager.HasComponent<UnitPptReference>(entity))
		{
			Transform obj = entityManager.GetComponentObject<UnitPptReference>(entity).unitPpt.tsf_Layer;
			result = obj.position;
			num = obj.lossyScale.y;
		}
		result.y += componentData.unitCfg.relicShowHPUIHight * num + dialogueHeight;
		return result;
	}

	private IEnumerator ShowSpawnDialogueWhenReady(UnitProperty unit, int textID)
	{
		yield return null;
		yield return null;
		Entity entity = unit.myEntity;
		while (GameUISingletonMono<UIBossShow>.StaticIsOpen || UIMgr.Inst.uiFade.IsOpen)
		{
			yield return null;
		}
		if (base.isActiveAndEnabled && !StageFinished && entityManager.HasComponent<UnitProperty_Dots>(entity))
		{
			UnitProperty_Dots componentData = entityManager.GetComponentData<UnitProperty_Dots>(entity);
			if (!componentData.isDead && !componentData.disabled)
			{
				ShowEnemyDialogue(entity, textID);
			}
		}
	}

	private void UpdateEnemyDialogue()
	{
		if (StageFinished)
		{
			ClearEnemyDialogue();
		}
		else
		{
			if (!frame1Initialized)
			{
				return;
			}
			foreach (EnemySpeaker enemySpeaker in enemySpeakers)
			{
				if (enemySpeaker.speaking)
				{
					if (!entityManager.HasComponent<UnitProperty_Dots>(enemySpeaker.entity) || entityManager.GetComponentData<UnitProperty_Dots>(enemySpeaker.entity).isDead || entityManager.GetComponentData<UnitProperty_Dots>(enemySpeaker.entity).disabled)
					{
						GameUISingletonMono<UIDialogueMgr>.Inst.SDUnregister(enemySpeaker.anchor);
						enemySpeaker.speaking = false;
					}
					else
					{
						enemySpeaker.anchor.position = GetEnemyDialoguePoint(enemySpeaker.entity);
					}
				}
			}
		}
	}

	public void TryEnemyDialogue(Entity entity)
	{
		if (!(dialogueTimer > 0f) && base.isActiveAndEnabled && entityManager.GetComponentData<UnitProperty_Dots>(entity).unitCfg.unitType == UnitType.Monster)
		{
			dialogueTimer = dialogueInterval.RandomResult();
			ShowEnemyDialogue(entity, UnityEngine.Random.Range(912001, 912030));
		}
	}

	private void ShowEnemyDialogue(Entity entity, int textID)
	{
		int num = enemySpeakers.FindIndex((EnemySpeaker entry) => !entry.speaking);
		if (num < 0)
		{
			Transform transform = new GameObject("EnemyDialogueAnchor").transform;
			transform.SetParent(base.transform);
			enemySpeakers.Add(new EnemySpeaker
			{
				anchor = transform
			});
			num = enemySpeakers.Count - 1;
		}
		EnemySpeaker speaker = enemySpeakers[num];
		speaker.entity = entity;
		speaker.anchor.position = GetEnemyDialoguePoint(entity);
		speaker.speaking = true;
		UIDialogueBubble_Soft uIDialogueBubble_Soft = GameUISingletonMono<UIDialogueMgr>.Inst.SDShow(textID, speaker.anchor, 0f, isFlip: false, delegate
		{
			speaker.speaking = false;
		}, dialogueDuration);
		uIDialogueBubble_Soft.KeepInsideScreen = entityManager.GetComponentData<UnitProperty_Dots>(entity).unitCfg.unitType == UnitType.Boss;
		if (entityManager.HasComponent<UnitPptReference>(entity) && entityManager.GetComponentObject<UnitPptReference>(entity).unitPpt.UnitBas is Boss54 boss)
		{
			uIDialogueBubble_Soft.KeepInsideScreen = boss.bossSize == Boss54.BossSize.Large;
		}
	}

	private Vector3 GetMonsterSpawnPoint(Vector3 point, float border = 2f)
	{
		if (HasSpawnBoundary)
		{
			EndlessTerrain.Plan? plan = spawnContour;
			if (plan.HasValue)
			{
				Vector2 vector = plan.GetValueOrDefault().ClampSpawn(point - spawnBoundaryOrigin, border);
				point.x = vector.x + spawnBoundaryOrigin.x;
				point.y = vector.y + spawnBoundaryOrigin.y;
			}
			else if (spawnBoundary != null)
			{
				spawnBoundary.RefreshWallPlanes();
				point = spawnBoundary.Clamp(point, border);
			}
			else
			{
				point = Tool2D.PointWithinRoundedRange(point, spawnBoundaryOrigin, roomWidth, roomHeight, spawnCornerRadius, border);
			}
			if (Tool2D.PointOnNavMeshNearPlane(point) && !UnitDotsSyncSystem.HaveCollider(point, border - 0.1f, GameConst.Filter_Border))
			{
				return point;
			}
		}
		point = Tool2D.PointWithinRange(point, roomCenter, roomWidth, roomHeight, border);
		RoomController currentRoomCtrller = LevelMgr.Inst.CurrentRoomCtrller;
		point = currentRoomCtrller.GetDoorToWalkablePoint(point);
		if (NavMesh.FindClosestEdge(Tool2D.IgnoreZPoint(point, -0.05f), out var hit, 16) && hit.distance >= border)
		{
			return point;
		}
		Vector3 doorToWalkablePoint = currentRoomCtrller.GetDoorToWalkablePoint(roomCenter);
		Vector3 result = doorToWalkablePoint;
		float num = 0f;
		float num2 = 1f;
		for (int i = 0; i < 8; i++)
		{
			float num3 = (num + num2) * 0.5f;
			Vector3 doorToWalkablePoint2 = currentRoomCtrller.GetDoorToWalkablePoint(Vector3.Lerp(doorToWalkablePoint, point, num3));
			if (NavMesh.FindClosestEdge(Tool2D.IgnoreZPoint(doorToWalkablePoint2, -0.05f), out hit, 16) && hit.distance >= border)
			{
				num = num3;
				result = doorToWalkablePoint2;
			}
			else
			{
				num2 = num3;
			}
		}
		return result;
	}

	private bool TryGetRandomMonsterSpawnPoint(out Vector3 point)
	{
		point = default(Vector3);
		float border = (HasSpawnBoundary ? (GetUnitSpawnSize((int)nextSpawnID).radius + 0.1f) : 2f);
		for (int i = 0; i < 30; i++)
		{
			point = GetMonsterSpawnPoint(roomCenter + new Vector3(roomWidth * UnityEngine.Random.Range(-0.5f, 0.5f), roomHeight * UnityEngine.Random.Range(-0.5f, 0.5f)), border);
			if (Tool2D.IgnoreZDistanceSqr(point, PlayerMgr.Inst.PlayerPoint) >= 9f)
			{
				return true;
			}
		}
		return false;
	}

	private unsafe UnitSpawnSize GetUnitSpawnSize(int id)
	{
		if (unitSpawnSizes.TryGetValue(id, out var value))
		{
			return value;
		}
		using EntityQuery entityQuery = entityManager.CreateEntityQuery(ComponentType.ReadOnly<AllUnitEtt>());
		Entity entity = entityQuery.GetSingleton<AllUnitEtt>().map[id];
		LocalTransform pose = entityManager.GetComponentData<LocalTransform>(entity);
		PhysicsCollider collider = entityManager.GetComponentData<PhysicsCollider>(entity);
		value.isMonster313 = entityManager.HasComponent<Monster313_Dots>(entity);
		value.effectSize = pose.Scale;
		value.radius = DTool.GetPhysicsColliderPlanarRadius(in collider, in pose);
		switch (collider.ColliderPtr->Type)
		{
		case ColliderType.Capsule:
			value.effectSize = ((Unity.Physics.CapsuleCollider*)collider.ColliderPtr)->Radius * 2f * pose.Scale;
			break;
		case ColliderType.Sphere:
			value.effectSize = ((Unity.Physics.SphereCollider*)collider.ColliderPtr)->Radius * 2f * pose.Scale;
			break;
		case ColliderType.Box:
			value.effectSize = ((Unity.Physics.BoxCollider*)collider.ColliderPtr)->Size.x * pose.Scale;
			break;
		}
		if (entityManager.HasComponent<Monster326_Dots>(entity))
		{
			float tailSpacing = entityManager.GetComponentData<Monster326_Dots>(entity).tailSpacing;
			DynamicBuffer<TailSegment_Dots> buffer = entityManager.GetBuffer<TailSegment_Dots>(entity, isReadOnly: true);
			float num = 0.15f;
			float previousScale = entityManager.GetComponentData<LocalTransform>(buffer[0].Entity).Scale;
			for (int i = 0; i < buffer.Length; i++)
			{
				Entity entity2 = buffer[i].Entity;
				float scale = entityManager.GetComponentData<LocalTransform>(entity2).Scale;
				if (i > 0)
				{
					num += Monster326System.SegmentSpacing(scale, previousScale, tailSpacing);
				}
				previousScale = scale;
				AABB value2 = entityManager.GetComponentData<RenderBounds>(entity2).Value;
				float2 x = (math.abs(value2.Center.xy) + value2.Extents.xy) * scale;
				x.y += num;
				value.radius = math.max(value.radius, math.length(x));
			}
		}
		unitSpawnSizes.Add(id, value);
		return value;
	}

	public void SummonSingle(int id, Vector3 point, float delay = 0f, float? size = null, int waveWeight = 0)
	{
		bool num = UnitConfig.map[id].unitType == UnitType.Elite;
		UnitSpawnSize unitSpawnSize = (num ? default(UnitSpawnSize) : GetUnitSpawnSize(id));
		if (!num)
		{
			if (!size.HasValue)
			{
				size = unitSpawnSize.effectSize;
			}
			point = GetMonsterSpawnPoint(point, HasSpawnBoundary ? (unitSpawnSize.radius + 0.1f) : 2f);
		}
		float num2 = Mathf.Max(1f, size ?? 1f);
		if (unitSpawnSize.isMonster313 && Monster313System.UseEnhancedMode)
		{
			num2 *= 1.5f;
		}
		Vector3 vector = Vector3.zero;
		int num3 = 0;
		if (id == 306201)
		{
			Elite62 component = ABResources.LoadAsset<GameObject>("Prefabs/Units/" + id).GetComponent<Elite62>();
			if (component.SpawnBodyCount > 0)
			{
				Vector3 vector2 = component.GetSpawnBodyPosition(point, component.SpawnBodyCount - 1) - Tool2D.IgnoreZPoint(point);
				num3 = Mathf.Max(0, Mathf.CeilToInt(vector2.magnitude / num2 - 0.5f));
				vector = vector2.normalized * num2;
			}
		}
		CreateSpawnEffect(id, point, num2, delay, waveWeight);
		for (int i = 1; i <= num3; i++)
		{
			Vector3 point2 = Tool2D.IgnoreZPoint(point + vector * i);
			CreateSpawnEffect(0, point2, num2, delay, 0);
		}
	}

	private void CreateSpawnEffect(int id, Vector3 point, float scale, float delay, int waveWeight)
	{
		Entity entity = QuickCreateSystem.Inst.CreateMixedEtt("EF_EndlessMonsterBorn", point);
		EndlessSpawnEffect componentData = entityManager.GetComponentData<EndlessSpawnEffect>(entity);
		componentData.Initialize(id, scale, delay);
		componentData.waveWeight = waveWeight;
		entityManager.SetComponentData(entity, componentData);
	}

	private void SpawnMonster318Group()
	{
		Vector2 zero = Vector2.zero;
		zero = ((!useSpawnDir) ? UnityEngine.Random.insideUnitCircle : monster318SpawnDir);
		Vector2 vector = ((zero.sqrMagnitude > 0.0001f) ? zero.normalized : Vector2.right);
		Vector3 vector2 = new Vector3(vector.y, 0f - vector.x, 0f);
		Vector3 vector3 = PlayerMgr.Inst.PlayerPoint + (Vector3)(vector * (0f - monster318SpawnOffsetDistance));
		EntityManager entityMgr = UnitDotsSyncSystem.entityMgr;
		float num = (float)(monster318SpawnCount - 1) * monster318SpawnSpacing * 0.5f;
		Vector3 vector4 = vector3 - vector2 * num;
		float x = LevelMgr.Inst.CurrentRoomCtrller.RoomScale.x;
		float y = LevelMgr.Inst.CurrentRoomCtrller.RoomScale.y;
		for (int i = 0; i < monster318SpawnCount; i++)
		{
			Vector3 vector5 = vector4 + vector2 * i * monster318SpawnSpacing;
			if (Monster318Utility.WillSetEnterFlag(vector5, vector, roomCenter, x, y))
			{
				UnlockGalleryOnEncounter(131801);
				Entity entity = QuickCreateSystem.Inst.CreateUnit(131801, vector5);
				EndlessSpawnEffectSystem.InitializeDotsMonsterStats(entityMgr, entity);
				Monster318_Dots componentData = entityMgr.GetComponentData<Monster318_Dots>(entity);
				componentData.initDir = vector;
				componentData.deathOffset = monster318DeathOffset;
				componentData.flashTime = monster318FlashSpacing * (float)i;
				componentData.flashSpeed = monster318FlashSpeed;
				entityMgr.SetComponentData(entity, componentData);
				EndlessMonsterTag componentData2 = entityMgr.GetComponentData<EndlessMonsterTag>(entity);
				componentData2.waveWeight = 0;
				entityMgr.SetComponentData(entity, componentData2);
				waveMonsters.Add(entity);
				TryEnemyDialogue(entity);
			}
		}
	}

	private void SpawnMonster331Group()
	{
		int num = Mathf.Max(0, monster331SpawnCount);
		if (num <= 0)
		{
			return;
		}
		Vector3 playerPoint = PlayerMgr.Inst.PlayerPoint;
		float num2 = UnityEngine.Random.Range(0f, MathF.PI * 2f);
		float num3 = MathF.PI * 2f / (float)num;
		float num4 = monster331SpawnStartDistance;
		float x = LevelMgr.Inst.CurrentRoomCtrller.RoomScale.x;
		float y = LevelMgr.Inst.CurrentRoomCtrller.RoomScale.y;
		EntityManager entityMgr = UnitDotsSyncSystem.entityMgr;
		for (int i = 0; i < num; i++)
		{
			float f = num2 + num3 * (float)i;
			Vector2 vector = new Vector2(Mathf.Cos(f), Mathf.Sin(f));
			Vector2 vector2 = -vector;
			Vector3 vector3 = playerPoint + (Vector3)(vector * num4);
			if (Monster331Utility.WillSetEnterFlag(vector3, vector2, roomCenter, x, y))
			{
				UnlockGalleryOnEncounter(133101);
				Entity entity = QuickCreateSystem.Inst.CreateUnit(133101, vector3);
				EndlessSpawnEffectSystem.InitializeDotsMonsterStats(entityMgr, entity);
				Monster331_Dots componentData = entityMgr.GetComponentData<Monster331_Dots>(entity);
				componentData.initDir = vector2;
				componentData.deathOffset = monster318DeathOffset;
				entityMgr.SetComponentData(entity, componentData);
				EndlessMonsterTag componentData2 = entityMgr.GetComponentData<EndlessMonsterTag>(entity);
				componentData2.waveWeight = 0;
				entityMgr.SetComponentData(entity, componentData2);
				waveMonsters.Add(entity);
				TryEnemyDialogue(entity);
			}
		}
	}

	private void RandomizeSummonPoints(int summonCount, Vector3 centerPoint)
	{
		randomSummonPoints.Clear();
		int i;
		for (i = 2; i * i < summonCount * 2; i++)
		{
		}
		int num = summonCount;
		while (num > 0)
		{
			Vector3 item = new Vector3(UnityEngine.Random.Range(0, i), UnityEngine.Random.Range(0, i));
			if (!randomSummonPoints.Contains(item))
			{
				randomSummonPoints.Add(item);
				num--;
			}
		}
		centerPoint = Tool2D.PointWithinRange(centerPoint, roomCenter, roomWidth - (float)i, roomHeight - (float)i);
		for (int j = 0; j < randomSummonPoints.Count; j++)
		{
			randomSummonPoints[j] -= new Vector3((i - 1) / 2, (i - 1) / 2, 0f);
			randomSummonPoints[j] *= 1.2f;
			randomSummonPoints[j] += centerPoint;
			randomSummonPoints[j] += Tool2D.GetDir() * 0.3f;
		}
	}
}
You are not using the latest version of the tool, please update.
Latest version is '11.3.0.10298' (yours is '9.0.0.7889')

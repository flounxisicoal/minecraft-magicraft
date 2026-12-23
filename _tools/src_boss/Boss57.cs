using System;
using System.Collections.Generic;
using Spine;
using Unity.Physics;
using UnityEngine;

public class Boss57 : UnitBase
{
	public enum MonsterState
	{
		BornIdle = 0,
		Idle = 1,
		RandomMove = 2,
		Move = 3,
		LargeBullet = 4,
		ExplodeBulletPrepare = 8,
		ExplodeBullet = 9,
		ExplodeBulletAfter = 10,
		SurgePrepare = 11,
		Surge = 12,
		SurgeAfter = 13,
		ChargePrepare = 14,
		Charge = 15,
		ChargeAgain = 16,
		ChargeAfter = 17,
		RotateLaser = 18,
		BoltPrepare = 19,
		Bolt = 20,
		BoltAfter = 21,
		Summon = 22,
		SwitchStage = 23,
		Dead = 24
	}

	public StateVariableMgr varMgr = new StateVariableMgr();

	public MonsterState _state;

	private bool stateQuit;

	private bool changedState;

	private float stateExistTime;

	[Header("行动")]
	public VariableFloat IdleTime;

	public VariableFloat randomMoveTime;

	public VariableFloat randomMoveRadius;

	public VariableFloat keepDistanceRange;

	public VariableFloat keepDistanceAngleRange;

	public VariableFloat keepDistanceTime;

	public VariableFloat attackCD;

	public float largeBulletExtraCooldown;

	private float attackCDTimer;

	private float keepDistanceMoveTimer;

	[Header("技能选择")]
	public float largeBulletChance;

	public float explodeBulletChance;

	public float surgeChance;

	public float boltChance;

	public float summonChance;

	public float chargeChance;

	public float rotateLaserChance;

	public bool isTestingSkill;

	public MonsterState testSkill;

	[Header("二阶段")]
	public ParticleSystem switchStageParticle;

	public float secondStageHealthThreshold;

	public bool secondStageOverride;

	[Tooltip("立即转入二阶段，完成后 Boss 停留待机，仅运行柱间闪电。")]
	public bool isTestingSwitchStage;

	public VariableInt normalSkillLimitRange;

	public VariableInt secondStageNormalSkillLimitRange;

	[Header("冲刺")]
	public float chargeBulletInterval;

	public LineRenderer chargeWarningLine;

	public Boss57_DamageZone chargeDamageZone;

	public GameObject chargeModel;

	public ParticleSystem chargePrepareParticle;

	public ParticleSystem chargeParticle;

	public ParticleSystem chargeAfterParticle;

	public float chargeNearTargetDistance;

	public float chargeShortDistance;

	public float chargeMinDistanceLimit;

	public float chargeMaxDistanceLimit;

	public float chargeSpeed;

	private Vector3 chargeDirection;

	private float chargeDistance;

	private float chargeSide;

	private bool chargeNearTarget;

	private int chargeCount;

	private static readonly CollisionFilter borderFilter = new CollisionFilter
	{
		BelongsTo = 1073741824u,
		CollidesWith = 65536u
	};

	private int lastNormalSkillIndex = -1;

	private int previousNormalSkillIndex = -1;

	private int lastSpecialSkillIndex = -1;

	private int normalSkillCount;

	private int normalSkillLimit;

	[Header("石柱")]
	public int pillarHorizontalDistributionCount;

	public int pillarVerticalDistributionCount;

	public List<Boss57_Pillar> pillars = new List<Boss57_Pillar>();

	[Header("柱子闪电连线")]
	public float pillarLaserInterval;

	public VariableInt pillarLaserCount;

	private float pillarLaserTimer;

	private readonly HashSet<Vector2Int> previousPillarLaserPairs = new HashSet<Vector2Int>();

	private readonly List<Vector2Int> currentPillarLaserPairs = new List<Vector2Int>();

	private readonly List<Vector2Int> selectedPillarLaserPairs = new List<Vector2Int>();

	private readonly HashSet<Boss57_Pillar> selectedPillarLasers = new HashSet<Boss57_Pillar>();

	private readonly List<int> idlePillarIndices = new List<int>();

	[Header("召唤")]
	public int summonLimit;

	public VariableInt summonCount;

	public float summonMinDeployDistance;

	public float summonBorderMargin;

	private List<Boss57_Child> summonedChildren = new List<Boss57_Child>();

	[Header("旋转激光")]
	public VariableFloat laserBallTargetOffsetRange;

	public float laserBallTargetBorderMargin;

	private Boss57_LaserBall laserBall;

	[Header("胸前蓄力")]
	public ParticleSystem projectileExistParticle;

	public ParticleSystem projectileShootParticle;

	public float projectileChargeScaleTime;

	private Vector3 projectileExistScale;

	private float projectileChargeStartTime;

	[Header("爆炸子弹")]
	public float explodeBulletShootCount;

	public float explodeBulletShootInterval;

	public float explodeBulletOffsetRange;

	public VariableFloat explodeBulletSpeed;

	public static Boss57 Inst;

	[Header("电涌")]
	public float surgeInterval;

	public float surgeMaxCount;

	public ParticleSystem surgePrepareParticle;

	public ParticleSystem surgeParticle;

	public ParticleSystem surgeShootParticle;

	private WarningArea surgeWarning;

	private float surgePrepareDuration;

	public VariableFloat surgeMoveDistance;

	public VariableFloat surgeMoveAngle;

	[Header("头部表现")]
	public Transform tsf_HeadEffect;

	[Header("雷击")]
	public Transform tsf_HeadPoint;

	public float boltZoneVerticalLayers;

	public float boltZoneAngleRange;

	public float boltPerDistance;

	public VariableFloat boltOffsetRange;

	public float boltLaunchInterval;

	public float boltPredictTime;

	public float boltCircleTriggerDistance;

	public float boltCircleRadius;

	private Vector3 boltLockedTargetPoint;

	private Vector3 boltZoneCenter;

	private Vector3 boltZoneDirection;

	private float boltZoneInnerRadius;

	private float boltLaunchTimer;

	private int boltLaunchLayer;

	private int boltGenerateLayerCount;

	private bool boltUseCircleZone;

	private bool boltGenerating;

	private bool boltGenerationComplete;

	private List<Boss57_Bolt> bolts = new List<Boss57_Bolt>();

	private Vector3 roomCenterPoint;

	private float roomWidth;

	private float roomHeight;

	private List<MonsterState> NormalSkillList = new List<MonsterState>
	{
		MonsterState.LargeBullet,
		MonsterState.ExplodeBulletPrepare,
		MonsterState.BoltPrepare,
		MonsterState.Summon,
		MonsterState.ChargePrepare
	};

	private List<MonsterState> SpecialSkillList = new List<MonsterState>
	{
		MonsterState.SurgePrepare,
		MonsterState.RotateLaser
	};

	public MonsterState state
	{
		get
		{
			return _state;
		}
		set
		{
			if (_state == MonsterState.SurgePrepare)
			{
				RecycleSurgeWarning();
				surgePrepareParticle.Stop();
			}
			else if (_state == MonsterState.Surge)
			{
				surgeParticle.Stop();
			}
			else if (_state == MonsterState.LargeBullet || _state == MonsterState.RotateLaser)
			{
				StopProjectileCharge();
			}
			stateExistTime = 0f;
			stateQuit = true;
			_state = value;
			varMgr.Clear();
		}
	}

	public bool inSecondStage { get; private set; }

	private bool canInSecondStage
	{
		get
		{
			UnitConfig unitCfg = GetComponentData<UnitProperty_Dots>(myPpt.myEntity).unitCfg;
			if (!inSecondStage)
			{
				if (!secondStageOverride)
				{
					return unitCfg.currentHP / unitCfg.maxHP < secondStageHealthThreshold;
				}
				return true;
			}
			return false;
		}
	}

	public override void SingleInitialCallback()
	{
		projectileExistScale = projectileExistParticle.transform.localScale;
		chargeWarningLine.positionCount = 10;
		AnimationClip[] animationClips = base.Anima.runtimeAnimatorController.animationClips;
		foreach (AnimationClip animationClip in animationClips)
		{
			if (animationClip.name == "Boss57_SurgePrepare")
			{
				surgePrepareDuration = animationClip.length;
				break;
			}
		}
	}

	public override void EveryInitialCallback()
	{
		Inst = this;
		SetFlip(1f);
		ResetProjectileParticles();
		inSecondStage = false;
		pillarLaserTimer = 0f;
		laserBall = null;
		previousPillarLaserPairs.Clear();
		currentPillarLaserPairs.Clear();
		selectedPillarLaserPairs.Clear();
		selectedPillarLasers.Clear();
		idlePillarIndices.Clear();
		attackCD.RandomResult();
		lastNormalSkillIndex = -1;
		previousNormalSkillIndex = -1;
		lastSpecialSkillIndex = -1;
		normalSkillCount = 0;
		normalSkillLimit = normalSkillLimitRange.RandomResult();
		summonedChildren.Clear();
		chargeDamageZone.master = this;
		chargeDamageZone.Close();
		chargeWarningLine.enabled = false;
		SetChargeStatus(charging: false);
		chargePrepareParticle.Stop();
		chargeParticle.Stop();
		chargeAfterParticle.Stop();
		switchStageParticle.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
		roomCenterPoint = LevelMgr.Inst.CurrentRoomCtrller.CenterPoint;
		roomWidth = LevelMgr.Inst.CurrentRoomCtrller.roomCfg.theme8Width;
		roomHeight = LevelMgr.Inst.CurrentRoomCtrller.roomCfg.theme8Height;
		state = MonsterState.BornIdle;
	}

	public override void Frame1InitialCallback()
	{
		Vector3 centerPoint = LevelMgr.Inst.CurrentRoomCtrller.CenterPoint;
		float num = LevelMgr.Inst.CurrentRoomCtrller.roomCfg.theme8Width;
		float num2 = LevelMgr.Inst.CurrentRoomCtrller.roomCfg.theme8Height;
		List<Vector3> list = new List<Vector3>();
		for (int i = 0; i < pillarVerticalDistributionCount; i++)
		{
			for (int j = 0; j < pillarHorizontalDistributionCount; j++)
			{
				Vector3 item = centerPoint + new Vector3(num * (((float)j + 0.5f) / (float)pillarHorizontalDistributionCount - 0.5f), num2 * (((float)i + 0.5f) / (float)pillarVerticalDistributionCount - 0.5f), 0f);
				list.Add(item);
			}
		}
		GameObject original = ABResources.LoadAsset<GameObject>("Prefabs/EF/EF_Boss57_Pillar");
		for (int k = 0; k < list.Count; k++)
		{
			if (k != pillarHorizontalDistributionCount * 2 + 2)
			{
				Boss57_Pillar component = UnityEngine.Object.Instantiate(original, list[k], Quaternion.identity, LevelMgr.Inst.CurrentRoomT).GetComponent<Boss57_Pillar>();
				component.gridPosition = new Vector2Int(k % pillarHorizontalDistributionCount, k / pillarHorizontalDistributionCount);
				pillars.Add(component);
			}
		}
	}

	private void RefreshPillars()
	{
		int num = pillarHorizontalDistributionCount * pillarVerticalDistributionCount;
		bool[] array = new bool[num];
		bool[] array2 = new bool[num];
		int num2 = pillarHorizontalDistributionCount + pillarVerticalDistributionCount - 4;
		for (int i = 0; i <= num2; i++)
		{
			for (int num3 = i; num3 >= 0; num3--)
			{
				int num4 = i - num3;
				if (num3 < pillarHorizontalDistributionCount - 1 && num4 < pillarVerticalDistributionCount - 1)
				{
					int num5 = 0;
					List<int> list = new List<int>();
					for (int j = num4; j < num4 + 2; j++)
					{
						for (int k = num3; k < num3 + 2; k++)
						{
							int num6 = j * pillarHorizontalDistributionCount + k;
							if (array2[num6])
							{
								if (array[num6])
								{
									num5++;
								}
							}
							else
							{
								list.Add(num6);
							}
						}
					}
					int num7 = UnityEngine.Random.Range(2, 4) - num5;
					if (num7 < 0)
					{
						num7 = 0;
					}
					if (num7 > list.Count)
					{
						num7 = list.Count;
					}
					for (int l = 0; l < list.Count; l++)
					{
						int num8 = list[l];
						array2[num8] = true;
						array[num8] = false;
					}
					for (int m = 0; m < num7; m++)
					{
						int index = UnityEngine.Random.Range(0, list.Count);
						array[list[index]] = true;
						list.RemoveAt(index);
					}
				}
			}
		}
		array[pillarHorizontalDistributionCount * 2 + 2] = false;
		bool flag = false;
		for (int n = 0; n < pillars.Count; n++)
		{
			Boss57_Pillar boss57_Pillar = pillars[n];
			int num9 = boss57_Pillar.gridPosition.y * pillarHorizontalDistributionCount + boss57_Pillar.gridPosition.x;
			bool num10 = boss57_Pillar.state == Boss57_Pillar.PillarState.Hide || boss57_Pillar.state == Boss57_Pillar.PillarState.Hiding;
			bool flag2 = !array[num9];
			if (num10 != flag2)
			{
				boss57_Pillar.state = (flag2 ? Boss57_Pillar.PillarState.Hide : Boss57_Pillar.PillarState.Show);
				flag = true;
			}
		}
		if (flag)
		{
			SEMgr.Inst.boss57PillarSwitchStage.PlaySE();
		}
	}

	protected override void SetFlip(float motionX)
	{
		if (Mathf.Abs(motionX) > 0.01f)
		{
			float num = Mathf.Sign(motionX);
			Transform obj = base.Anima.transform;
			Vector3 localScale = obj.localScale;
			localScale.x = Mathf.Abs(localScale.x) * num;
			obj.localScale = localScale;
			Vector3 localScale2 = tsf_HeadEffect.localScale;
			localScale2.y = Mathf.Abs(localScale2.y) * num;
			tsf_HeadEffect.localScale = localScale2;
			Transform parent = projectileExistParticle.transform.parent;
			Vector3 localScale3 = parent.localScale;
			localScale3.y = Mathf.Abs(localScale3.y) * num;
			parent.localScale = localScale3;
		}
	}

	public override void Update()
	{
		base.Update();
		if (state != MonsterState.Dead)
		{
			if (base.IsLocked)
			{
				return;
			}
			if (isTestingSwitchStage && !inSecondStage && !myPpt.AlreadyDead && state != MonsterState.SwitchStage)
			{
				state = MonsterState.SwitchStage;
			}
			UpdatePillarLasers();
		}
		if (stateQuit)
		{
			stateQuit = false;
			changedState = true;
		}
		else
		{
			changedState = false;
		}
		stateExistTime += Time.deltaTime;
		switch (state)
		{
		default:
			return;
		case MonsterState.BornIdle:
			if (changedState)
			{
				base.Anima.Play("Idle");
				base.SAnima.AnimationState.SetAnimation(0, "Idle", loop: true);
			}
			SetMove(Vector3.zero, isFlip: false);
			bornIdleTimer += Time.deltaTime;
			if (bornIdleTimer > 1.5f)
			{
				state = MonsterState.RandomMove;
			}
			break;
		case MonsterState.RandomMove:
			if (changedState)
			{
				base.Anima.Play("Move");
				base.SAnima.AnimationState.SetAnimation(0, "Idle", loop: true);
				randomMoveRadius.RandomResult();
				GetNavInfo(base.transform.position + Tool2D.GetDir() * randomMoveRadius.result);
			}
			checkTargetIntervalTimer += Time.deltaTime;
			if (checkTargetIntervalTimer > 1f)
			{
				GetNearestTarget(checkWall: true);
			}
			if (base.HaveTarget)
			{
				state = MonsterState.Move;
				base.SAnima.AnimationState.SetAnimation(0, "Idle", loop: true);
				break;
			}
			if (navInfo.allCornerArrived || stateExistTime > randomMoveTime.result)
			{
				stateExistTime = 0f;
				randomMoveTime.RandomResult();
				randomMoveRadius.RandomResult();
				GetNavInfo(base.transform.position + Tool2D.GetDir() * randomMoveRadius.result);
			}
			else
			{
				SetMove(ToPointDir(navInfo.ToGoPoint) * base.MoveSpeed);
				CheckNavInfo();
			}
			TryAttack();
			break;
		case MonsterState.Idle:
			if (changedState)
			{
				base.Anima.Play("Idle");
				base.SAnima.AnimationState.SetAnimation(0, "Idle", loop: true);
			}
			SetMove(Vector3.zero, isFlip: false);
			break;
		case MonsterState.Move:
			if (changedState)
			{
				base.Anima.Play("Move");
				base.SAnima.AnimationState.SetAnimation(0, "Idle", loop: true);
				GetNearestTargetPlayerFirst();
				if (base.HaveTarget)
				{
					keepDistanceTime.RandomResult();
					GetNavInfo(Tool2D.GetNavMeshPoint(base.TargetPoint, keepDistanceRange, -ToTargetDir(), keepDistanceAngleRange.RandomResult() * GeneralTool.HalfChanceNPOne()));
				}
			}
			if (!base.HaveTarget)
			{
				GetNearestTargetPlayerFirst();
			}
			if (!base.HaveTarget)
			{
				state = MonsterState.RandomMove;
				break;
			}
			KeepDistanceMove();
			TryAttack();
			break;
		case MonsterState.LargeBullet:
			if (changedState)
			{
				base.Anima.Play("LargeBullet");
				base.SAnima.AnimationState.SetAnimation(0, "Attack_Lightning ball2", loop: false);
			}
			UpdateProjectileCharge();
			SetMove(Vector3.zero, isFlip: false);
			if (!base.HaveTarget)
			{
				GetNearestTargetPlayerFirst();
			}
			if (base.HaveTarget)
			{
				SetFlip(ToTargetDir().x);
			}
			break;
		case MonsterState.ExplodeBulletPrepare:
			if (changedState)
			{
				base.Anima.Play("ExplodeBulletPrepare");
				base.SAnima.AnimationState.SetAnimation(0, "Attack_Lightning ball1_1", loop: false);
			}
			if (!base.HaveTarget)
			{
				GetNearestTargetPlayerFirst();
			}
			if (base.HaveTarget)
			{
				KeepDistanceMove();
			}
			else
			{
				SetMove(Vector3.zero, isFlip: false);
			}
			break;
		case MonsterState.ExplodeBullet:
		{
			ref float reference = ref varMgr.RegFloat(0);
			ref float reference2 = ref varMgr.RegFloat(1);
			if (changedState)
			{
				base.Anima.Play("ExplodeBullet");
				base.SAnima.AnimationState.SetAnimation(0, "Attack_Lightning ball1_2", loop: true);
			}
			SetMove(Vector3.zero, isFlip: false);
			if (!base.HaveTarget)
			{
				GetNearestTargetPlayerFirst();
			}
			reference += Time.deltaTime;
			if (reference > explodeBulletShootInterval)
			{
				reference -= explodeBulletShootInterval;
				Vector3 dir = Tool2D.GetDir();
				if (base.HaveTarget)
				{
					float num = (explodeBulletSpeed.value1 + explodeBulletSpeed.value2) / 2f;
					float num2 = Tool2D.IgnoreZDistance(base.transform.position, base.TargetPoint) / num;
					Vector3 v = base.TargetPoint + PlayerMgr.Inst.PlayerCtrller.CurrentMotion * num2;
					float num3 = Mathf.Atan2(explodeBulletOffsetRange / 2f, Mathf.Max(2f, Tool2D.IgnoreZDistance(v, base.transform.position))) * 57.29578f * 2f;
					dir = Tool2D.GetDir(Tool2D.IgnoreZV2ToV1Normal(v, base.transform.position), UnityEngine.Random.Range((0f - num3) / 2f, num3 / 2f));
				}
				if (dir == Vector3.zero)
				{
					dir = Tool2D.GetDir(UnityEngine.Random.Range(0f, 360f));
				}
				ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss57_ExplodeBullet", base.transform.position).GetComponent<Boss57_Bullet>().Initialize(dir, explodeBulletSpeed.RandomResult());
				reference2 += 1f;
				SEMgr.Inst.boss57ExplodeBulletShoot.PlaySE();
				if (reference2 >= explodeBulletShootCount)
				{
					state = MonsterState.ExplodeBulletAfter;
				}
			}
			break;
		}
		case MonsterState.ExplodeBulletAfter:
			if (changedState)
			{
				base.Anima.Play("ExplodeBulletAfter");
				base.SAnima.AnimationState.SetAnimation(0, "Attack_Lightning ball1_3", loop: false);
			}
			SetMove(Vector3.zero, isFlip: false);
			break;
		case MonsterState.SurgePrepare:
			if (changedState)
			{
				RefreshPillars();
				base.Anima.Play("SurgePrepare");
				base.SAnima.AnimationState.SetAnimation(0, "Attack_Lightning circle1_1", loop: false);
				surgePrepareParticle.Play();
				SEMgr.Inst.boss57SurgePrepare.PlaySE();
				surgeWarning = ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss57_SurgeWarning", base.transform.position).GetComponent<WarningArea>();
				surgeWarning.Initialize(50f, surgePrepareDuration, zoomDirect: false);
			}
			surgeWarning.transform.position = base.transform.position;
			surgeWarning.tsf_Fill.localScale = Vector3.one * Mathf.Lerp(0f, 100f, stateExistTime / surgePrepareDuration);
			SetMove(Vector3.zero);
			break;
		case MonsterState.Surge:
		{
			ref float reference4 = ref varMgr.RegFloat(0);
			ref int reference5 = ref varMgr.RegInt(0);
			if (changedState)
			{
				reference4 = surgeInterval;
				base.Anima.Play("Surge");
				base.SAnima.AnimationState.SetAnimation(0, "Attack_Lightning circle1_2", loop: false);
				surgeParticle.Play();
				Vector3 oldDir = (base.HaveTarget ? ToTargetDir() : Tool2D.GetDir());
				GetNavInfo(base.transform.position + Tool2D.GetDir(oldDir, surgeMoveAngle.RandomResult()) * surgeMoveDistance.RandomResult());
			}
			CheckNavInfo();
			if (navInfo.allCornerArrived)
			{
				Vector3 oldDir2 = (base.HaveTarget ? ToTargetDir() : Tool2D.GetDir());
				GetNavInfo(base.transform.position + Tool2D.GetDir(oldDir2, surgeMoveAngle.RandomResult()) * surgeMoveDistance.RandomResult());
			}
			else
			{
				SetMove(myPpt.MoveSpeed * ToPointDir(navInfo.ToGoPoint));
			}
			reference4 += Time.deltaTime;
			if (reference4 > surgeInterval)
			{
				reference4 -= surgeInterval;
				CreateSurge();
				reference5++;
				if ((float)reference5 >= surgeMaxCount)
				{
					state = MonsterState.SurgeAfter;
				}
			}
			break;
		}
		case MonsterState.SurgeAfter:
			if (changedState)
			{
				base.Anima.Play("SurgeAfter");
				base.SAnima.AnimationState.SetAnimation(0, "Idle", loop: true);
			}
			SetMove(Vector3.zero);
			break;
		case MonsterState.ChargePrepare:
			if (changedState)
			{
				base.Anima.Play("ChargePrepare");
				chargeCount = 0;
				SetChargeDirection(checkNearTarget: true);
				chargeDamageZone.Close();
				chargeWarningLine.enabled = true;
				SetChargeWarning(chargeDistance);
				chargePrepareParticle.Play();
				SEMgr.Inst.boss57ChargePrepare.PlaySE();
			}
			SetMove(Vector3.zero, isFlip: false);
			SetFlip(chargeDirection.x);
			break;
		case MonsterState.Charge:
		{
			ref float reference3 = ref varMgr.RegFloat(0);
			if (changedState)
			{
				base.Anima.Play("Charge");
				chargeDamageZone.Open();
				reference3 = 0f;
				chargeWarningLine.enabled = false;
				chargePrepareParticle.Stop();
				chargePrepareParticle.Clear();
				chargeParticle.Play();
				SetChargeStatus(charging: true);
				ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss57_ChargeEffect", base.transform.position, 3f);
				SEMgr.Inst.boss57ChargeStart.PlaySE();
				base.SAnima.AnimationState.SetAnimation(0, "Charge1", loop: false);
			}
			base.transform.position += chargeDirection * chargeSpeed * Time.deltaTime;
			SyncDotsPosition();
			SetMove(Vector3.zero, isFlip: false);
			SetChargeWarning(chargeDistance - stateExistTime * chargeSpeed);
			reference3 += chargeSpeed * Time.deltaTime;
			if (reference3 >= chargeBulletInterval)
			{
				reference3 -= chargeBulletInterval;
				ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss57_SplitBullet", base.transform.position).GetComponent<Boss57_Bullet>().Initialize(chargeDirection);
			}
			if (stateExistTime >= chargeDistance / chargeSpeed)
			{
				chargeDamageZone.Close();
				if (chargeNearTarget && chargeCount < 2)
				{
					chargeCount++;
					state = MonsterState.ChargeAgain;
				}
				else
				{
					state = MonsterState.ChargeAfter;
				}
			}
			break;
		}
		case MonsterState.ChargeAgain:
			if (changedState)
			{
				base.Anima.Play("ChargeAgain");
				SetChargeDirection(checkNearTarget: false);
				chargeDamageZone.Close();
				chargeWarningLine.enabled = true;
				SetChargeWarning(chargeDistance);
				SetChargeStatus(charging: false);
				chargeParticle.Stop();
				chargeAfterParticle.Play();
				chargePrepareParticle.Play();
				ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss57_ChargeEffect", base.transform.position, 3f);
				SEMgr.Inst.boss57ChargeEnd.PlaySE();
				base.SAnima.AnimationState.SetAnimation(0, "Charge2", loop: false);
			}
			SetMove(Vector3.zero, isFlip: false);
			SetFlip(chargeDirection.x);
			break;
		case MonsterState.ChargeAfter:
			if (changedState)
			{
				base.Anima.Play("ChargeAfter");
				chargeDamageZone.Close();
				chargeWarningLine.enabled = false;
				SetChargeStatus(charging: false);
				chargeParticle.Stop();
				chargeAfterParticle.Play();
				ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss57_ChargeEffect", base.transform.position, 3f);
				SEMgr.Inst.boss57ChargeEnd.PlaySE();
				base.SAnima.AnimationState.SetAnimation(0, "Charge_end", loop: false);
			}
			SetMove(Vector3.zero, isFlip: false);
			break;
		case MonsterState.RotateLaser:
			if (changedState)
			{
				base.Anima.Play("RotateLaser");
				base.SAnima.AnimationState.SetAnimation(0, "Attack_Lightning ball2", loop: false);
			}
			UpdateProjectileCharge();
			SetMove(Vector3.zero, isFlip: false);
			break;
		case MonsterState.BoltPrepare:
		{
			if (changedState)
			{
				base.Anima.Play("BoltPrepare");
				bolts.Clear();
				boltGenerating = false;
				boltGenerationComplete = false;
				boltLaunchTimer = 0f;
				boltLaunchLayer = 0;
				base.SAnima.AnimationState.SetAnimation(0, "Attack_Lightning bombing1_1", loop: false);
			}
			SetMove(Vector3.zero);
			if (!base.HaveTarget)
			{
				GetNearestTargetPlayerFirst();
			}
			if (base.HaveTarget)
			{
				SetFlip(ToTargetDir().x);
			}
			if (changedState)
			{
				boltLockedTargetPoint = (base.HaveTarget ? base.TargetPoint : base.transform.position);
				if (base.HaveTarget && targetEntity == PlayerMgr.Inst.PlayerEtt)
				{
					boltLockedTargetPoint += PlayerMgr.Inst.PlayerCtrller.CurrentMotion * boltPredictTime;
				}
				boltZoneCenter = base.transform.position;
				boltUseCircleZone = Tool2D.IgnoreZDistance(boltZoneCenter, boltLockedTargetPoint) < boltCircleTriggerDistance;
				if (boltUseCircleZone)
				{
					boltZoneDirection = Vector3.right;
					boltZoneInnerRadius = 0f;
					boltGenerateLayerCount = Mathf.FloorToInt(boltCircleRadius / boltPerDistance);
				}
				else
				{
					boltZoneDirection = Tool2D.IgnoreZPoint(boltLockedTargetPoint - base.transform.position).normalized;
					boltZoneInnerRadius = Tool2D.IgnoreZDistance(boltZoneCenter, boltLockedTargetPoint) - boltZoneVerticalLayers * boltPerDistance * 0.5f;
					boltZoneInnerRadius = Mathf.Max(0f, boltZoneInnerRadius);
					boltGenerateLayerCount = (int)boltZoneVerticalLayers;
				}
			}
			if (!boltGenerating)
			{
				break;
			}
			UpdateBoltGenerate();
			for (int j = 0; j < bolts.Count; j++)
			{
				if (bolts[j].flying)
				{
					state = MonsterState.Bolt;
					break;
				}
			}
			break;
		}
		case MonsterState.Bolt:
		{
			if (changedState)
			{
				base.Anima.Play("Bolt");
				base.SAnima.AnimationState.SetAnimation(0, "Attack_Lightning bombing1_2", loop: true);
			}
			SetMove(Vector3.zero);
			UpdateBoltGenerate();
			if (!boltGenerationComplete)
			{
				break;
			}
			bool flag = true;
			for (int i = 0; i < bolts.Count; i++)
			{
				if (!bolts[i].flying)
				{
					flag = false;
					break;
				}
			}
			if (flag)
			{
				state = MonsterState.BoltAfter;
			}
			break;
		}
		case MonsterState.BoltAfter:
			if (changedState)
			{
				base.Anima.Play("BoltAfter");
				base.SAnima.AnimationState.SetAnimation(0, "Attack_Lightning bombing1_3", loop: false);
			}
			SetMove(Vector3.zero);
			break;
		case MonsterState.Summon:
			if (changedState)
			{
				base.Anima.Play("Summon");
				base.SAnima.AnimationState.SetAnimation(0, "Summon", loop: false);
			}
			SetMove(Vector3.zero, isFlip: false);
			break;
		case MonsterState.SwitchStage:
			if (changedState)
			{
				SEMgr.Inst.boss57SwitchStageStart.PlaySE();
				pillarLaserTimer = 0f;
				chargeDamageZone.Close();
				chargeWarningLine.enabled = false;
				SetChargeStatus(charging: false);
				chargePrepareParticle.Stop();
				chargeParticle.Stop();
				chargeAfterParticle.Stop();
				base.Anima.Play("SwitchStage");
				base.SAnima.AnimationState.SetAnimation(0, "Switch Stage", loop: false);
			}
			SetMove(Vector3.zero, isFlip: false);
			break;
		case MonsterState.Dead:
			if (changedState)
			{
				base.Anima.speed = 1f;
				base.Anima.Play("Dead", 0, 0f);
				Spine.AnimationState animationState = base.SAnima.AnimationState;
				animationState.ClearTrack(0);
				base.SAnima.Skeleton.SetToSetupPose();
				animationState.SetAnimation(0, "Idle", loop: false).TimeScale = 0f;
				base.SAnima.Update(0f);
			}
			break;
		case (MonsterState)5:
		case (MonsterState)6:
		case (MonsterState)7:
			return;
		}
		MonsterState monsterState = state;
		if (monsterState == MonsterState.ExplodeBulletPrepare || monsterState == MonsterState.ExplodeBullet || monsterState == MonsterState.ExplodeBulletAfter)
		{
			SetFlip(PlayerMgr.Inst.PlayerPoint.x - base.transform.position.x);
		}
	}

	private void SetChargeWarning(float distance)
	{
		Vector3 position = base.transform.position;
		Vector3 b = position + chargeDirection * distance;
		for (int i = 0; i < chargeWarningLine.positionCount; i++)
		{
			Vector3 rootPoint = Vector3.Lerp(position, b, (float)i / (float)(chargeWarningLine.positionCount - 1));
			chargeWarningLine.SetPosition(i, Tool2D.GetLayerPoint(rootPoint, LayerCorrectType.GroundEffect));
		}
	}

	private void SetChargeStatus(bool charging)
	{
		chargeModel.SetActive(!charging);
		base.CC_Self.enabled = !charging;
		SetDotsCCEnable(!charging);
		UnitProperty_Dots componentData = GetComponentData<UnitProperty_Dots>();
		componentData.CanBeTarget = !charging;
		componentData.CanTouch = !charging;
		componentData.showAffect = !charging;
		if (charging)
		{
			componentData.InvincibleRegister();
		}
		else
		{
			componentData.InvincibleUnregister();
		}
		SetComponentData(componentData);
	}

	private void SetChargeDirection(bool checkNearTarget)
	{
		if (!base.HaveTarget)
		{
			GetNearestTargetPlayerFirst();
		}
		if (checkNearTarget)
		{
			chargeNearTarget = base.HaveTarget && ToTargetDistance() < chargeNearTargetDistance;
			chargeSide = GeneralTool.HalfChanceNPOne();
		}
		if (!base.HaveTarget)
		{
			chargeDirection = Tool2D.GetDir();
			chargeDistance = 999f;
			if (UnitDotsSyncSystem.Raycast(base.transform.position, chargeDirection, 999f, borderFilter, out var result))
			{
				chargeDistance = Tool2D.IgnoreZDistance(base.transform.position, result.point);
			}
			return;
		}
		if (!chargeNearTarget)
		{
			chargeDirection = ToTargetDir();
			chargeDistance = 999f;
			if (UnitDotsSyncSystem.Raycast(base.transform.position, chargeDirection, 999f, borderFilter, out var result2))
			{
				chargeDistance = Tool2D.IgnoreZDistance(base.transform.position, result2.point);
			}
			return;
		}
		float num = chargeShortDistance * 0.5f;
		float num2 = ToTargetDistance();
		float num3 = num2 * num2 - num * num;
		float num4 = ((num3 < chargeMinDistanceLimit * chargeMinDistanceLimit) ? (Mathf.Atan(chargeMinDistanceLimit / num) * 57.29578f) : ((!(num3 > chargeMaxDistanceLimit * chargeMaxDistanceLimit)) ? (Mathf.Acos(num / num2) * 57.29578f) : (Mathf.Asin(chargeMaxDistanceLimit / num2) * 57.29578f)));
		chargeDirection = Tool2D.GetDir(ToTargetDir(), num4 * chargeSide);
		chargeDistance = chargeShortDistance;
		if (UnitDotsSyncSystem.Raycast(base.transform.position, chargeDirection, chargeDistance, borderFilter, out var result3))
		{
			float num5 = Tool2D.IgnoreZDistance(base.transform.position, result3.point) - 1f;
			Vector3 dir = Tool2D.GetDir(ToTargetDir(), (0f - num4) * chargeSide);
			float num6 = chargeShortDistance;
			if (UnitDotsSyncSystem.Raycast(base.transform.position, dir, num6, borderFilter, out var result4))
			{
				num6 = Tool2D.IgnoreZDistance(base.transform.position, result4.point) - 1f;
			}
			if (num6 > num5)
			{
				chargeSide = 0f - chargeSide;
				chargeDirection = dir;
				chargeDistance = num6;
			}
			else
			{
				chargeDistance = num5;
			}
		}
	}

	private void UpdatePillarLasers()
	{
		if (!inSecondStage || myPpt.AlreadyDead || (laserBall != null && laserBall.gameObject.activeInHierarchy))
		{
			return;
		}
		pillarLaserTimer += Time.deltaTime;
		if (pillarLaserTimer < pillarLaserInterval)
		{
			return;
		}
		pillarLaserTimer = 0f;
		int num = pillarLaserCount.RandomResult();
		if (num <= 0)
		{
			return;
		}
		idlePillarIndices.Clear();
		for (int i = 0; i < pillars.Count; i++)
		{
			Boss57_Pillar boss57_Pillar = pillars[i];
			if (boss57_Pillar.IsOpen && boss57_Pillar.state == Boss57_Pillar.PillarState.Idle && !Boss57_Laser.IsPillarActive(boss57_Pillar))
			{
				idlePillarIndices.Add(i);
			}
		}
		for (int num2 = idlePillarIndices.Count - 1; num2 > 0; num2--)
		{
			int index = UnityEngine.Random.Range(0, num2 + 1);
			int value = idlePillarIndices[num2];
			idlePillarIndices[num2] = idlePillarIndices[index];
			idlePillarIndices[index] = value;
		}
		currentPillarLaserPairs.Clear();
		selectedPillarLaserPairs.Clear();
		selectedPillarLasers.Clear();
		FindPillarLaserPairs(0, idlePillarIndices.Count, num);
		if (selectedPillarLaserPairs.Count != 0)
		{
			previousPillarLaserPairs.Clear();
			for (int j = 0; j < selectedPillarLaserPairs.Count; j++)
			{
				Vector2Int item = selectedPillarLaserPairs[j];
				previousPillarLaserPairs.Add(item);
				ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss57_LaserSingle", pillars[item.x].transform.position).GetComponent<Boss57_Laser>().Initialize(pillars[item.x], pillars[item.y]);
			}
		}
	}

	private void FindPillarLaserPairs(int index, int remainingCount, int targetCount)
	{
		if (currentPillarLaserPairs.Count > selectedPillarLaserPairs.Count)
		{
			selectedPillarLaserPairs.Clear();
			selectedPillarLaserPairs.AddRange(currentPillarLaserPairs);
		}
		if (selectedPillarLaserPairs.Count >= targetCount || currentPillarLaserPairs.Count + remainingCount / 2 <= selectedPillarLaserPairs.Count)
		{
			return;
		}
		while (index < idlePillarIndices.Count && selectedPillarLasers.Contains(pillars[idlePillarIndices[index]]))
		{
			index++;
		}
		if (index >= idlePillarIndices.Count)
		{
			return;
		}
		int num = idlePillarIndices[index];
		Boss57_Pillar boss57_Pillar = pillars[num];
		selectedPillarLasers.Add(boss57_Pillar);
		for (int i = index + 1; i < idlePillarIndices.Count; i++)
		{
			int num2 = idlePillarIndices[i];
			Boss57_Pillar boss57_Pillar2 = pillars[num2];
			if (selectedPillarLasers.Contains(boss57_Pillar2))
			{
				continue;
			}
			Vector2Int vector2Int = boss57_Pillar2.gridPosition - boss57_Pillar.gridPosition;
			Vector2Int item = new Vector2Int(Mathf.Min(num, num2), Mathf.Max(num, num2));
			if (Mathf.Abs(vector2Int.x) <= 1 && Mathf.Abs(vector2Int.y) <= 1 && !previousPillarLaserPairs.Contains(item))
			{
				selectedPillarLasers.Add(boss57_Pillar2);
				currentPillarLaserPairs.Add(item);
				FindPillarLaserPairs(index + 1, remainingCount - 2, targetCount);
				currentPillarLaserPairs.RemoveAt(currentPillarLaserPairs.Count - 1);
				selectedPillarLasers.Remove(boss57_Pillar2);
				if (selectedPillarLaserPairs.Count >= targetCount)
				{
					break;
				}
			}
		}
		selectedPillarLasers.Remove(boss57_Pillar);
		if (selectedPillarLaserPairs.Count < targetCount)
		{
			FindPillarLaserPairs(index + 1, remainingCount - 1, targetCount);
		}
	}

	private void TryAttack()
	{
		UpdateSummonedChildren();
		attackCDTimer += Time.deltaTime;
		if (!(attackCDTimer > attackCD.result))
		{
			return;
		}
		attackCDTimer = 0f;
		attackCD.RandomResult();
		if (canInSecondStage)
		{
			state = MonsterState.SwitchStage;
		}
		else if (isTestingSkill && lastSpecialSkillIndex >= 0)
		{
			state = testSkill;
		}
		else if (lastSpecialSkillIndex < 0 || normalSkillCount >= normalSkillLimit)
		{
			int num = ((lastSpecialSkillIndex >= 0) ? lastSpecialSkillIndex : 0);
			while (inSecondStage && num == lastSpecialSkillIndex)
			{
				num = GeneralTool.GetWeightRandom(surgeChance, rotateLaserChance);
			}
			if (!inSecondStage)
			{
				num = 0;
			}
			state = SpecialSkillList[num];
			lastSpecialSkillIndex = num;
			normalSkillCount = 0;
			normalSkillLimit = (inSecondStage ? secondStageNormalSkillLimitRange.RandomResult() : normalSkillLimitRange.RandomResult());
			lastNormalSkillIndex = -1;
			previousNormalSkillIndex = -1;
		}
		else
		{
			int weightRandom = lastNormalSkillIndex;
			while (weightRandom == lastNormalSkillIndex || weightRandom == previousNormalSkillIndex || (NormalSkillList[weightRandom] == MonsterState.LargeBullet && normalSkillCount == 0 && lastSpecialSkillIndex >= 0 && SpecialSkillList[lastSpecialSkillIndex] == MonsterState.RotateLaser) || (NormalSkillList[weightRandom] == MonsterState.Summon && summonedChildren.Count >= summonLimit))
			{
				weightRandom = GeneralTool.GetWeightRandom(largeBulletChance, explodeBulletChance, boltChance, summonChance, inSecondStage ? chargeChance : 0f);
			}
			state = NormalSkillList[weightRandom];
			previousNormalSkillIndex = lastNormalSkillIndex;
			lastNormalSkillIndex = weightRandom;
			normalSkillCount++;
		}
	}

	private void UpdateBoltGenerate()
	{
		if (boltGenerating && !boltGenerationComplete)
		{
			boltLaunchTimer += Time.deltaTime;
			if (boltLaunchTimer > boltLaunchInterval)
			{
				boltLaunchTimer -= boltLaunchInterval;
				GenerateBoltLayer();
			}
		}
	}

	private void GenerateBoltLayer()
	{
		float num = boltZoneInnerRadius + ((float)boltLaunchLayer + 0.5f) * boltPerDistance;
		float num2 = (boltUseCircleZone ? 360f : boltZoneAngleRange);
		int num3 = Mathf.CeilToInt(num * num2 * (MathF.PI / 180f) / boltPerDistance);
		float num4 = UnityEngine.Random.Range(-0.5f, 0.5f) * boltPerDistance / num * 57.29578f;
		for (int i = 0; i < num3; i++)
		{
			float degree = (0f - num2) * 0.5f + num2 * ((float)i + 0.5f) / (float)num3 + num4;
			Vector3 targetPoint = boltZoneCenter + Tool2D.GetDir(boltZoneDirection, degree) * num;
			targetPoint += Tool2D.GetDir() * boltOffsetRange.RandomResult();
			Boss57_Bolt component = ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss57_Bolt", base.transform.position + Vector3.back * (tsf_HeadPoint.position.y - base.transform.position.y)).GetComponent<Boss57_Bolt>();
			component.Initialize(targetPoint, boltZoneDirection, UnityEngine.Random.Range(0f, boltLaunchInterval));
			bolts.Add(component);
		}
		boltLaunchLayer++;
		if (boltLaunchLayer >= boltGenerateLayerCount)
		{
			boltGenerationComplete = true;
		}
	}

	private void KeepDistanceMove(float speedRatio = 1f)
	{
		keepDistanceMoveTimer += Time.deltaTime;
		CheckNavInfo();
		bool flag = ToTargetDistance() > keepDistanceRange.value1 && ToTargetDistance() < keepDistanceRange.value2;
		if (navInfo.allCornerArrived || (!flag && keepDistanceMoveTimer > keepDistanceTime.result))
		{
			keepDistanceTime.RandomResult();
			keepDistanceMoveTimer = 0f;
			GetNavInfo(Tool2D.GetNavMeshPoint(base.TargetPoint, keepDistanceRange, -ToTargetDir(), keepDistanceAngleRange.RandomResult() * GeneralTool.HalfChanceNPOne()));
		}
		else
		{
			SetMove(ToPointDir(navInfo.ToGoPoint) * base.MoveSpeed * speedRatio);
		}
		SetFlip(ToTargetDir().x);
	}

	private void UpdateProjectileCharge()
	{
		if (projectileExistParticle.isPlaying)
		{
			projectileExistParticle.transform.localScale = Vector3.Lerp(Vector3.zero, projectileExistScale, (stateExistTime - projectileChargeStartTime) / projectileChargeScaleTime);
		}
	}

	private void StopProjectileCharge()
	{
		projectileExistParticle.Stop();
		projectileExistParticle.Clear();
	}

	private void ResetProjectileParticles()
	{
		StopProjectileCharge();
		projectileShootParticle.Stop();
		projectileShootParticle.Clear();
	}

	private void PlayProjectileShootEffect()
	{
		if (!myPpt.AlreadyDead)
		{
			ResetProjectileParticles();
			projectileShootParticle.Play();
		}
	}

	private void ShootLargeBullet()
	{
		SEMgr.Inst.boss57LargeBulletShoot.PlaySE();
		Vector3 direction = (base.HaveTarget ? ToTargetDir() : Tool2D.GetDir());
		ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss57_LargeBullet", base.transform.position).GetComponent<Boss57_Bullet>().Initialize(direction);
		attackCDTimer -= largeBulletExtraCooldown;
	}

	public void CreateSurge()
	{
		surgeShootParticle.Stop();
		surgeShootParticle.Play();
		SEMgr.Inst.boss57SurgeShoot.PlaySE();
		ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss57_Surge", base.transform.position).GetComponent<Boss57_Surge>();
	}

	private void UpdateSummonedChildren()
	{
		for (int num = summonedChildren.Count - 1; num >= 0; num--)
		{
			if (summonedChildren[num] == null || summonedChildren[num].myPpt.AlreadyDead)
			{
				summonedChildren.RemoveAt(num);
			}
		}
	}

	private void SummonChildren()
	{
		UpdateSummonedChildren();
		int num = Mathf.Min(summonCount.RandomResult(), summonLimit - summonedChildren.Count);
		float num2 = 360f / (float)num;
		float num3 = UnityEngine.Random.Range(0f, 360f);
		for (int i = 0; i < num; i++)
		{
			Vector3 dir = Tool2D.GetDir(num3 + UnityEngine.Random.Range(((float)i + 0.25f) * num2, ((float)i + 0.75f) * num2));
			float num4 = 999f;
			if (UnitDotsSyncSystem.Raycast(base.transform.position, dir, 999f, borderFilter, out var result))
			{
				num4 = Tool2D.IgnoreZDistance(base.transform.position, result.point);
			}
			float num5 = UnityEngine.Random.Range(summonMinDeployDistance, num4 - summonBorderMargin);
			Boss57_Child component = ObjPoolMgr.Inst.GetGO("Prefabs/Units/505721", base.transform.position + dir * 2f).GetComponent<Boss57_Child>();
			component.Initialize(Tool2D.GetNavMeshPointIngoreZ(base.transform.position + dir * num5));
			summonedChildren.Add(component);
		}
	}

	private void GenerateLaser()
	{
		SEMgr.Inst.boss57LaserBallSpawn.PlaySE();
		Vector3 playerPoint = PlayerMgr.Inst.PlayerPoint;
		Vector3 vector = Tool2D.IgnoreZV2ToV1Normal(base.transform.position, playerPoint);
		Vector3 dir = Tool2D.GetDir(vector, UnityEngine.Random.Range(-90f, 90f));
		Vector3 originPoint = playerPoint + dir * laserBallTargetOffsetRange.RandomResult();
		originPoint = Tool2D.PointWithinRange(originPoint, roomCenterPoint, roomWidth, roomHeight, laserBallTargetBorderMargin);
		originPoint = Tool2D.GetNavMeshPointIngoreZ(originPoint);
		float laserRotateDirection = GeneralTool.HalfChanceNPOne();
		Vector3 laserInitialDirection = vector;
		laserBall = ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss57_LaserBall", base.transform.position).GetComponent<Boss57_LaserBall>();
		laserBall.Initialize(originPoint, laserInitialDirection, laserRotateDirection);
	}

	public override void AnimaAction(string animaName)
	{
		if (state == MonsterState.Dead)
		{
			return;
		}
		switch (animaName)
		{
		case "SwitchStageSound":
			SEMgr.Inst.boss57PillarSwitchStage.PlaySE();
			break;
		case "SwitchStage":
		{
			switchStageParticle.Play();
			for (int i = 0; i < pillars.Count; i++)
			{
				pillars[i].state = ((pillars[i].state == Boss57_Pillar.PillarState.Hide || pillars[i].state == Boss57_Pillar.PillarState.Hiding) ? Boss57_Pillar.PillarState.HideTransfer : Boss57_Pillar.PillarState.Transfer);
			}
			break;
		}
		case "SwitchStageFinish":
			inSecondStage = true;
			state = (isTestingSwitchStage ? MonsterState.Idle : MonsterState.Move);
			break;
		case "SwitchStageParticleStop":
			switchStageParticle.Stop();
			break;
		case "ExplodeBulletPrepareFinish":
			state = MonsterState.ExplodeBullet;
			break;
		case "SurgePrepareFinish":
			state = MonsterState.Surge;
			break;
		case "ChargePrepareFinish":
			state = MonsterState.Charge;
			break;
		case "ChargeAgainFinish":
			state = MonsterState.Charge;
			break;
		case "ChargeAfterFinish":
			state = MonsterState.Move;
			break;
		case "ProjectileChargeStart":
			if (!myPpt.AlreadyDead && (state == MonsterState.LargeBullet || state == MonsterState.RotateLaser))
			{
				projectileChargeStartTime = stateExistTime;
				projectileExistParticle.transform.localScale = Vector3.zero;
				projectileExistParticle.Play();
			}
			break;
		case "RotateLaserFinish":
			state = MonsterState.Move;
			break;
		case "RotateLaserShoot":
			PlayProjectileShootEffect();
			GenerateLaser();
			break;
		case "BoltGenerateStart":
			boltGenerating = true;
			GenerateBoltLayer();
			break;
		case "AttackFinish":
			state = MonsterState.Move;
			break;
		case "LargeBulletShoot":
			PlayProjectileShootEffect();
			ShootLargeBullet();
			break;
		case "SummonSound":
			if (state == MonsterState.Summon)
			{
				SEMgr.Inst.boss54Summon.PlaySE();
			}
			break;
		case "Summon":
			SummonChildren();
			break;
		case "SummonFinish":
			state = MonsterState.Move;
			break;
		}
	}

	private void RecycleSurgeWarning()
	{
		if (!(surgeWarning == null))
		{
			ObjPoolMgr.Inst.RecycleGO(surgeWarning.gameObject);
			surgeWarning = null;
		}
	}

	private void OnDisable()
	{
		StopAttackEffects();
	}

	private void StopAttackEffects()
	{
		ResetProjectileParticles();
		RecycleSurgeWarning();
		surgePrepareParticle.Stop();
		surgeParticle.Stop();
		switchStageParticle.Stop();
		chargeDamageZone.Close();
		chargeWarningLine.enabled = false;
		chargePrepareParticle.Stop();
		chargeParticle.Stop();
	}

	protected override void BossDeadStay()
	{
		state = MonsterState.Dead;
		base.CurrentMotion = Vector3.zero;
		StopAttackEffects();
		if (!chargeModel.activeSelf)
		{
			SetChargeStatus(charging: false);
		}
		BossDeadStayKeepPresents();
	}

	public override void AfterDead(ref TakeDamageInfo_Dots info)
	{
		if (!base.deadStayed)
		{
			StopAttackEffects();
			if (!chargeModel.activeSelf)
			{
				SetChargeStatus(charging: false);
			}
		}
		for (int i = 0; i < pillars.Count; i++)
		{
			pillars[i].DestroyPillar();
		}
		pillars.Clear();
		ElectricFieldEffectManager.RemoveSource(myPpt.myEntity);
		base.AfterDead(ref info);
	}
}
You are not using the latest version of the tool, please update.
Latest version is '11.3.0.10298' (yours is '9.0.0.7889')

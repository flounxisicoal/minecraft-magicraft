using System;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using Unity.Entities;
using Unity.Physics.Stateful;
using Unity.Transforms;
using UnityEngine;

public class Boss52 : UnitBase, IDotsCollisionReceiver, IDotsPhysicsReciever
{
	public enum Boss52MoveState
	{
		Idle,
		Close,
		Escape,
		Dash,
		StopMotion
	}

	public enum Boss52State
	{
		BornIdle,
		Phase1,
		PhaseSwitch,
		Phase2,
		Dead
	}

	public enum BossDashType
	{
		None,
		ToOpponentPoint,
		ToPlayerCorner,
		ToCenterPoint
	}

	public static Boss52 Inst;

	private static readonly int ForceStartHover = Animator.StringToHash("ForceStartHover");

	private static readonly int StartMoveClose = Animator.StringToHash("StartMoveClose");

	private static readonly int StartMoveAway = Animator.StringToHash("StartMoveAway");

	private static readonly int StartDash = Animator.StringToHash("StartDash");

	private static readonly int PointTarget = Animator.StringToHash("PointTarget");

	private static readonly int Praise = Animator.StringToHash("Praise");

	private static readonly int PraiseEnd = Animator.StringToHash("PraiseEnd");

	private static readonly int DeadAnimation = Animator.StringToHash("Base Layer.Dead");

	public float TestLevel;

	private float currentAngle;

	private float AngleMove;

	public Boss52SkillType TestSkillType;

	private Boss52SkillType currentCastingSkill;

	public bool DisableBossAction;

	public bool ForceChangeCurrentDifficult;

	private float currentDifficultLevel;

	private float currentSkillCastingTimer;

	private float skillDelayCastTimer;

	private Boss52State bossState;

	private float idleRemainDuration;

	public ParticleSystem ChargeEffectParticle;

	public ParticleSystem ChargeEffectParticleHead;

	public ParticleSystem AfterChargeEffectParticle;

	public ParticleSystem AfterChargeBodyEffectParticle;

	public ParticleSystem AfterChargeEyeEffectParticle;

	public ParticleSystem ChargeHandEffectParticle;

	public ParticleSystem PointTargetChargeEffectParticle;

	private List<Boss52SkillType> dashToOpponentCornerSkillPool = new List<Boss52SkillType>
	{
		Boss52SkillType.DashSunH,
		Boss52SkillType.DashWideH,
		Boss52SkillType.DashBurstV,
		Boss52SkillType.DashKeepCastV
	};

	private int dashToOpponentCornerSkillPoolCastCount;

	private List<Boss52SkillType> dashToPlayerCornerSkill1Pool = new List<Boss52SkillType>
	{
		Boss52SkillType.CornerDashSectorV,
		Boss52SkillType.CornerDashWallHLerpV
	};

	private int dashToPlayerCornerSkill1PoolCastCount;

	private List<Boss52SkillType> dashToPlayerCornerSkill2Pool = new List<Boss52SkillType>
	{
		Boss52SkillType.MatrixV,
		Boss52SkillType.ThreeCrossBarScanV
	};

	private int dashToPlayerCornerSkill2PoolCastCount;

	private List<Boss52SkillType> dashToCenterSkillPool = new List<Boss52SkillType>
	{
		Boss52SkillType.RingVAndSunH,
		Boss52SkillType.CrossVAndSectorH,
		Boss52SkillType.SpeedLerpV,
		Boss52SkillType.RotateCrossRingsV,
		Boss52SkillType.RotateRingsVAndLockH,
		Boss52SkillType.RingStarVAndWebH
	};

	private int dashToCenterSkillPoolCastCount;

	private List<Boss52SkillType> generalSkillPool = new List<Boss52SkillType>
	{
		Boss52SkillType.RingRotateV,
		Boss52SkillType.InnerRingV
	};

	private int generalSkillPoolCastCount;

	[Header("Boss斥力")]
	public float PushRange;

	public float PushForce;

	public float PushInterval;

	private float pushTimer;

	[Header("场地边缘冲刺参数")]
	public float StartDashDelayInterval;

	private float startDashDelayTimer;

	private float idleDelayMoveTimer;

	public float AfterDashToOpponentCornerIdleInterval;

	public float AfterDashToCornerIdleInterval;

	public float AfterDashToCenterIdleInterval;

	private MapCornerType currentTargetCornerType;

	public float VerticleBorderWidth;

	public float HorizontalBorderWidth;

	private float enterBorderTimer;

	public Vector2 EnterBorderDashTriggerDuration;

	public Vector2 ToOpponentCornerDashCount;

	public Vector2 ToOpponentFinalPointDistanceRange;

	public float ToOpponentFinalPointScatterRange;

	private BossDashType bossDashType;

	public Vector2 ToOpponentMidPointLengthRange;

	public float VerticalDashDistanceRatio;

	private bool forceCastGeneralSkill;

	private bool useToOpponentCornerAsGeneralSkill;

	private bool isDisableUpdateBossAndPlayer;

	[Header("场地角落冲刺参数")]
	public float VerticleBorderWidth_Player;

	public float HorizontalBorderWidth_Player;

	private float enterBorderTimer_Player;

	public Vector2 EnterBorderDashTriggerDuration_Player;

	[Header("场地中心冲刺参数")]
	private float enterCenerTimer_Player;

	public Vector2 EnterCenterDashTriggerDuration_Player;

	[Header("移动参数")]
	public float NormalWalkSpeed;

	public float DashSpeed;

	public Boss52SkeletonGhost DashGhost;

	private Boss52MoveState moveState;

	private List<Vector3> dashTargetPoints = new List<Vector3>();

	public float ChasePlayerDistance;

	public float EscapePlayerDistance;

	public float EnterEscapeDistanceRatio;

	public float EscapeSpeedRatio;

	[Header("面向状态")]
	public Transform ModelTransform;

	private bool isFaceRight = true;

	private bool lockCurrentFaceDirection;

	private float modelScaleX = 1f;

	public float FaceDirectionChangeDuration;

	[Header("普通技能 环形垂直无人机+封缝隙横向无人机")]
	[InspectorName("受强化等级影响")]
	public bool RVSH_UseEnhancementLevel;

	public Vector2 RVSH_RingVerticalDroneCount;

	public Vector2 RVSH_ShootInterval;

	public Vector2 RVSH_HorizontalDroneWidth;

	private float RVSH_ShootTimer;

	[Space]
	public int RVSH_HorizontalDronShotDelayWave;

	public float RVSH_SkillDuration;

	private int RVSH_ShootCounter;

	[Header("小技能 冲刺 井字垂直无人机封锁")]
	[InspectorName("受强化等级影响")]
	public bool WV_UseEnhancementLevel;

	public Vector2 WV_BlockWidth;

	public Vector2 WV_DroneSpeed;

	public Vector2 WV_DroneGroundAreaExistDuration;

	[Space]
	public float WV_SpawnInterval;

	public float WV_DroneInitialHightShiftDuration;

	public float WV_DelayCastTime;

	public float WV_SkillDuration;

	[InspectorName("受强化等级影响")]
	[Header("普通技能 垂直曲线开花+横向扇形激光")]
	public bool CVRH_UseEnhancementLevel;

	public Vector2 CVRH_VerticalDroneCount;

	public Vector2 CVRH_RotateAngleSpeed;

	public Vector2 CVRH_ShootInterval;

	public Vector2 CVRH_DroneGroundAreaExistDuration;

	public Vector2 CVRH_HorizontalSectorAngle;

	public Vector2 CVRH_OnesideHorizontalDroneCount;

	public Vector2 CVRH_HorizontalDroneShootDelayTime;

	public Vector2 CVRH_HorizontalDroneBaseDelayShootDuration;

	public Vector2 CVRH_HorizontalDroneWidth;

	private float CVRH_ShootTimer;

	[Space]
	public float CVRH_SkillDuration;

	public float CVRH_StopRotateTime;

	public float CVRH_DroneInitialHightShiftDuration;

	private float CVRH_HorizontalDroneShootTimer;

	private bool CVRH_ShootVerticalDrone;

	[InspectorName("受强化等级影响")]
	[Header("普通技能 垂直螺旋缩圈")]
	public bool RRV_UseEnhancementLevel;

	public Vector2 RRV_VerticalDroneCount;

	public Vector2 RRV_ShootInterval;

	public Vector2 RRV_RotateReduceRadiusSpeed;

	public Vector2 RRV_RotateSpeed;

	public Vector2 RRV_RotateRadius;

	public Vector2 RRV_GroundAreaExistDuration;

	public Vector2 RRV_FinalRoundSpeedRatio;

	public Vector2 RRV_FinalRoundCountRatio;

	public Vector2 RRV_AfterFinalRoundDelayEndDuration;

	private float RRV_CastingTimer;

	[Space]
	public int RRV_ShootRound;

	private int RRV_CurrentShootCounter;

	private bool RRV_IsClockWiseRotate;

	[InspectorName("受强化等级影响")]
	[Header("小技能 冲刺后 十字扫描垂直交叉无人机")]
	public bool TCBSV_UseEnhancementLevel;

	public Vector2 TCBSV_BlockWidth;

	public Vector2 TCBSV_SlideAngle;

	public Vector2 TCBSV_DroneSpeed;

	public Vector2 TCBSV_DroneGroundAreaExistDuration;

	[Space]
	public float TCBSV_DroneInitialHightShiftDuration;

	public float TCBSV_DelayCastTime;

	public float TCBSV_SkillDuration;

	[InspectorName("受强化等级影响")]
	[Header("普通技能 波次垂直变速无人机")]
	public bool SLV_UseEnhancementLevel;

	public Vector2 SLV_WaveDroneCount;

	public Vector2 SLV_RingDroneCount;

	public Vector2 SLV_DroneInitialSpeed;

	public Vector2 SLV_DroneFinalSpeed;

	public Vector2 SLV_ShootInterval;

	public Vector2 SLV_WaveInterval;

	public Vector2 SLV_SkillWave;

	public Vector2 SLV_BaseStartLerpTime;

	private float SLV_ShootTimer;

	private int SLV_ShootCount;

	private int SLV_WaveCount;

	private float SLV_BaseAngle;

	private bool SLV_IsClockWiseRotate;

	[Space]
	public float SLV_RotateAngleSpeed;

	public float SLV_LerpTime;

	public float SLV_BaseSpeedDownPerCount;

	public float SLV_BaseStartLerpDelayPerCount;

	[InspectorName("受强化等级影响")]
	[Header("小技能 冲刺后 公转垂直追踪无人机 无聊的技能 已弃用")]
	public bool RCV_UseEnhancementLevel;

	public Vector2 RCV_RingDroneCount;

	public Vector2 RCV_RingDroneRotateRadius;

	public Vector2 RCV_RingDroneRotateSpeed;

	public Vector2 RCV_RingDroneTrailDuration;

	public Vector2 RCV_CoreSpawnCount;

	public Vector2 RCV_CoreScatter;

	public Vector2 RCV_CoreSpeed;

	public Vector2 RCV_CoreChasePower;

	public Vector2 RCV_CoreDecaySpeed;

	public Vector2 RCV_CoreDuration;

	[Space]
	public float RCV_RingDroneRadiusChangeSpeed;

	public float RCV_SkillDuration;

	private bool RCV_IsCastFinish;

	public float RCV_CoreDelayMoveDuration;

	private bool RCV_IsClockWiseRotate;

	[Header("普通技能 公转垂直交错无人机")]
	[InspectorName("受强化等级影响")]
	public bool RCRV_UseEnhancementLevel;

	public Vector2 RCRV_DroneAttackRadius;

	public Vector2 RCRV_DroneWidth;

	public Vector2 RCRV_DroneRotateAngleSpeed;

	public Vector2 RCRV_DroneInitialScatter;

	public Vector2 RCRV_DroneDelayStartTimer;

	public Vector2 RCRV_DroneInitialLerpTime;

	public Vector2 RCRV_DroneLifeDuration;

	public Vector2 RCRV_DroneTrailLength;

	[Space]
	public float RCRV_DroneTrailMaxWidthRatio;

	private bool RCRV_IsCastFinish;

	public float RCRV_SkillDuration;

	[Header("普通技能 分边公转垂直无人机+ 定点横向无人机")]
	[InspectorName("受强化等级影响")]
	public bool RRVLH_UseEnhancementLevel;

	public Vector2 RRVLH_DroneAttackRadius;

	public Vector2 RRVLH_DroneWidth;

	public Vector2 RRVLH_DroneRotateAngleSpeed;

	public Vector2 RRVLH_DroneTrailDuration;

	public Vector2 RRVLH_DroneInitialScatter;

	public Vector2 RRVLH_DroneDelayStartTimer;

	public Vector2 RRVLH_DroneInitialLerpTime;

	public Vector2 RRVLH_DroneLifeDuration;

	public Vector2 RRVLH_HorizontalDroneSpawnInterval;

	public Vector2 RRLVH_HorizontalDroneRotateAnglePerShoot;

	public Vector2 RRLVH_HorizontalDroneShootCount;

	public Vector2 RRLVH_TimerToHorizontalDroneRadiusRatio;

	private bool RRVLH_IsCastFinish;

	[Space]
	public float RRVLH_SkillDuration;

	private bool RRVLH_IsClockWiseRotate;

	private float RRVLH_HorizontalDroneSpawnTimer = -0.5f;

	private float RRLVH_HorizontalDroneCurrentAngle;

	[Header("小技能 冲刺时 拼凑粗激光")]
	[InspectorName("受强化等级影响")]
	public bool DWH_UseEnhancementLevel;

	public Vector2 DWH_LaserWidth;

	public Vector2 DWH_SideDroneCount;

	public Vector2 DWH_BaseDelayShootDuration;

	public Vector2 DWH_SideDroneBonusDelayShootDuration;

	public Vector2 DWH_InitFlySpeed;

	[Space]
	public float DWH_SideDroneAngle;

	public int DWH_FinalRoundBonusLaser;

	[Header("小技能 冲刺时 连续发射垂直激光")]
	[InspectorName("受强化等级影响")]
	public bool DKCV_UseEnhancementLevel;

	public Vector2 DKCV_CastInterval;

	public Vector2 DKCV_DroneRadius;

	public Vector2 DKCV_DroneMoveSpeed;

	public Vector2 DKCV_RingDroneCount;

	public Vector2 DKCV_CenterCastInterval;

	private float DKCV_CastTimer;

	private float DKCV_BaseAngle;

	[Space]
	public float DKCV_RotateAngleSpeed;

	public float DKCV_DroneDelayMoveDuration;

	public float DKCV_DroneMotionLerpDuration;

	public float DKCV_LaserDamageRadius;

	public float DKCV_DroneHeightShiftDuration;

	private bool DKCV_IsCenterCast;

	[Header("小技能 冲刺时 太阳状散射激光")]
	[InspectorName("受强化等级影响")]
	public bool DSH_UseEnhancementLevel;

	public Vector2 DSH_DroneCount;

	public Vector2 DSH_DroneWidth;

	public Vector2 DSH_DroneDelayShootTime;

	public Vector2 DSH_DroneBonusDelayShootTimePerWave;

	private int DSH_WaveCount;

	[InspectorName("受强化等级影响")]
	[Header("小技能 冲刺时 太阳状散射垂直激光")]
	public bool DBV_UseEnhancementLevel;

	public Vector2 DBV_DroneCount;

	public Vector2 DBV_RingCount;

	public Vector2 DBV_BaseSpeed;

	public Vector2 DBV_InitialBonusSpeedPerRing;

	[Space]
	public float DBV_RingSpace;

	public float DBV_BonusSpeedDecayDuration;

	public float DBV_HeightShiftDuration;

	public float DBV_DroneDelayMoveDuration;

	public float DBV_DroneMotionLerpDuration;

	private bool onTargetDashPoint;

	private bool finishedFinalDashPoint;

	[Header("小技能 冲刺后 扇形垂直激光和收束横向激光")]
	[InspectorName("受强化等级影响")]
	public bool CDSV_UseEnhancementLevel;

	public Vector2 CDSV_ShootInterval;

	public Vector2 CDSV_TrailDuration;

	public Vector2 CDSV_DroneSpeed;

	public Vector2 CDSV_AngleMoveSpeed;

	public Vector2 CDSV_HorizontalDroneSpawnInterval;

	public Vector2 CDSV_HorizontalDroneAngleSpeed;

	public Vector2 CDSV_HorizontalCastDuration;

	[Space]
	public float CDSV_SkillDuration;

	public float CDSV_MaxShiftAngle;

	private float CDSV_CurrentAngle;

	private float CDSV_ShootTimer;

	private bool CDSV_IncreaseShootAngle;

	public float CDSV_DelayCastTime;

	private float CDSV_DelayCastTimer;

	private float CDSV_HorizontalDroneSpawnTimer;

	private float CDSV_HorizontalDroneCurrentAngle;

	public float CDSV_HorizontalDroneInitialAngle;

	private float CDSV_HorizontalCastTimer;

	[InspectorName("受强化等级影响")]
	[Header("小技能 冲刺后 压缩横向激光+变速垂直激光")]
	public bool CDWHLV_UseEnhancementLevel;

	public Vector2 RCV_HorizontalShootInterval;

	public Vector2 RCV_HorizontalInitialDistance;

	public Vector2 RCV_HorizontalDelayShootDuration;

	public Vector2 RCV_HorizontalTargetToCenterDistance;

	public Vector2 CDWHLV_VDSpawnInterval;

	public Vector2 CDWHLV_VDFinalSpeed;

	public Vector2 CDWHLV_SkillDuration;

	public Vector2 CDWHLV_MaxScatter;

	public Vector2 CDWHLV_RingDroneCount;

	private float RCV_HorizontalShootTimer;

	private float RCV_HorizontalToCenterDistance;

	[Space]
	public float RCV_HorizontalLerpDuration;

	private float CDWHLV_VDSpawnTimer;

	private float CDWHLV_CurrentAngle;

	public float CDWHLV_Radius;

	public float CDWHLV_AngleMoveSpeed;

	[Header("普通技能 回旋垂直激光 + 网状横向激光")]
	[InspectorName("受强化等级影响")]
	public bool SVWH_UseEnhancementLevel;

	public Vector2 SVWH_VDroneShootCount;

	public Vector2 SVWH_VAngleSpeed;

	public Vector2 SVWH_VMoveSpeed;

	public Vector2 SVWH_VTrailDuration;

	public Vector2 SVWH_HShootInterval;

	public Vector2 SVWH_HDroneWidth;

	public Vector2 SVWH_HDroneShootDelayDuration;

	private float SVWH_VShootTimer;

	private List<Boss52VerticalDrone> SVWH_VDronesList = new List<Boss52VerticalDrone>();

	private float SVWH_HShootTimer;

	[Space]
	public int SVWH_HDroneNextLockIndex;

	private bool SVWH_IsClockWiseRotate;

	private bool SVWH_ReadyToShootNewWave;

	[Header("小技能 内圈垂直激光")]
	[InspectorName("受强化等级影响")]
	public bool IRV_UseEnhancementLevel;

	public Vector2 IRV_RingDroneCount;

	public Vector2 IRV_AngleMoveSpeed;

	public Vector2 IRV_RingRadius;

	public Vector2 IRV_MoveSpeed;

	public Vector2 IRV_TrailDuration;

	public Vector2 IRV_DroneDuration;

	public Vector2 IRV_DroneShootInterval;

	public Vector2 IRV_OneWaveDuration;

	public Vector2 IRV_WaveInterval;

	public Vector2 IRV_WaveCount;

	[Space]
	public float IRV_DroneDelayMoveDuration;

	public float IRV_DroneLerpDuration;

	private float IRV_CurrentBaseAngle;

	private float IRV_ShootTimer;

	private Vector3 IRV_CenterPoint;

	private bool IRV_IsLockPoint;

	private bool IRV_IsClockWise;

	private float IRV_WaveTimer;

	private float IRV_WaveShootRemainTimer;

	private int IRV_WaveCounter;

	public float IRV_CenterPointMinWidth;

	public Entity thisEntity { get; set; }

	protected override void BossDeadStay()
	{
		BossEnterState(Boss52State.Dead);
		BossDeadStayKeepPresents();
	}

	public override void EveryInitialCallback()
	{
		Inst = this;
		DashGhost.ghostingEnabled = false;
		BossEnterState(Boss52State.BornIdle);
		UnitProperty_Dots componentData = GetComponentData<UnitProperty_Dots>();
		componentData.CanTouch = false;
		SetComponentData(componentData);
		Boss52VerticalDrone.IsBoss52Dead = false;
		Boss52HorizontalDrone.IsBoss52Dead = false;
		if (ForceChangeCurrentDifficult)
		{
			currentDifficultLevel = TestLevel;
		}
		if (TestSkillType != 0)
		{
			CastTargetSkill(TestSkillType);
			MoveEnterState(Boss52MoveState.StopMotion);
		}
		currentDifficultLevel = Mathf.Clamp((float)(BattleMgr.Inst.EndlessCurrentLevel - 6) / 6f / 2f, 0f, 1f);
		if (ForceChangeCurrentDifficult)
		{
			currentDifficultLevel = TestLevel;
		}
	}

	private void Start()
	{
		currentAngle = 0f;
	}

	public override void Update()
	{
		base.Update();
		DashGhost.ghostingEnabled = false;
		UpdateBossState();
	}

	private void OnDisable()
	{
		DashGhost.ghostingEnabled = false;
	}

	private void UpdateBossState()
	{
		switch (bossState)
		{
		case Boss52State.BornIdle:
			idleRemainDuration -= Time.deltaTime;
			if (idleRemainDuration <= 0f)
			{
				BossEnterState(Boss52State.Phase1);
			}
			break;
		case Boss52State.Phase1:
		case Boss52State.Phase2:
			UpdateCurrentSkillState();
			UpdateMoveState();
			UpdateFaceDirection();
			UpdatePushEffect();
			break;
		case Boss52State.PhaseSwitch:
		case Boss52State.Dead:
			break;
		}
	}

	private void BossEnterState(Boss52State state)
	{
		bossState = state;
		switch (state)
		{
		case Boss52State.BornIdle:
			idleRemainDuration = 1.5f;
			base.Anima.SetTrigger(ForceStartHover);
			base.SAnima.AnimationState.SetAnimation(0, "Idle", loop: true);
			startDashDelayTimer = 0f;
			dashTargetPoints.Clear();
			dashToOpponentCornerSkillPool = GeneralTool.ListShuffle(dashToOpponentCornerSkillPool);
			dashToPlayerCornerSkill1Pool = GeneralTool.ListShuffle(dashToPlayerCornerSkill1Pool);
			dashToPlayerCornerSkill2Pool = GeneralTool.ListShuffle(dashToPlayerCornerSkill2Pool);
			dashToCenterSkillPool = GeneralTool.ListShuffle(dashToCenterSkillPool);
			generalSkillPool = GeneralTool.ListShuffle(generalSkillPool);
			dashToOpponentCornerSkillPoolCastCount = 0;
			dashToPlayerCornerSkill1PoolCastCount = 0;
			dashToPlayerCornerSkill2PoolCastCount = 0;
			currentTargetCornerType = MapCornerType.MiddleCenter;
			CDSV_CurrentAngle = 0f;
			CDSV_ShootTimer = 0f;
			CDSV_HorizontalDroneSpawnTimer = 0f;
			CDSV_HorizontalDroneCurrentAngle = 0f;
			CDSV_HorizontalCastTimer = 0f;
			moveState = Boss52MoveState.Idle;
			currentCastingSkill = Boss52SkillType.None;
			currentSkillCastingTimer = 0f;
			currentDifficultLevel = 0f;
			RVSH_ShootTimer = 0f;
			RVSH_ShootCounter = 0;
			CVRH_HorizontalDroneShootTimer = 0f;
			CVRH_ShootTimer = GetCurrentDifficultPatternValue(CVRH_ShootInterval, CVRH_UseEnhancementLevel) - 0.5f;
			CVRH_ShootVerticalDrone = false;
			RRV_CastingTimer = 0f;
			RRV_CurrentShootCounter = 0;
			SLV_ShootTimer = 0f;
			SLV_WaveCount = 0;
			SLV_BaseAngle = 0f;
			SLV_ShootCount = 0;
			RCV_IsCastFinish = false;
			RCRV_IsCastFinish = false;
			RRVLH_HorizontalDroneSpawnTimer = -0.5f;
			isFaceRight = true;
			lockCurrentFaceDirection = false;
			modelScaleX = ModelTransform.localScale.x;
			DKCV_CastTimer = 0f;
			DSH_WaveCount = 0;
			isDisableUpdateBossAndPlayer = false;
			CDWHLV_CurrentAngle = 0f;
			break;
		case Boss52State.Dead:
		{
			base.CurrentMotion = Vector3.zero;
			StopAllCoroutines();
			Boss52VerticalDrone.IsBoss52Dead = true;
			Boss52HorizontalDrone.IsBoss52Dead = true;
			StopAfterChargeEffectParticle();
			ChargeEffectParticle.Stop();
			ChargeEffectParticleHead.Stop();
			ChargeHandEffectParticle.Stop();
			PointTargetChargeEffectParticle.Stop();
			base.SAnima.AnimationState.ClearTracks();
			base.SAnima.Skeleton.SetToSetupPose();
			base.SAnima.AnimationState.SetAnimation(0, "Idle", loop: false);
			base.SAnima.timeScale = 0f;
			base.SAnima.Update(0f);
			AnimatorControllerParameter[] parameters = base.Anima.parameters;
			foreach (AnimatorControllerParameter animatorControllerParameter in parameters)
			{
				if (animatorControllerParameter.type == AnimatorControllerParameterType.Trigger)
				{
					base.Anima.ResetTrigger(animatorControllerParameter.nameHash);
				}
			}
			base.Anima.speed = 1f;
			base.Anima.Play(DeadAnimation, 0, 0f);
			break;
		}
		case Boss52State.Phase1:
		case Boss52State.PhaseSwitch:
		case Boss52State.Phase2:
			break;
		}
	}

	private void UpdateMoveState()
	{
		if (DisableBossAction)
		{
			return;
		}
		switch (moveState)
		{
		case Boss52MoveState.Idle:
			SetMove(Vector3.zero);
			if (idleDelayMoveTimer > 0f)
			{
				idleDelayMoveTimer -= Time.deltaTime;
			}
			else
			{
				if (GetToPlayerDistance() >= ChasePlayerDistance)
				{
					MoveEnterState(Boss52MoveState.Close);
				}
				else if (GetToPlayerDistance() <= EscapePlayerDistance * EnterEscapeDistanceRatio)
				{
					MoveEnterState(Boss52MoveState.Escape);
				}
				UpdatePlayerAndBossPositionTimer();
			}
			FaceToPlayer();
			break;
		case Boss52MoveState.Close:
			SetMove(GetToPlayerDirection() * NormalWalkSpeed);
			if (GetToPlayerDistance() <= ChasePlayerDistance)
			{
				MoveEnterState(Boss52MoveState.Idle);
			}
			FaceToPlayer();
			UpdatePlayerAndBossPositionTimer();
			break;
		case Boss52MoveState.Escape:
			SetMove(-GetToPlayerDirection() * NormalWalkSpeed * EscapeSpeedRatio);
			if (GetToPlayerDistance() >= EscapePlayerDistance)
			{
				MoveEnterState(Boss52MoveState.Idle);
			}
			FaceToPlayer();
			UpdatePlayerAndBossPositionTimer();
			break;
		case Boss52MoveState.Dash:
			if (startDashDelayTimer > 0f)
			{
				startDashDelayTimer -= Time.deltaTime;
				if (startDashDelayTimer <= 0f)
				{
					PlayDashSE();
				}
			}
			else if (!finishedFinalDashPoint)
			{
				Vector3 vector = dashTargetPoints[0] - base.transform.position;
				float num = DashSpeed * Time.deltaTime;
				float num2 = Tool2D.IgnoreZDistance(base.transform.position, dashTargetPoints[0]);
				isFaceRight = dashTargetPoints[0].x <= base.transform.position.x;
				if (num2 < num)
				{
					base.transform.position = dashTargetPoints[0];
					dashTargetPoints.RemoveAt(0);
					onTargetDashPoint = true;
					if (dashTargetPoints.Count <= 0)
					{
						finishedFinalDashPoint = true;
					}
					else
					{
						PlayDashSE();
					}
					if (bossDashType == BossDashType.ToOpponentPoint)
					{
						SEMgr.Inst.boss52DashCast.PlaySE();
					}
				}
				else
				{
					SetMove(vector * DashSpeed, instantLerp: true);
				}
				DashGhost.ghostingEnabled = true;
			}
			else
			{
				if (bossDashType == BossDashType.ToPlayerCorner)
				{
					MoveEnterState(Boss52MoveState.StopMotion);
					CastDashToPlayerCornerSkill();
				}
				else if (bossDashType == BossDashType.ToCenterPoint)
				{
					MoveEnterState(Boss52MoveState.StopMotion);
					CastDashToCenterSkill();
				}
				else
				{
					MoveEnterState(Boss52MoveState.Idle);
				}
				finishedFinalDashPoint = false;
				bossDashType = BossDashType.None;
				SetMove(Vector3.zero, instantLerp: true);
			}
			break;
		case Boss52MoveState.StopMotion:
			FaceToPlayer();
			break;
		}
		if (moveState == Boss52MoveState.StopMotion || !(idleDelayMoveTimer <= 0f) || isDisableUpdateBossAndPlayer)
		{
			return;
		}
		if (forceCastGeneralSkill && (enterCenerTimer_Player >= GetCurrentDifficultPatternValue(EnterCenterDashTriggerDuration_Player) || enterBorderTimer >= GetCurrentDifficultPatternValue(EnterBorderDashTriggerDuration) || enterBorderTimer_Player >= GetCurrentDifficultPatternValue(EnterBorderDashTriggerDuration_Player)))
		{
			if (useToOpponentCornerAsGeneralSkill)
			{
				bossDashType = BossDashType.ToOpponentPoint;
				MoveEnterState(Boss52MoveState.Dash);
			}
			else
			{
				CastGeneralSkill();
			}
			FinishGeneralSkill();
		}
		else if (enterBorderTimer >= GetCurrentDifficultPatternValue(EnterBorderDashTriggerDuration))
		{
			bossDashType = BossDashType.ToOpponentPoint;
			MoveEnterState(Boss52MoveState.Dash);
		}
		else if (enterCenerTimer_Player >= GetCurrentDifficultPatternValue(EnterCenterDashTriggerDuration_Player))
		{
			bossDashType = BossDashType.ToCenterPoint;
			MoveEnterState(Boss52MoveState.Dash);
			NextActionForceCastGeneralSkill();
		}
		else if (enterBorderTimer_Player >= GetCurrentDifficultPatternValue(EnterBorderDashTriggerDuration_Player))
		{
			bossDashType = BossDashType.ToPlayerCorner;
			MoveEnterState(Boss52MoveState.Dash);
		}
	}

	private void NextActionForceCastGeneralSkill()
	{
		forceCastGeneralSkill = true;
		useToOpponentCornerAsGeneralSkill = !useToOpponentCornerAsGeneralSkill;
	}

	private void FinishGeneralSkill()
	{
		forceCastGeneralSkill = false;
	}

	public void SetMove(Vector3 motion, bool instantLerp = false, float motionLerp = 0f)
	{
		float num = ((motionLerp > 0f) ? motionLerp : moveLerp);
		base.CurrentMotion = Tool2D.IgnoreZPoint(base.CurrentMotion);
		base.CurrentMotion = Vector3.Lerp(base.CurrentMotion, motion, instantLerp ? 1f : (num * Time.deltaTime));
	}

	private void UpdatePlayerAndBossPositionTimer()
	{
		if (!isDisableUpdateBossAndPlayer)
		{
			Vector3 playerPoint = PlayerMgr.Inst.PlayerPoint;
			if (Mathf.Abs(playerPoint.x - LevelMgr.Inst.CurrentRoomCtrller.CenterPoint.x) >= (float)LevelMgr.Inst.CurrentRoomCtrller.roomCfg.theme8Width / 2f - HorizontalBorderWidth_Player || Mathf.Abs(playerPoint.y - LevelMgr.Inst.CurrentRoomCtrller.CenterPoint.y) >= (float)LevelMgr.Inst.CurrentRoomCtrller.roomCfg.theme8Height / 2f - VerticleBorderWidth_Player)
			{
				enterBorderTimer_Player += Time.deltaTime;
			}
			else
			{
				enterCenerTimer_Player += Time.deltaTime;
			}
			if (Mathf.Abs(base.transform.position.x - LevelMgr.Inst.CurrentRoomCtrller.CenterPoint.x) >= (float)LevelMgr.Inst.CurrentRoomCtrller.roomCfg.theme8Width / 2f - HorizontalBorderWidth || Mathf.Abs(base.transform.position.y - LevelMgr.Inst.CurrentRoomCtrller.CenterPoint.y) >= (float)LevelMgr.Inst.CurrentRoomCtrller.roomCfg.theme8Height / 2f - VerticleBorderWidth)
			{
				enterBorderTimer += Time.deltaTime;
			}
		}
	}

	private void FaceToPlayer()
	{
		isFaceRight = PlayerMgr.Inst.PlayerPoint.x >= base.transform.position.x;
	}

	private void MoveEnterState(Boss52MoveState state)
	{
		startDashDelayTimer = 999f;
		moveState = state;
		switch (moveState)
		{
		case Boss52MoveState.Idle:
			base.Anima.SetTrigger(ForceStartHover);
			base.SAnima.AnimationState.SetAnimation(0, "Idle", loop: true);
			break;
		case Boss52MoveState.Close:
			base.Anima.SetTrigger(StartMoveClose);
			base.SAnima.AnimationState.SetAnimation(0, "Move1", loop: true);
			break;
		case Boss52MoveState.Escape:
			base.Anima.SetTrigger(StartMoveAway);
			base.SAnima.AnimationState.SetAnimation(0, "Move2", loop: true);
			break;
		case Boss52MoveState.Dash:
			enterBorderTimer = 0f;
			enterBorderTimer_Player = 0f;
			enterCenerTimer_Player = 0f;
			base.Anima.SetTrigger(StartDash);
			base.SAnima.AnimationState.SetAnimation(0, "StartDash", loop: false);
			startDashDelayTimer = StartDashDelayInterval;
			SetMove(Vector3.zero, instantLerp: true, 4f);
			onTargetDashPoint = false;
			switch (bossDashType)
			{
			case BossDashType.ToOpponentPoint:
			{
				Vector3 normalized = (LevelMgr.Inst.CurrentRoomCtrller.CenterPoint + UnityEngine.Random.insideUnitSphere.IgnoreZ().normalized * 0.05f - base.transform.position).normalized;
				Vector3 vector = Tool2D.GetDir(normalized, UnityEngine.Random.Range(0f - ToOpponentFinalPointScatterRange, ToOpponentFinalPointScatterRange)) * UnityEngine.Random.Range(ToOpponentFinalPointDistanceRange.x, ToOpponentFinalPointDistanceRange.y);
				vector.y *= VerticalDashDistanceRatio;
				Vector3 navMeshPointIngoreZ = Tool2D.GetNavMeshPointIngoreZ(LevelMgr.Inst.CurrentRoomCtrller.CenterPoint + vector);
				float num = Tool2D.IgnoreZDistance(base.transform.position, navMeshPointIngoreZ);
				int num2 = Mathf.RoundToInt(GetCurrentDifficultPatternValue(ToOpponentCornerDashCount));
				float num3 = ((num2 > 1) ? (1f / (float)num2) : 1f);
				int num4 = ((UnityEngine.Random.Range(0f, 1f) >= 0.5f) ? 1 : (-1));
				for (int i = 0; i < num2; i++)
				{
					if (i == num2 - 1)
					{
						dashTargetPoints.Add(navMeshPointIngoreZ);
						continue;
					}
					num4 *= -1;
					float num5 = ((num2 == 1) ? 1f : (num3 * ((float)(i + 1) + UnityEngine.Random.Range(-0.2f, 0.2f))));
					Vector3 startPoint = base.transform.position + normalized * num * num5 + Tool2D.GetDir(normalized, 90 * num4) * UnityEngine.Random.Range(ToOpponentMidPointLengthRange.x, ToOpponentMidPointLengthRange.y);
					dashTargetPoints.Add(Tool2D.GetNavMeshPointIngoreZ(startPoint));
				}
				idleDelayMoveTimer = AfterDashToOpponentCornerIdleInterval;
				CastDashToOpponentCornerSkill();
				break;
			}
			case BossDashType.ToPlayerCorner:
			{
				currentTargetCornerType = GetPlayerNearestCorner();
				idleDelayMoveTimer = AfterDashToCornerIdleInterval;
				Vector3 roomCornerPoint = GetRoomCornerPoint(currentTargetCornerType);
				dashTargetPoints.Add(Tool2D.GetNavMeshPointIngoreZ(roomCornerPoint));
				break;
			}
			case BossDashType.ToCenterPoint:
				idleDelayMoveTimer = AfterDashToCenterIdleInterval;
				dashTargetPoints.Add(Tool2D.GetNavMeshPointIngoreZ(GetRoomCornerPoint(MapCornerType.MiddleCenter)));
				break;
			}
			StartCoroutine(SpawnDashToTargetAlertMark(0.1f, 0.1f));
			break;
		case Boss52MoveState.StopMotion:
			break;
		}
	}

	private IEnumerator SpawnDashToTargetAlertMark(float initSpawnDelay, float laterSpawnDelay)
	{
		yield return new WaitForSeconds(initSpawnDelay);
		for (int i = 0; i < dashTargetPoints.Count; i++)
		{
			SpawnAlertMark(dashTargetPoints[i], 1f);
			yield return new WaitForSeconds(laterSpawnDelay);
		}
	}

	private MapCornerType GetPlayerNearestCorner()
	{
		Vector3 playerPoint = PlayerMgr.Inst.PlayerPoint;
		if (playerPoint.x >= LevelMgr.Inst.CurrentRoomCtrller.CenterPoint.x)
		{
			if (playerPoint.y >= LevelMgr.Inst.CurrentRoomCtrller.CenterPoint.y)
			{
				return MapCornerType.UpperRight;
			}
			return MapCornerType.LowerRight;
		}
		if (playerPoint.y >= LevelMgr.Inst.CurrentRoomCtrller.CenterPoint.y)
		{
			return MapCornerType.UpperLeft;
		}
		return MapCornerType.LowerLeft;
	}

	private void CastDashToOpponentCornerSkill()
	{
		CastTargetSkill(dashToOpponentCornerSkillPool[dashToOpponentCornerSkillPoolCastCount]);
		dashToOpponentCornerSkillPoolCastCount++;
		if (dashToOpponentCornerSkillPoolCastCount >= dashToOpponentCornerSkillPool.Count)
		{
			dashToOpponentCornerSkillPoolCastCount = 0;
			dashToOpponentCornerSkillPool = GeneralTool.ListShuffle(dashToOpponentCornerSkillPool);
		}
	}

	private void CastDashToCenterSkill()
	{
		CastTargetSkill(dashToCenterSkillPool[dashToCenterSkillPoolCastCount]);
		dashToCenterSkillPoolCastCount++;
		if (dashToCenterSkillPoolCastCount >= dashToCenterSkillPool.Count)
		{
			dashToCenterSkillPoolCastCount = 0;
			dashToCenterSkillPool = GeneralTool.ListShuffle(dashToCenterSkillPool);
		}
	}

	private void CastGeneralSkill()
	{
		CastTargetSkill(generalSkillPool[generalSkillPoolCastCount]);
		generalSkillPoolCastCount++;
		if (generalSkillPoolCastCount >= generalSkillPool.Count)
		{
			generalSkillPoolCastCount = 0;
			generalSkillPool = GeneralTool.ListShuffle(generalSkillPool);
		}
	}

	private Vector3 GetCornerToCenterDirection()
	{
		return currentTargetCornerType switch
		{
			MapCornerType.UpperLeft => new Vector3(1f, -1f, 0f).normalized, 
			MapCornerType.UpperRight => new Vector3(-1f, -1f, 0f).normalized, 
			MapCornerType.LowerLeft => new Vector3(1f, 1f, 0f).normalized, 
			MapCornerType.LowerRight => new Vector3(-1f, 1f, 0f).normalized, 
			_ => Vector3.zero, 
		};
	}

	private void CastDashToPlayerCornerSkill()
	{
		base.Anima.SetTrigger(PointTarget);
		base.SAnima.AnimationState.SetAnimation(0, "PointTarget", loop: false);
		CastTargetSkill(dashToPlayerCornerSkill1Pool[dashToPlayerCornerSkill1PoolCastCount]);
		dashToPlayerCornerSkill1PoolCastCount++;
		if (dashToPlayerCornerSkill1PoolCastCount >= dashToPlayerCornerSkill1Pool.Count)
		{
			dashToPlayerCornerSkill1PoolCastCount = 0;
			dashToPlayerCornerSkill1Pool = GeneralTool.ListShuffle(dashToPlayerCornerSkill1Pool);
		}
	}

	private void CastDashToPlayerCornerSkill2()
	{
		base.Anima.SetTrigger(Praise);
		base.SAnima.AnimationState.SetAnimation(0, "Praise_Start", loop: false);
		CastTargetSkill(dashToPlayerCornerSkill2Pool[dashToPlayerCornerSkill2PoolCastCount]);
		dashToPlayerCornerSkill2PoolCastCount++;
		if (dashToPlayerCornerSkill2PoolCastCount >= dashToPlayerCornerSkill2Pool.Count)
		{
			dashToPlayerCornerSkill2PoolCastCount = 0;
			dashToPlayerCornerSkill2Pool = GeneralTool.ListShuffle(dashToPlayerCornerSkill2Pool);
		}
	}

	private void UpdatePushEffect()
	{
		pushTimer += Time.deltaTime;
		if (pushTimer < PushInterval)
		{
			return;
		}
		pushTimer = 0f;
		List<UnitDotsSyncSystem.DistanceHitResult> list = new List<UnitDotsSyncSystem.DistanceHitResult>();
		UnitDotsSyncSystem.GetCollidersInRange(base.transform.position.IgnoreZ(), PushRange, GameConst.Filter_MonsterAoeNoSpell, list);
		EntityManager entityManager = World.DefaultGameObjectInjectionWorld.EntityManager;
		for (int i = 0; i < list.Count; i++)
		{
			UnitDotsSyncSystem.DistanceHitResult distanceHitResult = list[i];
			if (entityManager.HasComponent<UnitProperty_Dots>(distanceHitResult.entity))
			{
				LocalTransform componentData = entityManager.GetComponentData<LocalTransform>(distanceHitResult.entity);
				Vector3 normalized = ((Vector3)componentData.Position - base.transform.position).IgnoreZ().normalized;
				UnitProperty_Dots componentData2 = entityManager.GetComponentData<UnitProperty_Dots>(distanceHitResult.entity);
				float num = Tool2D.IgnoreZDistance(base.transform.position, componentData.Position);
				float num2 = Mathf.Pow(1f - num / PushRange, 2f);
				componentData2.TakeKnockback(normalized * PushForce * PushInterval * num2);
				entityManager.SetComponentData(distanceHitResult.entity, componentData2);
			}
		}
	}

	private void UpdateFaceDirection(bool instantLerp = false)
	{
		if (!lockCurrentFaceDirection)
		{
			float x = (isFaceRight ? Mathf.Abs(modelScaleX) : (0f - Mathf.Abs(modelScaleX)));
			ModelTransform.localScale = new Vector3(x, ModelTransform.localScale.y, ModelTransform.localScale.z);
		}
	}

	private void UpdateCurrentSkillState()
	{
		if (currentCastingSkill == Boss52SkillType.None)
		{
			return;
		}
		if (skillDelayCastTimer > 0f)
		{
			skillDelayCastTimer -= Time.deltaTime;
			return;
		}
		currentSkillCastingTimer += Time.deltaTime;
		switch (currentCastingSkill)
		{
		case Boss52SkillType.RingVAndSunH:
		{
			RVSH_ShootTimer += Time.deltaTime;
			float currentDifficultPatternValue8 = GetCurrentDifficultPatternValue(RVSH_ShootInterval, RVSH_UseEnhancementLevel);
			if (RVSH_ShootTimer >= currentDifficultPatternValue8)
			{
				RVSH_ShootTimer -= currentDifficultPatternValue8;
				int num3 = Mathf.CeilToInt(GetCurrentDifficultPatternValue(RVSH_RingVerticalDroneCount, RVSH_UseEnhancementLevel));
				int num4 = num3;
				if (RVSH_SkillDuration - currentSkillCastingTimer <= currentDifficultPatternValue8 + 0.2f)
				{
					num4 = Mathf.FloorToInt((float)num4 * 0.7f);
				}
				if (RVSH_SkillDuration - currentSkillCastingTimer <= currentDifficultPatternValue8 * 2f + 0.2f)
				{
					num4 = 0;
				}
				for (int k = 0; k < num4; k++)
				{
					Vector3 dir5 = Tool2D.GetDir(currentAngle + (float)k * 360f / (float)num4);
					GetVerticalLaserDrone(base.transform.position + dir5 * 0.2f).GetComponent<Boss52VerticalDrone>().InitDroneData(10.0, 0.35f, 7f, 2.5f, dir5);
				}
				if (RVSH_ShootCounter >= RVSH_HorizontalDronShotDelayWave)
				{
					for (int l = 0; l < num3; l++)
					{
						Vector3 dir6 = Tool2D.GetDir(currentAngle + (float)l * 360f / (float)num3);
						Boss52HorizontalDrone component5 = GetHorizontalLaserDrone(base.transform.position).GetComponent<Boss52HorizontalDrone>();
						float currentDifficultPatternValue9 = GetCurrentDifficultPatternValue(RVSH_HorizontalDroneWidth, RVSH_UseEnhancementLevel);
						BigDouble damage7 = 10.0;
						Vector3 initialMoveDirection = dir6;
						component5.InitDroneData(0.2f, 30f, currentDifficultPatternValue9, damage7, dir6, 1.2f, 0.1f, 0.5f, 0f, 0f, null, default(Vector3), 7f, 0f, 0.8f, initialMoveDirection);
					}
				}
				currentAngle += 360f / (float)num3 / 2f;
				RVSH_ShootCounter++;
			}
			if (currentSkillCastingTimer >= RVSH_SkillDuration)
			{
				EndCurrentCastingSkill();
			}
			break;
		}
		case Boss52SkillType.CrossVAndSectorH:
		{
			CVRH_ShootTimer += Time.deltaTime;
			float currentDifficultPatternValue24 = GetCurrentDifficultPatternValue(CVRH_ShootInterval, CVRH_UseEnhancementLevel);
			if (CVRH_ShootTimer >= currentDifficultPatternValue24)
			{
				CVRH_ShootTimer -= currentDifficultPatternValue24;
				CVRH_ShootVerticalDrone = true;
				CVRH_HorizontalDroneShootTimer = 0f;
				float num22 = UnityEngine.Random.Range(0f, 360f);
				float currentDifficultPatternValue25 = GetCurrentDifficultPatternValue(CVRH_RotateAngleSpeed, CVRH_UseEnhancementLevel);
				int num23 = Mathf.CeilToInt(GetCurrentDifficultPatternValue(CVRH_VerticalDroneCount, CVRH_UseEnhancementLevel));
				float currentDifficultPatternValue26 = GetCurrentDifficultPatternValue(CVRH_DroneGroundAreaExistDuration, CVRH_UseEnhancementLevel);
				for (int num24 = 0; num24 < num23; num24++)
				{
					Vector3 dir14 = Tool2D.GetDir(num22 + (float)num24 * 360f / (float)num23);
					Boss52VerticalDrone component15 = GetVerticalLaserDrone(base.transform.position + dir14 * 0.2f).GetComponent<Boss52VerticalDrone>();
					BigDouble damage16 = 10.0;
					BigDouble groundDamageAreaDamage8 = 10.0;
					component15.InitDroneData(damage16, 0.1f, 8f, 4f, dir14, 2.5f, currentDifficultPatternValue26, groundDamageAreaDamage8, 0.1f, 0.2f, CVRH_DroneInitialHightShiftDuration, autoEndRecycle: true, VerticalLaserDroneMotion.CVRH_Rotate);
					component15.CVRH_InitData(currentDifficultPatternValue25, CVRH_StopRotateTime);
					Boss52VerticalDrone component16 = GetVerticalLaserDrone(base.transform.position + dir14 * 0.2f).GetComponent<Boss52VerticalDrone>();
					BigDouble damage17 = 10.0;
					groundDamageAreaDamage8 = 10.0;
					component16.InitDroneData(damage17, 0.1f, 10f, 4f, dir14, 2.5f, currentDifficultPatternValue26, groundDamageAreaDamage8, 0.1f, 0.2f, CVRH_DroneInitialHightShiftDuration, autoEndRecycle: true, VerticalLaserDroneMotion.CVRH_Rotate);
					component16.CVRH_InitData(0f - currentDifficultPatternValue25, CVRH_StopRotateTime);
				}
			}
			if (CVRH_ShootVerticalDrone)
			{
				CVRH_HorizontalDroneShootTimer += Time.deltaTime;
				if (CVRH_HorizontalDroneShootTimer > GetCurrentDifficultPatternValue(CVRH_HorizontalDroneShootDelayTime, CVRH_UseEnhancementLevel))
				{
					CVRH_ShootVerticalDrone = false;
					Vector3 normalized = (PlayerMgr.Inst.PlayerPointIgnoreZ - Tool2D.IgnoreZPoint(base.transform.position)).normalized;
					int num25 = Mathf.CeilToInt(GetCurrentDifficultPatternValue(CVRH_OnesideHorizontalDroneCount, CVRH_UseEnhancementLevel));
					bool flag2 = num25 % 2 == 0;
					for (int num26 = 0; num26 < num25; num26++)
					{
						float currentDifficultPatternValue27 = GetCurrentDifficultPatternValue(CVRH_HorizontalSectorAngle, CVRH_UseEnhancementLevel);
						Vector3 dir15 = Tool2D.GetDir(normalized, (float)num26 * currentDifficultPatternValue27 + (flag2 ? (currentDifficultPatternValue27 * 0.5f) : 0f));
						Boss52HorizontalDrone component17 = GetHorizontalLaserDrone(base.transform.position + dir15 * 1f).GetComponent<Boss52HorizontalDrone>();
						float delayShootTimer = GetCurrentDifficultPatternValue(CVRH_HorizontalDroneBaseDelayShootDuration, CVRH_UseEnhancementLevel) + 0.03f * (float)num26;
						float currentDifficultPatternValue28 = GetCurrentDifficultPatternValue(CVRH_HorizontalDroneWidth, CVRH_UseEnhancementLevel);
						BigDouble damage18 = 10.0;
						Vector3 initialDir10 = dir15;
						float delayLaserTimer4 = 1.9f + 0.03f * (float)Mathf.CeilToInt((float)num26 / 2f);
						Vector3 initialMoveDirection = dir15;
						component17.InitDroneData(delayShootTimer, 30f, currentDifficultPatternValue28, damage18, initialDir10, delayLaserTimer4, 0.1f, 0.5f, 0f, 0f, null, default(Vector3), 3f, 0f, 0.8f, initialMoveDirection);
						if (num26 != 0 || flag2)
						{
							dir15 = Tool2D.GetDir(normalized, (float)(-num26) * currentDifficultPatternValue27 - (flag2 ? (currentDifficultPatternValue27 * 0.5f) : 0f));
							Boss52HorizontalDrone component18 = GetHorizontalLaserDrone(base.transform.position + dir15 * 1f).GetComponent<Boss52HorizontalDrone>();
							float delayShootTimer2 = GetCurrentDifficultPatternValue(CVRH_HorizontalDroneBaseDelayShootDuration, CVRH_UseEnhancementLevel) + 0.03f * (float)num26;
							float currentDifficultPatternValue29 = GetCurrentDifficultPatternValue(CVRH_HorizontalDroneWidth, CVRH_UseEnhancementLevel);
							BigDouble damage19 = 10.0;
							Vector3 initialDir11 = dir15;
							float delayLaserTimer5 = 1.9f + 0.03f * (float)Mathf.CeilToInt((float)num26 / 2f);
							initialMoveDirection = dir15;
							component18.InitDroneData(delayShootTimer2, 30f, currentDifficultPatternValue29, damage19, initialDir11, delayLaserTimer5, 0.1f, 0.5f, 0f, 0f, null, default(Vector3), 3f, 0f, 0.8f, initialMoveDirection);
						}
					}
				}
			}
			if (currentSkillCastingTimer >= CVRH_SkillDuration)
			{
				EndCurrentCastingSkill();
			}
			break;
		}
		case Boss52SkillType.MatrixV:
			if (currentSkillCastingTimer >= WV_SkillDuration)
			{
				EndCurrentCastingSkill();
			}
			break;
		case Boss52SkillType.RingRotateV:
		{
			RRV_CastingTimer += Time.deltaTime;
			float currentDifficultPatternValue21 = GetCurrentDifficultPatternValue(RRV_ShootInterval, RRV_UseEnhancementLevel);
			if (RRV_CastingTimer >= currentDifficultPatternValue21 && RRV_CurrentShootCounter < RRV_ShootRound)
			{
				RRV_CastingTimer = 0f;
				RRV_CurrentShootCounter++;
				int num18 = UnityEngine.Random.Range(0, 360);
				Vector3 vector4 = PlayerMgr.Inst.PlayerPoint.IgnoreZ();
				bool flag = RRV_CurrentShootCounter >= RRV_ShootRound;
				float num19 = GetCurrentDifficultPatternValue(RRV_VerticalDroneCount, RRV_UseEnhancementLevel);
				if (flag)
				{
					num19 *= GetCurrentDifficultPatternValue(RRV_FinalRoundCountRatio, RRV_UseEnhancementLevel);
				}
				int num20 = Mathf.CeilToInt(num19);
				float currentDifficultPatternValue22 = GetCurrentDifficultPatternValue(RRV_RotateReduceRadiusSpeed, RRV_UseEnhancementLevel);
				float currentDifficultPatternValue23 = GetCurrentDifficultPatternValue(RRV_RotateRadius, RRV_UseEnhancementLevel);
				SpawnAlertMark(vector4, currentDifficultPatternValue23 / (currentDifficultPatternValue22 * (flag ? GetCurrentDifficultPatternValue(RRV_FinalRoundSpeedRatio, RRV_UseEnhancementLevel) : 1f) + 0.2f));
				for (int num21 = 0; num21 < num20; num21++)
				{
					Vector3 dir13 = Tool2D.GetDir((float)num18 + (float)num21 * 360f / (float)num20);
					Boss52VerticalDrone component13 = GetVerticalLaserDrone(vector4 + dir13 * currentDifficultPatternValue23).GetComponent<Boss52VerticalDrone>();
					component13.InitDroneData(10.0, 0.08f, 7f, 4f, dir13, 2.5f, groundDamageAreaDamage: 10.0, groundDamageAreaExistTimer: GetCurrentDifficultPatternValue(RRV_GroundAreaExistDuration, RRV_UseEnhancementLevel), groundDamageAreaRange: 0.08f, initialHeight: 0.2f, initialHeightShiftTime: 0.6f, autoEndRecycle: true, motionType: VerticalLaserDroneMotion.RRV_Rotate);
					component13.RRV_InitData(GetCurrentDifficultPatternValue(RRV_RotateSpeed, RRV_UseEnhancementLevel) * (float)(RRV_IsClockWiseRotate ? 1 : (-1)), currentDifficultPatternValue22 * (flag ? GetCurrentDifficultPatternValue(RRV_FinalRoundSpeedRatio, RRV_UseEnhancementLevel) : 1f), currentDifficultPatternValue23, vector4);
					if (flag)
					{
						dir13 = Tool2D.GetDir((float)num18 + ((float)num21 + 0.5f) * 360f / (float)num20);
						currentDifficultPatternValue23 = GetCurrentDifficultPatternValue(RRV_RotateRadius, RRV_UseEnhancementLevel);
						Boss52VerticalDrone component14 = GetVerticalLaserDrone(vector4 + dir13 * currentDifficultPatternValue23).GetComponent<Boss52VerticalDrone>();
						component14.InitDroneData(10.0, 0.08f, 7f, 4f, dir13, 2.5f, groundDamageAreaDamage: 10.0, groundDamageAreaExistTimer: GetCurrentDifficultPatternValue(RRV_GroundAreaExistDuration, RRV_UseEnhancementLevel), groundDamageAreaRange: 0.08f, initialHeight: 0.2f, initialHeightShiftTime: 0.6f, autoEndRecycle: true, motionType: VerticalLaserDroneMotion.RRV_Rotate);
						component14.RRV_InitData(GetCurrentDifficultPatternValue(RRV_RotateSpeed, RRV_UseEnhancementLevel) * (float)((!RRV_IsClockWiseRotate) ? 1 : (-1)), currentDifficultPatternValue22 * (flag ? GetCurrentDifficultPatternValue(RRV_FinalRoundSpeedRatio, RRV_UseEnhancementLevel) : 1f), currentDifficultPatternValue23, vector4);
					}
				}
				RRV_IsClockWiseRotate = !RRV_IsClockWiseRotate;
			}
			if (RRV_CurrentShootCounter >= RRV_ShootRound && RRV_CastingTimer >= GetCurrentDifficultPatternValue(RRV_AfterFinalRoundDelayEndDuration, RRV_UseEnhancementLevel))
			{
				EndCurrentCastingSkill();
			}
			break;
		}
		case Boss52SkillType.ThreeCrossBarScanV:
			if (currentSkillCastingTimer >= TCBSV_SkillDuration)
			{
				EndCurrentCastingSkill();
			}
			break;
		case Boss52SkillType.SpeedLerpV:
		{
			float currentDifficultPatternValue44 = GetCurrentDifficultPatternValue(SLV_ShootInterval, SLV_UseEnhancementLevel);
			float currentDifficultPatternValue45 = GetCurrentDifficultPatternValue(SLV_WaveDroneCount, SLV_UseEnhancementLevel);
			float currentDifficultPatternValue46 = GetCurrentDifficultPatternValue(SLV_RingDroneCount, SLV_UseEnhancementLevel);
			float sLV_RotateAngleSpeed = SLV_RotateAngleSpeed;
			float currentDifficultPatternValue47 = GetCurrentDifficultPatternValue(SLV_WaveInterval, SLV_UseEnhancementLevel);
			SLV_ShootTimer -= Time.deltaTime;
			SLV_BaseAngle += sLV_RotateAngleSpeed * Time.deltaTime * (float)(SLV_IsClockWiseRotate ? 1 : (-1));
			if (SLV_ShootTimer <= 0f)
			{
				SLV_ShootTimer += GetCurrentDifficultPatternValue(SLV_ShootInterval, SLV_UseEnhancementLevel);
				for (int num37 = 0; (float)num37 < currentDifficultPatternValue46; num37++)
				{
					Vector3 dir21 = Tool2D.GetDir(SLV_BaseAngle + (float)num37 * 360f / currentDifficultPatternValue46);
					Boss52VerticalDrone component26 = GetVerticalLaserDrone(base.transform.position + dir21 * 0.2f).GetComponent<Boss52VerticalDrone>();
					component26.InitDroneData(10.0, 0.15f, 6.5f, GetCurrentDifficultPatternValue(SLV_DroneInitialSpeed, SLV_UseEnhancementLevel) - SLV_BaseSpeedDownPerCount * (float)SLV_ShootCount, dir21, 1.5f, 0f, default(BigDouble), 0f, 0.2f, 0.3f, autoEndRecycle: true, VerticalLaserDroneMotion.FSTF_Move);
					component26.FSTF_InitData(GetCurrentDifficultPatternValue(SLV_DroneFinalSpeed, SLV_UseEnhancementLevel), GetCurrentDifficultPatternValue(SLV_BaseStartLerpTime, SLV_UseEnhancementLevel) - (float)SLV_ShootCount * SLV_BaseStartLerpDelayPerCount, SLV_LerpTime);
				}
				SLV_ShootCount++;
				if ((float)SLV_ShootCount >= currentDifficultPatternValue45)
				{
					SLV_ShootTimer = currentDifficultPatternValue47;
					SLV_IsClockWiseRotate = !SLV_IsClockWiseRotate;
					SLV_ShootCount = 0;
					SLV_BaseAngle += sLV_RotateAngleSpeed * currentDifficultPatternValue44 * currentDifficultPatternValue45 * (float)(SLV_IsClockWiseRotate ? 1 : (-1));
					SLV_WaveCount++;
				}
			}
			if ((float)SLV_WaveCount > GetCurrentDifficultPatternValue(SLV_SkillWave, SLV_UseEnhancementLevel))
			{
				EndCurrentCastingSkill();
			}
			break;
		}
		case Boss52SkillType.RotateChaseV:
		{
			if (currentSkillCastingTimer >= RCV_SkillDuration)
			{
				EndCurrentCastingSkill();
				break;
			}
			RCV_HorizontalShootTimer += Time.deltaTime;
			if (RCV_HorizontalShootTimer >= GetCurrentDifficultPatternValue(RCV_HorizontalShootInterval, RCV_UseEnhancementLevel))
			{
				RCV_HorizontalShootTimer -= GetCurrentDifficultPatternValue(RCV_HorizontalShootInterval, RCV_UseEnhancementLevel);
				Vector3 cornerToCenterDirection = GetCornerToCenterDirection();
				Vector3 dir8 = Tool2D.GetDir(cornerToCenterDirection, 45f);
				Boss52HorizontalDrone component7 = GetHorizontalLaserDrone(GetRoomCornerPoint(currentTargetCornerType) + dir8 * RCV_HorizontalToCenterDistance - cornerToCenterDirection * 2.5f).GetComponent<Boss52HorizontalDrone>();
				float currentDifficultPatternValue12 = GetCurrentDifficultPatternValue(RVSH_HorizontalDroneWidth, RCV_UseEnhancementLevel);
				BigDouble damage9 = 10.0;
				float currentDifficultPatternValue13 = GetCurrentDifficultPatternValue(RCV_HorizontalDelayShootDuration, RCV_UseEnhancementLevel);
				Vector3 initialMoveDirection = cornerToCenterDirection;
				component7.InitDroneData(0.1f, 40f, currentDifficultPatternValue12, damage9, cornerToCenterDirection, currentDifficultPatternValue13, 0.1f, 0.5f, 0f, 0f, null, default(Vector3), 0f, 0f, 0.8f, initialMoveDirection);
				dir8 = Tool2D.GetDir(cornerToCenterDirection, -45f);
				Boss52HorizontalDrone component8 = GetHorizontalLaserDrone(GetRoomCornerPoint(currentTargetCornerType) + dir8 * RCV_HorizontalToCenterDistance - cornerToCenterDirection * 2.5f).GetComponent<Boss52HorizontalDrone>();
				float currentDifficultPatternValue14 = GetCurrentDifficultPatternValue(RVSH_HorizontalDroneWidth, RCV_UseEnhancementLevel);
				BigDouble damage10 = 10.0;
				float currentDifficultPatternValue15 = GetCurrentDifficultPatternValue(RCV_HorizontalDelayShootDuration, RCV_UseEnhancementLevel);
				initialMoveDirection = cornerToCenterDirection;
				component8.InitDroneData(0.1f, 40f, currentDifficultPatternValue14, damage10, cornerToCenterDirection, currentDifficultPatternValue15, 0.1f, 0.5f, 0f, 0f, null, default(Vector3), 0f, 0f, 0.8f, initialMoveDirection);
			}
			if (RCV_IsCastFinish)
			{
				break;
			}
			RCV_IsCastFinish = true;
			float num6 = UnityEngine.Random.Range(0f, 360f);
			int num7 = Mathf.FloorToInt(GetCurrentDifficultPatternValue(RCV_CoreSpawnCount, RCV_UseEnhancementLevel));
			_ = num7 % 2;
			for (int n = 0; n < num7; n++)
			{
				Boss52RCVCore component9 = ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss52_RCVLaserCore", base.transform.position).GetComponent<Boss52RCVCore>();
				float currentDifficultPatternValue16 = GetCurrentDifficultPatternValue(RCV_RingDroneCount, RCV_UseEnhancementLevel);
				float num8 = GetCurrentDifficultPatternValue(RCV_CoreScatter, RCV_UseEnhancementLevel) / (float)num7;
				float num9 = (0f - GetCurrentDifficultPatternValue(RCV_CoreScatter, RCV_UseEnhancementLevel)) / 2f + num8 * (float)n;
				Vector3 dir9 = Tool2D.GetDir(Tool2D.IgnoreZV2ToV1Normal(PlayerMgr.Inst.PlayerPoint, base.transform.position), num9);
				component9.InitCoreData(dir9, GetCurrentDifficultPatternValue(RCV_CoreSpeed, RCV_UseEnhancementLevel), GetCurrentDifficultPatternValue(RCV_CoreChasePower, RCV_UseEnhancementLevel), GetCurrentDifficultPatternValue(RCV_CoreDecaySpeed, RCV_UseEnhancementLevel), GetCurrentDifficultPatternValue(RCV_CoreDuration, RCV_UseEnhancementLevel), RCV_CoreDelayMoveDuration, num9);
				for (int num10 = 0; (float)num10 < currentDifficultPatternValue16; num10++)
				{
					Boss52VerticalDrone component10 = GetVerticalLaserDrone(base.transform.position).GetComponent<Boss52VerticalDrone>();
					float degree = num6 + 360f / currentDifficultPatternValue16 * (float)num10;
					Vector3 dir10 = Tool2D.GetDir(degree);
					component10.InitDroneData(10.0, 0.15f, 10f, 1f, dir10, 2f, groundDamageAreaDamage: 10.0, groundDamageAreaExistTimer: GetCurrentDifficultPatternValue(RCV_RingDroneTrailDuration, RCV_UseEnhancementLevel), groundDamageAreaRange: 0.15f, initialHeight: 0.2f, initialHeightShiftTime: 0.4f, autoEndRecycle: true, motionType: VerticalLaserDroneMotion.RCV_Rotate);
					component10.RCV_InitData(component9.transform, GetCurrentDifficultPatternValue(RCV_RingDroneRotateSpeed, RCV_UseEnhancementLevel), degree, GetCurrentDifficultPatternValue(RCV_RingDroneRotateRadius, RCV_UseEnhancementLevel), RCV_RingDroneRadiusChangeSpeed, RCV_IsClockWiseRotate);
				}
			}
			RCV_IsClockWiseRotate = !RCV_IsClockWiseRotate;
			break;
		}
		case Boss52SkillType.RotateCrossRingsV:
			if (currentSkillCastingTimer >= RCRV_SkillDuration)
			{
				EndCurrentCastingSkill();
			}
			else if (!RCRV_IsCastFinish)
			{
				RCRV_IsCastFinish = true;
				int num34 = Mathf.CeilToInt((float)Mathf.Max(LevelMgr.Inst.CurrentRoomCtrller.roomCfg.theme8Width, LevelMgr.Inst.CurrentRoomCtrller.roomCfg.theme8Height) / GetCurrentDifficultPatternValue(RCRV_DroneWidth, RCRV_UseEnhancementLevel));
				float currentDifficultPatternValue40 = GetCurrentDifficultPatternValue(RCRV_DroneWidth, RCRV_UseEnhancementLevel);
				bool flag5 = UnityEngine.Random.Range(0f, 1f) >= 0.5f;
				float currentDifficultPatternValue41 = GetCurrentDifficultPatternValue(RCRV_DroneAttackRadius, RCRV_UseEnhancementLevel);
				for (int num35 = 0; num35 < num34; num35++)
				{
					float num36 = ((float)num35 + 0.5f) * currentDifficultPatternValue40;
					float a = Mathf.Min(num36 * 2f * MathF.PI * RCRV_DroneTrailMaxWidthRatio, GetCurrentDifficultPatternValue(RCRV_DroneTrailLength, RCRV_UseEnhancementLevel)) / (num36 * 2f * MathF.PI) * 360f / GetCurrentDifficultPatternValue(RCRV_DroneRotateAngleSpeed, RCRV_UseEnhancementLevel);
					a = Mathf.Min(a, 360f / GetCurrentDifficultPatternValue(RCRV_DroneRotateAngleSpeed, RCRV_UseEnhancementLevel) / 2f);
					Boss52VerticalDrone component24 = GetVerticalLaserDrone(base.transform.position).GetComponent<Boss52VerticalDrone>();
					BigDouble damage24 = 10.0;
					float damageRange9 = currentDifficultPatternValue41 * 0.5f;
					float currentDifficultPatternValue42 = GetCurrentDifficultPatternValue(RCRV_DroneLifeDuration, RCRV_UseEnhancementLevel);
					Vector3 one2 = Vector3.one;
					float initialSpeed = GetCurrentDifficultPatternValue(RCRV_DroneInitialLerpTime, RCRV_UseEnhancementLevel);
					float dKCV_DroneHeightShiftDuration = currentDifficultPatternValue41;
					BigDouble groundDamageAreaDamage8 = 10.0;
					component24.InitDroneData(damage24, damageRange9, currentDifficultPatternValue42, 1f, one2, 2f, a, groundDamageAreaDamage8, dKCV_DroneHeightShiftDuration, 10f, initialSpeed, autoEndRecycle: true, VerticalLaserDroneMotion.RCRV_Rotate);
					Vector3 dir20 = Tool2D.GetDir(GetToPlayerDirection(), (float)(flag5 ? 1 : (-1)) * GetCurrentDifficultPatternValue(RCRV_DroneInitialScatter, RCRV_UseEnhancementLevel));
					component24.RCRV_InitData(currentAngle: Tool2D.GetDegree(dir20.x, dir20.y), followTargetTransform: base.transform, targetRadius: num36, radiusLerpDuration: GetCurrentDifficultPatternValue(RCRV_DroneInitialLerpTime, RCRV_UseEnhancementLevel), rotateAngleSpeed: GetCurrentDifficultPatternValue(RCRV_DroneRotateAngleSpeed, RCRV_UseEnhancementLevel), StartMoveDelay: GetCurrentDifficultPatternValue(RCRV_DroneDelayStartTimer, RCRV_UseEnhancementLevel), isClockwiseRotate: flag5);
					Boss52VerticalDrone component25 = GetVerticalLaserDrone(base.transform.position).GetComponent<Boss52VerticalDrone>();
					BigDouble damage25 = 10.0;
					float damageRange10 = currentDifficultPatternValue41 * 0.7f;
					float currentDifficultPatternValue43 = GetCurrentDifficultPatternValue(RCRV_DroneLifeDuration, RCRV_UseEnhancementLevel);
					Vector3 one3 = Vector3.one;
					dKCV_DroneHeightShiftDuration = GetCurrentDifficultPatternValue(RCRV_DroneInitialLerpTime, RCRV_UseEnhancementLevel);
					initialSpeed = currentDifficultPatternValue41;
					groundDamageAreaDamage8 = 10.0;
					component25.InitDroneData(damage25, damageRange10, currentDifficultPatternValue43, 1f, one3, 2f, a, groundDamageAreaDamage8, initialSpeed, 10f, dKCV_DroneHeightShiftDuration, autoEndRecycle: true, VerticalLaserDroneMotion.RCRV_Rotate);
					dir20 = Tool2D.GetDir(-GetToPlayerDirection(), (float)(flag5 ? 1 : (-1)) * GetCurrentDifficultPatternValue(RCRV_DroneInitialScatter, RCRV_UseEnhancementLevel));
					component25.RCRV_InitData(currentAngle: Tool2D.GetDegree(dir20.x, dir20.y), followTargetTransform: base.transform, targetRadius: num36, radiusLerpDuration: GetCurrentDifficultPatternValue(RCRV_DroneInitialLerpTime, RCRV_UseEnhancementLevel), rotateAngleSpeed: GetCurrentDifficultPatternValue(RCRV_DroneRotateAngleSpeed, RCRV_UseEnhancementLevel), StartMoveDelay: GetCurrentDifficultPatternValue(RCRV_DroneDelayStartTimer, RCRV_UseEnhancementLevel), isClockwiseRotate: flag5);
					flag5 = !flag5;
				}
			}
			break;
		case Boss52SkillType.RotateRingsVAndLockH:
			if (currentSkillCastingTimer >= RRVLH_SkillDuration)
			{
				EndCurrentCastingSkill();
				break;
			}
			RRVLH_HorizontalDroneSpawnTimer += Time.deltaTime;
			if (RRVLH_HorizontalDroneSpawnTimer >= GetCurrentDifficultPatternValue(RRVLH_HorizontalDroneSpawnInterval, RRVLH_UseEnhancementLevel) && currentSkillCastingTimer < GetCurrentDifficultPatternValue(RRVLH_DroneLifeDuration, RRVLH_UseEnhancementLevel))
			{
				RRVLH_HorizontalDroneSpawnTimer -= GetCurrentDifficultPatternValue(RRVLH_HorizontalDroneSpawnInterval, RRVLH_UseEnhancementLevel);
				float currentDifficultPatternValue30 = GetCurrentDifficultPatternValue(RRLVH_HorizontalDroneShootCount, RRVLH_UseEnhancementLevel);
				for (int num27 = 0; (float)num27 < currentDifficultPatternValue30; num27++)
				{
					Vector3 toPlayerDirection2 = GetToPlayerDirection();
					Vector3 dir16 = Tool2D.GetDir(RRLVH_HorizontalDroneCurrentAngle + 360f / currentDifficultPatternValue30 * (float)num27);
					Boss52HorizontalDrone component19 = GetHorizontalLaserDrone(base.transform.position + dir16 * 2f).GetComponent<Boss52HorizontalDrone>();
					float currentDifficultPatternValue31 = GetCurrentDifficultPatternValue(RVSH_HorizontalDroneWidth, RRVLH_UseEnhancementLevel);
					BigDouble damage20 = 10.0;
					float initialSpeed = currentSkillCastingTimer * GetCurrentDifficultPatternValue(RRLVH_TimerToHorizontalDroneRadiusRatio, RRVLH_UseEnhancementLevel);
					Vector3 initialMoveDirection = dir16;
					component19.InitDroneData(0.2f, 30f, currentDifficultPatternValue31, damage20, toPlayerDirection2, 1.2f, 0.1f, 0.5f, 6f, 0.6f, PlayerMgr.Inst.PlayerT, default(Vector3), initialSpeed, 0f, 0.8f, initialMoveDirection);
				}
				RRLVH_HorizontalDroneCurrentAngle += GetCurrentDifficultPatternValue(RRLVH_HorizontalDroneRotateAnglePerShoot, RRVLH_UseEnhancementLevel);
			}
			if (!RRVLH_IsCastFinish)
			{
				RRVLH_IsCastFinish = true;
				int num28 = Mathf.CeilToInt((float)Mathf.Max(LevelMgr.Inst.CurrentRoomCtrller.roomCfg.theme8Width, LevelMgr.Inst.CurrentRoomCtrller.roomCfg.theme8Height) / GetCurrentDifficultPatternValue(RRVLH_DroneWidth, RRVLH_UseEnhancementLevel));
				float currentDifficultPatternValue32 = GetCurrentDifficultPatternValue(RRVLH_DroneWidth, RRVLH_UseEnhancementLevel);
				float currentDifficultPatternValue33 = GetCurrentDifficultPatternValue(RRVLH_DroneAttackRadius, RRVLH_UseEnhancementLevel);
				bool flag3 = UnityEngine.Random.Range(0f, 1f) >= 0.5f;
				for (int num29 = 0; num29 < num28; num29++)
				{
					float targetRadius = ((float)num29 + 0.5f) * currentDifficultPatternValue32;
					float currentDifficultPatternValue34 = GetCurrentDifficultPatternValue(RRVLH_DroneTrailDuration, RRVLH_UseEnhancementLevel);
					Boss52VerticalDrone component20 = GetVerticalLaserDrone(base.transform.position).GetComponent<Boss52VerticalDrone>();
					BigDouble damage21 = 10.0;
					float damageRange8 = currentDifficultPatternValue33 * 0.8f;
					float currentDifficultPatternValue35 = GetCurrentDifficultPatternValue(RRVLH_DroneLifeDuration, RRVLH_UseEnhancementLevel);
					Vector3 one = Vector3.one;
					float initialSpeed = GetCurrentDifficultPatternValue(RRVLH_DroneInitialLerpTime, RRVLH_UseEnhancementLevel);
					float dKCV_DroneHeightShiftDuration = currentDifficultPatternValue33;
					BigDouble groundDamageAreaDamage8 = 10.0;
					component20.InitDroneData(damage21, damageRange8, currentDifficultPatternValue35, 1f, one, 2f, currentDifficultPatternValue34, groundDamageAreaDamage8, dKCV_DroneHeightShiftDuration, 10f, initialSpeed, autoEndRecycle: true, VerticalLaserDroneMotion.RRVLH_Rotate);
					Vector3 dir17 = Tool2D.GetDir(GetToPlayerDirection(), (float)(flag3 ? 1 : (-1)) * GetCurrentDifficultPatternValue(RRVLH_DroneInitialScatter, RRVLH_UseEnhancementLevel));
					component20.RRVLH_InitData(currentAngle: Tool2D.GetDegree(dir17.x, dir17.y), followTargetTransform: base.transform, targetRadius: targetRadius, radiusLerpDuration: GetCurrentDifficultPatternValue(RRVLH_DroneInitialLerpTime, RRVLH_UseEnhancementLevel), rotateAngleSpeed: GetCurrentDifficultPatternValue(RRVLH_DroneRotateAngleSpeed, RRVLH_UseEnhancementLevel), StartMoveDelay: GetCurrentDifficultPatternValue(RRVLH_DroneDelayStartTimer, RRVLH_UseEnhancementLevel), isClockwiseRotate: RRVLH_IsClockWiseRotate);
					flag3 = !flag3;
				}
			}
			break;
		case Boss52SkillType.DashWideH:
		{
			if (!onTargetDashPoint)
			{
				break;
			}
			onTargetDashPoint = false;
			Vector3 toPlayerDirection3 = GetToPlayerDirection();
			float num38 = GetCurrentDifficultPatternValue(DWH_SideDroneCount, DWH_UseEnhancementLevel) + 1f;
			if (dashTargetPoints.Count <= 0)
			{
				num38 += (float)DWH_FinalRoundBonusLaser;
			}
			for (int num39 = 0; (float)num39 < num38; num39++)
			{
				Boss52HorizontalDrone component27 = GetHorizontalLaserDrone(base.transform.position).GetComponent<Boss52HorizontalDrone>();
				float currentDifficultPatternValue48 = GetCurrentDifficultPatternValue(DWH_LaserWidth, DWH_UseEnhancementLevel);
				BigDouble damage26 = 10.0;
				float delayLaserTimer6 = GetCurrentDifficultPatternValue(DWH_BaseDelayShootDuration, DWH_UseEnhancementLevel) + GetCurrentDifficultPatternValue(DWH_SideDroneBonusDelayShootDuration, DWH_UseEnhancementLevel) * (float)num39;
				float dKCV_DroneHeightShiftDuration = GetCurrentDifficultPatternValue(DWH_InitFlySpeed, DWH_UseEnhancementLevel);
				Vector3 initialMoveDirection = Tool2D.GetDir(toPlayerDirection3, (float)num39 * DWH_SideDroneAngle);
				component27.InitDroneData(0.1f, 30f, currentDifficultPatternValue48, damage26, toPlayerDirection3, delayLaserTimer6, 0.1f, 0.5f, 0f, 0f, null, default(Vector3), dKCV_DroneHeightShiftDuration, 0f, 0.8f, initialMoveDirection);
				if (num39 > 0)
				{
					Boss52HorizontalDrone component28 = GetHorizontalLaserDrone(base.transform.position).GetComponent<Boss52HorizontalDrone>();
					float currentDifficultPatternValue49 = GetCurrentDifficultPatternValue(DWH_LaserWidth, DWH_UseEnhancementLevel);
					BigDouble damage27 = 10.0;
					float delayLaserTimer7 = GetCurrentDifficultPatternValue(DWH_BaseDelayShootDuration, DWH_UseEnhancementLevel) + GetCurrentDifficultPatternValue(DWH_SideDroneBonusDelayShootDuration, DWH_UseEnhancementLevel) * (float)num39;
					dKCV_DroneHeightShiftDuration = GetCurrentDifficultPatternValue(DWH_InitFlySpeed, DWH_UseEnhancementLevel);
					initialMoveDirection = Tool2D.GetDir(toPlayerDirection3, (float)(-num39) * DWH_SideDroneAngle);
					component28.InitDroneData(0.1f, 30f, currentDifficultPatternValue49, damage27, toPlayerDirection3, delayLaserTimer7, 0.1f, 0.5f, 0f, 0f, null, default(Vector3), dKCV_DroneHeightShiftDuration, 0f, 0.8f, initialMoveDirection);
				}
			}
			if (dashTargetPoints.Count <= 0)
			{
				EndCurrentCastingSkill();
			}
			break;
		}
		case Boss52SkillType.DashKeepCastV:
		{
			DKCV_CastTimer += Time.deltaTime;
			if (dashTargetPoints.Count <= 0)
			{
				EndCurrentCastingSkill();
			}
			float num5 = (DKCV_IsCenterCast ? GetCurrentDifficultPatternValue(DKCV_CenterCastInterval, DKCV_UseEnhancementLevel) : GetCurrentDifficultPatternValue(DKCV_CastInterval, DKCV_UseEnhancementLevel));
			if (!(DKCV_CastTimer < num5))
			{
				DKCV_CastTimer -= num5;
				float currentDifficultPatternValue10 = GetCurrentDifficultPatternValue(DKCV_RingDroneCount, DKCV_UseEnhancementLevel);
				for (int m = 0; (float)m < currentDifficultPatternValue10; m++)
				{
					Vector3 dir7 = Tool2D.GetDir(DKCV_BaseAngle + (float)(m * 360) / currentDifficultPatternValue10);
					Boss52VerticalDrone component6 = GetVerticalLaserDrone(base.transform.position + dir7 * GetCurrentDifficultPatternValue(DKCV_DroneRadius, DKCV_UseEnhancementLevel)).GetComponent<Boss52VerticalDrone>();
					BigDouble damage8 = 10.0;
					float dKCV_LaserDamageRadius = DKCV_LaserDamageRadius;
					float currentDifficultPatternValue11 = GetCurrentDifficultPatternValue(DKCV_DroneMoveSpeed, DKCV_UseEnhancementLevel);
					float dKCV_DroneHeightShiftDuration = DKCV_DroneHeightShiftDuration;
					component6.InitDroneData(damage8, dKCV_LaserDamageRadius, 6f, currentDifficultPatternValue11, dir7, 1.5f, 0f, default(BigDouble), 0f, 0.3f, dKCV_DroneHeightShiftDuration, autoEndRecycle: true, VerticalLaserDroneMotion.DKCV_Move);
					component6.DKCV_InitData(DKCV_DroneDelayMoveDuration, DKCV_DroneMotionLerpDuration);
				}
				DKCV_BaseAngle += DKCV_RotateAngleSpeed;
			}
			break;
		}
		case Boss52SkillType.DashSunH:
			if (onTargetDashPoint)
			{
				onTargetDashPoint = false;
				int num2 = (int)GetCurrentDifficultPatternValue(DSH_DroneCount, DSH_UseEnhancementLevel);
				Vector3 toPlayerDirection = GetToPlayerDirection();
				for (int j = 0; j < num2; j++)
				{
					Boss52HorizontalDrone component2 = GetHorizontalLaserDrone(base.transform.position).GetComponent<Boss52HorizontalDrone>();
					Vector3 dir2 = Tool2D.GetDir(toPlayerDirection, 360f / (float)num2 * (float)j);
					float currentDifficultPatternValue2 = GetCurrentDifficultPatternValue(DSH_DroneWidth, DSH_UseEnhancementLevel);
					BigDouble damage2 = 10.0;
					float delayLaserTimer = GetCurrentDifficultPatternValue(DSH_DroneDelayShootTime, DSH_UseEnhancementLevel) + GetCurrentDifficultPatternValue(DSH_DroneBonusDelayShootTimePerWave, DSH_UseEnhancementLevel) * (float)DSH_WaveCount;
					Vector3 initialMoveDirection = dir2;
					component2.InitDroneData(0.1f, 30f, currentDifficultPatternValue2, damage2, dir2, delayLaserTimer, 0.1f, 0.5f, 0f, 0f, null, default(Vector3), 4f, 0f, 0.8f, initialMoveDirection);
				}
				DSH_WaveCount++;
				if (dashTargetPoints.Count <= 0)
				{
					EndCurrentCastingSkill();
				}
			}
			break;
		case Boss52SkillType.DashBurstV:
		{
			if (!onTargetDashPoint)
			{
				break;
			}
			onTargetDashPoint = false;
			float currentDifficultPatternValue17 = GetCurrentDifficultPatternValue(DBV_DroneCount, DBV_UseEnhancementLevel);
			float currentDifficultPatternValue18 = GetCurrentDifficultPatternValue(DBV_RingCount, DBV_UseEnhancementLevel);
			Vector3 oldDir = GetToPlayerDirection();
			float num11 = 360f / currentDifficultPatternValue17;
			for (int num12 = 0; (float)num12 < currentDifficultPatternValue18; num12++)
			{
				for (int num13 = 0; (float)num13 < currentDifficultPatternValue17; num13++)
				{
					Vector3 dir11 = Tool2D.GetDir(oldDir, (float)num13 * num11);
					Boss52VerticalDrone component11 = GetVerticalLaserDrone(base.transform.position + dir11 * DBV_RingSpace).GetComponent<Boss52VerticalDrone>();
					BigDouble damage12 = 10.0;
					float currentDifficultPatternValue19 = GetCurrentDifficultPatternValue(DBV_BaseSpeed, DBV_UseEnhancementLevel);
					float dKCV_DroneHeightShiftDuration = DBV_HeightShiftDuration;
					component11.InitDroneData(damage12, 0.1f, 6f, currentDifficultPatternValue19, dir11, 1.5f, 0f, default(BigDouble), 0f, 0.3f, dKCV_DroneHeightShiftDuration, autoEndRecycle: true, VerticalLaserDroneMotion.DBV_Move);
					component11.DBV_InitData(GetCurrentDifficultPatternValue(DBV_InitialBonusSpeedPerRing, DBV_UseEnhancementLevel) * (float)num12, DBV_BonusSpeedDecayDuration, DBV_DroneDelayMoveDuration, DBV_DroneMotionLerpDuration);
				}
				oldDir = Tool2D.GetDir(oldDir, num11 / 2f);
			}
			if (dashTargetPoints.Count <= 0)
			{
				EndCurrentCastingSkill();
			}
			break;
		}
		case Boss52SkillType.CornerDashSectorV:
		{
			if (CDSV_DelayCastTimer >= 0f)
			{
				CDSV_DelayCastTimer -= Time.deltaTime;
				break;
			}
			if (currentSkillCastingTimer >= CDSV_SkillDuration)
			{
				EndCurrentCastingSkill();
				break;
			}
			CDSV_HorizontalDroneCurrentAngle -= GetCurrentDifficultPatternValue(CDSV_HorizontalDroneAngleSpeed, CDSV_UseEnhancementLevel) * Time.deltaTime;
			CDSV_HorizontalCastTimer += Time.deltaTime;
			if (CDSV_HorizontalCastTimer <= GetCurrentDifficultPatternValue(CDSV_HorizontalCastDuration, CDSV_UseEnhancementLevel))
			{
				CDSV_HorizontalDroneSpawnTimer += Time.deltaTime;
				if (CDSV_HorizontalDroneSpawnTimer >= GetCurrentDifficultPatternValue(CDSV_HorizontalDroneSpawnInterval, CDSV_UseEnhancementLevel))
				{
					CDSV_HorizontalDroneSpawnTimer -= GetCurrentDifficultPatternValue(CDSV_HorizontalDroneSpawnInterval, CDSV_UseEnhancementLevel);
					Boss52HorizontalDrone component3 = GetHorizontalLaserDrone(base.transform.position).GetComponent<Boss52HorizontalDrone>();
					Vector3 dir3 = Tool2D.GetDir(GetCornerToCenterDirection(), CDSV_HorizontalDroneCurrentAngle);
					float currentDifficultPatternValue3 = GetCurrentDifficultPatternValue(DSH_DroneWidth, CDSV_UseEnhancementLevel);
					BigDouble damage3 = 10.0;
					Vector3 initialDir2 = dir3;
					float delayLaserTimer2 = GetCurrentDifficultPatternValue(DSH_DroneDelayShootTime, CDSV_UseEnhancementLevel) + GetCurrentDifficultPatternValue(DSH_DroneBonusDelayShootTimePerWave, CDSV_UseEnhancementLevel) * (float)DSH_WaveCount;
					Vector3 initialMoveDirection = dir3;
					component3.InitDroneData(0.1f, 40f, currentDifficultPatternValue3, damage3, initialDir2, delayLaserTimer2, 0.1f, 0.5f, 0f, 0f, null, default(Vector3), 6f, 2f, 1f, initialMoveDirection, 0.1f, 0.15f, disableChargeSE: true);
					Boss52HorizontalDrone component4 = GetHorizontalLaserDrone(base.transform.position).GetComponent<Boss52HorizontalDrone>();
					dir3 = Tool2D.GetDir(GetCornerToCenterDirection(), 0f - CDSV_HorizontalDroneCurrentAngle);
					float currentDifficultPatternValue4 = GetCurrentDifficultPatternValue(DSH_DroneWidth, CDSV_UseEnhancementLevel);
					BigDouble damage4 = 10.0;
					Vector3 initialDir3 = dir3;
					float delayLaserTimer3 = GetCurrentDifficultPatternValue(DSH_DroneDelayShootTime, CDSV_UseEnhancementLevel) + GetCurrentDifficultPatternValue(DSH_DroneBonusDelayShootTimePerWave, CDSV_UseEnhancementLevel) * (float)DSH_WaveCount;
					initialMoveDirection = dir3;
					component4.InitDroneData(0.1f, 40f, currentDifficultPatternValue4, damage4, initialDir3, delayLaserTimer3, 0.1f, 0.5f, 0f, 0f, null, default(Vector3), 6f, 2f, 1f, initialMoveDirection, 0.1f, 0.15f, disableChargeSE: true);
				}
			}
			if (CDSV_CurrentAngle >= CDSV_MaxShiftAngle)
			{
				CDSV_IncreaseShootAngle = false;
			}
			else if (CDSV_CurrentAngle <= 0f - CDSV_MaxShiftAngle)
			{
				CDSV_IncreaseShootAngle = true;
			}
			CDSV_ShootTimer += Time.deltaTime;
			float currentDifficultPatternValue5 = GetCurrentDifficultPatternValue(CDSV_ShootInterval, CDSV_UseEnhancementLevel);
			if (CDSV_ShootTimer >= currentDifficultPatternValue5)
			{
				CDSV_ShootTimer -= currentDifficultPatternValue5;
				Vector3 dir4 = Tool2D.GetDir(GetCornerToCenterDirection(), CDSV_CurrentAngle);
				GetVerticalLaserDrone(base.transform.position).GetComponent<Boss52VerticalDrone>().InitDroneData(10.0, 0.1f, 8f, GetCurrentDifficultPatternValue(CDSV_DroneSpeed, CDSV_UseEnhancementLevel), dir4, 1.5f, groundDamageAreaDamage: 10.0, groundDamageAreaExistTimer: GetCurrentDifficultPatternValue(CDSV_TrailDuration, CDSV_UseEnhancementLevel), groundDamageAreaRange: 0.1f, initialHeight: 2.5f, initialHeightShiftTime: 0.3f);
				dir4 = Tool2D.GetDir(GetCornerToCenterDirection(), 0f - CDSV_CurrentAngle);
				GetVerticalLaserDrone(base.transform.position).GetComponent<Boss52VerticalDrone>().InitDroneData(10.0, 0.1f, 8f, GetCurrentDifficultPatternValue(CDSV_DroneSpeed, CDSV_UseEnhancementLevel), dir4, 1.5f, groundDamageAreaDamage: 10.0, groundDamageAreaExistTimer: GetCurrentDifficultPatternValue(CDSV_TrailDuration, CDSV_UseEnhancementLevel), groundDamageAreaRange: 0.1f, initialHeight: 2.5f, initialHeightShiftTime: 0.3f);
			}
			CDSV_CurrentAngle += GetCurrentDifficultPatternValue(CDSV_AngleMoveSpeed, CDSV_UseEnhancementLevel) * Time.deltaTime * (CDSV_IncreaseShootAngle ? 1f : (-1f));
			break;
		}
		case Boss52SkillType.CornerDashWallHLerpV:
			RCV_HorizontalShootTimer += Time.deltaTime;
			if (RCV_HorizontalShootTimer >= GetCurrentDifficultPatternValue(RCV_HorizontalShootInterval, CDWHLV_UseEnhancementLevel))
			{
				RCV_HorizontalShootTimer -= GetCurrentDifficultPatternValue(RCV_HorizontalShootInterval, CDWHLV_UseEnhancementLevel);
				Vector3 cornerToCenterDirection2 = GetCornerToCenterDirection();
				Vector3 dir18 = Tool2D.GetDir(cornerToCenterDirection2, 45f);
				Boss52HorizontalDrone component21 = GetHorizontalLaserDrone(GetRoomCornerPoint(currentTargetCornerType) + dir18 * RCV_HorizontalToCenterDistance - cornerToCenterDirection2 * 2.5f).GetComponent<Boss52HorizontalDrone>();
				float currentDifficultPatternValue36 = GetCurrentDifficultPatternValue(RVSH_HorizontalDroneWidth, CDWHLV_UseEnhancementLevel);
				BigDouble damage22 = 10.0;
				float currentDifficultPatternValue37 = GetCurrentDifficultPatternValue(RCV_HorizontalDelayShootDuration, CDWHLV_UseEnhancementLevel);
				Vector3 initialMoveDirection = cornerToCenterDirection2;
				component21.InitDroneData(0.1f, 40f, currentDifficultPatternValue36, damage22, cornerToCenterDirection2, currentDifficultPatternValue37, 0.1f, 0.5f, 0f, 0f, null, default(Vector3), 0f, 0f, 0.8f, initialMoveDirection, 0.1f, 0.2f, disableChargeSE: true);
				dir18 = Tool2D.GetDir(cornerToCenterDirection2, -45f);
				Boss52HorizontalDrone component22 = GetHorizontalLaserDrone(GetRoomCornerPoint(currentTargetCornerType) + dir18 * RCV_HorizontalToCenterDistance - cornerToCenterDirection2 * 2.5f).GetComponent<Boss52HorizontalDrone>();
				float currentDifficultPatternValue38 = GetCurrentDifficultPatternValue(RVSH_HorizontalDroneWidth, CDWHLV_UseEnhancementLevel);
				BigDouble damage23 = 10.0;
				float currentDifficultPatternValue39 = GetCurrentDifficultPatternValue(RCV_HorizontalDelayShootDuration, CDWHLV_UseEnhancementLevel);
				initialMoveDirection = cornerToCenterDirection2;
				component22.InitDroneData(0.1f, 40f, currentDifficultPatternValue38, damage23, cornerToCenterDirection2, currentDifficultPatternValue39, 0.1f, 0.5f, 0f, 0f, null, default(Vector3), 0f, 0f, 0.8f, initialMoveDirection, 0.1f, 0.2f, disableChargeSE: true);
			}
			CDWHLV_VDSpawnTimer += Time.deltaTime;
			if (CDWHLV_VDSpawnTimer >= GetCurrentDifficultPatternValue(CDWHLV_VDSpawnInterval, CDWHLV_UseEnhancementLevel) && currentSkillCastingTimer + 2.4f <= GetCurrentDifficultPatternValue(CDWHLV_SkillDuration, CDWHLV_UseEnhancementLevel))
			{
				CDWHLV_VDSpawnTimer -= GetCurrentDifficultPatternValue(CDWHLV_VDSpawnInterval, CDWHLV_UseEnhancementLevel);
				int num30 = ((currentTargetCornerType == MapCornerType.LowerLeft || currentTargetCornerType == MapCornerType.UpperLeft) ? 1 : (-1));
				CDWHLV_CurrentAngle += CDWHLV_AngleMoveSpeed * (float)num30;
				int num31 = (int)GetCurrentDifficultPatternValue(CDWHLV_RingDroneCount, CDWHLV_UseEnhancementLevel);
				float num32 = 360f / (float)num31;
				for (int num33 = 0; num33 < num31; num33++)
				{
					Vector3 spawnPosition = base.transform.position + Tool2D.GetDir(CDWHLV_CurrentAngle + num32 * (float)num33) * CDWHLV_Radius;
					Boss52VerticalDrone component23 = GetVerticalLaserDrone(spawnPosition).GetComponent<Boss52VerticalDrone>();
					bool flag4 = UnityEngine.Random.Range(0f, 1f) >= 0.15f;
					component23.InitDroneData(initialDir: Tool2D.GetDir(GetCornerToCenterDirection(), UnityEngine.Random.Range(0f - GetCurrentDifficultPatternValue(CDWHLV_MaxScatter, CDWHLV_UseEnhancementLevel), flag4 ? GetCurrentDifficultPatternValue(CDWHLV_MaxScatter, CDWHLV_UseEnhancementLevel) : 0f)), damage: 10.0, damageRange: 0.1f, duration: 8f, speed: 0f, droneHeight: 1.5f, groundDamageAreaExistTimer: 0f, groundDamageAreaDamage: default(BigDouble), groundDamageAreaRange: 0f, initialHeight: 1f, initialHeightShiftTime: 0.3f, autoEndRecycle: true, motionType: VerticalLaserDroneMotion.FSTF_Move);
					component23.FSTF_InitData(GetCurrentDifficultPatternValue(CDWHLV_VDFinalSpeed, CDWHLV_UseEnhancementLevel), 1.2f, 1f);
				}
			}
			if (currentSkillCastingTimer >= GetCurrentDifficultPatternValue(CDWHLV_SkillDuration, CDWHLV_UseEnhancementLevel))
			{
				EndCurrentCastingSkill();
			}
			break;
		case Boss52SkillType.RingStarVAndWebH:
		{
			if ((SVWH_VShootTimer > 2f && SVWH_VDronesList.Count > 0 && Tool2D.IgnoreZDistance(base.transform.position, SVWH_VDronesList[0].transform.position) <= 0.5f) || SVWH_VShootTimer > 9f)
			{
				foreach (Boss52VerticalDrone sVWH_VDrones in SVWH_VDronesList)
				{
					sVWH_VDrones.EndDroneAction();
				}
				EndCurrentCastingSkill();
			}
			SVWH_VShootTimer += Time.deltaTime;
			int num14 = (int)GetCurrentDifficultPatternValue(SVWH_VDroneShootCount, SVWH_UseEnhancementLevel);
			float num15 = 360f / (float)num14;
			Vector3 dir12 = Tool2D.GetDir(GetToPlayerDirection(), num15 / 2f * (float)((num14 % 2 == 0) ? 1 : 0));
			if (SVWH_ReadyToShootNewWave && SVWH_VShootTimer >= 0f)
			{
				SVWH_ReadyToShootNewWave = false;
				for (int num16 = 0; num16 < num14; num16++)
				{
					Vector3 vector3 = Tool2D.GetDir(dir12, num15 * (float)num16).IgnoreZ();
					Boss52VerticalDrone component12 = GetVerticalLaserDrone(base.transform.position).GetComponent<Boss52VerticalDrone>();
					component12.InitDroneData(10.0, 0.1f, 360f / GetCurrentDifficultPatternValue(SVWH_VAngleSpeed, SVWH_UseEnhancementLevel), GetCurrentDifficultPatternValue(SVWH_VMoveSpeed, SVWH_UseEnhancementLevel), vector3, 1.5f, groundDamageAreaDamage: 10.0, groundDamageAreaExistTimer: GetCurrentDifficultPatternValue(SVWH_VTrailDuration, SVWH_UseEnhancementLevel), groundDamageAreaRange: 0.2f, initialHeight: 0.5f, initialHeightShiftTime: 0.1f, autoEndRecycle: true, motionType: VerticalLaserDroneMotion.SVWH_Rotate);
					component12.SVWH_InitData(GetCurrentDifficultPatternValue(SVWH_VAngleSpeed, SVWH_UseEnhancementLevel) * (float)(SVWH_IsClockWiseRotate ? 1 : (-1)));
					SVWH_VDronesList.Add(component12);
				}
			}
			SVWH_HShootTimer += Time.deltaTime;
			if (SVWH_HShootTimer >= GetCurrentDifficultPatternValue(SVWH_HShootInterval, SVWH_UseEnhancementLevel) && SVWH_VDronesList.Count > 0)
			{
				SVWH_HShootTimer -= GetCurrentDifficultPatternValue(SVWH_HShootInterval, SVWH_UseEnhancementLevel);
				for (int num17 = 0; num17 < SVWH_VDronesList.Count; num17++)
				{
					Boss52VerticalDrone boss52VerticalDrone = SVWH_VDronesList[num17];
					GetHorizontalLaserDrone(boss52VerticalDrone.transform.position.IgnoreZ()).GetComponent<Boss52HorizontalDrone>().InitDroneData(0.2f, 40f, GetCurrentDifficultPatternValue(SVWH_HDroneWidth, SVWH_UseEnhancementLevel), 10.0, (SVWH_GetNextDronePosition(num17, SVWH_HDroneNextLockIndex * (SVWH_IsClockWiseRotate ? 1 : (-1))) - boss52VerticalDrone.transform.position.IgnoreZ()).IgnoreZ().normalized, GetCurrentDifficultPatternValue(SVWH_HDroneShootDelayDuration, SVWH_UseEnhancementLevel));
				}
			}
			break;
		}
		case Boss52SkillType.InnerRingV:
			if ((float)IRV_WaveCounter >= GetCurrentDifficultPatternValue(IRV_WaveCount, IRV_UseEnhancementLevel))
			{
				EndCurrentCastingSkill();
				break;
			}
			if (!IRV_IsLockPoint)
			{
				IRV_IsLockPoint = true;
				Vector3 playerPoint = PlayerMgr.Inst.PlayerPoint;
				if (Mathf.Abs(playerPoint.x - LevelMgr.Inst.CurrentRoomCtrller.CenterPoint.x) >= (float)LevelMgr.Inst.CurrentRoomCtrller.roomCfg.theme8Width / 2f - IRV_CenterPointMinWidth)
				{
					if (playerPoint.x <= LevelMgr.Inst.CurrentRoomCtrller.CenterPoint.x)
					{
						playerPoint.x = LevelMgr.Inst.CurrentRoomCtrller.CenterPoint.x - (float)LevelMgr.Inst.CurrentRoomCtrller.roomCfg.theme8Width / 2f + IRV_CenterPointMinWidth;
					}
					else
					{
						playerPoint.x = LevelMgr.Inst.CurrentRoomCtrller.CenterPoint.x + (float)LevelMgr.Inst.CurrentRoomCtrller.roomCfg.theme8Width / 2f - IRV_CenterPointMinWidth;
					}
				}
				if (Mathf.Abs(playerPoint.y - LevelMgr.Inst.CurrentRoomCtrller.CenterPoint.y) >= (float)LevelMgr.Inst.CurrentRoomCtrller.roomCfg.theme8Height / 2f - IRV_CenterPointMinWidth)
				{
					if (playerPoint.y <= LevelMgr.Inst.CurrentRoomCtrller.CenterPoint.y)
					{
						playerPoint.y = LevelMgr.Inst.CurrentRoomCtrller.CenterPoint.y - (float)LevelMgr.Inst.CurrentRoomCtrller.roomCfg.theme8Height / 2f + IRV_CenterPointMinWidth;
					}
					else
					{
						playerPoint.x = LevelMgr.Inst.CurrentRoomCtrller.CenterPoint.y + (float)LevelMgr.Inst.CurrentRoomCtrller.roomCfg.theme8Height / 2f - IRV_CenterPointMinWidth;
					}
				}
				IRV_CenterPoint = playerPoint;
				SpawnAlertMark(IRV_CenterPoint, GetCurrentDifficultPatternValue(IRV_OneWaveDuration, IRV_UseEnhancementLevel) + 1f);
			}
			IRV_ShootTimer += Time.deltaTime;
			IRV_WaveShootRemainTimer -= Time.deltaTime;
			IRV_CurrentBaseAngle += GetCurrentDifficultPatternValue(IRV_AngleMoveSpeed, IRV_UseEnhancementLevel) * Time.deltaTime * (float)(IRV_IsClockWise ? 1 : (-1));
			if (IRV_ShootTimer >= GetCurrentDifficultPatternValue(IRV_DroneShootInterval, IRV_UseEnhancementLevel) && IRV_WaveShootRemainTimer > 0f)
			{
				IRV_ShootTimer -= GetCurrentDifficultPatternValue(IRV_DroneShootInterval, IRV_UseEnhancementLevel);
				float num = 360f / GetCurrentDifficultPatternValue(IRV_RingDroneCount, IRV_UseEnhancementLevel);
				for (int i = 0; (float)i < GetCurrentDifficultPatternValue(IRV_RingDroneCount, IRV_UseEnhancementLevel); i++)
				{
					Vector3 dir = Tool2D.GetDir(IRV_CurrentBaseAngle + num * (float)i);
					Vector3 vector = IRV_CenterPoint + dir * GetCurrentDifficultPatternValue(IRV_RingRadius, IRV_UseEnhancementLevel);
					Vector3 vector2 = Tool2D.IgnoreZV2ToV1(IRV_CenterPoint, vector);
					Boss52VerticalDrone component = GetVerticalLaserDrone(vector).GetComponent<Boss52VerticalDrone>();
					component.InitDroneData(10.0, 0.1f, GetCurrentDifficultPatternValue(IRV_DroneDuration, IRV_UseEnhancementLevel), 0f, vector2, 1.5f, groundDamageAreaDamage: 10.0, groundDamageAreaExistTimer: GetCurrentDifficultPatternValue(IRV_TrailDuration, IRV_UseEnhancementLevel), groundDamageAreaRange: 0.1f, initialHeight: 0.5f, initialHeightShiftTime: 0.1f, autoEndRecycle: true, motionType: VerticalLaserDroneMotion.FSTF_Move);
					component.FSTF_InitData(GetCurrentDifficultPatternValue(IRV_MoveSpeed, IRV_UseEnhancementLevel), IRV_DroneDelayMoveDuration, IRV_DroneLerpDuration);
				}
			}
			IRV_WaveTimer += Time.deltaTime;
			if (IRV_WaveTimer >= GetCurrentDifficultPatternValue(IRV_WaveInterval, IRV_UseEnhancementLevel))
			{
				IRV_IsLockPoint = false;
				IRV_WaveTimer = 0f;
				IRV_WaveShootRemainTimer = GetCurrentDifficultPatternValue(IRV_OneWaveDuration, IRV_UseEnhancementLevel);
				IRV_ShootTimer = 0f;
				IRV_WaveCounter++;
				IRV_IsClockWise = !IRV_IsClockWise;
			}
			break;
		case Boss52SkillType.None:
			break;
		}
	}

	private void CastTargetSkill(Boss52SkillType targetSkill)
	{
		currentCastingSkill = targetSkill;
		switch (targetSkill)
		{
		case Boss52SkillType.RingVAndSunH:
		case Boss52SkillType.CrossVAndSectorH:
			skillDelayCastTimer = 0f;
			base.Anima.SetTrigger(Praise);
			base.SAnima.AnimationState.SetAnimation(0, "Praise_Start", loop: false);
			break;
		case Boss52SkillType.RotateRingsVAndLockH:
			skillDelayCastTimer = 0.8f;
			base.Anima.SetTrigger(Praise);
			base.SAnima.AnimationState.SetAnimation(0, "Praise_Start", loop: false);
			break;
		case Boss52SkillType.RingRotateV:
			RRV_CastingTimer = GetCurrentDifficultPatternValue(RRV_ShootInterval, RRV_UseEnhancementLevel);
			skillDelayCastTimer = 0.5f;
			isDisableUpdateBossAndPlayer = true;
			idleDelayMoveTimer = 1.8f;
			base.Anima.SetTrigger(PointTarget);
			base.SAnima.AnimationState.SetAnimation(0, "PointTarget", loop: false);
			break;
		case Boss52SkillType.RotateCrossRingsV:
			base.Anima.SetTrigger(Praise);
			base.SAnima.AnimationState.SetAnimation(0, "Praise_Start", loop: false);
			break;
		case Boss52SkillType.SpeedLerpV:
			base.Anima.SetTrigger(Praise);
			base.SAnima.AnimationState.SetAnimation(0, "Praise_Start", loop: false);
			skillDelayCastTimer = 0.8f;
			SLV_BaseAngle = UnityEngine.Random.Range(0, 360);
			break;
		case Boss52SkillType.MatrixV:
			StartCoroutine(WellVerticalLaser(currentTargetCornerType, WV_DelayCastTime));
			break;
		case Boss52SkillType.ThreeCrossBarScanV:
			StartCoroutine(WellSlideVerticalLaser(currentTargetCornerType, TCBSV_DelayCastTime));
			break;
		case Boss52SkillType.RotateChaseV:
			RCV_HorizontalToCenterDistance = GetCurrentDifficultPatternValue(RCV_HorizontalInitialDistance, RCV_UseEnhancementLevel);
			DOTween.To(() => RCV_HorizontalToCenterDistance, delegate(float x)
			{
				RCV_HorizontalToCenterDistance = x;
			}, GetCurrentDifficultPatternValue(RCV_HorizontalTargetToCenterDistance, RCV_UseEnhancementLevel), RCV_HorizontalLerpDuration).SetEase(Ease.OutQuad);
			break;
		case Boss52SkillType.DashKeepCastV:
			DKCV_CastTimer = 0f;
			DKCV_IsCenterCast = forceCastGeneralSkill;
			break;
		case Boss52SkillType.DashSunH:
			DSH_WaveCount = 0;
			break;
		case Boss52SkillType.CornerDashSectorV:
			CDSV_CurrentAngle = CDSV_MaxShiftAngle + UnityEngine.Random.Range(-10f, 10f);
			CDSV_IncreaseShootAngle = false;
			CDSV_ShootTimer = 0f;
			CDSV_HorizontalDroneSpawnTimer = 0f;
			CDSV_HorizontalDroneCurrentAngle = CDSV_HorizontalDroneInitialAngle;
			CDSV_HorizontalCastTimer = 0f;
			CDSV_DelayCastTimer = CDSV_DelayCastTime;
			break;
		case Boss52SkillType.CornerDashWallHLerpV:
			CDWHLV_CurrentAngle = 0f;
			CDWHLV_VDSpawnTimer = 0f;
			RCV_HorizontalToCenterDistance = GetCurrentDifficultPatternValue(RCV_HorizontalInitialDistance, CDWHLV_UseEnhancementLevel);
			DOTween.To(() => RCV_HorizontalToCenterDistance, delegate(float x)
			{
				RCV_HorizontalToCenterDistance = x;
			}, GetCurrentDifficultPatternValue(RCV_HorizontalTargetToCenterDistance, CDWHLV_UseEnhancementLevel), RCV_HorizontalLerpDuration).SetEase(Ease.OutQuad);
			break;
		case Boss52SkillType.RingStarVAndWebH:
			skillDelayCastTimer = 0.3f;
			base.Anima.SetTrigger(Praise);
			base.SAnima.AnimationState.SetAnimation(0, "Praise_Start", loop: false);
			SVWH_VShootTimer = -0.5f;
			SVWH_HShootTimer = 0f;
			SVWH_VDronesList.Clear();
			SVWH_IsClockWiseRotate = !SVWH_IsClockWiseRotate;
			SVWH_ReadyToShootNewWave = true;
			break;
		case Boss52SkillType.InnerRingV:
			skillDelayCastTimer = 0.5f;
			IRV_ShootTimer = 0f;
			IRV_CenterPoint = PlayerMgr.Inst.PlayerPoint;
			IRV_IsClockWise = UnityEngine.Random.Range(0f, 1f) >= 0.5f;
			IRV_IsLockPoint = false;
			IRV_WaveTimer = 0f;
			IRV_WaveShootRemainTimer = GetCurrentDifficultPatternValue(IRV_OneWaveDuration, IRV_UseEnhancementLevel);
			IRV_WaveCounter = 0;
			base.Anima.SetTrigger(PointTarget);
			base.SAnima.AnimationState.SetAnimation(0, "PointTarget", loop: false);
			idleDelayMoveTimer = 2.8f;
			isDisableUpdateBossAndPlayer = true;
			break;
		case Boss52SkillType.None:
		case Boss52SkillType.DashWideH:
		case Boss52SkillType.DashBurstV:
			break;
		}
	}

	private void EndCurrentCastingSkill()
	{
		if (currentCastingSkill != 0)
		{
			currentSkillCastingTimer = 0f;
			Boss52SkillType boss52SkillType = currentCastingSkill;
			currentCastingSkill = Boss52SkillType.None;
			base.Anima.SetTrigger(PraiseEnd);
			base.SAnima.AnimationState.SetAnimation(0, "Praise_End", loop: false);
			switch (boss52SkillType)
			{
			case Boss52SkillType.RingVAndSunH:
				RVSH_ShootTimer = 0f;
				RVSH_ShootCounter = 0;
				MoveEnterState(Boss52MoveState.Idle);
				break;
			case Boss52SkillType.MatrixV:
				MoveEnterState(Boss52MoveState.Idle);
				break;
			case Boss52SkillType.CrossVAndSectorH:
				CVRH_HorizontalDroneShootTimer = 0f;
				CVRH_ShootTimer = GetCurrentDifficultPatternValue(CVRH_ShootInterval, CVRH_UseEnhancementLevel) - 0.3f;
				CVRH_ShootVerticalDrone = false;
				MoveEnterState(Boss52MoveState.Idle);
				break;
			case Boss52SkillType.RingRotateV:
				RRV_CastingTimer = 0f;
				RRV_CurrentShootCounter = 0;
				MoveEnterState(Boss52MoveState.Idle);
				isDisableUpdateBossAndPlayer = false;
				idleDelayMoveTimer = 1.2f;
				break;
			case Boss52SkillType.ThreeCrossBarScanV:
				MoveEnterState(Boss52MoveState.Idle);
				break;
			case Boss52SkillType.SpeedLerpV:
				SLV_ShootTimer = 0f;
				SLV_WaveCount = 0;
				SLV_ShootCount = 0;
				MoveEnterState(Boss52MoveState.Idle);
				break;
			case Boss52SkillType.RotateChaseV:
				RCV_IsCastFinish = false;
				CastDashToPlayerCornerSkill2();
				break;
			case Boss52SkillType.RotateCrossRingsV:
				RCRV_IsCastFinish = false;
				MoveEnterState(Boss52MoveState.Idle);
				break;
			case Boss52SkillType.RotateRingsVAndLockH:
				RRVLH_IsCastFinish = false;
				RRVLH_IsClockWiseRotate = !RRVLH_IsClockWiseRotate;
				RRVLH_HorizontalDroneSpawnTimer = -0.5f;
				MoveEnterState(Boss52MoveState.Idle);
				break;
			case Boss52SkillType.CornerDashSectorV:
			case Boss52SkillType.CornerDashWallHLerpV:
				CastDashToPlayerCornerSkill2();
				break;
			case Boss52SkillType.RingStarVAndWebH:
				MoveEnterState(Boss52MoveState.Idle);
				break;
			case Boss52SkillType.InnerRingV:
				MoveEnterState(Boss52MoveState.Idle);
				isDisableUpdateBossAndPlayer = false;
				idleDelayMoveTimer = 2.2f;
				break;
			case Boss52SkillType.None:
			case Boss52SkillType.DashWideH:
			case Boss52SkillType.DashKeepCastV:
			case Boss52SkillType.DashSunH:
			case Boss52SkillType.DashBurstV:
				break;
			}
		}
	}

	public Vector3 SVWH_GetNextDronePosition(int index, int jumpCount = 1)
	{
		if (SVWH_VDronesList.Count <= 0)
		{
			return Vector3.zero;
		}
		int num = index + jumpCount;
		if (num >= SVWH_VDronesList.Count)
		{
			num -= SVWH_VDronesList.Count;
		}
		if (num < 0)
		{
			num += SVWH_VDronesList.Count;
		}
		return SVWH_VDronesList[num].gameObject.transform.position;
	}

	public Vector3 GetToPlayerDirection()
	{
		return (PlayerMgr.Inst.PlayerPointIgnoreZ - Tool2D.IgnoreZPoint(base.transform.position)).normalized;
	}

	public float GetToPlayerDistance()
	{
		return Tool2D.IgnoreZDistance(base.transform.position, PlayerMgr.Inst.PlayerPoint);
	}

	private GameObject GetVerticalLaserDrone(Vector3 spawnPosition)
	{
		return ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss52_VerticalLaserDrone", spawnPosition);
	}

	private void SpawnAlertMark(Vector3 spawnPosition, float markDuration)
	{
		SEMgr.Inst.boss52MarkPoint.PlaySE();
		ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss52_LockAlert", spawnPosition, markDuration);
	}

	private GameObject GetHorizontalLaserDrone(Vector3 spawnPosition)
	{
		return ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss52_HorizontalLaserDrone", spawnPosition);
	}

	private IEnumerator RRV_RingVerticalLaser(int spawnCount, float waitTime, float speed, Vector3 startPoint)
	{
		yield return new WaitForSeconds(waitTime);
		for (int i = 0; i < spawnCount; i++)
		{
			Vector3 dir = Tool2D.GetDir(currentAngle + (float)i * 360f / (float)spawnCount);
			ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss52_VerticalLaserDrone", startPoint + dir * 0.1f).GetComponent<Boss52VerticalDrone>().InitDroneData(10.0, 0.2f, 10f, speed, dir, 2.5f, 0f, default(BigDouble), 0f, 0.2f, 0f);
		}
	}

	private MapCornerType GetRandomCorner()
	{
		List<MapCornerType> list = new List<MapCornerType>
		{
			MapCornerType.UpperLeft,
			MapCornerType.UpperRight,
			MapCornerType.LowerLeft,
			MapCornerType.LowerRight
		};
		return list[UnityEngine.Random.Range(0, list.Count)];
	}

	private IEnumerator WellVerticalLaser(MapCornerType type, float castDelayTimer)
	{
		yield return new WaitForSeconds(castDelayTimer);
		Vector3 startPos = GetRoomCornerPoint(type);
		float blockWidth = GetCurrentDifficultPatternValue(WV_BlockWidth, WV_UseEnhancementLevel);
		float firstLaserShift = UnityEngine.Random.Range(0f, blockWidth);
		float horizontalLaserDuration = (float)LevelMgr.Inst.CurrentRoomCtrller.roomCfg.theme8Width / GetCurrentDifficultPatternValue(WV_DroneSpeed, WV_UseEnhancementLevel) + WV_DroneInitialHightShiftDuration + 0.5f;
		float verticalLaserDuration = (float)LevelMgr.Inst.CurrentRoomCtrller.roomCfg.theme8Height / GetCurrentDifficultPatternValue(WV_DroneSpeed, WV_UseEnhancementLevel) + WV_DroneInitialHightShiftDuration + 0.5f;
		int horizontalSpawnCount = Mathf.CeilToInt(((float)LevelMgr.Inst.CurrentRoomCtrller.roomCfg.theme8Height - firstLaserShift) / blockWidth);
		int verticalSpawnCount = Mathf.CeilToInt(((float)LevelMgr.Inst.CurrentRoomCtrller.roomCfg.theme8Width - firstLaserShift) / blockWidth);
		float groundAreaExistDuration = GetCurrentDifficultPatternValue(WV_DroneGroundAreaExistDuration, WV_UseEnhancementLevel);
		float droneSpeed = GetCurrentDifficultPatternValue(WV_DroneSpeed, WV_UseEnhancementLevel);
		float droneInitialshiftDis = droneSpeed * WV_DroneInitialHightShiftDuration;
		int verticalShootPointMoveDir = 1;
		int horizontalShootPointMoveDir = 1;
		int verticalLaserDir = 1;
		int horizontalLaserDir = 1;
		MapCornerType mapCornerType = type;
		if (mapCornerType == MapCornerType.UpperLeft || mapCornerType == MapCornerType.UpperRight)
		{
			verticalLaserDir = -1;
		}
		mapCornerType = type;
		if (mapCornerType == MapCornerType.UpperRight || mapCornerType == MapCornerType.LowerRight)
		{
			horizontalLaserDir = -1;
		}
		mapCornerType = type;
		if (mapCornerType == MapCornerType.UpperRight || mapCornerType == MapCornerType.LowerRight)
		{
			verticalShootPointMoveDir = -1;
		}
		mapCornerType = type;
		if (mapCornerType == MapCornerType.UpperLeft || mapCornerType == MapCornerType.UpperRight)
		{
			horizontalShootPointMoveDir = -1;
		}
		mapCornerType = type;
		if (mapCornerType == MapCornerType.UpperRight || mapCornerType == MapCornerType.LowerLeft)
		{
			droneInitialshiftDis *= -1f;
		}
		for (int i = 0; i < Mathf.Max(horizontalSpawnCount, verticalSpawnCount); i++)
		{
			if (i < horizontalSpawnCount)
			{
				Vector3 point = startPos + new Vector3(droneInitialshiftDis, firstLaserShift + (float)i * blockWidth, 0f) * horizontalShootPointMoveDir;
				Vector3 initialDir = new Vector3(1f, 0f, 0f) * horizontalLaserDir;
				Boss52VerticalDrone component = ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss52_VerticalLaserDrone", point).GetComponent<Boss52VerticalDrone>();
				BigDouble damage = 10.0;
				BigDouble groundDamageAreaDamage = 10.0;
				component.InitDroneData(damage, 0.2f, horizontalLaserDuration, droneSpeed, initialDir, 2.5f, groundAreaExistDuration, groundDamageAreaDamage, 0.2f, 0.2f, WV_DroneInitialHightShiftDuration);
			}
			if (i < verticalSpawnCount)
			{
				Vector3 point2 = startPos + new Vector3(firstLaserShift + (float)i * blockWidth, droneInitialshiftDis, 0f) * verticalShootPointMoveDir;
				Vector3 initialDir2 = new Vector3(0f, 1f, 0f) * verticalLaserDir;
				Boss52VerticalDrone component2 = ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss52_VerticalLaserDrone", point2).GetComponent<Boss52VerticalDrone>();
				BigDouble damage2 = 10.0;
				BigDouble groundDamageAreaDamage = 10.0;
				component2.InitDroneData(damage2, 0.2f, verticalLaserDuration, droneSpeed, initialDir2, 2.5f, groundAreaExistDuration, groundDamageAreaDamage, 0.2f, 0.2f, WV_DroneInitialHightShiftDuration);
			}
			yield return new WaitForSeconds(WV_SpawnInterval);
		}
	}

	private IEnumerator WellSlideVerticalLaser(MapCornerType type, float castDelayTimer)
	{
		yield return new WaitForSeconds(castDelayTimer);
		Vector3 roomCornerPoint = GetRoomCornerPoint(MapCornerType.LowerLeft);
		Vector3 roomCornerPoint2 = GetRoomCornerPoint(MapCornerType.UpperRight);
		float num = roomCornerPoint2.x - roomCornerPoint.x;
		float num2 = roomCornerPoint2.y - roomCornerPoint.y;
		float currentDifficultPatternValue = GetCurrentDifficultPatternValue(TCBSV_BlockWidth, TCBSV_UseEnhancementLevel);
		float currentDifficultPatternValue2 = GetCurrentDifficultPatternValue(TCBSV_DroneSpeed, TCBSV_UseEnhancementLevel);
		float currentDifficultPatternValue3 = GetCurrentDifficultPatternValue(TCBSV_SlideAngle, TCBSV_UseEnhancementLevel);
		float trailDuration = GetCurrentDifficultPatternValue(TCBSV_DroneGroundAreaExistDuration, TCBSV_UseEnhancementLevel);
		float liftTime = TCBSV_DroneInitialHightShiftDuration;
		bool flag = type == MapCornerType.LowerLeft || type == MapCornerType.UpperLeft;
		bool flag2 = type == MapCornerType.LowerLeft || type == MapCornerType.LowerRight;
		Vector3 vector = new Vector3(flag ? roomCornerPoint.x : roomCornerPoint2.x, flag2 ? roomCornerPoint.y : roomCornerPoint2.y, roomCornerPoint.z);
		Vector3 vector2 = (flag ? Vector3.right : Vector3.left);
		Vector3 vector3 = (flag2 ? Vector3.up : Vector3.down);
		Vector3 dir = Tool2D.GetDir(Vector3.right, currentDifficultPatternValue3);
		if (Mathf.Abs(dir.x) <= 0.001f || Mathf.Abs(dir.y) <= 0.001f)
		{
			yield break;
		}
		List<(float, Vector3, Vector3, float, float)> list = new List<(float, Vector3, Vector3, float, float)>();
		float num3 = currentDifficultPatternValue * 0.5f;
		float num4 = Mathf.Abs(dir.y / dir.x);
		for (int i = -1; i <= 1; i += 2)
		{
			float num5 = num4 * (float)i;
			float num6 = num5 * num;
			int num7 = Mathf.CeilToInt((Mathf.Min(0f, 0f - num6) - num3) / currentDifficultPatternValue);
			int num8 = Mathf.FloorToInt((Mathf.Max(0f, 0f - num6) + num2 - num3) / currentDifficultPatternValue);
			Vector3 normalized = (vector2 + vector3 * num5).normalized;
			float item = currentDifficultPatternValue2 / Mathf.Abs(normalized.x);
			float item2 = currentDifficultPatternValue2 / Mathf.Abs(normalized.y);
			for (int j = num7; j <= num8; j++)
			{
				float num9 = num3 + (float)j * currentDifficultPatternValue;
				float a2 = (0f - num9) / num5;
				float b2 = (num2 - num9) / num5;
				float num10 = Mathf.Max(0f, Mathf.Min(a2, b2));
				float num11 = Mathf.Min(num, Mathf.Max(a2, b2));
				if (!(num11 - num10 <= 0.001f))
				{
					float num12 = Mathf.Clamp(num9 + num5 * num10, 0f, num2);
					float num13 = Mathf.Clamp(num9 + num5 * num11, 0f, num2);
					Vector3 vector4 = vector + vector2 * num10 + vector3 * num12;
					Vector3 vector5 = vector + vector2 * num11 + vector3 * num13;
					float magnitude = (vector5 - vector4).magnitude;
					list.Add((num10 / currentDifficultPatternValue2, vector4, normalized, item, magnitude));
					if (i > 0)
					{
						list.Add((num12 / currentDifficultPatternValue2, vector4, normalized, item2, magnitude));
					}
					else
					{
						list.Add((num13 / currentDifficultPatternValue2, vector5, -normalized, item2, magnitude));
					}
				}
			}
		}
		list.Sort(((float Delay, Vector3 Entry, Vector3 Direction, float Speed, float Distance) a, (float Delay, Vector3 Entry, Vector3 Direction, float Speed, float Distance) b) => a.Delay.CompareTo(b.Delay));
		float startTime = Time.time;
		foreach (var scan in list)
		{
			while (Time.time - startTime < scan.Item1)
			{
				yield return null;
			}
			Vector3 spawnPosition = scan.Item2 - scan.Item3 * (scan.Item4 * liftTime);
			float duration = (scan.Item5 + 0.1f) / scan.Item4 + 2f * Time.maximumDeltaTime;
			GetVerticalLaserDrone(spawnPosition).GetComponent<Boss52VerticalDrone>().InitDroneData(10.0, 0.1f, duration, scan.Item4, scan.Item3, 1.5f, trailDuration, 10.0, 0.1f, 0.2f, liftTime);
		}
	}

	private Vector3 GetRoomCornerPoint(MapCornerType type)
	{
		Vector3 centerPoint = LevelMgr.Inst.CurrentRoomCtrller.CenterPoint;
		float num = LevelMgr.Inst.CurrentRoomCtrller.roomCfg.theme8Width;
		float num2 = LevelMgr.Inst.CurrentRoomCtrller.roomCfg.theme8Height;
		return type switch
		{
			MapCornerType.UpperLeft => centerPoint + new Vector3((0f - num) / 2f, num2 / 2f, 0f), 
			MapCornerType.UpperCenter => centerPoint + new Vector3(0f, num2 / 2f, 0f), 
			MapCornerType.UpperRight => centerPoint + new Vector3(num / 2f, num2 / 2f, 0f), 
			MapCornerType.MiddleLeft => centerPoint + new Vector3((0f - num) / 2f, 0f, 0f), 
			MapCornerType.MiddleCenter => centerPoint, 
			MapCornerType.MiddleRight => centerPoint + new Vector3(num / 2f, 0f, 0f), 
			MapCornerType.LowerLeft => centerPoint + new Vector3((0f - num) / 2f, (0f - num2) / 2f, 0f), 
			MapCornerType.LowerCenter => centerPoint + new Vector3(0f, (0f - num2) / 2f, 0f), 
			MapCornerType.LowerRight => centerPoint + new Vector3(num / 2f, (0f - num2) / 2f, 0f), 
			_ => centerPoint, 
		};
	}

	private float GetCurrentDifficultPatternValue(Vector2 target, bool useEnhancementLevel = true)
	{
		if (!useEnhancementLevel)
		{
			return target.x;
		}
		return target.x + (target.y - target.x) * currentDifficultLevel;
	}

	public void EmitChargeEffectParticle()
	{
		ChargeEffectParticle.Play();
	}

	public void PlayAfterChargeEffectParticle()
	{
		AfterChargeEffectParticle.Play();
		AfterChargeBodyEffectParticle.Play();
		ChargeEffectParticleHead.Play();
		AfterChargeEyeEffectParticle.Play();
	}

	public void StopAfterChargeEffectParticle()
	{
		AfterChargeEffectParticle.Stop();
		AfterChargeBodyEffectParticle.Stop();
		AfterChargeEyeEffectParticle.Stop();
	}

	public override void AnimaAction(string animaName)
	{
		switch (animaName)
		{
		case "EmitChargeEffectParticle":
			EmitChargeEffectParticle();
			break;
		case "PlayAfterChargeEffectParticle":
			PlayAfterChargeEffectParticle();
			break;
		case "StopAfterChargeEffectParticle":
			StopAfterChargeEffectParticle();
			break;
		case "EyeStartGlow":
			ChargeEffectParticleHead.Play();
			break;
		case "EyeStayGlow":
			AfterChargeEyeEffectParticle.Play();
			break;
		case "PlayBurstSE":
			SEMgr.Inst.boss52ChargeBurst.PlaySE();
			break;
		case "PlayChargeSE":
			SEMgr.Inst.boss52Charge.PlaySE();
			break;
		case "PlayDashChargeSE":
			SEMgr.Inst.boss52DashCharge.PlaySE();
			break;
		case "PlayHandChargeEffect":
			ChargeHandEffectParticle.Play();
			PointTargetChargeEffectParticle.Play();
			break;
		case "PraiseStartFinish":
			base.SAnima.AnimationState.SetAnimation(0, "Praise_Stay", loop: true);
			break;
		case "PraiseStayFinish":
			base.SAnima.AnimationState.SetAnimation(0, "Praise_End", loop: false);
			break;
		case "PraiseEndFinish":
			base.SAnima.AnimationState.SetAnimation(0, "Idle", loop: true);
			break;
		case "PointTargetEndFinish":
			base.SAnima.AnimationState.SetAnimation(0, "Idle", loop: true);
			break;
		}
	}

	private void PlayDashSE()
	{
		SEMgr.Inst.boss52Sprint.PlaySE();
	}

	public void OnCollisionEnter_Dots(StatefulCollisionEvent collision)
	{
	}

	public void OnCollisionStay_Dots(StatefulCollisionEvent collision)
	{
	}

	public void OnCollisionExit_Dots(StatefulCollisionEvent collision)
	{
	}
}
You are not using the latest version of the tool, please update.
Latest version is '11.3.0.10298' (yours is '9.0.0.7889')

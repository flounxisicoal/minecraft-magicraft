using System;
using System.Collections.Generic;
using System.Text;
using DG.Tweening;
using Spine;
using Spine.Unity;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics.Stateful;
using Unity.Transforms;
using UnityEngine;
using UnityEngine.Serialization;

public class Boss15 : UnitBase, IDotsCollisionReceiver, IDotsPhysicsReciever
{
	private enum Boss15ASWStage
	{
		None,
		BowFadeIn,
		ShootPrepare,
		Shooting,
		Phase2VolleyCharge,
		Phase2VolleyReleaseRecover,
		TeleportDelay,
		LandingDelay,
		BowFadeOut
	}

	private enum Boss15ASWArrowState
	{
		Prepared,
		Flying,
		StuckOnWall,
		FadingOut
	}

	private class ASWArrowRuntime
	{
		public Boss15Arrow Arrow;

		public Boss15ASWArrowState State = Boss15ASWArrowState.Flying;

		public bool IsSinglePreparedArrow;

		public float ScatterAngleOffset;

		public Vector3 Direction = Vector3.right;

		public float FlightTimer;

		public float WallStickTimer;

		public float WallStickDuration;

		public float DamageTimer;

		public bool FadingOut;

		public Vector3 WallHitPoint;

		public Vector3 WallHitNormal = Vector3.left;

		public readonly HashSet<Entity> FlightDamagedEntities = new HashSet<Entity>();
	}

	private struct BFSInnerBulletColumnState
	{
		public bool HasSegment;

		public int SegmentIndex;

		public int GapFirstShot;

		public int GapEndShot;

		public int EndGapFirstShot;

		public int EndGapEndShot;
	}

	private enum Boss15SubHandPose
	{
		Floating,
		Sword,
		Bow,
		Laser,
		RaisedCasting,
		SwordRelease
	}

	private enum Boss15LHBStage
	{
		None,
		Warning,
		Laser,
		WaveEndDelay
	}

	private class LHBLaserRuntime
	{
		public Vector3 Direction = Vector3.right;

		public Vector3 StartPoint;

		public Vector3 WallHitPoint;

		public float Length;

		public bool HasWallHit;

		public BoxWarningArea Warning;

		public Boss15Laser LaserEffect;

		public float RotateDirection = 1f;

		public float CurrentSignedRotateSpeed;

		public float WallBulletTimer;

		public float ExtraWallBulletTimer;

		public bool HasLaserEffectStarted;

		public bool UseIndividualRotationSpeed;

		public bool UseCustomRotation;

		public bool IsRotationStopped;

		public float TargetAngle;

		public float StopAngleToTarget;

		public bool UseExplicitStopAngle;

		public float ExplicitStopAngle;

		public float CurrentRotateSpeed;

		public float RotateAcceleration;

		public float MaxRotateSpeed;
	}

	private enum Boss15MSStage
	{
		None,
		RaisingWand,
		Casting,
		ReturningWand
	}

	private struct SBD_BladeDamagePose
	{
		public Vector3 center;

		public Vector3 direction;

		public Vector3 pivot;
	}

	public enum Boss15MoveState
	{
		Initial,
		CloseToPlayer,
		CustomMotion
	}

	public enum Boss15SkillState
	{
		Idle,
		WaitingForNextSkill,
		CastingSkill
	}

	public enum Boss15State
	{
		Phase1,
		P1ToP2,
		Phase2
	}

	public enum Boss15Skills
	{
		None = 0,
		GroundWaveHammer = 3,
		ArrowShootWallAndTeleport = 7,
		LaserHitWallAndReboundBullet = 8,
		SpellBreakerWithThrowBlade = 9,
		MeteorStrike = 10,
		ButterflyStorm = 11
	}

	public enum Boss15LHBAttackMode
	{
		None,
		DoubleLaserCenterMove,
		DoubleLaserLineCenterMove,
		DoubleLaserSplitFromPlayer,
		QuadLaserBackSweepToPlayer,
		RadialLaserCenterMove,
		QuadLaserSplitFromPlayer
	}

	[Serializable]
	public class Boss15LHBAttackPattern
	{
		public Boss15LHBAttackMode AttackMode;

		[Min(0f)]
		public float LaserDuration = 2f;

		[HideInInspector]
		[Min(0f)]
		public float Duration = 4f;

		[HideInInspector]
		[Min(0f)]
		public float WallBulletFireRate = 5f;
	}

	[Serializable]
	public class Boss15LHBDoubleLaserCenterMoveSettings
	{
		[Min(0f)]
		public float Duration = 4f;

		[Min(0f)]
		public float WallBulletFireRate = 5f;

		[Min(0f)]
		public float InitialAngleOffset = 45f;

		[Min(0f)]
		public float LaserAngleOffset = 20f;

		[Min(0f)]
		public float LaserRotateSpeed = 45f;

		[Min(0f)]
		public float LaserSlowdownTriggerAngle = 10f;

		[Min(0f)]
		public float LaserSlowdownRate = 30f;

		[Min(0f)]
		public float LaserMinRotateSpeed = 22.5f;

		[Min(0f)]
		public float CenterMoveSpeedRatio = 0.5f;

		[Min(0f)]
		public float CenterMoveStopDistance = 0.1f;
	}

	[Serializable]
	public class Boss15LHBDoubleLaserLineCenterMoveSettings
	{
		[Min(0f)]
		public float Duration = 4f;

		[Min(0f)]
		public float WallBulletFireRate = 5f;

		[Min(0f)]
		public float LaserRotateSpeed = 45f;

		[Min(0f)]
		public float LaserSlowdownTriggerAngle = 10f;

		[Min(0f)]
		public float LaserSlowdownRate = 30f;

		[Min(0f)]
		public float LaserMinRotateSpeed = 22.5f;

		[Min(0f)]
		public float CenterMoveSpeedRatio = 0.5f;

		[Min(0f)]
		public float CenterMoveStopDistance = 0.1f;
	}

	[Serializable]
	public class Boss15LHBDoubleLaserSplitFromPlayerSettings
	{
		[Min(0f)]
		public float Duration = 4f;

		[Min(0f)]
		public float WallBulletFireRate = 5f;

		[Min(0f)]
		public float LaserAngleOffset = 20f;

		[Min(0f)]
		public float LaserRotateSpeed = 45f;

		[Min(0f)]
		public float LaserSlowdownTriggerAngle = 10f;

		[Min(0f)]
		public float LaserSlowdownRate = 30f;

		[Min(0f)]
		public float LaserMinRotateSpeed = 22.5f;

		[Min(0f)]
		public float CenterMoveSpeedRatio = 0.5f;

		[Min(0f)]
		public float CenterMoveStopDistance = 0.1f;
	}

	[Serializable]
	public class Boss15LHBQuadLaserBackSweepToPlayerSettings
	{
		[Min(0f)]
		public float Duration = 4f;

		[Min(0f)]
		public float WallBulletFireRate = 5f;

		[Min(0f)]
		public float OuterStartAngleToPlayer = 135f;

		[Min(0f)]
		public float InnerStartAngleToPlayer = 150f;

		[Min(0f)]
		public float OuterStopAngleToPlayer = 45f;

		[Min(0f)]
		public float InnerStopAngleToPlayer = 20f;

		[Min(0f)]
		public float OuterInitialRotateSpeed = 10f;

		[Min(0f)]
		public float InnerInitialRotateSpeed;

		[Min(0f)]
		public float OuterRotateAcceleration = 20f;

		[Min(0f)]
		public float InnerRotateAcceleration = 30f;

		[Min(0f)]
		public float MaxRotateSpeed = 45f;

		[Min(0f)]
		public float CenterMoveSpeedRatio = 0.5f;

		[Min(0f)]
		public float CenterMoveStopDistance = 0.1f;
	}

	[Serializable]
	public class Boss15LHBRadialLaserCenterMoveSettings
	{
		[Min(0f)]
		public float Duration = 4f;

		[Min(0f)]
		public float WallBulletFireRate = 6f;

		public float InitialAngleOffset = 45f;

		[Min(1f)]
		public int LaserCount = 4;

		[Min(0f)]
		public float LaserRotateSpeed = 45f;

		[Min(0f)]
		public float LaserSlowdownTriggerAngle = 10f;

		[Min(0f)]
		public float LaserSlowdownRate = 30f;

		[Min(0f)]
		public float LaserMinRotateSpeed = 22.5f;

		[Min(0f)]
		public float CenterMoveSpeedRatio = 0.7f;

		[Min(0f)]
		public float CenterMoveStopDistance = 0.1f;
	}

	[Serializable]
	public class Boss15LHBQuadLaserSplitFromPlayerSettings
	{
		[Min(0f)]
		public float Duration = 4f;

		[Min(0f)]
		public float WallBulletFireRate = 5f;

		[Min(0f)]
		public float InnerLaserAngleOffset = 15f;

		[Min(0f)]
		public float OuterLaserAngleOffset = 30f;

		[Min(0f)]
		public float OuterInitialRotateSpeed = 50f;

		[Min(0f)]
		public float InnerInitialRotateSpeed = 25f;

		[Min(0f)]
		public float OuterRotateAcceleration = 10f;

		[Min(0f)]
		public float InnerRotateAcceleration = 30f;

		[Min(0f)]
		public float OuterMaxRotateSpeed = 70f;

		[Min(0f)]
		public float InnerMaxRotateSpeed = 90f;

		[Min(0f)]
		public float CenterMoveSpeedRatio = 0.5f;

		[Min(0f)]
		public float CenterMoveStopDistance = 0.1f;
	}

	private enum Boss15SBDStage
	{
		None,
		Charge,
		SlashStop,
		SlashGap,
		ThrowBladeHold,
		ThrowBladeSpin,
		ThrowBladeReleaseWait,
		ThrowBladeFlying,
		ThrowBladeWallHold,
		ThrowBladeReturn,
		ThrowBladeFadeOut,
		EndDelay,
		ThrowBladeCatch
	}

	private enum Boss15GWHStage
	{
		None,
		Intro,
		Warning,
		WaveInterval,
		EndDelay
	}

	private enum Boss15WandState
	{
		None,
		FollowHand,
		SkillControlled,
		SettlingToHand
	}

	private class GWHGroundEffectRuntime
	{
		public GameObject Effect;

		public Vector3 Position;

		public float Radius;

		public float Duration;

		public float Timer;

		public float DamageTimer;
	}

	private class MSMeteorRuntime
	{
		public WarningArea Warning;

		public GameObject GroundAlert;

		public float Timer;

		public float WarningDuration;
	}

	private class MSRingMeteorRuntime
	{
		public float Timer;

		public int StartedWaveCount;

		public bool CenterWarningCompleted;

		public bool CenterMeteorSpawned;

		public Vector3 CenterPosition;

		public WarningArea CenterWarning;

		public GameObject CenterGroundAlert;
	}

	private struct MSRandomMeteorLandingReservation
	{
		public Vector3 Position;

		public float ReleaseTime;
	}

	private ASWArrowRuntime aswSinglePreparedArrow;

	private Boss15ASWStage aswStage;

	private float aswStageTimer;

	private int aswCompletedShootRoundCount;

	private float aswShootTimer;

	private float aswCurrentAimAngle;

	private float aswAimRotateDirection = 1f;

	private float aswNextInitialAimSideSign = 1f;

	private float aswCurrentWandTiltAngle;

	private Vector3 aswBowReturnStartPosition;

	private Quaternion aswBowReturnStartRotation = Quaternion.identity;

	private Vector3 aswBowReturnStartScale = Vector3.one;

	private Vector3 aswPhase2VolleyAimDirection = Vector3.right;

	private bool aswPhase2VolleyAimLocked;

	private bool aswPhase2VolleyDrawSEPlayed;

	private float aswPhase2VolleyAimTrackingTimer;

	private Vector3 aswTeleportTargetPoint;

	private bool aswHasTeleportTargetPoint;

	private GameObject aswTeleportMark;

	private readonly List<ASWArrowRuntime> aswArrows = new List<ASWArrowRuntime>();

	private readonly List<UnitDotsSyncSystem.DistanceHitResult> aswDamageHits = new List<UnitDotsSyncSystem.DistanceHitResult>();

	private readonly HashSet<Entity> aswDamagedEntitiesThisCheck = new HashSet<Entity>();

	private const string ASW_ArrowEffectName = "EF_Boss15_ArrowRed";

	private const string ASW_ArrowShootEffectName = "EF_Boss15_Arrow_Shoot";

	private const float ASW_ArrowShootEffectRecycleDuration = 2f;

	private const string ASW_ArrowHitEffectName = "EF_Boss15_Arrow_HitRed";

	private const string ASW_TeleportMarkEffectName = "EF_Boss15_TeleportMark";

	private const string ASW_TeleportEffectName = "EF_Boss15_Teleport";

	private const string ASW_TeleportSEName = "SE_Boss15Teleport";

	private const string ASW_DrawBowSEName = "SE_Boss15DrawBow";

	private const string ASW_ShootArrowSEName = "SE_Boss15_ShootArrow";

	private const string ASW_ArrowHitSEName = "SE_Boss15_ArrowHit";

	private const float ASW_WallProbeExtraDistance = 0.03f;

	private const int ASW_MaxTeleportPointAttempts = 30;

	private const int ASW_MaxShootCountPerFrame = 20;

	private const int ASW_TeleportWallProbeDirectionCount = 8;

	private const int BFS_MaxShootWavesPerFrame = 8;

	private const int BFS_InnerBulletSpellId = 90511;

	private PlayerController bfsDamagePlayer;

	private readonly HashSet<int> bfsRecoverySegments = new HashSet<int>();

	private FixedString32Bytes bfsSpecialColorName;

	private float bfsCastTimer;

	private float bfsChargeTimer;

	private bool bfsAttackStarted;

	private bool bfsControlsWand;

	private Vector3 bfsWandStartOffset;

	private Quaternion bfsWandStartRotation;

	private float bfsShootTimer;

	private float bfsInnerBulletShootTimer;

	private float bfsClockwiseBaseAngle;

	private float bfsCounterClockwiseBaseAngle;

	private BFSInnerBulletColumnState[] bfsClockwiseBulletColumns;

	private BFSInnerBulletColumnState[] bfsCounterClockwiseBulletColumns;

	private const string GWH_HammerStrikeSEName = "SE_Boss15HammerStrike";

	private const string GWH_SwingHammerSEName = "SE_Boss15SwingHammer";

	private const string GWH_RotateHammerSEName = "SE_Boss15RotateHammer";

	private Vector3 gwhIntroEdgeMoveDirection;

	[Min(0f)]
	[Tooltip("起手时主手提前转向举锤握姿的时间，不跟随法杖最初的空转。")]
	public float GWH_HandPrepareRotateDuration = 0.15f;

	private Vector3 gwhHandPrepareStartUp;

	[Header("Boss15 Sub Hand")]
	[Tooltip("副手常态以预制体中的位置为中心轻微悬浮，单位为本地距离。")]
	[Min(0f)]
	public float SubHandIdleFloatAmplitude = 0.04f;

	[Min(0f)]
	public float SubHandMoveSwayAmplitude = 0.14f;

	[Min(0f)]
	public float SubHandMoveSwingAngle = 10f;

	[Min(0f)]
	public float SubHandSwayFrequency = 1.4f;

	[Min(0f)]
	public float SubHandPoseTransitionDuration = 0.16f;

	public float SubHandGripAngleOffset;

	[Tooltip("副手沿剑柄向下偏移的世界距离，随剑旋转。")]
	[Min(0f)]
	public float SBD_SubHandGripDownOffset = 0.32f;

	[Min(0f)]
	[Tooltip("甩剑时副手从脱手位置继续向身体外侧甩出的世界距离。")]
	public float SBD_SubHandThrowOutDistance = 0.4f;

	[Min(0f)]
	public float SBD_SubHandThrowRaiseHeight = 0.35f;

	[Min(0.01f)]
	public float SBD_SubHandThrowOutDuration = 0.16f;

	[Min(0f)]
	public float SBD_SubHandThrowHoldDuration = 0.12f;

	[Min(0.01f)]
	public float SBD_SubHandThrowReturnDuration = 0.4f;

	[Tooltip("双手握激光法杖时，主手沿杖头方向前移的世界距离。")]
	[Min(0f)]
	public float LHB_MainHandForwardOffset = 0.45f;

	[Tooltip("双手握激光法杖时，副手沿杖尾方向后移的世界距离。")]
	[Min(0f)]
	public float LHB_SubHandBackwardOffset = 0.45f;

	[Tooltip("陨石和蝴蝶期间，双手分别离身体中线至少此世界距离。")]
	[Min(0.1f)]
	public float CastingHandMinSideDistance = 0.65f;

	[Min(0f)]
	[Tooltip("陨石和蝴蝶举杖时，副手同步抬高的世界距离。")]
	public float CastingSubHandRaiseHeight = 0.5f;

	[Tooltip("陨石和蝴蝶持杖期间，握点轻微晃动的世界距离。")]
	[Min(0f)]
	public float CastingWandSwayDistance = 0.06f;

	[Min(0f)]
	public float CastingWandSwayAngle = 4f;

	[Min(0f)]
	public float CastingWandSwayFrequency = 0.9f;

	[Range(0f, 1f)]
	[Tooltip("锤子期间最低摆臂比例，避免慢走或短暂停步时副手完全静止。")]
	public float GWH_SubHandMinSwayRatio = 0.7f;

	[Min(0f)]
	public float GWH_SubHandBounceHeight = 0.36f;

	[Min(0.01f)]
	public float GWH_SubHandBounceDuration = 0.28f;

	[Tooltip("手部火焰回到世界朝上的最大转速（度/秒），不修改手和法杖的动作。")]
	[Header("Boss15 Hand Fire")]
	[Min(0f)]
	public float HandFireUprightSpeed = 7200f;

	[Tooltip("火焰相对手的世界坐标偏移，不随手旋转；Z 略靠后以让手掌盖在火焰前。")]
	public Vector3 HandFirePositionOffset = new Vector3(0f, 0f, 0.001f);

	private Transform cachedSubHandTransform;

	private Vector3 subHandDefaultLocalPosition;

	private Quaternion subHandDefaultLocalRotation;

	private Vector3 subHandDefaultLocalScale;

	private Boss15SubHandPose subHandPose;

	private float subHandTransitionProgress = 1f;

	private Vector3 subHandTransitionStartOffset;

	private Vector3 subHandTransitionStartUp;

	private Vector3 subHandLastBossPosition;

	private float subHandMoveAmount;

	private float subHandHammerImpactTime = float.NegativeInfinity;

	private float subHandSwordReleaseTime = float.NegativeInfinity;

	private Vector3 subHandSwordReleaseStartOffset;

	private Vector3 subHandSwordReleaseEndOffset;

	private Vector3 subHandSwordReleaseStartUp;

	private Vector3 subHandSwordReleaseEndUp;

	private float castingWandSwayStartTime;

	private float laserHandGripBlend;

	private Boss15LHBStage lhbStage;

	private float lhbWandEntryTimer;

	private Quaternion lhbWandEntryRotation;

	private bool lhbWandChargePlaying;

	private int lhbCurrentWaveIndex;

	private int lhbTotalWaveCount;

	private float lhbStageTimer;

	private float lhbWaveTimer;

	private float lhbDamageTimer;

	private float lhbCurrentLaserRotateSpeed;

	private float lhbFirstWaveSideSign = 1f;

	private float lhbWandWaveTransitionTimer;

	private float lhbWandWaveTransitionDuration;

	private Vector3 lhbLaserOrigin;

	private Vector3 lhbWandAimDirection = Vector3.right;

	private Vector3 lhbWandWaveTransitionStartDirection = Vector3.right;

	private Vector3 lhbWandWaveTransitionTargetDirection = Vector3.right;

	private bool lhbWandAimDirectionInitialized;

	private bool lhbWandWaveTransitionActive;

	private Boss15LHBAttackPattern lhbCurrentAttackPattern;

	private readonly List<Boss15LHBAttackPattern> lhbAttackPatternPlan = new List<Boss15LHBAttackPattern>();

	private readonly List<LHBLaserRuntime> lhbLasers = new List<LHBLaserRuntime>();

	private readonly List<BoxWarningArea> lhbWarnings = new List<BoxWarningArea>();

	private readonly List<Boss15Laser> lhbLaserEffects = new List<Boss15Laser>();

	private readonly List<UnitDotsSyncSystem.DistanceHitResult> lhbDamageHits = new List<UnitDotsSyncSystem.DistanceHitResult>();

	private readonly HashSet<Entity> lhbDamagedEntitiesThisTick = new HashSet<Entity>();

	private const string LHB_LaserEffectName = "EF_Boss15_LaserRed";

	private const string LHB_LaserWarningEffectName = "EF_Boss56_SlashBoxWarningArea";

	private const float LHB_LaserWallProbeDistance = 999f;

	private const int LHB_FirstAttackSegmentIndex = 1;

	private const int LHB_AttackSegmentCount = 3;

	private const string MS_MeteorGroundAlertEffectName = "EF_Boss15_Meteor_GroundAlert";

	private const float MS_MeteorGroundAlertEffectDefaultDiameter = 2f;

	private const int MS_RandomMeteorPositionCandidateCount = 32;

	private const int MS_RingMeteorCenterCandidateCount = 16;

	private float msRingThreatProtectionEndTime;

	[Header("P1 End Presentation")]
	[Min(0.01f)]
	public float P1EndWandDropDuration = 0.65f;

	[Min(0f)]
	public float P1EndWandDropArcHeight = 1.1f;

	[Tooltip("相对转阶段开始时的 Boss，在击退反方向一侧的此距离范围内选择插地位置，避免被击退位移带回脚边。")]
	public Vector2 P1EndWandGroundDistanceRange = new Vector2(2f, 3.2f);

	[Range(0f, 85f)]
	public float P1EndWandGroundSectorHalfAngle = 55f;

	[Tooltip("插地时朝法杖落点一侧倾斜的角度；向左甩逆时针两圈，向右甩顺时针两圈。")]
	[Range(0f, 60f)]
	public float P1EndWandGroundLeanAngle = 15f;

	[Min(0f)]
	public float P1EndWandInsertDepth = 1.3f;

	public float P1EndWandGroundZ;

	[Min(0f)]
	public float P1EndWandGroundSettleDuration = 0.55f;

	[Min(0.01f)]
	[Tooltip("触地后继续沿原方向转动并快速减速的时间；随后才进入衰减晃动。")]
	public float P1EndWandGroundBrakeDuration = 0.08f;

	[Min(0f)]
	public float P1EndWandGroundBounceHeight = 0.06f;

	[Min(0f)]
	public float P1EndWandGroundRockAngle = 8f;

	[Min(0f)]
	public float P1EndBossKnockbackDistance = 1.2f;

	[Min(0.01f)]
	public float P1EndBossKnockbackDuration = 0.25f;

	[Min(0f)]
	public float P1EndRoomPadding = 0.8f;

	[Tooltip("插地后至少静止多久才开始回血；回血演出较长时，法杖会继续插地等待，再抬手升空。")]
	[Min(0f)]
	public float P1EndBeforeRecoverDelay = 1.6f;

	[Tooltip("法杖拔出地面并升至悬浮位置的时间。")]
	[Min(0.01f)]
	public float P1EndWandPullOutDuration = 1.35f;

	[Min(0f)]
	public float P1EndWandHoverHeight = 0.9f;

	[Min(0f)]
	[Tooltip("法杖升空后悬浮多久才飞出，独立于 Boss 的抬手过程。")]
	public float P1EndWandHoverDuration = 0.12f;

	[Min(0f)]
	[Tooltip("转杖音效比高速旋转提前的时间，补偿音频起音及播放延迟；不会早于悬浮开始。设为 0 与旋转同时触发。")]
	public float P1EndWandRotateSoundLeadTime = 0.08f;

	[Min(0.01f)]
	[Tooltip("Boss 独立、持续抬手的时长，从接杖时刻向前安排；不阻塞法杖升空或飞行。")]
	public float P1EndHandRaiseDuration = 1.8f;

	[Min(0.01f)]
	[Tooltip("直线飞过 Boss、减速滑行、直线回手的总时间；全程旋转，到手时对准握姿。")]
	public float P1EndWandReturnDuration = 0.86f;

	[Range(1f, 6f)]
	[Tooltip("飞出时初速度相对减速段开始速度的倍率；越大起步越快，随后持续减速。")]
	public float P1EndWandFlyPastStartSpeedMultiplier = 3f;

	[FormerlySerializedAs("P1EndWandTurnaroundHoldDuration")]
	[FormerlySerializedAs("P1EndWandTurnaroundDuration")]
	[Tooltip("接近折返点时降低移动速度与转速的时间，之后仍继续旋转。")]
	[Min(0.01f)]
	public float P1EndWandFlyPastBrakeDuration = 0.12f;

	[FormerlySerializedAs("P1EndWandTurnaroundMinSpeedRatio")]
	[Tooltip("沿飞出直线缓慢滑行的起始速度，相对高速段的比例。")]
	[Range(0.01f, 0.3f)]
	public float P1EndWandFlyPastMinSpeedRatio = 0.04f;

	[Tooltip("保持旋转并沿飞出直线缓慢滑行的时间；到折返点才直接沿另一条直线回手。")]
	[Min(0f)]
	public float P1EndWandPreCatchSlowDuration = 0.22f;

	[Tooltip("缓慢移动结束后，快速直线回手的时间，旋转至入手时刚好横握。")]
	[Min(0.01f)]
	public float P1EndWandFinalReturnDuration = 0.1f;

	[Min(0f)]
	public float P1EndWandReturnSpinCircleCount = 2f;

	[Range(0.05f, 1f)]
	[Tooltip("减速滑行及最终回手时保留的转速，相对飞出减速前的转速。")]
	public float P1EndWandReturnMinSpinRatio = 0.35f;

	[Min(0f)]
	public float P1EndWandFlyPastDistance = 5.5f;

	[Min(0f)]
	[Tooltip("远端折返点比接杖点低多少；飞出和回手各是一条直线，在此形成折角。")]
	[FormerlySerializedAs("P1EndWandReturnArcHeight")]
	public float P1EndWandFlyPastDropHeight = 0.8f;

	[Min(0f)]
	public float P1EndWandCatchRaiseHeight = 0.15f;

	[Range(-3f, 3f)]
	[Tooltip("回手飞行时相对水平线的偏角；反冲角度仅在入手后施加。")]
	public float P1EndWandCatchAngleAboveHorizontal;

	[Min(0f)]
	[Tooltip("从蓄力粒子开始播放到接住法杖的时间，对应粒子中 2.6 秒的爆炸冲击。独立于回血总时长。")]
	public float P1EndWandCatchParticleTime = 2.6f;

	[Min(0f)]
	[Tooltip("接杖爆发时，以 Boss 为中心对玩家及两类召唤物施加一次向外击退的半径（米）。")]
	public float P1EndShockWaveRadius = 10f;

	[Tooltip("接杖冲击的一次性击退力度，沿用单位自身的击退倍率与抗性。只击退，不造成伤害。")]
	[Min(0f)]
	public float P1EndShockWaveKnockback = 30f;

	[Min(0f)]
	[Tooltip("接杖冲击在此距离内使用完整击退力，超出后按距离线性衰减至范围边缘的倍率。")]
	public float P1EndShockWaveFullForceDistance = 2f;

	[Range(0f, 1f)]
	public float P1EndShockWaveEdgeForceRatio = 0.2f;

	[Min(0.01f)]
	[Tooltip("接住后手和法杖顺势移动并由快到慢卸力的时间，之后才开始归位。")]
	public float P1EndWandCatchBrakeDuration = 0.12f;

	[Min(0f)]
	public float P1EndWandCatchRecoilDistance = 0.45f;

	[Min(0f)]
	[Tooltip("接杖卸力时手与法杖沿来势移动之外，额外向上抬起的距离。")]
	public float P1EndWandCatchRecoilUpDistance = 0.3f;

	[Range(45f, 85f)]
	[Tooltip("入手后杖头向上偏转的角度，左右面向自动使用相反的旋转方向。")]
	public float P1EndWandCatchRecoilAngle = 55f;

	[Min(0f)]
	[Tooltip("卸力后短暂保持反冲姿态，再逐步恢复常态握姿。")]
	public float P1EndWandCatchRecoilHoldDuration = 0.06f;

	[Min(0.01f)]
	[Tooltip("接住并卸力后，手和法杖一起恢复常态握姿的时间。归位且回血结束后才进入 P2。")]
	public float P1EndWandCatchRestDuration = 0.45f;

	[Tooltip("虚弱时双手相对身体中线的世界距离，主副手分别位于两侧。")]
	[Min(0f)]
	public float P1EndHandSideDistance = 0.5f;

	public float P1EndHandHeight = 0.08f;

	[Range(0f, 90f)]
	public float P1EndHandDroopAngle = 60f;

	[Min(0.01f)]
	public float P1EndHandLowerDuration = 0.25f;

	private bool p1EndPresentationActive;

	private bool p1EndRecoveryStarted;

	private bool p1EndRecoveryFinished;

	private bool p1EndWandCaught;

	private bool p1EndRecallTrailPlaying;

	private bool p1EndWandRotateSoundPlayed;

	private float p1EndElapsed;

	private float p1EndDropDuration;

	private float p1EndLiftStart;

	private float p1EndHoverStart;

	private float p1EndHandRaiseStart;

	private float p1EndReturnStart;

	private float p1EndReturnDuration;

	private float p1EndFlyPastDuration;

	private float p1EndFlyPastBrakeDuration;

	private float p1EndPreCatchSlowDuration;

	private float p1EndFinalReturnDuration;

	private float p1EndPullOutDuration;

	private float p1EndHandRaiseDuration;

	private float p1EndRestDuration;

	private float p1EndCatchTime;

	private float p1EndCatchBrakeDuration;

	private float p1EndRestStart;

	private float p1EndRecoveryStart;

	private float p1EndRecoveryDuration;

	private float p1EndRecoveryEnd;

	private Vector3 p1EndBossStartPosition;

	private Vector3 p1EndBossTargetPosition;

	private Vector3 p1EndBossBoundsOffset;

	private Vector3 p1EndBossBoundsExtents;

	private Vector3 p1EndKnockbackDirection;

	private Vector3 p1EndWandDropDirection;

	private float p1EndSpinSign;

	private Vector3 p1EndWandStartPosition;

	private Quaternion p1EndWandStartRotation;

	private Quaternion p1EndWandGroundRotation;

	private Quaternion p1EndWandContactRotation;

	private Vector3 p1EndWandGroundClipPoint;

	private float p1EndWandDropAngle;

	private float p1EndGroundBrakeDuration;

	private float p1EndGroundBrakeAngle;

	private float p1EndGroundRockAngle;

	private Vector3 p1EndWandLiftStartPosition;

	private Quaternion p1EndWandLiftStartRotation;

	private Vector3 p1EndWandPullOutPosition;

	private Vector3 p1EndWandHoverPosition;

	private Vector3 p1EndWandCatchPosition;

	private Quaternion p1EndWandCatchRotation;

	private Vector3 p1EndWandCatchGripPosition;

	private Vector3 p1EndWandFlyPastPosition;

	private float p1EndReturnAngle;

	private float p1EndFinalArrivalSlope;

	private Vector3 p1EndCatchRecoilDirection;

	private float p1EndCatchRecoilDistance;

	private float p1EndCatchRecoilAngle;

	private Vector3 p1EndHandStartOffset;

	private Vector3 p1EndHandStartUp;

	private Vector3 p1EndSubHandStartOffset;

	private Vector3 p1EndSubHandStartUp;

	private readonly Dictionary<ParticleSystem, bool> p1EndNormalParticleEmissions = new Dictionary<ParticleSystem, bool>();

	private bool p1EndWeakParticlesActive;

	private const string SBD_GaintSwordHitEffectName = "EF_Boss15_GaintSword_HitRed";

	private const string SBD_HitWallEffectName = "EF_Boss15_HitWallEffect";

	private const string SBD_SlashSEName = "SE_Boss15Slash";

	private const string SBD_SlashHitSEName = "SE_Boss15SlashHit";

	private const string SBD_SlashHitWallSEName = "SE_Boss15SlashHitWall";

	private const string SBD_SlashPullFromWallSEName = "SE_Boss15SlashPullFromWall";

	private bool sbdThrowBladeWallPullSEPlayed;

	private const int SBD_ThrowBladeSpellId = 90501;

	private float sbdThrowBladeReturnRuntimeDuration;

	private float sbdWandFirstChargeBladeFadeInStartTime = -1f;

	private Vector3 sbdWandChargeHandStartOffset;

	private Vector3 sbdWandChargeHandStartUp = Vector3.up;

	private float sbdThrowBladeCatchRuntimeBrakeDuration;

	private float sbdThrowBladeCatchRuntimeReboundDuration;

	private float sbdThrowBladeReturnAngleTravel;

	private float sbdThrowBladeReturnRotationEndSlope;

	private float sbdThrowBladeCatchRuntimeAngle;

	private float sbdThrowBladeReturnFadeStartDistance;

	private float sbdThrowBladeReturnFadeProgress;

	private Vector3 sbdThrowBladeCatchRecoilDirection;

	private float sbdThrowBladeCatchRecoilTimer;

	private float sbdThrowBladeWallDistanceSpeedRatio = 1f;

	private bool sbdHasLastBladeWaveSector;

	private Vector3 sbdLastBladeWaveOrigin;

	private float sbdLastBladeWaveAngle;

	private float sbdLastBladeWaveHalfAngle;

	private float sbdThrowBladeHoldRuntimeDuration;

	private float sbdLastBladeWaveSpawnTime;

	private float sbdLastBladeWaveMinAngleSpeed;

	private float sbdLastBladeWaveMaxAngleSpeed;

	private float sbdLastBladeWaveLifetime;

	private float sbdLastBladeWaveStartRadius;

	private float sbdLastBladeWavePreviousRadialGap;

	private bool sbdLastBladeWavePassageResolved;

	private float sbdThrowBladeReactionEndTime;

	private const int SBD_SlashHitEffectMaxCountPerCheck = 4;

	private const float SBD_ThrowBladeForcedHeight = -0.3f;

	private const float SBD_ThrowBladeMaxMotionDeltaTime = 1f / 30f;

	private const float SBD_ThrowBladeWallHitEffectForcedHeight = -0.5f;

	private const float SBD_WandVisualStartOuterAngleMin = 3f;

	private const float SBD_WandVisualStartOuterAngleMax = 7f;

	private const float SBD_WandVisualEndOverAngleMin = 15f;

	private const float SBD_WandVisualEndOverAngleMax = 30f;

	private const float SBD_WandInertiaOffsetDistanceMin = 0.25f;

	private const float SBD_WandInertiaOffsetDistanceMax = 0.55f;

	private const float SBD_WandPostSlashInertiaSpeedMin = 0.6f;

	private const float SBD_WandPostSlashInertiaSpeedMax = 1.1f;

	private const float SBD_WandPostSlashAngularSpeedMin = 45f;

	private const float SBD_WandPostSlashAngularSpeedMax = 70f;

	private const float SBD_WandPostSlashInertiaDamping = 2.5f;

	private const float SBD_WandPostSlashRecoveryDuration = 0.42f;

	private const float SBD_WandPostSlashAnchorBlendStartRatio = 0.18f;

	private const float SBD_WandChargePositionLerp = 12f;

	private const float SBD_WandChargeRotationLerp = 12f;

	private const float SBD_WandChargeTrackingStartRatio = 0.2f;

	private const float SBD_WandChargeTrackingFullAtProgress = 0.6f;

	private const float SBD_WandFirstChargeBladeFadeInDelay = 0.18f;

	private const float SBD_WandFirstChargeRotationStartMultiplier = 3f;

	private const float SBD_WandFirstChargeRotationBoostFallDuration = 0.12f;

	private const float SBD_WandVisualPositionRandomRange = 0.2f;

	private const float SBD_WandReturnRotationLeadRatio = 0.45f;

	private const float SBD_WandReturnPositionBackOvershoot = 1.70158f;

	private const float SBD_WandReturnFollowBlendDuration = 0.18f;

	private const float SBD_ThrowBladeWallProbeDistance = 999f;

	private const float SBD_ThrowBladeSpinAccelerationDuration = 0.25f;

	private const int SBD_ThrowBladeWallHitMissileWallProbeDirectionCount = 12;

	private const int SBD_ThrowBladeWallHitMissileSpawnResolvePassCount = 4;

	private const float SBD_ThrowBladeWallHitMissileWallClearanceEpsilon = 0.05f;

	private const float SBD_ThrowBladeWallStickRotationSnapAngle = 0.25f;

	[Header("Boss Body Spine")]
	public SkeletonAnimation BossBodySpine;

	[Tooltip("实际移动速度超过此值时播放 Move，停止后回到 Idle。")]
	[Min(0f)]
	public float BodySpineMoveThreshold = 0.05f;

	[Min(0f)]
	[Tooltip("Weak_3 默认按动画时长倒推，在转阶段结束时播完；此值可让它额外提前开始。")]
	public float BodySpineWeak3ExtraLeadTime;

	private Spine.Animation bodySpineIdle;

	private Spine.Animation bodySpineMove;

	private Spine.Animation bodySpineAttack1;

	private Spine.Animation bodySpineAttack2;

	private Boss15Skills bodySpineOneShotSkill;

	private const float BodySpineAttackMixDuration = 0.04f;

	private Spine.Animation bodySpineWeak1;

	private Spine.Animation bodySpineWeak2;

	private Spine.Animation bodySpineWeak3;

	private bool bodySpineWeak3Started;

	private const float LHB_DefaultLaserDuration = 2f;

	private List<Boss15Skills> Boss15SkillPool = new List<Boss15Skills>
	{
		Boss15Skills.ArrowShootWallAndTeleport,
		Boss15Skills.LaserHitWallAndReboundBullet,
		Boss15Skills.GroundWaveHammer,
		Boss15Skills.SpellBreakerWithThrowBlade,
		Boss15Skills.MeteorStrike,
		Boss15Skills.ButterflyStorm
	};

	private int Boss15SkillCounter;

	private Boss15Skills lastPoolSkill;

	private Boss15MoveState currentMoveState;

	private Boss15SkillState currentSkillState;

	private Boss15State currentBossState;

	private bool bossActionDisableHandled;

	[Header("测试参数")]
	public Boss15Skills TestSkill;

	public Boss15State TestPhase;

	public bool UseTestPhase;

	public bool DisableBossAction;

	[Tooltip("自动选技能时仅在 P2 使用的技能；手动 TestSkill 不受此列表限制。")]
	public List<Boss15Skills> Phase2OnlySkills = new List<Boss15Skills> { Boss15Skills.MeteorStrike };

	[Tooltip("技能结束后的额外等待统一减少此秒数，最低为 0；P1/P2 都生效。")]
	[FormerlySerializedAs("Version2SkillEndWaitReduction")]
	[Min(0f)]
	public float SkillEndWaitReduction = 0.3f;

	[Header("Boss的状态相关")]
	public float BossSwitchPhaseHPPercent;

	public float InitialMoveIdleDuration;

	public float Phase1MoveSpeedRatio = 1f;

	public float Phase1SkillBaseInterval;

	[Tooltip("P2 每个技能结束后的公共 CD（秒），叠加在各技能自身的结束等待之后；不受 SkillEndWaitReduction 的缩减影响。")]
	[Min(0f)]
	public float Phase2SkillBaseInterval = 1f;

	[Min(0f)]
	[Tooltip("登场后至少多久不能施法；正常移动和技能基础间隔照常计时。")]
	public float SpawnNoCastDuration = 2f;

	[Tooltip("转阶段演出、法杖和双手归位全部完成后，额外保留的禁施法时间。")]
	[Min(0f)]
	public float Phase2NoCastDuration = 1.5f;

	public float CloseToPlayerStopMotionDistance;

	public float CloseToPlayerRestartMotionDistance;

	public float P1ToP2Duration = 3f;

	public List<ParticleSystem> P1ToP2ChargeParticle;

	public List<ParticleSystem> P2ConstParticle;

	public ParticleSystem P1EndParticle;

	public ParticleSystem HeadParticle;

	public ParticleSystem WandHandParticle;

	public ParticleSystem SubHandParticle;

	public ParticleSystem HeadWeakParticle;

	public ParticleSystem WandHandWeakParticle;

	public ParticleSystem SubHandWeakParticle;

	public Transform WandHandFireTransform;

	public Transform SubHandFireTransform;

	[Tooltip("Boss 登场时，手部粒子暂停发射的时间。")]
	[Min(0f)]
	public float WandHandParticleSpawnPauseDuration = 0.25f;

	[Min(0f)]
	[Tooltip("Boss 完成转向后，手部粒子继续暂停发射的时间。")]
	public float WandHandParticleTurnPauseDuration = 0.15f;

	private bool wandHandParticleEmissionPaused;

	private bool wandHandParticleEmissionWasEnabled;

	private bool subHandParticleEmissionWasEnabled;

	private float wandHandParticleResumeTime;

	private int wandHandParticlePauseFrame;

	public Transform HandTransform;

	public Transform SubHandTransform;

	[Tooltip("手相对握持点的角度修正；默认手朝右握住垂直法杖时为 0。")]
	public float HandGripAngleOffset;

	[Min(0.01f)]
	public float SBD_ThrowHandDuration = 0.45f;

	[Min(0f)]
	public float SBD_ThrowHandDistance = 0.4f;

	[Min(0f)]
	public float SBD_ThrowHandArcHeight = 0.2f;

	[Min(0f)]
	public float SBD_ThrowHandRetractDistance = 0.8f;

	[Min(0.01f)]
	public float SBD_ThrowHandRetractDuration = 0.3f;

	[Min(0f)]
	public float SBD_ThrowHandIdleSway = 0.04f;

	[Range(0.8f, 1f)]
	[Tooltip("甩剑后手收回身体时的尺寸倍率；1 为不缩小。")]
	public float SBD_ThrowHandRetractScale = 0.95f;

	[Tooltip("锤子握点沿杖身向柄端偏移的世界距离，随法杖旋转。")]
	[Min(0f)]
	public float GWH_HandGripDownOffset = 0.35f;

	private float sbdHandReleaseTime;

	private Vector3 sbdHandReleaseOffset;

	private Vector3 sbdHandReleaseUp;

	private Transform cachedHandTransform;

	private Vector3 handDefaultLocalPosition;

	private Quaternion handDefaultLocalRotation;

	private Vector3 handDefaultLocalScale;

	private float currentMoveTimer;

	private bool closeToPlayerStoppedByDistance;

	private float currentSkillTimer;

	private float noCastTimeRemaining;

	private Boss15Skills currentSkill;

	private bool p1ToP2Triggered;

	private float p1ToP2Timer;

	private BigDouble p1ToP2StartHp;

	private BigDouble p1ToP2RecoverTargetHp;

	private bool p2ConstParticleStarted;

	private bool isPhaseSwitchProtectionActive;

	private bool phaseSwitchPreviousCcEnabled;

	private bool phaseSwitchPreviousCanBeTarget;

	private bool phaseSwitchPreviousCanTouch;

	[Header("Boss15 Wand")]
	public Transform HandWandTransform;

	[Tooltip("常态握杖向身体外侧的世界距离，随朝向切换。")]
	public float WandRestOutwardOffset = 0.35f;

	[Tooltip("常态握杖额外抬高的世界 Y 距离。")]
	public float WandRestHeightOffset = 0.25f;

	private Boss15Wand boss15Wand;

	private Boss15WandState currentWandState;

	private const float WandReturnFollowBlendDuration = 0.18f;

	private float wandFollowBlendTimer;

	private Vector3 wandFollowBlendStartPosition;

	private Quaternion wandFollowBlendStartRotation = Quaternion.identity;

	private const string Boss15WandEffectName = "EF_Boss15_Wand";

	[Header("动画相关")]
	public Transform ModelFlipTransform;

	public float ModelFlipDuration;

	private bool isFaceRight = true;

	private bool lockCurrentFaceDirection;

	private float modelFlipScaleX = 1f;

	private Tween modelFlipTween;

	private bool? renderedFaceRight;

	[Header("地波锤")]
	public float GWH_Damage;

	public float GWH_Radius = 4f;

	public float GWH_WarningDistanceFromBoss = 4f;

	[HideInInspector]
	public float GWH_WarningTurnSpeed = 180f;

	public float GWH_WarningFixedTurnSpeed = 21600f;

	public float GWH_WarningLockAngleRandomRange;

	[HideInInspector]
	public float GWH_WarningTurnLerp = 6f;

	[HideInInspector]
	public float GWH_WarningMinTurnSpeed = 45f;

	[HideInInspector]
	public float GWH_WarningSideSwitchTurnSpeed = 720f;

	[Range(0f, 90f)]
	[HideInInspector]
	public float GWH_AttackHorizontalHalfAngle = 60f;

	public int GWH_WaveCount = 3;

	public float GWH_WarningDuration = 1.2f;

	public float GWH_FirstWarningExtraDuration;

	[Tooltip("首轮蓄力最后多少秒降低追踪转速；在落点锁定前降到 0。设为 0 关闭。")]
	[Min(0f)]
	public float GWH_FirstWarningSlowdownDuration = 0.6f;

	[Tooltip("首轮末段的追踪转速上限（度/秒），进入末段后按平方曲线快速降到 0。")]
	[Min(0f)]
	public float GWH_FirstWarningSlowdownTurnSpeed = 180f;

	public float GWH_WarningLockBeforeImpactTime = 0.25f;

	[HideInInspector]
	public float GWH_WarningFollowDuration = 0.75f;

	[HideInInspector]
	public float GWH_WarningFollowSpeed = 12f;

	public float GWH_WaveInterval = 0.35f;

	public float GWH_Knockback = 4f;

	[Tooltip("锤子落地时的上下震屏：幅度、速度、持续时间。")]
	public ShockParam GWH_HammerImpactShock = new ShockParam(0.15f, 22f, 0.3f);

	public int GWH_HitEffectMaxCount = 6;

	public float GWH_AfterLastWaveEndDelay = 0.2f;

	public float GWH_SkillEndBonusWaitTime;

	public float GWH_IntroWandMoveDuration = 0.6f;

	[Tooltip("技能起手时距离场中央不超过此距离，变锤期间额外向最近场边移动。只在起手判定一次，设为 0 时关闭。")]
	[Min(0f)]
	public float GWH_IntroCenterAvoidRadius = 3f;

	[Tooltip("变锤期间向起手时最近场边叠加的移动速度，单位米/秒；与原本朝玩家的速度相加。")]
	[Min(0f)]
	public float GWH_IntroEdgeMoveSpeed = 2f;

	public float GWH_IntroWarningDelayAfterHammerExpand = 0.2f;

	public float GWH_WandHeightOffset = 0.8f;

	public float GWH_WandPositionLerp = 12f;

	public float GWH_WandAngularSpeed = 720f;

	[FormerlySerializedAs("GWH_WandSpinSpeed")]
	public float GWH_IntroWandSpinAngle = 360f;

	public float GWH_WandReturnToHandDuration = 0.18f;

	public float GWH_HammerHoverZ = -2f;

	public float GWH_HammerSwingZ;

	[Range(0.01f, 1f)]
	public float GWH_HammerSwingZChangeRatio = 0.25f;

	public float GWH_HammerChargeAngle = 65f;

	public float GWH_HammerImpactAngle = -70f;

	public float GWH_HammerSwingDuration = 0.25f;

	public float GWH_HammerGroundHoldDuration = 0.18f;

	public float GWH_HammerReturnToHoverDuration = 0.25f;

	[Range(0f, 1f)]
	public float GWH_HammerSwingPivotFromBottomRatio = 0.25f;

	public float GWH_BeforeFirstImpactMoveToPlayerSpeedRatio = 1.5f;

	[FormerlySerializedAs("GWH_ChargeMoveSpeedRatio")]
	[FormerlySerializedAs("GWH_CenterMoveSpeedRatio")]
	public float GWH_MoveToPlayerSpeedRatio = 1.5f;

	[HideInInspector]
	public float GWH_CenterMoveStopDistance = 0.1f;

	[HideInInspector]
	public float GWH_ChargeApproachDistance = 4f;

	[HideInInspector]
	public float GWH_ChargeRetreatDistance = 2f;

	[Header("GWH Bullets")]
	public int GWH_BulletCount = 18;

	[Min(0f)]
	[Tooltip("P2 每次锤击发射的总子弹数，沿整圈均分；相邻子弹交替使用前后排位移参数。")]
	public int GWH_P2BulletCount = 11;

	public float GWH_BulletDamage = 10f;

	public float GWH_BulletSpeed = 2.5f;

	public float GWH_BulletLifeTime = 4f;

	public float GWH_BulletSpawnRadius = 0.2f;

	public float GWH_BulletHeight = 0.3f;

	public float GWH_BulletStartAngleOffset;

	[FormerlySerializedAs("GWH_P2BulletSpeedSyncDuration")]
	public float GWH_P2BulletExtraDistanceConsumeDuration = 1f;

	[FormerlySerializedAs("GWH_P2BulletFinalRingSpacing")]
	public float GWH_P2BulletRingSpacing = 1f;

	[Header("GWH Ground Effect")]
	public float GWH_GroundDamageAuraDuration = 3f;

	public float GWH_GroundEffectDuration;

	public float GWH_GroundEffectDamageInterval = 0.5f;

	public float GWH_GroundEffectDamage = 5f;

	private const string GWH_HitEffectName = "EF_MonsterPunch_Large";

	private const string GWH_GroundEffectName = "EF_Boss15_Hammer_GroundEffectRed";

	private const string GWH_GroundShockEffectName = "EF_Boss15_Hammer_GroundShockRed";

	private const float GWH_GroundShockEffectDuration = 1f;

	[Header("书建喜欢的拉弓射人")]
	public float ASW_Damage;

	public float ASW_WallArrowDamage = 5f;

	public int ASW_ShootRoundCount = 3;

	public float ASW_ShootRoundDuration = 3f;

	public float ASW_InitialAngleOffset = 45f;

	public float ASW_AimRotateDuration = 3f;

	public float ASW_AimRotateSpeed = 90f;

	public float ASW_ShootInterval = 0.35f;

	public float ASW_ShootingRetreatMoveSpeedRatio = 0.75f;

	public float ASW_ShootingRetreatWallStopDistance = 1f;

	public float ASW_TeleportDelay = 0.8f;

	public float ASW_TeleportRadius = 5f;

	public float ASW_TeleportRadiusIncreasePerRound = 1f;

	public float ASW_TeleportCenterAngleRange = 45f;

	[FormerlySerializedAs("ASW_TeleportRoomMargin")]
	public float ASW_TeleportWallSafeDistance = 1f;

	public float ASW_AfterTeleportActionDelay = 0.2f;

	public float ASW_ShootPrepareDuration = 0.25f;

	public float ASW_ArrowShootZ = -0.3f;

	public float ASW_ArrowSpeed = 3f;

	public float ASW_ArrowMaxFlightDuration = 8f;

	public float ASW_ArrowWallStickDuration = 4f;

	[Min(0f)]
	[Tooltip("最后一轮连射及该轮 P2 齐射的插墙存留时间，不超过普通插墙时间；提前淡出后不再阻挡后续技能走位。")]
	public float ASW_LastRoundArrowWallStickDuration = 2.5f;

	public float ASW_ArrowDamageInterval = 0.2f;

	public float ASW_ArrowDamageLength = 3f;

	public float ASW_ArrowDamageWidth = 0.5f;

	public float ASW_ArrowDamageDepth = 10f;

	public float ASW_ArrowKnockback = 8f;

	public bool ASW_ShowArrowDamageGizmos = true;

	[Min(0f)]
	[Tooltip("普通连射箭矢的渐入时间，P1/P2 共用；额外齐射使用 ASW_ArrowFadeInDuration。")]
	[FormerlySerializedAs("ASW_P1ArrowFadeInDuration")]
	public float ASW_SingleArrowFadeInDuration = 0.02f;

	public float ASW_ArrowFadeInDuration = 0.12f;

	public float ASW_ArrowFadeOutDuration = 0.25f;

	public float ASW_ArrowHitEffectRecycleDuration = 2f;

	public float ASW_TeleportEffectRecycleDuration = 2f;

	public float ASW_BowFadeInDuration = 0.25f;

	public float ASW_BowFadeOutDuration = 0.4f;

	public float ASW_BowDrawDuration = 0.18f;

	public float ASW_SkillEndBonusWaitTime;

	public float ASW_WandDistance = 1.2f;

	public float ASW_WandHeightOffset = 0.25f;

	public float ASW_WandPositionLerp = 10f;

	public float ASW_WandAngularSpeed = 360f;

	public float ASW_WandMoveTiltAngle = 8f;

	public float ASW_WandTiltLerp = 12f;

	[Header("ASW Arrow Shoot Effect")]
	[Tooltip("射击特效从弓中心沿实际射击方向前移的世界距离。")]
	[Min(0f)]
	public float ASW_ArrowShootEffectForwardOffset = 0.5f;

	[Min(0f)]
	public float ASW_ArrowShootEffectScale = 1f;

	[Tooltip("P2 每波齐射只播放一次射击特效，使用此尺寸倍率。")]
	[Min(0f)]
	public float ASW_Phase2VolleyShootEffectScale = 1.5f;

	[Header("ASW P2 Volley")]
	public int ASW_Phase2VolleyArrowCount = 5;

	public float ASW_Phase2VolleyScatterAngle = 30f;

	[FormerlySerializedAs("ASW_Phase2VolleyIdleDuration")]
	public float ASW_Phase2VolleyChargeDuration = 1.2f;

	public float ASW_Phase2VolleyBowDrawStartTime;

	public float ASW_Phase2VolleyBowDrawDuration = 0.25f;

	public float ASW_Phase2VolleyArrowSpreadDuration = 0.25f;

	public float ASW_Phase2VolleyReleaseRecoverDuration = 0.08f;

	public float ASW_Phase2VolleyAimTrackingDuration = 0.8f;

	[Header("LHB Common Laser")]
	public float LHB_LaserRange = 12f;

	[Min(0f)]
	public float LHB_LaserLengthIncreasePerWave = 2f;

	public float LHB_WarningDuration = 1.2f;

	public float LHB_LaserDuration = 2f;

	public float LHB_LaserWidth = 0.75f;

	public float LHB_LaserSpawnDistance = 1f;

	public float LHB_LaserWallExtraLength = 0.5f;

	public float LHB_LaserHeight = -0.5f;

	public float LHB_LaserVisualExtraWidth = 0.2f;

	public float LHB_LaserEffectBaseLength = 4.5f;

	public float LHB_LaserEffectBaseWidth = 1f;

	public float LHB_Damage = 10f;

	public float LHB_LaserDamageInterval = 0.25f;

	public float LHB_SkillEndBonusWaitTime;

	public bool LHB_ShowLaserDamageGizmos = true;

	[Header("LHB Single Sweep")]
	[Min(1f)]
	public int LHB_P1WaveCount = 3;

	[Min(1f)]
	public int LHB_P2WaveCount = 4;

	[Min(0f)]
	public float LHB_InitialAngleOffset = 45f;

	[Min(0f)]
	public float LHB_InitialAngleOffsetIncreasePerWave = 10f;

	[Min(0f)]
	public float LHB_LaserRotateSpeed = 45f;

	[Min(0f)]
	public float LHB_LaserRotateSpeedIncreasePerWave = 15f;

	[Min(0f)]
	public float LHB_LaserRotateDirectionLerpDuration = 0.4f;

	[Tooltip("Boss 身体距场边小于此距离时，激光转速逐渐降低；设为 0 关闭。离开后恢复原转速。")]
	[Min(0f)]
	[Header("LHB Wall Rotation Slowdown")]
	public float LHB_WallSlowdownDistance = 3f;

	[Tooltip("身体贴近场边时的激光转速倍率，作用于 P1/P2 的所有激光旋转模式。")]
	[Range(0f, 1f)]
	public float LHB_WallMinRotateSpeedRatio = 0.25f;

	[Min(0f)]
	[Header("LHB Wand")]
	public float LHB_WandForwardDistance = 1f;

	[Min(0f)]
	public float LHB_WandEnterDuration = 0.4f;

	[Min(0f)]
	public float LHB_WandReturnDuration = 0.35f;

	private float wandSettleDuration = 0.18f;

	[Tooltip("激光期间法杖与光束使用同一逻辑 Z 高度。")]
	public bool LHB_WandUseLaserHeight = true;

	public float LHB_WandZ = -0.3f;

	[Min(0f)]
	public float LHB_WandPositionLerp = 12f;

	[Min(0f)]
	public float LHB_WandAngularSpeed = 360f;

	[Min(0f)]
	public float LHB_WandWaveTransitionDuration = 0.25f;

	[Min(0f)]
	[FormerlySerializedAs("LHB_AttackMoveTowardPlayerSpeedRatio")]
	[Header("LHB Cast Movement")]
	public float LHB_CastMoveAwayFromPlayerSpeedRatio = 0.3f;

	[Min(0f)]
	public float LHB_CastMoveAwayStopDistance = 8f;

	[FormerlySerializedAs("LHB_AttackMoveToCenterSpeedRatio")]
	[Min(0f)]
	public float LHB_CastMoveToCenterSpeedRatio = 0.5f;

	[Min(0f)]
	[FormerlySerializedAs("LHB_AttackEdgeSafeDistance")]
	public float LHB_CastEdgeSafeDistance = 3f;

	[Min(0f)]
	[Header("LHB Phase2")]
	public float LHB_P2LaserWidthMultiplier = 2f;

	[Min(1f)]
	public float LHB_P2WallBulletCountMultiplier = 2f;

	[HideInInspector]
	[Header("LHB Attack Mode Pools")]
	public List<Boss15LHBAttackPattern> LHB_P1AttackPatternPool = new List<Boss15LHBAttackPattern>
	{
		new Boss15LHBAttackPattern
		{
			AttackMode = Boss15LHBAttackMode.DoubleLaserCenterMove,
			LaserDuration = 2f,
			Duration = 4f,
			WallBulletFireRate = 5f
		},
		new Boss15LHBAttackPattern
		{
			AttackMode = Boss15LHBAttackMode.DoubleLaserLineCenterMove,
			LaserDuration = 2f,
			Duration = 4f,
			WallBulletFireRate = 5f
		},
		new Boss15LHBAttackPattern
		{
			AttackMode = Boss15LHBAttackMode.DoubleLaserSplitFromPlayer,
			LaserDuration = 2f,
			Duration = 4f,
			WallBulletFireRate = 5f
		}
	};

	[HideInInspector]
	public List<Boss15LHBAttackPattern> LHB_P2AttackPatternPool = new List<Boss15LHBAttackPattern>
	{
		new Boss15LHBAttackPattern
		{
			AttackMode = Boss15LHBAttackMode.QuadLaserBackSweepToPlayer,
			LaserDuration = 2f,
			Duration = 4f,
			WallBulletFireRate = 5f
		},
		new Boss15LHBAttackPattern
		{
			AttackMode = Boss15LHBAttackMode.RadialLaserCenterMove,
			LaserDuration = 2f,
			Duration = 4f,
			WallBulletFireRate = 6f
		},
		new Boss15LHBAttackPattern
		{
			AttackMode = Boss15LHBAttackMode.QuadLaserSplitFromPlayer,
			LaserDuration = 2f,
			Duration = 4f,
			WallBulletFireRate = 5f
		}
	};

	[Header("LHB Test")]
	[HideInInspector]
	public Boss15LHBAttackMode LHB_TestOnlyAttackMode;

	[Range(0f, 4f)]
	public int LHB_TestOnlyAttackSegmentNumber;

	[HideInInspector]
	[Header("LHB P1 - DoubleLaserCenterMove")]
	public Boss15LHBDoubleLaserCenterMoveSettings LHB_P1DoubleLaserCenterMove = new Boss15LHBDoubleLaserCenterMoveSettings();

	[HideInInspector]
	[Header("LHB P1 - DoubleLaserLineCenterMove")]
	public Boss15LHBDoubleLaserLineCenterMoveSettings LHB_P1DoubleLaserLineCenterMove = new Boss15LHBDoubleLaserLineCenterMoveSettings();

	[Header("LHB P1 - DoubleLaserSplitFromPlayer")]
	[HideInInspector]
	public Boss15LHBDoubleLaserSplitFromPlayerSettings LHB_P1DoubleLaserSplitFromPlayer = new Boss15LHBDoubleLaserSplitFromPlayerSettings();

	[HideInInspector]
	[Header("LHB P2 - QuadLaserBackSweepToPlayer")]
	public Boss15LHBQuadLaserBackSweepToPlayerSettings LHB_P2QuadLaserBackSweepToPlayer = new Boss15LHBQuadLaserBackSweepToPlayerSettings();

	[Header("LHB P2 - RadialLaserCenterMove")]
	[HideInInspector]
	public Boss15LHBRadialLaserCenterMoveSettings LHB_P2RadialLaserCenterMove = new Boss15LHBRadialLaserCenterMoveSettings();

	[Header("LHB P2 - QuadLaserSplitFromPlayer")]
	[HideInInspector]
	[FormerlySerializedAs("LHB_P2SequentialQuadLaserBackSweepToPlayer")]
	[FormerlySerializedAs("LHB_P2QuadLaserParallelLineCenterMove")]
	public Boss15LHBQuadLaserSplitFromPlayerSettings LHB_P2QuadLaserSplitFromPlayer = new Boss15LHBQuadLaserSplitFromPlayerSettings();

	[FormerlySerializedAs("LHB_P2WallBulletDamage")]
	[Header("LHB Rebound Bullet Common")]
	[HideInInspector]
	public float LHB_WallBulletDamage = 10f;

	[FormerlySerializedAs("LHB_P2WallBulletSpeedMin")]
	[HideInInspector]
	public float LHB_WallBulletSpeedMin = 2f;

	[FormerlySerializedAs("LHB_P2WallBulletSpeedMax")]
	[HideInInspector]
	public float LHB_WallBulletSpeedMax = 3f;

	[FormerlySerializedAs("LHB_P2WallBulletLifeTime")]
	[HideInInspector]
	public float LHB_WallBulletLifeTime = 4f;

	[FormerlySerializedAs("LHB_P2WallBulletSpawnBackDistance")]
	[HideInInspector]
	public float LHB_WallBulletSpawnBackDistance = 0.5f;

	[FormerlySerializedAs("LHB_P2WallBulletRandomAngle")]
	[HideInInspector]
	public float LHB_WallBulletRandomAngle = 20f;

	[HideInInspector]
	[FormerlySerializedAs("LHB_P2WallBulletHeight")]
	public float LHB_WallBulletHeight = -0.5f;

	[Header("LHB Wall Bullet (Legacy Extra Params)")]
	public bool LHB_ExtraWallBulletEnabled = true;

	[Min(0f)]
	public float LHB_ExtraWallBulletFireRate = 18f;

	[Min(0f)]
	public int LHB_ExtraWallBulletCountPerFire = 1;

	[Min(0f)]
	public float LHB_ExtraWallBulletDamage = 5f;

	[Min(0f)]
	public float LHB_ExtraWallBulletSpeedMin = 0.4f;

	[Min(0f)]
	public float LHB_ExtraWallBulletSpeedMax = 0.9f;

	[Min(0f)]
	public float LHB_ExtraWallBulletLifeTime = 1.2f;

	[Min(0f)]
	public float LHB_ExtraWallBulletSpawnBackDistance = 0.5f;

	[Min(0f)]
	public float LHB_ExtraWallBulletRandomAngle = 20f;

	public float LHB_ExtraWallBulletHeight = -0.5f;

	[SerializeField]
	[HideInInspector]
	private bool LHB_LegacyAttackModeSettingsMigrated;

	[SerializeField]
	[HideInInspector]
	private bool LHB_AttackPatternLaserDurationMigrated;

	[HideInInspector]
	public float LHB_P2QuadLaserOuterStartAngleToPlayer = 135f;

	[HideInInspector]
	public float LHB_P2QuadLaserInnerStartAngleToPlayer = 150f;

	[HideInInspector]
	public float LHB_P2QuadLaserOuterStopAngleToPlayer = 45f;

	[HideInInspector]
	public float LHB_P2QuadLaserInnerStopAngleToPlayer = 20f;

	[HideInInspector]
	public float LHB_P2QuadLaserOuterInitialRotateSpeed = 10f;

	[HideInInspector]
	public float LHB_P2QuadLaserInnerInitialRotateSpeed;

	[HideInInspector]
	public float LHB_P2QuadLaserOuterRotateAcceleration = 20f;

	[HideInInspector]
	public float LHB_P2QuadLaserInnerRotateAcceleration = 30f;

	[HideInInspector]
	public float LHB_P2QuadLaserMaxRotateSpeed = 45f;

	[HideInInspector]
	public float LHB_SecondWaveDuration = 4f;

	[HideInInspector]
	public float LHB_SecondWaveInitialAngleOffset = 45f;

	[HideInInspector]
	public float LHB_SecondWaveLaserAngleOffset = 20f;

	[HideInInspector]
	public float LHB_SecondWaveLaserRotateSpeed = 45f;

	[HideInInspector]
	public float LHB_SecondWaveLaserSlowdownTriggerAngle = 10f;

	[HideInInspector]
	public float LHB_SecondWaveLaserSlowdownRate = 30f;

	[HideInInspector]
	public float LHB_SecondWaveLaserMinRotateSpeed = 22.5f;

	[HideInInspector]
	public float LHB_SecondWaveCenterMoveSpeedRatio = 0.5f;

	[HideInInspector]
	public float LHB_SecondWaveCenterMoveStopDistance = 0.1f;

	[HideInInspector]
	public float LHB_ThirdWaveDuration = 4f;

	[HideInInspector]
	public float LHB_ThirdWaveInitialAngleOffset = 45f;

	[HideInInspector]
	public int LHB_ThirdWaveLaserCount = 4;

	[HideInInspector]
	public float LHB_ThirdWaveLaserRotateSpeed = 45f;

	[HideInInspector]
	public float LHB_ThirdWaveLaserSlowdownTriggerAngle = 10f;

	[HideInInspector]
	public float LHB_ThirdWaveLaserSlowdownRate = 30f;

	[HideInInspector]
	public float LHB_ThirdWaveLaserMinRotateSpeed = 22.5f;

	[HideInInspector]
	public float LHB_ThirdWaveCenterMoveSpeedRatio = 0.7f;

	[HideInInspector]
	public float LHB_ThirdWaveCenterMoveStopDistance = 0.1f;

	[Header("破魔剑连砍带投掷")]
	public float SBD_Damage;

	[Min(1f)]
	[Header("SBD Phase 1 Slash")]
	public int SBD_P1SlashCount = 3;

	[Min(1f)]
	public int SBD_P1BladeWaveCount = 1;

	[Range(0f, 360f)]
	public float SBD_P1BladeWaveTotalAngle;

	[Header("SBD Phase 2 Slash")]
	[Min(1f)]
	public int SBD_SlashCount = 3;

	[Min(0f)]
	[Header("SBD Slash Cadence")]
	public float SBD_ChargeDuration = 1.2f;

	[Min(0f)]
	public float SBD_FirstSlashChargeExtraDuration = 0.4f;

	[Min(0f)]
	public float SBD_WarningTurnDuration = 0.8f;

	[Min(0f)]
	public float SBD_WarningLockBeforeSlashTime = 0.1f;

	[Min(0f)]
	public float SBD_SlashStopDuration = 0.12f;

	[Min(0f)]
	public float SBD_WandSlashDuration = 0.18f;

	[Min(0f)]
	public float SBD_SlashGapDuration = 0.25f;

	[Min(0f)]
	public float SBD_BetweenSlashFaceTurnDuration = 0.12f;

	[Min(0f)]
	public float SBD_AfterLastSlashEndDelay = 0.6f;

	[Tooltip("首轮法杖脱手飘到挥剑准备位置的时间；到位后再显现剑身。")]
	[Header("SBD Slash Wand Visual Timing")]
	[Min(0f)]
	public float SBD_WandMoveToSlashStartDuration = 0.25f;

	[Tooltip("手从起手转杖时就开始移向剑柄，在剑身完全展开前此秒数握到位；最多提前到剑身开始显现时。")]
	[FormerlySerializedAs("SBD_WandFirstGripBlendDuration")]
	[Min(0f)]
	public float SBD_WandFirstGripFinishLeadTime = 0.5f;

	[Min(0f)]
	public float SBD_WandBladeFadeInDuration = 0.35f;

	[Tooltip("首轮变剑额外增加的时间，同时延长剑身显现和首刀前摇。")]
	[Min(0f)]
	public float SBD_WandTransformExtraDuration = 0.25f;

	[Min(0f)]
	public float SBD_WandBladeFadeOutDuration = 0.35f;

	[Min(0f)]
	public float SBD_WandReturnDelay = 0.2f;

	[Min(0f)]
	public float SBD_WandReturnToHandDuration = 0.18f;

	[Tooltip("P1 最后一刀后，双手和法杖同时平滑归位的时间；与剑身淡出同时开始。")]
	[Min(0f)]
	public float SBD_P1EndTransitionDuration = 0.55f;

	[Min(0f)]
	public float SBD_P1BladeFadeOutDuration = 0.16f;

	[Range(0.1f, 0.9f)]
	[Tooltip("P1 收招旋转在总过渡时间的此比例内转过目标角度，剩余时间回弹。")]
	public float SBD_P1EndRotationFinishRatio = 0.45f;

	[Range(0f, 30f)]
	public float SBD_P1EndRotationOvershootAngle = 12f;

	[Min(0f)]
	[Tooltip("破魔剑技能期间 Boss 主动移动的总倍率，与蓄力和转剑后退的阶段倍率相乘；不影响飞剑、收剑和后坐力。")]
	[Header("SBD Slash Movement")]
	public float SBD_SkillMoveSpeedRatio = 0.9f;

	[Min(0f)]
	public float SBD_ChargeMoveSpeedRatio = 0.25f;

	[Min(0f)]
	public float SBD_MoveSpeedRatioLerpDuration = 0.25f;

	[Min(0f)]
	public float SBD_SelfKnockbackSpeed = 2f;

	[Min(0f)]
	[Header("SBD Slash Shape")]
	public float SBD_SlashSectorRadius = 5f;

	[Range(0f, 360f)]
	public float SBD_SlashSectorAngle = 90f;

	public float SBD_SlashKnockback = 3f;

	[Min(0f)]
	[Tooltip("挥砍和甩剑前旋转命中玩家时，在沿挥砍方向的击退外，叠加从 Boss 指向玩家的推力。")]
	public float SBD_SlashOutwardKnockback = 3f;

	[Min(0f)]
	public int SBD_BladeWaveRebouCount;

	public float SBD_SkillEndBonusWaitTime;

	[Header("SBD Slash Damage Box")]
	[HideInInspector]
	public bool SBD_ShowSlashBoxDamageGizmos = true;

	[Min(0f)]
	public float SBD_SlashBoxLength = 5f;

	[Min(0f)]
	public float SBD_SlashBoxWidth = 1.2f;

	[Tooltip("伤害框沿剑尖方向前移的世界距离，不改变长度和宽度。")]
	[Min(0f)]
	public float SBD_SlashBoxForwardOffset = 0.3f;

	[HideInInspector]
	[Min(0f)]
	public float SBD_SlashBoxGizmoHoldDuration = 0.35f;

	[Min(1f)]
	[Header("SBD Throw Blade Bullet")]
	public int SBD_BladeWaveCount = 1;

	[Range(0f, 360f)]
	public float SBD_BladeWaveTotalAngle;

	[Min(0f)]
	[Tooltip("P1/P2 每刀的刀波速度偏差（米/秒）：沿挥砍方向从原速度 +X 逐渐降到 -X。单颗刀波保持原速，偏差会限制在不让子弹停下的范围内。")]
	public float SBD_BladeWaveSpeedVariation = 1.5f;

	[HideInInspector]
	[Min(0f)]
	public float SBD_BladeWaveRandomAngle;

	[Min(0.01f)]
	[HideInInspector]
	public float SBD_BladeWaveBulletScale = 1f;

	[HideInInspector]
	[Min(0f)]
	public float SBD_ThrowBladeSpawnDistance = 1.5f;

	[HideInInspector]
	public float SBD_ThrowBladeHeight = -0.3f;

	[Min(0f)]
	[Tooltip("P1 挥砍结束后、旋转甩剑前的停顿；P2 使用固定停顿及穿波反应时间。")]
	[Header("SBD Throw Blade Finisher")]
	public float SBD_ThrowBladeHoldDuration = 0.25f;

	[Min(0f)]
	[FormerlySerializedAs("SBD_P2ThrowBladeOutsideSectorHoldDuration")]
	[Tooltip("P2 最后一刀结束后开始转剑前的固定停顿。")]
	public float SBD_P2ThrowBladeHoldDuration = 0.3f;

	[Tooltip("最后一波刀波与玩家的半径差小于此值时判定穿波，也检测跨帧越过。")]
	[Min(0f)]
	public float SBD_P2BladeWavePassageTolerance = 0.5f;

	[FormerlySerializedAs("SBD_P2ThrowBladeInsideSectorHoldDuration")]
	[Min(0f)]
	[Tooltip("刀波到达玩家所在半径且玩家位于扇形内时，至少再转剑等待这些秒数才允许甩出。")]
	public float SBD_P2BladeWavePassageExtraTime = 0.6f;

	[Tooltip("刀波到达玩家所在半径且玩家位于扇形外时，给绕圈玩家追加的转剑准备时间。")]
	[Min(0f)]
	public float SBD_P2BladeWaveOutsideExtraTime = 0.9f;

	[Min(0f)]
	public float SBD_ThrowBladeSpinSpeed = 720f;

	[Min(0f)]
	public float SBD_ThrowBladeSpinCircleCount = 1f;

	[Range(0f, 180f)]
	public float SBD_ThrowBladeReleaseAngle = 10f;

	[Min(0f)]
	[Tooltip("甩剑出手时，剑中心距玩家小于此距离开始增加向外偏转；越近越强。设为 0 关闭距离贡献。")]
	public float SBD_ThrowBladeSoftAvoidDistance = 6f;

	[Tooltip("出手前剑朝向与剑中心至玩家方向的夹角小于此值时，增加向外偏转；越正对玩家越强。设为 0 关闭角度贡献。")]
	[Range(0f, 90f)]
	public float SBD_ThrowBladeSoftAvoidAngle = 20f;

	[Tooltip("甩剑向玩家外侧偏转的最大角度；距离和夹角各贡献一半，出手后路线固定。设为 0 关闭软保。")]
	[Range(0f, 20f)]
	public float SBD_ThrowBladeSoftAvoidMaxAngle = 12f;

	[Min(0f)]
	public float SBD_ThrowBladePrepareRetreatMoveSpeedRatio = 1f;

	[Min(0f)]
	public float SBD_ThrowBladeFlySpeed = 12f;

	[Tooltip("甩出的飞剑与玩家距离小于此值时动态减速，越近减得越多，远离后恢复；不影响收剑。")]
	[Min(0f)]
	public float SBD_ThrowBladePlayerSlowDistance = 5f;

	[Tooltip("贴近玩家时最多减少的飞行速度（米/秒），作用于墙距修正后的速度；至少保留原速度的 25%，避免停滞。")]
	[Min(0f)]
	public float SBD_ThrowBladePlayerMaxSpeedReduction = 6f;

	[Tooltip("沿出手方向到墙的基准距离：速度倍率为墙距/基准距离，再限制在最小和最大倍率内。设为 0 关闭修正，探测不到墙时保持原速。")]
	[Min(0f)]
	public float SBD_ThrowBladeSpeedReferenceDistance = 10f;

	[Range(0.01f, 1f)]
	public float SBD_ThrowBladeMinFlySpeedRatio = 0.5f;

	[Min(1f)]
	public float SBD_ThrowBladeMaxFlySpeedRatio = 1.5f;

	[Min(0f)]
	public float SBD_ThrowBladeReleaseSelfKnockbackSpeed = 28f;

	[Min(0f)]
	public float SBD_ThrowBladeReleaseSelfKnockbackDuration = 0.38f;

	[Min(0f)]
	public float SBD_ThrowBladeBossBoundsPadding = 1f;

	[Min(0f)]
	public float SBD_ThrowBladeWallHoldDuration = 0.35f;

	[Tooltip("飞剑 Lerp 回手的最短时间；实际时长为距离/回手速度，近处缩短、远处延长，但不低于此值。")]
	[Min(0f)]
	public float SBD_ThrowBladeReturnDuration = 0.15f;

	[Min(0.01f)]
	[Tooltip("计算 Lerp 回手时长的平均速度（米/秒）。回手开始时按距离确定时长，运动仍使用原来的缓动。")]
	public float SBD_ThrowBladeReturnSpeed = 20f;

	[Min(0.01f)]
	[Tooltip("回收时距离握点小于此值开始淡出剑身，接到手中时只保留法杖。")]
	public float SBD_ThrowBladeReturnBladeFadeDistance = 3f;

	[Min(0f)]
	public float SBD_ThrowBladePlayerKnockback = 14f;

	[Tooltip("基准距离内的回收旋转圈数；更远时按距离比例增加，并向上取整以对齐接剑角度。")]
	[Min(0f)]
	public float SBD_ThrowBladeReturnSpinCircleCount = 2f;

	[Min(0.01f)]
	public float SBD_ThrowBladeReturnSpinReferenceDistance = 8f;

	[Tooltip("回收旋转的最低角速度（度/秒），距离远时自动补整圈保证此速度；基础圈数为 0 时不强制补圈。")]
	[Min(0f)]
	public float SBD_ThrowBladeReturnMinSpinSpeed = 540f;

	[Min(0f)]
	[Tooltip("接剑时手和实际回收目标一起抬高的距离。")]
	[Header("SBD Catch Blade")]
	public float SBD_ThrowBladeCatchRaiseHeight = 0.3f;

	[Min(0f)]
	[Tooltip("飞剑回收前提前多少秒抬手。")]
	public float SBD_ThrowBladeCatchRaiseDuration = 0.2f;

	[Tooltip("接住法杖时继续转过的最大角度；衔接回收末端速度，然后减速回弹。")]
	[Range(0f, 60f)]
	public float SBD_ThrowBladeCatchOvershootAngle = 18f;

	[Tooltip("接住后的制动时间上限；高速回手时自动缩短，避免转过的角度超过上限。")]
	[Min(0f)]
	public float SBD_ThrowBladeCatchBrakeDuration = 0.08f;

	[Min(0f)]
	[Tooltip("回弹时间；过短时自动延长，保证回弹峰值转速不超过回收末端。")]
	public float SBD_ThrowBladeCatchReboundDuration = 0.14f;

	[Min(0f)]
	public float SBD_ThrowBladeCatchLowerDuration = 0.18f;

	[Min(0f)]
	[Tooltip("接住法杖时沿回收来向产生的身体后坐力初速度与衰减时间。")]
	public float SBD_ThrowBladeCatchSelfKnockbackSpeed = 8f;

	[Min(0f)]
	public float SBD_ThrowBladeCatchSelfKnockbackDuration = 0.18f;

	[HideInInspector]
	[Min(0f)]
	public float SBD_ThrowBladeReturnFadeOutDuration = 0.12f;

	[Min(0f)]
	public float SBD_ThrowBladeMaxFlyDistance = 30f;

	[Header("SBD Throw Blade Wall Stick")]
	[Min(0f)]
	public float SBD_ThrowBladeWallInsertDepth = 0.75f;

	[Range(0f, 45f)]
	public float SBD_ThrowBladeWallInsertRandomAngle = 8f;

	[Min(0f)]
	public float SBD_ThrowBladeWallStickSpinSpeedTolerance = 180f;

	[Min(0f)]
	public float SBD_ThrowBladeWallStickMinSpinSpeed = 360f;

	[Min(0f)]
	public float SBD_ThrowBladeWallStickMaxSpinSpeed = 1080f;

	[Min(0f)]
	public float SBD_ThrowBladeWallStickRotationLerpDuration = 0.08f;

	[Min(0f)]
	public float SBD_ThrowBladeWallPrePullDelay = 0.18f;

	[Min(0f)]
	public float SBD_ThrowBladeWallPrePullDuration = 0.12f;

	[Min(0f)]
	public float SBD_ThrowBladeWallPrePullDistance = 0.25f;

	[Range(0f, 1f)]
	public float SBD_ThrowBladeWallPrePullAngleReduceRatioMin = 0.35f;

	[Range(0f, 1f)]
	public float SBD_ThrowBladeWallPrePullAngleReduceRatioMax = 0.75f;

	[Header("SBD Throw Blade Wall Hit")]
	[Min(0f)]
	public int SBD_ThrowBladeWallHitMissileCount = 6;

	[Min(0f)]
	public float SBD_ThrowBladeWallHitMissileSpeedMin = 4f;

	[Min(0f)]
	public float SBD_ThrowBladeWallHitMissileSpeedMax = 8f;

	[HideInInspector]
	[Min(0f)]
	public float SBD_ThrowBladeWallHitMissileRandomAngle = 15f;

	[Min(0f)]
	public int SBD_ThrowBladeWallHitMissileReboundCount;

	[FormerlySerializedAs("SBD_ThrowBladeWallHitMissileSpawnBackDistance")]
	[HideInInspector]
	[Min(0f)]
	public float SBD_ThrowBladeWallHitMissileSpawnCenterDistance = 1f;

	[HideInInspector]
	public float SBD_ThrowBladeWallHitMissileHeight = -0.5f;

	[Min(0f)]
	public float SBD_ThrowBladeWallHitEffectScale = 1f;

	public ShockParam SBD_ThrowBladeWallHitShock = new ShockParam(0.18f, 22f, 0.3f);

	[Header("SBD Wand")]
	[Tooltip("法杖根节点围绕 Boss 的轨迹半径；剑柄会从根节点向内延伸，半径过小会让柄尾越过身体中线。")]
	[Min(0f)]
	public float SBD_WandDistance = 3f;

	[Tooltip("挥砍和甩剑准备共用的旋转中心 Y 偏移。")]
	public float SBD_WandAttackHeightOffset = 0.3f;

	[Tooltip("甩剑准备时额外增加的公转半径，在准备阶段平滑展开。")]
	[Min(0f)]
	public float SBD_ThrowBladeOrbitExtraDistance = 0.25f;

	[Header("陨石坠落")]
	[Tooltip("举杖蓄力完成后的基础攻击时间，不包含举杖和收杖演出。测试 P2 圈轰炸期间 RandomMeteor 在此时间内继续发射，到点后停发；追加时间用于等待测试批次及已开始的攻击完成后收尾。")]
	[FormerlySerializedAs("MS_RandomMeteorDuration")]
	[FormerlySerializedAs("MS_Mode3Duration")]
	[Min(0f)]
	public float MS_SkillDuration = 5f;

	[Min(0f)]
	public float MS_AfterLastWaveEndDelay = 0.2f;

	public float MS_SkillEndBonusWaitTime;

	[Min(0f)]
	[Tooltip("技能开始后用 X 秒举起法杖并播放蓄力粒子，完成前不产生陨石或落点预警。设为 0 时立即进入攻击。")]
	[Header("MS 举杖蓄力演出")]
	public float MS_WandRaiseDuration = 1f;

	[Tooltip("法杖相对起始握持位置向上抬起的距离（米）。")]
	[Min(0f)]
	public float MS_WandRaiseHeight = 0.5f;

	[Tooltip("举杖完成后的世界 Z 轴角度，0 表示杖尖朝上；攻击期间保持该姿态。")]
	public float MS_WandRaisedZAngle;

	[Tooltip("攻击及落点预警收尾后，法杖回到手部的时间。收杖开始时停止发射并立即清除全部蓄力粒子，收杖完成后进入下一技能等待。")]
	[Min(0f)]
	public float MS_WandReturnDuration = 0.35f;

	[Tooltip("启用后，P2 使用临近基础技能结束的定次圆环轰炸，与旧 P2 共用反玩家方向扇区选点参数；关闭后恢复原来的首次延迟与重复间隔。")]
	[Header("MS P2 测试轰炸（临时）")]
	public bool MS_UseTestP2Attack;

	[Tooltip("测试轰炸在基础技能时间结束前多少秒开始，以 MS_SkillDuration 为基准，不包含追加延时。")]
	[Min(0f)]
	public float MS_TestP2StartBeforeEnd = 2f;

	[Tooltip("测试圆环轰炸各批次之间的间隔（秒）。")]
	[Min(0.01f)]
	public float MS_TestP2AttackInterval = 1f;

	[Tooltip("测试圆环轰炸的计划批次数，每次选择一个中心释放完整圆环；反玩家方向扇区内找不到满足中心间距的候选时跳过该批次。")]
	[Min(0f)]
	public int MS_TestP2AttackCount = 3;

	[Min(0f)]
	[Tooltip("相邻两次成功生成的测试轰炸中心之间的最小距离（米），用于避免连续轰炸堆在同一区域。")]
	public float MS_TestP2MinCenterSpacing = 6f;

	[Tooltip("P2 测试模式在基础技能时间上增加的持续时间，仅用于维持技能状态与圈轰炸收尾，不延长 RandomMeteor 的发射时间；随机陨石仅在 MS_SkillDuration 内发射。")]
	[Min(0f)]
	public float MS_TestP2ExtraDuration = 3f;

	[Header("MS RingMeteor (P2 追加攻击)")]
	[Tooltip("P2 首轮 RingMeteor 从举杖完成后计时的延迟 Y；设为 0 时举杖完成即触发。后续各轮使用重复间隔。")]
	[Min(0f)]
	public float MS_RingMeteorFirstDelay = 1f;

	[Tooltip("P2 首轮之后，每隔 X 秒启动一轮完整的 RingMeteor，即 Y、Y+X、Y+2X 秒触发；设为 0 时关闭追加攻击。各轮独立锁定中心，可以同时进行。")]
	[Min(0f)]
	public float MS_RingMeteorRepeatInterval = 2f;

	[Min(0f)]
	[Tooltip("旧 P2 模式每次启动一轮 RingMeteor 后暂停 RandomMeteor 的秒数，包含常规陨石和贴身批次；设为 0 时不暂停。测试 P2 不使用此暂停参数，只按基础技能时间停止随机陨石。")]
	public float MS_RandomMeteorPauseAfterRingDuration = 1f;

	[Min(1f)]
	[FormerlySerializedAs("MS_Mode2WaveCount")]
	public int MS_RingMeteorWaveCount = 4;

	[Tooltip("旧 P2 与测试 P2 共用：以场地中心朝向玩家的反方向为基准，在 ±X 度扇区内随机选择圆环中心，并优先选择离玩家更远的落点。")]
	[Range(0f, 90f)]
	public float MS_RingMeteorCenterAngleRange = 45f;

	[Tooltip("旧 P2 与测试 P2 共用：圆环中心距场地中心的最大距离（米）；落点还会受场地边界限制。每轮选定后固定，不跟随玩家。")]
	[Min(0f)]
	public float MS_RingMeteorCenterSpawnRadius = 5f;

	[FormerlySerializedAs("MS_Mode2CenterFollowDuration")]
	[Tooltip("固定中心预警出现后，中心陨石开始发射的延迟；仅影响发射时机，中心位置从本轮开始就固定。")]
	[FormerlySerializedAs("MS_RingMeteorCenterFollowDuration")]
	[Min(0f)]
	public float MS_RingMeteorCenterLaunchDelay = 0.35f;

	[Tooltip("RingMeteor 落点预警时间；实际陨石在预警结束时落地。中心陨石在发射延迟结束后生成。")]
	[Min(0f)]
	[FormerlySerializedAs("MS_Mode2MeteorWarningDuration")]
	public float MS_RingMeteorWarningDuration = 1.2f;

	[Tooltip("RingMeteor 单颗陨石的伤害半径，同时用于预警和陨石落地特效。")]
	[Min(0f)]
	[FormerlySerializedAs("MS_Mode2MeteorDamageRadius")]
	public float MS_RingMeteorDamageRadius = 1f;

	[Tooltip("RingMeteor 实际陨石的垂直下落速度，生成高度由速度乘以剩余预警时间决定。")]
	[FormerlySerializedAs("MS_Mode2MeteorFallSpeed")]
	[Min(0.0001f)]
	public float MS_RingMeteorFallSpeed = 5f;

	[Tooltip("RingMeteor 爆炸粒子的尺寸倍率，在伤害半径缩放后应用。")]
	[FormerlySerializedAs("MS_Mode2MeteorExplosionScale")]
	[Min(0.01f)]
	public float MS_RingMeteorExplosionScale = 0.5f;

	[Tooltip("陨石本体外观尺寸倍率，1 为基准大小；通过 ForceScale 覆盖伤害缩放，不改变伤害半径或爆炸尺寸。")]
	[Min(0.01f)]
	public float MS_RingMeteorVisualScale = 1f;

	[FormerlySerializedAs("MS_Mode2Damage")]
	public float MS_RingMeteorDamage = 8f;

	[FormerlySerializedAs("MS_Mode2Knockback")]
	[Min(0f)]
	public float MS_RingMeteorKnockback = 1.5f;

	[FormerlySerializedAs("MS_Mode2RingRadiusInterval")]
	[Min(0f)]
	public float MS_RingMeteorRingRadiusInterval = 2f;

	[FormerlySerializedAs("MS_Mode2MeteorCircumferenceSpacing")]
	[Min(0.01f)]
	public float MS_RingMeteorCircumferenceSpacing = 2f;

	[FormerlySerializedAs("MS_Mode2RingWaveInterval")]
	[Min(0f)]
	public float MS_RingMeteorRingWaveInterval = 0.35f;

	[Header("MS RandomMeteor (P1/P2 基础攻击)")]
	[Tooltip("RandomMeteor 的基础频率占当前阶段目标频率的比例，包含常规陨石和贴身批次；0.5 表示从目标频率的一半起步，1 表示立即满速。")]
	[Range(0f, 1f)]
	public float MS_RandomMeteorBaseFrequencyRatio = 0.5f;

	[Tooltip("从举杖完成后计时，在 X 秒内将 RandomMeteor 发射频率从基础频率线性提升至当前阶段目标值，包含常规陨石和贴身批次；设为 0 时立即满速。")]
	[Min(0f)]
	public float MS_RandomMeteorRampUpDuration = 2f;

	[FormerlySerializedAs("MS_Mode3MeteorsPerSecond")]
	[FormerlySerializedAs("MS_RandomMeteorsPerSecond")]
	[Tooltip("P1 满速时每秒尝试生成的常规随机陨石数量，不包含贴身批次。")]
	[Min(0f)]
	public float MS_P1RandomMeteorsPerSecond = 3f;

	[Min(0f)]
	[Tooltip("P2 满速时每秒尝试生成的常规随机陨石数量，与 P1 独立配置；降低此值可减少与 RingMeteor 的重叠。")]
	public float MS_P2RandomMeteorsPerSecond = 1.5f;

	[Min(0f)]
	[FormerlySerializedAs("MS_Mode3SpawnRadius")]
	[Tooltip("常规随机陨石落点的外半径 X，生成中心实时跟随玩家。")]
	public float MS_RandomMeteorSpawnRadius = 8f;

	[Min(0f)]
	[Tooltip("常规随机陨石落点的内半径 Y，落点只在 Y 到 X 的圆环内选择；不限制贴身批次。")]
	public float MS_RandomMeteorMinSpawnRadius = 2f;

	[Tooltip("所有 RandomMeteor 落点之间的最小中心距离，常规陨石和贴身批次共用；设为 0 时关闭。")]
	[Min(0f)]
	public float MS_RandomMeteorMinSpacing = 1.5f;

	[Tooltip("陨石落地后继续保留落点间距的时间，避免爆炸尚未结束就重复落在附近。")]
	[Min(0f)]
	public float MS_RandomMeteorSpacingHoldDuration = 0.5f;

	[FormerlySerializedAs("MS_Mode3MeteorDamageRadius")]
	[Min(0f)]
	[Tooltip("单颗陨石的爆炸伤害半径，同时控制预警圈和落地特效范围。")]
	public float MS_RandomMeteorDamageRadius = 1.2f;

	[Min(0.01f)]
	[FormerlySerializedAs("MS_Mode3MeteorExplosionScale")]
	[Tooltip("落地爆炸粒子的尺寸倍率，在伤害半径缩放后应用；0.5 为原效果的一半，不改变预警圈和伤害范围。")]
	public float MS_RandomMeteorExplosionScale = 0.5f;

	[Min(0.01f)]
	[Tooltip("陨石本体外观尺寸倍率，1 为基准大小；通过 ForceScale 覆盖伤害缩放，不改变伤害半径或爆炸尺寸。")]
	public float MS_RandomMeteorVisualScale = 1f;

	[FormerlySerializedAs("MS_Mode3Damage")]
	[Tooltip("RandomMeteor 每颗陨石的伤害，包含额外威胁陨石。")]
	[Min(0f)]
	public float MS_RandomMeteorDamage = 65f;

	[Tooltip("RandomMeteor 陨石命中时的击退力度。")]
	[Min(0f)]
	[FormerlySerializedAs("MS_Mode3Knockback")]
	public float MS_RandomMeteorKnockback = 6f;

	[Tooltip("P1 满速时贴身批次的间隔，起步阶段随加速进度降低频率；设为 0 时关闭。")]
	[FormerlySerializedAs("MS_RandomMeteorThreatInterval")]
	[Min(0f)]
	[FormerlySerializedAs("MS_Mode3ThreatMeteorInterval")]
	public float MS_P1RandomMeteorThreatInterval = 1f;

	[Min(0f)]
	[Tooltip("P2 满速时贴身批次的间隔，与 P1 独立配置，同样参与起步加速；设为 0 时关闭。")]
	public float MS_P2RandomMeteorThreatInterval = 2f;

	[Tooltip("P2 每次 RingMeteor 起手后，降低贴身随机陨石频率的持续时间；再次起手会延长保护。设为 0 关闭。")]
	[Min(0f)]
	public float MS_RingThreatProtectionDuration = 3f;

	[Range(0f, 1f)]
	[Tooltip("保护期间贴身随机陨石的频率倍率，0.1 为原来的十分之一；0 为暂停，1 为不降频。外围随机陨石不受此参数影响。")]
	public float MS_RingThreatFrequencyRatio = 0.1f;

	[FormerlySerializedAs("MS_Mode3ThreatMeteorRadius")]
	[Tooltip("贴身批次离玩家的最大距离 X；每颗独立随机方向和 0 到 X 范围内的落点距离，不是爆炸半径。")]
	[Min(0f)]
	public float MS_RandomMeteorThreatRadius = 2f;

	[Min(0f)]
	[Tooltip("每批贴身陨石的目标数量，每颗独立选点；区域内找不到满足最小间距的位置时会少发。")]
	public int MS_RandomMeteorThreatCount = 3;

	[FormerlySerializedAs("MS_Mode3MeteorFallDuration")]
	[Tooltip("陨石从生成到落地的时间，同时作为地面预警时间。")]
	[Min(0.0001f)]
	public float MS_RandomMeteorFallDuration = 1.4f;

	[FormerlySerializedAs("MS_Mode3MeteorFallSpeed")]
	[Tooltip("陨石的垂直下落速度；生成高度由速度乘以下落时间决定。")]
	[Min(0.0001f)]
	public float MS_RandomMeteorFallSpeed = 5f;

	[Header("一大堆蝴蝶")]
	public float BFS_Damage;

	[Tooltip("蝴蝶专用染色后缀，例如 Boss15；留空使用原 Monster 染色。对应资源需自行注册。最多 29 个 UTF-8 字节。")]
	public string BFS_ButterflySpecialColorName = "";

	[Tooltip("开场举杖蓄力时间，蓄力及发射期间均不移动；不占用 BFS_Duration 的攻击时间。")]
	[Min(0f)]
	public float BFS_WandRaiseDuration = 1f;

	[Min(0f)]
	public float BFS_WandRaiseHeight = 0.5f;

	public float BFS_WandRaisedZAngle;

	[Tooltip("首波朝向玩家的顺逆两列，在第一段起点之后和终点之前各留一道缺口；短段重叠时合并。其他列和后续路段不受影响。")]
	public bool BFS_FirstWaveSoftProtection = true;

	[Min(0f)]
	public float BFS_Duration = 5f;

	[Min(0f)]
	public float BFS_FireRate = 2f;

	[Min(1f)]
	public int BFS_ButterflyCountPerRing = 12;

	[Min(0f)]
	public float BFS_RingRadius = 2.5f;

	[Tooltip("P1 蝴蝶和 9051 两组弹列的整体转速，单位为度/秒。")]
	[Min(0f)]
	public float BFS_RingRotateSpeed = 45f;

	[Min(0f)]
	[Tooltip("P2 蝴蝶和 9051 两组弹列的整体转速，单位为度/秒。")]
	public float BFS_P2RingRotateSpeed = 75f;

	[Min(0f)]
	public float BFS_ButterflySpeed = 15f;

	[Min(0.0001f)]
	public float BFS_ButterflyLifeTime = 3.5f;

	[Min(0f)]
	public float BFS_ButterflyHeight;

	[Min(1f)]
	[Tooltip("在蝴蝶当前按伤害缩放后的尺寸上再乘此倍率；1 保持当前大小，2 放大为当前的两倍。")]
	public float BFS_ButterflySizeMultiplier = 2f;

	[Min(0f)]
	public int BFS_SplitCount = 3;

	[Min(0f)]
	public float BFS_SplitDamageRatio = 0.33f;

	[Min(0f)]
	public float BFS_CenterMoveSpeedRatio = 0.5f;

	[Min(0f)]
	public float BFS_CenterMoveStopDistance = 0.1f;

	public float BFS_SkillEndBonusWaitTime;

	[Header("BFS 内层 9051 子弹")]
	[Tooltip("9051 每列每秒的发射时机数，独立于蝴蝶频率；设为 0 时关闭。共用蝴蝶的列数、旋转方向、速度、存活时间、发射半径和伤害，高度另加 Z 偏移。")]
	[Min(0f)]
	public float BFS_InnerBulletFireRate = 18f;

	[Tooltip("9051 的最终尺寸倍率，1 为法术基准大小，0.5 为一半；覆盖按伤害缩放。")]
	[Min(0.01f)]
	public float BFS_InnerBulletScale = 0.5f;

	[Tooltip("9051 相对蝴蝶的世界 Z 偏移，直接加在蝴蝶 Z 上；0.05 会使 -0.3 变为 -0.25，让蝴蝶盖住内层子弹。")]
	public float BFS_InnerBulletZOffset = 0.05f;

	[Tooltip("9051 发射起点相对蝴蝶的世界 Y 偏移；0.05 表示向上偏移 0.05。")]
	public float BFS_InnerBulletYOffset = 0.05f;

	[Range(0f, 100f)]
	[Tooltip("每列在相邻两次顺逆交会之间生成一道缺口，缺口中心随机位置的百分比下限。开场两组重合，结束残段单独计算；不旋转时整次技能视为一段。")]
	public float BFS_InnerBulletGapMinPercent = 30f;

	[Range(0f, 100f)]
	[Tooltip("每段缺口中心随机位置的百分比上限；离散到发射时机后会限制位置，保证段首段尾各保留一发。")]
	public float BFS_InnerBulletGapMaxPercent = 70f;

	[Min(0f)]
	[Tooltip("P1 每道缺口连续跳过的发射次数，包含首波保护的两道缺口。过大时缩短以保留两端子弹，不足三发的短段不留缺口。设为 0 时持续发射。")]
	public int BFS_InnerBulletGapCount = 3;

	[Min(0f)]
	[Tooltip("P2 每道缺口连续跳过的发射次数，包含首波保护的两道缺口。设为 0 时持续发射。")]
	public int BFS_P2InnerBulletGapCount = 4;

	private Boss15SBDStage sbdStage;

	private int sbdCurrentSlashIndex;

	private float sbdStageTimer;

	private float sbdCurrentMoveSpeedRatio = 1f;

	private bool sbdNextFirstSlashClockwise;

	private bool sbdFirstSlashClockwiseThisCast;

	private bool sbdCurrentSlashClockwise;

	private Vector3 sbdSlashStartDirection = Vector3.right;

	private Vector3 sbdCurrentSlashDirection = Vector3.right;

	private Vector3 sbdPreparedSlashStartDirection = Vector3.right;

	private bool sbdSlashAimLocked;

	private Tween sbdWandMotionTween;

	private Vector3 sbdWandChargeStartPosition;

	private Quaternion sbdWandChargeStartRotation = Quaternion.identity;

	private bool sbdWandReturnStarted;

	private float sbdWandVisualStartAngleOffset;

	private float sbdWandVisualEndAngleOffset;

	private Vector3 sbdWandVisualStartPositionOffset;

	private Vector3 sbdWandVisualEndPositionOffset;

	private Vector3 sbdWandInertiaPositionOffset;

	private Vector3 sbdWandPostSlashVelocity;

	private float sbdWandPostSlashAngularVelocity;

	private float sbdWandPostSlashRecoveryTimer;

	private bool sbdWandChargeIsFirstSlash;

	private bool sbdWandFirstChargeBladeFadeInStarted;

	private bool sbdWandReturnFinished;

	private float sbdThrowBladeOrbitAngle;

	private Vector3 sbdThrowBladeOrbitPositionOffset;

	private float sbdThrowBladeSpinAccumulatedAngle;

	private float sbdThrowBladeSpinCurrentSpeed;

	private Vector3 sbdThrowBladeCenterPosition;

	private Vector3 sbdThrowBladeFlyDirection = Vector3.right;

	private float sbdThrowBladeFlyDistance;

	private bool sbdThrowBladeHasWallHit;

	private Vector3 sbdThrowBladeWallHitPoint;

	private Vector3 sbdThrowBladeWallHitNormal = Vector3.right;

	private float sbdThrowBladeWallInsertAngleOffset;

	private Vector3 sbdThrowBladeWallStickCenterPosition;

	private Quaternion sbdThrowBladeWallStickRotation = Quaternion.identity;

	private Vector3 sbdThrowBladeWallPrePullCenterPosition;

	private Quaternion sbdThrowBladeWallPrePullRotation = Quaternion.identity;

	private Vector3 sbdThrowBladeReleaseSelfKnockbackDirection = Vector3.zero;

	private float sbdThrowBladeReleaseSelfKnockbackTimer;

	private Vector3 sbdThrowBladeReturnStartPosition;

	private Quaternion sbdThrowBladeReturnStartRotation = Quaternion.identity;

	private float sbdThrowBladeReturnSpinSignedAngle;

	private float sbdThrowBladeFlyingSignedSpinSpeed;

	private bool sbdThrowBladeReturnParticlesStarted;

	private bool sbdThrowBladeWallStickPosePrepared;

	private bool sbdThrowBladeWallStickSpinSpeedAligned;

	private bool sbdThrowBladeWallRotationCorrectionActive;

	private Quaternion sbdThrowBladeWallRotationCorrectionStartRotation = Quaternion.identity;

	private float sbdThrowBladeWallRotationCorrectionDuration;

	private readonly List<UnitDotsSyncSystem.DistanceHitResult> sbdSlashDamageHits = new List<UnitDotsSyncSystem.DistanceHitResult>();

	private readonly HashSet<Entity> sbdSlashDamagedEntities = new HashSet<Entity>();

	private readonly HashSet<Entity> sbdSlashDestroyedSpellEntities = new HashSet<Entity>();

	private bool sbdHasSlashBoxGizmo;

	private Vector3 sbdSlashBoxGizmoCenter;

	private Vector3 sbdSlashBoxGizmoDirection = Vector3.right;

	private float sbdSlashBoxGizmoLength;

	private float sbdSlashBoxGizmoWidth;

	private float sbdSlashBoxGizmoLastUpdateTime;

	private Boss15GWHStage gwhStage;

	private float gwhStageTimer;

	private int gwhCompletedWaveCount;

	private Vector3 gwhWarningPosition;

	private float gwhWarningAngle;

	private float gwhWarningAngleOffset;

	private bool gwhWarningAngleInitialized;

	private bool gwhWarningLocked;

	private WarningArea gwhCurrentCircleWarning;

	private Tween gwhWandMotionTween;

	private Vector3 gwhIntroWandStartPosition;

	private float gwhIntroWandStartZAngle;

	private bool gwhIntroHammerFadeInStarted;

	private bool gwhWandReturnFinished;

	private bool gwhHammerSwingStarted;

	private bool gwhHammerReturnToHoverStarted;

	private bool gwhWandReturnToHandStarted;

	private Vector3 gwhHammerSwingStartPivotPosition;

	private Quaternion gwhHammerSwingStartRotation = Quaternion.identity;

	private Vector3 gwhHammerReturnToHoverStartPosition;

	private Quaternion gwhHammerReturnToHoverStartRotation = Quaternion.identity;

	private bool gwhHammerReferencePointsCached;

	private Vector3 gwhHammerSwingPivotLocalPosition;

	private Vector3 gwhHammerLandLocalPosition;

	private readonly List<UnitDotsSyncSystem.DistanceHitResult> gwhDamageHits = new List<UnitDotsSyncSystem.DistanceHitResult>();

	private readonly HashSet<Entity> gwhDamagedEntities = new HashSet<Entity>();

	private readonly HashSet<Entity> gwhProcessedSpellEntities = new HashSet<Entity>();

	private readonly List<GWHGroundEffectRuntime> gwhGroundEffects = new List<GWHGroundEffectRuntime>();

	private readonly List<UnitDotsSyncSystem.DistanceHitResult> gwhGroundEffectDamageHits = new List<UnitDotsSyncSystem.DistanceHitResult>();

	private readonly HashSet<Entity> gwhGroundEffectDamagedEntities = new HashSet<Entity>();

	private Boss15MSStage msStage;

	private float msWandStageTimer;

	private Vector3 msWandMotionStartPosition;

	private Quaternion msWandMotionStartRotation = Quaternion.identity;

	private Vector3 msWandRaisedPositionOffset;

	private float msSkillTimer;

	private int msRingMeteorRepeatCount;

	private int msTestP2ScheduledCount;

	private bool msTestP2HasPreviousCenter;

	private Vector3 msTestP2PreviousCenter;

	private float msRandomMeteorResumeTime;

	private readonly List<MSRingMeteorRuntime> msRingMeteorCasts = new List<MSRingMeteorRuntime>();

	private float msRandomMeteorSpawnAccumulator;

	private float msRandomMeteorThreatTimer;

	private readonly List<MSRandomMeteorLandingReservation> msRandomMeteorLandingReservations = new List<MSRandomMeteorLandingReservation>();

	private readonly List<MSMeteorRuntime> msActiveMeteors = new List<MSMeteorRuntime>();

	private Boss15Wand deathPresentationWand;

	public Entity thisEntity { get; set; }

	private void ASW_StartArrowShootWallAndTeleport()
	{
		MoveEnterPhase(Boss15MoveState.CustomMotion, keepCurrentMotion: true);
		SetBossMove(Vector3.zero, instantMove: true);
		Boss15_EnterWandSkillControlledState(resetBladeVisual: true);
		aswStageTimer = 0f;
		aswCompletedShootRoundCount = 0;
		aswShootTimer = 0f;
		aswCurrentWandTiltAngle = 0f;
		aswCurrentAimAngle = GetDirectionAngle(ASW_GetBaseAimDirection());
		aswAimRotateDirection = 1f;
		aswNextInitialAimSideSign = 1f;
		ASW_EnterBowFadeInStage();
		ASW_UpdateCastingPose(instantFlip: true);
	}

	private void ASW_UpdateArrowShootWallAndTeleport()
	{
		ASW_UpdateCastingPose();
		switch (aswStage)
		{
		case Boss15ASWStage.None:
			ASW_EnterBowFadeInStage();
			break;
		case Boss15ASWStage.BowFadeIn:
			ASW_UpdateBowFadeInStage();
			break;
		case Boss15ASWStage.ShootPrepare:
			ASW_UpdateShootPrepareStage();
			break;
		case Boss15ASWStage.Shooting:
			ASW_UpdateShootingStage();
			break;
		case Boss15ASWStage.Phase2VolleyCharge:
			ASW_UpdatePhase2VolleyChargeStage();
			break;
		case Boss15ASWStage.Phase2VolleyReleaseRecover:
			ASW_UpdatePhase2VolleyReleaseRecoverStage();
			break;
		case Boss15ASWStage.TeleportDelay:
			ASW_UpdateTeleportDelayStage();
			break;
		case Boss15ASWStage.LandingDelay:
			ASW_UpdateLandingDelayStage();
			break;
		case Boss15ASWStage.BowFadeOut:
			ASW_UpdateBowFadeOutStage();
			break;
		default:
			throw new ArgumentOutOfRangeException();
		}
	}

	private void ASW_EnterBowFadeInStage()
	{
		aswStage = Boss15ASWStage.BowFadeIn;
		aswStageTimer = 0f;
		boss15Wand?.SetMagicBowDrawProgress(0f);
		boss15Wand?.PlayMagicBowFadeIn(ASW_BowFadeInDuration, Ease.OutSine);
	}

	private void ASW_UpdateBowFadeInStage()
	{
		ASW_UpdateWandAimMotion();
		aswStageTimer += Time.deltaTime;
		if (aswStageTimer >= ASW_GetBowFadeInWaitDuration())
		{
			ASW_EnterShootPrepareStage();
		}
	}

	private void ASW_EnterShootPrepareStage()
	{
		aswStage = Boss15ASWStage.ShootPrepare;
		aswStageTimer = 0f;
		aswShootTimer = 0f;
		ASW_SelectShootRoundAim();
		ASW_PrepareSingleArrow();
		boss15Wand?.SetMagicBowDrawProgress(0f);
		if (aswCompletedShootRoundCount <= 0)
		{
			ASW_PlayDrawBowSE();
		}
	}

	private void ASW_UpdateShootPrepareStage()
	{
		ASW_UpdateWandAimMotion();
		aswStageTimer += Time.deltaTime;
		float num = ASW_GetShootPrepareDuration();
		float num2 = ((num <= 0f) ? 1f : Mathf.Clamp01(aswStageTimer / num));
		boss15Wand?.SetMagicBowDrawProgress(SBS_EaseInOut(num2));
		if (num2 >= 1f)
		{
			ASW_EnterShootingStage();
		}
	}

	private void ASW_EnterShootingStage()
	{
		aswStage = Boss15ASWStage.Shooting;
		aswStageTimer = 0f;
		aswShootTimer = 0f;
		ASW_UpdateCastingPose();
		ASW_UpdateWandAimMotion();
		boss15Wand?.SetMagicBowDrawProgress(1f);
		ASW_ShootArrow();
		boss15Wand?.SetMagicBowDrawProgress(0f);
	}

	private void ASW_UpdateShootingStage()
	{
		ASW_UpdateAimRotation();
		ASW_UpdateWandAimMotion();
		ASW_UpdateShootingRetreatMotion();
		ASW_UpdateShootTimerAndFire();
		ASW_UpdateBowDrawProgress();
		aswStageTimer += Time.deltaTime;
		if (!(aswStageTimer < ASW_GetShootRoundDuration()))
		{
			SetBossMove(Vector3.zero, instantMove: true);
			aswCompletedShootRoundCount++;
			boss15Wand?.SetMagicBowDrawProgress(0f);
			if (ASW_ShouldUsePhase2Volley())
			{
				ASW_EnterPhase2VolleyChargeStage();
			}
			else
			{
				ASW_EnterPostShootRoundStage();
			}
		}
	}

	private void ASW_EnterPhase2VolleyChargeStage()
	{
		aswStage = Boss15ASWStage.Phase2VolleyCharge;
		aswStageTimer = 0f;
		aswShootTimer = 0f;
		aswPhase2VolleyAimDirection = ASW_GetBaseAimDirection();
		aswPhase2VolleyAimLocked = false;
		aswPhase2VolleyDrawSEPlayed = false;
		aswPhase2VolleyAimTrackingTimer = 0f;
		boss15Wand?.SetMagicBowDrawProgress(0f);
		ASW_CreatePhase2VolleyPreparedArrows();
		ASW_TryPlayPhase2VolleyDrawBowSE();
	}

	private void ASW_UpdatePhase2VolleyChargeStage()
	{
		ASW_UpdatePhase2VolleyAimTracking();
		SetBossFaceDirection(aswPhase2VolleyAimDirection);
		ASW_UpdateWandAimMotion(aswPhase2VolleyAimDirection);
		aswStageTimer += Time.deltaTime;
		ASW_TryPlayPhase2VolleyDrawBowSE();
		float progress = ASW_GetTimedStageProgress(aswStageTimer, ASW_GetPhase2VolleyBowDrawStartTime(), ASW_GetPhase2VolleyBowDrawDuration());
		boss15Wand?.SetMagicBowDrawProgress(SBS_EaseInOut(progress));
		if (aswStageTimer >= ASW_GetPhase2VolleyChargeDuration())
		{
			ASW_EnterPhase2VolleyReleaseRecoverStage();
		}
	}

	private void ASW_EnterPhase2VolleyReleaseRecoverStage()
	{
		aswStage = Boss15ASWStage.Phase2VolleyReleaseRecover;
		aswStageTimer = 0f;
		aswShootTimer = 0f;
		boss15Wand?.SetMagicBowDrawProgress(1f);
		ASW_ReleasePhase2VolleyPreparedArrows();
		if (ASW_HasRemainingShootRounds())
		{
			ASW_PrepareTeleportTarget();
			if (ASW_GetTeleportDelay() <= 0f)
			{
				ASW_TeleportNearPlayer();
				ASW_EnterLandingDelayStage();
			}
		}
	}

	private void ASW_UpdatePhase2VolleyReleaseRecoverStage()
	{
		SetBossFaceDirection(aswPhase2VolleyAimDirection);
		ASW_UpdateWandAimMotion(aswPhase2VolleyAimDirection);
		aswStageTimer += Time.deltaTime;
		float num = ASW_GetPhase2VolleyReleaseRecoverDuration();
		float num2 = ((num <= 0f) ? 1f : Mathf.Clamp01(aswStageTimer / num));
		boss15Wand?.SetMagicBowDrawProgress(1f - SBS_EaseOutCubic(num2));
		if (ASW_HasRemainingShootRounds())
		{
			if (aswStageTimer >= ASW_GetTeleportDelay())
			{
				ASW_TeleportNearPlayer();
				ASW_EnterLandingDelayStage();
			}
		}
		else if (num2 >= 1f)
		{
			ASW_EnterBowFadeOutStage();
		}
	}

	private void ASW_EnterPostShootRoundStage()
	{
		if (ASW_HasRemainingShootRounds())
		{
			ASW_EnterTeleportDelayStage();
		}
		else
		{
			ASW_EnterBowFadeOutStage();
		}
	}

	private void ASW_EnterTeleportDelayStage()
	{
		aswStage = Boss15ASWStage.TeleportDelay;
		aswStageTimer = 0f;
		aswShootTimer = 0f;
		boss15Wand?.SetMagicBowDrawProgress(0f);
		ASW_PrepareTeleportTarget();
	}

	private void ASW_UpdateTeleportDelayStage()
	{
		ASW_UpdateWandAimMotion();
		aswStageTimer += Time.deltaTime;
		if (!(aswStageTimer < ASW_GetTeleportDelay()))
		{
			ASW_TeleportNearPlayer();
			ASW_EnterLandingDelayStage();
		}
	}

	private void ASW_EnterLandingDelayStage()
	{
		aswStage = Boss15ASWStage.LandingDelay;
		aswStageTimer = 0f;
		aswShootTimer = 0f;
		boss15Wand?.SetMagicBowDrawProgress(0f);
	}

	private void ASW_UpdateLandingDelayStage()
	{
		ASW_UpdateWandAimMotion();
		aswStageTimer += Time.deltaTime;
		if (aswStageTimer >= ASW_GetAfterTeleportActionDelay())
		{
			ASW_EnterShootPrepareStage();
		}
	}

	private void ASW_EnterBowFadeOutStage()
	{
		aswStage = Boss15ASWStage.BowFadeOut;
		aswStageTimer = 0f;
		if (boss15Wand != null)
		{
			aswBowReturnStartPosition = boss15Wand.transform.position;
			aswBowReturnStartRotation = boss15Wand.transform.rotation;
			aswBowReturnStartScale = boss15Wand.transform.localScale;
		}
		boss15Wand?.SetMagicBowDrawProgress(0f);
		boss15Wand?.PlayMagicBowFadeOut(ASW_BowFadeOutDuration, Ease.InSine);
		ASW_UpdateBowReturnMotion();
	}

	private void ASW_UpdateBowFadeOutStage()
	{
		aswStageTimer += Time.deltaTime;
		ASW_UpdateBowReturnMotion();
		if (!(aswStageTimer < ASW_GetBowFadeOutWaitDuration()))
		{
			ASW_FinishCurrentCast(0f - Mathf.Max(0f, ASW_SkillEndBonusWaitTime));
		}
	}

	private void ASW_UpdateBowReturnMotion()
	{
		if (!(boss15Wand == null) && !(HandWandTransform == null))
		{
			float num = ASW_GetBowFadeOutWaitDuration();
			float t = SBS_EaseInOut((num <= 0f) ? 1f : Mathf.Clamp01(aswStageTimer / num));
			Transform obj = boss15Wand.transform;
			obj.SetPositionAndRotation(Vector3.Lerp(aswBowReturnStartPosition, Boss15_GetWandRestPosition(), t), Quaternion.Slerp(aswBowReturnStartRotation, HandWandTransform.rotation, t));
			obj.localScale = ((aswStageTimer >= num) ? Vector3.one : aswBowReturnStartScale);
			boss15Wand.SyncBladeMotionVisuals();
		}
	}

	private void ASW_FinishCurrentCast(float nextSkillWaitTimeOffset)
	{
		EndCurrentCastingSkill(nextSkillWaitTimeOffset);
	}

	private void ASW_UpdateCastingPose(bool instantFlip = false)
	{
		SetBossMove(Vector3.zero, instantFlip);
		Vector3 direction = ((aswStage == Boss15ASWStage.BowFadeOut) ? ASW_GetBaseAimDirection() : ASW_GetCurrentCastingAimDirection());
		SetBossFaceDirection(direction, lockFacing: true, instantFlip);
	}

	private void ASW_UpdateShootingRetreatMotion()
	{
		float num = ASW_GetShootingRetreatMoveSpeedRatio();
		Vector3 vector = ASW_GetShootingRetreatDirection();
		if (num <= 0f || vector.sqrMagnitude <= 0.0001f || ASW_IsShootingRetreatTooCloseToWall())
		{
			SetBossMove(Vector3.zero);
		}
		else
		{
			SetBossMove(vector * GetCurrentMoveSpeed() * num);
		}
	}

	private Vector3 ASW_GetShootingRetreatDirection()
	{
		Vector3 toPlayerDirection = GetToPlayerDirection();
		if (!(toPlayerDirection.sqrMagnitude > 0.0001f))
		{
			return Vector3.zero;
		}
		return -toPlayerDirection.normalized;
	}

	private bool ASW_IsShootingRetreatTooCloseToWall()
	{
		float num = ASW_GetShootingRetreatWallStopDistance();
		if (num > 0f)
		{
			if (ASW_IsPointInCurrentRoom(base.transform.position))
			{
				return !ASW_IsPointFarEnoughFromWall(base.transform.position, num);
			}
			return true;
		}
		return false;
	}

	private void ASW_SelectShootRoundAim()
	{
		float directionAngle = GetDirectionAngle(ASW_GetBaseAimDirection());
		float num = ASW_GetShootRoundInitialAimSideSign(directionAngle);
		aswNextInitialAimSideSign = 0f - num;
		aswCurrentAimAngle = directionAngle + num * Mathf.Max(0f, ASW_InitialAngleOffset);
		aswAimRotateDirection = 0f - num;
	}

	private float ASW_GetShootRoundInitialAimSideSign(float baseAngle)
	{
		if (aswCompletedShootRoundCount <= 0)
		{
			return ASW_GetFirstShootRoundInitialAimSideSign(baseAngle);
		}
		if (!(aswNextInitialAimSideSign >= 0f))
		{
			return -1f;
		}
		return 1f;
	}

	private float ASW_GetFirstShootRoundInitialAimSideSign(float playerAngle)
	{
		float num = Mathf.DeltaAngle(aswCurrentAimAngle, playerAngle);
		if (Mathf.Abs(num) <= 0.001f)
		{
			return 1f;
		}
		if (!(num > 0f))
		{
			return 1f;
		}
		return -1f;
	}

	private void ASW_UpdateAimRotation()
	{
		float num = Mathf.Max(0f, ASW_AimRotateDuration);
		float num2 = Mathf.Min(Time.deltaTime, Mathf.Max(0f, num - aswStageTimer));
		if (!(num2 <= 0f))
		{
			aswCurrentAimAngle += aswAimRotateDirection * Mathf.Max(0f, ASW_AimRotateSpeed) * num2;
		}
	}

	private void ASW_UpdateShootTimerAndFire()
	{
		float num = ASW_GetShootInterval();
		aswShootTimer += Time.deltaTime;
		int num2 = 0;
		while (aswShootTimer >= num && aswStageTimer <= ASW_GetShootRoundDuration() && num2 < 20)
		{
			aswShootTimer -= num;
			ASW_ShootArrow();
			num2++;
		}
	}

	private void ASW_UpdateBowDrawProgress()
	{
		float num = Mathf.Min(ASW_GetShootInterval(), Mathf.Max(0f, ASW_BowDrawDuration));
		float magicBowDrawProgress = ((num <= 0f) ? 1f : Mathf.Clamp01(aswShootTimer / num));
		boss15Wand?.SetMagicBowDrawProgress(magicBowDrawProgress);
	}

	private void ASW_UpdateWandAimMotion(bool instant = false)
	{
		ASW_UpdateWandAimMotion(ASW_GetAimDirection(), instant);
	}

	private void ASW_UpdateWandAimMotion(Vector3 direction, bool instant = false)
	{
		if (!(boss15Wand == null))
		{
			if (currentWandState != Boss15WandState.SkillControlled)
			{
				Boss15_EnterWandSkillControlledState();
			}
			direction = GetSafeDirection(direction);
			Vector3 vector = ASW_GetWandPosition(direction);
			Transform transform = boss15Wand.transform;
			float t = (instant ? 1f : (1f - Mathf.Exp((0f - Mathf.Max(0f, ASW_WandPositionLerp)) * Time.deltaTime)));
			transform.position = Vector3.Lerp(transform.position, vector, t);
			float b = (instant ? 0f : ASW_GetWandMoveTiltAngle(direction, vector));
			float t2 = (instant ? 1f : (1f - Mathf.Exp((0f - Mathf.Max(0f, ASW_WandTiltLerp)) * Time.deltaTime)));
			aswCurrentWandTiltAngle = Mathf.Lerp(aswCurrentWandTiltAngle, b, t2);
			Vector3 localScale = ASW_GetWandBowScale(direction);
			bool flag = ASW_IsBowFacingFlipped(transform.localScale.x, localScale.x);
			Quaternion quaternion = ASW_GetWandRotation(direction, aswCurrentWandTiltAngle, localScale.x);
			float num = (instant ? float.MaxValue : (Mathf.Max(0f, ASW_WandAngularSpeed) * Time.deltaTime));
			transform.rotation = ((instant || flag || num <= 0f) ? quaternion : Quaternion.RotateTowards(transform.rotation, quaternion, num));
			transform.localScale = localScale;
		}
	}

	private Vector3 ASW_GetWandPosition(Vector3 direction)
	{
		Vector3 result = Tool2D.IgnoreZPoint(base.transform.position) + GetSafeDirection(direction) * Mathf.Max(0f, ASW_WandDistance) + Vector3.up * ASW_WandHeightOffset;
		if (boss15Wand != null)
		{
			result.z = boss15Wand.transform.position.z;
		}
		return result;
	}

	private Quaternion ASW_GetWandRotation(Vector3 direction, float tiltAngle, float bowScaleX)
	{
		float num = GetDirectionAngle(direction);
		if (bowScaleX < 0f)
		{
			num += 180f;
		}
		return Quaternion.Euler(0f, 0f, num + tiltAngle);
	}

	private Vector3 ASW_GetWandBowScale(Vector3 direction)
	{
		return new Vector3(ASW_GetBowFacingScaleX(direction), 1f, 1f);
	}

	private float ASW_GetBowFacingScaleX(Vector3 direction)
	{
		direction = GetSafeDirection(direction);
		if (direction.x > 0.001f)
		{
			return 1f;
		}
		if (direction.x < -0.001f)
		{
			return -1f;
		}
		if (boss15Wand != null && Mathf.Abs(boss15Wand.transform.localScale.x) > 0.001f)
		{
			return Mathf.Sign(boss15Wand.transform.localScale.x);
		}
		if (!isFaceRight)
		{
			return -1f;
		}
		return 1f;
	}

	private bool ASW_IsBowFacingFlipped(float currentScaleX, float targetScaleX)
	{
		if (Mathf.Abs(currentScaleX) <= 0.001f || Mathf.Abs(targetScaleX) <= 0.001f)
		{
			return false;
		}
		return Mathf.Sign(currentScaleX) != Mathf.Sign(targetScaleX);
	}

	private float ASW_GetWandMoveTiltAngle(Vector3 direction, Vector3 targetPosition)
	{
		if (boss15Wand == null)
		{
			return 0f;
		}
		Vector3 vector = Tool2D.IgnoreZPoint(targetPosition - boss15Wand.transform.position);
		if (vector.sqrMagnitude <= 0.0001f)
		{
			return 0f;
		}
		direction = GetSafeDirection(direction);
		return (0f - Mathf.Clamp(Vector3.Dot(rhs: new Vector3(0f - direction.y, direction.x, 0f), lhs: vector.normalized), -1f, 1f)) * Mathf.Max(0f, ASW_WandMoveTiltAngle);
	}

	private void ASW_PrepareSingleArrow()
	{
		if (aswSinglePreparedArrow == null || !(aswSinglePreparedArrow.Arrow != null) || aswSinglePreparedArrow.State != 0)
		{
			ASW_CreateSingleArrow(prepared: true);
		}
	}

	private void ASW_ShootArrow()
	{
		Boss15_PlayBodySpineSingleCast(ASW_GetShootInterval() * 0.65f);
		ASWArrowRuntime aSWArrowRuntime = aswSinglePreparedArrow;
		aswSinglePreparedArrow = null;
		if (aSWArrowRuntime != null && aSWArrowRuntime.Arrow != null && aSWArrowRuntime.State == Boss15ASWArrowState.Prepared)
		{
			aSWArrowRuntime.Direction = ASW_GetAimDirection();
			ASW_SetArrowTailToStringCenter(aSWArrowRuntime, ASW_GetBowStringCenterPosition());
			aSWArrowRuntime.Arrow.SetVisualProgress(0f);
			aSWArrowRuntime.State = Boss15ASWArrowState.Flying;
			aSWArrowRuntime.IsSinglePreparedArrow = false;
			aSWArrowRuntime.Arrow.StartArrowParticleEmission();
			ASW_PlayShootArrowSE();
			ASW_PlayArrowShootEffect(aSWArrowRuntime.Direction, phase2Volley: false);
		}
		else
		{
			ASW_CreateSingleArrow(prepared: false);
		}
		ASW_PrepareSingleArrow();
	}

	private void ASW_CreateSingleArrow(bool prepared)
	{
		if (ObjPoolMgr.Inst == null)
		{
			return;
		}
		Vector3 direction = ASW_GetAimDirection();
		Vector3 vector = ASW_GetBowStringCenterPosition();
		Vector3 point = ASW_GetArrowShootPosition(vector);
		GameObject gO = ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss15_ArrowRed", point, ASW_GetArrowRotation(direction));
		if (gO == null)
		{
			return;
		}
		Boss15Arrow component = gO.GetComponent<Boss15Arrow>();
		if (component == null)
		{
			ObjPoolMgr.Inst.RecycleGO(gO);
			return;
		}
		component.ResetVisual();
		component.SetArrowHitEffect("EF_Boss15_Arrow_HitRed", ASW_GetArrowHitEffectRecycleDuration());
		component.KnockbackForce = Mathf.Max(0f, ASW_ArrowKnockback);
		component.EndDamageFlight();
		component.PlayFadeIn(Mathf.Max(0f, ASW_SingleArrowFadeInDuration), Ease.OutSine);
		ASWArrowRuntime aSWArrowRuntime = new ASWArrowRuntime
		{
			Arrow = component,
			State = ((!prepared) ? Boss15ASWArrowState.Flying : Boss15ASWArrowState.Prepared),
			IsSinglePreparedArrow = prepared,
			WallStickDuration = ASW_GetArrowWallStickDuration(aswCompletedShootRoundCount + 1),
			Direction = direction,
			FlightTimer = 0f,
			WallStickTimer = 0f,
			DamageTimer = 0f,
			FadingOut = false
		};
		ASW_SetArrowTailToStringCenter(aSWArrowRuntime, vector);
		if (prepared)
		{
			aswSinglePreparedArrow = aSWArrowRuntime;
		}
		else
		{
			component.StartArrowParticleEmission();
			ASW_PlayShootArrowSE();
			ASW_PlayArrowShootEffect(direction, phase2Volley: false);
		}
		aswArrows.Add(aSWArrowRuntime);
	}

	private void ASW_CreatePhase2VolleyPreparedArrows()
	{
		ASW_RecyclePhase2VolleyPreparedArrows();
		if (ObjPoolMgr.Inst == null)
		{
			return;
		}
		int num = ASW_GetPhase2VolleyArrowCount();
		if (num <= 0)
		{
			return;
		}
		Vector3 vector = ASW_GetBowStringCenterPosition();
		for (int i = 0; i < num; i++)
		{
			float scatterAngleOffset = ASW_GetPhase2VolleyArrowScatterAngleOffset(i, num);
			Vector3 direction = ASW_GetPhase2VolleyPreparedArrowDirection(scatterAngleOffset);
			Vector3 point = ASW_GetArrowShootPosition(vector);
			GameObject gO = ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss15_ArrowRed", point, ASW_GetArrowRotation(direction));
			if (!(gO == null))
			{
				Boss15Arrow component = gO.GetComponent<Boss15Arrow>();
				if (component == null)
				{
					ObjPoolMgr.Inst.RecycleGO(gO);
					continue;
				}
				component.ResetVisual();
				component.SetArrowHitEffect("EF_Boss15_Arrow_HitRed", ASW_GetArrowHitEffectRecycleDuration());
				component.KnockbackForce = Mathf.Max(0f, ASW_ArrowKnockback);
				component.EndDamageFlight();
				component.PlayFadeIn(ASW_ArrowFadeInDuration, Ease.OutSine);
				ASWArrowRuntime aSWArrowRuntime = new ASWArrowRuntime
				{
					Arrow = component,
					State = Boss15ASWArrowState.Prepared,
					ScatterAngleOffset = scatterAngleOffset,
					WallStickDuration = ASW_GetArrowWallStickDuration(aswCompletedShootRoundCount),
					Direction = direction,
					FlightTimer = 0f,
					WallStickTimer = 0f,
					DamageTimer = 0f,
					FadingOut = false
				};
				ASW_SetArrowTailToStringCenter(aSWArrowRuntime, vector);
				aswArrows.Add(aSWArrowRuntime);
			}
		}
	}

	private void ASW_UpdatePreparedArrow(ASWArrowRuntime arrowRuntime)
	{
		if (arrowRuntime?.Arrow == null)
		{
			return;
		}
		if (arrowRuntime.IsSinglePreparedArrow)
		{
			Boss15ASWStage boss15ASWStage = aswStage;
			if (boss15ASWStage == Boss15ASWStage.ShootPrepare || boss15ASWStage == Boss15ASWStage.Shooting)
			{
				arrowRuntime.Direction = ASW_GetAimDirection();
				ASW_SetArrowTailToStringCenter(arrowRuntime, ASW_GetBowStringCenterPosition());
			}
			else
			{
				ASW_StartArrowFadeOut(arrowRuntime);
			}
		}
		else if (aswStage != Boss15ASWStage.Phase2VolleyCharge)
		{
			ASW_StartArrowFadeOut(arrowRuntime);
		}
		else
		{
			Vector3 stringCenter = ASW_GetBowStringCenterPosition();
			arrowRuntime.Direction = ASW_GetPhase2VolleyPreparedArrowDirection(arrowRuntime.ScatterAngleOffset);
			ASW_SetArrowTailToStringCenter(arrowRuntime, stringCenter);
		}
	}

	private void ASW_ReleasePhase2VolleyPreparedArrows()
	{
		Vector3 stringCenter = ASW_GetBowStringCenterPosition();
		bool flag = false;
		for (int i = 0; i < aswArrows.Count; i++)
		{
			ASWArrowRuntime aSWArrowRuntime = aswArrows[i];
			if (!(aSWArrowRuntime?.Arrow == null) && aSWArrowRuntime.State == Boss15ASWArrowState.Prepared)
			{
				aSWArrowRuntime.Direction = ASW_GetPhase2VolleyReleasedArrowDirection(aSWArrowRuntime.ScatterAngleOffset);
				ASW_SetArrowTailToStringCenter(aSWArrowRuntime, stringCenter);
				aSWArrowRuntime.Arrow.SetVisualProgress(0f);
				aSWArrowRuntime.State = Boss15ASWArrowState.Flying;
				aSWArrowRuntime.FlightTimer = 0f;
				aSWArrowRuntime.WallStickTimer = 0f;
				aSWArrowRuntime.DamageTimer = 0f;
				aSWArrowRuntime.FadingOut = false;
				aSWArrowRuntime.FlightDamagedEntities.Clear();
				aSWArrowRuntime.Arrow.StartArrowParticleEmission();
				flag = true;
			}
		}
		if (flag)
		{
			Boss15_PlayBodySpineSingleCast();
			ASW_PlayShootArrowSE();
			ASW_PlayArrowShootEffect(aswPhase2VolleyAimDirection, phase2Volley: true);
		}
	}

	private void ASW_RecyclePhase2VolleyPreparedArrows()
	{
		for (int num = aswArrows.Count - 1; num >= 0; num--)
		{
			ASWArrowRuntime aSWArrowRuntime = aswArrows[num];
			if (aSWArrowRuntime != null && aSWArrowRuntime.State == Boss15ASWArrowState.Prepared)
			{
				ASW_RecycleArrow(aSWArrowRuntime);
				aswArrows.RemoveAt(num);
			}
		}
	}

	private void ASW_UpdateArrows()
	{
		if (aswArrows.Count <= 0)
		{
			return;
		}
		for (int num = aswArrows.Count - 1; num >= 0; num--)
		{
			ASWArrowRuntime aSWArrowRuntime = aswArrows[num];
			if (aSWArrowRuntime.Arrow == null || !aSWArrowRuntime.Arrow.gameObject.activeInHierarchy)
			{
				ASW_RecycleArrow(aSWArrowRuntime);
				aswArrows.RemoveAt(num);
			}
			else
			{
				switch (aSWArrowRuntime.State)
				{
				case Boss15ASWArrowState.Prepared:
					ASW_UpdatePreparedArrow(aSWArrowRuntime);
					break;
				case Boss15ASWArrowState.Flying:
					ASW_UpdateFlyingArrow(aSWArrowRuntime);
					break;
				case Boss15ASWArrowState.StuckOnWall:
					ASW_UpdateStuckArrow(aSWArrowRuntime);
					break;
				default:
					throw new ArgumentOutOfRangeException();
				case Boss15ASWArrowState.FadingOut:
					break;
				}
				aSWArrowRuntime.Arrow?.RefreshArrowParticleEmitter();
			}
		}
	}

	private void ASW_UpdateFlyingArrow(ASWArrowRuntime arrowRuntime)
	{
		if (arrowRuntime?.Arrow == null)
		{
			return;
		}
		float num = ASW_GetArrowSpeed();
		if (num <= 0f)
		{
			ASW_StartArrowFadeOut(arrowRuntime);
			return;
		}
		Vector3 safeDirection = GetSafeDirection(arrowRuntime.Direction);
		Vector3 startPoint = ASW_GetArrowCenterPosition(arrowRuntime);
		float num2 = num * Time.deltaTime;
		if (ASW_TryGetArrowWallHit(startPoint, safeDirection, num2 + 0.03f, out var wallHit))
		{
			Vector3 vector = Tool2D.IgnoreZPoint(wallHit.point);
			ASW_SetArrowCenterPosition(arrowRuntime, vector);
			ASW_EnterArrowStuckOnWall(arrowRuntime, vector, wallHit.normal);
			return;
		}
		arrowRuntime.Arrow.transform.position += safeDirection * num2;
		arrowRuntime.FlightTimer += Time.deltaTime;
		ASW_ApplyArrowDamage(arrowRuntime, refreshTargets: false);
		if (arrowRuntime.FlightTimer >= ASW_GetArrowMaxFlightDuration())
		{
			ASW_StartArrowFadeOut(arrowRuntime);
		}
	}

	private void ASW_EnterArrowStuckOnWall(ASWArrowRuntime arrowRuntime, Vector3 wallHitPoint, Vector3 wallHitNormal)
	{
		if (!(arrowRuntime?.Arrow == null))
		{
			arrowRuntime.State = Boss15ASWArrowState.StuckOnWall;
			arrowRuntime.WallStickTimer = 0f;
			arrowRuntime.DamageTimer = 0f;
			arrowRuntime.WallHitPoint = Tool2D.IgnoreZPoint(wallHitPoint);
			arrowRuntime.WallHitNormal = GetSafeDirection((wallHitNormal.sqrMagnitude > 0.0001f) ? wallHitNormal : (-arrowRuntime.Direction));
			arrowRuntime.Arrow.SetClipPlane(arrowRuntime.WallHitPoint, arrowRuntime.WallHitNormal);
			arrowRuntime.Arrow.KnockbackForce = 0f;
			ASW_PlayArrowHitEffect(arrowRuntime.WallHitPoint, arrowRuntime.Direction);
			ASW_ApplyArrowDamage(arrowRuntime, refreshTargets: true);
		}
	}

	private void ASW_UpdateStuckArrow(ASWArrowRuntime arrowRuntime)
	{
		if (arrowRuntime?.Arrow == null)
		{
			return;
		}
		arrowRuntime.WallStickTimer += Time.deltaTime;
		if (arrowRuntime.WallStickTimer >= arrowRuntime.WallStickDuration)
		{
			ASW_StartArrowFadeOut(arrowRuntime);
			return;
		}
		arrowRuntime.DamageTimer += Time.deltaTime;
		while (arrowRuntime.DamageTimer >= ASW_GetArrowDamageInterval())
		{
			arrowRuntime.DamageTimer -= ASW_GetArrowDamageInterval();
			ASW_ApplyArrowDamage(arrowRuntime, refreshTargets: true);
		}
	}

	private void ASW_StartArrowFadeOut(ASWArrowRuntime arrowRuntime)
	{
		if (arrowRuntime?.Arrow == null || arrowRuntime.FadingOut)
		{
			return;
		}
		arrowRuntime.State = Boss15ASWArrowState.FadingOut;
		arrowRuntime.FadingOut = true;
		Boss15Arrow arrow = arrowRuntime.Arrow;
		arrow.EndDamageFlight();
		arrow.PlayFadeOut(ASW_GetArrowFadeOutDuration(), Ease.InSine, delegate
		{
			if (arrowRuntime.Arrow == arrow)
			{
				ASW_RecycleArrow(arrowRuntime, allowParticleDrain: true);
			}
		});
	}

	private void ASW_StartFadeOutAllArrows()
	{
		for (int i = 0; i < aswArrows.Count; i++)
		{
			ASW_StartArrowFadeOut(aswArrows[i]);
		}
	}

	private bool ASW_AreArrowsFinished()
	{
		bool flag = false;
		for (int num = aswArrows.Count - 1; num >= 0; num--)
		{
			ASWArrowRuntime aSWArrowRuntime = aswArrows[num];
			if (aSWArrowRuntime.Arrow != null && aSWArrowRuntime.Arrow.gameObject.activeInHierarchy)
			{
				flag = true;
			}
			else
			{
				ASW_RecycleArrow(aSWArrowRuntime);
				aswArrows.RemoveAt(num);
			}
		}
		return !flag;
	}

	private void ASW_RecycleArrows()
	{
		for (int i = 0; i < aswArrows.Count; i++)
		{
			ASW_RecycleArrow(aswArrows[i]);
		}
		aswArrows.Clear();
	}

	private void ASW_RecycleArrow(ASWArrowRuntime arrowRuntime, bool allowParticleDrain = false)
	{
		if (arrowRuntime == null || arrowRuntime.Arrow == null)
		{
			return;
		}
		Boss15Arrow arrow = arrowRuntime.Arrow;
		arrowRuntime.Arrow = null;
		arrowRuntime.State = Boss15ASWArrowState.FadingOut;
		arrow.EndDamageFlight();
		arrow.ClearClipPlane();
		arrow.ResetArrowHitEffect();
		if (allowParticleDrain)
		{
			arrow.RecycleAfterParticles();
			return;
		}
		arrow.ResetVisual();
		if (ObjPoolMgr.Inst != null && arrow.gameObject.activeInHierarchy)
		{
			ObjPoolMgr.Inst.RecycleGO(arrow.gameObject);
		}
		else
		{
			arrow.gameObject.SetActive(value: false);
		}
	}

	private void ASW_ApplyArrowDamage(ASWArrowRuntime arrowRuntime, bool refreshTargets)
	{
		if (arrowRuntime?.Arrow == null)
		{
			return;
		}
		BigDouble bigDouble = ASW_GetArrowDamage(arrowRuntime);
		if (bigDouble <= 0.0)
		{
			return;
		}
		float num = ASW_GetArrowDamageLength(arrowRuntime);
		float num2 = ASW_GetArrowDamageWidth(arrowRuntime);
		if (num <= 0f || num2 <= 0f)
		{
			return;
		}
		Vector3 centerPoint = ASW_GetArrowDamageBoxCenter(arrowRuntime, num);
		Vector3 halfSize = ASW_GetArrowDamageBoxHalfSize(num, num2);
		Quaternion orientation = ASW_GetArrowRotation(arrowRuntime.Direction);
		aswDamagedEntitiesThisCheck.Clear();
		UnitDotsSyncSystem.OverlapBox(centerPoint, halfSize, orientation, GameConst.Filter_Friendly, aswDamageHits);
		for (int i = 0; i < aswDamageHits.Count; i++)
		{
			UnitDotsSyncSystem.DistanceHitResult distanceHitResult = aswDamageHits[i];
			Entity entity = distanceHitResult.entity;
			if (!aswDamagedEntitiesThisCheck.Add(entity) || !UnitDotsSyncSystem.HasComponent<UnitProperty_Dots>(entity))
			{
				continue;
			}
			uint layer = UnitDotsSyncSystem.GetLayer(entity);
			if (layer == 512 || layer == 2097152)
			{
				Vector3 hitPoint = distanceHitResult.point;
				if (UnitDotsSyncSystem.HasComponent<LocalTransform>(entity))
				{
					hitPoint = UnitDotsSyncSystem.GetComponentData<LocalTransform>(entity).Position;
				}
				if (refreshTargets || arrowRuntime.FlightDamagedEntities.Add(entity))
				{
					ASW_DealArrowDamage(entity, hitPoint, arrowRuntime.Direction, bigDouble, ASW_ShouldApplyArrowDamageKnockback(arrowRuntime));
				}
			}
		}
	}

	private bool ASW_ShouldApplyArrowDamageKnockback(ASWArrowRuntime arrowRuntime)
	{
		if (arrowRuntime != null)
		{
			return arrowRuntime.State == Boss15ASWArrowState.Flying;
		}
		return false;
	}

	private BigDouble ASW_GetArrowDamage(ASWArrowRuntime arrowRuntime)
	{
		return Math.Max(0f, (arrowRuntime != null && arrowRuntime.State == Boss15ASWArrowState.StuckOnWall) ? ASW_WallArrowDamage : ASW_Damage);
	}

	private void ASW_DealArrowDamage(Entity entity, Vector3 hitPoint, Vector3 direction, BigDouble damage, bool applyKnockback)
	{
		TakeDamageInfo_Dots info = ((myPpt != null && myPpt.myEntity != Entity.Null) ? TakeDamageInfo_Dots.NewInfo(myPpt.myEntity) : TakeDamageInfo_Dots.NewInfo(AttackerType.NothingSpecial));
		Vector3 safeDirection = GetSafeDirection(direction);
		info.damage = damage;
		if (applyKnockback)
		{
			info.beHitShakeDir = safeDirection;
			info.knockbackForce = safeDirection * Mathf.Max(0f, ASW_ArrowKnockback);
		}
		else
		{
			info.beHitShakeDir = Vector3.zero;
			info.knockbackForce = Vector3.zero;
		}
		UnitDotsSyncSystem.AddTakeDamageRequest(entity, info);
		ASW_PlayArrowHitEffect(hitPoint, direction);
	}

	private bool ASW_IsPointInArrowDamageBox(Vector3 center, Vector3 direction, float length, float width, Vector3 point)
	{
		length = Mathf.Max(0f, length);
		width = Mathf.Max(0f, width);
		if (length <= 0f || width <= 0f)
		{
			return false;
		}
		Vector3 safeDirection = GetSafeDirection(direction);
		Vector3 normalized = new Vector3(0f - safeDirection.y, safeDirection.x, 0f).normalized;
		Vector3 lhs = Tool2D.IgnoreZPoint(point) - Tool2D.IgnoreZPoint(center);
		if (Mathf.Abs(Vector3.Dot(lhs, safeDirection)) <= length * 0.5f)
		{
			return Mathf.Abs(Vector3.Dot(lhs, normalized)) <= width * 0.5f;
		}
		return false;
	}

	private void ASW_SetArrowTailToStringCenter(ASWArrowRuntime arrowRuntime, Vector3 stringCenter)
	{
		if (!(arrowRuntime?.Arrow == null))
		{
			Transform transform = arrowRuntime.Arrow.transform;
			transform.rotation = ASW_GetArrowRotation(arrowRuntime.Direction);
			transform.localScale = Vector3.one;
			transform.position = ASW_GetArrowShootPosition(transform.position);
			arrowRuntime.Arrow.CorrectVisualLayer();
			if (arrowRuntime.Arrow.EndPoint == null)
			{
				transform.position = ASW_GetArrowShootPosition(stringCenter);
				arrowRuntime.Arrow.CorrectVisualLayer();
			}
			else
			{
				transform.position += Tool2D.IgnoreZPoint(stringCenter - arrowRuntime.Arrow.EndPoint.position);
				transform.position = ASW_GetArrowShootPosition(transform.position);
				arrowRuntime.Arrow.CorrectVisualLayer();
			}
		}
	}

	private Vector3 ASW_GetArrowShootPosition(Vector3 position)
	{
		position.z = ASW_ArrowShootZ;
		return position;
	}

	private Vector3 ASW_GetBowStringCenterPosition()
	{
		if (!(boss15Wand != null))
		{
			return Tool2D.IgnoreZPoint(base.transform.position);
		}
		return boss15Wand.GetMagicBowStringCenterPosition();
	}

	private Vector3 ASW_GetArrowCenterPosition(ASWArrowRuntime arrowRuntime)
	{
		if (arrowRuntime?.Arrow == null)
		{
			return Vector3.zero;
		}
		if (!(arrowRuntime.Arrow.ArrowCenterTransform != null))
		{
			return Tool2D.IgnoreZPoint(arrowRuntime.Arrow.transform.position);
		}
		return Tool2D.IgnoreZPoint(arrowRuntime.Arrow.ArrowCenterTransform.position);
	}

	private void ASW_SetArrowCenterPosition(ASWArrowRuntime arrowRuntime, Vector3 centerPosition)
	{
		if (!(arrowRuntime?.Arrow == null))
		{
			Vector3 vector = ASW_GetArrowCenterPosition(arrowRuntime);
			arrowRuntime.Arrow.transform.position += Tool2D.IgnoreZPoint(centerPosition - vector);
		}
	}

	private Vector3 ASW_GetArrowDamageBoxCenter(ASWArrowRuntime arrowRuntime, float length)
	{
		if (arrowRuntime?.Arrow == null)
		{
			return Vector3.zero;
		}
		arrowRuntime.Arrow.CorrectVisualLayer();
		Vector3 safeDirection = GetSafeDirection(arrowRuntime.Direction);
		if (arrowRuntime.Arrow.EndPoint != null)
		{
			return arrowRuntime.Arrow.GetGroundPositionFromVisual(arrowRuntime.Arrow.EndPoint.position) + safeDirection * (Mathf.Max(0f, length) * 0.5f);
		}
		if (!(arrowRuntime.Arrow.ArrowSprite != null))
		{
			return Tool2D.IgnoreZPoint(arrowRuntime.Arrow.transform.position);
		}
		return arrowRuntime.Arrow.GetGroundPositionFromVisual(arrowRuntime.Arrow.ArrowSprite.bounds.center);
	}

	private Vector3 ASW_GetArrowDamageBoxHalfSize(float length, float width)
	{
		return new Vector3(Mathf.Max(0f, length) * 0.5f, Mathf.Max(0f, width) * 0.5f, Mathf.Max(0.01f, ASW_ArrowDamageDepth * 0.5f));
	}

	private bool ASW_TryGetArrowWallHit(Vector3 startPoint, Vector3 direction, float distance, out UnitDotsSyncSystem.RayCastHitResult wallHit)
	{
		wallHit = default(UnitDotsSyncSystem.RayCastHitResult);
		startPoint = Tool2D.IgnoreZPoint(startPoint);
		direction = GetSafeDirection(direction);
		if (distance <= 0f)
		{
			return false;
		}
		return UnitDotsSyncSystem.Raycast(startPoint, direction, distance, GameConst.Filter_Wall, out wallHit);
	}

	private void ASW_PlayArrowShootEffect(Vector3 direction, bool phase2Volley)
	{
		if (!(boss15Wand == null) && !(ObjPoolMgr.Inst == null))
		{
			float num = Mathf.Max(0f, phase2Volley ? ASW_Phase2VolleyShootEffectScale : ASW_ArrowShootEffectScale);
			if (!(num <= 0f))
			{
				direction = GetSafeDirection(direction);
				Vector3 point = boss15Wand.GetMagicBowCenterPosition() + direction * Mathf.Max(0f, ASW_ArrowShootEffectForwardOffset);
				point.z = ASW_ArrowShootZ;
				point.y += point.z;
				ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss15_Arrow_Shoot", point, ASW_GetArrowRotation(direction), Vector3.one * num, 2f);
			}
		}
	}

	private void ASW_PlayArrowHitEffect(Vector3 hitPoint, Vector3 direction)
	{
		ASW_PlayArrowHitSE();
		if (!(ObjPoolMgr.Inst == null))
		{
			ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss15_Arrow_HitRed", Tool2D.IgnoreZPoint(hitPoint), ASW_GetArrowRotation(direction), ASW_GetArrowHitEffectRecycleDuration());
		}
	}

	private void ASW_TryPlayPhase2VolleyDrawBowSE()
	{
		if (!aswPhase2VolleyDrawSEPlayed && aswStage == Boss15ASWStage.Phase2VolleyCharge && !(aswStageTimer < ASW_GetPhase2VolleyBowDrawStartTime()))
		{
			aswPhase2VolleyDrawSEPlayed = true;
			ASW_PlayDrawBowSE();
		}
	}

	private void ASW_PlayDrawBowSE()
	{
		SEMgr.Inst?.PlaySE("SE_Boss15DrawBow");
	}

	private void ASW_PlayShootArrowSE()
	{
		SEMgr.Inst?.PlaySE("SE_Boss15_ShootArrow");
	}

	private void ASW_PlayArrowHitSE()
	{
		SEMgr.Inst?.PlaySE("SE_Boss15_ArrowHit");
	}

	private void ASW_TeleportNearPlayer()
	{
		if (!aswHasTeleportTargetPoint)
		{
			ASW_PrepareTeleportTarget();
		}
		Vector3 vector = (aswHasTeleportTargetPoint ? aswTeleportTargetPoint : ASW_GetTeleportPointNearPlayer());
		Boss15_PlayBodySpineSingleCast(ASW_GetAfterTeleportActionDelay());
		SEMgr.Inst?.PlaySE("SE_Boss15Teleport");
		ASW_PlayTeleportEffect(base.transform.position);
		ASW_PlayTeleportEffect(vector);
		vector.z = base.transform.position.z;
		base.transform.position = vector;
		SyncDotsPositionSafe();
		ASW_UpdateWandAimMotion(instant: true);
		boss15Wand?.GetHandGripPosition(boss15Wand.HandTransformPos);
		foreach (ASWArrowRuntime aswArrow in aswArrows)
		{
			if (aswArrow.State == Boss15ASWArrowState.Prepared)
			{
				ASW_UpdatePreparedArrow(aswArrow);
			}
		}
		aswHasTeleportTargetPoint = false;
		ASW_RecycleTeleportMark();
	}

	private Vector3 ASW_GetTeleportPointNearPlayer()
	{
		Vector3 vector = ((PlayerMgr.Inst != null) ? Tool2D.IgnoreZPoint(PlayerMgr.Inst.PlayerPoint) : Tool2D.IgnoreZPoint(base.transform.position));
		float num = ASW_GetCurrentTeleportRadius();
		Vector3 baseDirection = ASW_GetTeleportDirectionToRoomCenter(vector);
		float angleRange = Mathf.Max(0f, ASW_TeleportCenterAngleRange);
		for (int i = 0; i < 30; i++)
		{
			Vector3 vector2 = ASW_GetRandomDirectionInAngleRange(baseDirection, angleRange);
			Vector3 vector3 = vector + vector2 * num;
			if (ASW_IsPointInCurrentRoom(vector3))
			{
				Vector3 navMeshPointIngoreZ = Tool2D.GetNavMeshPointIngoreZ(vector3);
				if (ASW_IsTeleportPointSafe(navMeshPointIngoreZ))
				{
					return navMeshPointIngoreZ;
				}
			}
		}
		return ASW_GetFallbackTeleportPoint(vector, baseDirection, num);
	}

	private void ASW_PrepareTeleportTarget()
	{
		aswTeleportTargetPoint = ASW_GetTeleportPointNearPlayer();
		aswHasTeleportTargetPoint = true;
		ASW_CreateTeleportMark(aswTeleportTargetPoint);
	}

	private Vector3 ASW_GetTeleportDirectionToRoomCenter(Vector3 playerPoint)
	{
		RoomController roomController = ASW_GetCurrentRoom();
		if (roomController == null)
		{
			return Tool2D.GetDir();
		}
		Vector3 vector = Tool2D.IgnoreZPoint(roomController.CenterPoint) - Tool2D.IgnoreZPoint(playerPoint);
		if (!(vector.sqrMagnitude > 0.0001f))
		{
			return Tool2D.GetDir();
		}
		return vector.normalized;
	}

	private Vector3 ASW_GetRandomDirectionInAngleRange(Vector3 baseDirection, float angleRange)
	{
		baseDirection = GetSafeDirection(baseDirection);
		if (angleRange <= 0f)
		{
			return baseDirection;
		}
		return GetDirectionByAngle(GetDirectionAngle(baseDirection) + UnityEngine.Random.Range(0f - angleRange, angleRange));
	}

	private Vector3 ASW_GetFallbackTeleportPoint(Vector3 playerPoint, Vector3 baseDirection, float radius)
	{
		Vector3 vector = ASW_GetNavClampedTeleportPoint(playerPoint + baseDirection * radius);
		if (ASW_IsTeleportPointSafe(vector))
		{
			return vector;
		}
		for (int num = 11; num >= 0; num--)
		{
			float num2 = (float)num / 12f;
			Vector3 vector2 = ASW_GetNavClampedTeleportPoint(playerPoint + baseDirection * radius * num2);
			if (ASW_IsTeleportPointSafe(vector2))
			{
				return vector2;
			}
		}
		return vector;
	}

	private Vector3 ASW_GetNavClampedTeleportPoint(Vector3 point)
	{
		Vector3 navMeshPointIngoreZ = Tool2D.GetNavMeshPointIngoreZ(ASW_ClampPointToCurrentRoom(point));
		return ASW_ClampPointToCurrentRoom(navMeshPointIngoreZ);
	}

	private void ASW_CreateTeleportMark(Vector3 targetPoint)
	{
		ASW_RecycleTeleportMark();
		if (!(ObjPoolMgr.Inst == null))
		{
			aswTeleportMark = ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss15_TeleportMark", Tool2D.IgnoreZPoint(targetPoint));
		}
	}

	private void ASW_RecycleTeleportMark()
	{
		if (!(aswTeleportMark == null))
		{
			if (ObjPoolMgr.Inst != null && aswTeleportMark.activeInHierarchy)
			{
				ObjPoolMgr.Inst.RecycleGO(aswTeleportMark);
			}
			else
			{
				aswTeleportMark.SetActive(value: false);
			}
			aswTeleportMark = null;
		}
	}

	private void ASW_PlayTeleportEffect(Vector3 point)
	{
		if (!(ObjPoolMgr.Inst == null))
		{
			ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss15_Teleport", Tool2D.IgnoreZPoint(point), ASW_GetTeleportEffectRecycleDuration());
		}
	}

	private bool ASW_IsPointInCurrentRoom(Vector3 point)
	{
		RoomController roomController = ASW_GetCurrentRoom();
		if (roomController == null)
		{
			return true;
		}
		Vector3 centerPoint = roomController.CenterPoint;
		Vector2 roomScale = roomController.RoomScale;
		float num = ASW_GetRoomHalfSizeWithMargin(roomScale.x);
		float num2 = ASW_GetRoomHalfSizeWithMargin(roomScale.y);
		point = Tool2D.IgnoreZPoint(point);
		if (point.x >= centerPoint.x - num && point.x <= centerPoint.x + num && point.y >= centerPoint.y - num2)
		{
			return point.y <= centerPoint.y + num2;
		}
		return false;
	}

	private bool ASW_IsTeleportPointSafe(Vector3 point)
	{
		if (ASW_IsPointInCurrentRoom(point))
		{
			return ASW_IsPointFarEnoughFromWall(point);
		}
		return false;
	}

	private bool ASW_IsPointFarEnoughFromWall(Vector3 point)
	{
		return ASW_IsPointFarEnoughFromWall(point, ASW_GetTeleportWallSafeDistance());
	}

	private bool ASW_IsPointFarEnoughFromWall(Vector3 point, float safeDistance)
	{
		safeDistance = Mathf.Max(0f, safeDistance);
		if (safeDistance <= 0f)
		{
			return true;
		}
		point = Tool2D.IgnoreZPoint(point);
		float num = 45f;
		for (int i = 0; i < 8; i++)
		{
			Vector3 directionByAngle = GetDirectionByAngle((float)i * num);
			if (UnitDotsSyncSystem.Raycast(point, directionByAngle, safeDistance, GameConst.Filter_Wall, out var _))
			{
				return false;
			}
		}
		return true;
	}

	private Vector3 ASW_ClampPointToCurrentRoom(Vector3 point)
	{
		RoomController roomController = ASW_GetCurrentRoom();
		if (roomController == null)
		{
			return Tool2D.IgnoreZPoint(point);
		}
		Vector3 centerPoint = roomController.CenterPoint;
		Vector2 roomScale = roomController.RoomScale;
		float num = ASW_GetRoomHalfSizeWithMargin(roomScale.x);
		float num2 = ASW_GetRoomHalfSizeWithMargin(roomScale.y);
		point = Tool2D.IgnoreZPoint(point);
		return new Vector3(Mathf.Clamp(point.x, centerPoint.x - num, centerPoint.x + num), Mathf.Clamp(point.y, centerPoint.y - num2, centerPoint.y + num2), 0f);
	}

	private float ASW_GetRoomHalfSizeWithMargin(float size)
	{
		float num = Mathf.Max(0f, size) * 0.5f;
		float num2 = Mathf.Min(ASW_GetTeleportWallSafeDistance(), Mathf.Max(0f, num - 0.1f));
		return Mathf.Max(0f, num - num2);
	}

	private float ASW_GetTeleportWallSafeDistance()
	{
		return Mathf.Max(0f, ASW_TeleportWallSafeDistance);
	}

	private RoomController ASW_GetCurrentRoom()
	{
		if (!(LevelMgr.Inst != null))
		{
			return null;
		}
		return LevelMgr.Inst.CurrentRoomCtrller;
	}

	private Vector3 ASW_GetBaseAimDirection()
	{
		Vector3 toPlayerDirection = GetToPlayerDirection();
		if (!(toPlayerDirection.sqrMagnitude > 0.0001f))
		{
			return GetSafeDirection(ASW_GetAimDirection());
		}
		return toPlayerDirection.normalized;
	}

	private Vector3 ASW_GetCurrentCastingAimDirection()
	{
		if (!ASW_IsPhase2VolleyStage())
		{
			return ASW_GetAimDirection();
		}
		return GetSafeDirection(aswPhase2VolleyAimDirection);
	}

	private Vector3 ASW_GetAimDirection()
	{
		return GetDirectionByAngle(aswCurrentAimAngle);
	}

	private bool ASW_IsPhase2VolleyStage()
	{
		Boss15ASWStage boss15ASWStage = aswStage;
		return boss15ASWStage == Boss15ASWStage.Phase2VolleyCharge || boss15ASWStage == Boss15ASWStage.Phase2VolleyReleaseRecover;
	}

	private void ASW_UpdatePhase2VolleyAimTracking()
	{
		if (!aswPhase2VolleyAimLocked)
		{
			Vector3 vector = ASW_GetBaseAimDirection();
			float num = Mathf.Max(0f, ASW_WandAngularSpeed) * (MathF.PI / 180f) * Time.deltaTime;
			aswPhase2VolleyAimDirection = ((num <= 0f) ? vector : Vector3.RotateTowards(GetSafeDirection(aswPhase2VolleyAimDirection), vector, num, 0f).normalized);
			aswPhase2VolleyAimTrackingTimer += Time.deltaTime;
			if (aswPhase2VolleyAimTrackingTimer >= Mathf.Max(0f, ASW_Phase2VolleyAimTrackingDuration))
			{
				aswPhase2VolleyAimLocked = true;
			}
		}
	}

	private Quaternion ASW_GetArrowRotation(Vector3 direction)
	{
		return Quaternion.Euler(0f, 0f, GetDirectionAngle(direction));
	}

	private Vector3 ASW_GetPhase2VolleyPreparedArrowDirection(float scatterAngleOffset)
	{
		return ASW_GetPhase2VolleyArrowDirection(scatterAngleOffset * ASW_GetPhase2VolleyArrowSpreadProgress());
	}

	private Vector3 ASW_GetPhase2VolleyReleasedArrowDirection(float scatterAngleOffset)
	{
		return ASW_GetPhase2VolleyArrowDirection(scatterAngleOffset);
	}

	private Vector3 ASW_GetPhase2VolleyArrowDirection(float appliedScatterAngleOffset)
	{
		return GetDirectionByAngle(GetDirectionAngle(aswPhase2VolleyAimDirection) + appliedScatterAngleOffset);
	}

	private float ASW_GetPhase2VolleyArrowScatterAngleOffset(int index, int count)
	{
		float num = Mathf.Max(0f, ASW_Phase2VolleyScatterAngle);
		if (count <= 1 || num <= 0f)
		{
			return 0f;
		}
		return Mathf.Lerp((0f - num) * 0.5f, num * 0.5f, (float)index / ((float)count - 1f));
	}

	private int ASW_GetShootRoundCount()
	{
		return Mathf.Max(1, ASW_ShootRoundCount);
	}

	private bool ASW_ShouldUsePhase2Volley()
	{
		if (GetCurrentBossState() == Boss15State.Phase2)
		{
			return ASW_GetPhase2VolleyArrowCount() > 0;
		}
		return false;
	}

	private int ASW_GetPhase2VolleyArrowCount()
	{
		return Mathf.Max(0, ASW_Phase2VolleyArrowCount);
	}

	private bool ASW_HasRemainingShootRounds()
	{
		return aswCompletedShootRoundCount < ASW_GetShootRoundCount();
	}

	private float ASW_GetShootRoundDuration()
	{
		return Mathf.Max(0.0001f, ASW_ShootRoundDuration);
	}

	private float ASW_GetShootInterval()
	{
		return Mathf.Max(0.0001f, ASW_ShootInterval);
	}

	private float ASW_GetShootingRetreatMoveSpeedRatio()
	{
		return Mathf.Max(0f, ASW_ShootingRetreatMoveSpeedRatio);
	}

	private float ASW_GetShootingRetreatWallStopDistance()
	{
		return Mathf.Max(0f, ASW_ShootingRetreatWallStopDistance);
	}

	private float ASW_GetTeleportDelay()
	{
		return Mathf.Max(0f, ASW_TeleportDelay);
	}

	private float ASW_GetCurrentTeleportRadius()
	{
		return Mathf.Max(0f, ASW_TeleportRadius + ASW_TeleportRadiusIncreasePerRound * (float)Mathf.Max(0, aswCompletedShootRoundCount));
	}

	private float ASW_GetAfterTeleportActionDelay()
	{
		return Mathf.Max(0f, ASW_AfterTeleportActionDelay);
	}

	private float ASW_GetShootPrepareDuration()
	{
		return Mathf.Max(0f, ASW_ShootPrepareDuration);
	}

	private float ASW_GetPhase2VolleyChargeDuration()
	{
		float b = ASW_GetPhase2VolleyBowDrawStartTime() + Mathf.Max(ASW_GetPhase2VolleyBowDrawDuration(), ASW_GetPhase2VolleyArrowSpreadDuration());
		return Mathf.Max(0.0001f, Mathf.Max(Mathf.Max(0f, ASW_Phase2VolleyChargeDuration), b));
	}

	private float ASW_GetPhase2VolleyBowDrawStartTime()
	{
		return Mathf.Max(0f, ASW_Phase2VolleyBowDrawStartTime);
	}

	private float ASW_GetPhase2VolleyBowDrawDuration()
	{
		return Mathf.Max(0f, ASW_Phase2VolleyBowDrawDuration);
	}

	private float ASW_GetPhase2VolleyArrowSpreadDuration()
	{
		return Mathf.Max(0f, ASW_Phase2VolleyArrowSpreadDuration);
	}

	private float ASW_GetPhase2VolleyArrowSpreadProgress()
	{
		return ASW_GetTimedStageProgress(aswStageTimer, ASW_GetPhase2VolleyBowDrawStartTime(), ASW_GetPhase2VolleyArrowSpreadDuration());
	}

	private float ASW_GetPhase2VolleyReleaseRecoverDuration()
	{
		return Mathf.Max(0f, ASW_Phase2VolleyReleaseRecoverDuration);
	}

	private float ASW_GetTimedStageProgress(float timer, float startTime, float duration)
	{
		startTime = Mathf.Max(0f, startTime);
		if (timer < startTime)
		{
			return 0f;
		}
		duration = Mathf.Max(0f, duration);
		if (duration <= 0f)
		{
			return 1f;
		}
		return Mathf.Clamp01((timer - startTime) / duration);
	}

	private float ASW_GetArrowSpeed()
	{
		return Mathf.Max(0f, ASW_ArrowSpeed);
	}

	private float ASW_GetArrowMaxFlightDuration()
	{
		return Mathf.Max(0f, ASW_ArrowMaxFlightDuration);
	}

	private float ASW_GetArrowWallStickDuration(int shootRoundNumber)
	{
		float num = Mathf.Max(0f, ASW_ArrowWallStickDuration);
		if (shootRoundNumber < ASW_GetShootRoundCount())
		{
			return num;
		}
		return Mathf.Min(num, Mathf.Max(0f, ASW_LastRoundArrowWallStickDuration));
	}

	private float ASW_GetArrowDamageInterval()
	{
		return Mathf.Max(0.0001f, ASW_ArrowDamageInterval);
	}

	private float ASW_GetArrowDamageLength(ASWArrowRuntime arrowRuntime)
	{
		float num = Mathf.Max(0f, ASW_ArrowDamageLength);
		if (num <= 0f && arrowRuntime?.Arrow != null)
		{
			num = arrowRuntime.Arrow.GetDefaultDamageLength();
		}
		return Mathf.Max(0.01f, num);
	}

	private float ASW_GetArrowDamageWidth(ASWArrowRuntime arrowRuntime)
	{
		float num = Mathf.Max(0f, ASW_ArrowDamageWidth);
		if (num <= 0f && arrowRuntime?.Arrow != null)
		{
			num = arrowRuntime.Arrow.GetDefaultDamageWidth();
		}
		return Mathf.Max(0.01f, num);
	}

	private float ASW_GetArrowFadeOutDuration()
	{
		return Mathf.Max(0f, ASW_ArrowFadeOutDuration);
	}

	private float ASW_GetArrowHitEffectRecycleDuration()
	{
		return Mathf.Max(0f, ASW_ArrowHitEffectRecycleDuration);
	}

	private float ASW_GetTeleportEffectRecycleDuration()
	{
		return Mathf.Max(0f, ASW_TeleportEffectRecycleDuration);
	}

	private float ASW_GetBowFadeInWaitDuration()
	{
		float num = Mathf.Max(0f, ASW_BowFadeInDuration);
		if (boss15Wand == null)
		{
			return num;
		}
		float b = Mathf.Max(0f, boss15Wand.BowStringFadeInDelay) + Mathf.Max(0f, boss15Wand.BowStringFadeInDuration);
		return Mathf.Max(num, b);
	}

	private float ASW_GetBowFadeOutWaitDuration()
	{
		float num = Mathf.Max(0f, ASW_BowFadeOutDuration);
		if (boss15Wand == null)
		{
			return num;
		}
		float b = Mathf.Max(0f, boss15Wand.BowStringFadeOutDelay) + Mathf.Max(0f, boss15Wand.BowStringFadeOutDuration);
		return Mathf.Max(num, b);
	}

	private void ASW_ResetRuntimeState(bool recycleArrows = true)
	{
		if (aswSinglePreparedArrow != null)
		{
			ASW_StartArrowFadeOut(aswSinglePreparedArrow);
		}
		aswSinglePreparedArrow = null;
		aswStage = Boss15ASWStage.None;
		aswStageTimer = 0f;
		aswCompletedShootRoundCount = 0;
		aswShootTimer = 0f;
		aswCurrentAimAngle = 0f;
		aswAimRotateDirection = 1f;
		aswNextInitialAimSideSign = 1f;
		aswCurrentWandTiltAngle = 0f;
		aswPhase2VolleyAimDirection = Vector3.right;
		aswBowReturnStartPosition = Vector3.zero;
		aswBowReturnStartRotation = Quaternion.identity;
		aswBowReturnStartScale = Vector3.one;
		aswPhase2VolleyAimLocked = false;
		aswPhase2VolleyDrawSEPlayed = false;
		aswPhase2VolleyAimTrackingTimer = 0f;
		aswTeleportTargetPoint = Vector3.zero;
		aswHasTeleportTargetPoint = false;
		aswDamageHits.Clear();
		aswDamagedEntitiesThisCheck.Clear();
		ASW_RecycleTeleportMark();
		if (recycleArrows)
		{
			ASW_RecycleArrows();
		}
		boss15Wand?.SetMagicBowDrawProgress(0f);
	}

	private void ASW_DrawArrowDamageGizmos()
	{
		if (!ASW_ShowArrowDamageGizmos || !Application.isPlaying || aswArrows.Count <= 0)
		{
			return;
		}
		Color color = Gizmos.color;
		Matrix4x4 matrix = Gizmos.matrix;
		for (int i = 0; i < aswArrows.Count; i++)
		{
			ASWArrowRuntime aSWArrowRuntime = aswArrows[i];
			if (!(aSWArrowRuntime?.Arrow == null) && aSWArrowRuntime.Arrow.gameObject.activeInHierarchy)
			{
				float num = ASW_GetArrowDamageLength(aSWArrowRuntime);
				float num2 = ASW_GetArrowDamageWidth(aSWArrowRuntime);
				if (!(num <= 0f) && !(num2 <= 0f))
				{
					Vector3 pos = ASW_GetArrowDamageBoxCenter(aSWArrowRuntime, num);
					Vector3 size = ASW_GetArrowDamageBoxHalfSize(num, num2) * 2f;
					Quaternion q = ASW_GetArrowRotation(aSWArrowRuntime.Direction);
					Gizmos.matrix = Matrix4x4.TRS(pos, q, Vector3.one);
					bool num3 = aSWArrowRuntime.State == Boss15ASWArrowState.StuckOnWall;
					Gizmos.color = (num3 ? new Color(1f, 0.15f, 0.05f, 0.22f) : new Color(1f, 0.85f, 0.05f, 0.14f));
					Gizmos.DrawCube(Vector3.zero, size);
					Gizmos.color = (num3 ? new Color(1f, 0.15f, 0.05f, 0.95f) : new Color(1f, 0.85f, 0.05f, 0.75f));
					Gizmos.DrawWireCube(Vector3.zero, size);
				}
			}
		}
		Gizmos.matrix = matrix;
		Gizmos.color = color;
	}

	private void BFS_StartButterflyStorm()
	{
		BFS_ResetRuntimeState();
		string text = (BFS_ButterflySpecialColorName ?? string.Empty).Trim();
		if (Encoding.UTF8.GetByteCount(text) <= 29)
		{
			bfsSpecialColorName = new FixedString32Bytes(text);
		}
		else
		{
			Debug.LogError("Boss15 蝴蝶特殊染色名称超过 29 个 UTF-8 字节，本次使用默认染色。", this);
		}
		bfsDamagePlayer = ((PlayerMgr.Inst != null) ? PlayerMgr.Inst.PlayerCtrller : null);
		if (bfsDamagePlayer != null)
		{
			bfsDamagePlayer.OnDamageTaken += BFS_OnPlayerDamageTaken;
		}
		MoveEnterPhase(Boss15MoveState.CustomMotion, keepCurrentMotion: true);
		SetBossMove(Vector3.zero, instantMove: true);
		SetBossFaceDirection(GetToPlayerDirection(), lockFacing: true, instantFlip: true);
		Boss15_EnterWandSkillControlledState(resetBladeVisual: true);
		Boss15_BeginRaisedWandSway();
		bfsControlsWand = true;
		bfsWandStartOffset = ((boss15Wand != null) ? (boss15Wand.transform.position - base.transform.position) : Vector3.zero);
		bfsWandStartRotation = ((boss15Wand != null) ? boss15Wand.transform.rotation : Quaternion.identity);
		boss15Wand?.PlayWandChargeParticle();
		BFS_ApplyWandRaiseMotion(0f);
		if (BFS_WandRaiseDuration <= 0f)
		{
			BFS_BeginAttack();
		}
	}

	private void BFS_OnPlayerDamageTaken(TakeDamageInfo_Dots info)
	{
		if (bfsAttackStarted && !(bfsCastTimer >= BFS_GetDuration()) && !info.immuneDamage && !(info.realDamage <= 0.0) && !(info.attackerEntity != myPpt.myEntity) && (info.spell.Config.Id == 10031 || info.spell.Config.Id == 90511))
		{
			float num = BFS_GetRouteDuration();
			if (num > 0f && BFS_GetRingRotateSpeed() > 0f)
			{
				bfsRecoverySegments.Add(Mathf.FloorToInt(bfsCastTimer / num + 0.0001f) + 1);
			}
		}
	}

	private float BFS_GetRouteDuration()
	{
		float num = BFS_GetRingRotateSpeed();
		if (!(num > 0f))
		{
			return BFS_GetDuration();
		}
		return 360f / (float)BFS_GetButterflyCountPerRing() / (2f * num);
	}

	private static void BFS_SetRecoveryGaps(ref BFSInnerBulletColumnState column, int firstShot, int endShot, int gapCount)
	{
		int num = endShot - firstShot;
		if (num < 3)
		{
			column.GapFirstShot = firstShot;
			column.GapEndShot = endShot;
			column.EndGapFirstShot = (column.EndGapEndShot = 0);
			return;
		}
		int num2 = ((num >= 5) ? 1 : 0);
		int num3 = firstShot + num / 2;
		int num4 = Mathf.Min(gapCount, num3 - firstShot - num2);
		int num5 = Mathf.Min(gapCount, endShot - num2 - num3 - 1);
		column.GapFirstShot = firstShot + num2 + (num3 - firstShot - num2 - num4) / 2;
		column.GapEndShot = column.GapFirstShot + num4;
		column.EndGapFirstShot = num3 + 1 + (endShot - num2 - num3 - 1 - num5) / 2;
		column.EndGapEndShot = column.EndGapFirstShot + num5;
	}

	private void BFS_BeginAttack()
	{
		bfsAttackStarted = true;
		SetBossMove(Vector3.zero, instantMove: true);
		boss15Wand?.PlayWandChargeParticle();
		Vector3 safeDirection = GetSafeDirection(GetToPlayerDirection());
		bfsClockwiseBaseAngle = GetDirectionAngle(safeDirection);
		bfsCounterClockwiseBaseAngle = bfsClockwiseBaseAngle;
		SetBossFaceDirection(safeDirection, lockFacing: true, instantFlip: true);
		BFS_ApplyWandRaiseMotion(1f);
		if (BFS_GetDuration() > 0f)
		{
			if (BFS_GetFireRate() > 0f)
			{
				BFS_ShootBothRings();
			}
			if (BFS_InnerBulletFireRate > 0f)
			{
				BFS_ShootInnerBulletRings();
			}
		}
	}

	private void BFS_UpdateButterflyStorm()
	{
		if (BFS_GetDuration() <= 0f)
		{
			EndCurrentCastingSkill(0f - Mathf.Max(0f, BFS_SkillEndBonusWaitTime));
			return;
		}
		SetBossMove(Vector3.zero, instantMove: true);
		float num = Mathf.Max(0f, Time.deltaTime);
		if (!bfsAttackStarted)
		{
			SetBossFaceDirection(GetToPlayerDirection());
			float num2 = Mathf.Max(0f, BFS_WandRaiseDuration);
			float num3 = Mathf.Min(num, Mathf.Max(0f, num2 - bfsChargeTimer));
			bfsChargeTimer += num3;
			num -= num3;
			BFS_ApplyWandRaiseMotion((num2 <= 0f) ? 1f : (bfsChargeTimer / num2));
			if (bfsChargeTimer < num2)
			{
				return;
			}
			BFS_BeginAttack();
		}
		BFS_ApplyWandRaiseMotion(1f);
		float previousTimer = bfsCastTimer;
		bfsCastTimer += num;
		BFS_UpdateRingAngles(num);
		BFS_UpdateShootTimer(previousTimer, bfsCastTimer);
		if (bfsCastTimer >= BFS_GetDuration())
		{
			EndCurrentCastingSkill(0f - Mathf.Max(0f, BFS_SkillEndBonusWaitTime));
		}
	}

	private void BFS_ApplyWandRaiseMotion(float progress)
	{
		if (!(boss15Wand == null) && currentWandState == Boss15WandState.SkillControlled)
		{
			float num = SBS_EaseInOut(Mathf.Clamp01(progress));
			boss15Wand.transform.SetPositionAndRotation(Boss15_GetRaisedWandPositionOnFacingSide(base.transform.position + bfsWandStartOffset + Vector3.up * (Mathf.Max(0f, BFS_WandRaiseHeight) * num)), Quaternion.Slerp(bfsWandStartRotation, Quaternion.Euler(0f, 0f, BFS_WandRaisedZAngle), num));
			Boss15_ApplyRaisedWandSway(num);
			Boss15_KeepRaisedWandGripOnFacingSide();
		}
	}

	private void BFS_UpdateRingAngles(float deltaTime)
	{
		float num = BFS_GetRingRotateSpeed() * Mathf.Max(0f, deltaTime);
		bfsClockwiseBaseAngle = Mathf.Repeat(bfsClockwiseBaseAngle - num, 360f);
		bfsCounterClockwiseBaseAngle = Mathf.Repeat(bfsCounterClockwiseBaseAngle + num, 360f);
	}

	private void BFS_UpdateCenterMove()
	{
		Vector3 vector = Tool2D.IgnoreZPoint(BFS_GetRoomCenterPoint() - base.transform.position);
		float magnitude = vector.magnitude;
		if (magnitude <= BFS_GetCenterMoveStopDistance() || magnitude <= 0.0001f)
		{
			SetBossMove(Vector3.zero);
		}
		else
		{
			SetBossMove(vector / magnitude * GetCurrentMoveSpeed() * BFS_GetCenterMoveSpeedRatio());
		}
	}

	private void BFS_UpdateShootTimer(float previousTimer, float currentTimer)
	{
		float num = Mathf.Min(currentTimer, BFS_GetDuration()) - Mathf.Min(previousTimer, BFS_GetDuration());
		if (!(num <= 0f))
		{
			float frameEndOverrun = Mathf.Max(0f, currentTimer - BFS_GetDuration());
			BFS_UpdateShootStream(num, frameEndOverrun, BFS_GetFireRate(), ref bfsShootTimer, innerBullets: false);
			BFS_UpdateShootStream(num, frameEndOverrun, Mathf.Max(0f, BFS_InnerBulletFireRate), ref bfsInnerBulletShootTimer, innerBullets: true);
		}
	}

	private void BFS_UpdateShootStream(float activeDelta, float frameEndOverrun, float fireRate, ref float shootTimer, bool innerBullets)
	{
		if (fireRate <= 0f)
		{
			return;
		}
		float num = 1f / fireRate;
		shootTimer += activeDelta;
		int num2 = 0;
		while (shootTimer >= num && num2 < 8)
		{
			shootTimer -= num;
			float timeOffset = 0f - shootTimer - frameEndOverrun;
			if (innerBullets)
			{
				BFS_ShootInnerBulletRings(timeOffset);
			}
			else
			{
				BFS_ShootBothRings(timeOffset);
			}
			num2++;
		}
		if (num2 >= 8)
		{
			shootTimer = Mathf.Min(shootTimer, num);
		}
	}

	private void BFS_ShootBothRings(float timeOffset = 0f)
	{
		int num = BFS_GetButterflyCountPerRing();
		if (num > 0)
		{
			SpellSpawnParams ssp = BFS_CreateButterflySpawnParams();
			UnitSpellModifier usm = UnitBase.GetSSPModifier(in ssp);
			float angleStep = 360f / (float)num;
			float num2 = BFS_GetRingRotateSpeed() * timeOffset;
			BFS_ShootRing(ref ssp, ref usm, bfsClockwiseBaseAngle - num2, num, angleStep);
			BFS_ShootRing(ref ssp, ref usm, bfsCounterClockwiseBaseAngle + num2, num, angleStep);
		}
	}

	private void BFS_ShootInnerBulletRings(float timeOffset = 0f)
	{
		int num = BFS_GetButterflyCountPerRing();
		if (bfsClockwiseBulletColumns == null || bfsClockwiseBulletColumns.Length != num)
		{
			bfsClockwiseBulletColumns = new BFSInnerBulletColumnState[num];
			bfsCounterClockwiseBulletColumns = new BFSInnerBulletColumnState[num];
		}
		SpellSpawnParams ssp = BFS_CreateInnerBulletSpawnParams();
		UnitSpellModifier usm = UnitBase.GetSSPModifier(in ssp);
		float angleStep = 360f / (float)num;
		float num2 = BFS_GetRingRotateSpeed() * timeOffset;
		float baseAngle = bfsClockwiseBaseAngle - num2;
		float baseAngle2 = bfsCounterClockwiseBaseAngle + num2;
		float emissionTime = Mathf.Max(0f, bfsCastTimer + timeOffset);
		BFS_ShootRing(ref ssp, ref usm, baseAngle, num, angleStep, bfsClockwiseBulletColumns, emissionTime);
		BFS_ShootRing(ref ssp, ref usm, baseAngle2, num, angleStep, bfsCounterClockwiseBulletColumns, emissionTime);
	}

	private bool BFS_ShouldShootInnerBullet(ref BFSInnerBulletColumnState column, float emissionTime, bool playerFacingColumn = false)
	{
		float num = Mathf.Max(0f, BFS_InnerBulletFireRate);
		int num2 = BFS_GetInnerBulletGapCount();
		if (num2 <= 0 || num <= 0f)
		{
			return true;
		}
		float num3 = BFS_GetRingRotateSpeed();
		float num4 = BFS_GetRouteDuration();
		if (num4 <= 0f)
		{
			return true;
		}
		int num5 = ((num3 > 0f) ? Mathf.FloorToInt(emissionTime / num4 + 0.0001f) : 0);
		if (!column.HasSegment || column.SegmentIndex != num5)
		{
			column.HasSegment = true;
			column.SegmentIndex = num5;
			float num6 = ((num3 > 0f) ? ((float)num5 * num4) : 0f);
			float a = ((num3 > 0f) ? (((float)num5 + 1f) * num4) : BFS_GetDuration());
			a = Mathf.Min(a, BFS_GetDuration());
			int num7 = Mathf.CeilToInt(num6 * num - 0.0001f);
			int num8 = Mathf.CeilToInt(a * num - 0.0001f);
			int num9 = Mathf.Clamp(num2, 0, Mathf.Max(0, num8 - num7 - 2));
			float num10 = Mathf.Clamp(Mathf.Min(BFS_InnerBulletGapMinPercent, BFS_InnerBulletGapMaxPercent), 0f, 100f);
			float maxInclusive = Mathf.Clamp(Mathf.Max(BFS_InnerBulletGapMinPercent, BFS_InnerBulletGapMaxPercent), num10, 100f);
			int value = Mathf.RoundToInt((num6 + (a - num6) * (UnityEngine.Random.Range(num10, maxInclusive) * 0.01f)) * num - (float)(num9 - 1) * 0.5f);
			column.GapFirstShot = Mathf.Clamp(value, num7 + 1, Mathf.Max(num7 + 1, num8 - num9 - 1));
			column.EndGapFirstShot = 0;
			column.EndGapEndShot = 0;
			if (BFS_FirstWaveSoftProtection && playerFacingColumn && num5 == 0)
			{
				column.GapFirstShot = num7 + 1;
				column.EndGapEndShot = Mathf.Max(num7 + 1, num8 - 1);
				column.EndGapFirstShot = column.EndGapEndShot - num9;
			}
			column.GapEndShot = column.GapFirstShot + num9;
			if (bfsRecoverySegments.Contains(num5))
			{
				BFS_SetRecoveryGaps(ref column, num7, num8, num2);
			}
		}
		int num11 = Mathf.RoundToInt(emissionTime * num);
		bool num12 = num11 >= column.GapFirstShot && num11 < column.GapEndShot;
		bool flag = num11 >= column.EndGapFirstShot && num11 < column.EndGapEndShot;
		if (!num12)
		{
			return !flag;
		}
		return false;
	}

	private void BFS_ShootRing(ref SpellSpawnParams spellSsp, ref UnitSpellModifier usm, float baseAngle, int butterflyCount, float angleStep, BFSInnerBulletColumnState[] bulletColumns = null, float emissionTime = 0f)
	{
		Vector3 vector = Tool2D.IgnoreZPoint(base.transform.position);
		float num = Mathf.Max(0f, BFS_RingRadius);
		float num2 = Mathf.Max(0f, BFS_ButterflyHeight);
		for (int i = 0; i < butterflyCount; i++)
		{
			if (bulletColumns == null || BFS_ShouldShootInnerBullet(ref bulletColumns[i], emissionTime, i == 0))
			{
				Vector3 directionByAngle = GetDirectionByAngle(baseAngle + angleStep * (float)i);
				Vector3 spawnPosition = vector + directionByAngle * num;
				if (bulletColumns != null)
				{
					spawnPosition.y += BFS_InnerBulletYOffset;
				}
				spawnPosition.z = 0f - num2 + ((bulletColumns != null) ? BFS_InnerBulletZOffset : 0f);
				usm.SpawnPosition = spawnPosition;
				usm.Direction = directionByAngle;
				usm.ApplyToSSP(ref spellSsp);
				spellSsp.SourceShootDir = new float2(directionByAngle.x, directionByAngle.y);
				spellSsp.SourceShootTargetPosition = new float2(spawnPosition.x + directionByAngle.x, spawnPosition.y + directionByAngle.y);
				spellSsp.InShootCountIndex = 0;
				spellSsp.InMultiShootIndex = 0;
				UnitDotsSyncSystem.ShootSpell(spellSsp);
			}
		}
	}

	private SpellSpawnParams BFS_CreateButterflySpawnParams()
	{
		SpellSpawnParams ssp = UnitDotsSyncSystem.GetSpellPrototype(10031);
		ssp.ConfigComponentData.SpecialColorName = bfsSpecialColorName;
		ssp.IgnoreSpellSpecialShootCount = true;
		ssp.MovementComponentData.IsIgnoreWall = false;
		ssp.DisableResize = false;
		ssp.SpellExtraSizeRatio = (1f + Mathf.Max(0f, ssp.SpellExtraSizeRatio)) * Mathf.Max(1f, BFS_ButterflySizeMultiplier) - 1f;
		UnitSpellModifier sSPModifier = UnitBase.GetSSPModifier(in ssp);
		sSPModifier.Damage = Math.Max(0f, BFS_Damage);
		sSPModifier.Duration = BFS_GetButterflyLifeTime();
		sSPModifier.Speed = Mathf.Max(0f, BFS_ButterflySpeed);
		sSPModifier.Shooter = myPpt.myEntity;
		sSPModifier.MovementType = SpellSpecialMovementType.Normal;
		sSPModifier.Float1 = 0f;
		sSPModifier.Float2 = 0f;
		sSPModifier.Float3 = 0f;
		sSPModifier.SplitCount = Mathf.Max(0, BFS_SplitCount);
		sSPModifier.SplitDamageRatio = Mathf.Max(0f, BFS_SplitDamageRatio);
		sSPModifier.ApplyToSSP(ref ssp);
		return ssp;
	}

	private SpellSpawnParams BFS_CreateInnerBulletSpawnParams()
	{
		SpellSpawnParams ssp = UnitDotsSyncSystem.GetSpellPrototype(90511);
		ssp.IgnoreSpellSpecialShootCount = true;
		ssp.MovementComponentData.IsIgnoreWall = false;
		ssp.DisableResize = false;
		ssp.ForceScale = Mathf.Max(0.01f, BFS_InnerBulletScale);
		UnitSpellModifier sSPModifier = UnitBase.GetSSPModifier(in ssp);
		sSPModifier.Damage = Math.Max(0f, BFS_Damage);
		sSPModifier.Duration = BFS_GetButterflyLifeTime();
		sSPModifier.Speed = Mathf.Max(0f, BFS_ButterflySpeed);
		sSPModifier.Shooter = myPpt.myEntity;
		sSPModifier.MovementType = SpellSpecialMovementType.Normal;
		sSPModifier.SplitCount = 0;
		sSPModifier.ApplyToSSP(ref ssp);
		return ssp;
	}

	private int BFS_GetButterflyCountPerRing()
	{
		return Mathf.Max(1, BFS_ButterflyCountPerRing);
	}

	private float BFS_GetRingRotateSpeed()
	{
		return Mathf.Max(0f, (GetCurrentBossState() == Boss15State.Phase2) ? BFS_P2RingRotateSpeed : BFS_RingRotateSpeed);
	}

	private int BFS_GetInnerBulletGapCount()
	{
		return Mathf.Max(0, (GetCurrentBossState() == Boss15State.Phase2) ? BFS_P2InnerBulletGapCount : BFS_InnerBulletGapCount);
	}

	private float BFS_GetDuration()
	{
		return Mathf.Max(0f, BFS_Duration);
	}

	private float BFS_GetFireRate()
	{
		return Mathf.Max(0f, BFS_FireRate);
	}

	private float BFS_GetButterflyLifeTime()
	{
		return Mathf.Max(0.0001f, BFS_ButterflyLifeTime);
	}

	private float BFS_GetCenterMoveSpeedRatio()
	{
		return Mathf.Max(0f, BFS_CenterMoveSpeedRatio);
	}

	private float BFS_GetCenterMoveStopDistance()
	{
		return Mathf.Max(0f, BFS_CenterMoveStopDistance);
	}

	private Vector3 BFS_GetRoomCenterPoint()
	{
		RoomController roomController = ((LevelMgr.Inst != null) ? LevelMgr.Inst.CurrentRoomCtrller : null);
		if (!(roomController != null))
		{
			return Tool2D.IgnoreZPoint(base.transform.position);
		}
		return Tool2D.IgnoreZPoint(roomController.CenterPoint);
	}

	private void BFS_ResetRuntimeState()
	{
		if (bfsDamagePlayer != null)
		{
			bfsDamagePlayer.OnDamageTaken -= BFS_OnPlayerDamageTaken;
		}
		bfsDamagePlayer = null;
		bfsRecoverySegments.Clear();
		bfsSpecialColorName = default(FixedString32Bytes);
		if (bfsControlsWand)
		{
			boss15Wand?.StopWandChargeParticle(clear: true);
			if (currentWandState == Boss15WandState.SkillControlled)
			{
				Boss15_EnterWandFollowHandState();
			}
		}
		bfsControlsWand = false;
		bfsAttackStarted = false;
		bfsChargeTimer = 0f;
		bfsWandStartOffset = Vector3.zero;
		bfsWandStartRotation = Quaternion.identity;
		bfsCastTimer = 0f;
		bfsShootTimer = 0f;
		bfsInnerBulletShootTimer = 0f;
		bfsClockwiseBaseAngle = 0f;
		bfsCounterClockwiseBaseAngle = 0f;
		bfsClockwiseBulletColumns = null;
		bfsCounterClockwiseBulletColumns = null;
	}

	private Vector3 GWH_GetHandUpDirection(Vector3 gripUp)
	{
		if (gwhCompletedWaveCount == 0 && !gwhHammerSwingStarted)
		{
			Boss15GWHStage boss15GWHStage = gwhStage;
			if ((boss15GWHStage == Boss15GWHStage.Intro || boss15GWHStage == Boss15GWHStage.Warning) && !(boss15Wand == null))
			{
				Vector3 vector = GWH_GetHammerChargeRotation() * Quaternion.Inverse(boss15Wand.transform.rotation) * gripUp;
				if (gwhStage == Boss15GWHStage.Intro)
				{
					float progress = ((GWH_HandPrepareRotateDuration <= 0f) ? 1f : Mathf.Clamp01(gwhStageTimer / GWH_HandPrepareRotateDuration));
					vector = Vector3.Slerp(gwhHandPrepareStartUp, vector, SBS_EaseInOut(progress));
				}
				return vector;
			}
		}
		return gripUp;
	}

	private void GWH_StartGroundWaveHammer()
	{
		GWH_ResetRuntimeState();
		GWH_CacheIntroEdgeMoveDirection();
		MoveEnterPhase(Boss15MoveState.CustomMotion, keepCurrentMotion: true);
		SetBossMove(Vector3.zero, instantMove: true);
		GWH_UpdateCastingPose(instantFlip: true);
		Boss15_EnterWandSkillControlledState(resetBladeVisual: true);
		GWH_CacheHammerReferencePoints();
		gwhCompletedWaveCount = 0;
		gwhWandReturnFinished = false;
		GWH_EnterIntroStage();
		GWH_UpdateCastingPose(instantFlip: true);
	}

	private void GWH_UpdateGroundWaveHammer()
	{
		GWH_UpdateCastingPose();
		switch (gwhStage)
		{
		case Boss15GWHStage.None:
			GWH_EnterIntroStage();
			break;
		case Boss15GWHStage.Intro:
			GWH_UpdateIntroStage();
			break;
		case Boss15GWHStage.Warning:
			GWH_UpdateWarningStage();
			break;
		case Boss15GWHStage.WaveInterval:
			GWH_UpdateWaveIntervalStage();
			break;
		case Boss15GWHStage.EndDelay:
			GWH_UpdateEndDelayStage();
			break;
		default:
			throw new ArgumentOutOfRangeException();
		}
	}

	private void GWH_EnterIntroStage()
	{
		GWH_RecycleCircleWarning();
		gwhHandPrepareStartUp = ((HandTransform != null) ? (Quaternion.Euler(0f, 0f, 0f - HandGripAngleOffset) * HandTransform.TransformVector(Vector3.up).normalized) : Vector3.up);
		gwhStage = Boss15GWHStage.Intro;
		gwhStageTimer = 0f;
		gwhWarningLocked = false;
		gwhHammerSwingStarted = false;
		gwhHammerReturnToHoverStarted = false;
		gwhWandReturnToHandStarted = false;
		gwhIntroHammerFadeInStarted = false;
		boss15Wand?.StopHammerParticles();
		GWH_ClearHammerGroundClip();
		if (boss15Wand == null)
		{
			GWH_EnterWarningStage();
			return;
		}
		Transform transform = boss15Wand.transform;
		Vector3 position = ((HandWandTransform != null) ? Boss15_GetWandRestPosition() : transform.position);
		Quaternion rotation = ((HandWandTransform != null) ? HandWandTransform.rotation : transform.rotation);
		transform.SetPositionAndRotation(position, rotation);
		transform.localScale = Vector3.one;
		boss15Wand.PlayOffhandMoveFadeParticle();
		GWH_PlayRotateHammerSE();
		gwhIntroWandStartPosition = position;
		gwhIntroWandStartZAngle = rotation.eulerAngles.z;
		if (GWH_GetIntroWandMoveDuration() <= 0f)
		{
			GWH_ApplyIntroWandMotion(1f);
			GWH_StartIntroHammerFadeIn();
		}
	}

	private void GWH_UpdateIntroStage()
	{
		if (boss15Wand == null)
		{
			GWH_EnterWarningStage();
			return;
		}
		gwhStageTimer += Time.deltaTime;
		if (!gwhIntroHammerFadeInStarted)
		{
			float num = GWH_GetIntroWandMoveDuration();
			float num2 = ((num <= 0f) ? 1f : Mathf.Clamp01(gwhStageTimer / num));
			GWH_ApplyIntroWandMotion(num2);
			if (num2 >= 1f)
			{
				GWH_StartIntroHammerFadeIn();
			}
		}
		else
		{
			GWH_ApplyIntroWandMotion(1f);
			if (gwhStageTimer >= GWH_GetIntroWandMoveDuration() + GWH_GetIntroWarningDelayAfterHammerExpand())
			{
				GWH_EnterWarningStage();
			}
		}
	}

	private void GWH_StartIntroHammerFadeIn()
	{
		if (!gwhIntroHammerFadeInStarted)
		{
			gwhIntroHammerFadeInStarted = true;
			GWH_ApplyIntroWandMotion(1f);
			boss15Wand?.StopOffhandMoveFadeParticle();
			boss15Wand?.PlayHammerFadeIn(-1f, Ease.OutSine);
			if (GWH_GetIntroWarningDelayAfterHammerExpand() <= 0f)
			{
				GWH_EnterWarningStage();
			}
		}
	}

	private void GWH_ApplyIntroWandMotion(float progress)
	{
		if (!(boss15Wand == null) && currentWandState == Boss15WandState.SkillControlled)
		{
			progress = Mathf.Clamp01(progress);
			float num = SBS_EaseInOut(progress);
			Vector3 position = Vector3.Lerp(gwhIntroWandStartPosition, GWH_GetHammerHoverPosition(), num);
			float z = GWH_GetHammerChargeRotation().eulerAngles.z;
			float z2 = gwhIntroWandStartZAngle + GWH_GetIntroWandAngleTravel(z) * num;
			GWH_SetHammerTransform(boss15Wand.transform, position, Quaternion.Euler(0f, 0f, z2));
			boss15Wand.SyncOffhandMoveFadeParticleDirection();
		}
	}

	private void GWH_EnterWarningStage()
	{
		if (gwhCompletedWaveCount >= GWH_GetWaveCount())
		{
			GWH_EnterEndDelayStage();
			return;
		}
		gwhStage = Boss15GWHStage.Warning;
		gwhStageTimer = 0f;
		gwhWarningLocked = false;
		gwhHammerSwingStarted = false;
		gwhHammerReturnToHoverStarted = false;
		gwhWandReturnToHandStarted = false;
		gwhWarningAngleOffset = GWH_GetWarningAngleOffsetForWave();
		boss15Wand?.StopHammerParticles();
		GWH_EnsureWarningAngleInitialized();
		if (gwhCompletedWaveCount == 0)
		{
			gwhWarningAngle = GWH_GetBossRadiusWarningTargetAngle();
		}
		gwhWarningPosition = GWH_GetBossRadiusWarningPosition();
		GWH_ClearHammerGroundClip();
		GWH_CreateCircleWarning();
	}

	private void GWH_UpdateWarningStage()
	{
		gwhStageTimer += Time.deltaTime;
		GWH_UpdateWarningPosition();
		GWH_UpdateWandWarningMotion();
		if (!(gwhStageTimer < GWH_GetWarningDuration()))
		{
			GWH_LockWarningPosition();
			GWH_ApplyHammerGroundMotion();
			Boss15_PlayBodySpineSingleCast();
			GWH_PlayHammerStrikeSE();
			Boss15_PlaySubHandHammerBounce();
			CamController.Inst?.SetShock(GWH_HammerImpactShock, Vector3.up, lockDirection: true);
			GWH_RecycleCircleWarning();
			GWH_ApplyWaveDamage();
			GWH_CreateGroundEffect();
			GWH_ShootBulletCircle();
			gwhCompletedWaveCount++;
			if (gwhCompletedWaveCount >= GWH_GetWaveCount())
			{
				GWH_EnterEndDelayStage();
			}
			else
			{
				GWH_EnterWaveIntervalStage();
			}
		}
	}

	private void GWH_EnterWaveIntervalStage()
	{
		gwhStage = Boss15GWHStage.WaveInterval;
		gwhStageTimer = 0f;
		gwhHammerReturnToHoverStarted = false;
		boss15Wand?.StopHammerParticles();
		GWH_ApplyHammerGroundMotion();
	}

	private void GWH_UpdateWaveIntervalStage()
	{
		gwhStageTimer += Time.deltaTime;
		GWH_UpdateWandWaveIntervalMotion();
		if (gwhStageTimer >= GWH_GetWaveIntervalRequiredDuration())
		{
			GWH_EnterWarningStage();
		}
	}

	private void GWH_EnterEndDelayStage()
	{
		GWH_RecycleCircleWarning();
		gwhStage = Boss15GWHStage.EndDelay;
		gwhStageTimer = 0f;
		gwhWandReturnFinished = false;
		gwhWandReturnToHandStarted = false;
		boss15Wand?.StopHammerParticles();
		GWH_ApplyHammerGroundMotion();
	}

	private void GWH_UpdateEndDelayStage()
	{
		gwhStageTimer += Time.deltaTime;
		GWH_UpdateWandEndDelayMotion();
		float num = Mathf.Max(Mathf.Max(0f, GWH_AfterLastWaveEndDelay), GWH_GetHammerGroundHoldDuration() + Mathf.Max(0f, GWH_WandReturnToHandDuration) + Mathf.Max(0f, 0.18f));
		if (gwhStageTimer >= num && gwhWandReturnFinished)
		{
			EndCurrentCastingSkill(0f - Mathf.Max(0f, GWH_SkillEndBonusWaitTime));
		}
	}

	private void GWH_UpdateCastingPose(bool instantFlip = false)
	{
		SetBossMove(GWH_GetCastingMove(), instantFlip);
		SetBossFaceDirection(GetToPlayerDirection(), lockFacing: true, instantFlip);
	}

	private void GWH_CreateCircleWarning()
	{
		GWH_RecycleCircleWarning();
		if (ObjPoolMgr.Inst == null)
		{
			return;
		}
		GameObject gO = ObjPoolMgr.Inst.GetGO(GWH_GetWarningAreaPath(), gwhWarningPosition);
		if (!(gO == null))
		{
			WarningArea component = gO.GetComponent<WarningArea>();
			if (component == null)
			{
				ObjPoolMgr.Inst.RecycleGO(gO);
				return;
			}
			gwhCurrentCircleWarning = component;
			component.Initialize(GWH_GetRadius(), GWH_GetWarningDuration());
		}
	}

	private void GWH_UpdateWarningPosition()
	{
		if (!gwhWarningLocked)
		{
			GWH_UpdateWarningAngle();
			gwhWarningPosition = GWH_GetBossRadiusWarningPosition();
			if (gwhStageTimer >= GWH_GetWarningLockStartTime())
			{
				GWH_LockWarningPosition();
			}
		}
		GWH_UpdateCircleWarningTransform();
	}

	private void GWH_UpdateCircleWarningTransform()
	{
		if (!(gwhCurrentCircleWarning == null) && gwhCurrentCircleWarning.gameObject.activeInHierarchy)
		{
			gwhCurrentCircleWarning.transform.position = gwhWarningPosition;
		}
	}

	private void GWH_LockWarningPosition()
	{
		if (!gwhWarningLocked)
		{
			gwhWarningLocked = true;
			GWH_EnsureWarningAngleInitialized();
			gwhWarningPosition = Tool2D.IgnoreZPoint(gwhWarningPosition);
		}
	}

	private void GWH_RecycleCircleWarning()
	{
		if (!(gwhCurrentCircleWarning == null))
		{
			WarningArea warningArea = gwhCurrentCircleWarning;
			gwhCurrentCircleWarning = null;
			if (ObjPoolMgr.Inst != null && warningArea.gameObject.activeInHierarchy)
			{
				ObjPoolMgr.Inst.RecycleGO(warningArea.gameObject);
			}
			else if (ObjPoolMgr.Inst == null)
			{
				warningArea.gameObject.SetActive(value: false);
			}
		}
	}

	private void GWH_ApplyWaveDamage()
	{
		float num = GWH_GetRadius();
		if (num <= 0f)
		{
			return;
		}
		GWH_CreateGroundShockEffect(num);
		gwhDamagedEntities.Clear();
		gwhProcessedSpellEntities.Clear();
		UnitDotsSyncSystem.GetCollidersInRange(gwhWarningPosition, num, GameConst.Filter_MonsterAoe, gwhDamageHits);
		int hitEffectCount = 0;
		for (int i = 0; i < gwhDamageHits.Count; i++)
		{
			UnitDotsSyncSystem.DistanceHitResult distanceHitResult = gwhDamageHits[i];
			Entity entity = distanceHitResult.entity;
			switch (UnitDotsSyncSystem.GetLayer(entity))
			{
			case 16777216u:
				if (!gwhProcessedSpellEntities.Contains(entity))
				{
					UnitDotsSyncSystem.ProcessHitSpell(entity, GWH_Damage, out var _);
					gwhProcessedSpellEntities.Add(entity);
					GWH_TryCreateHitEffect(distanceHitResult.point, ref hitEffectCount);
				}
				break;
			case 512u:
			case 32768u:
			case 131072u:
			case 2097152u:
				if (!gwhDamagedEntities.Contains(entity) && UnitDotsSyncSystem.HasComponent<UnitProperty_Dots>(entity))
				{
					TakeDamageInfo_Dots info = TakeDamageInfo_Dots.NewInfo(myPpt.myEntity);
					info.damage = GWH_Damage;
					Vector3 safeDirection = GetSafeDirection(distanceHitResult.point - gwhWarningPosition);
					info.beHitShakeDir = safeDirection;
					info.knockbackForce = safeDirection * Mathf.Max(0f, GWH_Knockback);
					UnitDotsSyncSystem.AddTakeDamageRequest(entity, info);
					gwhDamagedEntities.Add(entity);
					GWH_TryCreateHitEffect(distanceHitResult.point, ref hitEffectCount);
				}
				break;
			}
		}
	}

	private void GWH_CreateGroundShockEffect(float radius)
	{
		if (!(radius <= 0f) && !(ObjPoolMgr.Inst == null))
		{
			ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss15_Hammer_GroundShockRed", Tool2D.IgnoreZPoint(gwhWarningPosition), Quaternion.identity, Vector3.one * radius, 1f);
		}
	}

	private void GWH_TryCreateHitEffect(Vector3 position, ref int hitEffectCount)
	{
		if (hitEffectCount < Mathf.Max(0, GWH_HitEffectMaxCount) && !(ObjPoolMgr.Inst == null) && !(ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_MonsterPunch_Large", position, 1f) == null))
		{
			hitEffectCount++;
		}
	}

	private void GWH_PlayHammerStrikeSE()
	{
		SEMgr.Inst?.PlaySE("SE_Boss15HammerStrike");
	}

	private void GWH_PlaySwingHammerSE()
	{
		SEMgr.Inst?.PlaySE("SE_Boss15SwingHammer");
	}

	private void GWH_PlayRotateHammerSE()
	{
		SEMgr.Inst?.PlaySE("SE_Boss15RotateHammer");
	}

	private void GWH_ShootBulletCircle()
	{
		bool flag = GetCurrentBossState() == Boss15State.Phase2;
		int num = Mathf.Max(0, flag ? GWH_P2BulletCount : GWH_BulletCount);
		if (num > 0)
		{
			SpellSpawnParams ssp = UnitDotsSyncSystem.GetSpellPrototype(90491);
			ssp.DisableResize = true;
			ssp.MovementComponentData.IsIgnoreWall = false;
			UnitSpellModifier sSPModifier = UnitBase.GetSSPModifier(in ssp);
			sSPModifier.Duration = Mathf.Max(0.0001f, GWH_BulletLifeTime);
			sSPModifier.Damage = Math.Max(0f, GWH_BulletDamage);
			sSPModifier.Shooter = myPpt.myEntity;
			sSPModifier.MovementType = SpellSpecialMovementType.Normal;
			Vector3 vector = Tool2D.IgnoreZPoint(gwhWarningPosition);
			float speed = Mathf.Max(0f, GWH_BulletSpeed);
			float @float = (flag ? Mathf.Max(0f, GWH_P2BulletExtraDistanceConsumeDuration) : 0f);
			float num2 = (flag ? Mathf.Max(0f, GWH_P2BulletRingSpacing) : 0f);
			float num3 = Mathf.Max(0f, GWH_BulletSpawnRadius);
			float num4 = Mathf.Max(0f, GWH_BulletHeight);
			float num5 = 360f / (float)num;
			float num6 = GWH_BulletStartAngleOffset + GWH_GetBulletRingRandomStartAngle();
			sSPModifier.Speed = speed;
			sSPModifier.Float2 = @float;
			sSPModifier.Float3 = 0f;
			for (int i = 0; i < num; i++)
			{
				sSPModifier.Float1 = ((i % 2 == 0) ? (0f - num2) : 0f);
				Vector3 dir = Tool2D.GetDir(num6 + num5 * (float)i);
				Vector3 spawnPosition = vector + dir * num3;
				spawnPosition.z = 0f - num4;
				sSPModifier.SpawnPosition = spawnPosition;
				sSPModifier.Direction = dir;
				sSPModifier.ApplyToSSP(ref ssp);
				UnitDotsSyncSystem.ShootSpell(ssp);
			}
		}
	}

	private void GWH_CreateGroundEffect()
	{
		float num = GWH_GetRadius();
		float num2 = Mathf.Max(0f, GWH_GroundEffectDuration);
		if (!(num <= 0f) && !(num2 <= 0f) && !(ObjPoolMgr.Inst == null))
		{
			Vector3 vector = Tool2D.IgnoreZPoint(gwhWarningPosition);
			GameObject gO = ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss15_Hammer_GroundEffectRed", vector, Quaternion.identity, Vector3.one * num, num2);
			if (!(gO == null))
			{
				gwhGroundEffects.Add(new GWHGroundEffectRuntime
				{
					Effect = gO,
					Position = vector,
					Radius = num,
					Duration = GWH_GroundDamageAuraDuration
				});
			}
		}
	}

	private void GWH_UpdateGroundEffects()
	{
		if (gwhGroundEffects.Count <= 0)
		{
			return;
		}
		for (int num = gwhGroundEffects.Count - 1; num >= 0; num--)
		{
			GWHGroundEffectRuntime gWHGroundEffectRuntime = gwhGroundEffects[num];
			if (gWHGroundEffectRuntime == null || gWHGroundEffectRuntime.Effect == null || !gWHGroundEffectRuntime.Effect.activeSelf)
			{
				gwhGroundEffects.RemoveAt(num);
			}
			else
			{
				gWHGroundEffectRuntime.Timer += Time.deltaTime;
				if (gWHGroundEffectRuntime.Timer >= gWHGroundEffectRuntime.Duration)
				{
					gwhGroundEffects.RemoveAt(num);
				}
				else
				{
					gWHGroundEffectRuntime.DamageTimer += Time.deltaTime;
					float num2 = Mathf.Max(0.0001f, GWH_GroundEffectDamageInterval);
					while (gWHGroundEffectRuntime.DamageTimer >= num2)
					{
						gWHGroundEffectRuntime.DamageTimer -= num2;
						GWH_ApplyGroundEffectDamage(gWHGroundEffectRuntime);
					}
				}
			}
		}
	}

	private void GWH_ApplyGroundEffectDamage(GWHGroundEffectRuntime groundEffect)
	{
		if (groundEffect == null || groundEffect.Radius <= 0f)
		{
			return;
		}
		BigDouble bigDouble = Math.Max(0f, GWH_GroundEffectDamage);
		if (bigDouble <= 0.0)
		{
			return;
		}
		gwhGroundEffectDamagedEntities.Clear();
		UnitDotsSyncSystem.GetCollidersInRange(groundEffect.Position, groundEffect.Radius, GameConst.Filter_Friendly, gwhGroundEffectDamageHits);
		for (int i = 0; i < gwhGroundEffectDamageHits.Count; i++)
		{
			UnitDotsSyncSystem.DistanceHitResult distanceHitResult = gwhGroundEffectDamageHits[i];
			Entity entity = distanceHitResult.entity;
			if (!gwhGroundEffectDamagedEntities.Contains(entity) && UnitDotsSyncSystem.HasComponent<UnitProperty_Dots>(entity))
			{
				uint layer = UnitDotsSyncSystem.GetLayer(entity);
				if (layer == 512 || layer == 2097152)
				{
					TakeDamageInfo_Dots info = TakeDamageInfo_Dots.NewInfo(myPpt.myEntity);
					info.damage = bigDouble;
					info.beHitShakeDir = GetSafeDirection(distanceHitResult.point - groundEffect.Position);
					UnitDotsSyncSystem.AddTakeDamageRequest(entity, info);
					gwhGroundEffectDamagedEntities.Add(entity);
				}
			}
		}
	}

	private void GWH_RecycleAllGroundEffects()
	{
		if (ObjPoolMgr.Inst != null)
		{
			for (int num = gwhGroundEffects.Count - 1; num >= 0; num--)
			{
				GWHGroundEffectRuntime gWHGroundEffectRuntime = gwhGroundEffects[num];
				if (gWHGroundEffectRuntime?.Effect != null && gWHGroundEffectRuntime.Effect.activeInHierarchy)
				{
					ObjPoolMgr.Inst.RecycleGO(gWHGroundEffectRuntime.Effect);
				}
			}
		}
		else
		{
			for (int num2 = gwhGroundEffects.Count - 1; num2 >= 0; num2--)
			{
				GWHGroundEffectRuntime gWHGroundEffectRuntime2 = gwhGroundEffects[num2];
				if (gWHGroundEffectRuntime2?.Effect != null)
				{
					gWHGroundEffectRuntime2.Effect.SetActive(value: false);
				}
			}
		}
		gwhGroundEffects.Clear();
	}

	private void GWH_UpdateWandWarningMotion(bool instant = false)
	{
		if (!(boss15Wand == null) && currentWandState == Boss15WandState.SkillControlled)
		{
			if (!gwhHammerSwingStarted && gwhStageTimer >= GWH_GetHammerSwingStartTime())
			{
				GWH_StartHammerSwingMotion();
			}
			if (gwhHammerSwingStarted)
			{
				GWH_UpdateHammerSwingMotion();
			}
			else
			{
				GWH_UpdateHammerHoverMotion(instant);
			}
		}
	}

	private void GWH_UpdateHammerHoverMotion(bool instant = false)
	{
		if (!(boss15Wand == null) && currentWandState == Boss15WandState.SkillControlled)
		{
			Transform transform = boss15Wand.transform;
			Vector3 vector = GWH_GetHammerHoverPosition();
			Quaternion quaternion = GWH_GetHammerChargeRotation();
			if (instant)
			{
				GWH_SetHammerTransform(transform, vector, quaternion);
				return;
			}
			float t = 1f - Mathf.Exp((0f - Mathf.Max(0f, GWH_WandPositionLerp)) * Time.deltaTime);
			transform.position = Vector3.Lerp(transform.position, vector, t);
			float num = Mathf.Max(0f, GWH_WandAngularSpeed) * Time.deltaTime;
			transform.rotation = ((num <= 0f) ? quaternion : Quaternion.RotateTowards(transform.rotation, quaternion, num));
			transform.localScale = GWH_GetHammerVisualScale();
		}
	}

	private void GWH_StartHammerSwingMotion()
	{
		if (!(boss15Wand == null))
		{
			gwhHammerSwingStarted = true;
			boss15Wand.PlayHammerParticles();
			GWH_PlaySwingHammerSE();
			gwhHammerSwingStartPivotPosition = GWH_GetHammerSwingPivotWorldPosition();
			gwhHammerSwingStartRotation = boss15Wand.transform.rotation;
		}
	}

	private void GWH_UpdateHammerSwingMotion()
	{
		if (!(boss15Wand == null) && currentWandState == Boss15WandState.SkillControlled)
		{
			float num = GWH_GetHammerSwingDuration();
			float num2 = ((num <= 0f) ? 1f : Mathf.Clamp01((gwhStageTimer - GWH_GetHammerSwingStartTime()) / num));
			float t = SBS_EaseInOut(num2);
			Quaternion quaternion = GWH_GetHammerImpactRotation();
			Vector3 b = GWH_GetHammerGroundPivotPosition(quaternion);
			Vector3 pivotPosition = Vector3.Lerp(gwhHammerSwingStartPivotPosition, b, t);
			float t2 = SBS_EaseOutCubic(Mathf.Clamp01(num2 / GWH_GetHammerSwingZChangeRatio()));
			pivotPosition.z = Mathf.Lerp(gwhHammerSwingStartPivotPosition.z, b.z, t2);
			Quaternion rotation = Quaternion.Slerp(gwhHammerSwingStartRotation, quaternion, t);
			GWH_SetHammerTransformByPivot(boss15Wand.transform, pivotPosition, rotation);
			GWH_SetHammerGroundClip(enabled: true);
		}
	}

	private void GWH_UpdateWandWaveIntervalMotion()
	{
		if (boss15Wand == null || currentWandState != Boss15WandState.SkillControlled)
		{
			return;
		}
		float num = GWH_GetHammerGroundHoldDuration();
		if (gwhStageTimer < num)
		{
			GWH_ApplyHammerGroundMotion();
			return;
		}
		if (!gwhHammerReturnToHoverStarted)
		{
			gwhHammerReturnToHoverStarted = true;
			gwhHammerReturnToHoverStartPosition = boss15Wand.transform.position;
			gwhHammerReturnToHoverStartRotation = boss15Wand.transform.rotation;
		}
		float num2 = GWH_GetHammerReturnToHoverDuration();
		float num3 = ((num2 <= 0f) ? 1f : Mathf.Clamp01((gwhStageTimer - num) / num2));
		float t = SBS_EaseInOut(num3);
		Vector3 position = Vector3.Lerp(gwhHammerReturnToHoverStartPosition, GWH_GetHammerHoverPosition(), t);
		Quaternion rotation = Quaternion.Slerp(gwhHammerReturnToHoverStartRotation, GWH_GetHammerChargeRotation(), t);
		GWH_SetHammerTransform(boss15Wand.transform, position, rotation);
		if (num3 >= 1f)
		{
			GWH_ClearHammerGroundClip();
		}
		else
		{
			GWH_SetHammerGroundClip(enabled: true);
		}
	}

	private void GWH_UpdateWandEndDelayMotion()
	{
		if (!gwhWandReturnFinished)
		{
			float num = GWH_GetHammerGroundHoldDuration();
			if (gwhStageTimer < num)
			{
				GWH_ApplyHammerGroundMotion();
			}
			else if (!gwhWandReturnToHandStarted)
			{
				GWH_StartWandReturnToHandMotion();
			}
		}
	}

	private void GWH_ApplyHammerGroundMotion()
	{
		if (!(boss15Wand == null) && currentWandState == Boss15WandState.SkillControlled)
		{
			GWH_SetHammerTransformByLandPoint(boss15Wand.transform, GWH_GetHammerGroundLandPosition(), GWH_GetHammerImpactRotation());
			GWH_SetHammerGroundClip(enabled: true);
		}
	}

	private void GWH_StartWandReturnToHandMotion()
	{
		GWH_KillWandMotionTween();
		gwhWandReturnToHandStarted = true;
		if (boss15Wand == null || HandWandTransform == null)
		{
			gwhWandReturnFinished = true;
			Boss15_EnterWandFollowHandState();
			return;
		}
		float num = Mathf.Max(0f, GWH_WandReturnToHandDuration);
		GWH_ClearHammerGroundClip();
		boss15Wand.PlayHammerFadeOut(-1f, Ease.InSine);
		if (num <= 0f)
		{
			gwhWandReturnFinished = true;
			Boss15_EnterWandSettlingToHandState();
			return;
		}
		Vector3 startPosition = boss15Wand.transform.position;
		Quaternion startRotation = boss15Wand.transform.rotation;
		gwhWandMotionTween = DOTween.To(() => 0f, delegate(float progress)
		{
			if (!(boss15Wand == null) && !(HandWandTransform == null))
			{
				float t = SBS_EaseInOut(progress);
				boss15Wand.transform.position = Vector3.Lerp(startPosition, Boss15_GetWandRestPosition(), t);
				boss15Wand.transform.rotation = Quaternion.Slerp(startRotation, HandWandTransform.rotation, t);
			}
		}, 1f, num).SetEase(Ease.Linear).OnComplete(delegate
		{
			gwhWandMotionTween = null;
			gwhWandReturnFinished = true;
			Boss15_EnterWandSettlingToHandState();
		});
	}

	private void GWH_SetHammerTransform(Transform wandTransform, Vector3 position, Quaternion rotation)
	{
		if (!(wandTransform == null))
		{
			wandTransform.SetPositionAndRotation(position, rotation);
			wandTransform.localScale = GWH_GetHammerVisualScale();
		}
	}

	private void GWH_SetHammerTransformByPivot(Transform wandTransform, Vector3 pivotPosition, Quaternion rotation)
	{
		if (!(wandTransform == null))
		{
			Vector3 vector = Vector3.Scale(GWH_GetHammerSwingPivotLocalPosition(), GWH_GetHammerVisualScale());
			GWH_SetHammerTransform(wandTransform, pivotPosition - rotation * vector, rotation);
		}
	}

	private void GWH_SetHammerTransformByLandPoint(Transform wandTransform, Vector3 landPosition, Quaternion rotation)
	{
		if (!(wandTransform == null))
		{
			Vector3 vector = Vector3.Scale(GWH_GetHammerLandLocalPosition(), GWH_GetHammerVisualScale());
			GWH_SetHammerTransform(wandTransform, landPosition - rotation * vector, rotation);
		}
	}

	private Vector3 GWH_GetHammerSwingPivotLocalPosition()
	{
		if (!gwhHammerReferencePointsCached)
		{
			GWH_CacheHammerReferencePoints();
		}
		return gwhHammerSwingPivotLocalPosition;
	}

	private Vector3 GWH_CalculateHammerSwingPivotLocalPosition()
	{
		if (boss15Wand == null || boss15Wand.HammerSprite == null)
		{
			return Vector3.zero;
		}
		SpriteRenderer hammerSprite = boss15Wand.HammerSprite;
		Vector3 position = Vector3.zero;
		if (hammerSprite.sprite != null)
		{
			Bounds bounds = hammerSprite.sprite.bounds;
			float t = Mathf.Clamp01(GWH_HammerSwingPivotFromBottomRatio);
			position = new Vector3(bounds.center.x, Mathf.Lerp(bounds.min.y, bounds.max.y, t), bounds.center.z);
		}
		return boss15Wand.transform.InverseTransformPoint(hammerSprite.transform.TransformPoint(position));
	}

	private Vector3 GWH_GetHammerLandLocalPosition()
	{
		if (!gwhHammerReferencePointsCached)
		{
			GWH_CacheHammerReferencePoints();
		}
		return gwhHammerLandLocalPosition;
	}

	private Vector3 GWH_CalculateHammerLandLocalPosition()
	{
		if (boss15Wand == null)
		{
			return Vector3.zero;
		}
		if (boss15Wand.HammerLandTransform != null)
		{
			return boss15Wand.transform.InverseTransformPoint(boss15Wand.HammerLandTransform.position);
		}
		if (boss15Wand.HammerSprite == null)
		{
			return Vector3.zero;
		}
		SpriteRenderer hammerSprite = boss15Wand.HammerSprite;
		Vector3 position = ((hammerSprite.sprite != null) ? hammerSprite.sprite.bounds.center : Vector3.zero);
		return boss15Wand.transform.InverseTransformPoint(hammerSprite.transform.TransformPoint(position));
	}

	private void GWH_CacheHammerReferencePoints()
	{
		if (boss15Wand == null)
		{
			gwhHammerReferencePointsCached = false;
			gwhHammerSwingPivotLocalPosition = Vector3.zero;
			gwhHammerLandLocalPosition = Vector3.zero;
		}
		else
		{
			gwhHammerSwingPivotLocalPosition = GWH_CalculateHammerSwingPivotLocalPosition();
			gwhHammerLandLocalPosition = GWH_CalculateHammerLandLocalPosition();
			gwhHammerReferencePointsCached = true;
		}
	}

	private Vector3 GWH_GetHammerSwingPivotWorldPosition()
	{
		if (boss15Wand == null)
		{
			return Vector3.zero;
		}
		return boss15Wand.transform.TransformPoint(GWH_GetHammerSwingPivotLocalPosition());
	}

	private Vector3 GWH_GetHammerGroundPivotPosition(Quaternion impactRotation)
	{
		Vector3 vector = Vector3.Scale(GWH_GetHammerSwingPivotLocalPosition(), GWH_GetHammerVisualScale());
		Vector3 vector2 = Vector3.Scale(GWH_GetHammerLandLocalPosition(), GWH_GetHammerVisualScale());
		return GWH_GetHammerGroundLandPosition() + impactRotation * (vector - vector2);
	}

	private Vector3 GWH_GetHammerHoverPosition()
	{
		Vector3 result = Tool2D.IgnoreZPoint(base.transform.position) + Vector3.up * GWH_WandHeightOffset;
		result.z = GWH_HammerHoverZ;
		return result;
	}

	private Vector3 GWH_GetHammerGroundLandPosition()
	{
		Vector3 result = Tool2D.IgnoreZPoint(gwhWarningPosition);
		result.z = GWH_HammerSwingZ;
		return result;
	}

	private Quaternion GWH_GetHammerChargeRotation()
	{
		return Quaternion.Euler(0f, 0f, GWH_GetHammerFacingAngle(GWH_HammerChargeAngle));
	}

	private Quaternion GWH_GetHammerImpactRotation()
	{
		return Quaternion.Euler(0f, 0f, GWH_GetHammerFacingAngle(GWH_HammerImpactAngle));
	}

	private float GWH_GetHammerFacingAngle(float angle)
	{
		if (!GWH_IsHammerVisualRight())
		{
			return 0f - angle;
		}
		return angle;
	}

	private Vector3 GWH_GetHammerVisualScale()
	{
		return new Vector3(GWH_IsHammerVisualRight() ? 1f : (-1f), 1f, 1f);
	}

	private bool GWH_IsHammerVisualRight()
	{
		if (!gwhWarningAngleInitialized)
		{
			return isFaceRight;
		}
		return GWH_GetHorizontalSide(gwhWarningAngle) > 0;
	}

	private float GWH_GetHammerSwingDuration()
	{
		return Mathf.Max(0f, GWH_HammerSwingDuration);
	}

	private float GWH_GetHammerSwingStartTime()
	{
		return Mathf.Max(0f, GWH_GetWarningDuration() - GWH_GetHammerSwingDuration());
	}

	private float GWH_GetWarningLockStartTime()
	{
		return Mathf.Max(0f, GWH_GetWarningDuration() - GWH_GetWarningLockBeforeImpactTime());
	}

	private float GWH_GetHammerSwingZChangeRatio()
	{
		return Mathf.Clamp(GWH_HammerSwingZChangeRatio, 0.01f, 1f);
	}

	private float GWH_GetHammerGroundHoldDuration()
	{
		return Mathf.Max(0f, GWH_HammerGroundHoldDuration);
	}

	private float GWH_GetHammerReturnToHoverDuration()
	{
		return Mathf.Max(0f, GWH_HammerReturnToHoverDuration);
	}

	private float GWH_GetWaveIntervalRequiredDuration()
	{
		return Mathf.Max(Mathf.Max(0f, GWH_WaveInterval), GWH_GetHammerGroundHoldDuration() + GWH_GetHammerReturnToHoverDuration());
	}

	private Vector3 GWH_GetCastingMove()
	{
		if (gwhStage == Boss15GWHStage.None)
		{
			return Vector3.zero;
		}
		Vector3 result = GWH_GetMoveToPlayerMotion();
		if (gwhStage == Boss15GWHStage.Intro)
		{
			result += gwhIntroEdgeMoveDirection * Mathf.Max(0f, GWH_IntroEdgeMoveSpeed);
		}
		return result;
	}

	private void GWH_CacheIntroEdgeMoveDirection()
	{
		gwhIntroEdgeMoveDirection = Vector3.zero;
		RoomController roomController = ((LevelMgr.Inst != null) ? LevelMgr.Inst.CurrentRoomCtrller : null);
		float num = Mathf.Max(0f, GWH_IntroCenterAvoidRadius);
		if (!(roomController == null) && !(num <= 0f) && !(roomController.RoomScale.x <= 0f) && !(roomController.RoomScale.y <= 0f))
		{
			Vector3 vector = Tool2D.IgnoreZPoint(base.transform.position - roomController.CenterPoint);
			if (!(vector.sqrMagnitude > num * num))
			{
				float num2 = roomController.RoomScale.x * 0.5f - Mathf.Abs(vector.x);
				float num3 = roomController.RoomScale.y * 0.5f - Mathf.Abs(vector.y);
				gwhIntroEdgeMoveDirection = ((num2 <= num3) ? new Vector3((vector.x >= 0f) ? 1f : (-1f), 0f, 0f) : new Vector3(0f, (vector.y >= 0f) ? 1f : (-1f), 0f));
			}
		}
	}

	private Vector3 GWH_GetMoveToPlayerMotion()
	{
		Vector3 toPlayerDirection = GetToPlayerDirection();
		if (toPlayerDirection.sqrMagnitude <= 0.0001f)
		{
			return Vector3.zero;
		}
		return toPlayerDirection * GetCurrentMoveSpeed() * GWH_GetMoveToPlayerSpeedRatio();
	}

	private float GWH_GetMoveToPlayerSpeedRatio()
	{
		if (GWH_IsBeforeFirstImpactStart())
		{
			return Mathf.Max(0f, GWH_BeforeFirstImpactMoveToPlayerSpeedRatio);
		}
		return Mathf.Max(0f, GWH_MoveToPlayerSpeedRatio);
	}

	private bool GWH_IsBeforeFirstImpactStart()
	{
		if (gwhCompletedWaveCount != 0)
		{
			return false;
		}
		if (gwhStage != Boss15GWHStage.Intro)
		{
			if (gwhStage == Boss15GWHStage.Warning)
			{
				return !gwhHammerSwingStarted;
			}
			return false;
		}
		return true;
	}

	private void GWH_SetHammerGroundClip(bool enabled)
	{
		if (!enabled)
		{
			GWH_ClearHammerGroundClip();
		}
		else
		{
			boss15Wand?.SetHammerWorldClip(enabled: true, Tool2D.IgnoreZPoint(gwhWarningPosition), Vector3.up);
		}
	}

	private void GWH_ClearHammerGroundClip()
	{
		boss15Wand?.SetHammerWorldClip(enabled: false, Vector3.zero, Vector3.up);
	}

	private void GWH_KillWandMotionTween()
	{
		gwhWandMotionTween?.Kill();
		gwhWandMotionTween = null;
	}

	private void GWH_ResetRuntimeState(bool recycleGroundEffects = false)
	{
		GWH_KillWandMotionTween();
		GWH_RecycleCircleWarning();
		if (recycleGroundEffects)
		{
			GWH_RecycleAllGroundEffects();
		}
		gwhStage = Boss15GWHStage.None;
		gwhIntroEdgeMoveDirection = Vector3.zero;
		gwhStageTimer = 0f;
		gwhCompletedWaveCount = 0;
		gwhWarningPosition = Vector3.zero;
		gwhWarningAngle = 0f;
		gwhWarningAngleOffset = 0f;
		gwhWarningAngleInitialized = false;
		gwhWarningLocked = false;
		gwhIntroWandStartPosition = Vector3.zero;
		gwhIntroWandStartZAngle = 0f;
		gwhIntroHammerFadeInStarted = false;
		gwhWandReturnFinished = false;
		gwhHammerSwingStarted = false;
		gwhHammerReturnToHoverStarted = false;
		gwhWandReturnToHandStarted = false;
		gwhHammerSwingStartPivotPosition = Vector3.zero;
		gwhHammerSwingStartRotation = Quaternion.identity;
		gwhHammerReturnToHoverStartPosition = Vector3.zero;
		gwhHammerReturnToHoverStartRotation = Quaternion.identity;
		gwhHammerReferencePointsCached = false;
		gwhHammerSwingPivotLocalPosition = Vector3.zero;
		gwhHammerLandLocalPosition = Vector3.zero;
		boss15Wand?.StopHammerParticles();
		GWH_ClearHammerGroundClip();
		gwhDamageHits.Clear();
		gwhDamagedEntities.Clear();
		gwhProcessedSpellEntities.Clear();
		gwhGroundEffectDamageHits.Clear();
		gwhGroundEffectDamagedEntities.Clear();
	}

	private string GWH_GetWarningAreaPath()
	{
		return "Prefabs/Mixed/WarningArea_Circle" + (GameMgr.IsHarmony_Static ? " Purple" : "");
	}

	private Vector3 GWH_GetPlayerGroundPoint()
	{
		if (!(PlayerMgr.Inst != null))
		{
			return Tool2D.IgnoreZPoint(base.transform.position);
		}
		return Tool2D.IgnoreZPoint(PlayerMgr.Inst.PlayerPoint);
	}

	private void GWH_EnsureWarningAngleInitialized()
	{
		if (!gwhWarningAngleInitialized)
		{
			gwhWarningAngle = (isFaceRight ? 0f : 180f);
			gwhWarningAngleInitialized = true;
		}
	}

	private void GWH_UpdateWarningAngle()
	{
		GWH_EnsureWarningAngleInitialized();
		float target = GWH_GetBossRadiusWarningTargetAngle();
		float num = GWH_GetWarningFixedTurnSpeed();
		if (GWH_TryGetFirstWarningSlowdownTurnSpeed(out var turnSpeed))
		{
			num = turnSpeed;
		}
		else if (num <= 0f)
		{
			gwhWarningAngle = target;
			return;
		}
		gwhWarningAngle = Mathf.MoveTowardsAngle(gwhWarningAngle, target, num * Time.deltaTime);
	}

	private bool GWH_TryGetFirstWarningSlowdownTurnSpeed(out float turnSpeed)
	{
		turnSpeed = 0f;
		float num = Mathf.Min(Mathf.Max(0f, GWH_FirstWarningSlowdownDuration), GWH_GetWarningDuration());
		if (gwhCompletedWaveCount != 0 || num <= 0f)
		{
			return false;
		}
		float num2 = GWH_GetWarningDuration() - num;
		if (gwhStageTimer < num2)
		{
			return false;
		}
		float num3 = GWH_GetWarningLockStartTime();
		float num4 = ((num3 <= num2) ? 0f : (1f - Mathf.Clamp01((gwhStageTimer - num2) / (num3 - num2))));
		float num5 = Mathf.Max(0f, GWH_FirstWarningSlowdownTurnSpeed);
		float num6 = GWH_GetWarningFixedTurnSpeed();
		if (num6 > 0f)
		{
			num5 = Mathf.Min(num5, num6);
		}
		turnSpeed = num5 * num4 * num4;
		return true;
	}

	private float GWH_GetBossRadiusWarningTargetAngle()
	{
		return GWH_GetPlayerAngleFromBoss() + gwhWarningAngleOffset;
	}

	private float GWH_GetPlayerAngleFromBoss()
	{
		if (PlayerMgr.Inst != null)
		{
			Vector3 vector = Tool2D.IgnoreZPoint(PlayerMgr.Inst.PlayerPoint - base.transform.position);
			if (vector.sqrMagnitude > 0.0001f)
			{
				return Mathf.Atan2(vector.y, vector.x) * 57.29578f;
			}
		}
		if (!gwhWarningAngleInitialized)
		{
			if (!isFaceRight)
			{
				return 180f;
			}
			return 0f;
		}
		return gwhWarningAngle;
	}

	private float GWH_ClampAngleToHorizontalAttackRange(float angle)
	{
		angle = Mathf.DeltaAngle(0f, angle);
		float num = GWH_GetAttackHorizontalHalfAngle();
		if (num >= 90f)
		{
			return angle;
		}
		if (Mathf.Abs(angle) <= num)
		{
			return angle;
		}
		float num2 = 180f - num;
		if (angle >= num2 || angle <= 0f - num2)
		{
			return angle;
		}
		if (angle > 0f)
		{
			if (!(Mathf.Abs(Mathf.DeltaAngle(angle, num)) <= Mathf.Abs(Mathf.DeltaAngle(angle, num2))))
			{
				return num2;
			}
			return num;
		}
		if (!(Mathf.Abs(Mathf.DeltaAngle(angle, 0f - num)) <= Mathf.Abs(Mathf.DeltaAngle(angle, 0f - num2))))
		{
			return 0f - num2;
		}
		return 0f - num;
	}

	private bool GWH_IsWarningSideSwitching(float currentAngle, float targetAngle)
	{
		return GWH_GetHorizontalSide(currentAngle) != GWH_GetHorizontalSide(targetAngle);
	}

	private int GWH_GetHorizontalSide(float angle)
	{
		if (!(Mathf.Cos(angle * (MathF.PI / 180f)) >= 0f))
		{
			return -1;
		}
		return 1;
	}

	private Vector3 GWH_GetBossRadiusWarningPosition()
	{
		GWH_EnsureWarningAngleInitialized();
		Vector3 vector = GWH_GetDirectionByAngle(gwhWarningAngle);
		return Tool2D.IgnoreZPoint(base.transform.position) + vector * GWH_GetWarningDistanceFromBoss();
	}

	private Vector3 GWH_GetDirectionByAngle(float angle)
	{
		float f = angle * (MathF.PI / 180f);
		return new Vector3(Mathf.Cos(f), Mathf.Sin(f), 0f).normalized;
	}

	private int GWH_GetWaveCount()
	{
		return Mathf.Max(1, GWH_WaveCount);
	}

	private float GWH_GetRadius()
	{
		return Mathf.Max(0f, GWH_Radius);
	}

	private float GWH_GetWarningDistanceFromBoss()
	{
		return Mathf.Max(0f, GWH_WarningDistanceFromBoss);
	}

	private float GWH_GetWarningFixedTurnSpeed()
	{
		return Mathf.Max(0f, GWH_WarningFixedTurnSpeed);
	}

	private float GWH_GetIntroWandMoveDuration()
	{
		return Mathf.Max(0f, GWH_IntroWandMoveDuration);
	}

	private float GWH_GetIntroWarningDelayAfterHammerExpand()
	{
		return Mathf.Max(0f, GWH_IntroWarningDelayAfterHammerExpand);
	}

	private float GWH_GetIntroWandSpinAngle()
	{
		return GWH_IntroWandSpinAngle;
	}

	private float GWH_GetIntroWandAngleTravel(float targetZAngle)
	{
		float num = GWH_GetIntroWandSpinAngle();
		if (Mathf.Abs(num) <= 0.001f)
		{
			return Mathf.DeltaAngle(gwhIntroWandStartZAngle, targetZAngle);
		}
		return ((Mathf.Sign(num) > 0f) ? Mathf.Repeat(targetZAngle - gwhIntroWandStartZAngle, 360f) : (0f - Mathf.Repeat(gwhIntroWandStartZAngle - targetZAngle, 360f))) + num;
	}

	private float GWH_GetWarningAngleOffsetForWave()
	{
		float num = Mathf.Max(0f, GWH_WarningLockAngleRandomRange);
		if (gwhCompletedWaveCount <= 0 || num <= 0f)
		{
			return 0f;
		}
		return UnityEngine.Random.Range(0f, num) * GWH_GetWarningAngleOffsetSignForWave();
	}

	private float GWH_GetWarningAngleOffsetSignForWave()
	{
		if ((gwhCompletedWaveCount - 1) % 2 != 0)
		{
			return 1f;
		}
		return -1f;
	}

	private float GWH_GetBulletRingRandomStartAngle()
	{
		return UnityEngine.Random.Range(0f, 360f);
	}

	private float GWH_GetWarningSideSwitchTurnSpeed()
	{
		return Mathf.Max(0f, GWH_WarningSideSwitchTurnSpeed);
	}

	private float GWH_GetAttackHorizontalHalfAngle()
	{
		return Mathf.Clamp(GWH_AttackHorizontalHalfAngle, 0f, 90f);
	}

	private float GWH_GetWarningLockBeforeImpactTime()
	{
		return Mathf.Max(0f, GWH_WarningLockBeforeImpactTime);
	}

	private float GWH_GetWarningDuration()
	{
		return Mathf.Max(0.0001f, GWH_WarningDuration + GWH_GetCurrentWarningExtraDuration());
	}

	private float GWH_GetCurrentWarningExtraDuration()
	{
		if (gwhCompletedWaveCount != 0)
		{
			return 0f;
		}
		return Mathf.Max(0f, GWH_FirstWarningExtraDuration);
	}

	private void OnDrawGizmos()
	{
		LHB_DrawDamageGizmos();
		ASW_DrawArrowDamageGizmos();
		SBD_DrawSlashBoxDamageGizmos();
		MS_DrawSpawnAreaGizmos();
	}

	private void Boss15_SetHandFireVisible(bool visible)
	{
		if (WandHandFireTransform != null && WandHandFireTransform.gameObject.activeSelf != visible)
		{
			WandHandFireTransform.gameObject.SetActive(visible);
		}
		if (SubHandFireTransform != null && SubHandFireTransform.gameObject.activeSelf != visible)
		{
			SubHandFireTransform.gameObject.SetActive(visible);
		}
	}

	private void Boss15_UpdateHandFireVisuals()
	{
		Boss15_UpdateHandFireVisual(WandHandFireTransform, HandTransform);
		Boss15_UpdateHandFireVisual(SubHandFireTransform, SubHandTransform);
	}

	private void Boss15_UpdateHandFireVisual(Transform fire, Transform hand)
	{
		if (fire == null || hand == null || fire == hand)
		{
			return;
		}
		Transform parent = fire.parent;
		if (parent != null)
		{
			Vector3 vector = parent.TransformVector(Vector3.right);
			Vector3 vector2 = parent.TransformVector(Vector3.up);
			if (Mathf.Abs(vector.x * vector2.y - vector.y * vector2.x) <= 0.0001f)
			{
				return;
			}
		}
		fire.position = hand.position + HandFirePositionOffset;
		Vector3 vector3 = fire.TransformVector(Vector3.up);
		float current = Mathf.Atan2(vector3.y, vector3.x) * 57.29578f;
		current = Mathf.MoveTowardsAngle(current, 90f, Mathf.Max(0f, HandFireUprightSpeed) * Time.deltaTime);
		Vector3 vector4 = Quaternion.Euler(0f, 0f, current - 90f) * Vector3.up;
		Vector3 vector5 = ((parent != null) ? parent.InverseTransformVector(vector4) : vector4);
		vector5 *= ((fire.localScale.y < 0f) ? (-1f) : 1f);
		fire.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(vector5.y, vector5.x) * 57.29578f - 90f);
	}

	private void Boss15_CacheSubHandPose()
	{
		if (!(SubHandTransform == null) && !(cachedSubHandTransform == SubHandTransform))
		{
			cachedSubHandTransform = SubHandTransform;
			subHandDefaultLocalPosition = SubHandTransform.localPosition;
			subHandDefaultLocalRotation = SubHandTransform.localRotation;
			subHandDefaultLocalScale = SubHandTransform.localScale;
			subHandLastBossPosition = base.transform.position;
		}
	}

	private void Boss15_RestoreSubHandPose()
	{
		Boss15_CacheSubHandPose();
		subHandPose = Boss15SubHandPose.Floating;
		subHandTransitionProgress = 1f;
		subHandMoveAmount = 0f;
		subHandLastBossPosition = base.transform.position;
		subHandHammerImpactTime = float.NegativeInfinity;
		subHandSwordReleaseTime = float.NegativeInfinity;
		laserHandGripBlend = 0f;
		if (!(SubHandTransform == null))
		{
			SubHandTransform.localPosition = subHandDefaultLocalPosition;
			SubHandTransform.localRotation = subHandDefaultLocalRotation;
			SubHandTransform.localScale = subHandDefaultLocalScale;
		}
	}

	private bool Boss15_IsUsingLaserHandGrip()
	{
		if (SubHandTransform != null && boss15Wand != null && currentSkill == Boss15Skills.LaserHitWallAndReboundBullet && currentSkillState == Boss15SkillState.CastingSkill)
		{
			return lhbStage != Boss15LHBStage.None;
		}
		return false;
	}

	private void Boss15_UpdateLaserHandGripBlend()
	{
		float target = (Boss15_IsUsingLaserHandGrip() ? 1f : 0f);
		laserHandGripBlend = Mathf.MoveTowards(laserHandGripBlend, target, Time.deltaTime / Mathf.Max(0.01f, SubHandPoseTransitionDuration));
	}

	private Boss15SubHandPose Boss15_GetSubHandPose()
	{
		if (boss15Wand == null || currentSkillState != Boss15SkillState.CastingSkill)
		{
			return Boss15SubHandPose.Floating;
		}
		if ((currentSkill == Boss15Skills.MeteorStrike && msStage != 0) || (currentSkill == Boss15Skills.ButterflyStorm && bfsControlsWand))
		{
			return Boss15SubHandPose.RaisedCasting;
		}
		if (currentSkill == Boss15Skills.SpellBreakerWithThrowBlade)
		{
			Boss15SBDStage boss15SBDStage = sbdStage;
			if (boss15SBDStage == Boss15SBDStage.Charge || boss15SBDStage == Boss15SBDStage.SlashStop || boss15SBDStage == Boss15SBDStage.SlashGap || boss15SBDStage == Boss15SBDStage.ThrowBladeHold || boss15SBDStage == Boss15SBDStage.ThrowBladeSpin || boss15SBDStage == Boss15SBDStage.ThrowBladeReleaseWait)
			{
				return Boss15SubHandPose.Sword;
			}
		}
		if (currentSkill == Boss15Skills.SpellBreakerWithThrowBlade && Time.time - subHandSwordReleaseTime < Mathf.Max(0.01f, SBD_SubHandThrowOutDuration) + Mathf.Max(0f, SBD_SubHandThrowHoldDuration) + Mathf.Max(0.01f, SBD_SubHandThrowReturnDuration))
		{
			return Boss15SubHandPose.SwordRelease;
		}
		if (currentSkill == Boss15Skills.ArrowShootWallAndTeleport && aswStage != 0 && aswStage != Boss15ASWStage.BowFadeOut)
		{
			return Boss15SubHandPose.Bow;
		}
		if (!Boss15_IsUsingLaserHandGrip())
		{
			return Boss15SubHandPose.Floating;
		}
		return Boss15SubHandPose.Laser;
	}

	private void Boss15_PlaySubHandHammerBounce()
	{
		subHandHammerImpactTime = Time.time;
	}

	private void Boss15_StartSubHandSwordRelease()
	{
		if (!(SubHandTransform == null))
		{
			subHandSwordReleaseTime = Time.time;
			subHandSwordReleaseStartOffset = SubHandTransform.position - base.transform.position;
			subHandSwordReleaseStartUp = Quaternion.Euler(0f, 0f, 0f - SubHandGripAngleOffset) * SubHandTransform.TransformVector(Vector3.up).normalized;
			float num = ((Mathf.Abs(subHandSwordReleaseStartOffset.x) > 0.05f) ? Mathf.Sign(subHandSwordReleaseStartOffset.x) : (isFaceRight ? (-1f) : 1f));
			subHandSwordReleaseEndOffset = subHandSwordReleaseStartOffset + new Vector3(num * Mathf.Max(0f, SBD_SubHandThrowOutDistance), Mathf.Max(0f, SBD_SubHandThrowRaiseHeight), 0f);
			subHandSwordReleaseEndUp = Quaternion.Euler(0f, 0f, (0f - num) * 15f) * Vector3.up;
		}
	}

	private void Boss15_ApplySubHandSwordRelease(ref Vector3 position, ref Vector3 up)
	{
		float num = Mathf.Max(0f, Time.time - subHandSwordReleaseTime);
		float num2 = Mathf.Max(0.01f, SBD_SubHandThrowOutDuration);
		float num3 = num2 + Mathf.Max(0f, SBD_SubHandThrowHoldDuration);
		if (num < num3)
		{
			float t = SBS_EaseOutCubic(Mathf.Clamp01(num / num2));
			position = base.transform.position + Vector3.Lerp(subHandSwordReleaseStartOffset, subHandSwordReleaseEndOffset, t);
			up = Vector3.Slerp(subHandSwordReleaseStartUp, subHandSwordReleaseEndUp, t);
		}
		else
		{
			float t2 = SBS_EaseInOut(Mathf.Clamp01((num - num3) / Mathf.Max(0.01f, SBD_SubHandThrowReturnDuration)));
			position = Vector3.Lerp(base.transform.position + subHandSwordReleaseEndOffset, position, t2);
			up = Vector3.Slerp(subHandSwordReleaseEndUp, up, t2);
		}
	}

	private void Boss15_BeginRaisedWandSway()
	{
		castingWandSwayStartTime = Time.time;
	}

	private void Boss15_ApplyRaisedWandSway(float strength)
	{
		if (!(boss15Wand == null))
		{
			strength = Mathf.Clamp01(strength);
			float num = (Time.time - castingWandSwayStartTime) * Mathf.Max(0f, CastingWandSwayFrequency) * MathF.PI * 2f;
			float num2 = (isFaceRight ? 1f : (-1f));
			float num3 = Mathf.Sin(num);
			Vector3 vector = new Vector3(num3 * num2, Mathf.Sin(num * 0.8f) * 0.6f, 0f) * (Mathf.Max(0f, CastingWandSwayDistance) * strength);
			Transform transform = boss15Wand.transform;
			Transform handTransformPos = boss15Wand.HandTransformPos;
			Quaternion quaternion = Quaternion.Euler(0f, 0f, num3 * num2 * Mathf.Max(0f, CastingWandSwayAngle) * strength) * transform.rotation;
			Vector3 position = transform.position;
			if (handTransformPos != null)
			{
				Vector3 handGripPosition = boss15Wand.GetHandGripPosition(handTransformPos);
				Vector3 visualAnchorPositionForRootPose = boss15Wand.GetVisualAnchorPositionForRootPose(handTransformPos, position, quaternion);
				position += Tool2D.IgnoreZPoint(handGripPosition - visualAnchorPositionForRootPose);
			}
			transform.SetPositionAndRotation(position + vector, quaternion);
		}
	}

	private static float Boss15_GetHandSideOffset(float offset, float side, float minDistance)
	{
		return side * Mathf.Max(Mathf.Abs(offset), Mathf.Max(0.1f, minDistance));
	}

	private Vector3 Boss15_GetRaisedWandPositionOnFacingSide(Vector3 position)
	{
		position.x = base.transform.position.x + Boss15_GetHandSideOffset(position.x - base.transform.position.x, isFaceRight ? 1f : (-1f), CastingHandMinSideDistance);
		return position;
	}

	private void Boss15_KeepRaisedWandGripOnFacingSide()
	{
		if (!(boss15Wand == null) && !(boss15Wand.HandTransformPos == null))
		{
			Vector3 handGripPosition = boss15Wand.GetHandGripPosition(boss15Wand.HandTransformPos);
			float num = base.transform.position.x + Boss15_GetHandSideOffset(handGripPosition.x - base.transform.position.x, isFaceRight ? 1f : (-1f), CastingHandMinSideDistance);
			boss15Wand.transform.position += Vector3.right * (num - handGripPosition.x);
		}
	}

	private float Boss15_GetCastingSubHandRaiseProgress()
	{
		if (currentSkill == Boss15Skills.MeteorStrike)
		{
			if (msStage == Boss15MSStage.RaisingWand)
			{
				return SBS_EaseInOut((MS_WandRaiseDuration <= 0f) ? 1f : Mathf.Clamp01(msWandStageTimer / MS_WandRaiseDuration));
			}
			if (msStage == Boss15MSStage.ReturningWand)
			{
				return 1f - SBS_EaseInOut((MS_WandReturnDuration <= 0f) ? 1f : Mathf.Clamp01(msWandStageTimer / MS_WandReturnDuration));
			}
			if (msStage != Boss15MSStage.Casting)
			{
				return 0f;
			}
			return 1f;
		}
		if (!bfsAttackStarted && !(BFS_WandRaiseDuration <= 0f))
		{
			return SBS_EaseInOut(Mathf.Clamp01(bfsChargeTimer / BFS_WandRaiseDuration));
		}
		return 1f;
	}

	private void Boss15_UpdateSubHandVisual()
	{
		Boss15_CacheSubHandPose();
		if (SubHandTransform == null || P1End_UpdateSubHandVisual())
		{
			return;
		}
		float num = Mathf.Max(0.0001f, Time.deltaTime);
		float num2 = Tool2D.IgnoreZPoint(base.transform.position - subHandLastBossPosition).magnitude / num;
		subHandLastBossPosition = base.transform.position;
		float b = ((myPpt != null) ? GetCurrentMoveSpeed() : 0f);
		subHandMoveAmount = Mathf.MoveTowards(subHandMoveAmount, Mathf.Clamp01(num2 / Mathf.Max(0.01f, b)), Time.deltaTime * 6f);
		float num3 = Time.time * Mathf.Max(0f, SubHandSwayFrequency) * MathF.PI * 2f;
		int num4;
		float num5;
		if (currentSkill == Boss15Skills.GroundWaveHammer && currentSkillState == Boss15SkillState.CastingSkill)
		{
			num4 = ((gwhStage != Boss15GWHStage.None) ? 1 : 0);
			if (num4 != 0)
			{
				num5 = Mathf.Max(subHandMoveAmount, Mathf.Clamp01(GWH_SubHandMinSwayRatio));
				goto IL_0112;
			}
		}
		else
		{
			num4 = 0;
		}
		num5 = subHandMoveAmount;
		goto IL_0112;
		IL_0112:
		float num6 = num5;
		float num7 = Mathf.Max(0f, SubHandMoveSwayAmplitude) * num6;
		Vector3 vector = subHandDefaultLocalPosition + new Vector3(Mathf.Sin(num3) * num7, Mathf.Sin(num3 * 0.7f) * Mathf.Max(0f, SubHandIdleFloatAmplitude) + Mathf.Cos(num3) * num7 * 0.5f, 0f);
		Transform parent = SubHandTransform.parent;
		Vector3 position = ((parent != null) ? parent.TransformPoint(vector) : vector);
		Vector3 vector2 = subHandDefaultLocalRotation * Vector3.up;
		vector2 = ((parent != null) ? parent.TransformVector(vector2).normalized : vector2);
		vector2 = Quaternion.Euler(0f, 0f, Mathf.Sin(num3) * Mathf.Max(0f, SubHandMoveSwingAngle) * num6 * (isFaceRight ? 1f : (-1f))) * vector2;
		if (num4 != 0)
		{
			float num8 = Mathf.Clamp01((Time.time - subHandHammerImpactTime) / Mathf.Max(0.01f, GWH_SubHandBounceDuration));
			float num9 = ((num8 < 0.22f) ? SBS_EaseOutCubic(num8 / 0.22f) : (1f - SBS_EaseInOut((num8 - 0.22f) / 0.78f)));
			position += Vector3.up * (num9 * Mathf.Max(0f, GWH_SubHandBounceHeight));
			vector2 = Quaternion.Euler(0f, 0f, (isFaceRight ? 1f : (-1f)) * 12f * num9) * vector2;
		}
		Boss15SubHandPose boss15SubHandPose = Boss15_GetSubHandPose();
		if (boss15SubHandPose != subHandPose)
		{
			bool flag = boss15SubHandPose == Boss15SubHandPose.SwordRelease || (subHandPose == Boss15SubHandPose.SwordRelease && boss15SubHandPose == Boss15SubHandPose.Floating);
			subHandPose = boss15SubHandPose;
			subHandTransitionProgress = (flag ? 1f : 0f);
			subHandTransitionStartOffset = SubHandTransform.position - base.transform.position;
			subHandTransitionStartUp = Quaternion.Euler(0f, 0f, 0f - SubHandGripAngleOffset) * SubHandTransform.TransformVector(Vector3.up).normalized;
		}
		if (subHandPose == Boss15SubHandPose.Sword)
		{
			Transform transform = ((boss15Wand.SwordHandTransformPos != null) ? boss15Wand.SwordHandTransformPos : boss15Wand.HandTransformPos);
			if (transform != null)
			{
				vector2 = transform.TransformVector(Vector3.up).normalized;
				position = boss15Wand.GetHandGripPosition(transform) - vector2 * Mathf.Max(0f, SBD_SubHandGripDownOffset);
			}
		}
		else if (subHandPose == Boss15SubHandPose.Bow)
		{
			boss15Wand.GetMagicBowCenterPosition();
			position = boss15Wand.GetMagicBowStringCenterPosition();
			vector2 = ((boss15Wand.BowString != null) ? boss15Wand.BowString.transform.TransformVector(Vector3.up).normalized : boss15Wand.transform.up);
		}
		else if (subHandPose == Boss15SubHandPose.Laser && boss15Wand.HandTransformPos != null)
		{
			vector2 = boss15Wand.HandTransformPos.TransformVector(Vector3.up).normalized;
			position = boss15Wand.GetHandGripPosition(boss15Wand.HandTransformPos) - boss15Wand.transform.up * Mathf.Max(0f, LHB_SubHandBackwardOffset);
		}
		else if (subHandPose == Boss15SubHandPose.RaisedCasting)
		{
			float num10 = Boss15_GetCastingSubHandRaiseProgress();
			position += Vector3.up * (Mathf.Max(0f, CastingSubHandRaiseHeight) * num10);
			vector2 = Quaternion.Euler(0f, 0f, (isFaceRight ? 1f : (-1f)) * 20f * num10) * vector2;
		}
		else if (subHandPose == Boss15SubHandPose.SwordRelease)
		{
			Boss15_ApplySubHandSwordRelease(ref position, ref vector2);
		}
		float num11 = (SBD_IsP1EndTransition() ? SBD_GetWandReturnToHandDuration() : SubHandPoseTransitionDuration);
		subHandTransitionProgress = ((num11 <= 0f) ? 1f : Mathf.Clamp01(subHandTransitionProgress + Time.deltaTime / num11));
		if (subHandTransitionProgress < 1f)
		{
			float t = SBS_EaseInOut(subHandTransitionProgress);
			position = Vector3.Lerp(base.transform.position + subHandTransitionStartOffset, position, t);
			vector2 = Vector3.Slerp(subHandTransitionStartUp, vector2, t);
		}
		if (subHandPose == Boss15SubHandPose.RaisedCasting)
		{
			position.x = base.transform.position.x + Boss15_GetHandSideOffset(position.x - base.transform.position.x, isFaceRight ? (-1f) : 1f, CastingHandMinSideDistance);
		}
		SubHandTransform.position = position;
		Boss15_ApplyHandOrientation(SubHandTransform, subHandDefaultLocalScale, Quaternion.Euler(0f, 0f, SubHandGripAngleOffset) * vector2);
	}

	private void Boss15_ApplyHandOrientation(Transform hand, Vector3 defaultScale, Vector3 up, float scaleRatio = 1f)
	{
		Transform parent = hand.parent;
		Vector3 vector = ((parent != null) ? parent.TransformVector(Vector3.right) : Vector3.right);
		Vector3 vector2 = ((parent != null) ? parent.TransformVector(Vector3.up) : Vector3.up);
		float f = vector.x * vector2.y - vector.y * vector2.x;
		if (!(Mathf.Abs(f) <= 0.0001f))
		{
			float num = ((defaultScale.y < 0f) ? (-1f) : 1f);
			hand.localScale = new Vector3(Mathf.Abs(defaultScale.x) * (isFaceRight ? 1f : (-1f)) * Mathf.Sign(f) * num, defaultScale.y, defaultScale.z) * scaleRatio;
			Vector3 vector3 = ((parent != null) ? parent.InverseTransformVector(up) : up) * num;
			if (vector3.sqrMagnitude > 0.0001f)
			{
				hand.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(vector3.y, vector3.x) * 57.29578f - 90f);
			}
		}
	}

	private void OnValidate()
	{
		LHB_MigrateLegacyAttackModeSettings();
	}

	private void LHB_StartLaserHitWallAndReboundBullet()
	{
		LHB_ResetRuntimeState();
		lhbWandEntryTimer = 0f;
		lhbWandEntryRotation = ((boss15Wand != null) ? boss15Wand.transform.rotation : Quaternion.identity);
		MoveEnterPhase(Boss15MoveState.CustomMotion, keepCurrentMotion: true);
		SetBossMove(Vector3.zero, instantMove: true);
		Boss15_EnterWandSkillControlledState(resetBladeVisual: true);
		boss15Wand?.PlayOffhandMoveFadeParticle();
		lhbTotalWaveCount = LHB_GetConfiguredWaveCount(GetCurrentBossState());
		lhbFirstWaveSideSign = ((UnityEngine.Random.value < 0.5f) ? 1f : (-1f));
		LHB_StartWave(LHB_GetInitialAttackSegmentIndex(), instantFlip: true);
		LHB_UpdateWandLaserMotion();
	}

	private void LHB_EnsureAttackPatternPoolDefaults()
	{
		if (LHB_P1AttackPatternPool == null)
		{
			LHB_P1AttackPatternPool = new List<Boss15LHBAttackPattern>();
		}
		LHB_EnsureP1AttackPatternPoolHasDefault(Boss15LHBAttackMode.DoubleLaserCenterMove);
		LHB_EnsureP1AttackPatternPoolHasDefault(Boss15LHBAttackMode.DoubleLaserLineCenterMove);
		LHB_EnsureP1AttackPatternPoolHasDefault(Boss15LHBAttackMode.DoubleLaserSplitFromPlayer);
		if (LHB_P2AttackPatternPool == null)
		{
			LHB_P2AttackPatternPool = new List<Boss15LHBAttackPattern>();
		}
		LHB_EnsureP2AttackPatternPoolHasDefault(Boss15LHBAttackMode.QuadLaserBackSweepToPlayer);
		LHB_EnsureP2AttackPatternPoolHasDefault(Boss15LHBAttackMode.RadialLaserCenterMove);
		LHB_EnsureP2AttackPatternPoolHasDefault(Boss15LHBAttackMode.QuadLaserSplitFromPlayer);
	}

	private void LHB_EnsureP1AttackPatternPoolHasDefault(Boss15LHBAttackMode attackMode)
	{
		for (int i = 0; i < LHB_P1AttackPatternPool.Count; i++)
		{
			Boss15LHBAttackPattern boss15LHBAttackPattern = LHB_P1AttackPatternPool[i];
			if (boss15LHBAttackPattern != null && boss15LHBAttackPattern.AttackMode == attackMode)
			{
				return;
			}
		}
		LHB_P1AttackPatternPool.Add(new Boss15LHBAttackPattern
		{
			AttackMode = attackMode,
			LaserDuration = 2f
		});
	}

	private void LHB_EnsureP2AttackPatternPoolHasDefault(Boss15LHBAttackMode attackMode)
	{
		for (int i = 0; i < LHB_P2AttackPatternPool.Count; i++)
		{
			Boss15LHBAttackPattern boss15LHBAttackPattern = LHB_P2AttackPatternPool[i];
			if (boss15LHBAttackPattern != null && boss15LHBAttackPattern.AttackMode == attackMode)
			{
				return;
			}
		}
		LHB_P2AttackPatternPool.Add(new Boss15LHBAttackPattern
		{
			AttackMode = attackMode,
			LaserDuration = 2f
		});
	}

	private bool LHB_IsCenterMoveActiveDuringWarningAndLaser()
	{
		if (lhbStage != Boss15LHBStage.Warning && lhbStage != Boss15LHBStage.Laser)
		{
			return false;
		}
		Boss15LHBAttackMode boss15LHBAttackMode = LHB_GetCurrentAttackMode();
		if ((uint)(boss15LHBAttackMode - 1) <= 3u || boss15LHBAttackMode == Boss15LHBAttackMode.QuadLaserSplitFromPlayer)
		{
			return true;
		}
		return false;
	}

	private bool LHB_IsCenterMoveActiveDuringLaserOnly()
	{
		if (LHB_GetCurrentAttackMode() == Boss15LHBAttackMode.RadialLaserCenterMove)
		{
			return lhbStage == Boss15LHBStage.Laser;
		}
		return false;
	}

	private bool LHB_IsUsingCustomLaserRotation()
	{
		if (LHB_GetCurrentAttackMode() == Boss15LHBAttackMode.QuadLaserBackSweepToPlayer)
		{
			return true;
		}
		return false;
	}

	private void LHB_StartWave(int waveIndex, bool instantFlip = false)
	{
		LHB_RecycleLaserWarnings();
		LHB_RecycleLaserEffects();
		lhbLasers.Clear();
		lhbDamageHits.Clear();
		lhbDamagedEntitiesThisTick.Clear();
		lhbCurrentWaveIndex = Mathf.Clamp(waveIndex, 1, LHB_GetCurrentCastWaveCount());
		lhbCurrentAttackPattern = null;
		lhbLaserOrigin = Tool2D.IgnoreZPoint(base.transform.position);
		lhbStage = Boss15LHBStage.None;
		lhbStageTimer = 0f;
		lhbWaveTimer = 0f;
		lhbDamageTimer = LHB_GetLaserDamageInterval();
		lhbCurrentLaserRotateSpeed = 0f;
		if (!LHB_TryStartCurrentAttackMode(instantFlip))
		{
			LHB_CompleteCurrentWave();
		}
	}

	private void LHB_BuildAttackPatternPlan(Boss15State bossState)
	{
		lhbAttackPatternPlan.Clear();
		Boss15LHBAttackMode boss15LHBAttackMode = LHB_GetTestOnlyAttackMode();
		if (boss15LHBAttackMode != 0)
		{
			lhbAttackPatternPlan.Add(LHB_CreateAttackPatternForMode(boss15LHBAttackMode));
			return;
		}
		if (bossState == Boss15State.Phase2)
		{
			LHB_AddRandomAttackPatternSlotsFromPool(LHB_P1AttackPatternPool, 1);
			LHB_AddRandomAttackPatternSlotsFromPool(LHB_P2AttackPatternPool, 2);
		}
		else
		{
			LHB_AddRandomAttackPatternSlotsFromPool(LHB_P1AttackPatternPool, 3);
		}
		while (lhbAttackPatternPlan.Count < 3)
		{
			lhbAttackPatternPlan.Add(null);
		}
	}

	private int LHB_GetInitialAttackSegmentIndex()
	{
		int num = LHB_GetTestOnlyAttackSegmentNumber();
		if (num <= 0)
		{
			return 1;
		}
		return num;
	}

	private Boss15LHBAttackPattern LHB_CreateAttackPatternForMode(Boss15LHBAttackMode attackMode)
	{
		Boss15LHBAttackPattern boss15LHBAttackPattern = LHB_FindAttackPatternInPools(attackMode);
		if (boss15LHBAttackPattern != null)
		{
			return boss15LHBAttackPattern;
		}
		return new Boss15LHBAttackPattern
		{
			AttackMode = attackMode,
			LaserDuration = 2f
		};
	}

	private Boss15LHBAttackPattern LHB_FindAttackPatternInPools(Boss15LHBAttackMode attackMode)
	{
		return LHB_FindAttackPatternInPool(LHB_P1AttackPatternPool, attackMode) ?? LHB_FindAttackPatternInPool(LHB_P2AttackPatternPool, attackMode);
	}

	private Boss15LHBAttackPattern LHB_FindAttackPatternInPool(List<Boss15LHBAttackPattern> patternPool, Boss15LHBAttackMode attackMode)
	{
		if (patternPool == null)
		{
			return null;
		}
		for (int i = 0; i < patternPool.Count; i++)
		{
			Boss15LHBAttackPattern boss15LHBAttackPattern = patternPool[i];
			if (boss15LHBAttackPattern != null && boss15LHBAttackPattern.AttackMode == attackMode)
			{
				return boss15LHBAttackPattern;
			}
		}
		return null;
	}

	private void LHB_AddRandomAttackPatternSlotsFromPool(List<Boss15LHBAttackPattern> patternPool, int slotCount)
	{
		if (slotCount > 0)
		{
			List<Boss15LHBAttackPattern> list = LHB_GetRandomAttackPatternsFromPool(patternPool, slotCount);
			for (int i = 0; i < slotCount; i++)
			{
				lhbAttackPatternPlan.Add((i < list.Count) ? list[i] : null);
			}
		}
	}

	private List<Boss15LHBAttackPattern> LHB_GetRandomAttackPatternsFromPool(List<Boss15LHBAttackPattern> patternPool, int patternCount)
	{
		List<Boss15LHBAttackPattern> list = new List<Boss15LHBAttackPattern>();
		if (patternCount <= 0 || patternPool == null || patternPool.Count <= 0)
		{
			return list;
		}
		List<Boss15LHBAttackPattern> list2 = new List<Boss15LHBAttackPattern>();
		for (int i = 0; i < patternPool.Count; i++)
		{
			if (patternPool[i] != null)
			{
				list2.Add(patternPool[i]);
			}
		}
		if (list2.Count <= 0)
		{
			return list;
		}
		while (list.Count < patternCount)
		{
			List<Boss15LHBAttackPattern> list3 = GeneralTool.ListShuffle(new List<Boss15LHBAttackPattern>(list2));
			for (int j = 0; j < list3.Count; j++)
			{
				if (list.Count >= patternCount)
				{
					break;
				}
				list.Add(list3[j]);
			}
		}
		return list;
	}

	private Boss15LHBAttackPattern LHB_GetAttackPatternForWave(int waveIndex)
	{
		int num = waveIndex - 1;
		if (num < 0 || num >= lhbAttackPatternPlan.Count)
		{
			return null;
		}
		return lhbAttackPatternPlan[num];
	}

	private Boss15LHBAttackMode LHB_GetCurrentAttackMode()
	{
		if (lhbCurrentAttackPattern == null)
		{
			return Boss15LHBAttackMode.None;
		}
		return lhbCurrentAttackPattern.AttackMode;
	}

	private bool LHB_TryStartCurrentAttackMode(bool instantFlip)
	{
		lhbCurrentLaserRotateSpeed = LHB_GetCurrentWaveBaseLaserRotateSpeed();
		lhbStage = Boss15LHBStage.Warning;
		lhbStageTimer = 0f;
		lhbWaveTimer = 0f;
		lhbDamageTimer = LHB_GetLaserDamageInterval();
		if (!LHB_TryInitializeCurrentAttackModeLaserRuntimes())
		{
			lhbStage = Boss15LHBStage.None;
			return false;
		}
		LHB_InitializeLaserSignedRotateSpeeds();
		LHB_StartWandWaveTransition(LHB_GetWandTargetDirection());
		LHB_UpdateCastingPose(instantFlip);
		LHB_UpdateLaserRuntimes();
		LHB_CreateLaserWarnings();
		return true;
	}

	private bool LHB_TryInitializeCurrentAttackModeLaserRuntimes()
	{
		lhbLasers.Clear();
		LHB_InitializeSingleSweepLaserRuntime();
		return lhbLasers.Count > 0;
	}

	private void LHB_InitializeLaserSignedRotateSpeeds()
	{
		for (int i = 0; i < lhbLasers.Count; i++)
		{
			LHBLaserRuntime lHBLaserRuntime = lhbLasers[i];
			if (lHBLaserRuntime != null)
			{
				float num = (lHBLaserRuntime.UseIndividualRotationSpeed ? Mathf.Clamp(lHBLaserRuntime.CurrentRotateSpeed, 0f, Mathf.Max(0f, lHBLaserRuntime.MaxRotateSpeed)) : Mathf.Max(0f, lhbCurrentLaserRotateSpeed));
				lHBLaserRuntime.CurrentSignedRotateSpeed = num * LHB_GetInitialLaserRotateDirection(lHBLaserRuntime);
			}
		}
	}

	private void LHB_UpdateLaserHitWallAndReboundBullet()
	{
		lhbWaveTimer += Time.deltaTime;
		LHB_UpdateCastingPose();
		switch (lhbStage)
		{
		case Boss15LHBStage.None:
			LHB_StartLaserHitWallAndReboundBullet();
			break;
		case Boss15LHBStage.Warning:
			LHB_UpdateLaserRuntimes();
			LHB_UpdateWarningStage();
			break;
		case Boss15LHBStage.Laser:
			LHB_UpdateLaserStage();
			break;
		case Boss15LHBStage.WaveEndDelay:
			LHB_UpdateWaveEndDelayStage();
			break;
		default:
			throw new ArgumentOutOfRangeException();
		}
		LHB_UpdateWandLaserMotion();
	}

	private void LHB_UpdateWarningStage()
	{
		lhbStageTimer += Time.deltaTime;
		LHB_UpdateLaserWarningShapes();
		LHB_UpdateLaserChargeEffectShapes();
		if (!(lhbStageTimer < LHB_GetWarningDuration()))
		{
			LHB_RecycleLaserWarnings();
			LHB_EnterLaserStage();
		}
	}

	private void LHB_EnterLaserStage()
	{
		lhbStage = Boss15LHBStage.Laser;
		lhbStageTimer = 0f;
		lhbDamageTimer = LHB_GetLaserDamageInterval();
		LHB_UpdateLaserRuntimes();
		LHB_SnapLaserRotateDirectionsTowardPlayer();
		LHB_CreateLaserEffects();
		boss15Wand?.PlayWandChargeParticle();
		lhbWandChargePlaying = true;
		boss15Wand?.PlayLaserLoopAudio();
		LHB_ApplyLaserDamage();
		LHB_ResetExtraWallBulletTimers();
		LHB_ShootExtraWallBullets();
	}

	private void LHB_UpdateLaserStage()
	{
		lhbStageTimer += Time.deltaTime;
		LHB_UpdateLaserRuntimes();
		LHB_UpdateCurrentWaveLaserRotation();
		LHB_UpdateLaserRuntimes();
		LHB_UpdateLaserEffectShapes();
		LHB_UpdateLaserDamage();
		LHB_UpdateExtraWallBullets();
		if (!(lhbStageTimer < LHB_GetCurrentLaserStageDuration()))
		{
			LHB_RecycleLaserEffects();
			boss15Wand?.StopLaserLoopAudio();
			if (!LHB_IsCurrentWaveFinished())
			{
				LHB_EnterWaveEndDelayStage();
			}
			else
			{
				LHB_CompleteCurrentWave();
			}
		}
	}

	private void LHB_EnterWaveEndDelayStage()
	{
		lhbStage = Boss15LHBStage.WaveEndDelay;
		lhbStageTimer = 0f;
		lhbDamageTimer = 0f;
		SetBossMove(Vector3.zero, instantMove: true);
		LHB_StartWandWaveTransition(LHB_GetPreviewWandTargetDirectionForWave(lhbCurrentWaveIndex + 1));
	}

	private void LHB_UpdateWaveEndDelayStage()
	{
		lhbStageTimer += Time.deltaTime;
		if (LHB_IsCurrentWaveFinished())
		{
			LHB_CompleteCurrentWave();
		}
	}

	private void LHB_CompleteCurrentWave()
	{
		if (LHB_HasNextWave())
		{
			LHB_StartWave(lhbCurrentWaveIndex + 1, instantFlip: true);
		}
		else
		{
			EndCurrentCastingSkill(0f - Mathf.Max(0f, LHB_SkillEndBonusWaitTime));
		}
	}

	private bool LHB_HasNextWave()
	{
		if (LHB_IsTestOnlyAttackSegmentEnabled())
		{
			return false;
		}
		return lhbCurrentWaveIndex < LHB_GetCurrentCastWaveCount();
	}

	private void LHB_UpdateLaserDamage()
	{
		float num = LHB_GetLaserDamageInterval();
		lhbDamageTimer += Time.deltaTime;
		while (lhbDamageTimer >= num)
		{
			lhbDamageTimer -= num;
			LHB_ApplyLaserDamage();
		}
	}

	private void LHB_ResetWallBulletTimers()
	{
		for (int i = 0; i < lhbLasers.Count; i++)
		{
			lhbLasers[i].WallBulletTimer = 0f;
		}
	}

	private void LHB_ResetExtraWallBulletTimers()
	{
		for (int i = 0; i < lhbLasers.Count; i++)
		{
			lhbLasers[i].ExtraWallBulletTimer = 0f;
		}
	}

	private void LHB_UpdateWallBullets()
	{
		float num = LHB_GetCurrentAttackPatternWallBulletFireRate();
		if (num <= 0f)
		{
			LHB_ResetWallBulletTimers();
			return;
		}
		float num2 = 1f / num;
		for (int i = 0; i < lhbLasers.Count; i++)
		{
			LHBLaserRuntime lHBLaserRuntime = lhbLasers[i];
			if (lHBLaserRuntime == null || !LHB_IsLaserBeamActive(lHBLaserRuntime) || !lHBLaserRuntime.HasWallHit || lHBLaserRuntime.Length <= 0f)
			{
				if (lHBLaserRuntime != null)
				{
					lHBLaserRuntime.WallBulletTimer = 0f;
				}
				continue;
			}
			lHBLaserRuntime.WallBulletTimer += Time.deltaTime;
			while (lHBLaserRuntime.WallBulletTimer >= num2)
			{
				lHBLaserRuntime.WallBulletTimer -= num2;
				LHB_ShootWallBulletBurst(lHBLaserRuntime);
			}
		}
	}

	private void LHB_ShootWallBullets()
	{
		if (!(LHB_GetCurrentAttackPatternWallBulletFireRate() <= 0f))
		{
			for (int i = 0; i < lhbLasers.Count; i++)
			{
				LHB_ShootWallBulletBurst(lhbLasers[i]);
			}
		}
	}

	private void LHB_ShootWallBulletBurst(LHBLaserRuntime laser)
	{
		int num = LHB_RollWallBulletCountPerFire(1);
		for (int i = 0; i < num; i++)
		{
			LHB_ShootWallBullet(laser);
		}
	}

	private void LHB_UpdateExtraWallBullets()
	{
		float num = LHB_GetExtraWallBulletFireRate();
		if (!LHB_ExtraWallBulletEnabled || num <= 0f || !LHB_HasExtraWallBulletCountPerFire())
		{
			LHB_ResetExtraWallBulletTimers();
			return;
		}
		float num2 = 1f / num;
		for (int i = 0; i < lhbLasers.Count; i++)
		{
			LHBLaserRuntime lHBLaserRuntime = lhbLasers[i];
			if (lHBLaserRuntime == null || !LHB_IsLaserBeamActive(lHBLaserRuntime) || !lHBLaserRuntime.HasWallHit || lHBLaserRuntime.Length <= 0f)
			{
				if (lHBLaserRuntime != null)
				{
					lHBLaserRuntime.ExtraWallBulletTimer = 0f;
				}
				continue;
			}
			lHBLaserRuntime.ExtraWallBulletTimer += Time.deltaTime;
			while (lHBLaserRuntime.ExtraWallBulletTimer >= num2)
			{
				lHBLaserRuntime.ExtraWallBulletTimer -= num2;
				LHB_ShootExtraWallBulletBurst(lHBLaserRuntime);
			}
		}
	}

	private void LHB_ShootExtraWallBullets()
	{
		if (LHB_ExtraWallBulletEnabled && !(LHB_GetExtraWallBulletFireRate() <= 0f) && LHB_HasExtraWallBulletCountPerFire())
		{
			for (int i = 0; i < lhbLasers.Count; i++)
			{
				LHB_ShootExtraWallBulletBurst(lhbLasers[i]);
			}
		}
	}

	private void LHB_ShootExtraWallBulletBurst(LHBLaserRuntime laser)
	{
		int num = LHB_RollWallBulletCountPerFire(LHB_ExtraWallBulletCountPerFire);
		for (int i = 0; i < num; i++)
		{
			LHB_ShootExtraWallBullet(laser);
		}
	}

	private void LHB_ShootWallBullet(LHBLaserRuntime laser)
	{
		if (laser != null && LHB_IsLaserBeamActive(laser) && laser.HasWallHit && !(laser.Length <= 0f))
		{
			SpellSpawnParams ssp = UnitDotsSyncSystem.GetSpellPrototype(90511);
			ssp.DisableResize = true;
			ssp.MovementComponentData.IsIgnoreWall = false;
			UnitSpellModifier sSPModifier = UnitBase.GetSSPModifier(in ssp);
			sSPModifier.Duration = Mathf.Max(0.0001f, LHB_WallBulletLifeTime);
			sSPModifier.Speed = LHB_GetWallBulletSpeed();
			sSPModifier.Damage = Math.Max(0f, LHB_WallBulletDamage);
			sSPModifier.Shooter = myPpt.myEntity;
			sSPModifier.SpawnPosition = LHB_GetWallBulletSpawnPosition(laser);
			sSPModifier.Direction = LHB_GetWallBulletDirection(laser);
			sSPModifier.ApplyToSSP(ref ssp);
			UnitDotsSyncSystem.ShootSpell(ssp);
		}
	}

	private void LHB_ShootExtraWallBullet(LHBLaserRuntime laser)
	{
		if (laser != null && LHB_IsLaserBeamActive(laser) && laser.HasWallHit && !(laser.Length <= 0f))
		{
			SpellSpawnParams ssp = UnitDotsSyncSystem.GetSpellPrototype(90511);
			ssp.DisableResize = true;
			ssp.MovementComponentData.IsIgnoreWall = false;
			UnitSpellModifier sSPModifier = UnitBase.GetSSPModifier(in ssp);
			sSPModifier.Duration = Mathf.Max(0.0001f, LHB_ExtraWallBulletLifeTime);
			sSPModifier.Speed = LHB_GetExtraWallBulletSpeed();
			sSPModifier.Damage = Math.Max(0f, LHB_ExtraWallBulletDamage);
			sSPModifier.Shooter = myPpt.myEntity;
			sSPModifier.SpawnPosition = LHB_GetExtraWallBulletSpawnPosition(laser);
			sSPModifier.Direction = LHB_GetExtraWallBulletDirection(laser);
			sSPModifier.ApplyToSSP(ref ssp);
			UnitDotsSyncSystem.ShootSpell(ssp);
		}
	}

	private Vector3 LHB_GetWallBulletSpawnPosition(LHBLaserRuntime laser)
	{
		Vector3 safeDirection = GetSafeDirection(laser.Direction);
		Vector3 normalized = new Vector3(0f - safeDirection.y, safeDirection.x, 0f).normalized;
		float num = LHB_GetLaserWidth() * 0.5f;
		float num2 = UnityEngine.Random.Range(0f - num, num);
		Vector3 result = Tool2D.IgnoreZPoint(laser.WallHitPoint) - safeDirection * Mathf.Max(0f, LHB_WallBulletSpawnBackDistance) + normalized * num2;
		result.z = LHB_WallBulletHeight;
		return result;
	}

	private Vector3 LHB_GetWallBulletDirection(LHBLaserRuntime laser)
	{
		Vector3 direction = -GetSafeDirection(laser.Direction);
		float num = ((LHB_GetLaserCurrentRotateDirection(laser) >= 0f) ? (-1f) : 1f);
		float num2 = UnityEngine.Random.Range(0f, Mathf.Max(0f, LHB_WallBulletRandomAngle)) * num;
		return GetDirectionByAngle(GetDirectionAngle(direction) + num2);
	}

	private Vector3 LHB_GetExtraWallBulletSpawnPosition(LHBLaserRuntime laser)
	{
		Vector3 safeDirection = GetSafeDirection(laser.Direction);
		Vector3 normalized = new Vector3(0f - safeDirection.y, safeDirection.x, 0f).normalized;
		float num = LHB_GetLaserWidth() * 0.5f;
		float num2 = UnityEngine.Random.Range(0f - num, num);
		Vector3 result = Tool2D.IgnoreZPoint(laser.WallHitPoint) - safeDirection * Mathf.Max(0f, LHB_ExtraWallBulletSpawnBackDistance) + normalized * num2;
		result.z = LHB_ExtraWallBulletHeight;
		return result;
	}

	private Vector3 LHB_GetExtraWallBulletDirection(LHBLaserRuntime laser)
	{
		Vector3 direction = -GetSafeDirection(laser.Direction);
		float num = Mathf.Max(0f, LHB_ExtraWallBulletRandomAngle);
		return GetDirectionByAngle(GetDirectionAngle(direction) + UnityEngine.Random.Range(0f - num, num));
	}

	private void LHB_CreateLaserWarnings()
	{
		LHB_RecycleLaserWarnings();
		LHB_RecycleLaserEffects();
		if (ObjPoolMgr.Inst == null)
		{
			return;
		}
		float num = LHB_GetLaserWidth();
		float progressDuration = LHB_GetWarningDuration();
		if (num <= 0f || (lhbLasers.Count <= 0 && !LHB_TryInitializeCurrentAttackModeLaserRuntimes()))
		{
			return;
		}
		LHB_UpdateLaserRuntimes();
		for (int i = 0; i < lhbLasers.Count; i++)
		{
			LHBLaserRuntime lHBLaserRuntime = lhbLasers[i];
			if (lHBLaserRuntime.Length <= 0f)
			{
				continue;
			}
			GameObject gO = ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss56_SlashBoxWarningArea", LHB_GetLaserBoxCenter(lHBLaserRuntime));
			if (!(gO == null))
			{
				BoxWarningArea component = gO.GetComponent<BoxWarningArea>();
				if (component == null)
				{
					ObjPoolMgr.Inst.RecycleGO(gO);
					continue;
				}
				component.Register(lHBLaserRuntime.Direction, lHBLaserRuntime.Length, num, progressDuration, expandFromCenter: true);
				lHBLaserRuntime.Warning = component;
				lhbWarnings.Add(component);
			}
		}
		LHB_CreateLaserChargeEffects();
	}

	private void LHB_CreateLaserChargeEffects()
	{
		if (ObjPoolMgr.Inst == null || (lhbLasers.Count <= 0 && !LHB_TryInitializeCurrentAttackModeLaserRuntimes()))
		{
			return;
		}
		LHB_UpdateLaserRuntimes();
		for (int i = 0; i < lhbLasers.Count; i++)
		{
			LHBLaserRuntime lHBLaserRuntime = lhbLasers[i];
			if (!(lHBLaserRuntime.Length <= 0f))
			{
				Boss15Laser boss15Laser = LHB_GetOrCreateLaserEffect(lHBLaserRuntime);
				if (!(boss15Laser == null))
				{
					LHB_ConfigureLaserEffect(boss15Laser);
					boss15Laser.BeginCharge(LHB_GetLaserEffectStartPoint(lHBLaserRuntime), lHBLaserRuntime.Direction);
				}
			}
		}
	}

	private void LHB_CreateLaserEffects()
	{
		if (ObjPoolMgr.Inst == null)
		{
			return;
		}
		float num = LHB_GetLaserVisualWidth();
		float num2 = LHB_GetCurrentLaserStageDuration();
		if (num <= 0f || num2 <= 0f)
		{
			LHB_RecycleLaserEffects();
		}
		else
		{
			if (lhbLasers.Count <= 0 && !LHB_TryInitializeCurrentAttackModeLaserRuntimes())
			{
				return;
			}
			LHB_UpdateLaserRuntimes();
			for (int i = 0; i < lhbLasers.Count; i++)
			{
				LHBLaserRuntime lHBLaserRuntime = lhbLasers[i];
				if (!(lHBLaserRuntime.Length <= 0f) && LHB_IsLaserBeamActive(lHBLaserRuntime))
				{
					LHB_StartLaserEffect(lHBLaserRuntime, num, LHB_GetLaserDurationForLaser(lHBLaserRuntime));
				}
			}
		}
	}

	private void LHB_StartLaserEffect(LHBLaserRuntime laser)
	{
		LHB_StartLaserEffect(laser, LHB_GetLaserVisualWidth(), LHB_GetLaserDurationForLaser(laser));
	}

	private void LHB_StartLaserEffect(LHBLaserRuntime laser, float laserWidth, float duration)
	{
		if (laser != null && !laser.HasLaserEffectStarted && LHB_IsLaserBeamActive(laser) && !(laser.Length <= 0f))
		{
			Boss15Laser boss15Laser = LHB_GetOrCreateLaserEffect(laser);
			if (!(boss15Laser == null))
			{
				LHB_ConfigureLaserEffect(boss15Laser);
				boss15Laser.BeginLaser(LHB_GetLaserEffectStartPoint(laser), laser.Direction, laser.Length, laserWidth, duration);
				laser.HasLaserEffectStarted = true;
			}
		}
	}

	private bool LHB_IsLaserBeamActive(LHBLaserRuntime laser)
	{
		if (laser == null)
		{
			return false;
		}
		return true;
	}

	private float LHB_GetLaserElapsedTime(LHBLaserRuntime laser)
	{
		return lhbStageTimer;
	}

	private float LHB_GetLaserDurationForLaser(LHBLaserRuntime laser)
	{
		return LHB_GetCurrentLaserStageDuration();
	}

	private Boss15Laser LHB_GetOrCreateLaserEffect(LHBLaserRuntime laser)
	{
		if (laser == null || ObjPoolMgr.Inst == null)
		{
			return null;
		}
		if (laser.LaserEffect != null && laser.LaserEffect.gameObject.activeInHierarchy)
		{
			return laser.LaserEffect;
		}
		laser.LaserEffect = null;
		GameObject gO = ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss15_LaserRed", LHB_GetLaserEffectStartPoint(laser), LHB_GetLaserRotation(laser.Direction));
		if (gO == null)
		{
			return null;
		}
		Boss15Laser component = gO.GetComponent<Boss15Laser>();
		if (component == null)
		{
			ObjPoolMgr.Inst.RecycleGO(gO);
			return null;
		}
		laser.LaserEffect = component;
		if (!lhbLaserEffects.Contains(component))
		{
			lhbLaserEffects.Add(component);
		}
		return component;
	}

	private void LHB_ConfigureLaserEffect(Boss15Laser laserEffect)
	{
		if (!(laserEffect == null))
		{
			laserEffect.laserEffectBaseLength = LHB_GetLaserEffectBaseLength();
			laserEffect.laserEffectBaseWidth = LHB_GetLaserEffectBaseWidth();
			laserEffect.isShadow = true;
		}
	}

	private void LHB_ApplyLaserDamage()
	{
		BigDouble bigDouble = BigDouble.Max(0.0, LHB_GetLaserDamage());
		float num = LHB_GetLaserWidth();
		if (bigDouble <= 0.0 || num <= 0f)
		{
			return;
		}
		lhbDamagedEntitiesThisTick.Clear();
		for (int i = 0; i < lhbLasers.Count; i++)
		{
			LHBLaserRuntime lHBLaserRuntime = lhbLasers[i];
			if (!LHB_IsLaserBeamActive(lHBLaserRuntime) || lHBLaserRuntime.Length <= 0f)
			{
				continue;
			}
			UnitDotsSyncSystem.OverlapBox(LHB_GetLaserBoxCenter(lHBLaserRuntime), LHB_GetLaserBoxHalfSize(lHBLaserRuntime.Length), LHB_GetLaserRotation(lHBLaserRuntime.Direction), GameConst.Filter_Friendly, lhbDamageHits);
			for (int j = 0; j < lhbDamageHits.Count; j++)
			{
				UnitDotsSyncSystem.DistanceHitResult distanceHitResult = lhbDamageHits[j];
				Entity entity = distanceHitResult.entity;
				if (!UnitDotsSyncSystem.HasComponent<UnitProperty_Dots>(entity))
				{
					continue;
				}
				uint layer = UnitDotsSyncSystem.GetLayer(entity);
				if (layer == 512 || layer == 2097152)
				{
					Vector3 vector = distanceHitResult.point;
					if (UnitDotsSyncSystem.HasComponent<LocalTransform>(entity))
					{
						vector = UnitDotsSyncSystem.GetComponentData<LocalTransform>(entity).Position;
					}
					if (LHB_IsPointInLaserDamageBox(lHBLaserRuntime, vector) && lhbDamagedEntitiesThisTick.Add(entity))
					{
						Vector3 safeDirection = GetSafeDirection(vector - lHBLaserRuntime.StartPoint);
						Vector3 safeDirection2 = GetSafeDirection(lHBLaserRuntime.Direction);
						TakeDamageInfo_Dots info = TakeDamageInfo_Dots.NewInfo(myPpt.myEntity);
						info.damage = bigDouble;
						info.beHitShakeDir = safeDirection;
						info.knockbackForce = safeDirection2 * 1.5f;
						UnitDotsSyncSystem.AddTakeDamageRequest(entity, info);
					}
				}
			}
		}
	}

	private void LHB_UpdateCastingPose(bool instantFlip = false)
	{
		Vector3 toPlayerDirection = GetToPlayerDirection();
		Vector3 motion = LHB_GetCurrentWaveMotion();
		SetBossMove(motion, instantFlip || motion.sqrMagnitude <= 0.0001f);
		SetBossFaceDirection(LHB_GetLaserFacingDirection(toPlayerDirection), lockFacing: true, instantFlip);
	}

	private void LHB_StartWandWaveTransition(Vector3 targetDirection)
	{
		targetDirection = GetSafeDirection(targetDirection);
		if (!lhbWandAimDirectionInitialized)
		{
			lhbWandAimDirection = LHB_GetCurrentWandForwardDirection(targetDirection);
			lhbWandAimDirectionInitialized = true;
		}
		lhbWandWaveTransitionStartDirection = GetSafeDirection(lhbWandAimDirection);
		lhbWandWaveTransitionTargetDirection = targetDirection;
		lhbWandWaveTransitionDuration = LHB_GetWandWaveTransitionDuration();
		lhbWandWaveTransitionTimer = 0f;
		lhbWandWaveTransitionActive = lhbWandWaveTransitionDuration > 0f;
		if (!lhbWandWaveTransitionActive)
		{
			lhbWandAimDirection = lhbWandWaveTransitionTargetDirection;
		}
	}

	private void LHB_UpdateWandLaserMotion(bool instant = false)
	{
		if (boss15Wand == null || currentSkill != Boss15Skills.LaserHitWallAndReboundBullet || currentSkillState != Boss15SkillState.CastingSkill || lhbStage == Boss15LHBStage.None)
		{
			return;
		}
		if (currentWandState != Boss15WandState.SkillControlled)
		{
			Boss15_EnterWandSkillControlledState(resetBladeVisual: true);
			boss15Wand?.PlayOffhandMoveFadeParticle();
		}
		if (instant || !lhbWandAimDirectionInitialized)
		{
			Vector3 vector = LHB_GetWandTargetDirection();
			lhbWandAimDirection = vector;
			lhbWandAimDirectionInitialized = true;
			lhbWandWaveTransitionActive = false;
		}
		else if (lhbWandWaveTransitionActive)
		{
			lhbWandWaveTransitionTimer += Time.deltaTime;
			float num = Mathf.Max(0.0001f, lhbWandWaveTransitionDuration);
			float num2 = Mathf.Clamp01(lhbWandWaveTransitionTimer / num);
			lhbWandAimDirection = Vector3.Slerp(lhbWandWaveTransitionStartDirection, lhbWandWaveTransitionTargetDirection, SBS_EaseInOut(num2)).normalized;
			if (num2 >= 1f)
			{
				lhbWandWaveTransitionActive = false;
			}
		}
		else
		{
			Vector3 vector2 = LHB_GetWandTargetDirection();
			float num3 = LHB_GetWandAngularSpeed() * (MathF.PI / 180f) * Time.deltaTime;
			lhbWandAimDirection = ((num3 <= 0f) ? vector2 : Vector3.RotateTowards(GetSafeDirection(lhbWandAimDirection), vector2, num3, 0f).normalized);
		}
		Transform obj = boss15Wand.transform;
		Vector3 b = LHB_GetWandPosition(lhbWandAimDirection);
		float t = (instant ? 1f : (1f - Mathf.Exp((0f - LHB_GetWandPositionLerp()) * Time.deltaTime)));
		obj.position = Vector3.Lerp(obj.position, b, t);
		lhbWandEntryTimer += Time.deltaTime;
		obj.rotation = Quaternion.Slerp(t: SBS_EaseInOut((LHB_WandEnterDuration <= 0f) ? 1f : Mathf.Clamp01(lhbWandEntryTimer / LHB_WandEnterDuration)), a: lhbWandEntryRotation, b: LHB_GetWandRotation(lhbWandAimDirection));
		obj.localScale = Vector3.one;
		boss15Wand.SyncOffhandMoveFadeParticleDirection();
	}

	private Vector3 LHB_GetCurrentWandForwardDirection(Vector3 fallbackDirection)
	{
		if (boss15Wand == null)
		{
			return GetSafeDirection(fallbackDirection);
		}
		return GetSafeDirection(boss15Wand.transform.rotation * Vector3.up);
	}

	private Vector3 LHB_GetWandTargetDirection()
	{
		if (lhbStage == Boss15LHBStage.WaveEndDelay && lhbWandWaveTransitionActive)
		{
			return GetSafeDirection(lhbWandWaveTransitionTargetDirection);
		}
		return GetSafeDirection(LHB_GetLaserFacingDirection(GetToPlayerDirection()));
	}

	private Vector3 LHB_GetPreviewWandTargetDirectionForWave(int waveIndex)
	{
		float num = LHB_GetWaveSideSign(waveIndex);
		float angle = GetDirectionAngle(GetSafeDirection(GetToPlayerDirection())) + LHB_GetWaveInitialAngleOffset(waveIndex) * num;
		return GetDirectionByAngle(angle);
	}

	private Vector3 LHB_GetWandPosition(Vector3 direction)
	{
		Vector3 result = Tool2D.IgnoreZPoint(base.transform.position) + GetSafeDirection(direction) * Mathf.Max(0f, LHB_WandForwardDistance);
		result.z = LHB_GetWandZ();
		return result;
	}

	private Quaternion LHB_GetWandRotation(Vector3 direction)
	{
		return Quaternion.FromToRotation(Vector3.up, GetSafeDirection(direction));
	}

	private void LHB_ResetRuntimeState()
	{
		LHB_RecycleLaserWarnings();
		LHB_RecycleLaserEffects();
		lhbStage = Boss15LHBStage.None;
		lhbCurrentWaveIndex = 0;
		lhbTotalWaveCount = 0;
		lhbStageTimer = 0f;
		lhbWaveTimer = 0f;
		lhbDamageTimer = 0f;
		lhbCurrentLaserRotateSpeed = 0f;
		lhbFirstWaveSideSign = 1f;
		lhbWandWaveTransitionTimer = 0f;
		lhbWandWaveTransitionDuration = 0f;
		lhbLaserOrigin = Vector3.zero;
		lhbWandAimDirection = Vector3.right;
		lhbWandWaveTransitionStartDirection = Vector3.right;
		lhbWandWaveTransitionTargetDirection = Vector3.right;
		lhbWandAimDirectionInitialized = false;
		lhbWandWaveTransitionActive = false;
		lhbCurrentAttackPattern = null;
		lhbAttackPatternPlan.Clear();
		lhbLasers.Clear();
		lhbDamageHits.Clear();
		lhbDamagedEntitiesThisTick.Clear();
		boss15Wand?.StopLaserLoopAudio();
		boss15Wand?.StopOffhandMoveFadeParticle();
	}

	private void LHB_RecycleLaserWarnings()
	{
		for (int num = lhbWarnings.Count - 1; num >= 0; num--)
		{
			BoxWarningArea boxWarningArea = lhbWarnings[num];
			if (!(boxWarningArea == null))
			{
				if (ObjPoolMgr.Inst != null && boxWarningArea.gameObject.activeInHierarchy)
				{
					ObjPoolMgr.Inst.RecycleGO(boxWarningArea.gameObject);
				}
				else if (ObjPoolMgr.Inst == null)
				{
					boxWarningArea.gameObject.SetActive(value: false);
				}
			}
		}
		lhbWarnings.Clear();
		for (int i = 0; i < lhbLasers.Count; i++)
		{
			lhbLasers[i].Warning = null;
		}
	}

	private void LHB_RecycleLaserEffects()
	{
		if (lhbWandChargePlaying)
		{
			boss15Wand?.StopWandChargeParticle(clear: true);
			lhbWandChargePlaying = false;
		}
		for (int num = lhbLaserEffects.Count - 1; num >= 0; num--)
		{
			Boss15Laser boss15Laser = lhbLaserEffects[num];
			if (!(boss15Laser == null))
			{
				boss15Laser.StopLaser(immediately: true);
				GameObject gameObject = boss15Laser.gameObject;
				if (ObjPoolMgr.Inst != null && gameObject.activeInHierarchy)
				{
					ObjPoolMgr.Inst.RecycleGO(gameObject);
				}
				else if (ObjPoolMgr.Inst == null)
				{
					gameObject.SetActive(value: false);
				}
			}
		}
		lhbLaserEffects.Clear();
		for (int i = 0; i < lhbLasers.Count; i++)
		{
			lhbLasers[i].LaserEffect = null;
		}
	}

	private void LHB_InitializeSingleSweepLaserRuntime()
	{
		float num = LHB_GetWaveSideSign(lhbCurrentWaveIndex);
		lhbLasers.Add(new LHBLaserRuntime
		{
			Direction = LHB_GetPreviewWandTargetDirectionForWave(lhbCurrentWaveIndex),
			RotateDirection = 0f - num
		});
	}

	private void LHB_InitializeDoubleLaserCenterMoveRuntimes()
	{
		Vector3 safeDirection = GetSafeDirection(GetToPlayerDirection());
		float directionAngle = GetDirectionAngle(safeDirection);
		float num = ((UnityEngine.Random.value < 0.5f) ? 1f : (-1f));
		float baseAngle = directionAngle + Mathf.Max(0f, LHB_GetDoubleLaserCenterMoveInitialAngleOffset()) * num;
		float num2 = Mathf.Max(0f, LHB_GetDoubleLaserCenterMoveLaserAngleOffset());
		if (UnityEngine.Random.value < 0.5f)
		{
			LHB_AddRotatingLaser(baseAngle, num2, 1f);
			LHB_AddRotatingLaser(baseAngle, 0f - num2, -1f);
		}
		else
		{
			LHB_AddRotatingLaser(baseAngle, 0f - num2, -1f);
			LHB_AddRotatingLaser(baseAngle, num2, 1f);
		}
	}

	private void LHB_AddRotatingLaser(float baseAngle, float angleOffset, float rotateDirection)
	{
		lhbLasers.Add(new LHBLaserRuntime
		{
			Direction = GetDirectionByAngle(baseAngle + angleOffset),
			RotateDirection = rotateDirection
		});
	}

	private void LHB_InitializeDoubleLaserLineCenterMoveRuntimes()
	{
		float directionAngle = GetDirectionAngle(GetSafeDirection(GetToPlayerDirection()));
		float rotateDirection = 1f;
		lhbLasers.Add(new LHBLaserRuntime
		{
			Direction = GetDirectionByAngle(directionAngle),
			RotateDirection = rotateDirection
		});
		lhbLasers.Add(new LHBLaserRuntime
		{
			Direction = GetDirectionByAngle(directionAngle + 180f),
			RotateDirection = rotateDirection
		});
	}

	private void LHB_LockDoubleLaserLineCenterMoveRotateDirection()
	{
		if (LHB_GetCurrentAttackMode() != Boss15LHBAttackMode.DoubleLaserLineCenterMove)
		{
			return;
		}
		float rotateDirection = LHB_GetPlayerTangentialRotateDirection();
		for (int i = 0; i < lhbLasers.Count; i++)
		{
			if (lhbLasers[i] != null)
			{
				lhbLasers[i].RotateDirection = rotateDirection;
			}
		}
	}

	private float LHB_GetPlayerTangentialRotateDirection()
	{
		if (PlayerMgr.Inst == null)
		{
			return 1f;
		}
		Vector3 vector = Tool2D.IgnoreZPoint(PlayerMgr.Inst.PlayerPoint - base.transform.position);
		if (vector.sqrMagnitude <= 0.0001f)
		{
			return 1f;
		}
		Vector3 vector2 = LHB_GetPlayerMoveDirectionForRotateLock();
		if (vector2.sqrMagnitude <= 0.0001f)
		{
			return 1f;
		}
		float f = vector.x * vector2.y - vector.y * vector2.x;
		if (!(Mathf.Abs(f) > 0.0001f))
		{
			return 1f;
		}
		return Mathf.Sign(f);
	}

	private Vector3 LHB_GetPlayerMoveDirectionForRotateLock()
	{
		PlayerController playerController = ((PlayerMgr.Inst != null) ? PlayerMgr.Inst.PlayerCtrller : null);
		if (playerController == null)
		{
			return Vector3.zero;
		}
		Vector2 inputLeftStick = playerController.inputLeftStick;
		if (inputLeftStick.sqrMagnitude > 0.0001f)
		{
			return new Vector3(inputLeftStick.x, inputLeftStick.y, 0f).normalized;
		}
		Vector3 vector = Tool2D.IgnoreZPoint(playerController.CurrentMoveDir);
		if (vector.sqrMagnitude > 0.0001f)
		{
			return vector.normalized;
		}
		Vector3 vector2 = Tool2D.IgnoreZPoint(playerController.CurrentMotion);
		if (!(vector2.sqrMagnitude > 0.0001f))
		{
			return Vector3.zero;
		}
		return vector2.normalized;
	}

	private void LHB_InitializeDoubleLaserSplitFromPlayerRuntimes()
	{
		float directionAngle = GetDirectionAngle(GetSafeDirection(GetToPlayerDirection()));
		float num = Mathf.Max(0f, LHB_GetDoubleLaserSplitFromPlayerLaserAngleOffset());
		if (UnityEngine.Random.value < 0.5f)
		{
			LHB_AddRotatingLaser(directionAngle, num, 1f);
			LHB_AddRotatingLaser(directionAngle, 0f - num, -1f);
		}
		else
		{
			LHB_AddRotatingLaser(directionAngle, 0f - num, -1f);
			LHB_AddRotatingLaser(directionAngle, num, 1f);
		}
	}

	private void LHB_InitializeQuadLaserBackSweepToPlayerRuntimes()
	{
		float directionAngle = GetDirectionAngle(GetSafeDirection(GetToPlayerDirection()));
		LHB_AddQuadLaserBackSweepLaser(directionAngle, 1f, LHB_GetQuadLaserBackSweepOuterStartAngleToPlayer(), LHB_GetQuadLaserBackSweepOuterStopAngleToPlayer(), LHB_GetQuadLaserBackSweepOuterInitialRotateSpeed(), LHB_GetQuadLaserBackSweepOuterRotateAcceleration(), LHB_GetQuadLaserBackSweepMaxRotateSpeed());
		LHB_AddQuadLaserBackSweepLaser(directionAngle, 1f, LHB_GetQuadLaserBackSweepInnerStartAngleToPlayer(), LHB_GetQuadLaserBackSweepInnerStopAngleToPlayer(), LHB_GetQuadLaserBackSweepInnerInitialRotateSpeed(), LHB_GetQuadLaserBackSweepInnerRotateAcceleration(), LHB_GetQuadLaserBackSweepMaxRotateSpeed());
		LHB_AddQuadLaserBackSweepLaser(directionAngle, -1f, LHB_GetQuadLaserBackSweepInnerStartAngleToPlayer(), LHB_GetQuadLaserBackSweepInnerStopAngleToPlayer(), LHB_GetQuadLaserBackSweepInnerInitialRotateSpeed(), LHB_GetQuadLaserBackSweepInnerRotateAcceleration(), LHB_GetQuadLaserBackSweepMaxRotateSpeed());
		LHB_AddQuadLaserBackSweepLaser(directionAngle, -1f, LHB_GetQuadLaserBackSweepOuterStartAngleToPlayer(), LHB_GetQuadLaserBackSweepOuterStopAngleToPlayer(), LHB_GetQuadLaserBackSweepOuterInitialRotateSpeed(), LHB_GetQuadLaserBackSweepOuterRotateAcceleration(), LHB_GetQuadLaserBackSweepMaxRotateSpeed());
	}

	private void LHB_AddQuadLaserBackSweepLaser(float playerAngle, float sideSign, float startAngleToPlayer, float stopAngleToPlayer, float initialRotateSpeed, float rotateAcceleration, float maxRotateSpeed)
	{
		float num = ((sideSign >= 0f) ? 1f : (-1f));
		float rotateDirection = 0f - num;
		lhbLasers.Add(new LHBLaserRuntime
		{
			Direction = GetDirectionByAngle(playerAngle + startAngleToPlayer * num),
			RotateDirection = rotateDirection,
			UseCustomRotation = true,
			TargetAngle = playerAngle,
			StopAngleToTarget = stopAngleToPlayer,
			CurrentRotateSpeed = initialRotateSpeed,
			RotateAcceleration = rotateAcceleration,
			MaxRotateSpeed = maxRotateSpeed
		});
	}

	private void LHB_InitializeQuadLaserSplitFromPlayerRuntimes()
	{
		float directionAngle = GetDirectionAngle(GetSafeDirection(GetToPlayerDirection()));
		float num = LHB_GetQuadLaserSplitFromPlayerInnerLaserAngleOffset();
		float outerAngleOffset = Mathf.Max(num, LHB_GetQuadLaserSplitFromPlayerOuterLaserAngleOffset());
		if (UnityEngine.Random.value < 0.5f)
		{
			LHB_AddQuadLaserSplitFromPlayerSide(directionAngle, 1f, num, outerAngleOffset);
			LHB_AddQuadLaserSplitFromPlayerSide(directionAngle, -1f, num, outerAngleOffset);
		}
		else
		{
			LHB_AddQuadLaserSplitFromPlayerSide(directionAngle, -1f, num, outerAngleOffset);
			LHB_AddQuadLaserSplitFromPlayerSide(directionAngle, 1f, num, outerAngleOffset);
		}
	}

	private void LHB_AddQuadLaserSplitFromPlayerSide(float playerAngle, float sideSign, float innerAngleOffset, float outerAngleOffset)
	{
		float num = ((sideSign >= 0f) ? 1f : (-1f));
		float rotateDirection = num;
		LHB_AddIndividualRotatingLaser(playerAngle + outerAngleOffset * num, rotateDirection, LHB_GetQuadLaserSplitFromPlayerOuterInitialRotateSpeed(), LHB_GetQuadLaserSplitFromPlayerOuterRotateAcceleration(), LHB_GetQuadLaserSplitFromPlayerOuterMaxRotateSpeed());
		LHB_AddIndividualRotatingLaser(playerAngle + innerAngleOffset * num, rotateDirection, LHB_GetQuadLaserSplitFromPlayerInnerInitialRotateSpeed(), LHB_GetQuadLaserSplitFromPlayerInnerRotateAcceleration(), LHB_GetQuadLaserSplitFromPlayerInnerMaxRotateSpeed());
	}

	private void LHB_AddIndividualRotatingLaser(float angle, float rotateDirection, float initialRotateSpeed, float rotateAcceleration, float maxRotateSpeed)
	{
		lhbLasers.Add(new LHBLaserRuntime
		{
			Direction = GetDirectionByAngle(angle),
			RotateDirection = rotateDirection,
			UseIndividualRotationSpeed = true,
			CurrentRotateSpeed = initialRotateSpeed,
			RotateAcceleration = rotateAcceleration,
			MaxRotateSpeed = maxRotateSpeed
		});
	}

	private void LHB_InitializeRadialLaserCenterMoveRuntimes()
	{
		Vector3 safeDirection = GetSafeDirection(GetToPlayerDirection());
		float num = GetDirectionAngle(safeDirection) + LHB_GetRadialLaserCenterMoveInitialAngleOffset();
		int num2 = Mathf.Max(1, LHB_GetRadialLaserCenterMoveLaserCount());
		float num3 = 360f / (float)num2;
		float rotateDirection = ((UnityEngine.Random.value < 0.5f) ? 1f : (-1f));
		for (int i = 0; i < num2; i++)
		{
			LHB_AddRadialLaserCenterMoveLaser(num + num3 * (float)i, rotateDirection);
		}
	}

	private void LHB_AddRadialLaserCenterMoveLaser(float angle, float rotateDirection)
	{
		lhbLasers.Add(new LHBLaserRuntime
		{
			Direction = GetDirectionByAngle(angle),
			RotateDirection = rotateDirection
		});
	}

	private void LHB_UpdateCurrentWaveLaserRotation()
	{
		float num = LHB_GetWallProximityRotateSpeedMultiplier();
		if (LHB_IsUsingCustomLaserRotation())
		{
			LHB_UpdateCustomLaserRotations(num);
			return;
		}
		if (LHB_IsUsingIndividualLaserRotation())
		{
			LHB_UpdateIndividualLaserRotations(num);
			return;
		}
		LHB_UpdateCurrentWaveLaserRotateSpeed();
		float num2 = Mathf.Max(0f, lhbCurrentLaserRotateSpeed);
		if (num2 <= 0f)
		{
			return;
		}
		for (int i = 0; i < lhbLasers.Count; i++)
		{
			LHBLaserRuntime lHBLaserRuntime = lhbLasers[i];
			if (lHBLaserRuntime != null)
			{
				float num3 = LHB_UpdatePlayerResponsiveSignedRotateSpeed(lHBLaserRuntime, num2);
				if (!Mathf.Approximately(num3, 0f))
				{
					lHBLaserRuntime.Direction = GetDirectionByAngle(GetDirectionAngle(lHBLaserRuntime.Direction) + num3 * num * Time.deltaTime);
				}
			}
		}
	}

	private float LHB_GetWallProximityRotateSpeedMultiplier()
	{
		float num = Mathf.Max(0f, LHB_WallSlowdownDistance);
		if (num <= 0f || !LHB_TryGetRoomSafeBounds(0f, out var safeMin, out var safeMax, out var _))
		{
			return 1f;
		}
		Vector3 position = base.transform.position;
		float num2 = Mathf.Min(Mathf.Min(position.x - safeMin.x, safeMax.x - position.x), Mathf.Min(position.y - safeMin.y, safeMax.y - position.y));
		float num3 = Mathf.Max(0f, num2 - GetBodyColliderRadius());
		float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(num3 / num));
		return Mathf.Lerp(Mathf.Clamp01(LHB_WallMinRotateSpeedRatio), 1f, t);
	}

	private void LHB_SnapLaserRotateDirectionsTowardPlayer()
	{
		for (int i = 0; i < lhbLasers.Count; i++)
		{
			LHBLaserRuntime lHBLaserRuntime = lhbLasers[i];
			if (lHBLaserRuntime == null || lHBLaserRuntime.UseCustomRotation)
			{
				continue;
			}
			float num = LHB_GetCurrentLaserRotateSpeed(lHBLaserRuntime);
			if (num <= 0f)
			{
				lHBLaserRuntime.CurrentSignedRotateSpeed = 0f;
				continue;
			}
			float num2 = LHB_GetPlayerSideRotateDirection(lHBLaserRuntime);
			if (Mathf.Approximately(num2, 0f))
			{
				num2 = LHB_GetInitialLaserRotateDirection(lHBLaserRuntime);
			}
			lHBLaserRuntime.CurrentSignedRotateSpeed = num * (lHBLaserRuntime.RotateDirection = ((num2 >= 0f) ? 1f : (-1f)));
		}
	}

	private float LHB_GetCurrentLaserRotateSpeed(LHBLaserRuntime laser)
	{
		if (laser == null)
		{
			return 0f;
		}
		if (!laser.UseIndividualRotationSpeed)
		{
			return Mathf.Max(0f, lhbCurrentLaserRotateSpeed);
		}
		return Mathf.Clamp(laser.CurrentRotateSpeed, 0f, Mathf.Max(0f, laser.MaxRotateSpeed));
	}

	private bool LHB_IsUsingIndividualLaserRotation()
	{
		for (int i = 0; i < lhbLasers.Count; i++)
		{
			LHBLaserRuntime lHBLaserRuntime = lhbLasers[i];
			if (lHBLaserRuntime != null && lHBLaserRuntime.UseIndividualRotationSpeed)
			{
				return true;
			}
		}
		return false;
	}

	private void LHB_UpdateIndividualLaserRotations(float wallSpeedMultiplier)
	{
		for (int i = 0; i < lhbLasers.Count; i++)
		{
			LHBLaserRuntime lHBLaserRuntime = lhbLasers[i];
			if (lHBLaserRuntime != null && lHBLaserRuntime.UseIndividualRotationSpeed && LHB_IsLaserBeamActive(lHBLaserRuntime))
			{
				float num = Mathf.Max(0f, lHBLaserRuntime.MaxRotateSpeed);
				float rotateSpeed = Mathf.Clamp(lHBLaserRuntime.CurrentRotateSpeed, 0f, num);
				float num2 = LHB_UpdatePlayerResponsiveSignedRotateSpeed(lHBLaserRuntime, rotateSpeed);
				if (!Mathf.Approximately(num2, 0f))
				{
					lHBLaserRuntime.Direction = GetDirectionByAngle(GetDirectionAngle(lHBLaserRuntime.Direction) + num2 * wallSpeedMultiplier * Time.deltaTime);
				}
				lHBLaserRuntime.CurrentRotateSpeed = Mathf.Min(num, Mathf.Max(0f, lHBLaserRuntime.CurrentRotateSpeed) + Mathf.Max(0f, lHBLaserRuntime.RotateAcceleration) * Time.deltaTime);
			}
		}
	}

	private float LHB_UpdatePlayerResponsiveSignedRotateSpeed(LHBLaserRuntime laser, float rotateSpeed)
	{
		if (laser == null)
		{
			return 0f;
		}
		float num = Mathf.Max(0f, rotateSpeed) * LHB_GetPlayerSideRotateDirection(laser);
		float num2 = LHB_GetLaserRotateDirectionLerpDuration();
		if (num2 <= 0f)
		{
			laser.CurrentSignedRotateSpeed = num;
			return laser.CurrentSignedRotateSpeed;
		}
		float maxDelta = Mathf.Max(Mathf.Abs(laser.CurrentSignedRotateSpeed), Mathf.Abs(num)) * 2f / num2 * Time.deltaTime;
		laser.CurrentSignedRotateSpeed = Mathf.MoveTowards(laser.CurrentSignedRotateSpeed, num, maxDelta);
		return laser.CurrentSignedRotateSpeed;
	}

	private float LHB_GetPlayerSideRotateDirection(LHBLaserRuntime laser)
	{
		float result = LHB_GetLaserCurrentRotateDirection(laser);
		if (laser == null || PlayerMgr.Inst == null)
		{
			return result;
		}
		Vector3 direction = Tool2D.IgnoreZPoint(PlayerMgr.Inst.PlayerPoint - laser.StartPoint);
		if (direction.sqrMagnitude <= 0.0001f)
		{
			return result;
		}
		float f = Mathf.DeltaAngle(GetDirectionAngle(laser.Direction), GetDirectionAngle(direction));
		if (Mathf.Abs(f) <= 0.1f)
		{
			return result;
		}
		return Mathf.Sign(f);
	}

	private float LHB_GetInitialLaserRotateDirection(LHBLaserRuntime laser)
	{
		if (laser == null || Mathf.Approximately(laser.RotateDirection, 0f))
		{
			return 1f;
		}
		return Mathf.Sign(laser.RotateDirection);
	}

	private float LHB_GetLaserCurrentRotateDirection(LHBLaserRuntime laser)
	{
		if (laser == null)
		{
			return 1f;
		}
		if (!Mathf.Approximately(laser.CurrentSignedRotateSpeed, 0f))
		{
			return Mathf.Sign(laser.CurrentSignedRotateSpeed);
		}
		return LHB_GetInitialLaserRotateDirection(laser);
	}

	private void LHB_UpdateCustomLaserRotations(float wallSpeedMultiplier)
	{
		for (int i = 0; i < lhbLasers.Count; i++)
		{
			LHB_UpdateCustomLaserRotation(lhbLasers[i], wallSpeedMultiplier);
		}
	}

	private void LHB_UpdateCustomLaserRotation(LHBLaserRuntime laser, float wallSpeedMultiplier)
	{
		if (laser == null || !laser.UseCustomRotation || laser.IsRotationStopped || !LHB_IsLaserBeamActive(laser))
		{
			return;
		}
		float num = (laser.UseExplicitStopAngle ? laser.ExplicitStopAngle : laser.TargetAngle);
		float num2 = (laser.UseExplicitStopAngle ? 0f : Mathf.Clamp(laser.StopAngleToTarget, 0f, 180f));
		float directionAngle = GetDirectionAngle(laser.Direction);
		float f = Mathf.DeltaAngle(directionAngle, num);
		float num3 = Mathf.Abs(f);
		if (num3 <= num2)
		{
			if (laser.UseExplicitStopAngle)
			{
				laser.Direction = GetDirectionByAngle(num);
			}
			laser.IsRotationStopped = true;
			return;
		}
		float num4 = Mathf.Clamp(laser.CurrentRotateSpeed, 0f, Mathf.Max(0f, laser.MaxRotateSpeed)) * wallSpeedMultiplier * Time.deltaTime;
		float num5 = (Mathf.Approximately(laser.RotateDirection, 0f) ? Mathf.Sign(f) : Mathf.Sign(laser.RotateDirection));
		float num6 = Mathf.Max(0f, num3 - num2);
		bool flag = Mathf.Sign(f) == num5;
		if (flag)
		{
			num4 = Mathf.Min(num4, num6);
		}
		if (num4 <= 0f)
		{
			laser.CurrentRotateSpeed = Mathf.Min(Mathf.Max(0f, laser.MaxRotateSpeed), Mathf.Max(0f, laser.CurrentRotateSpeed) + Mathf.Max(0f, laser.RotateAcceleration) * Time.deltaTime);
			return;
		}
		int num7;
		float num8;
		if (flag)
		{
			num7 = ((num4 >= num6) ? 1 : 0);
			if (num7 != 0)
			{
				num8 = (laser.UseExplicitStopAngle ? num : (num - num5 * num2));
				goto IL_018d;
			}
		}
		else
		{
			num7 = 0;
		}
		num8 = directionAngle + num5 * num4;
		goto IL_018d;
		IL_018d:
		float angle = num8;
		laser.Direction = GetDirectionByAngle(angle);
		laser.CurrentRotateSpeed = Mathf.Min(Mathf.Max(0f, laser.MaxRotateSpeed), Mathf.Max(0f, laser.CurrentRotateSpeed) + Mathf.Max(0f, laser.RotateAcceleration) * Time.deltaTime);
		if (num7 != 0)
		{
			laser.IsRotationStopped = true;
		}
	}

	private void LHB_UpdateCurrentWaveLaserRotateSpeed()
	{
		if (LHB_ShouldSlowCurrentWaveLaserRotateSpeed())
		{
			float num = LHB_GetCurrentWaveLaserSlowdownRate();
			if (!(num <= 0f))
			{
				float a = LHB_GetCurrentWaveLaserMinRotateSpeed();
				lhbCurrentLaserRotateSpeed = Mathf.Max(a, lhbCurrentLaserRotateSpeed - num * Time.deltaTime);
			}
		}
	}

	private bool LHB_ShouldSlowCurrentWaveLaserRotateSpeed()
	{
		float num = LHB_GetCurrentWaveLaserSlowdownTriggerAngle();
		if (num <= 0f || PlayerMgr.Inst == null)
		{
			return false;
		}
		Vector3 vector = Tool2D.IgnoreZPoint(PlayerMgr.Inst.PlayerPoint);
		for (int i = 0; i < lhbLasers.Count; i++)
		{
			LHBLaserRuntime lHBLaserRuntime = lhbLasers[i];
			if (lHBLaserRuntime != null && !(lHBLaserRuntime.Length <= 0f))
			{
				Vector3 vector2 = LHB_GetLaserStartPoint(base.transform.position, lHBLaserRuntime.Direction);
				Vector3 vector3 = Tool2D.IgnoreZPoint(vector - vector2);
				if (vector3.sqrMagnitude <= 0.0001f)
				{
					return true;
				}
				if (Vector3.Angle(GetSafeDirection(lHBLaserRuntime.Direction), vector3.normalized) < num)
				{
					return true;
				}
			}
		}
		return false;
	}

	private void LHB_UpdateLaserRuntimes()
	{
		if (lhbLasers.Count > 0)
		{
			lhbLaserOrigin = Tool2D.IgnoreZPoint(base.transform.position);
			for (int i = 0; i < lhbLasers.Count; i++)
			{
				LHBLaserRuntime lHBLaserRuntime = lhbLasers[i];
				lHBLaserRuntime.Direction = GetSafeDirection(lHBLaserRuntime.Direction);
				lHBLaserRuntime.StartPoint = LHB_GetLaserStartPoint(lHBLaserRuntime.Direction);
				lHBLaserRuntime.Length = LHB_GetLaserLengthToWall(lHBLaserRuntime.StartPoint, lHBLaserRuntime.Direction, out lHBLaserRuntime.HasWallHit, out lHBLaserRuntime.WallHitPoint);
			}
		}
	}

	private void LHB_UpdateLaserWarningShapes()
	{
		float num = LHB_GetLaserWidth();
		if (num <= 0f)
		{
			return;
		}
		for (int i = 0; i < lhbLasers.Count; i++)
		{
			LHBLaserRuntime lHBLaserRuntime = lhbLasers[i];
			if (!(lHBLaserRuntime.Warning == null))
			{
				lHBLaserRuntime.Warning.transform.position = LHB_GetLaserBoxCenter(lHBLaserRuntime);
				lHBLaserRuntime.Warning.UpdateShape(lHBLaserRuntime.Direction, lHBLaserRuntime.Length, num);
			}
		}
	}

	private void LHB_UpdateLaserChargeEffectShapes()
	{
		for (int i = 0; i < lhbLasers.Count; i++)
		{
			LHBLaserRuntime lHBLaserRuntime = lhbLasers[i];
			if (!(lHBLaserRuntime.LaserEffect == null))
			{
				lHBLaserRuntime.LaserEffect.UpdateChargeVisual(LHB_GetLaserEffectStartPoint(lHBLaserRuntime), lHBLaserRuntime.Direction);
			}
		}
	}

	private void LHB_UpdateLaserEffectShapes()
	{
		float num = LHB_GetLaserVisualWidth();
		if (num <= 0f)
		{
			return;
		}
		for (int i = 0; i < lhbLasers.Count; i++)
		{
			LHBLaserRuntime lHBLaserRuntime = lhbLasers[i];
			if (!(lHBLaserRuntime.LaserEffect == null))
			{
				if (!LHB_IsLaserBeamActive(lHBLaserRuntime))
				{
					lHBLaserRuntime.LaserEffect.UpdateChargeVisual(LHB_GetLaserEffectStartPoint(lHBLaserRuntime), lHBLaserRuntime.Direction);
				}
				else
				{
					lHBLaserRuntime.LaserEffect.UpdateLaserVisual(LHB_GetLaserEffectStartPoint(lHBLaserRuntime), lHBLaserRuntime.Direction, lHBLaserRuntime.Length, num, LHB_GetLaserElapsedTime(lHBLaserRuntime), LHB_GetLaserDurationForLaser(lHBLaserRuntime));
				}
			}
		}
	}

	private Vector3 LHB_GetLaserStartPoint(Vector3 direction)
	{
		return LHB_GetLaserStartPoint(lhbLaserOrigin, direction);
	}

	private Vector3 LHB_GetLaserStartPoint(Vector3 origin, Vector3 direction)
	{
		return Tool2D.IgnoreZPoint(origin) + GetSafeDirection(direction) * Mathf.Max(0f, LHB_GetLaserSpawnDistance());
	}

	private Vector3 LHB_GetLaserEffectStartPoint(LHBLaserRuntime laser)
	{
		Vector3 result = Tool2D.IgnoreZPoint(laser.StartPoint);
		result.z = LHB_GetLaserHeight();
		return result;
	}

	private Vector3 LHB_GetLaserShadowEffectStartPoint(LHBLaserRuntime laser)
	{
		return Tool2D.IgnoreZPoint(laser.StartPoint);
	}

	private float LHB_GetLaserLengthToWall(Vector3 startPoint, Vector3 direction)
	{
		bool hasWallHit;
		Vector3 wallHitPoint;
		return LHB_GetLaserLengthToWall(startPoint, direction, out hasWallHit, out wallHitPoint);
	}

	private float LHB_GetLaserLengthToWall(Vector3 startPoint, Vector3 direction, out bool hasWallHit, out Vector3 wallHitPoint)
	{
		float num = Mathf.Max(0f, LHB_GetLaserRange());
		float num2 = LHB_GetCurrentWaveLaserLengthBonus();
		float num3 = num + num2;
		float num4 = Mathf.Max(999f, num3);
		Vector3 vector = Tool2D.IgnoreZPoint(startPoint);
		Vector3 safeDirection = GetSafeDirection(direction);
		hasWallHit = false;
		wallHitPoint = vector + safeDirection * num3;
		if (num4 <= 0f)
		{
			return 0f;
		}
		if (UnitDotsSyncSystem.Raycast(vector, safeDirection, num4, GameConst.Filter_Wall, out var result))
		{
			wallHitPoint = Tool2D.IgnoreZPoint(result.point);
			hasWallHit = true;
			return Mathf.Max(0f, Vector3.Distance(vector, wallHitPoint) + LHB_GetLaserWallExtraLength());
		}
		return num + LHB_GetLaserWallExtraLength() + num2;
	}

	private Vector3 LHB_GetLaserBoxCenter(LHBLaserRuntime laser)
	{
		return LHB_GetLaserBoxCenter(laser.StartPoint, laser.Direction, laser.Length);
	}

	private Vector3 LHB_GetLaserBoxCenter(Vector3 startPoint, Vector3 direction, float length)
	{
		return startPoint + GetSafeDirection(direction) * Mathf.Max(0f, length) * 0.5f;
	}

	private Vector3 LHB_GetLaserBoxHalfSize(float length)
	{
		return new Vector3(Mathf.Max(0f, length) * 0.5f, LHB_GetLaserWidth() * 0.5f, 1f);
	}

	private bool LHB_IsPointInLaserDamageBox(LHBLaserRuntime laser, Vector3 point)
	{
		return LHB_IsPointInLaserDamageBox(laser.StartPoint, laser.Direction, laser.Length, LHB_GetLaserWidth(), point);
	}

	private bool LHB_IsPointInLaserDamageBox(Vector3 startPoint, Vector3 direction, float length, float width, Vector3 point)
	{
		length = Mathf.Max(0f, length);
		width = Mathf.Max(0f, width);
		if (length <= 0f || width <= 0f)
		{
			return false;
		}
		Vector3 safeDirection = GetSafeDirection(direction);
		Vector3 normalized = new Vector3(0f - safeDirection.y, safeDirection.x, 0f).normalized;
		Vector3 lhs = Tool2D.IgnoreZPoint(point) - Tool2D.IgnoreZPoint(startPoint);
		float num = Vector3.Dot(lhs, safeDirection);
		if (num < 0f || num > length)
		{
			return false;
		}
		return Mathf.Abs(Vector3.Dot(lhs, normalized)) <= width * 0.5f;
	}

	private Quaternion LHB_GetLaserRotation(Vector3 direction)
	{
		return Quaternion.Euler(0f, 0f, GetDirectionAngle(direction));
	}

	private Vector3 LHB_GetLaserEffectScale(float length, float width)
	{
		return new Vector3(Mathf.Max(0f, length) / Mathf.Max(0.0001f, LHB_GetLaserEffectBaseLength()), width / Mathf.Max(0.0001f, LHB_GetLaserEffectBaseWidth()), 1f);
	}

	private float LHB_GetLaserRange()
	{
		return LHB_LaserRange;
	}

	private float LHB_GetWarningDuration()
	{
		return Mathf.Max(0.0001f, LHB_WarningDuration);
	}

	private float LHB_GetCurrentAttackPatternLaserDuration()
	{
		return Mathf.Max(0.0001f, (lhbCurrentAttackPattern != null) ? lhbCurrentAttackPattern.LaserDuration : LHB_GetDefaultLaserDuration());
	}

	private float LHB_GetLaserWidth()
	{
		return Mathf.Max(0f, LHB_LaserWidth) * LHB_GetLaserWidthMultiplier();
	}

	private float LHB_GetLaserWidthMultiplier()
	{
		if (!LHB_IsPhase2LaserEffect())
		{
			return 1f;
		}
		return Mathf.Max(0f, LHB_P2LaserWidthMultiplier);
	}

	private float LHB_GetWallBulletCountMultiplier()
	{
		if (!LHB_IsPhase2LaserEffect())
		{
			return 1f;
		}
		return Mathf.Max(1f, LHB_P2WallBulletCountMultiplier);
	}

	private bool LHB_IsPhase2LaserEffect()
	{
		return GetCurrentBossState() == Boss15State.Phase2;
	}

	private float LHB_GetLaserSpawnDistance()
	{
		return LHB_LaserSpawnDistance;
	}

	private float LHB_GetLaserHeight()
	{
		return LHB_LaserHeight;
	}

	private float LHB_GetLaserVisualExtraWidth()
	{
		return LHB_LaserVisualExtraWidth;
	}

	private float LHB_GetLaserEffectBaseLength()
	{
		return LHB_LaserEffectBaseLength;
	}

	private float LHB_GetLaserEffectBaseWidth()
	{
		return LHB_LaserEffectBaseWidth;
	}

	private BigDouble LHB_GetLaserDamage()
	{
		return LHB_Damage;
	}

	private float LHB_GetLaserVisualWidth()
	{
		return LHB_GetLaserWidth() + Mathf.Max(0f, LHB_GetLaserVisualExtraWidth());
	}

	private float LHB_GetLaserWallExtraLength()
	{
		return Mathf.Max(0f, LHB_LaserWallExtraLength);
	}

	private float LHB_GetLaserDamageInterval()
	{
		return Mathf.Max(0.0001f, LHB_LaserDamageInterval);
	}

	private bool LHB_IsTestOnlyAttackSegmentEnabled()
	{
		return LHB_GetTestOnlyAttackSegmentNumber() > 0;
	}

	private Boss15LHBAttackMode LHB_GetTestOnlyAttackMode()
	{
		return Boss15LHBAttackMode.None;
	}

	private int LHB_GetTestOnlyAttackSegmentNumber()
	{
		if (TestSkill != Boss15Skills.LaserHitWallAndReboundBullet || LHB_TestOnlyAttackSegmentNumber <= 0)
		{
			return 0;
		}
		return Mathf.Clamp(LHB_TestOnlyAttackSegmentNumber, 1, LHB_GetCurrentCastWaveCount());
	}

	private void LHB_EnsureAttackModeSettings()
	{
		if (LHB_P1DoubleLaserCenterMove == null)
		{
			LHB_P1DoubleLaserCenterMove = new Boss15LHBDoubleLaserCenterMoveSettings();
		}
		if (LHB_P1DoubleLaserLineCenterMove == null)
		{
			LHB_P1DoubleLaserLineCenterMove = new Boss15LHBDoubleLaserLineCenterMoveSettings();
		}
		if (LHB_P1DoubleLaserSplitFromPlayer == null)
		{
			LHB_P1DoubleLaserSplitFromPlayer = new Boss15LHBDoubleLaserSplitFromPlayerSettings();
		}
		if (LHB_P2QuadLaserBackSweepToPlayer == null)
		{
			LHB_P2QuadLaserBackSweepToPlayer = new Boss15LHBQuadLaserBackSweepToPlayerSettings();
		}
		if (LHB_P2RadialLaserCenterMove == null)
		{
			LHB_P2RadialLaserCenterMove = new Boss15LHBRadialLaserCenterMoveSettings();
		}
		if (LHB_P2QuadLaserSplitFromPlayer == null)
		{
			LHB_P2QuadLaserSplitFromPlayer = new Boss15LHBQuadLaserSplitFromPlayerSettings();
		}
	}

	private void LHB_MigrateLegacyAttackModeSettings()
	{
		LHB_EnsureAttackModeSettings();
		LHB_MigrateAttackPatternLaserDurations();
		if (!LHB_LegacyAttackModeSettingsMigrated)
		{
			Boss15LHBDoubleLaserCenterMoveSettings lHB_P1DoubleLaserCenterMove = LHB_P1DoubleLaserCenterMove;
			lHB_P1DoubleLaserCenterMove.Duration = LHB_GetLegacyPatternDuration(LHB_P1AttackPatternPool, Boss15LHBAttackMode.DoubleLaserCenterMove, lHB_P1DoubleLaserCenterMove.Duration);
			lHB_P1DoubleLaserCenterMove.WallBulletFireRate = LHB_GetLegacyPatternWallBulletFireRate(LHB_P1AttackPatternPool, Boss15LHBAttackMode.DoubleLaserCenterMove, lHB_P1DoubleLaserCenterMove.WallBulletFireRate);
			lHB_P1DoubleLaserCenterMove.InitialAngleOffset = LHB_SecondWaveInitialAngleOffset;
			lHB_P1DoubleLaserCenterMove.LaserAngleOffset = LHB_SecondWaveLaserAngleOffset;
			lHB_P1DoubleLaserCenterMove.LaserRotateSpeed = LHB_SecondWaveLaserRotateSpeed;
			lHB_P1DoubleLaserCenterMove.LaserSlowdownTriggerAngle = LHB_SecondWaveLaserSlowdownTriggerAngle;
			lHB_P1DoubleLaserCenterMove.LaserSlowdownRate = LHB_SecondWaveLaserSlowdownRate;
			lHB_P1DoubleLaserCenterMove.LaserMinRotateSpeed = LHB_SecondWaveLaserMinRotateSpeed;
			lHB_P1DoubleLaserCenterMove.CenterMoveSpeedRatio = LHB_SecondWaveCenterMoveSpeedRatio;
			lHB_P1DoubleLaserCenterMove.CenterMoveStopDistance = LHB_SecondWaveCenterMoveStopDistance;
			Boss15LHBDoubleLaserLineCenterMoveSettings lHB_P1DoubleLaserLineCenterMove = LHB_P1DoubleLaserLineCenterMove;
			lHB_P1DoubleLaserLineCenterMove.Duration = LHB_GetLegacyPatternDuration(LHB_P1AttackPatternPool, Boss15LHBAttackMode.DoubleLaserLineCenterMove, lHB_P1DoubleLaserLineCenterMove.Duration);
			lHB_P1DoubleLaserLineCenterMove.WallBulletFireRate = LHB_GetLegacyPatternWallBulletFireRate(LHB_P1AttackPatternPool, Boss15LHBAttackMode.DoubleLaserLineCenterMove, lHB_P1DoubleLaserLineCenterMove.WallBulletFireRate);
			lHB_P1DoubleLaserLineCenterMove.LaserRotateSpeed = LHB_SecondWaveLaserRotateSpeed;
			lHB_P1DoubleLaserLineCenterMove.LaserSlowdownTriggerAngle = LHB_SecondWaveLaserSlowdownTriggerAngle;
			lHB_P1DoubleLaserLineCenterMove.LaserSlowdownRate = LHB_SecondWaveLaserSlowdownRate;
			lHB_P1DoubleLaserLineCenterMove.LaserMinRotateSpeed = LHB_SecondWaveLaserMinRotateSpeed;
			lHB_P1DoubleLaserLineCenterMove.CenterMoveSpeedRatio = LHB_SecondWaveCenterMoveSpeedRatio;
			lHB_P1DoubleLaserLineCenterMove.CenterMoveStopDistance = LHB_SecondWaveCenterMoveStopDistance;
			Boss15LHBDoubleLaserSplitFromPlayerSettings lHB_P1DoubleLaserSplitFromPlayer = LHB_P1DoubleLaserSplitFromPlayer;
			lHB_P1DoubleLaserSplitFromPlayer.Duration = LHB_GetLegacyPatternDuration(LHB_P1AttackPatternPool, Boss15LHBAttackMode.DoubleLaserSplitFromPlayer, lHB_P1DoubleLaserSplitFromPlayer.Duration);
			lHB_P1DoubleLaserSplitFromPlayer.WallBulletFireRate = LHB_GetLegacyPatternWallBulletFireRate(LHB_P1AttackPatternPool, Boss15LHBAttackMode.DoubleLaserSplitFromPlayer, lHB_P1DoubleLaserSplitFromPlayer.WallBulletFireRate);
			lHB_P1DoubleLaserSplitFromPlayer.LaserAngleOffset = LHB_SecondWaveLaserAngleOffset;
			lHB_P1DoubleLaserSplitFromPlayer.LaserRotateSpeed = LHB_SecondWaveLaserRotateSpeed;
			lHB_P1DoubleLaserSplitFromPlayer.LaserSlowdownTriggerAngle = LHB_SecondWaveLaserSlowdownTriggerAngle;
			lHB_P1DoubleLaserSplitFromPlayer.LaserSlowdownRate = LHB_SecondWaveLaserSlowdownRate;
			lHB_P1DoubleLaserSplitFromPlayer.LaserMinRotateSpeed = LHB_SecondWaveLaserMinRotateSpeed;
			lHB_P1DoubleLaserSplitFromPlayer.CenterMoveSpeedRatio = LHB_SecondWaveCenterMoveSpeedRatio;
			lHB_P1DoubleLaserSplitFromPlayer.CenterMoveStopDistance = LHB_SecondWaveCenterMoveStopDistance;
			Boss15LHBQuadLaserBackSweepToPlayerSettings lHB_P2QuadLaserBackSweepToPlayer = LHB_P2QuadLaserBackSweepToPlayer;
			lHB_P2QuadLaserBackSweepToPlayer.Duration = LHB_GetLegacyPatternDuration(LHB_P2AttackPatternPool, Boss15LHBAttackMode.QuadLaserBackSweepToPlayer, lHB_P2QuadLaserBackSweepToPlayer.Duration);
			lHB_P2QuadLaserBackSweepToPlayer.WallBulletFireRate = LHB_GetLegacyPatternWallBulletFireRate(LHB_P2AttackPatternPool, Boss15LHBAttackMode.QuadLaserBackSweepToPlayer, lHB_P2QuadLaserBackSweepToPlayer.WallBulletFireRate);
			lHB_P2QuadLaserBackSweepToPlayer.OuterStartAngleToPlayer = LHB_P2QuadLaserOuterStartAngleToPlayer;
			lHB_P2QuadLaserBackSweepToPlayer.InnerStartAngleToPlayer = LHB_P2QuadLaserInnerStartAngleToPlayer;
			lHB_P2QuadLaserBackSweepToPlayer.OuterStopAngleToPlayer = LHB_P2QuadLaserOuterStopAngleToPlayer;
			lHB_P2QuadLaserBackSweepToPlayer.InnerStopAngleToPlayer = LHB_P2QuadLaserInnerStopAngleToPlayer;
			lHB_P2QuadLaserBackSweepToPlayer.OuterInitialRotateSpeed = LHB_P2QuadLaserOuterInitialRotateSpeed;
			lHB_P2QuadLaserBackSweepToPlayer.InnerInitialRotateSpeed = LHB_P2QuadLaserInnerInitialRotateSpeed;
			lHB_P2QuadLaserBackSweepToPlayer.OuterRotateAcceleration = LHB_P2QuadLaserOuterRotateAcceleration;
			lHB_P2QuadLaserBackSweepToPlayer.InnerRotateAcceleration = LHB_P2QuadLaserInnerRotateAcceleration;
			lHB_P2QuadLaserBackSweepToPlayer.MaxRotateSpeed = LHB_P2QuadLaserMaxRotateSpeed;
			lHB_P2QuadLaserBackSweepToPlayer.CenterMoveSpeedRatio = LHB_SecondWaveCenterMoveSpeedRatio;
			lHB_P2QuadLaserBackSweepToPlayer.CenterMoveStopDistance = LHB_SecondWaveCenterMoveStopDistance;
			Boss15LHBRadialLaserCenterMoveSettings lHB_P2RadialLaserCenterMove = LHB_P2RadialLaserCenterMove;
			lHB_P2RadialLaserCenterMove.Duration = LHB_GetLegacyPatternDuration(LHB_P2AttackPatternPool, Boss15LHBAttackMode.RadialLaserCenterMove, lHB_P2RadialLaserCenterMove.Duration);
			lHB_P2RadialLaserCenterMove.WallBulletFireRate = LHB_GetLegacyPatternWallBulletFireRate(LHB_P2AttackPatternPool, Boss15LHBAttackMode.RadialLaserCenterMove, lHB_P2RadialLaserCenterMove.WallBulletFireRate);
			lHB_P2RadialLaserCenterMove.InitialAngleOffset = LHB_ThirdWaveInitialAngleOffset;
			lHB_P2RadialLaserCenterMove.LaserCount = LHB_ThirdWaveLaserCount;
			lHB_P2RadialLaserCenterMove.LaserRotateSpeed = LHB_ThirdWaveLaserRotateSpeed;
			lHB_P2RadialLaserCenterMove.LaserSlowdownTriggerAngle = LHB_ThirdWaveLaserSlowdownTriggerAngle;
			lHB_P2RadialLaserCenterMove.LaserSlowdownRate = LHB_ThirdWaveLaserSlowdownRate;
			lHB_P2RadialLaserCenterMove.LaserMinRotateSpeed = LHB_ThirdWaveLaserMinRotateSpeed;
			lHB_P2RadialLaserCenterMove.CenterMoveSpeedRatio = LHB_ThirdWaveCenterMoveSpeedRatio;
			lHB_P2RadialLaserCenterMove.CenterMoveStopDistance = LHB_ThirdWaveCenterMoveStopDistance;
			Boss15LHBQuadLaserSplitFromPlayerSettings lHB_P2QuadLaserSplitFromPlayer = LHB_P2QuadLaserSplitFromPlayer;
			lHB_P2QuadLaserSplitFromPlayer.Duration = LHB_GetLegacyPatternDuration(LHB_P2AttackPatternPool, Boss15LHBAttackMode.QuadLaserSplitFromPlayer, lHB_P2QuadLaserSplitFromPlayer.Duration);
			lHB_P2QuadLaserSplitFromPlayer.WallBulletFireRate = LHB_GetLegacyPatternWallBulletFireRate(LHB_P2AttackPatternPool, Boss15LHBAttackMode.QuadLaserSplitFromPlayer, lHB_P2QuadLaserSplitFromPlayer.WallBulletFireRate);
			lHB_P2QuadLaserSplitFromPlayer.InnerLaserAngleOffset = LHB_SecondWaveLaserAngleOffset;
			lHB_P2QuadLaserSplitFromPlayer.OuterLaserAngleOffset = LHB_SecondWaveLaserAngleOffset * 1.5f;
			lHB_P2QuadLaserSplitFromPlayer.CenterMoveSpeedRatio = LHB_SecondWaveCenterMoveSpeedRatio;
			lHB_P2QuadLaserSplitFromPlayer.CenterMoveStopDistance = LHB_SecondWaveCenterMoveStopDistance;
			LHB_LegacyAttackModeSettingsMigrated = true;
		}
	}

	private void LHB_MigrateAttackPatternLaserDurations()
	{
		if (!LHB_AttackPatternLaserDurationMigrated)
		{
			float defaultLaserDuration = LHB_GetDefaultLaserDuration();
			LHB_MigrateAttackPatternPoolLaserDurations(LHB_P1AttackPatternPool, defaultLaserDuration);
			LHB_MigrateAttackPatternPoolLaserDurations(LHB_P2AttackPatternPool, defaultLaserDuration);
			LHB_AttackPatternLaserDurationMigrated = true;
		}
	}

	private void LHB_MigrateAttackPatternPoolLaserDurations(List<Boss15LHBAttackPattern> patternPool, float defaultLaserDuration)
	{
		if (patternPool == null)
		{
			return;
		}
		for (int i = 0; i < patternPool.Count; i++)
		{
			Boss15LHBAttackPattern boss15LHBAttackPattern = patternPool[i];
			if (boss15LHBAttackPattern != null && boss15LHBAttackPattern.LaserDuration <= 0f)
			{
				boss15LHBAttackPattern.LaserDuration = defaultLaserDuration;
			}
		}
	}

	private float LHB_GetDefaultLaserDuration()
	{
		return Mathf.Max(0.0001f, (LHB_LaserDuration > 0f) ? LHB_LaserDuration : 2f);
	}

	private float LHB_GetLegacyPatternDuration(List<Boss15LHBAttackPattern> patternPool, Boss15LHBAttackMode attackMode, float fallback)
	{
		return LHB_FindAttackPatternInPool(patternPool, attackMode)?.Duration ?? fallback;
	}

	private float LHB_GetLegacyPatternWallBulletFireRate(List<Boss15LHBAttackPattern> patternPool, Boss15LHBAttackMode attackMode, float fallback)
	{
		return LHB_FindAttackPatternInPool(patternPool, attackMode)?.WallBulletFireRate ?? fallback;
	}

	private float LHB_GetCurrentAttackPatternWallBulletFireRate()
	{
		return LHB_GetCurrentAttackMode() switch
		{
			Boss15LHBAttackMode.DoubleLaserCenterMove => Mathf.Max(0f, LHB_P1DoubleLaserCenterMove.WallBulletFireRate), 
			Boss15LHBAttackMode.DoubleLaserLineCenterMove => Mathf.Max(0f, LHB_P1DoubleLaserLineCenterMove.WallBulletFireRate), 
			Boss15LHBAttackMode.DoubleLaserSplitFromPlayer => Mathf.Max(0f, LHB_P1DoubleLaserSplitFromPlayer.WallBulletFireRate), 
			Boss15LHBAttackMode.QuadLaserBackSweepToPlayer => Mathf.Max(0f, LHB_P2QuadLaserBackSweepToPlayer.WallBulletFireRate), 
			Boss15LHBAttackMode.RadialLaserCenterMove => Mathf.Max(0f, LHB_P2RadialLaserCenterMove.WallBulletFireRate), 
			Boss15LHBAttackMode.QuadLaserSplitFromPlayer => Mathf.Max(0f, LHB_P2QuadLaserSplitFromPlayer.WallBulletFireRate), 
			_ => 0f, 
		};
	}

	private float LHB_GetWallBulletSpeed()
	{
		float num = Mathf.Max(0f, Mathf.Min(LHB_WallBulletSpeedMin, LHB_WallBulletSpeedMax));
		float num2 = Mathf.Max(0f, Mathf.Max(LHB_WallBulletSpeedMin, LHB_WallBulletSpeedMax));
		if (!Mathf.Approximately(num, num2))
		{
			return UnityEngine.Random.Range(num, num2);
		}
		return num;
	}

	private float LHB_GetExtraWallBulletFireRate()
	{
		return Mathf.Max(0f, LHB_ExtraWallBulletFireRate);
	}

	private bool LHB_HasExtraWallBulletCountPerFire()
	{
		return LHB_ExtraWallBulletCountPerFire > 0;
	}

	private int LHB_RollWallBulletCountPerFire(int baseCount)
	{
		float num = (float)Mathf.Max(0, baseCount) * LHB_GetWallBulletCountMultiplier();
		int num2 = Mathf.FloorToInt(num);
		float num3 = num - (float)num2;
		if (num3 > 0f && UnityEngine.Random.value < num3)
		{
			num2++;
		}
		return num2;
	}

	private float LHB_GetExtraWallBulletSpeed()
	{
		float num = Mathf.Max(0f, Mathf.Min(LHB_ExtraWallBulletSpeedMin, LHB_ExtraWallBulletSpeedMax));
		float num2 = Mathf.Max(0f, Mathf.Max(LHB_ExtraWallBulletSpeedMin, LHB_ExtraWallBulletSpeedMax));
		if (!Mathf.Approximately(num, num2))
		{
			return UnityEngine.Random.Range(num, num2);
		}
		return num;
	}

	private float LHB_GetDoubleLaserCenterMoveInitialAngleOffset()
	{
		return Mathf.Max(0f, LHB_P1DoubleLaserCenterMove.InitialAngleOffset);
	}

	private float LHB_GetDoubleLaserCenterMoveLaserAngleOffset()
	{
		return Mathf.Max(0f, LHB_P1DoubleLaserCenterMove.LaserAngleOffset);
	}

	private float LHB_GetDoubleLaserSplitFromPlayerLaserAngleOffset()
	{
		return Mathf.Max(0f, LHB_P1DoubleLaserSplitFromPlayer.LaserAngleOffset);
	}

	private float LHB_GetQuadLaserBackSweepOuterStartAngleToPlayer()
	{
		return Mathf.Clamp(LHB_P2QuadLaserBackSweepToPlayer.OuterStartAngleToPlayer, 0f, 180f);
	}

	private float LHB_GetQuadLaserBackSweepInnerStartAngleToPlayer()
	{
		return Mathf.Clamp(LHB_P2QuadLaserBackSweepToPlayer.InnerStartAngleToPlayer, 0f, 180f);
	}

	private float LHB_GetQuadLaserBackSweepOuterStopAngleToPlayer()
	{
		return Mathf.Clamp(LHB_P2QuadLaserBackSweepToPlayer.OuterStopAngleToPlayer, 0f, 180f);
	}

	private float LHB_GetQuadLaserBackSweepInnerStopAngleToPlayer()
	{
		return Mathf.Clamp(LHB_P2QuadLaserBackSweepToPlayer.InnerStopAngleToPlayer, 0f, 180f);
	}

	private float LHB_GetQuadLaserBackSweepOuterInitialRotateSpeed()
	{
		return Mathf.Max(0f, LHB_P2QuadLaserBackSweepToPlayer.OuterInitialRotateSpeed);
	}

	private float LHB_GetQuadLaserBackSweepInnerInitialRotateSpeed()
	{
		return Mathf.Max(0f, LHB_P2QuadLaserBackSweepToPlayer.InnerInitialRotateSpeed);
	}

	private float LHB_GetQuadLaserBackSweepOuterRotateAcceleration()
	{
		return Mathf.Max(0f, LHB_P2QuadLaserBackSweepToPlayer.OuterRotateAcceleration);
	}

	private float LHB_GetQuadLaserBackSweepInnerRotateAcceleration()
	{
		return Mathf.Max(0f, LHB_P2QuadLaserBackSweepToPlayer.InnerRotateAcceleration);
	}

	private float LHB_GetQuadLaserBackSweepMaxRotateSpeed()
	{
		return Mathf.Max(0f, LHB_P2QuadLaserBackSweepToPlayer.MaxRotateSpeed);
	}

	private float LHB_GetQuadLaserSplitFromPlayerInnerLaserAngleOffset()
	{
		return Mathf.Max(0f, LHB_P2QuadLaserSplitFromPlayer.InnerLaserAngleOffset);
	}

	private float LHB_GetQuadLaserSplitFromPlayerOuterLaserAngleOffset()
	{
		return Mathf.Max(0f, LHB_P2QuadLaserSplitFromPlayer.OuterLaserAngleOffset);
	}

	private float LHB_GetQuadLaserSplitFromPlayerOuterInitialRotateSpeed()
	{
		return Mathf.Max(0f, LHB_P2QuadLaserSplitFromPlayer.OuterInitialRotateSpeed);
	}

	private float LHB_GetQuadLaserSplitFromPlayerInnerInitialRotateSpeed()
	{
		return Mathf.Max(0f, LHB_P2QuadLaserSplitFromPlayer.InnerInitialRotateSpeed);
	}

	private float LHB_GetQuadLaserSplitFromPlayerOuterRotateAcceleration()
	{
		return Mathf.Max(0f, LHB_P2QuadLaserSplitFromPlayer.OuterRotateAcceleration);
	}

	private float LHB_GetQuadLaserSplitFromPlayerInnerRotateAcceleration()
	{
		return Mathf.Max(0f, LHB_P2QuadLaserSplitFromPlayer.InnerRotateAcceleration);
	}

	private float LHB_GetQuadLaserSplitFromPlayerOuterMaxRotateSpeed()
	{
		return Mathf.Max(0f, LHB_P2QuadLaserSplitFromPlayer.OuterMaxRotateSpeed);
	}

	private float LHB_GetQuadLaserSplitFromPlayerInnerMaxRotateSpeed()
	{
		return Mathf.Max(0f, LHB_P2QuadLaserSplitFromPlayer.InnerMaxRotateSpeed);
	}

	private float LHB_GetRadialLaserCenterMoveInitialAngleOffset()
	{
		return LHB_P2RadialLaserCenterMove.InitialAngleOffset;
	}

	private int LHB_GetRadialLaserCenterMoveLaserCount()
	{
		return LHB_P2RadialLaserCenterMove.LaserCount;
	}

	private int LHB_GetConfiguredWaveCount(Boss15State bossState)
	{
		return Mathf.Max(1, (bossState == Boss15State.Phase2) ? LHB_P2WaveCount : LHB_P1WaveCount);
	}

	private int LHB_GetCurrentCastWaveCount()
	{
		return Mathf.Max(1, (lhbTotalWaveCount > 0) ? lhbTotalWaveCount : LHB_GetConfiguredWaveCount(GetCurrentBossState()));
	}

	private int LHB_GetCurrentWaveOffset()
	{
		return LHB_GetWaveOffset(lhbCurrentWaveIndex);
	}

	private int LHB_GetWaveOffset(int waveIndex)
	{
		return Mathf.Max(0, waveIndex - 1);
	}

	private float LHB_GetCurrentWaveSideSign()
	{
		return LHB_GetWaveSideSign(lhbCurrentWaveIndex);
	}

	private float LHB_GetWaveSideSign(int waveIndex)
	{
		if (LHB_GetWaveOffset(waveIndex) % 2 != 0)
		{
			return 0f - lhbFirstWaveSideSign;
		}
		return lhbFirstWaveSideSign;
	}

	private float LHB_GetCurrentWaveInitialAngleOffset()
	{
		return LHB_GetWaveInitialAngleOffset(lhbCurrentWaveIndex);
	}

	private float LHB_GetWaveInitialAngleOffset(int waveIndex)
	{
		return Mathf.Max(0f, LHB_InitialAngleOffset) + Mathf.Max(0f, LHB_InitialAngleOffsetIncreasePerWave) * (float)LHB_GetWaveOffset(waveIndex);
	}

	private float LHB_GetCurrentWaveLaserLengthBonus()
	{
		return Mathf.Max(0f, LHB_LaserLengthIncreasePerWave) * (float)LHB_GetCurrentWaveOffset();
	}

	private float LHB_GetCurrentWaveDuration()
	{
		float num = LHB_GetWarningDuration() + LHB_GetCurrentLaserStageDuration();
		if (LHB_HasNextWave())
		{
			num += LHB_GetWandWaveTransitionDuration();
		}
		return num;
	}

	private float LHB_GetCurrentAttackModeDuration()
	{
		return LHB_GetCurrentAttackMode() switch
		{
			Boss15LHBAttackMode.DoubleLaserCenterMove => Mathf.Max(0f, LHB_P1DoubleLaserCenterMove.Duration), 
			Boss15LHBAttackMode.DoubleLaserLineCenterMove => Mathf.Max(0f, LHB_P1DoubleLaserLineCenterMove.Duration), 
			Boss15LHBAttackMode.DoubleLaserSplitFromPlayer => Mathf.Max(0f, LHB_P1DoubleLaserSplitFromPlayer.Duration), 
			Boss15LHBAttackMode.QuadLaserBackSweepToPlayer => Mathf.Max(0f, LHB_P2QuadLaserBackSweepToPlayer.Duration), 
			Boss15LHBAttackMode.RadialLaserCenterMove => Mathf.Max(0f, LHB_P2RadialLaserCenterMove.Duration), 
			Boss15LHBAttackMode.QuadLaserSplitFromPlayer => Mathf.Max(0f, LHB_P2QuadLaserSplitFromPlayer.Duration), 
			_ => 0f, 
		};
	}

	private float LHB_GetCurrentLaserStageDuration()
	{
		return LHB_GetDefaultLaserDuration();
	}

	private float LHB_GetCurrentWaveBaseLaserRotateSpeed()
	{
		return Mathf.Max(0f, LHB_LaserRotateSpeed) + Mathf.Max(0f, LHB_LaserRotateSpeedIncreasePerWave) * (float)LHB_GetCurrentWaveOffset();
	}

	private float LHB_GetLaserRotateDirectionLerpDuration()
	{
		return Mathf.Max(0f, LHB_LaserRotateDirectionLerpDuration);
	}

	private float LHB_GetWandZ()
	{
		if (!LHB_WandUseLaserHeight)
		{
			return LHB_WandZ;
		}
		return LHB_GetLaserHeight();
	}

	private float LHB_GetWandPositionLerp()
	{
		return Mathf.Max(0f, LHB_WandPositionLerp);
	}

	private float LHB_GetWandAngularSpeed()
	{
		return Mathf.Max(0f, LHB_WandAngularSpeed);
	}

	private float LHB_GetWandWaveTransitionDuration()
	{
		return Mathf.Max(0f, LHB_WandWaveTransitionDuration);
	}

	private float LHB_GetCurrentWaveLaserSlowdownTriggerAngle()
	{
		return LHB_GetCurrentAttackMode() switch
		{
			Boss15LHBAttackMode.DoubleLaserCenterMove => Mathf.Max(0f, LHB_P1DoubleLaserCenterMove.LaserSlowdownTriggerAngle), 
			Boss15LHBAttackMode.DoubleLaserLineCenterMove => Mathf.Max(0f, LHB_P1DoubleLaserLineCenterMove.LaserSlowdownTriggerAngle), 
			Boss15LHBAttackMode.DoubleLaserSplitFromPlayer => Mathf.Max(0f, LHB_P1DoubleLaserSplitFromPlayer.LaserSlowdownTriggerAngle), 
			Boss15LHBAttackMode.RadialLaserCenterMove => Mathf.Max(0f, LHB_P2RadialLaserCenterMove.LaserSlowdownTriggerAngle), 
			_ => 0f, 
		};
	}

	private float LHB_GetCurrentWaveLaserSlowdownRate()
	{
		return LHB_GetCurrentAttackMode() switch
		{
			Boss15LHBAttackMode.DoubleLaserCenterMove => Mathf.Max(0f, LHB_P1DoubleLaserCenterMove.LaserSlowdownRate), 
			Boss15LHBAttackMode.DoubleLaserLineCenterMove => Mathf.Max(0f, LHB_P1DoubleLaserLineCenterMove.LaserSlowdownRate), 
			Boss15LHBAttackMode.DoubleLaserSplitFromPlayer => Mathf.Max(0f, LHB_P1DoubleLaserSplitFromPlayer.LaserSlowdownRate), 
			Boss15LHBAttackMode.RadialLaserCenterMove => Mathf.Max(0f, LHB_P2RadialLaserCenterMove.LaserSlowdownRate), 
			_ => 0f, 
		};
	}

	private float LHB_GetCurrentWaveLaserMinRotateSpeed()
	{
		float max = LHB_GetCurrentWaveBaseLaserRotateSpeed();
		return LHB_GetCurrentAttackMode() switch
		{
			Boss15LHBAttackMode.DoubleLaserCenterMove => Mathf.Clamp(LHB_P1DoubleLaserCenterMove.LaserMinRotateSpeed, 0f, max), 
			Boss15LHBAttackMode.DoubleLaserLineCenterMove => Mathf.Clamp(LHB_P1DoubleLaserLineCenterMove.LaserMinRotateSpeed, 0f, max), 
			Boss15LHBAttackMode.DoubleLaserSplitFromPlayer => Mathf.Clamp(LHB_P1DoubleLaserSplitFromPlayer.LaserMinRotateSpeed, 0f, max), 
			Boss15LHBAttackMode.RadialLaserCenterMove => Mathf.Clamp(LHB_P2RadialLaserCenterMove.LaserMinRotateSpeed, 0f, max), 
			_ => 0f, 
		};
	}

	private Vector3 LHB_GetCurrentWaveMotion()
	{
		if (lhbStage != Boss15LHBStage.Warning && lhbStage != Boss15LHBStage.Laser)
		{
			return Vector3.zero;
		}
		return LHB_GetCastKeepAwayMotion();
	}

	private Vector3 LHB_GetCastKeepAwayMotion()
	{
		if (PlayerMgr.Inst == null)
		{
			return Vector3.zero;
		}
		float edgeSafeDistance = Mathf.Max(0f, LHB_CastEdgeSafeDistance);
		if (!LHB_TryGetRoomSafeBounds(edgeSafeDistance, out var safeMin, out var safeMax, out var roomCenter))
		{
			return Vector3.zero;
		}
		Vector3 vector = Tool2D.IgnoreZPoint(base.transform.position);
		if (!LHB_IsPointInsideBounds(vector, safeMin, safeMax))
		{
			return LHB_GetMoveToCenterMotion(vector, roomCenter);
		}
		Vector3 vector2 = Tool2D.IgnoreZPoint(vector - PlayerMgr.Inst.PlayerPoint);
		float magnitude = vector2.magnitude;
		if (magnitude >= Mathf.Max(0f, LHB_CastMoveAwayStopDistance) || magnitude <= 0.0001f)
		{
			return Vector3.zero;
		}
		Vector3 motion = vector2 / magnitude * GetCurrentMoveSpeed() * Mathf.Max(0f, LHB_CastMoveAwayFromPlayerSpeedRatio);
		if (motion.sqrMagnitude <= 0.0001f)
		{
			return Vector3.zero;
		}
		return LHB_GetMotionInsideBounds(vector, motion, safeMin, safeMax);
	}

	private Vector3 LHB_GetMoveToCenterMotion(Vector3 currentPosition, Vector3 roomCenter)
	{
		Vector3 vector = Tool2D.IgnoreZPoint(roomCenter - currentPosition);
		if (vector.sqrMagnitude <= 0.0001f)
		{
			return Vector3.zero;
		}
		return vector.normalized * GetCurrentMoveSpeed() * Mathf.Max(0f, LHB_CastMoveToCenterSpeedRatio);
	}

	private Vector3 LHB_GetMotionInsideBounds(Vector3 currentPosition, Vector3 motion, Vector2 safeMin, Vector2 safeMax)
	{
		Vector3 point = currentPosition + motion * Time.deltaTime;
		if (LHB_IsPointInsideBounds(point, safeMin, safeMax))
		{
			return motion;
		}
		Vector3 vector = motion;
		if (point.x < safeMin.x || point.x > safeMax.x)
		{
			vector.x = 0f;
		}
		if (point.y < safeMin.y || point.y > safeMax.y)
		{
			vector.y = 0f;
		}
		if (vector.sqrMagnitude <= 0.0001f)
		{
			return Vector3.zero;
		}
		point = currentPosition + vector * Time.deltaTime;
		if (!LHB_IsPointInsideBounds(point, safeMin, safeMax))
		{
			return Vector3.zero;
		}
		return vector;
	}

	private bool LHB_TryGetRoomSafeBounds(float edgeSafeDistance, out Vector2 safeMin, out Vector2 safeMax, out Vector3 roomCenter)
	{
		safeMin = Vector2.zero;
		safeMax = Vector2.zero;
		roomCenter = Tool2D.IgnoreZPoint(base.transform.position);
		LevelMgr inst = LevelMgr.Inst;
		RoomController roomController = ((inst != null) ? inst.CurrentRoomCtrller : null);
		if (roomController == null || roomController.RoomScale.x <= 0f || roomController.RoomScale.y <= 0f)
		{
			return false;
		}
		roomCenter = Tool2D.IgnoreZPoint(roomController.CenterPoint);
		float num = roomController.RoomScale.x * 0.5f;
		float num2 = roomController.RoomScale.y * 0.5f;
		if (num <= edgeSafeDistance || num2 <= edgeSafeDistance)
		{
			return false;
		}
		safeMin = new Vector2(roomCenter.x - num + edgeSafeDistance, roomCenter.y - num2 + edgeSafeDistance);
		safeMax = new Vector2(roomCenter.x + num - edgeSafeDistance, roomCenter.y + num2 - edgeSafeDistance);
		if (safeMin.x < safeMax.x)
		{
			return safeMin.y < safeMax.y;
		}
		return false;
	}

	private bool LHB_IsPointInsideBounds(Vector3 point, Vector2 min, Vector2 max)
	{
		point = Tool2D.IgnoreZPoint(point);
		if (point.x >= min.x && point.x <= max.x && point.y >= min.y)
		{
			return point.y <= max.y;
		}
		return false;
	}

	private float LHB_GetCurrentAttackModeCenterMoveSpeedRatio()
	{
		return LHB_GetCurrentAttackMode() switch
		{
			Boss15LHBAttackMode.DoubleLaserCenterMove => LHB_P1DoubleLaserCenterMove.CenterMoveSpeedRatio, 
			Boss15LHBAttackMode.DoubleLaserLineCenterMove => LHB_P1DoubleLaserLineCenterMove.CenterMoveSpeedRatio, 
			Boss15LHBAttackMode.DoubleLaserSplitFromPlayer => LHB_P1DoubleLaserSplitFromPlayer.CenterMoveSpeedRatio, 
			Boss15LHBAttackMode.QuadLaserBackSweepToPlayer => LHB_P2QuadLaserBackSweepToPlayer.CenterMoveSpeedRatio, 
			Boss15LHBAttackMode.RadialLaserCenterMove => LHB_P2RadialLaserCenterMove.CenterMoveSpeedRatio, 
			Boss15LHBAttackMode.QuadLaserSplitFromPlayer => LHB_P2QuadLaserSplitFromPlayer.CenterMoveSpeedRatio, 
			_ => 0f, 
		};
	}

	private float LHB_GetCurrentAttackModeCenterMoveStopDistance()
	{
		return LHB_GetCurrentAttackMode() switch
		{
			Boss15LHBAttackMode.DoubleLaserCenterMove => LHB_P1DoubleLaserCenterMove.CenterMoveStopDistance, 
			Boss15LHBAttackMode.DoubleLaserLineCenterMove => LHB_P1DoubleLaserLineCenterMove.CenterMoveStopDistance, 
			Boss15LHBAttackMode.DoubleLaserSplitFromPlayer => LHB_P1DoubleLaserSplitFromPlayer.CenterMoveStopDistance, 
			Boss15LHBAttackMode.QuadLaserBackSweepToPlayer => LHB_P2QuadLaserBackSweepToPlayer.CenterMoveStopDistance, 
			Boss15LHBAttackMode.RadialLaserCenterMove => LHB_P2RadialLaserCenterMove.CenterMoveStopDistance, 
			Boss15LHBAttackMode.QuadLaserSplitFromPlayer => LHB_P2QuadLaserSplitFromPlayer.CenterMoveStopDistance, 
			_ => 0f, 
		};
	}

	private Vector3 LHB_GetCenterMoveMotion(float speedRatio, float stopDistance)
	{
		Vector3 vector = LHB_GetRoomCenterPoint() - Tool2D.IgnoreZPoint(base.transform.position);
		float magnitude = vector.magnitude;
		if (magnitude <= Mathf.Max(0f, stopDistance) || magnitude <= 0.0001f)
		{
			return Vector3.zero;
		}
		return vector / magnitude * GetCurrentMoveSpeed() * Mathf.Max(0f, speedRatio);
	}

	private Vector3 LHB_GetRoomCenterPoint()
	{
		LevelMgr inst = LevelMgr.Inst;
		RoomController roomController = ((inst != null) ? inst.CurrentRoomCtrller : null);
		if (!(roomController != null))
		{
			return Tool2D.IgnoreZPoint(base.transform.position);
		}
		return Tool2D.IgnoreZPoint(roomController.CenterPoint);
	}

	private bool LHB_IsCurrentWaveFinished()
	{
		return lhbWaveTimer >= LHB_GetCurrentWaveDuration();
	}

	private Vector3 LHB_GetLaserFacingDirection(Vector3 fallbackDirection)
	{
		if (lhbLasers.Count > 0)
		{
			return lhbLasers[0].Direction;
		}
		return fallbackDirection;
	}

	private void LHB_DrawDamageGizmos()
	{
		if (!LHB_ShowLaserDamageGizmos)
		{
			return;
		}
		float num = LHB_GetLaserWidth();
		if (num <= 0f)
		{
			return;
		}
		Color color = Gizmos.color;
		Matrix4x4 matrix = Gizmos.matrix;
		if (Application.isPlaying && currentSkill == Boss15Skills.LaserHitWallAndReboundBullet && lhbStage != 0 && lhbLasers.Count > 0)
		{
			for (int i = 0; i < lhbLasers.Count; i++)
			{
				LHBLaserRuntime lHBLaserRuntime = lhbLasers[i];
				LHB_DrawLaserDamageGizmo(lHBLaserRuntime.StartPoint, lHBLaserRuntime.Direction, lHBLaserRuntime.Length, num);
			}
			Gizmos.matrix = matrix;
			Gizmos.color = color;
		}
	}

	private void LHB_DrawLaserDamageGizmo(Vector3 startPoint, Vector3 direction, float length, float width)
	{
		length = Mathf.Max(0f, length);
		width = Mathf.Max(0f, width);
		if (!(length <= 0f) && !(width <= 0f))
		{
			Vector3 pos = LHB_GetLaserBoxCenter(startPoint, direction, length);
			Vector3 size = new Vector3(length, width, LHB_GetLaserBoxHalfSize(length).z * 2f);
			Gizmos.matrix = Matrix4x4.TRS(pos, LHB_GetLaserRotation(direction), Vector3.one);
			Gizmos.color = new Color(1f, 0.1f, 0.1f, 0.18f);
			Gizmos.DrawCube(Vector3.zero, size);
			Gizmos.color = new Color(1f, 0.1f, 0.1f, 0.9f);
			Gizmos.DrawWireCube(Vector3.zero, size);
		}
	}

	private void MS_StartMeteorStrike()
	{
		MS_ResetRuntimeState();
		MoveEnterPhase(Boss15MoveState.CustomMotion, keepCurrentMotion: true);
		SetBossMove(Vector3.zero, instantMove: true);
		MS_UpdateCastingPose(instantFlip: true);
		Boss15_EnterWandSkillControlledState(resetBladeVisual: true);
		Boss15_BeginRaisedWandSway();
		msStage = Boss15MSStage.RaisingWand;
		msWandMotionStartPosition = ((boss15Wand != null) ? boss15Wand.transform.position : base.transform.position);
		msWandMotionStartRotation = ((boss15Wand != null) ? boss15Wand.transform.rotation : Quaternion.identity);
		msWandRaisedPositionOffset = msWandMotionStartPosition - base.transform.position + Vector3.up * Mathf.Max(0f, MS_WandRaiseHeight);
		boss15Wand?.PlayWandChargeParticle();
		MS_ApplyWandRaiseMotion(0f);
		if (MS_WandRaiseDuration <= 0f)
		{
			MS_BeginMeteorAttack();
		}
	}

	private void MS_BeginMeteorAttack()
	{
		msStage = Boss15MSStage.Casting;
		msWandStageTimer = 0f;
		MS_ApplyWandRaiseMotion(1f);
		MS_UpdateP2MeteorSchedule(0f);
	}

	private void MS_UpdateMeteorStrike()
	{
		MS_UpdateCastingPose();
		float num = Mathf.Max(0f, Time.deltaTime);
		if (msStage == Boss15MSStage.RaisingWand)
		{
			float num2 = Mathf.Max(0f, MS_WandRaiseDuration);
			float num3 = Mathf.Min(num, Mathf.Max(0f, num2 - msWandStageTimer));
			msWandStageTimer += num3;
			num -= num3;
			MS_ApplyWandRaiseMotion((num2 <= 0f) ? 1f : (msWandStageTimer / num2));
			if (msWandStageTimer < num2)
			{
				return;
			}
			MS_BeginMeteorAttack();
		}
		if (msStage == Boss15MSStage.ReturningWand)
		{
			MS_UpdateWandReturn(num);
		}
		else
		{
			if (msStage != Boss15MSStage.Casting)
			{
				return;
			}
			MS_ApplyWandRaiseMotion(1f);
			MS_UpdateActiveMeteors(num);
			float num4 = MS_GetSkillDuration();
			float num5 = Mathf.Min(num, Mathf.Max(0f, num4 - msSkillTimer));
			MS_UpdateActiveRingMeteors(num);
			MS_ReleaseExpiredRandomMeteorPositions();
			if (num5 > 0f || MS_HasPendingTestP2Attacks())
			{
				MS_UpdateP2MeteorSchedule(MS_IsTestP2Attack() ? num : num5);
			}
			if (num5 > 0f)
			{
				float num6 = MS_GetRandomMeteorEmissionDeltaTime(num5);
				if (num6 > 0f)
				{
					MS_UpdateRandomMeteorSpawning(num6);
					MS_UpdateRandomMeteorThreatSpawning(num6);
				}
			}
			msSkillTimer += num;
			if (!(msSkillTimer < num4 + MS_GetAfterLastWaveEndDelay()) && !MS_HasPendingTestP2Attacks() && msRingMeteorCasts.Count <= 0 && msActiveMeteors.Count <= 0)
			{
				MS_EndMeteorStrike();
			}
		}
	}

	private void MS_UpdateCastingPose(bool instantFlip = false)
	{
		SetBossMove(Vector3.zero, instantFlip);
		if (instantFlip)
		{
			SetBossFaceDirection(GetToPlayerDirection(), lockFacing: true, instantFlip: true);
		}
		else
		{
			SetBossFacingLock(isLock: true);
		}
	}

	private void MS_ApplyWandRaiseMotion(float progress)
	{
		if (!(boss15Wand == null) && currentWandState == Boss15WandState.SkillControlled)
		{
			float num = SBS_EaseInOut(Mathf.Clamp01(progress));
			Vector3 b = base.transform.position + msWandRaisedPositionOffset;
			Quaternion b2 = Quaternion.Euler(0f, 0f, MS_WandRaisedZAngle);
			boss15Wand.transform.SetPositionAndRotation(Boss15_GetRaisedWandPositionOnFacingSide(Vector3.Lerp(msWandMotionStartPosition, b, num)), Quaternion.Slerp(msWandMotionStartRotation, b2, num));
			Boss15_ApplyRaisedWandSway(num);
			Boss15_KeepRaisedWandGripOnFacingSide();
		}
	}

	private void MS_UpdateWandReturn(float deltaTime)
	{
		msWandStageTimer += deltaTime;
		float num = Mathf.Max(0f, MS_WandReturnDuration);
		float num2 = ((num <= 0f) ? 1f : Mathf.Clamp01(msWandStageTimer / num));
		if (boss15Wand != null && HandWandTransform != null)
		{
			float t = SBS_EaseInOut(num2);
			boss15Wand.transform.SetPositionAndRotation(Boss15_GetRaisedWandPositionOnFacingSide(Vector3.Lerp(msWandMotionStartPosition, Boss15_GetWandRestPosition(), t)), Quaternion.Slerp(msWandMotionStartRotation, HandWandTransform.rotation, t));
			Boss15_KeepRaisedWandGripOnFacingSide();
			if (num2 < 1f)
			{
				return;
			}
		}
		Boss15_EnterWandFollowHandState();
		EndCurrentCastingSkill(0f - Mathf.Max(0f, MS_SkillEndBonusWaitTime));
	}

	private bool MS_IsTestP2Attack()
	{
		if (MS_UseTestP2Attack)
		{
			return GetCurrentBossState() == Boss15State.Phase2;
		}
		return false;
	}

	private bool MS_HasPendingTestP2Attacks()
	{
		if (MS_IsTestP2Attack())
		{
			return msTestP2ScheduledCount < Mathf.Max(0, MS_TestP2AttackCount);
		}
		return false;
	}

	private void MS_UpdateP2MeteorSchedule(float deltaTime)
	{
		if (MS_IsTestP2Attack())
		{
			MS_UpdateTestP2MeteorSchedule(deltaTime);
		}
		else
		{
			MS_UpdateRingMeteorRepeatSchedule(deltaTime);
		}
	}

	private void MS_UpdateTestP2MeteorSchedule(float deltaTime)
	{
		float num = msSkillTimer + Mathf.Max(0f, deltaTime);
		float num2 = Mathf.Max(0f, Mathf.Max(0f, MS_SkillDuration) - Mathf.Max(0f, MS_TestP2StartBeforeEnd));
		float num3 = Mathf.Max(0.01f, MS_TestP2AttackInterval);
		int num4 = Mathf.Max(0, MS_TestP2AttackCount);
		while (msTestP2ScheduledCount < num4 && !((double)num2 + (double)msTestP2ScheduledCount * (double)num3 > (double)num))
		{
			msTestP2ScheduledCount++;
			if (MS_TryGetTestP2Center(out var position))
			{
				msTestP2PreviousCenter = position;
				msTestP2HasPreviousCenter = true;
				MS_StartRingMeteor(position);
			}
		}
	}

	private bool MS_TryGetTestP2Center(out Vector3 position)
	{
		float minSpacing = (msTestP2HasPreviousCenter ? Mathf.Max(0f, MS_TestP2MinCenterSpacing) : 0f);
		return MS_TryGetRingMeteorCenterPosition(32, msTestP2PreviousCenter, minSpacing, out position);
	}

	private void MS_PauseRandomMeteorAfterRing(float currentTime)
	{
		float num = Mathf.Max(0f, MS_RandomMeteorPauseAfterRingDuration);
		if (num > 0f)
		{
			msRandomMeteorResumeTime = Mathf.Max(msRandomMeteorResumeTime, currentTime + num);
		}
	}

	private void MS_UpdateRingMeteorRepeatSchedule(float deltaTime)
	{
		float num = MS_GetRingMeteorRepeatInterval();
		if (num <= 0f)
		{
			return;
		}
		float num2 = msSkillTimer + deltaTime;
		float num3 = MS_GetSkillDuration();
		float num4 = MS_GetRingMeteorFirstDelay();
		while (true)
		{
			double num5 = (double)num4 + (double)msRingMeteorRepeatCount * (double)num;
			if (!(num5 > (double)num2) && !(num5 >= (double)num3) && !Mathf.Approximately((float)num5, num3))
			{
				msRingMeteorRepeatCount++;
				if (GetCurrentBossState() == Boss15State.Phase2)
				{
					MS_StartRingMeteor();
					MS_PauseRandomMeteorAfterRing(num2);
				}
				continue;
			}
			break;
		}
	}

	private void MS_StartRingMeteor()
	{
		MS_StartRingMeteor(MS_GetRingMeteorCenterPosition());
	}

	private void MS_StartRingMeteor(Vector3 centerPosition)
	{
		if (GetCurrentBossState() == Boss15State.Phase2 && MS_RingThreatProtectionDuration > 0f && MS_RingThreatFrequencyRatio < 1f)
		{
			msRingThreatProtectionEndTime = Mathf.Max(msRingThreatProtectionEndTime, msSkillTimer + MS_RingThreatProtectionDuration);
			msRandomMeteorThreatTimer = 0f;
		}
		MSRingMeteorRuntime mSRingMeteorRuntime = new MSRingMeteorRuntime
		{
			StartedWaveCount = 1,
			CenterPosition = Tool2D.IgnoreZPoint(centerPosition)
		};
		msRingMeteorCasts.Add(mSRingMeteorRuntime);
		if (MS_GetRingMeteorWarningDuration() <= 0f)
		{
			MS_CompleteRingMeteorCenterWarning(mSRingMeteorRuntime);
			return;
		}
		MS_CreateRingMeteorCenterWarning(mSRingMeteorRuntime);
		if (MS_GetRingMeteorCenterLaunchDelay() <= 0f)
		{
			MS_SpawnRingMeteorCenterMeteor(mSRingMeteorRuntime);
		}
	}

	private Vector3 MS_GetRingMeteorCenterPosition()
	{
		MS_TryGetRingMeteorCenterPosition(16, Vector3.zero, 0f, out var position);
		return position;
	}

	private bool MS_TryGetRingMeteorCenterPosition(int candidateCount, Vector3 previousCenter, float minSpacing, out Vector3 position)
	{
		RoomController roomController = ((LevelMgr.Inst != null) ? LevelMgr.Inst.CurrentRoomCtrller : null);
		Vector3 vector = Tool2D.IgnoreZPoint((roomController != null) ? roomController.CenterPoint : base.transform.position);
		Vector3 vector2 = MS_GetPlayerGroundPoint();
		Vector3 direction = vector - vector2;
		float num = ((direction.sqrMagnitude > 0.0001f) ? GetDirectionAngle(direction) : UnityEngine.Random.Range(0f, 360f));
		float num2 = Mathf.Clamp(MS_RingMeteorCenterAngleRange, 0f, 90f);
		float num3 = Mathf.Max(0f, MS_RingMeteorCenterSpawnRadius);
		float num4 = minSpacing * minSpacing;
		position = vector;
		float num5 = -1f;
		for (int i = 0; i < candidateCount; i++)
		{
			Vector3 directionByAngle = GetDirectionByAngle(num + UnityEngine.Random.Range(0f - num2, num2));
			float num6 = num3;
			if (roomController != null && roomController.RoomScale.x > 0f && roomController.RoomScale.y > 0f)
			{
				float num7 = Mathf.Max(0f, roomController.RoomScale.x * 0.5f - MS_GetRingMeteorDamageRadius());
				float num8 = Mathf.Max(0f, roomController.RoomScale.y * 0.5f - MS_GetRingMeteorDamageRadius());
				if (Mathf.Abs(directionByAngle.x) > 0.0001f)
				{
					num6 = Mathf.Min(num6, num7 / Mathf.Abs(directionByAngle.x));
				}
				if (Mathf.Abs(directionByAngle.y) > 0.0001f)
				{
					num6 = Mathf.Min(num6, num8 / Mathf.Abs(directionByAngle.y));
				}
			}
			float num9 = Mathf.Sqrt(UnityEngine.Random.value) * num6;
			Vector3 vector3 = vector + directionByAngle * num9;
			if (!(minSpacing > 0f) || !((vector3 - previousCenter).sqrMagnitude < num4))
			{
				float sqrMagnitude = (vector3 - vector2).sqrMagnitude;
				if (!(sqrMagnitude <= num5))
				{
					num5 = sqrMagnitude;
					position = vector3;
				}
			}
		}
		return num5 >= 0f;
	}

	private void MS_UpdateActiveRingMeteors(float deltaTime)
	{
		for (int num = msRingMeteorCasts.Count - 1; num >= 0; num--)
		{
			MSRingMeteorRuntime mSRingMeteorRuntime = msRingMeteorCasts[num];
			mSRingMeteorRuntime.Timer += deltaTime;
			if (!mSRingMeteorRuntime.CenterWarningCompleted)
			{
				MS_UpdateRingMeteorCenterWarningTransform(mSRingMeteorRuntime);
				if (mSRingMeteorRuntime.Timer >= MS_GetRingMeteorCenterLaunchDelay())
				{
					MS_SpawnRingMeteorCenterMeteor(mSRingMeteorRuntime);
				}
				if (mSRingMeteorRuntime.Timer >= MS_GetRingMeteorWarningDuration())
				{
					MS_CompleteRingMeteorCenterWarning(mSRingMeteorRuntime);
				}
			}
			MS_UpdateRingMeteorRingWaveSchedule(mSRingMeteorRuntime);
			if (mSRingMeteorRuntime.CenterWarningCompleted && MS_AreAllRingMeteorWavesStarted(mSRingMeteorRuntime))
			{
				msRingMeteorCasts.RemoveAt(num);
			}
		}
	}

	private void MS_CreateRingMeteorCenterWarning(MSRingMeteorRuntime cast)
	{
		float duration = MS_GetRingMeteorWarningDuration();
		cast.CenterWarning = MS_CreateCircleWarning(cast.CenterPosition, MS_GetRingMeteorDamageRadius(), duration);
		MS_UpdateRingMeteorCenterWarningTransform(cast);
	}

	private void MS_UpdateRingMeteorCenterWarningTransform(MSRingMeteorRuntime cast)
	{
		if (cast.CenterWarning != null && cast.CenterWarning.gameObject.activeInHierarchy)
		{
			cast.CenterWarning.transform.position = Tool2D.IgnoreZPoint(cast.CenterPosition);
		}
		MS_UpdateMeteorGroundAlertPosition(cast.CenterGroundAlert, cast.CenterPosition);
	}

	private void MS_SpawnRingMeteorCenterMeteor(MSRingMeteorRuntime cast)
	{
		if (!cast.CenterMeteorSpawned)
		{
			cast.CenterMeteorSpawned = true;
			float fallDuration = Mathf.Max(0f, MS_GetRingMeteorWarningDuration() - cast.Timer);
			MS_SpawnRingMeteor(cast, cast.CenterPosition, fallDuration, createWarning: false);
		}
	}

	private void MS_CompleteRingMeteorCenterWarning(MSRingMeteorRuntime cast)
	{
		if (!cast.CenterWarningCompleted)
		{
			MS_SpawnRingMeteorCenterMeteor(cast);
			MS_RecycleRingMeteorCenterWarning(cast);
			cast.CenterWarningCompleted = true;
		}
	}

	private void MS_UpdateRingMeteorRingWaveSchedule(MSRingMeteorRuntime cast)
	{
		if (!MS_AreAllRingMeteorWavesStarted(cast) && (cast.CenterWarningCompleted || !(cast.Timer < MS_GetRingMeteorCenterLaunchDelay())))
		{
			float num = MS_GetRingMeteorRingWaveInterval();
			while (!MS_AreAllRingMeteorWavesStarted(cast) && (num <= 0f || cast.Timer >= num * (float)cast.StartedWaveCount))
			{
				MS_SpawnRingMeteorRingWave(cast);
			}
		}
	}

	private bool MS_AreAllRingMeteorWavesStarted(MSRingMeteorRuntime cast)
	{
		return cast.StartedWaveCount >= MS_GetRingMeteorWaveCount();
	}

	private void MS_SpawnRingMeteorRingWave(MSRingMeteorRuntime cast)
	{
		float num = MS_GetRingMeteorRingRadiusInterval() * (float)cast.StartedWaveCount;
		int num2 = MS_GetRingMeteorRingMeteorCount(num);
		float num3 = 360f / (float)num2;
		float num4 = MS_GetRingMeteorRingAngleOffset(num2, cast.StartedWaveCount);
		for (int i = 0; i < num2; i++)
		{
			Vector3 directionByAngle = GetDirectionByAngle(num4 + num3 * (float)i);
			Vector3 targetPosition = Tool2D.IgnoreZPoint(cast.CenterPosition + directionByAngle * num);
			MS_SpawnRingMeteor(cast, targetPosition, MS_GetRingMeteorWarningDuration());
		}
		cast.StartedWaveCount++;
	}

	private void MS_SpawnRingMeteor(MSRingMeteorRuntime cast, Vector3 targetPosition, float fallDuration, bool createWarning = true)
	{
		float num = MS_GetRingMeteorDamageRadius();
		if (!(num <= 0f))
		{
			MS_SpawnMeteorSpell(targetPosition, num, MS_RingMeteorDamage, MS_GetRingMeteorKnockback(), fallDuration, MS_RingMeteorFallSpeed, MS_RingMeteorExplosionScale, MS_RingMeteorVisualScale, createWarning, cast.CenterPosition, createGroundAlert: false);
		}
	}

	private float MS_GetRandomMeteorEmissionDeltaTime(float deltaTime)
	{
		float num = msSkillTimer + Mathf.Max(0f, deltaTime);
		if (MS_IsTestP2Attack())
		{
			num = Mathf.Min(num, Mathf.Max(0f, MS_SkillDuration));
		}
		float num2 = Mathf.Max(0f, Mathf.Max(msSkillTimer, msRandomMeteorResumeTime));
		deltaTime = Mathf.Max(0f, num - num2);
		float num3 = Mathf.Max(0f, MS_RandomMeteorRampUpDuration);
		if (num3 <= 0f || num2 >= num3)
		{
			return deltaTime;
		}
		float num4 = Mathf.Min(deltaTime, num3 - num2);
		float a = Mathf.Clamp01(MS_RandomMeteorBaseFrequencyRatio);
		float num5 = Mathf.Lerp(a, 1f, num2 / num3);
		float num6 = Mathf.Lerp(a, 1f, (num2 + num4) / num3);
		return num4 * (num5 + num6) * 0.5f + (deltaTime - num4);
	}

	private void MS_UpdateRandomMeteorSpawning(float deltaTime)
	{
		float num = MS_GetRandomMeteorsPerSecond();
		if (num <= 0f)
		{
			return;
		}
		msRandomMeteorSpawnAccumulator += num * deltaTime;
		int num2 = Mathf.FloorToInt(msRandomMeteorSpawnAccumulator);
		if (num2 > 0)
		{
			msRandomMeteorSpawnAccumulator -= num2;
			for (int i = 0; i < num2; i++)
			{
				MS_SpawnRandomMeteor();
			}
		}
	}

	private void MS_UpdateRandomMeteorThreatSpawning(float deltaTime)
	{
		float num = MS_GetRandomMeteorThreatInterval();
		if (!(num <= 0f))
		{
			float num2 = Mathf.Max(0f, deltaTime);
			if (GetCurrentBossState() == Boss15State.Phase2 && msSkillTimer < msRingThreatProtectionEndTime)
			{
				num2 *= Mathf.Clamp01(MS_RingThreatFrequencyRatio);
			}
			msRandomMeteorThreatTimer += num2;
			while (msRandomMeteorThreatTimer >= num)
			{
				msRandomMeteorThreatTimer -= num;
				MS_SpawnRandomMeteorThreat();
			}
		}
	}

	private void MS_SpawnRandomMeteor()
	{
		if (MS_TryGetRandomMeteorPosition(MS_GetRandomMeteorAreaCenter(), MS_GetRandomMeteorMinSpawnRadius(), MS_GetRandomMeteorSpawnRadius(), out var position))
		{
			MS_SpawnRandomMeteor(position);
		}
	}

	private void MS_SpawnRandomMeteorThreat()
	{
		Vector3 center = MS_GetPlayerGroundPoint();
		float maxRadius = MS_GetRandomMeteorThreatRadius();
		int num = Mathf.Max(0, MS_RandomMeteorThreatCount);
		for (int i = 0; i < num; i++)
		{
			if (MS_TryGetRandomMeteorPosition(center, 0f, maxRadius, out var position))
			{
				MS_SpawnRandomMeteor(position);
			}
		}
	}

	private void MS_SpawnRandomMeteor(Vector3 targetPosition)
	{
		MS_SpawnMeteorSpell(targetPosition, MS_GetRandomMeteorDamageRadius(), MS_RandomMeteorDamage, MS_RandomMeteorKnockback, MS_GetRandomMeteorFallDuration(), MS_GetRandomMeteorFallSpeed(), MS_RandomMeteorExplosionScale, MS_RandomMeteorVisualScale, createWarning: true, null, createGroundAlert: false);
		msRandomMeteorLandingReservations.Add(new MSRandomMeteorLandingReservation
		{
			Position = Tool2D.IgnoreZPoint(targetPosition),
			ReleaseTime = msSkillTimer + MS_GetRandomMeteorFallDuration() + Mathf.Max(0f, MS_RandomMeteorSpacingHoldDuration)
		});
	}

	private void MS_SpawnMeteorSpell(Vector3 targetPosition, float damageRadius, BigDouble damage, float knockback, float fallDuration, float fallSpeed, float explosionScale, float visualScale, bool createWarning = true, Vector3? sourcePosition = null, bool createGroundAlert = true)
	{
		SpellSpawnParams meteorSsp = UnitDotsSyncSystem.GetSpellPrototype(10131);
		fallDuration = Mathf.Max(0.0001f, fallDuration);
		MS_ConfigureMeteorSpell(ref meteorSsp, targetPosition, damageRadius, damage, knockback, fallDuration, fallSpeed, explosionScale, visualScale, sourcePosition);
		if (createWarning)
		{
			MS_SpawnMeteorSpellWarning(targetPosition, meteorSsp.ConfigComponentData.Radius.Calculate(), fallDuration, createGroundAlert);
		}
		UnitDotsSyncSystem.ShootSpell(meteorSsp);
	}

	private void MS_ConfigureMeteorSpell(ref SpellSpawnParams meteorSsp, Vector3 targetPosition, float damageRadius, BigDouble damage, float knockback, float fallDuration, float fallSpeed, float explosionScale, float visualScale, Vector3? sourcePosition)
	{
		targetPosition = Tool2D.IgnoreZPoint(targetPosition);
		fallDuration = Mathf.Max(0.0001f, fallDuration);
		fallSpeed = Mathf.Max(0.0001f, fallSpeed);
		float num = fallSpeed * fallDuration;
		Vector3 vector;
		float num2;
		Vector3 vector3;
		if (sourcePosition.HasValue)
		{
			vector = Tool2D.IgnoreZPoint(sourcePosition.Value);
			Vector3 vector2 = targetPosition - vector;
			num2 = vector2.magnitude;
			vector3 = ((num2 > 0.0001f) ? (vector2 / num2) : Vector3.up);
		}
		else
		{
			vector3 = MS_GetMeteorSpellFallDirection();
			num2 = Mathf.Max(0f, 2f);
			vector = targetPosition - vector3 * num2;
		}
		if (fallDuration <= 0.0001f)
		{
			vector = targetPosition;
			num2 = 0f;
		}
		float speed = num2 / fallDuration;
		vector.z = 0f - num;
		meteorSsp.ConfigComponentData.ColorType = SpellColorType.Monster;
		meteorSsp.ConfigComponentData.ShooterType = UnitType.Monster;
		meteorSsp.ConfigComponentData.Radius = new RadiusAttributeValue(Mathf.Max(0f, damageRadius));
		meteorSsp.MeteorExplosionSizeRatio = Mathf.Max(0.01f, explosionScale);
		meteorSsp.DisableResize = false;
		meteorSsp.ForceScale = Mathf.Max(0.01f, visualScale);
		meteorSsp.ConfigComponentData.Damage = new DamageAttributeValue(BigDouble.Max(0.0, damage));
		meteorSsp.ConfigComponentData.Knockback = Mathf.Max(0f, knockback);
		meteorSsp.MovementComponentData.Type = SpellSpecialMovementType.Normal;
		meteorSsp.MovementComponentData.IsFallSpell = true;
		meteorSsp.MovementComponentData.IsFallRebounded = false;
		meteorSsp.MovementComponentData.Direction = new float3(vector3.x, vector3.y, 0f);
		meteorSsp.MovementComponentData.FallTargetPosition = new float3(targetPosition.x, targetPosition.y, 0f);
		meteorSsp.MovementComponentData.Speed = speed;
		meteorSsp.MovementComponentData.OriginalSpellHorizontalSpeed = fallSpeed;
		meteorSsp.MovementComponentData.CurrentFallSpeed = fallSpeed;
		meteorSsp.MovementComponentData.Gravity = 0f;
		meteorSsp.SpawnPosition = new float3(vector.x, vector.y, vector.z);
		meteorSsp.SourceShootDir = new float2(vector3.x, vector3.y);
		meteorSsp.SourceShootTargetPosition = new float2(targetPosition.x, targetPosition.y);
		AttributeValue duration = meteorSsp.ConfigComponentData.Duration;
		duration.Base = Mathf.Max(duration.Base, fallDuration + 1f);
		meteorSsp.ConfigComponentData.Duration = duration;
		Entity entity = ((myPpt != null) ? myPpt.myEntity : Entity.Null);
		meteorSsp.SetShooter(entity, entity);
	}

	private void MS_SpawnMeteorSpellWarning(Vector3 position, float damageRadius, float warningDuration, bool createGroundAlert)
	{
		if (!(damageRadius <= 0f) && !(warningDuration <= 0f))
		{
			WarningArea warning = MS_CreateCircleWarning(position, damageRadius, warningDuration);
			GameObject groundAlert = (createGroundAlert ? MS_CreateMeteorGroundAlert(position, damageRadius) : null);
			msActiveMeteors.Add(new MSMeteorRuntime
			{
				Warning = warning,
				GroundAlert = groundAlert,
				WarningDuration = warningDuration
			});
		}
	}

	private bool MS_TryGetRandomMeteorPosition(Vector3 center, float minRadius, float maxRadius, out Vector3 position)
	{
		center = Tool2D.IgnoreZPoint(center);
		maxRadius = Mathf.Max(0f, maxRadius);
		minRadius = Mathf.Clamp(minRadius, 0f, maxRadius);
		float num = Mathf.Max(0f, MS_RandomMeteorMinSpacing);
		float num2 = num * num;
		float num3 = -1f;
		position = center;
		for (int i = 0; i < 32; i++)
		{
			float num4 = Mathf.Sqrt(Mathf.Lerp(minRadius * minRadius, maxRadius * maxRadius, UnityEngine.Random.value));
			float f = UnityEngine.Random.Range(0f, MathF.PI * 2f);
			Vector3 vector = center + new Vector3(Mathf.Cos(f), Mathf.Sin(f), 0f) * num4;
			if (num <= 0f || msRandomMeteorLandingReservations.Count == 0)
			{
				position = vector;
				return true;
			}
			float num5 = float.PositiveInfinity;
			foreach (MSRandomMeteorLandingReservation msRandomMeteorLandingReservation in msRandomMeteorLandingReservations)
			{
				num5 = Mathf.Min(num5, (vector - msRandomMeteorLandingReservation.Position).sqrMagnitude);
			}
			if (!(num5 < num2) && !(num5 <= num3))
			{
				num3 = num5;
				position = vector;
			}
		}
		return num3 >= 0f;
	}

	private void MS_ReleaseExpiredRandomMeteorPositions()
	{
		for (int num = msRandomMeteorLandingReservations.Count - 1; num >= 0; num--)
		{
			if (msRandomMeteorLandingReservations[num].ReleaseTime <= msSkillTimer)
			{
				msRandomMeteorLandingReservations.RemoveAt(num);
			}
		}
	}

	private Vector3 MS_GetRandomMeteorAreaCenter()
	{
		return MS_GetPlayerGroundPoint();
	}

	private Vector3 MS_GetMeteorSpellFallDirection()
	{
		return GetSafeDirection(GetDirectionByAngle(UnityEngine.Random.Range(0f, 360f)));
	}

	private void MS_EndMeteorStrike()
	{
		msStage = Boss15MSStage.ReturningWand;
		msWandStageTimer = 0f;
		boss15Wand?.StopWandChargeParticle(clear: true);
		if (boss15Wand != null)
		{
			msWandMotionStartPosition = boss15Wand.transform.position;
			msWandMotionStartRotation = boss15Wand.transform.rotation;
		}
		MS_UpdateWandReturn(0f);
	}

	private WarningArea MS_CreateCircleWarning(Vector3 position, float radius, float duration)
	{
		if (ObjPoolMgr.Inst == null)
		{
			return null;
		}
		GameObject gO = ObjPoolMgr.Inst.GetGO(MS_GetWarningAreaPath(), Tool2D.IgnoreZPoint(position));
		if (gO == null)
		{
			return null;
		}
		WarningArea component = gO.GetComponent<WarningArea>();
		if (component == null)
		{
			ObjPoolMgr.Inst.RecycleGO(gO);
			return null;
		}
		component.Initialize(radius, duration);
		return component;
	}

	private void MS_UpdateActiveMeteors(float deltaTime)
	{
		if (msActiveMeteors.Count <= 0)
		{
			return;
		}
		for (int num = msActiveMeteors.Count - 1; num >= 0; num--)
		{
			MSMeteorRuntime mSMeteorRuntime = msActiveMeteors[num];
			if (mSMeteorRuntime == null)
			{
				msActiveMeteors.RemoveAt(num);
			}
			else
			{
				mSMeteorRuntime.Timer += deltaTime;
				if (!(mSMeteorRuntime.Timer < mSMeteorRuntime.WarningDuration))
				{
					MS_RecycleMeteorRuntime(mSMeteorRuntime);
					msActiveMeteors.RemoveAt(num);
				}
			}
		}
	}

	private GameObject MS_CreateMeteorGroundAlert(Vector3 position, float radius)
	{
		if (ObjPoolMgr.Inst == null || radius <= 0f)
		{
			return null;
		}
		float num = Mathf.Max(0.0001f, radius * 2f / 2f);
		return ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss15_Meteor_GroundAlert", Tool2D.IgnoreZPoint(position), Quaternion.identity, Vector3.one * num);
	}

	private void MS_UpdateMeteorGroundAlertPosition(GameObject groundAlert, Vector3 position)
	{
		if (!(groundAlert == null) && groundAlert.activeSelf)
		{
			groundAlert.transform.position = Tool2D.IgnoreZPoint(position);
		}
	}

	private void MS_ResetRuntimeState()
	{
		if (msStage != 0)
		{
			boss15Wand?.StopWandChargeParticle(clear: true);
		}
		msStage = Boss15MSStage.None;
		msWandStageTimer = 0f;
		msWandMotionStartPosition = Vector3.zero;
		msWandMotionStartRotation = Quaternion.identity;
		msWandRaisedPositionOffset = Vector3.zero;
		MS_RecycleAllMeteorWarnings();
		foreach (MSRingMeteorRuntime msRingMeteorCast in msRingMeteorCasts)
		{
			MS_RecycleRingMeteorCenterWarning(msRingMeteorCast);
		}
		msRingMeteorCasts.Clear();
		msSkillTimer = 0f;
		msRingMeteorRepeatCount = 0;
		msTestP2ScheduledCount = 0;
		msTestP2HasPreviousCenter = false;
		msTestP2PreviousCenter = Vector3.zero;
		msRandomMeteorResumeTime = 0f;
		msRandomMeteorSpawnAccumulator = 0f;
		msRandomMeteorThreatTimer = 0f;
		msRingThreatProtectionEndTime = 0f;
		msRandomMeteorLandingReservations.Clear();
	}

	private void MS_RecycleAllMeteorWarnings()
	{
		for (int num = msActiveMeteors.Count - 1; num >= 0; num--)
		{
			MSMeteorRuntime mSMeteorRuntime = msActiveMeteors[num];
			if (mSMeteorRuntime != null)
			{
				MS_RecycleMeteorRuntime(mSMeteorRuntime);
			}
		}
		msActiveMeteors.Clear();
	}

	private void MS_RecycleRingMeteorCenterWarning(MSRingMeteorRuntime cast)
	{
		MS_RecycleMeteorWarning(cast.CenterWarning);
		cast.CenterWarning = null;
		MS_RecycleMeteorGroundAlert(cast.CenterGroundAlert);
		cast.CenterGroundAlert = null;
	}

	private void MS_RecycleMeteorRuntime(MSMeteorRuntime meteor)
	{
		if (meteor != null)
		{
			MS_RecycleMeteorWarning(meteor.Warning);
			MS_RecycleMeteorGroundAlert(meteor.GroundAlert);
			meteor.Warning = null;
			meteor.GroundAlert = null;
		}
	}

	private void MS_RecycleMeteorGroundAlert(GameObject groundAlert)
	{
		if (!(groundAlert == null))
		{
			if (ObjPoolMgr.Inst != null && groundAlert.activeInHierarchy)
			{
				ObjPoolMgr.Inst.RecycleGO(groundAlert);
			}
			else if (ObjPoolMgr.Inst == null)
			{
				groundAlert.SetActive(value: false);
			}
		}
	}

	private void MS_RecycleMeteorWarning(WarningArea warning)
	{
		if (!(warning == null))
		{
			if (ObjPoolMgr.Inst != null && warning.gameObject.activeInHierarchy)
			{
				ObjPoolMgr.Inst.RecycleGO(warning.gameObject);
			}
			else if (ObjPoolMgr.Inst == null)
			{
				warning.gameObject.SetActive(value: false);
			}
		}
	}

	private void MS_DrawSpawnAreaGizmos()
	{
		if (!Application.isPlaying || currentSkill != Boss15Skills.MeteorStrike)
		{
			return;
		}
		if (msSkillTimer < MS_GetSkillDuration())
		{
			MS_DrawRandomMeteorSpawnGizmos();
		}
		foreach (MSRingMeteorRuntime msRingMeteorCast in msRingMeteorCasts)
		{
			MS_DrawRingMeteorRingGizmos(msRingMeteorCast);
		}
	}

	private void MS_DrawRingMeteorRingGizmos(MSRingMeteorRuntime cast)
	{
		Color color = Gizmos.color;
		Gizmos.color = new Color(1f, 0.45f, 0.05f, 0.85f);
		Gizmos.DrawWireSphere(Tool2D.IgnoreZPoint(cast.CenterPosition), MS_GetRingMeteorDamageRadius());
		float num = MS_GetRingMeteorRingRadiusInterval();
		int num2 = MS_GetRingMeteorWaveCount();
		for (int i = 1; i < num2; i++)
		{
			Gizmos.color = new Color(1f, 0.75f, 0.05f, 0.2f);
			Gizmos.DrawWireSphere(Tool2D.IgnoreZPoint(cast.CenterPosition), num * (float)i);
		}
		Gizmos.color = color;
	}

	private void MS_DrawRandomMeteorSpawnGizmos()
	{
		Color color = Gizmos.color;
		Vector3 center = MS_GetRandomMeteorAreaCenter();
		float radius = MS_GetRandomMeteorSpawnRadius();
		Gizmos.color = new Color(1f, 0.75f, 0.05f, 0.95f);
		Gizmos.DrawWireSphere(center, radius);
		Gizmos.color = new Color(1f, 0.45f, 0.05f, 0.95f);
		Gizmos.DrawWireSphere(center, MS_GetRandomMeteorMinSpawnRadius());
		Gizmos.color = new Color(0.2f, 0.8f, 1f, 0.9f);
		Gizmos.DrawWireSphere(center, 0.25f);
		if (MS_GetRandomMeteorThreatInterval() > 0f && MS_RandomMeteorThreatCount > 0 && MS_GetRandomMeteorThreatRadius() > 0f)
		{
			Gizmos.color = new Color(1f, 0.2f, 0.05f, 0.9f);
			Gizmos.DrawWireSphere(MS_GetPlayerGroundPoint(), MS_GetRandomMeteorThreatRadius());
		}
		Gizmos.color = color;
	}

	private string MS_GetWarningAreaPath()
	{
		return "Prefabs/Mixed/WarningArea_Circle" + (GameMgr.IsHarmony_Static ? " Purple" : "");
	}

	private Vector3 MS_GetPlayerGroundPoint()
	{
		if (!(PlayerMgr.Inst != null))
		{
			return Tool2D.IgnoreZPoint(base.transform.position);
		}
		return Tool2D.IgnoreZPoint(PlayerMgr.Inst.PlayerPoint);
	}

	private float MS_GetSkillDuration()
	{
		return Mathf.Max(0f, MS_SkillDuration) + (MS_IsTestP2Attack() ? Mathf.Max(0f, MS_TestP2ExtraDuration) : 0f);
	}

	private float MS_GetRingMeteorFirstDelay()
	{
		return Mathf.Max(0f, MS_RingMeteorFirstDelay);
	}

	private float MS_GetRingMeteorRepeatInterval()
	{
		return Mathf.Max(0f, MS_RingMeteorRepeatInterval);
	}

	private int MS_GetRingMeteorWaveCount()
	{
		return Mathf.Max(1, MS_RingMeteorWaveCount);
	}

	private float MS_GetRingMeteorCenterLaunchDelay()
	{
		return Mathf.Max(0f, MS_RingMeteorCenterLaunchDelay);
	}

	private float MS_GetRingMeteorWarningDuration()
	{
		return Mathf.Max(0f, MS_RingMeteorWarningDuration);
	}

	private float MS_GetRingMeteorDamageRadius()
	{
		return Mathf.Max(0f, MS_RingMeteorDamageRadius);
	}

	private float MS_GetRingMeteorKnockback()
	{
		return Mathf.Max(0f, MS_RingMeteorKnockback);
	}

	private float MS_GetRingMeteorRingRadiusInterval()
	{
		return Mathf.Max(0f, MS_RingMeteorRingRadiusInterval);
	}

	private float MS_GetRingMeteorCircumferenceSpacing()
	{
		return Mathf.Max(0.01f, MS_RingMeteorCircumferenceSpacing);
	}

	private float MS_GetRingMeteorRingWaveInterval()
	{
		return Mathf.Max(0f, MS_RingMeteorRingWaveInterval);
	}

	private float MS_GetRandomMeteorsPerSecond()
	{
		return Mathf.Max(0f, (GetCurrentBossState() == Boss15State.Phase2) ? MS_P2RandomMeteorsPerSecond : MS_P1RandomMeteorsPerSecond);
	}

	private float MS_GetRandomMeteorSpawnRadius()
	{
		return Mathf.Max(0f, MS_RandomMeteorSpawnRadius);
	}

	private float MS_GetRandomMeteorMinSpawnRadius()
	{
		return Mathf.Clamp(MS_RandomMeteorMinSpawnRadius, 0f, MS_GetRandomMeteorSpawnRadius());
	}

	private float MS_GetRandomMeteorDamageRadius()
	{
		return Mathf.Max(0f, MS_RandomMeteorDamageRadius);
	}

	private float MS_GetRandomMeteorThreatInterval()
	{
		return Mathf.Max(0f, (GetCurrentBossState() == Boss15State.Phase2) ? MS_P2RandomMeteorThreatInterval : MS_P1RandomMeteorThreatInterval);
	}

	private float MS_GetRandomMeteorThreatRadius()
	{
		return Mathf.Max(0f, MS_RandomMeteorThreatRadius);
	}

	private float MS_GetRandomMeteorFallDuration()
	{
		return Mathf.Max(0.0001f, MS_RandomMeteorFallDuration);
	}

	private float MS_GetRandomMeteorFallSpeed()
	{
		return Mathf.Max(0.0001f, MS_RandomMeteorFallSpeed);
	}

	private int MS_GetRingMeteorRingMeteorCount(float ringRadius)
	{
		float num = Mathf.Max(0f, ringRadius) * MathF.PI * 2f;
		if (num <= 0f)
		{
			return 1;
		}
		return Mathf.Max(1, Mathf.CeilToInt(num / MS_GetRingMeteorCircumferenceSpacing()));
	}

	private float MS_GetRingMeteorRingAngleOffset(int meteorCount, int ringIndex)
	{
		if (meteorCount <= 0)
		{
			return 0f;
		}
		if (ringIndex % 2 != 0)
		{
			return 180f / (float)meteorCount;
		}
		return 0f;
	}

	private float MS_GetAfterLastWaveEndDelay()
	{
		return Mathf.Max(0f, MS_AfterLastWaveEndDelay);
	}

	private void P1End_BeginPresentation()
	{
		P1End_ResetPresentation();
		P1End_PreloadSound("SE_Boss15SwitchPhaseRotateWand");
		P1End_PreloadSound("SE_Boss15SwitchPhaseChargeStart");
		P1End_PreloadSound("SE_Boss15SwitchPhaseCharge");
		P1End_PreloadSound("SE_Boss15SwitchPhaseShockWave");
		Boss15_CacheHandPose();
		p1EndWandStartPosition = ((boss15Wand != null) ? boss15Wand.transform.position : base.transform.position);
		p1EndWandStartRotation = ((boss15Wand != null) ? boss15Wand.transform.rotation : Quaternion.identity);
		p1EndHandStartOffset = ((HandTransform != null) ? (HandTransform.position - base.transform.position) : Vector3.zero);
		p1EndHandStartUp = ((HandTransform != null) ? (Quaternion.Euler(0f, 0f, 0f - HandGripAngleOffset) * HandTransform.TransformVector(Vector3.up).normalized) : Vector3.up);
		p1EndSubHandStartOffset = ((SubHandTransform != null) ? (SubHandTransform.position - base.transform.position) : Vector3.zero);
		p1EndSubHandStartUp = ((SubHandTransform != null) ? (Quaternion.Euler(0f, 0f, 0f - SubHandGripAngleOffset) * SubHandTransform.TransformVector(Vector3.up).normalized) : Vector3.up);
		StopCurrentBossSkillForPhaseSwitch();
		MoveEnterPhase(Boss15MoveState.CustomMotion);
		SetBossMove(Vector3.zero, instantMove: true);
		SetBossFacingLock(isLock: true);
		Boss15_EnterWandSkillControlledState();
		boss15Wand?.ClearSkillVisualsForPhaseTransition();
		boss15Wand?.SetCrystalLightParticlePlaying(playing: false);
		if (boss15Wand != null)
		{
			boss15Wand.transform.localScale = Vector3.one;
			boss15Wand.transform.SetPositionAndRotation(p1EndWandStartPosition, p1EndWandStartRotation);
		}
		p1EndPresentationActive = true;
		Boss15_SetHandFireVisible(visible: false);
		P1End_PrepareTimeline();
		Boss15_BeginPhaseBodySpine();
		p1EndBossStartPosition = P1End_ClampBossPositionToRoom(base.transform.position);
		base.transform.position = p1EndBossStartPosition;
		SyncDotsPositionSafe();
		Vector3 safeDirection = GetSafeDirection(-GetToPlayerDirection());
		p1EndBossTargetPosition = P1End_ClampBossPositionToRoom(p1EndBossStartPosition + safeDirection * Mathf.Max(0f, P1EndBossKnockbackDistance));
		Vector3 vector = Tool2D.IgnoreZPoint(p1EndBossTargetPosition - p1EndBossStartPosition);
		p1EndKnockbackDirection = ((vector.sqrMagnitude > 0.0001f) ? vector.normalized : safeDirection);
		p1EndWandDropDirection = -p1EndKnockbackDirection;
		float num = ((Mathf.Abs(p1EndKnockbackDirection.x) > 0.0001f) ? p1EndKnockbackDirection.x : safeDirection.x);
		if (Mathf.Abs(num) <= 0.0001f)
		{
			num = (isFaceRight ? (-1f) : 1f);
		}
		SetBossFaceDirection(new Vector3(0f - Mathf.Sign(num), 0f, 0f), lockFacing: true, instantFlip: true);
		p1EndWandGroundClipPoint = P1End_SelectWandGroundPoint();
		float num2 = p1EndWandGroundClipPoint.x - p1EndWandStartPosition.x;
		if (Mathf.Abs(num2) <= 0.0001f)
		{
			num2 = 0f - num;
		}
		p1EndSpinSign = ((num2 < 0f) ? 1f : (-1f));
		float num3 = p1EndSpinSign * Mathf.Clamp(P1EndWandGroundLeanAngle, 0f, 60f);
		p1EndWandGroundRotation = Quaternion.Euler(0f, 0f, num3);
		p1EndGroundRockAngle = Mathf.Min(Mathf.Max(0f, P1EndWandGroundRockAngle), Mathf.Abs(num3));
		float num4 = (Mathf.DeltaAngle(p1EndWandStartRotation.eulerAngles.z, num3) + p1EndSpinSign * (720f + p1EndGroundRockAngle)) / (p1EndDropDuration + p1EndGroundBrakeDuration / 3f);
		p1EndWandDropAngle = num4 * p1EndDropDuration;
		p1EndGroundBrakeAngle = num4 * p1EndGroundBrakeDuration / 3f;
		p1EndWandContactRotation = Quaternion.AngleAxis(p1EndSpinSign * p1EndGroundRockAngle - p1EndGroundBrakeAngle, Vector3.forward) * p1EndWandGroundRotation;
		P1End_PrepareRecallPath();
		P1End_StartWeakParticles();
		P1EndParticle?.Play(withChildren: true);
		SEMgr.Inst?.PlaySE("SE_Boss15P1End");
	}

	private static void P1End_PreloadSound(string soundName)
	{
		AudioClip audioClip = ABResources.LoadAsset<AudioClip>("Sounds/" + soundName);
		if (audioClip != null && audioClip.loadState == AudioDataLoadState.Unloaded)
		{
			audioClip.LoadAudioData();
		}
	}

	private void P1End_PrepareTimeline()
	{
		p1EndDropDuration = Mathf.Max(0.01f, P1EndWandDropDuration);
		p1EndGroundBrakeDuration = Mathf.Max(0.01f, P1EndWandGroundBrakeDuration);
		p1EndPullOutDuration = Mathf.Max(0.01f, P1EndWandPullOutDuration);
		p1EndHandRaiseDuration = Mathf.Max(0.01f, P1EndHandRaiseDuration);
		p1EndFlyPastBrakeDuration = Mathf.Max(0.01f, P1EndWandFlyPastBrakeDuration);
		p1EndPreCatchSlowDuration = Mathf.Max(0f, P1EndWandPreCatchSlowDuration);
		p1EndFinalReturnDuration = Mathf.Max(0.01f, P1EndWandFinalReturnDuration);
		p1EndFlyPastDuration = Mathf.Max(0.01f, P1EndWandReturnDuration - p1EndFlyPastBrakeDuration - p1EndPreCatchSlowDuration - p1EndFinalReturnDuration);
		p1EndReturnDuration = p1EndFlyPastDuration + p1EndFlyPastBrakeDuration + p1EndPreCatchSlowDuration + p1EndFinalReturnDuration;
		p1EndRestDuration = Mathf.Max(0.01f, P1EndWandCatchRestDuration);
		p1EndCatchBrakeDuration = Mathf.Max(0.01f, P1EndWandCatchBrakeDuration);
		p1EndRecoveryDuration = Mathf.Max(0f, P1ToP2Duration);
		float num = p1EndPullOutDuration + Mathf.Max(0f, P1EndWandHoverDuration) + p1EndReturnDuration;
		float num2 = p1EndDropDuration + Mathf.Max(0f, P1EndBeforeRecoverDelay);
		float num3 = Mathf.Max(0f, P1EndWandCatchParticleTime);
		p1EndCatchTime = num2 + Mathf.Max(num3, Mathf.Max(num, p1EndHandRaiseDuration));
		p1EndRecoveryStart = p1EndCatchTime - num3;
		p1EndRecoveryEnd = p1EndRecoveryStart + p1EndRecoveryDuration;
		p1EndLiftStart = p1EndCatchTime - num;
		p1EndHoverStart = p1EndLiftStart + p1EndPullOutDuration;
		p1EndReturnStart = p1EndCatchTime - p1EndReturnDuration;
		p1EndHandRaiseStart = p1EndCatchTime - p1EndHandRaiseDuration;
		p1EndRestStart = p1EndCatchTime + p1EndCatchBrakeDuration + Mathf.Max(0f, P1EndWandCatchRecoilHoldDuration);
	}

	private Vector3 P1End_SelectWandGroundPoint()
	{
		float num = Mathf.Max(0f, Mathf.Min(P1EndWandGroundDistanceRange.x, P1EndWandGroundDistanceRange.y));
		float num2 = Mathf.Max(num, Mathf.Max(P1EndWandGroundDistanceRange.x, P1EndWandGroundDistanceRange.y));
		float num3 = Mathf.Atan2(p1EndWandDropDirection.y, p1EndWandDropDirection.x);
		float num4 = Mathf.Clamp(P1EndWandGroundSectorHalfAngle, 0f, 85f) * (MathF.PI / 180f);
		Vector3 result = P1End_ClampPointToRoom(p1EndBossStartPosition);
		float num5 = 0f;
		for (int i = 0; i < 32; i++)
		{
			float f = num3 + UnityEngine.Random.Range(0f - num4, num4);
			float num6 = Mathf.Sqrt(UnityEngine.Random.Range(num * num, num2 * num2));
			Vector3 vector = P1End_ClampPointToRoom(p1EndBossStartPosition + new Vector3(Mathf.Cos(f), Mathf.Sin(f), 0f) * num6);
			Vector3 lhs = Tool2D.IgnoreZPoint(vector - p1EndBossStartPosition);
			if (!(Vector3.Dot(lhs, p1EndWandDropDirection) < -0.0001f) && !(lhs.x * p1EndWandDropDirection.x < -0.0001f))
			{
				float magnitude = lhs.magnitude;
				if (magnitude > num5)
				{
					result = vector;
					num5 = magnitude;
				}
				if (magnitude >= num)
				{
					break;
				}
			}
		}
		result.z = 0f;
		return result;
	}

	private void P1End_CacheBossRoomBounds()
	{
		Bounds bounds = base.CC_Self.bounds;
		p1EndBossBoundsOffset = bounds.center - base.transform.position;
		p1EndBossBoundsExtents = bounds.extents;
	}

	private Vector3 P1End_ClampBossPositionToRoom(Vector3 point)
	{
		return P1End_ClampPointToRoom(point + p1EndBossBoundsOffset, p1EndBossBoundsExtents) - p1EndBossBoundsOffset;
	}

	private Vector3 P1End_ClampPointToRoom(Vector3 point, Vector3 bodyExtents = default(Vector3))
	{
		RoomController roomController = ((LevelMgr.Inst != null) ? LevelMgr.Inst.CurrentRoomCtrller : null);
		if (roomController == null || roomController.RoomScale.x <= 0f || roomController.RoomScale.y <= 0f)
		{
			return point;
		}
		float num = Mathf.Max(0f, roomController.RoomScale.x * 0.5f - Mathf.Max(0f, P1EndRoomPadding) - bodyExtents.x);
		float num2 = Mathf.Max(0f, roomController.RoomScale.y * 0.5f - Mathf.Max(0f, P1EndRoomPadding) - bodyExtents.y);
		point.x = Mathf.Clamp(point.x, roomController.CenterPoint.x - num, roomController.CenterPoint.x + num);
		point.y = Mathf.Clamp(point.y, roomController.CenterPoint.y - num2, roomController.CenterPoint.y + num2);
		return point;
	}

	private Vector3 P1End_GetInsertedWandPosition(Quaternion rotation, float depth)
	{
		Vector3 vector = p1EndWandGroundClipPoint;
		vector.z = P1EndWandGroundZ;
		if (boss15Wand == null)
		{
			return vector;
		}
		Vector3 wandLowerEndForRootPose = boss15Wand.GetWandLowerEndForRootPose(vector, rotation);
		Vector3 vector2 = p1EndWandGroundClipPoint - rotation * Vector3.up * Mathf.Max(0f, depth);
		return vector + new Vector3(vector2.x - wandLowerEndForRootPose.x, vector2.y - wandLowerEndForRootPose.y, 0f);
	}

	private void P1End_SetWandPose(Vector3 position, Quaternion rotation, bool clip = false, float groundDepthWeight = 0f)
	{
		if (!(boss15Wand == null))
		{
			boss15Wand.transform.SetPositionAndRotation(position, rotation);
			Vector3 groundPoint = p1EndWandGroundClipPoint;
			groundPoint.z = P1EndWandGroundZ;
			boss15Wand.SetGroundDepthReference(groundPoint, groundDepthWeight);
			boss15Wand.SetWandWorldClip(clip, p1EndWandGroundClipPoint, Vector3.up);
			boss15Wand.SyncBladeMotionVisuals();
		}
	}

	private void P1End_ApplyWandDrop(float progress)
	{
		float num = Mathf.Clamp01(progress);
		Vector3 b = P1End_GetInsertedWandPosition(p1EndWandContactRotation, 0f);
		Vector3 position = Vector3.Lerp(p1EndWandStartPosition, b, num) + Vector3.up * (Mathf.Sin(num * MathF.PI) * Mathf.Max(0f, P1EndWandDropArcHeight));
		Quaternion rotation = Quaternion.AngleAxis(p1EndWandDropAngle * num, Vector3.forward) * p1EndWandStartRotation;
		P1End_SetWandPose(position, rotation, num >= 1f, SBS_EaseInOut(num));
	}

	private void P1End_GetGroundWandPose(float elapsed, out Vector3 position, out Quaternion rotation)
	{
		if (elapsed < p1EndGroundBrakeDuration)
		{
			float num = SBS_EaseOutCubic(Mathf.Clamp01(elapsed / p1EndGroundBrakeDuration));
			rotation = Quaternion.AngleAxis(p1EndGroundBrakeAngle * num, Vector3.forward) * p1EndWandContactRotation;
			position = P1End_GetInsertedWandPosition(rotation, Mathf.Max(0f, P1EndWandInsertDepth) * num);
		}
		else
		{
			float num2 = Mathf.Clamp01((elapsed - p1EndGroundBrakeDuration) / Mathf.Max(0.01f, P1EndWandGroundSettleDuration - p1EndGroundBrakeDuration));
			float num3 = Mathf.Sin(num2 * MathF.PI * 4f);
			float num4 = 1f - SBS_EaseInOut(num2);
			rotation = Quaternion.AngleAxis(p1EndSpinSign * Mathf.Cos(num2 * MathF.PI * 4f) * num4 * p1EndGroundRockAngle, Vector3.forward) * p1EndWandGroundRotation;
			position = P1End_GetInsertedWandPosition(rotation, Mathf.Max(0f, P1EndWandInsertDepth - num3 * num3 * num4 * Mathf.Max(0f, P1EndWandGroundBounceHeight)));
		}
	}

	private Vector3 P1End_GetRootAtGrip(Vector3 root, Quaternion rotation, Vector3 targetGrip)
	{
		if (boss15Wand == null || boss15Wand.HandTransformPos == null)
		{
			return root;
		}
		Vector3 visualAnchorPositionForRootPose = boss15Wand.GetVisualAnchorPositionForRootPose(boss15Wand.HandTransformPos, root, rotation);
		return root + new Vector3(targetGrip.x - visualAnchorPositionForRootPose.x, targetGrip.y - visualAnchorPositionForRootPose.y, 0f);
	}

	private void P1End_PrepareRecallPath()
	{
		P1End_GetGroundWandPose(p1EndLiftStart - p1EndDropDuration, out p1EndWandLiftStartPosition, out p1EndWandLiftStartRotation);
		p1EndWandPullOutPosition = p1EndWandLiftStartPosition + p1EndWandLiftStartRotation * Vector3.up * (Mathf.Max(0f, P1EndWandInsertDepth) + 0.12f);
		p1EndWandHoverPosition = p1EndWandPullOutPosition + Vector3.up * Mathf.Max(0f, P1EndWandHoverHeight);
		Vector3 vector = ((HandWandTransform != null) ? (Boss15_GetWandRestPosition() + p1EndBossTargetPosition - p1EndBossStartPosition) : p1EndBossTargetPosition);
		Quaternion rootRotation = ((HandWandTransform != null) ? HandWandTransform.rotation : Quaternion.identity);
		p1EndWandCatchRotation = Quaternion.Euler(0f, 0f, (isFaceRight ? (-1f) : 1f) * (90f - Mathf.Clamp(P1EndWandCatchAngleAboveHorizontal, -3f, 3f)));
		Vector3 vector2 = ((boss15Wand != null) ? boss15Wand.GetVisualAnchorPositionForRootPose(boss15Wand.HandTransformPos, vector, rootRotation) : vector) + Vector3.up * Mathf.Max(0f, P1EndWandCatchRaiseHeight);
		p1EndWandCatchPosition = P1End_GetRootAtGrip(vector + Vector3.up * Mathf.Max(0f, P1EndWandCatchRaiseHeight), p1EndWandCatchRotation, vector2);
		p1EndWandCatchGripPosition = ((boss15Wand != null) ? boss15Wand.GetVisualAnchorPositionForRootPose(boss15Wand.HandTransformPos, p1EndWandCatchPosition, p1EndWandCatchRotation) : vector2);
		Vector3 vector3 = -(p1EndWandCatchRotation * Vector3.up);
		p1EndWandFlyPastPosition = p1EndWandCatchPosition + vector3 * Mathf.Max(0.1f, P1EndWandFlyPastDistance) - Vector3.up * Mathf.Max(0f, P1EndWandFlyPastDropHeight);
		p1EndReturnAngle = Mathf.DeltaAngle(p1EndWandLiftStartRotation.eulerAngles.z, p1EndWandCatchRotation.eulerAngles.z) + p1EndSpinSign * 360f * Mathf.Ceil(Mathf.Max(0f, P1EndWandReturnSpinCircleCount));
		Vector3 vector4 = p1EndWandCatchPosition - p1EndWandFlyPastPosition;
		float magnitude = vector4.magnitude;
		p1EndCatchRecoilDirection = vector4.normalized;
		float num = 3f * Mathf.Max(0f, P1EndWandCatchRecoilDistance) / p1EndCatchBrakeDuration;
		p1EndFinalArrivalSlope = ((magnitude > 0.0001f) ? Mathf.Clamp(num * p1EndFinalReturnDuration / magnitude, 0f, 3f) : 0f);
		p1EndCatchRecoilDistance = p1EndFinalArrivalSlope * magnitude / p1EndFinalReturnDuration * p1EndCatchBrakeDuration / 3f;
		p1EndCatchRecoilAngle = Mathf.Sign((p1EndWandCatchRotation * Vector3.up).x) * Mathf.Clamp(P1EndWandCatchRecoilAngle, 45f, 85f);
	}

	private void P1End_ApplyWandLift(float progress)
	{
		float num = SBS_EaseInOut(Mathf.Clamp01(progress));
		P1End_SetWandPose(Vector3.Lerp(p1EndWandLiftStartPosition, p1EndWandHoverPosition, num), p1EndWandLiftStartRotation, clip: true, 1f - num);
	}

	private void P1End_GetFlyPastProgress(float elapsed, out float positionProgress, out float rotationProgress)
	{
		float num = Mathf.Clamp(elapsed, 0f, p1EndFlyPastDuration) / p1EndFlyPastDuration;
		float num2 = Mathf.Clamp(P1EndWandFlyPastStartSpeedMultiplier, 1f, 6f) - 1f;
		float num3 = p1EndFlyPastDuration * (num + num2 * SBS_EaseOutCubic(num) / 3f);
		float num4 = p1EndFlyPastDuration * (1f + num2 / 3f);
		float num5 = Mathf.Clamp01((elapsed - p1EndFlyPastDuration) / p1EndFlyPastBrakeDuration);
		float progress = ((p1EndPreCatchSlowDuration <= 0f) ? 1f : Mathf.Clamp01((elapsed - p1EndFlyPastDuration - p1EndFlyPastBrakeDuration) / p1EndPreCatchSlowDuration));
		float num6 = Mathf.Clamp(P1EndWandFlyPastMinSpeedRatio, 0.01f, 0.3f);
		float num7 = num3 + p1EndFlyPastBrakeDuration * (num6 * num5 + (1f - num6) * SBS_EaseOutCubic(num5) / 3f) + p1EndPreCatchSlowDuration * num6 * SBS_EaseOutCubic(progress) / 3f;
		float num8 = num4 + p1EndFlyPastBrakeDuration * (num6 + (1f - num6) / 3f) + p1EndPreCatchSlowDuration * num6 / 3f;
		positionProgress = Mathf.Clamp01(num7 / num8);
		float num9 = Mathf.Clamp(P1EndWandReturnMinSpinRatio, 0.05f, 1f);
		float num10 = Mathf.Clamp(elapsed - p1EndFlyPastDuration - p1EndFlyPastBrakeDuration, 0f, p1EndPreCatchSlowDuration + p1EndFinalReturnDuration);
		float num11 = num3 + p1EndFlyPastBrakeDuration * (num9 * num5 + (1f - num9) * SBS_EaseOutCubic(num5) / 3f) + num10 * num9;
		float num12 = num4 + p1EndFlyPastBrakeDuration * (num9 + (1f - num9) / 3f) + (p1EndPreCatchSlowDuration + p1EndFinalReturnDuration) * num9;
		rotationProgress = Mathf.Clamp01(num11 / num12);
	}

	private void P1End_ApplyWandReturn(float progress)
	{
		float num = Mathf.Clamp01(progress) * p1EndReturnDuration;
		float num2 = p1EndFlyPastDuration + p1EndFlyPastBrakeDuration + p1EndPreCatchSlowDuration;
		P1End_GetFlyPastProgress(num, out var positionProgress, out var rotationProgress);
		Quaternion rotation = Quaternion.AngleAxis(p1EndReturnAngle * rotationProgress, Vector3.forward) * p1EndWandLiftStartRotation;
		if (num < num2)
		{
			Vector3 position = Vector3.Lerp(p1EndWandHoverPosition, p1EndWandFlyPastPosition, positionProgress);
			P1End_SetWandPose(position, rotation);
			return;
		}
		float num3 = Mathf.Clamp01((num - num2) / p1EndFinalReturnDuration);
		float t = num3 * num3 * (3f - p1EndFinalArrivalSlope + (p1EndFinalArrivalSlope - 2f) * num3);
		Vector3 position2 = Vector3.Lerp(p1EndWandFlyPastPosition, p1EndWandCatchPosition, t);
		P1End_SetWandPose(position2, rotation);
	}

	private void P1End_ApplyCaughtWandRest(float elapsed)
	{
		if (!(boss15Wand == null) && !(HandWandTransform == null))
		{
			Vector3 vector = p1EndCatchRecoilDirection * p1EndCatchRecoilDistance + Vector3.up * Mathf.Max(0f, P1EndWandCatchRecoilUpDistance);
			float num = p1EndRestStart - p1EndCatchTime;
			if (elapsed < num)
			{
				float num2 = SBS_EaseOutCubic(Mathf.Clamp01(elapsed / p1EndCatchBrakeDuration));
				Quaternion rotation = Quaternion.AngleAxis(p1EndCatchRecoilAngle * num2, Vector3.forward) * p1EndWandCatchRotation;
				Vector3 targetGrip = p1EndWandCatchGripPosition + vector * num2;
				Vector3 position = P1End_GetRootAtGrip(p1EndWandCatchPosition + vector * num2, rotation, targetGrip);
				P1End_SetWandPose(position, rotation);
			}
			else
			{
				float t = SBS_EaseInOut(Mathf.Clamp01((elapsed - num) / p1EndRestDuration));
				Vector3 vector2 = Boss15_GetWandRestPosition();
				Quaternion rotation2 = Quaternion.Slerp(Quaternion.AngleAxis(p1EndCatchRecoilAngle, Vector3.forward) * p1EndWandCatchRotation, HandWandTransform.rotation, t);
				Vector3 visualAnchorPositionForRootPose = boss15Wand.GetVisualAnchorPositionForRootPose(boss15Wand.HandTransformPos, vector2, HandWandTransform.rotation);
				Vector3 targetGrip2 = Vector3.Lerp(p1EndWandCatchGripPosition + vector, visualAnchorPositionForRootPose, t);
				Vector3 position2 = P1End_GetRootAtGrip(Vector3.Lerp(p1EndWandCatchPosition + vector, vector2, t), rotation2, targetGrip2);
				P1End_SetWandPose(position2, rotation2);
			}
		}
	}

	private void P1End_UpdatePresentation(float deltaTime)
	{
		if (!p1EndPresentationActive)
		{
			return;
		}
		p1EndElapsed += Mathf.Max(0f, deltaTime);
		Boss15_UpdatePhaseBodySpine();
		SetBossMove(Vector3.zero, instantMove: true);
		float num = Mathf.Min(p1EndDropDuration, Mathf.Max(0.01f, P1EndBossKnockbackDuration));
		base.transform.position = P1End_ClampBossPositionToRoom(Vector3.Lerp(p1EndBossStartPosition, p1EndBossTargetPosition, SBS_EaseOutCubic(Mathf.Clamp01(p1EndElapsed / num))));
		SyncDotsPositionSafe();
		if (p1EndElapsed >= p1EndRecoveryStart)
		{
			if (!p1EndRecoveryStarted)
			{
				p1EndRecoveryStarted = true;
				P1EndParticle?.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmitting);
				PlayParticleList(P1ToP2ChargeParticle);
				SEMgr.Inst?.PlaySE("SE_Boss15SwitchPhaseChargeStart");
				SEMgr.Inst?.PlaySE("SE_Boss15SwitchPhaseCharge");
			}
			p1ToP2Timer = Mathf.Clamp(p1EndElapsed - p1EndRecoveryStart, 0f, p1EndRecoveryDuration);
			UpdateP1ToP2HpRecover((p1EndRecoveryDuration <= 0f) ? 1f : (p1ToP2Timer / p1EndRecoveryDuration));
		}
		if (!p1EndRecoveryFinished && p1EndElapsed >= Mathf.Max(p1EndRecoveryEnd, p1EndRestStart))
		{
			p1EndRecoveryFinished = true;
			StopParticleList(P1ToP2ChargeParticle);
		}
		float num2 = Mathf.Max(p1EndHoverStart, p1EndReturnStart - Mathf.Max(0f, P1EndWandRotateSoundLeadTime));
		if (!p1EndWandRotateSoundPlayed && p1EndElapsed >= num2 && p1EndElapsed < p1EndCatchTime)
		{
			p1EndWandRotateSoundPlayed = true;
			SEMgr.Inst?.PlaySE("SE_Boss15SwitchPhaseRotateWand");
		}
		if (p1EndElapsed < p1EndDropDuration)
		{
			P1End_ApplyWandDrop(p1EndElapsed / p1EndDropDuration);
			return;
		}
		if (p1EndElapsed < p1EndLiftStart)
		{
			P1End_GetGroundWandPose(p1EndElapsed - p1EndDropDuration, out var position, out var rotation);
			P1End_SetWandPose(position, rotation, clip: true, 1f);
			return;
		}
		if (p1EndElapsed < p1EndHoverStart)
		{
			P1End_ApplyWandLift((p1EndElapsed - p1EndLiftStart) / p1EndPullOutDuration);
			return;
		}
		if (p1EndElapsed < p1EndReturnStart)
		{
			P1End_SetWandPose(p1EndWandHoverPosition, p1EndWandLiftStartRotation);
			return;
		}
		if (p1EndElapsed < p1EndCatchTime)
		{
			P1End_ApplyWandReturn((p1EndElapsed - p1EndReturnStart) / p1EndReturnDuration);
			if (!p1EndRecallTrailPlaying)
			{
				p1EndRecallTrailPlaying = true;
				boss15Wand?.PlayOffhandMoveFadeParticle();
			}
			return;
		}
		P1End_ApplyCaughtWandRest(p1EndElapsed - p1EndCatchTime);
		if (!p1EndWandCaught)
		{
			p1EndWandCaught = true;
			SEMgr.Inst?.PlaySE("SE_Boss15SwitchPhaseShockWave");
			P1End_ApplyShockWaveKnockback();
			P1End_StopRecallTrail();
			boss15Wand?.SetCrystalLightParticlePlaying(playing: true);
		}
		if (p1EndElapsed >= p1EndRestStart + p1EndRestDuration && p1EndElapsed >= p1EndRecoveryEnd)
		{
			EnterPhase2();
		}
	}

	private void P1End_ApplyShockWaveKnockback()
	{
		float num = Mathf.Max(0f, P1EndShockWaveRadius);
		float num2 = Mathf.Max(0f, P1EndShockWaveKnockback);
		if (num <= 0f || num2 <= 0f || !UnitDotsSyncSystem.initialized)
		{
			return;
		}
		Vector3 vector = Tool2D.IgnoreZPoint(base.transform.position);
		float num3 = num * num;
		EntityManager entityMgr = UnitDotsSyncSystem.entityMgr;
		using EntityQuery entityQuery = entityMgr.CreateEntityQuery(ComponentType.ReadWrite<UnitProperty_Dots>(), ComponentType.ReadOnly<LocalTransform>());
		using NativeArray<Entity> nativeArray = entityQuery.ToEntityArray(Allocator.Temp);
		foreach (Entity item in nativeArray)
		{
			UnitProperty_Dots componentData = entityMgr.GetComponentData<UnitProperty_Dots>(item);
			if (!componentData.isInitialed || componentData.isDead)
			{
				continue;
			}
			UnitType unitType = componentData.unitCfg.unitType;
			if (unitType == UnitType.Player || unitType == UnitType.Teammate || unitType == UnitType.TeammateNotAttack)
			{
				Vector3 direction = Tool2D.IgnoreZPoint((Vector3)entityMgr.GetComponentData<LocalTransform>(item).Position - vector);
				if (!(direction.sqrMagnitude > num3))
				{
					float num4 = P1End_GetShockWaveKnockbackRatio(direction.magnitude);
					componentData.TakeKnockback(GetSafeDirection(direction) * (num2 * num4));
					entityMgr.SetComponentData(item, componentData);
				}
			}
		}
	}

	private float P1End_GetShockWaveKnockbackRatio(float distance)
	{
		float num = Mathf.Clamp(P1EndShockWaveFullForceDistance, 0f, Mathf.Max(0f, P1EndShockWaveRadius));
		if (distance <= num)
		{
			return 1f;
		}
		float t = Mathf.InverseLerp(num, Mathf.Max(num, P1EndShockWaveRadius), distance);
		return Mathf.Lerp(1f, Mathf.Clamp01(P1EndShockWaveEdgeForceRatio), t);
	}

	private bool P1End_UpdateMainHandVisual()
	{
		if (!p1EndPresentationActive)
		{
			return false;
		}
		P1End_GetLoweredHandPose(HandTransform, handDefaultLocalPosition, mainHand: true, out var position, out var up);
		float t = SBS_EaseInOut(Mathf.Clamp01(p1EndElapsed / Mathf.Max(0.01f, P1EndHandLowerDuration)));
		position = Vector3.Lerp(base.transform.position + p1EndHandStartOffset, position, t);
		up = Vector3.Slerp(p1EndHandStartUp, up, t);
		if (boss15Wand != null && HandWandTransform != null && p1EndElapsed >= p1EndHandRaiseStart)
		{
			Transform handTransformPos = boss15Wand.HandTransformPos;
			if (p1EndElapsed >= p1EndCatchTime)
			{
				position = boss15Wand.GetHandGripPosition(handTransformPos);
				up = ((handTransformPos != null) ? handTransformPos.TransformVector(Vector3.up).normalized : boss15Wand.transform.up);
			}
			else
			{
				float t2 = SBS_EaseInOut(Mathf.Clamp01((p1EndElapsed - p1EndHandRaiseStart) / p1EndHandRaiseDuration));
				position = Vector3.Lerp(position, p1EndWandCatchGripPosition, t2);
				up = Vector3.Slerp(up, Vector3.up, t2);
			}
		}
		HandTransform.position = position;
		Boss15_ApplyHandOrientation(HandTransform, handDefaultLocalScale, Quaternion.Euler(0f, 0f, HandGripAngleOffset) * up);
		return true;
	}

	private void P1End_GetLoweredHandPose(Transform hand, Vector3 defaultPosition, bool mainHand, out Vector3 position, out Vector3 up)
	{
		Vector3 vector = ((hand.parent != null) ? hand.parent.TransformPoint(defaultPosition) : defaultPosition);
		float num = (isFaceRight ? 1f : (-1f));
		position = base.transform.position + new Vector3((mainHand ? num : (0f - num)) * Mathf.Max(0f, P1EndHandSideDistance), P1EndHandHeight, 0f);
		position.z = vector.z;
		up = Quaternion.Euler(0f, 0f, (0f - num) * P1EndHandDroopAngle) * Vector3.up;
	}

	private bool P1End_UpdateSubHandVisual()
	{
		if (!p1EndPresentationActive)
		{
			return false;
		}
		P1End_GetLoweredHandPose(SubHandTransform, subHandDefaultLocalPosition, mainHand: false, out var position, out var up);
		float t = SBS_EaseInOut(Mathf.Clamp01(p1EndElapsed / Mathf.Max(0.01f, P1EndHandLowerDuration)));
		position = Vector3.Lerp(base.transform.position + p1EndSubHandStartOffset, position, t);
		up = Vector3.Slerp(p1EndSubHandStartUp, up, t);
		if (p1EndElapsed >= p1EndRestStart)
		{
			float t2 = SBS_EaseInOut(Mathf.Clamp01((p1EndElapsed - p1EndRestStart) / p1EndRestDuration));
			Transform parent = SubHandTransform.parent;
			Vector3 b = ((parent != null) ? parent.TransformPoint(subHandDefaultLocalPosition) : subHandDefaultLocalPosition);
			Vector3 vector = subHandDefaultLocalRotation * Vector3.up;
			vector = ((parent != null) ? parent.TransformVector(vector).normalized : vector);
			position = Vector3.Lerp(position, b, t2);
			up = Vector3.Slerp(up, vector, t2);
		}
		SubHandTransform.position = position;
		Boss15_ApplyHandOrientation(SubHandTransform, subHandDefaultLocalScale, Quaternion.Euler(0f, 0f, SubHandGripAngleOffset) * up);
		subHandLastBossPosition = base.transform.position;
		subHandMoveAmount = 0f;
		return true;
	}

	private void P1End_StartWeakParticles()
	{
		Boss15_ResumeWandHandParticle();
		P1End_PauseNormalParticle(HeadParticle);
		P1End_PauseNormalParticle(WandHandParticle);
		P1End_PauseNormalParticle(SubHandParticle);
		p1EndWeakParticlesActive = true;
		P1End_PlayWeakParticle(HeadWeakParticle);
		P1End_PlayWeakParticle(WandHandWeakParticle);
		P1End_PlayWeakParticle(SubHandWeakParticle);
	}

	private static void P1End_PlayWeakParticle(ParticleSystem particle)
	{
		if (!(particle == null))
		{
			if (!particle.gameObject.activeSelf)
			{
				particle.gameObject.SetActive(value: true);
			}
			particle.Play(withChildren: true);
		}
	}

	private void P1End_PauseNormalParticle(ParticleSystem root)
	{
		if (root == null)
		{
			return;
		}
		ParticleSystem[] componentsInChildren = root.GetComponentsInChildren<ParticleSystem>(includeInactive: true);
		foreach (ParticleSystem particleSystem in componentsInChildren)
		{
			if (!p1EndNormalParticleEmissions.ContainsKey(particleSystem))
			{
				ParticleSystem.EmissionModule emission = particleSystem.emission;
				p1EndNormalParticleEmissions.Add(particleSystem, emission.enabled);
				emission.enabled = false;
			}
		}
	}

	private void P1End_StopWeakParticles(bool clear)
	{
		ParticleSystemStopBehavior stopBehavior = ((!clear) ? ParticleSystemStopBehavior.StopEmitting : ParticleSystemStopBehavior.StopEmittingAndClear);
		HeadWeakParticle?.Stop(withChildren: true, stopBehavior);
		WandHandWeakParticle?.Stop(withChildren: true, stopBehavior);
		SubHandWeakParticle?.Stop(withChildren: true, stopBehavior);
	}

	private void P1End_RestoreNormalParticles(bool clearWeak)
	{
		P1End_StopWeakParticles(clearWeak);
		foreach (KeyValuePair<ParticleSystem, bool> p1EndNormalParticleEmission in p1EndNormalParticleEmissions)
		{
			if (!(p1EndNormalParticleEmission.Key == null))
			{
				ParticleSystem.EmissionModule emission = p1EndNormalParticleEmission.Key.emission;
				emission.enabled = p1EndNormalParticleEmission.Value;
			}
		}
		p1EndNormalParticleEmissions.Clear();
		p1EndWeakParticlesActive = false;
	}

	private void P1End_FinishPresentation()
	{
		p1EndPresentationActive = false;
		Boss15_SetHandFireVisible(visible: true);
		P1End_StopRecallTrail();
		boss15Wand?.SetGroundDepthReference(Vector3.zero, 0f);
		P1End_RestoreNormalParticles(clearWeak: false);
		boss15Wand?.SetWandWorldClip(enabled: false, Vector3.zero, Vector3.up);
		if (SubHandTransform != null)
		{
			subHandPose = Boss15SubHandPose.Floating;
			subHandTransitionProgress = 0f;
			subHandTransitionStartOffset = SubHandTransform.position - base.transform.position;
			subHandTransitionStartUp = Quaternion.Euler(0f, 0f, 0f - SubHandGripAngleOffset) * SubHandTransform.TransformVector(Vector3.up).normalized;
		}
		Boss15_EnterWandFollowHandState();
		SetBossFacingLock(isLock: false);
	}

	private void P1End_ResetPresentation()
	{
		P1End_StopRecallTrail();
		boss15Wand?.SetGroundDepthReference(Vector3.zero, 0f);
		P1End_RestoreNormalParticles(clearWeak: true);
		boss15Wand?.SetWandWorldClip(enabled: false, Vector3.zero, Vector3.up);
		p1EndPresentationActive = false;
		Boss15_SetHandFireVisible(visible: true);
		p1EndRecoveryStarted = false;
		p1EndRecoveryFinished = false;
		p1EndWandCaught = false;
		p1EndWandRotateSoundPlayed = false;
		p1EndElapsed = 0f;
		P1EndParticle?.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
	}

	private void P1End_StopRecallTrail()
	{
		if (p1EndRecallTrailPlaying)
		{
			p1EndRecallTrailPlaying = false;
			boss15Wand?.StopOffhandMoveFadeParticle();
		}
	}

	private void SBD_StartSpellBreakerWithThrowBlade()
	{
		MoveEnterPhase(Boss15MoveState.CustomMotion, keepCurrentMotion: true);
		Boss15_EnterWandSkillControlledState(resetBladeVisual: true);
		SBD_ResetSlashDamageRuntime();
		sbdCurrentSlashIndex = 0;
		sbdCurrentMoveSpeedRatio = 1f;
		sbdWandReturnStarted = false;
		sbdFirstSlashClockwiseThisCast = sbdNextFirstSlashClockwise;
		sbdNextFirstSlashClockwise = !sbdNextFirstSlashClockwise;
		sbdPreparedSlashStartDirection = GetSafeDirection(GetToPlayerDirection());
		SBD_EnterChargeStage();
	}

	private void SBD_UpdateSpellBreakerWithThrowBlade()
	{
		SBD_UpdateLastBladeWavePassage();
		switch (sbdStage)
		{
		case Boss15SBDStage.None:
			SBD_EnterChargeStage();
			break;
		case Boss15SBDStage.Charge:
			SBD_UpdateChargeStage();
			break;
		case Boss15SBDStage.SlashStop:
			SBD_UpdateSlashStopStage();
			break;
		case Boss15SBDStage.SlashGap:
			SBD_UpdateSlashGapStage();
			break;
		case Boss15SBDStage.ThrowBladeHold:
			SBD_UpdateThrowBladeHoldStage();
			break;
		case Boss15SBDStage.ThrowBladeSpin:
			SBD_UpdateThrowBladeSpinStage();
			break;
		case Boss15SBDStage.ThrowBladeReleaseWait:
			SBD_UpdateThrowBladeReleaseWaitStage();
			break;
		case Boss15SBDStage.ThrowBladeFlying:
			SBD_UpdateThrowBladeFlyingStage();
			break;
		case Boss15SBDStage.ThrowBladeWallHold:
			SBD_UpdateThrowBladeWallHoldStage();
			break;
		case Boss15SBDStage.ThrowBladeReturn:
			SBD_UpdateThrowBladeReturnStage();
			break;
		case Boss15SBDStage.ThrowBladeCatch:
			SBD_UpdateThrowBladeCatchStage();
			break;
		case Boss15SBDStage.ThrowBladeFadeOut:
			SBD_UpdateThrowBladeFadeOutStage();
			break;
		case Boss15SBDStage.EndDelay:
			SBD_UpdateEndDelayStage();
			break;
		default:
			throw new ArgumentOutOfRangeException();
		}
	}

	private void SBD_EnterChargeStage()
	{
		if (sbdCurrentSlashIndex >= SBD_GetSlashCount())
		{
			SBD_EnterEndDelayStage();
			return;
		}
		sbdStage = Boss15SBDStage.Charge;
		sbdStageTimer = 0f;
		SBD_PrepareCurrentSlash();
		SBD_StartWandChargeMotion(sbdCurrentSlashIndex == 0);
	}

	private void SBD_EnterContinuousSlashStage()
	{
		if (sbdCurrentSlashIndex >= SBD_GetSlashCount())
		{
			SBD_EnterEndDelayStage();
			return;
		}
		SBD_PrepareCurrentSlash();
		SBD_EnterSlashStopStage();
	}

	private void SBD_PrepareCurrentSlash()
	{
		sbdSlashAimLocked = false;
		sbdCurrentSlashClockwise = SBD_GetSlashClockwise(sbdCurrentSlashIndex);
		Vector3 safeDirection = GetSafeDirection(GetToPlayerDirection());
		sbdSlashStartDirection = ((sbdCurrentSlashIndex == 0) ? safeDirection : GetSafeDirection(sbdPreparedSlashStartDirection));
		sbdCurrentSlashDirection = sbdSlashStartDirection;
		SetBossFaceDirection(sbdCurrentSlashDirection, lockFacing: true, instantFlip: true);
		SBD_RandomizeWandVisualOffsets();
	}

	private void SBD_UpdateChargeStage()
	{
		sbdStageTimer += Time.deltaTime;
		SBD_UpdateMoveSpeedRatio(SBD_GetChargeMoveSpeedRatio());
		SBD_MoveToPlayerByCurrentRatio();
		SBD_UpdateSlashAimDirection();
		SBD_UpdateWandChargeMotion();
		SetBossFaceDirection(sbdCurrentSlashDirection);
		float num = GetSBDChargeDuration();
		if (sbdWandChargeIsFirstSlash)
		{
			if (!sbdWandFirstChargeBladeFadeInStarted)
			{
				return;
			}
			num = Mathf.Max(num, sbdWandFirstChargeBladeFadeInStartTime + SBD_GetWandBladeFadeInDuration());
		}
		if (sbdStageTimer >= num)
		{
			SBD_EnterSlashStopStage();
		}
	}

	private void SBD_EnterSlashStopStage()
	{
		sbdStage = Boss15SBDStage.SlashStop;
		sbdStageTimer = 0f;
		sbdCurrentMoveSpeedRatio = 0f;
		SBD_UpdateSelfKnockbackMotion();
		SetBossFaceDirection(sbdCurrentSlashDirection, lockFacing: true, instantFlip: true);
		SBD_ResetSlashDamageRuntime();
		Boss15_PlayBodySpineSingleCast(SBD_GetWandSlashDuration());
		SBD_StartWandSlashMotion();
		SBD_ShootThrowBladeBullet();
	}

	private void SBD_UpdateSlashStopStage()
	{
		sbdStageTimer += Time.deltaTime;
		SBD_UpdateSelfKnockbackMotion();
		SBD_UpdateSlashDamageByCurrentBladeBox();
		float b = SBD_GetWandSlashDuration();
		if (sbdStageTimer >= Mathf.Max(SBD_GetSlashStopDuration(), b))
		{
			SBD_EnterSlashGapOrEndDelayStage();
		}
	}

	private void SBD_ResetSlashDamageRuntime()
	{
		sbdSlashDamagedEntities.Clear();
		sbdSlashDestroyedSpellEntities.Clear();
	}

	private void SBD_UpdateSlashDamageByCurrentBladeBox()
	{
		if (SBD_TryGetSlashBox(out var center, out var direction, out var length, out var width))
		{
			SBD_RecordSlashBoxGizmo(center, direction, length, width);
			int hitEffectCount = 0;
			SBD_CheckSlashDamageBox(center, direction, length, width, ref hitEffectCount);
		}
	}

	private SBD_BladeDamagePose SBD_CaptureBladeDamagePose(Vector3 pivot)
	{
		Vector3 direction = SBD_GetSlashBoxDirection();
		SBD_BladeDamagePose result = default(SBD_BladeDamagePose);
		result.center = SBD_GetSlashBoxCenterPoint(direction);
		result.direction = direction;
		result.pivot = Tool2D.IgnoreZPoint(pivot);
		return result;
	}

	private SBD_BladeDamagePose SBD_GetDetachedBladeDamagePose(Vector3 center, Quaternion rotation)
	{
		Vector3 vector = SBD_GetBladeDirectionForRootRotation(rotation);
		center = Tool2D.IgnoreZPoint(center);
		SBD_BladeDamagePose result = default(SBD_BladeDamagePose);
		result.center = center + vector * Mathf.Max(0f, SBD_SlashBoxForwardOffset);
		result.direction = vector;
		result.pivot = center;
		return result;
	}

	private static SBD_BladeDamagePose SBD_InterpolateBladeDamagePose(SBD_BladeDamagePose start, SBD_BladeDamagePose end, float signedAngle, float progress)
	{
		Quaternion quaternion = Quaternion.AngleAxis(signedAngle * progress, Vector3.forward);
		Vector3 b = Quaternion.AngleAxis(0f - signedAngle, Vector3.forward) * (end.center - end.pivot);
		Vector3 vector = Vector3.Lerp(start.pivot, end.pivot, progress);
		SBD_BladeDamagePose result = default(SBD_BladeDamagePose);
		result.center = vector + quaternion * Vector3.Lerp(start.center - start.pivot, b, progress);
		result.direction = quaternion * start.direction;
		result.pivot = vector;
		return result;
	}

	private static int SBD_GetBladeSweepStepCount(SBD_BladeDamagePose start, SBD_BladeDamagePose end, float signedAngle, float length, float width)
	{
		Vector3 a = start.center - start.pivot;
		Vector3 b = Quaternion.AngleAxis(0f - signedAngle, Vector3.forward) * (end.center - end.pivot);
		float num = Mathf.Max(a.magnitude, b.magnitude) + new Vector2(length, width).magnitude * 0.5f;
		float num2 = Vector3.Distance(start.pivot, end.pivot) + Vector3.Distance(a, b) + Mathf.Abs(signedAngle) * (MathF.PI / 180f) * num;
		return Mathf.Max(1, Mathf.CeilToInt(num2 / Mathf.Max(0.01f, Mathf.Min(length, width) * 0.25f)));
	}

	private void SBD_SweepBladeDamage(SBD_BladeDamagePose start, SBD_BladeDamagePose end, float signedAngle, float spinStartAngle = -1f)
	{
		float num = SBD_GetSlashBoxLength();
		float num2 = SBD_GetSlashBoxWidth();
		if (num <= 0f || num2 <= 0f)
		{
			return;
		}
		int num3 = SBD_GetBladeSweepStepCount(start, end, signedAngle, num, num2);
		int hitEffectCount = 0;
		float num4 = Mathf.Abs(signedAngle);
		int num5 = Mathf.FloorToInt(spinStartAngle / 360f) + 1;
		for (int i = 0; i <= num3; i++)
		{
			float num6 = (float)i / (float)num3;
			float num7 = -1f;
			while (spinStartAngle >= 0f && num4 > 0f && (float)num5 * 360f <= spinStartAngle + num4 * num6)
			{
				num7 = Mathf.Clamp01(((float)num5 * 360f - spinStartAngle) / num4);
				SBD_BladeDamagePose sBD_BladeDamagePose = SBD_InterpolateBladeDamagePose(start, end, signedAngle, num7);
				SBD_CheckSlashDamageBox(sBD_BladeDamagePose.center, sBD_BladeDamagePose.direction, num, num2, ref hitEffectCount);
				SBD_ResetSlashDamageRuntime();
				num5++;
			}
			if (!(num7 >= num6 - 1E-06f))
			{
				SBD_BladeDamagePose sBD_BladeDamagePose2 = SBD_InterpolateBladeDamagePose(start, end, signedAngle, num6);
				SBD_CheckSlashDamageBox(sBD_BladeDamagePose2.center, sBD_BladeDamagePose2.direction, num, num2, ref hitEffectCount);
			}
		}
		SBD_RecordSlashBoxGizmo(end.center, end.direction, num, num2);
	}

	private void SBD_CheckSlashDamageBox(Vector3 boxCenter, Vector3 boxDirection, float boxLength, float boxWidth, ref int hitEffectCount)
	{
		BigDouble bigDouble = SBD_GetSlashDamage();
		UnitDotsSyncSystem.OverlapBox(boxCenter, SBD_GetSlashBoxHalfSize(boxLength, boxWidth), SBD_GetSlashBoxRotation(boxDirection), GameConst.Filter_MonsterAoe, sbdSlashDamageHits);
		for (int i = 0; i < sbdSlashDamageHits.Count; i++)
		{
			UnitDotsSyncSystem.DistanceHitResult distanceHitResult = sbdSlashDamageHits[i];
			Entity entity = distanceHitResult.entity;
			uint layer = UnitDotsSyncSystem.GetLayer(entity);
			Vector3 vector = distanceHitResult.point;
			if (layer != 16777216 && UnitDotsSyncSystem.HasComponent<LocalTransform>(entity))
			{
				vector = UnitDotsSyncSystem.GetComponentData<LocalTransform>(entity).Position;
			}
			switch (layer)
			{
			case 16777216u:
			{
				if (!sbdSlashDestroyedSpellEntities.Contains(entity) && UnitDotsSyncSystem.TryGetComponent<SpellConfigComponentData>(entity, out var result))
				{
					int id = result.Id;
					if ((id == 90491 || id == 90501 || id == 90511 || GameConstManaged.magicBreakerRefractableSpellType.Contains(result.AbilityType)) && UnitDotsSyncSystem.HasComponent<SpellDestroyTag>(entity))
					{
						UnitDotsSyncSystem.entityMgr.SetComponentEnabled<SpellDestroyTag>(entity, value: true);
						sbdSlashDestroyedSpellEntities.Add(entity);
						SBD_TryCreateGaintSwordHitEffect(vector, ref hitEffectCount);
					}
				}
				break;
			}
			case 512u:
			case 32768u:
			case 131072u:
			case 2097152u:
			{
				if (sbdSlashDamagedEntities.Contains(entity) || !UnitDotsSyncSystem.HasComponent<UnitProperty_Dots>(entity))
				{
					break;
				}
				bool flag = SBD_IsMovingThrowBladePlayerHit(layer);
				if (!(bigDouble <= 0.0) || (flag && !(SBD_GetThrowBladePlayerKnockback() <= 0f)))
				{
					Vector3 safeDirection = GetSafeDirection(vector - boxCenter);
					TakeDamageInfo_Dots info = TakeDamageInfo_Dots.NewInfo(myPpt.myEntity);
					info.damage = bigDouble;
					if (flag)
					{
						Vector3 vector2 = SBD_GetThrowBladeMovingHitKnockbackDirection();
						info.beHitShakeDir = vector2;
						info.knockbackForce = vector2 * SBD_GetThrowBladePlayerKnockback();
					}
					else if (layer == 512 && (sbdStage == Boss15SBDStage.SlashStop || sbdStage == Boss15SBDStage.ThrowBladeSpin || sbdStage == Boss15SBDStage.ThrowBladeReleaseWait))
					{
						Vector3 safeDirection2 = GetSafeDirection(Tool2D.IgnoreZPoint(vector - base.transform.position));
						float num = ((sbdStage == Boss15SBDStage.SlashStop) ? SBD_GetSlashSweepSign() : SBD_GetThrowBladeSpinDirectionSign());
						Vector3 vector3 = new Vector3(0f - safeDirection2.y, safeDirection2.x, 0f) * num * SBD_GetSlashKnockback() + safeDirection2 * Mathf.Max(0f, SBD_SlashOutwardKnockback);
						info.beHitShakeDir = GetSafeDirection(vector3);
						info.knockbackForce = vector3;
					}
					else
					{
						info.beHitShakeDir = safeDirection;
						info.knockbackForce = -safeDirection * SBD_GetSlashKnockback();
					}
					UnitDotsSyncSystem.AddTakeDamageRequest(entity, info);
					sbdSlashDamagedEntities.Add(entity);
					SBD_TryCreateGaintSwordHitEffect(vector, ref hitEffectCount);
				}
				break;
			}
			}
		}
	}

	private void SBD_TryCreateGaintSwordHitEffect(Vector3 position, ref int hitEffectCount)
	{
		SBD_PlaySlashHitSE();
		if (hitEffectCount < Mathf.Max(0, 4))
		{
			GameObject gO = ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss15_GaintSword_HitRed", position, 2f);
			if (!(gO == null))
			{
				gO.transform.rotation = Quaternion.Euler(0f, 0f, UnityEngine.Random.Range(0f, 360f));
				gO.transform.localScale = Vector3.one * UnityEngine.Random.Range(0.8f, 1.2f);
				hitEffectCount++;
			}
		}
	}

	private void SBD_PlaySlashSE()
	{
		SEMgr.Inst?.PlaySE("SE_Boss15Slash");
	}

	private void SBD_PlaySlashHitSE()
	{
		SEMgr.Inst?.PlaySE("SE_Boss15SlashHit");
	}

	private void SBD_PlaySlashHitWallSE()
	{
		SEMgr.Inst?.PlaySE("SE_Boss15SlashHitWall");
	}

	private void SBD_PlaySlashPullFromWallSEOnce()
	{
		if (sbdThrowBladeHasWallHit && !sbdThrowBladeWallPullSEPlayed)
		{
			sbdThrowBladeWallPullSEPlayed = true;
			SEMgr.Inst?.PlaySE("SE_Boss15SlashPullFromWall");
		}
	}

	private void SBD_ShootThrowBladeBullet()
	{
		sbdHasLastBladeWaveSector = false;
		int num = SBD_GetBladeWaveCount();
		if (num > 0)
		{
			SpellSpawnParams ssp = UnitDotsSyncSystem.GetSpellPrototype(90501);
			ssp.DisableResize = true;
			ssp.MovementComponentData.IsIgnoreWall = false;
			float num2 = SBD_GetBladeWaveBulletScale();
			if (!Mathf.Approximately(num2, 1f))
			{
				ssp.DisableResize = false;
				ssp.ForceScale = num2;
			}
			UnitSpellModifier sSPModifier = UnitBase.GetSSPModifier(in ssp);
			sSPModifier.Shooter = myPpt.myEntity;
			sSPModifier.ReboundCount = SBD_GetThrowBladeReboundCount();
			Vector3 safeDirection = GetSafeDirection(sbdCurrentSlashDirection);
			float baseAngle = GetDirectionAngle(safeDirection) + SBD_GetBladeWaveRandomAngleOffset();
			float num3 = SBD_GetBladeWaveTotalAngle();
			sbdHasLastBladeWaveSector = true;
			sbdLastBladeWaveOrigin = Tool2D.IgnoreZPoint(base.transform.position);
			sbdLastBladeWaveAngle = baseAngle;
			sbdLastBladeWaveHalfAngle = ((num > 1) ? (num3 * 0.5f) : 0f);
			sbdLastBladeWaveSpawnTime = Time.time;
			sbdLastBladeWaveMinAngleSpeed = SBD_GetBladeWaveSpeed(sSPModifier.Speed, 0, num);
			sbdLastBladeWaveMaxAngleSpeed = SBD_GetBladeWaveSpeed(sSPModifier.Speed, num - 1, num);
			sbdLastBladeWaveLifetime = Mathf.Max(0f, ssp.ConfigComponentData.Duration.Calculate());
			sbdLastBladeWaveStartRadius = SBD_GetThrowBladeSpawnDistance();
			sbdLastBladeWavePreviousRadialGap = ((PlayerMgr.Inst != null) ? (Tool2D.IgnoreZPoint(PlayerMgr.Inst.PlayerPoint - sbdLastBladeWaveOrigin).magnitude - sbdLastBladeWaveStartRadius) : 0f);
			sbdLastBladeWavePassageResolved = false;
			sbdThrowBladeReactionEndTime = 0f;
			for (int i = 0; i < num; i++)
			{
				Vector3 direction = SBD_GetThrowBladeBulletDirection(baseAngle, i, num, num3);
				sSPModifier.SpawnPosition = SBD_GetThrowBladeBulletSpawnPosition(direction);
				sSPModifier.Direction = direction;
				sSPModifier.Speed = Mathf.Lerp(sbdLastBladeWaveMinAngleSpeed, sbdLastBladeWaveMaxAngleSpeed, (num <= 1) ? 0.5f : ((float)i / (float)(num - 1)));
				sSPModifier.ApplyToSSP(ref ssp);
				UnitDotsSyncSystem.ShootSpell(ssp);
			}
		}
	}

	private Vector3 SBD_GetThrowBladeBulletDirection(float baseAngle, int index, int count, float totalAngle)
	{
		float angle = baseAngle + SBD_GetBladeWaveAngleOffset(index, count, totalAngle);
		return GetDirectionByAngle(angle);
	}

	private float SBD_GetBladeWaveAngleOffset(int index, int count, float totalAngle)
	{
		if (count <= 1)
		{
			return 0f;
		}
		return Mathf.Lerp((0f - totalAngle) * 0.5f, totalAngle * 0.5f, (float)index / (float)(count - 1));
	}

	private float SBD_GetBladeWaveSpeed(float baseSpeed, int index, int count)
	{
		baseSpeed = Mathf.Max(0.01f, baseSpeed);
		if (count <= 1)
		{
			return baseSpeed;
		}
		float num = Mathf.Min(Mathf.Max(0f, SBD_BladeWaveSpeedVariation), baseSpeed - 0.01f);
		float num2 = (float)index / (float)(count - 1);
		if (sbdCurrentSlashClockwise)
		{
			num2 = 1f - num2;
		}
		return baseSpeed + Mathf.Lerp(num, 0f - num, num2);
	}

	private int SBD_GetBladeWaveCount()
	{
		int b = (SBD_IsPhase2ThrowBladeVariant() ? SBD_BladeWaveCount : SBD_P1BladeWaveCount);
		return Mathf.Max(1, b);
	}

	private float SBD_GetBladeWaveTotalAngle()
	{
		return Mathf.Clamp(SBD_IsPhase2ThrowBladeVariant() ? SBD_BladeWaveTotalAngle : SBD_P1BladeWaveTotalAngle, 0f, 360f);
	}

	private float SBD_GetBladeWaveRandomAngleOffset()
	{
		float num = SBD_GetBladeWaveRandomAngle();
		if (!(num <= 0f))
		{
			return UnityEngine.Random.Range(0f - num, num);
		}
		return 0f;
	}

	private float SBD_GetBladeWaveRandomAngle()
	{
		return Mathf.Clamp(SBD_BladeWaveRandomAngle, 0f, 360f);
	}

	private float SBD_GetBladeWaveBulletScale()
	{
		return Mathf.Max(0.01f, SBD_BladeWaveBulletScale);
	}

	private Vector3 SBD_GetThrowBladeBulletSpawnPosition(Vector3 direction)
	{
		Vector3 result = Tool2D.IgnoreZPoint(base.transform.position) + GetSafeDirection(direction) * SBD_GetThrowBladeSpawnDistance();
		result.z = SBD_GetThrowBladeHeight();
		return result;
	}

	private int SBD_GetThrowBladeReboundCount()
	{
		return Mathf.Max(0, SBD_BladeWaveRebouCount);
	}

	private float SBD_GetThrowBladeSpawnDistance()
	{
		return Mathf.Max(0f, SBD_ThrowBladeSpawnDistance);
	}

	private float SBD_GetThrowBladeHeight()
	{
		return -0.3f;
	}

	private bool SBD_CanUseThrowBladeFinisher()
	{
		if (SBD_IsPhase2ThrowBladeVariant() && boss15Wand != null)
		{
			return boss15Wand.RedGiantBladeSprite != null;
		}
		return false;
	}

	private bool SBD_IsPhase2ThrowBladeVariant()
	{
		return GetCurrentBossState() == Boss15State.Phase2;
	}

	private void SBD_CaptureThrowBladeOrbitPose()
	{
		sbdThrowBladeOrbitAngle = SBD_GetCurrentThrowBladeOrbitAngle();
		sbdThrowBladeOrbitPositionOffset = SBD_GetCurrentThrowBladeOrbitPositionOffset(sbdThrowBladeOrbitAngle);
		sbdThrowBladeSpinAccumulatedAngle = 0f;
		sbdThrowBladeFlyDistance = 0f;
		sbdThrowBladeCenterPosition = SBD_GetRedBladeCenterPosition();
		sbdThrowBladeFlyDirection = SBD_GetThrowBladeBladeDirection();
	}

	private float SBD_GetCurrentThrowBladeOrbitAngle()
	{
		if (boss15Wand != null)
		{
			Vector3 direction = Tool2D.IgnoreZPoint(boss15Wand.transform.position - SBD_GetWandAttackCenter());
			if (direction.sqrMagnitude > 0.0001f)
			{
				return GetDirectionAngle(direction);
			}
		}
		return SBD_GetVisualSlashArcEndAngle();
	}

	private Vector3 SBD_GetCurrentThrowBladeOrbitPositionOffset(float orbitAngle)
	{
		if (boss15Wand == null)
		{
			return sbdWandVisualEndPositionOffset;
		}
		Vector3 directionByAngle = GetDirectionByAngle(orbitAngle);
		Vector3 vector = SBD_GetWandAttackCenter() + GetSafeDirection(directionByAngle) * SBD_GetWandDistance();
		return Tool2D.IgnoreZPoint(boss15Wand.transform.position - vector);
	}

	private void SBD_UpdateThrowBladeBossMotion()
	{
		SetBossMove(SBD_GetThrowBladeBossMotion(), instantMove: true);
		if (sbdStage != Boss15SBDStage.ThrowBladeReturn)
		{
			SetBossFaceDirection(GetToPlayerDirection());
		}
	}

	private Vector3 SBD_GetThrowBladeBossMotion()
	{
		Vector3 zero = Vector3.zero;
		if (SBD_ShouldRetreatDuringThrowBladePrepare())
		{
			zero += SBD_GetAwayFromPlayerDirection() * SBD_GetSkillMoveSpeed() * SBD_GetThrowBladePrepareRetreatMoveSpeedRatio();
		}
		zero += SBD_GetThrowBladeReleaseSelfKnockbackMotion();
		return SBD_ClampThrowBladeBossMotionInsideRoom(zero);
	}

	private Vector3 SBD_ClampThrowBladeBossMotionInsideRoom(Vector3 motion)
	{
		motion = Tool2D.IgnoreZPoint(motion);
		if (motion.sqrMagnitude <= 0.0001f || LevelMgr.Inst == null || LevelMgr.Inst.CurrentRoomCtrller == null)
		{
			return motion;
		}
		float num = Mathf.Max(0f, Time.deltaTime);
		if (num <= 0f)
		{
			return motion;
		}
		RoomController currentRoomCtrller = LevelMgr.Inst.CurrentRoomCtrller;
		Vector2 roomScale = currentRoomCtrller.RoomScale;
		if (roomScale.x <= 0f || roomScale.y <= 0f)
		{
			return motion;
		}
		float num2 = SBD_GetThrowBladeBossBoundsPadding();
		float num3 = roomScale.x * 0.5f - num2;
		float num4 = roomScale.y * 0.5f - num2;
		if (num3 <= 0f || num4 <= 0f)
		{
			return Vector3.zero;
		}
		Vector3 vector = Tool2D.IgnoreZPoint(currentRoomCtrller.CenterPoint);
		Vector3 vector2 = Tool2D.IgnoreZPoint(base.transform.position);
		Vector3 vector3 = vector2 + motion * num;
		float num5 = vector.x - num3;
		float num6 = vector.x + num3;
		float num7 = vector.y - num4;
		float num8 = vector.y + num4;
		if (vector3.x < num5 && motion.x < 0f)
		{
			motion.x = ((vector2.x > num5) ? ((num5 - vector2.x) / num) : 0f);
		}
		else if (vector3.x > num6 && motion.x > 0f)
		{
			motion.x = ((vector2.x < num6) ? ((num6 - vector2.x) / num) : 0f);
		}
		if (vector3.y < num7 && motion.y < 0f)
		{
			motion.y = ((vector2.y > num7) ? ((num7 - vector2.y) / num) : 0f);
		}
		else if (vector3.y > num8 && motion.y > 0f)
		{
			motion.y = ((vector2.y < num8) ? ((num8 - vector2.y) / num) : 0f);
		}
		return motion;
	}

	private bool SBD_ShouldRetreatDuringThrowBladePrepare()
	{
		Boss15SBDStage boss15SBDStage = sbdStage;
		return boss15SBDStage == Boss15SBDStage.ThrowBladeHold || boss15SBDStage == Boss15SBDStage.ThrowBladeSpin || boss15SBDStage == Boss15SBDStage.ThrowBladeReleaseWait;
	}

	private Vector3 SBD_GetAwayFromPlayerDirection()
	{
		Vector3 toPlayerDirection = GetToPlayerDirection();
		if (toPlayerDirection.sqrMagnitude > 0.0001f)
		{
			return -toPlayerDirection.normalized;
		}
		return -GetSafeDirection(sbdCurrentSlashDirection);
	}

	private void SBD_StartThrowBladeReleaseSelfKnockback()
	{
		float num = SBD_GetThrowBladeReleaseSelfKnockbackSpeed();
		float num2 = SBD_GetThrowBladeReleaseSelfKnockbackDuration();
		if (num <= 0f || num2 <= 0f)
		{
			SBD_ClearThrowBladeReleaseSelfKnockback();
			return;
		}
		sbdThrowBladeReleaseSelfKnockbackDirection = -GetSafeDirection(sbdThrowBladeFlyDirection);
		sbdThrowBladeReleaseSelfKnockbackTimer = num2;
	}

	private Vector3 SBD_GetThrowBladeReleaseSelfKnockbackMotion()
	{
		if (sbdThrowBladeReleaseSelfKnockbackTimer <= 0f)
		{
			return Vector3.zero;
		}
		float num = SBD_GetThrowBladeReleaseSelfKnockbackDuration();
		if (num <= 0f)
		{
			SBD_ClearThrowBladeReleaseSelfKnockback();
			return Vector3.zero;
		}
		float progress = Mathf.Clamp01(1f - sbdThrowBladeReleaseSelfKnockbackTimer / num);
		float num2 = SBD_GetThrowBladeReleaseSelfKnockbackSpeed() * (1f - SBD_EaseOutCubic(progress));
		Vector3 result = GetSafeDirection(sbdThrowBladeReleaseSelfKnockbackDirection) * num2;
		sbdThrowBladeReleaseSelfKnockbackTimer = Mathf.Max(0f, sbdThrowBladeReleaseSelfKnockbackTimer - Time.deltaTime);
		return result;
	}

	private void SBD_ClearThrowBladeReleaseSelfKnockback()
	{
		sbdThrowBladeReleaseSelfKnockbackDirection = Vector3.zero;
		sbdThrowBladeReleaseSelfKnockbackTimer = 0f;
	}

	private void SBD_ApplyThrowBladeOrbitPose()
	{
		if (!(boss15Wand == null) && currentWandState == Boss15WandState.SkillControlled)
		{
			float num = ((sbdStage == Boss15SBDStage.ThrowBladeHold) ? SBS_EaseInOut(sbdStageTimer / Mathf.Max(0.01f, SBD_GetThrowBladeHoldDuration())) : 1f);
			Vector3 vector = GetDirectionByAngle(sbdThrowBladeOrbitAngle) * (Mathf.Max(0f, SBD_ThrowBladeOrbitExtraDistance) * num);
			SBD_ApplyWandAngle(sbdThrowBladeOrbitAngle, sbdThrowBladeOrbitPositionOffset + vector);
		}
	}

	private void SBD_RotateThrowBladeOrbit(float deltaTime, bool stopAtRequiredCircleCount)
	{
		if (boss15Wand == null)
		{
			return;
		}
		deltaTime = Mathf.Max(0f, deltaTime);
		float num = SBD_UpdateThrowBladeSpinCurrentSpeed(deltaTime);
		if (num <= 0f)
		{
			SBD_ApplyThrowBladeOrbitPose();
			SBD_UpdateThrowBladeDamage();
			return;
		}
		float num2 = num * deltaTime;
		if (stopAtRequiredCircleCount)
		{
			float num3 = SBD_GetThrowBladeRequiredSpinAngle() - sbdThrowBladeSpinAccumulatedAngle;
			if (num3 <= 0f)
			{
				SBD_ApplyThrowBladeOrbitPose();
				SBD_UpdateThrowBladeDamage();
				return;
			}
			num2 = Mathf.Min(num2, num3);
		}
		Vector3 pivot = boss15Wand.transform.position - GetDirectionByAngle(sbdThrowBladeOrbitAngle) * (SBD_GetWandDistance() + Mathf.Max(0f, SBD_ThrowBladeOrbitExtraDistance));
		SBD_BladeDamagePose start = SBD_CaptureBladeDamagePose(pivot);
		float spinStartAngle = sbdThrowBladeSpinAccumulatedAngle;
		float num4 = num2 * SBD_GetThrowBladeSpinDirectionSign();
		sbdThrowBladeSpinAccumulatedAngle += num2;
		sbdThrowBladeOrbitAngle += num4;
		SBD_ApplyThrowBladeOrbitPose();
		SBD_BladeDamagePose end = SBD_CaptureBladeDamagePose(SBD_GetWandAttackCenter() + sbdThrowBladeOrbitPositionOffset);
		SBD_SweepBladeDamage(start, end, num4, spinStartAngle);
	}

	private float SBD_UpdateThrowBladeSpinCurrentSpeed(float deltaTime)
	{
		float num = SBD_GetThrowBladeSpinSpeed();
		if (num <= 0f)
		{
			sbdThrowBladeSpinCurrentSpeed = 0f;
			return 0f;
		}
		float num2 = Mathf.Max(0.0001f, 0.25f);
		float num3 = num / num2;
		sbdThrowBladeSpinCurrentSpeed = Mathf.MoveTowards(sbdThrowBladeSpinCurrentSpeed, num, num3 * Mathf.Max(0f, deltaTime));
		return sbdThrowBladeSpinCurrentSpeed;
	}

	private bool SBD_IsThrowBladeFacingPlayer()
	{
		Vector3 from = SBD_GetThrowBladeBladeDirection();
		Vector3 to = SBD_GetThrowBladeDirectionToPlayer();
		return Vector3.Angle(from, to) <= SBD_GetThrowBladeReleaseAngle();
	}

	private Vector3 SBD_GetThrowBladeBladeDirection()
	{
		Transform transform = SBD_GetRedBladeAnchorTransform();
		if (transform != null)
		{
			return GetSafeDirection(transform.up);
		}
		return GetDirectionByAngle(sbdThrowBladeOrbitAngle);
	}

	private Vector3 SBD_GetThrowBladeDirectionToPlayer()
	{
		if (PlayerMgr.Inst == null)
		{
			return SBD_GetThrowBladeBladeDirection();
		}
		Vector3 vector = Tool2D.IgnoreZPoint(PlayerMgr.Inst.PlayerPoint - SBD_GetRedBladeCenterPosition());
		if (!(vector.sqrMagnitude <= 0.0001f))
		{
			return vector.normalized;
		}
		return SBD_GetThrowBladeBladeDirection();
	}

	private Vector3 SBD_GetThrowBladeReleaseDirection()
	{
		Vector3 vector = SBD_GetThrowBladeDirectionToPlayer();
		if (PlayerMgr.Inst == null || SBD_ThrowBladeSoftAvoidMaxAngle <= 0f)
		{
			return vector;
		}
		Vector3 vector2 = Tool2D.IgnoreZPoint(PlayerMgr.Inst.PlayerPoint - sbdThrowBladeCenterPosition);
		float signedAngleToPlayer = ((vector2.sqrMagnitude <= 0.0001f) ? 0f : Mathf.DeltaAngle(GetDirectionAngle(SBD_GetThrowBladeBladeDirection()), GetDirectionAngle(vector)));
		float num = SBD_GetThrowBladeSoftAvoidAngle(vector2.magnitude, signedAngleToPlayer);
		return GetDirectionByAngle(GetDirectionAngle(vector) + num);
	}

	private float SBD_GetThrowBladeSoftAvoidAngle(float playerDistance, float signedAngleToPlayer)
	{
		float num = ((SBD_ThrowBladeSoftAvoidDistance <= 0f) ? 0f : (1f - Mathf.Clamp01(playerDistance / SBD_ThrowBladeSoftAvoidDistance)));
		float num2 = ((SBD_ThrowBladeSoftAvoidAngle <= 0f) ? 0f : (1f - Mathf.Clamp01(Mathf.Abs(signedAngleToPlayer) / SBD_ThrowBladeSoftAvoidAngle)));
		float num3 = Mathf.Clamp(SBD_ThrowBladeSoftAvoidMaxAngle, 0f, 20f) * (num + num2) * 0.5f;
		float num4 = ((Mathf.Abs(signedAngleToPlayer) <= 0.01f) ? SBD_GetThrowBladeSpinDirectionSign() : (0f - Mathf.Sign(signedAngleToPlayer)));
		return num3 * num4;
	}

	private Vector3 SBD_GetRedBladeCenterPosition()
	{
		if (!(boss15Wand != null))
		{
			return base.transform.position;
		}
		return SBD_GetRedBladeCenterPositionForRootPose(boss15Wand.transform.position, boss15Wand.transform.rotation);
	}

	private Vector3 SBD_GetRedBladeCenterPositionForRootPose(Vector3 rootPosition, Quaternion rootRotation)
	{
		if (boss15Wand == null)
		{
			return rootPosition;
		}
		return boss15Wand.GetVisualAnchorPositionForRootPose(SBD_GetRedBladeAnchorTransform(), rootPosition, rootRotation);
	}

	private Vector3 SBD_GetThrowBladeReturnTargetCenterPosition()
	{
		if (!(HandWandTransform == null))
		{
			return SBD_GetRedBladeCenterPositionForRootPose(SBD_GetThrowBladeCatchRootPosition(1f), HandWandTransform.rotation);
		}
		return sbdThrowBladeReturnStartPosition;
	}

	private Vector3 SBD_GetThrowBladeCatchRootPosition(float raiseRatio)
	{
		return Boss15_GetWandRestPosition() + Vector3.up * (Mathf.Max(0f, SBD_ThrowBladeCatchRaiseHeight) * Mathf.Clamp01(raiseRatio));
	}

	private float SBD_GetThrowBladeCatchPrepareProgress()
	{
		if (sbdStage == Boss15SBDStage.ThrowBladeReturn)
		{
			return 1f;
		}
		if (sbdStage != Boss15SBDStage.ThrowBladeWallHold)
		{
			return 0f;
		}
		float num = SBD_GetThrowBladeWallHoldRequiredDuration();
		float num2 = Mathf.Min(num, Mathf.Max(0f, SBD_ThrowBladeCatchRaiseDuration));
		if (!(num2 <= 0f))
		{
			return Mathf.Clamp01((sbdStageTimer - (num - num2)) / num2);
		}
		return 0f;
	}

	private void SBD_ApplyThrowBladeCatchPose(float angleOffset, float raiseRatio)
	{
		Vector3 vector = SBD_GetThrowBladeCatchRootPosition(raiseRatio);
		Quaternion rotation = HandWandTransform.rotation;
		Quaternion quaternion = Quaternion.AngleAxis(angleOffset, Vector3.forward) * rotation;
		Transform handTransformPos = boss15Wand.HandTransformPos;
		Vector3 visualAnchorPositionForRootPose = boss15Wand.GetVisualAnchorPositionForRootPose(handTransformPos, vector, rotation);
		Vector3 visualAnchorPositionForRootPose2 = boss15Wand.GetVisualAnchorPositionForRootPose(handTransformPos, vector, quaternion);
		vector += Tool2D.IgnoreZPoint(visualAnchorPositionForRootPose - visualAnchorPositionForRootPose2);
		boss15Wand.transform.SetPositionAndRotation(vector, quaternion);
		boss15Wand.SyncBladeMotionVisuals();
	}

	private void SBD_ApplyThrowBladeDetachedPose(Vector3 centerPosition, Quaternion rotation)
	{
		if (!(boss15Wand == null))
		{
			Transform obj = boss15Wand.transform;
			Vector3 vector = Tool2D.IgnoreZPoint(obj.position, SBD_GetThrowBladeHeight());
			Vector3 vector2 = SBD_GetRedBladeCenterPositionForRootPose(vector, rotation);
			vector += Tool2D.IgnoreZPoint(centerPosition - vector2);
			obj.SetPositionAndRotation(vector, rotation);
			boss15Wand.SyncBladeMotionVisuals();
		}
	}

	private bool SBD_TryGetThrowBladeWallHit(Vector3 startCenter, Vector3 direction, float distance, out Vector3 hitCenter, out Vector3 hitNormal, out float hitDistance)
	{
		float z = startCenter.z;
		Vector3 startPos = Tool2D.IgnoreZPoint(startCenter);
		direction = GetSafeDirection(direction);
		hitCenter = Tool2D.IgnoreZPoint(startCenter, z);
		hitNormal = -direction;
		hitDistance = 0f;
		distance = Mathf.Max(0f, distance);
		if (distance <= 0f || direction.sqrMagnitude <= 0.0001f)
		{
			return false;
		}
		if (UnitDotsSyncSystem.Raycast(startPos, direction, distance, GameConst.Filter_Wall, out var result))
		{
			hitCenter = Tool2D.IgnoreZPoint(result.point, z);
			hitNormal = GetSafeDirection((result.normal.sqrMagnitude > 0.0001f) ? result.normal : (-direction));
			hitDistance = Mathf.Clamp(Vector3.Dot(Tool2D.IgnoreZPoint(hitCenter - startCenter), direction), 0f, distance);
			return true;
		}
		return false;
	}

	private void SBD_SetThrowBladeWallHit(Vector3 wallHitPoint, Vector3 wallHitNormal)
	{
		sbdThrowBladeHasWallHit = true;
		sbdThrowBladeWallHitPoint = Tool2D.IgnoreZPoint(wallHitPoint, wallHitPoint.z);
		sbdThrowBladeWallHitNormal = SBD_GetThrowBladeWallNormalFacingRoom(sbdThrowBladeWallHitPoint, wallHitNormal, sbdThrowBladeFlyDirection);
	}

	private Vector3 SBD_GetThrowBladeWallNormalFacingRoom(Vector3 wallHitPoint, Vector3 wallHitNormal, Vector3 fallbackFlyDirection)
	{
		Vector3 vector = Tool2D.IgnoreZPoint(wallHitNormal);
		Vector3 vector2 = ((vector.sqrMagnitude > 0.0001f) ? vector.normalized : (-GetSafeDirection(fallbackFlyDirection)));
		Vector3 rhs = SBD_GetThrowBladeWallHitMissileDirectionToRoomCenter(wallHitPoint, fallbackFlyDirection);
		if (rhs.sqrMagnitude > 0.0001f && Vector3.Dot(vector2, rhs) < 0f)
		{
			vector2 = -vector2;
		}
		return vector2;
	}

	private void SBD_PlayThrowBladeWallHitEffects(Vector3 flyDirection)
	{
		Vector3 safeDirection = GetSafeDirection(flyDirection);
		SBD_PlaySlashHitWallSE();
		SBD_PlayThrowBladeWallImpactEffects(safeDirection);
		SBD_ShockThrowBladeWallHit(safeDirection);
		SBD_ShootThrowBladeWallHitMissiles(safeDirection);
	}

	private void SBD_PlayThrowBladeWallImpactEffects(Vector3 flyDirection)
	{
		if (!(ObjPoolMgr.Inst == null) && sbdThrowBladeHasWallHit)
		{
			Vector3 position = SBD_GetThrowBladeWallHitEffectPosition();
			SBD_PlayThrowBladeWallGiantSwordHitEffect(position);
			SBD_PlayThrowBladeHitWallEffect(position, SBD_GetThrowBladeWallHitEffectDirection(flyDirection));
		}
	}

	private void SBD_PlayThrowBladeWallGiantSwordHitEffect(Vector3 position)
	{
		GameObject gO = ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss15_GaintSword_HitRed", position, 2f);
		if (!(gO == null))
		{
			gO.transform.rotation = Quaternion.Euler(0f, 0f, UnityEngine.Random.Range(0f, 360f));
			gO.transform.localScale = Vector3.one * SBD_GetThrowBladeWallHitEffectScale();
		}
	}

	private void SBD_PlayThrowBladeHitWallEffect(Vector3 position, Vector3 direction)
	{
		GameObject gO = ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss15_HitWallEffect", position, 2f);
		if (!(gO == null))
		{
			gO.transform.right = GetSafeDirection(direction);
		}
	}

	private Vector3 SBD_GetThrowBladeWallHitEffectPosition()
	{
		Vector3 result = sbdThrowBladeWallHitPoint;
		result.z = SBD_GetThrowBladeWallHitEffectHeight();
		return result;
	}

	private Vector3 SBD_GetThrowBladeWallHitEffectDirection(Vector3 flyDirection)
	{
		Vector3 vector = Tool2D.IgnoreZPoint(sbdThrowBladeWallHitPoint);
		Vector3 vector2 = Tool2D.IgnoreZPoint(SBD_GetThrowBladeWallHitMissileSpawnPosition(flyDirection) - vector);
		if (vector2.sqrMagnitude > 0.0001f)
		{
			return vector2.normalized;
		}
		return SBD_GetThrowBladeWallHitMissileDirectionToRoomCenter(vector, flyDirection);
	}

	private void SBD_ShockThrowBladeWallHit(Vector3 flyDirection)
	{
		if (!(CamController.Inst == null))
		{
			ShockParam sBD_ThrowBladeWallHitShock = SBD_ThrowBladeWallHitShock;
			if (!(sBD_ThrowBladeWallHitShock.radius <= 0f) && !(sBD_ThrowBladeWallHitShock.speed <= 0f) && !(sBD_ThrowBladeWallHitShock.time <= 0f))
			{
				CamController.Inst.SetShock(sBD_ThrowBladeWallHitShock, flyDirection);
			}
		}
	}

	private void SBD_ShootThrowBladeWallHitMissiles(Vector3 flyDirection)
	{
		int num = SBD_GetThrowBladeWallHitMissileCount();
		if (num > 0)
		{
			SpellSpawnParams ssp = UnitDotsSyncSystem.GetSpellPrototype(90501);
			ssp.DisableResize = true;
			ssp.MovementComponentData.IsIgnoreWall = false;
			UnitSpellModifier sSPModifier = UnitBase.GetSSPModifier(in ssp);
			sSPModifier.Shooter = myPpt.myEntity;
			sSPModifier.ReboundCount = SBD_GetThrowBladeWallHitMissileReboundCount();
			Vector3 vector = -GetSafeDirection(flyDirection);
			Vector3 spawnPosition = SBD_GetThrowBladeWallHitMissileSpawnPosition(flyDirection);
			int num2 = Mathf.Max(0, num - 1);
			for (int i = 0; i < num2; i++)
			{
				Vector3 direction = SBD_GetThrowBladeWallHitMissileDirection(vector, i, num2);
				sSPModifier.Speed = SBD_GetThrowBladeWallHitMissileSpeed();
				sSPModifier.SpawnPosition = spawnPosition;
				sSPModifier.Direction = direction;
				sSPModifier.ApplyToSSP(ref ssp);
				UnitDotsSyncSystem.ShootSpell(ssp);
			}
			sSPModifier.Speed = SBD_GetThrowBladeWallHitMissileMiddleSpeed();
			sSPModifier.SpawnPosition = spawnPosition;
			sSPModifier.Direction = SBD_GetThrowBladeWallHitMissileDirectionToPlayer(spawnPosition, vector);
			sSPModifier.ApplyToSSP(ref ssp);
			UnitDotsSyncSystem.ShootSpell(ssp);
		}
	}

	private Vector3 SBD_GetThrowBladeWallHitMissileSpawnPosition(Vector3 flyDirection)
	{
		Vector3 vector = Tool2D.IgnoreZPoint(sbdThrowBladeWallHitPoint);
		float num = SBD_GetThrowBladeWallHitMissileMinWallDistance();
		Vector3 vector2 = SBD_GetThrowBladeWallNormalFacingRoom(vector, sbdThrowBladeWallHitNormal, flyDirection);
		Vector3 spawnPosition = vector + vector2 * (num + SBD_GetThrowBladeWallHitMissileWallClearanceEpsilon());
		spawnPosition = SBD_ResolveThrowBladeWallHitMissileSpawnPosition(spawnPosition, num, vector, flyDirection);
		spawnPosition.z = SBD_ThrowBladeWallHitMissileHeight;
		return spawnPosition;
	}

	private Vector3 SBD_ResolveThrowBladeWallHitMissileSpawnPosition(Vector3 spawnPosition, float minWallDistance, Vector3 wallHitPoint, Vector3 flyDirection)
	{
		spawnPosition = Tool2D.IgnoreZPoint(spawnPosition);
		minWallDistance = Mathf.Max(0f, minWallDistance);
		if (minWallDistance <= 0f)
		{
			return spawnPosition;
		}
		for (int i = 0; i < 4; i++)
		{
			if (SBD_IsThrowBladeWallHitMissileSpawnFarEnoughFromWall(spawnPosition, minWallDistance))
			{
				return spawnPosition;
			}
			Vector3 vector = SBD_GetThrowBladeWallHitMissileWallClearancePush(spawnPosition, minWallDistance);
			if (vector.sqrMagnitude <= 0.0001f)
			{
				vector = SBD_GetThrowBladeWallHitMissileDirectionToRoomCenter(wallHitPoint, flyDirection) * (minWallDistance * 0.5f + SBD_GetThrowBladeWallHitMissileWallClearanceEpsilon());
			}
			spawnPosition += vector;
		}
		return spawnPosition;
	}

	private bool SBD_IsThrowBladeWallHitMissileSpawnFarEnoughFromWall(Vector3 point, float minWallDistance)
	{
		minWallDistance = Mathf.Max(0f, minWallDistance);
		if (minWallDistance <= 0f)
		{
			return true;
		}
		point = Tool2D.IgnoreZPoint(point);
		float num = 30f;
		for (int i = 0; i < 12; i++)
		{
			Vector3 directionByAngle = GetDirectionByAngle((float)i * num);
			if (UnitDotsSyncSystem.Raycast(point, directionByAngle, minWallDistance, GameConst.Filter_Wall, out var _))
			{
				return false;
			}
		}
		return true;
	}

	private Vector3 SBD_GetThrowBladeWallHitMissileWallClearancePush(Vector3 point, float minWallDistance)
	{
		Vector3 zero = Vector3.zero;
		point = Tool2D.IgnoreZPoint(point);
		minWallDistance = Mathf.Max(0f, minWallDistance);
		float num = 30f;
		for (int i = 0; i < 12; i++)
		{
			Vector3 directionByAngle = GetDirectionByAngle((float)i * num);
			if (UnitDotsSyncSystem.Raycast(point, directionByAngle, minWallDistance, GameConst.Filter_Wall, out var result))
			{
				float num2 = Vector3.Distance(point, Tool2D.IgnoreZPoint(result.point));
				float num3 = minWallDistance - num2 + SBD_GetThrowBladeWallHitMissileWallClearanceEpsilon();
				if (num3 > 0f)
				{
					zero -= directionByAngle * num3;
				}
			}
		}
		return zero;
	}

	private Vector3 SBD_GetThrowBladeWallHitMissileDirectionToRoomCenter(Vector3 wallHitPoint, Vector3 flyDirection)
	{
		if (LevelMgr.Inst != null && LevelMgr.Inst.CurrentRoomCtrller != null)
		{
			Vector3 vector = Tool2D.IgnoreZPoint(LevelMgr.Inst.CurrentRoomCtrller.CenterPoint) - Tool2D.IgnoreZPoint(wallHitPoint);
			if (vector.sqrMagnitude > 0.0001f)
			{
				return vector.normalized;
			}
		}
		return -GetSafeDirection(flyDirection);
	}

	private Vector3 SBD_GetThrowBladeWallHitMissileDirection(Vector3 baseDirection, int index, int count)
	{
		float num = SBD_GetThrowBladeWallHitMissileRandomAngle();
		if (num <= 0f)
		{
			return GetSafeDirection(baseDirection);
		}
		float num2 = Mathf.Min(num * 2f, 360f);
		if (count <= 1)
		{
			return GetDirectionByAngle(GetDirectionAngle(baseDirection) + UnityEngine.Random.Range((0f - num2) * 0.5f, num2 * 0.5f));
		}
		float num3 = num2 / (float)count;
		float num4 = (0f - num2) * 0.5f + num3 * (float)Mathf.Clamp(index, 0, count - 1) + UnityEngine.Random.Range(0f, num3);
		return GetDirectionByAngle(GetDirectionAngle(baseDirection) + num4);
	}

	private Vector3 SBD_GetThrowBladeWallHitMissileDirectionToPlayer(Vector3 spawnPosition, Vector3 fallbackDirection)
	{
		if (PlayerMgr.Inst == null)
		{
			return GetSafeDirection(fallbackDirection);
		}
		Vector3 vector = Tool2D.IgnoreZPoint(PlayerMgr.Inst.PlayerPoint - spawnPosition);
		if (!(vector.sqrMagnitude <= 0.0001f))
		{
			return vector.normalized;
		}
		return GetSafeDirection(fallbackDirection);
	}

	private void SBD_ClearThrowBladeWallHit()
	{
		sbdThrowBladeHasWallHit = false;
		sbdThrowBladeWallPullSEPlayed = false;
		sbdThrowBladeWallHitPoint = Vector3.zero;
		sbdThrowBladeWallHitNormal = Vector3.right;
		sbdThrowBladeWallInsertAngleOffset = 0f;
		sbdThrowBladeWallStickCenterPosition = Vector3.zero;
		sbdThrowBladeWallStickRotation = Quaternion.identity;
		sbdThrowBladeWallPrePullCenterPosition = Vector3.zero;
		sbdThrowBladeWallPrePullRotation = Quaternion.identity;
		sbdThrowBladeWallStickPosePrepared = false;
		sbdThrowBladeWallStickSpinSpeedAligned = false;
		SBD_ClearThrowBladeWallRotationCorrection();
	}

	private void SBD_ApplyThrowBladeWallClip()
	{
		if (!sbdThrowBladeHasWallHit)
		{
			SBD_ClearThrowBladeWallClip();
		}
		else
		{
			boss15Wand?.SetRedGiantBladeWorldClip(enabled: true, sbdThrowBladeWallHitPoint, sbdThrowBladeWallHitNormal);
		}
	}

	private void SBD_PrepareThrowBladeWallPrePullPose()
	{
		if (!(boss15Wand == null) && sbdThrowBladeHasWallHit)
		{
			if (!sbdThrowBladeWallStickPosePrepared)
			{
				sbdThrowBladeWallStickCenterPosition = SBD_GetRedBladeCenterPosition();
				sbdThrowBladeWallStickRotation = boss15Wand.transform.rotation;
				sbdThrowBladeWallStickPosePrepared = true;
			}
			float t = SBD_GetThrowBladeWallPrePullAngleReduceRatio();
			float insertAngleOffset = Mathf.Lerp(sbdThrowBladeWallInsertAngleOffset, 0f, t);
			float insertDepth = Mathf.Max(0f, SBD_GetThrowBladeWallInsertDepth() - SBD_GetThrowBladeWallPrePullDistance());
			sbdThrowBladeWallPrePullCenterPosition = SBD_GetThrowBladeWallStickCenterPosition(sbdThrowBladeWallHitPoint, sbdThrowBladeWallHitNormal, insertDepth, insertAngleOffset);
			sbdThrowBladeWallPrePullRotation = SBD_GetThrowBladeWallStickRotation(sbdThrowBladeWallStickRotation, sbdThrowBladeWallHitNormal, insertAngleOffset);
		}
	}

	private void SBD_UpdateThrowBladeWallPrePullMotion()
	{
		if (boss15Wand == null || !sbdThrowBladeHasWallHit)
		{
			return;
		}
		if (sbdThrowBladeWallRotationCorrectionActive)
		{
			float num = Mathf.Max(0.0001f, sbdThrowBladeWallRotationCorrectionDuration);
			float num2 = SBD_EaseOutCubic(Mathf.Clamp01(sbdStageTimer / num));
			Quaternion rotation = Quaternion.Slerp(sbdThrowBladeWallRotationCorrectionStartRotation, sbdThrowBladeWallStickRotation, num2);
			sbdThrowBladeCenterPosition = sbdThrowBladeWallStickCenterPosition;
			SBD_ApplyThrowBladeDetachedPose(sbdThrowBladeCenterPosition, rotation);
			if (num2 < 1f)
			{
				return;
			}
			sbdThrowBladeWallRotationCorrectionActive = false;
		}
		float num3 = Mathf.Max(0f, sbdStageTimer - sbdThrowBladeWallRotationCorrectionDuration);
		float num4 = SBD_GetThrowBladeWallPrePullDelay();
		if (num3 < num4)
		{
			sbdThrowBladeCenterPosition = sbdThrowBladeWallStickCenterPosition;
			SBD_ApplyThrowBladeDetachedPose(sbdThrowBladeCenterPosition, sbdThrowBladeWallStickRotation);
			return;
		}
		SBD_PlaySlashPullFromWallSEOnce();
		float num5 = SBD_GetThrowBladeWallPrePullDuration();
		float t = ((num5 <= 0f) ? 1f : SBD_EaseOutCubic(Mathf.Clamp01((num3 - num4) / num5)));
		Vector3 vector = Vector3.Lerp(sbdThrowBladeWallStickCenterPosition, sbdThrowBladeWallPrePullCenterPosition, t);
		Quaternion rotation2 = Quaternion.Slerp(sbdThrowBladeWallStickRotation, sbdThrowBladeWallPrePullRotation, t);
		sbdThrowBladeCenterPosition = vector;
		SBD_ApplyThrowBladeDetachedPose(sbdThrowBladeCenterPosition, rotation2);
	}

	private void SBD_ClearThrowBladeWallClip()
	{
		boss15Wand?.SetRedGiantBladeWorldClip(enabled: false, Vector3.zero, Vector3.up);
	}

	private void SBD_UpdateThrowBladeDamage()
	{
		SBD_UpdateSlashDamageByCurrentBladeBox();
	}

	private bool SBD_IsMovingThrowBladePlayerHit(uint layer)
	{
		if (layer == 512)
		{
			return SBD_IsThrowBladeMovingHitStage();
		}
		return false;
	}

	private bool SBD_IsThrowBladeMovingHitStage()
	{
		Boss15SBDStage boss15SBDStage = sbdStage;
		return boss15SBDStage == Boss15SBDStage.ThrowBladeFlying || boss15SBDStage == Boss15SBDStage.ThrowBladeReturn;
	}

	private Vector3 SBD_GetThrowBladeMovingHitKnockbackDirection()
	{
		if (sbdStage == Boss15SBDStage.ThrowBladeFlying)
		{
			return GetSafeDirection(sbdThrowBladeFlyDirection);
		}
		if (sbdStage == Boss15SBDStage.ThrowBladeReturn)
		{
			return SBD_GetThrowBladeReturnMoveDirection();
		}
		return SBD_GetSlashBoxDirection();
	}

	private Vector3 SBD_GetThrowBladeReturnMoveDirection()
	{
		if (HandWandTransform != null)
		{
			Vector3 vector = ((boss15Wand != null) ? SBD_GetRedBladeCenterPosition() : sbdThrowBladeReturnStartPosition);
			Vector3 vector2 = SBD_GetThrowBladeReturnTargetCenterPosition();
			Vector3 vector3 = Tool2D.IgnoreZPoint(vector2 - vector);
			if (vector3.sqrMagnitude > 0.0001f)
			{
				return vector3.normalized;
			}
			Vector3 vector4 = Tool2D.IgnoreZPoint(vector2 - sbdThrowBladeReturnStartPosition);
			if (vector4.sqrMagnitude > 0.0001f)
			{
				return vector4.normalized;
			}
		}
		return -GetSafeDirection(sbdThrowBladeFlyDirection);
	}

	private float SBD_GetThrowBladeHoldDuration()
	{
		float result = Mathf.Max(0f, SBD_ThrowBladeHoldDuration);
		if (!SBD_IsPhase2ThrowBladeVariant())
		{
			return result;
		}
		return sbdThrowBladeHoldRuntimeDuration;
	}

	private bool SBD_IsPlayerInsideLastBladeWaveSector()
	{
		if (!sbdHasLastBladeWaveSector || PlayerMgr.Inst == null)
		{
			return false;
		}
		Vector3 direction = Tool2D.IgnoreZPoint(PlayerMgr.Inst.PlayerPoint - sbdLastBladeWaveOrigin);
		if (!(direction.sqrMagnitude <= 0.0001f))
		{
			return Mathf.Abs(Mathf.DeltaAngle(sbdLastBladeWaveAngle, GetDirectionAngle(direction))) <= sbdLastBladeWaveHalfAngle;
		}
		return true;
	}

	private float SBD_GetLastBladeWaveSpeedAtAngle(float angle)
	{
		float num = 0.5f;
		if (sbdLastBladeWaveHalfAngle > 0f)
		{
			float num2 = Mathf.DeltaAngle(sbdLastBladeWaveAngle, angle);
			num = Mathf.InverseLerp(0f - sbdLastBladeWaveHalfAngle, sbdLastBladeWaveHalfAngle, num2);
			if (Mathf.Abs(num2) > sbdLastBladeWaveHalfAngle)
			{
				num = Mathf.Lerp(num, 0.5f, Mathf.InverseLerp(sbdLastBladeWaveHalfAngle, 180f, Mathf.Abs(num2)));
			}
		}
		return Mathf.Lerp(sbdLastBladeWaveMinAngleSpeed, sbdLastBladeWaveMaxAngleSpeed, num);
	}

	private void SBD_UpdateLastBladeWavePassage()
	{
		if (!SBD_IsPhase2ThrowBladeVariant() || !sbdHasLastBladeWaveSector || sbdLastBladeWavePassageResolved || sbdCurrentSlashIndex < SBD_GetSlashCount() - 1)
		{
			return;
		}
		float num = Mathf.Max(0f, Time.time - sbdLastBladeWaveSpawnTime);
		if (PlayerMgr.Inst == null || num >= sbdLastBladeWaveLifetime)
		{
			sbdLastBladeWavePassageResolved = true;
			return;
		}
		Vector3 direction = Tool2D.IgnoreZPoint(PlayerMgr.Inst.PlayerPoint - sbdLastBladeWaveOrigin);
		float magnitude = direction.magnitude;
		float num2 = SBD_GetLastBladeWaveSpeedAtAngle(GetDirectionAngle(direction));
		float num3 = sbdLastBladeWaveStartRadius + num2 * num;
		float num4 = magnitude - num3;
		float num5 = Mathf.Max(0f, SBD_P2BladeWavePassageTolerance);
		bool num6 = Mathf.Abs(num4) <= num5 || sbdLastBladeWavePreviousRadialGap * num4 <= 0f;
		sbdLastBladeWavePreviousRadialGap = num4;
		if (num6)
		{
			sbdLastBladeWavePassageResolved = true;
			float b = (SBD_IsPlayerInsideLastBladeWaveSector() ? SBD_P2BladeWavePassageExtraTime : SBD_P2BladeWaveOutsideExtraTime);
			sbdThrowBladeReactionEndTime = Time.time + Mathf.Max(0f, b);
		}
	}

	private bool SBD_CanReleaseAfterLastBladeWave()
	{
		if (!SBD_IsPhase2ThrowBladeVariant())
		{
			return true;
		}
		if (sbdHasLastBladeWaveSector && !sbdLastBladeWavePassageResolved)
		{
			return false;
		}
		return Time.time >= sbdThrowBladeReactionEndTime;
	}

	private float SBD_GetThrowBladePlayerKnockback()
	{
		return Mathf.Max(0f, SBD_ThrowBladePlayerKnockback);
	}

	private float SBD_GetThrowBladeSpinSpeed()
	{
		return Mathf.Max(0f, SBD_ThrowBladeSpinSpeed);
	}

	private float SBD_GetThrowBladeRequiredSpinAngle()
	{
		return Mathf.Max(0f, SBD_ThrowBladeSpinCircleCount) * 360f;
	}

	private float SBD_GetThrowBladeSpinDirectionSign()
	{
		return 0f - SBD_GetSlashSweepSign();
	}

	private float SBD_GetThrowBladeSpinSignedSpeed()
	{
		float num = SBD_GetThrowBladeSpinSpeed();
		return ((sbdThrowBladeSpinCurrentSpeed > 0f) ? Mathf.Min(sbdThrowBladeSpinCurrentSpeed, num) : num) * SBD_GetThrowBladeSpinDirectionSign();
	}

	private float SBD_GetThrowBladeFlyingSpinSignedSpeed()
	{
		return sbdThrowBladeFlyingSignedSpinSpeed;
	}

	private float SBD_CalculateThrowBladeWallStickSpinSpeed()
	{
		float num = SBD_ClampThrowBladeWallStickSpinSpeed(SBD_GetThrowBladeSpinSignedSpeed());
		sbdThrowBladeWallStickSpinSpeedAligned = true;
		if (boss15Wand == null || Mathf.Abs(num) <= 0.0001f)
		{
			return num;
		}
		float num2 = SBD_GetThrowBladeFlySpeed();
		if (num2 <= 0f || sbdThrowBladeFlyDirection.sqrMagnitude <= 0.0001f)
		{
			return num;
		}
		float distance = ((SBD_GetThrowBladeMaxFlyDistance() > 0f) ? SBD_GetThrowBladeMaxFlyDistance() : 999f);
		if (!SBD_TryGetThrowBladeWallHit(SBD_GetRedBladeCenterPosition(), sbdThrowBladeFlyDirection, distance, out var hitCenter, out var hitNormal, out var hitDistance))
		{
			return num;
		}
		hitNormal = SBD_GetThrowBladeWallNormalFacingRoom(hitCenter, hitNormal, sbdThrowBladeFlyDirection);
		float num3 = hitDistance / num2;
		if (num3 <= 0.0001f)
		{
			return num;
		}
		Vector3 direction = SBD_GetBladeDirectionForRootRotation(boss15Wand.transform.rotation);
		Vector3 direction2 = SBD_GetThrowBladeWallInsertDirection(hitNormal);
		float num4 = Mathf.Sign(num);
		float num5 = Mathf.Repeat(Mathf.DeltaAngle(GetDirectionAngle(direction), GetDirectionAngle(direction2)) * num4, 360f);
		float num6 = Mathf.Abs(num) * num3;
		float num7 = Mathf.Max(0f, Mathf.Round((num6 - num5) / 360f));
		float num8 = num5 + num7 * 360f;
		if (num8 <= 0.0001f && num6 > 0.0001f)
		{
			num8 = 360f;
		}
		float num9 = num8 / num3 * num4;
		if (SBD_CanUseAdjustedThrowBladeWallStickSpinSpeed(num, num9))
		{
			return num9;
		}
		sbdThrowBladeWallStickSpinSpeedAligned = false;
		return num;
	}

	private bool SBD_CanUseAdjustedThrowBladeWallStickSpinSpeed(float baseSignedSpeed, float adjustedSignedSpeed)
	{
		float num = Mathf.Abs(adjustedSignedSpeed);
		if (num < SBD_GetThrowBladeWallStickMinSpinSpeed() || num > SBD_GetThrowBladeWallStickMaxSpinSpeed())
		{
			return false;
		}
		return Mathf.Abs(num - Mathf.Abs(baseSignedSpeed)) <= SBD_GetThrowBladeWallStickSpinSpeedTolerance();
	}

	private float SBD_ClampThrowBladeWallStickSpinSpeed(float signedSpeed)
	{
		float num = Mathf.Abs(signedSpeed);
		if (num <= 0.0001f)
		{
			return 0f;
		}
		num = Mathf.Clamp(num, SBD_GetThrowBladeWallStickMinSpinSpeed(), SBD_GetThrowBladeWallStickMaxSpinSpeed());
		return num * Mathf.Sign(signedSpeed);
	}

	private Quaternion SBD_GetThrowBladeRotationAfterTime(Quaternion startRotation, float deltaTime)
	{
		return Quaternion.AngleAxis(SBD_GetThrowBladeFlyingSpinSignedSpeed() * Mathf.Max(0f, deltaTime), Vector3.forward) * startRotation;
	}

	private Quaternion SBD_GetThrowBladeWallStickRotation(Quaternion rotation, Vector3 wallHitNormal)
	{
		return SBD_GetThrowBladeWallStickRotation(rotation, wallHitNormal, sbdThrowBladeWallInsertAngleOffset);
	}

	private Quaternion SBD_GetThrowBladeWallStickRotation(Quaternion rotation, Vector3 wallHitNormal, float insertAngleOffset)
	{
		Vector3 direction = SBD_GetBladeDirectionForRootRotation(rotation);
		Vector3 direction2 = SBD_GetThrowBladeWallInsertDirection(wallHitNormal, insertAngleOffset);
		return Quaternion.AngleAxis(Mathf.DeltaAngle(GetDirectionAngle(direction), GetDirectionAngle(direction2)), Vector3.forward) * rotation;
	}

	private Vector3 SBD_GetThrowBladeWallInsertDirection(Vector3 wallHitNormal)
	{
		return SBD_GetThrowBladeWallInsertDirection(wallHitNormal, sbdThrowBladeWallInsertAngleOffset);
	}

	private Vector3 SBD_GetThrowBladeWallInsertDirection(Vector3 wallHitNormal, float insertAngleOffset)
	{
		Vector3 safeDirection = GetSafeDirection((wallHitNormal.sqrMagnitude > 0.0001f) ? (-wallHitNormal) : sbdThrowBladeFlyDirection);
		if (Mathf.Abs(insertAngleOffset) <= 0.0001f)
		{
			return safeDirection;
		}
		return GetSafeDirection(Quaternion.AngleAxis(insertAngleOffset, Vector3.forward) * safeDirection);
	}

	private Vector3 SBD_GetThrowBladeWallStickCenterPosition(Vector3 wallHitPoint, Vector3 wallHitNormal)
	{
		return SBD_GetThrowBladeWallStickCenterPosition(wallHitPoint, wallHitNormal, SBD_GetThrowBladeWallInsertDepth(), sbdThrowBladeWallInsertAngleOffset);
	}

	private Vector3 SBD_GetThrowBladeWallStickCenterPosition(Vector3 wallHitPoint, Vector3 wallHitNormal, float insertDepth, float insertAngleOffset)
	{
		Vector3 wallHitNormal2 = SBD_GetThrowBladeWallNormalFacingRoom(wallHitPoint, wallHitNormal, sbdThrowBladeFlyDirection);
		Vector3 vector = SBD_GetThrowBladeWallInsertDirection(wallHitNormal2, insertAngleOffset);
		Vector3 result = Tool2D.IgnoreZPoint(wallHitPoint) + vector * Mathf.Max(0f, insertDepth);
		result.z = wallHitPoint.z;
		return result;
	}

	private Quaternion SBD_PrepareThrowBladeWallStickPose(Vector3 wallHitPoint, Vector3 wallHitNormal, Quaternion impactRotation)
	{
		sbdThrowBladeWallStickCenterPosition = SBD_GetThrowBladeWallStickCenterPosition(wallHitPoint, wallHitNormal);
		sbdThrowBladeWallStickRotation = SBD_GetThrowBladeWallStickRotation(impactRotation, wallHitNormal);
		sbdThrowBladeWallStickPosePrepared = true;
		return SBD_GetThrowBladeInitialWallStickRotation(impactRotation, sbdThrowBladeWallStickRotation);
	}

	private Quaternion SBD_GetThrowBladeInitialWallStickRotation(Quaternion impactRotation, Quaternion targetRotation)
	{
		SBD_ClearThrowBladeWallRotationCorrection();
		float num = SBD_GetThrowBladeWallStickRotationLerpDuration();
		if (!sbdThrowBladeWallStickSpinSpeedAligned && num > 0f && Quaternion.Angle(impactRotation, targetRotation) > 0.25f)
		{
			sbdThrowBladeWallRotationCorrectionActive = true;
			sbdThrowBladeWallRotationCorrectionStartRotation = impactRotation;
			sbdThrowBladeWallRotationCorrectionDuration = num;
			return impactRotation;
		}
		return targetRotation;
	}

	private void SBD_ClearThrowBladeWallRotationCorrection()
	{
		sbdThrowBladeWallRotationCorrectionActive = false;
		sbdThrowBladeWallRotationCorrectionStartRotation = Quaternion.identity;
		sbdThrowBladeWallRotationCorrectionDuration = 0f;
	}

	private Vector3 SBD_GetBladeDirectionForRootRotation(Quaternion rootRotation)
	{
		if (boss15Wand == null)
		{
			return GetSafeDirection(rootRotation * Vector3.up);
		}
		Transform transform = SBD_GetRedBladeAnchorTransform();
		if (transform == null)
		{
			return GetSafeDirection(rootRotation * Vector3.up);
		}
		Quaternion quaternion = Quaternion.Inverse(boss15Wand.transform.rotation) * transform.rotation;
		return GetSafeDirection(rootRotation * (quaternion * Vector3.up));
	}

	private float SBD_GetThrowBladeReleaseAngle()
	{
		return Mathf.Clamp(SBD_ThrowBladeReleaseAngle, 0.01f, 180f);
	}

	private float SBD_GetThrowBladePrepareRetreatMoveSpeedRatio()
	{
		return Mathf.Max(0f, SBD_ThrowBladePrepareRetreatMoveSpeedRatio);
	}

	private float SBD_GetThrowBladeFlySpeed()
	{
		return Mathf.Max(0f, SBD_ThrowBladeFlySpeed) * sbdThrowBladeWallDistanceSpeedRatio;
	}

	private float SBD_GetThrowBladePlayerSpeedReduction(float playerDistance, float baseSpeed)
	{
		float num = Mathf.Max(0f, SBD_ThrowBladePlayerSlowDistance);
		if (num <= 0f || baseSpeed <= 0f)
		{
			return 0f;
		}
		float num2 = 1f - Mathf.Clamp01(playerDistance / num);
		return Mathf.Min(Mathf.Max(0f, SBD_ThrowBladePlayerMaxSpeedReduction), baseSpeed * 0.75f) * num2;
	}

	private float SBD_GetThrowBladeProtectedFlySpeed()
	{
		float num = SBD_GetThrowBladeFlySpeed();
		if (PlayerMgr.Inst == null)
		{
			return num;
		}
		float magnitude = Tool2D.IgnoreZPoint(PlayerMgr.Inst.PlayerPoint - sbdThrowBladeCenterPosition).magnitude;
		float num2 = SBD_GetThrowBladePlayerSpeedReduction(magnitude, num);
		if (num2 > 0f)
		{
			sbdThrowBladeWallStickSpinSpeedAligned = false;
		}
		return num - num2;
	}

	private void SBD_CacheThrowBladeWallDistanceSpeedRatio()
	{
		sbdThrowBladeWallDistanceSpeedRatio = 1f;
		float num = Mathf.Max(0f, SBD_ThrowBladeSpeedReferenceDistance);
		float distance = ((SBD_GetThrowBladeMaxFlyDistance() > 0f) ? SBD_GetThrowBladeMaxFlyDistance() : 999f);
		if (!(num <= 0f) && SBD_TryGetThrowBladeWallHit(sbdThrowBladeCenterPosition, sbdThrowBladeFlyDirection, distance, out var _, out var _, out var hitDistance))
		{
			float min = Mathf.Clamp(SBD_ThrowBladeMinFlySpeedRatio, 0.01f, 1f);
			float max = Mathf.Max(1f, SBD_ThrowBladeMaxFlySpeedRatio);
			sbdThrowBladeWallDistanceSpeedRatio = Mathf.Clamp(hitDistance / num, min, max);
		}
	}

	private float SBD_GetThrowBladeReleaseSelfKnockbackSpeed()
	{
		return Mathf.Max(0f, SBD_ThrowBladeReleaseSelfKnockbackSpeed);
	}

	private float SBD_GetThrowBladeReleaseSelfKnockbackDuration()
	{
		return Mathf.Max(0f, SBD_ThrowBladeReleaseSelfKnockbackDuration);
	}

	private float SBD_GetThrowBladeBossBoundsPadding()
	{
		return Mathf.Max(0f, SBD_ThrowBladeBossBoundsPadding) + Mathf.Max(0f, GetBodyColliderRadius());
	}

	private float SBD_GetThrowBladeWallHoldDuration()
	{
		return Mathf.Max(0f, SBD_ThrowBladeWallHoldDuration);
	}

	private float SBD_GetThrowBladeWallHoldRequiredDuration()
	{
		return SBD_GetThrowBladeWallHoldDuration() + Mathf.Max(0f, sbdThrowBladeWallRotationCorrectionDuration);
	}

	private float SBD_GetThrowBladeReturnDuration()
	{
		return Mathf.Max(Mathf.Max(0f, SBD_ThrowBladeReturnDuration), sbdThrowBladeReturnRuntimeDuration);
	}

	private float SBD_GetThrowBladeReturnSpinCircleCount()
	{
		return Mathf.Max(0f, SBD_ThrowBladeReturnSpinCircleCount);
	}

	private float SBD_GetThrowBladeReturnFadeOutDuration()
	{
		return Mathf.Max(Mathf.Max(0f, SBD_ThrowBladeReturnFadeOutDuration), SBD_ThrowBladeCatchLowerDuration);
	}

	private float SBD_GetThrowBladeMaxFlyDistance()
	{
		return Mathf.Max(0f, SBD_ThrowBladeMaxFlyDistance);
	}

	private float SBD_GetThrowBladeWallInsertDepth()
	{
		return Mathf.Max(0f, SBD_ThrowBladeWallInsertDepth);
	}

	private float SBD_GetThrowBladeWallInsertRandomAngle()
	{
		return Mathf.Clamp(SBD_ThrowBladeWallInsertRandomAngle, 0f, 45f);
	}

	private float SBD_GetThrowBladeWallStickSpinSpeedTolerance()
	{
		return Mathf.Max(0f, SBD_ThrowBladeWallStickSpinSpeedTolerance);
	}

	private float SBD_GetThrowBladeWallStickMinSpinSpeed()
	{
		return Mathf.Max(0f, SBD_ThrowBladeWallStickMinSpinSpeed);
	}

	private float SBD_GetThrowBladeWallStickMaxSpinSpeed()
	{
		return Mathf.Max(SBD_GetThrowBladeWallStickMinSpinSpeed(), SBD_ThrowBladeWallStickMaxSpinSpeed);
	}

	private float SBD_GetThrowBladeWallStickRotationLerpDuration()
	{
		return Mathf.Max(0f, SBD_ThrowBladeWallStickRotationLerpDuration);
	}

	private float SBD_GetRandomThrowBladeWallInsertAngleOffset()
	{
		float num = SBD_GetThrowBladeWallInsertRandomAngle();
		if (!(num <= 0f))
		{
			return UnityEngine.Random.Range(0f - num, num);
		}
		return 0f;
	}

	private float SBD_GetThrowBladeWallPrePullDelay()
	{
		return Mathf.Max(0f, SBD_ThrowBladeWallPrePullDelay);
	}

	private float SBD_GetThrowBladeWallPrePullDuration()
	{
		return Mathf.Max(0f, SBD_ThrowBladeWallPrePullDuration);
	}

	private float SBD_GetThrowBladeWallPrePullDistance()
	{
		return Mathf.Max(0f, SBD_ThrowBladeWallPrePullDistance);
	}

	private float SBD_GetThrowBladeWallPrePullAngleReduceRatio()
	{
		float num = Mathf.Clamp01(SBD_ThrowBladeWallPrePullAngleReduceRatioMin);
		float maxInclusive = Mathf.Max(num, Mathf.Clamp01(SBD_ThrowBladeWallPrePullAngleReduceRatioMax));
		return UnityEngine.Random.Range(num, maxInclusive);
	}

	private int SBD_GetThrowBladeWallHitMissileCount()
	{
		return Mathf.Max(0, SBD_ThrowBladeWallHitMissileCount);
	}

	private int SBD_GetThrowBladeWallHitMissileReboundCount()
	{
		return Mathf.Max(0, SBD_ThrowBladeWallHitMissileReboundCount);
	}

	private float SBD_GetThrowBladeWallHitMissileSpeed()
	{
		float num = Mathf.Max(0f, SBD_ThrowBladeWallHitMissileSpeedMin);
		float maxInclusive = Mathf.Max(num, SBD_ThrowBladeWallHitMissileSpeedMax);
		return UnityEngine.Random.Range(num, maxInclusive);
	}

	private float SBD_GetThrowBladeWallHitMissileMiddleSpeed()
	{
		float num = Mathf.Max(0f, SBD_ThrowBladeWallHitMissileSpeedMin);
		float num2 = Mathf.Max(num, SBD_ThrowBladeWallHitMissileSpeedMax);
		return (num + num2) * 0.5f;
	}

	private float SBD_GetThrowBladeWallHitMissileRandomAngle()
	{
		return Mathf.Clamp(SBD_ThrowBladeWallHitMissileRandomAngle, 0f, 360f);
	}

	private float SBD_GetThrowBladeWallHitMissileMinWallDistance()
	{
		return Mathf.Max(0f, SBD_ThrowBladeWallHitMissileSpawnCenterDistance);
	}

	private float SBD_GetThrowBladeWallHitMissileWallClearanceEpsilon()
	{
		return 0.05f;
	}

	private float SBD_GetThrowBladeWallHitEffectScale()
	{
		return Mathf.Max(0f, SBD_ThrowBladeWallHitEffectScale);
	}

	private float SBD_GetThrowBladeWallHitEffectHeight()
	{
		return -0.5f;
	}

	private bool SBD_TryGetSlashBox(out Vector3 center, out Vector3 direction, out float length, out float width)
	{
		length = SBD_GetSlashBoxLength();
		width = SBD_GetSlashBoxWidth();
		if (length <= 0f || width <= 0f)
		{
			center = Vector3.zero;
			direction = Vector3.right;
			return false;
		}
		direction = SBD_GetSlashBoxDirection();
		center = SBD_GetSlashBoxCenterPoint(direction);
		return true;
	}

	private Vector3 SBD_GetSlashBoxDirection()
	{
		Transform transform = SBD_GetRedBladeAnchorTransform();
		if (transform != null)
		{
			return GetSafeDirection(transform.up);
		}
		return GetDirectionByAngle(SBD_GetCurrentSlashVisualAngle());
	}

	private Vector3 SBD_GetSlashBoxCenterPoint(Vector3 direction)
	{
		Vector3 vector = GetSafeDirection(direction) * Mathf.Max(0f, SBD_SlashBoxForwardOffset);
		if (SBD_GetRedBladeAnchorTransform() != null)
		{
			return Tool2D.IgnoreZPoint(SBD_GetRedBladeCenterPosition()) + vector;
		}
		float num = SBD_GetCurrentSlashVisualProgress();
		Vector3 positionOffset = Vector3.Lerp(sbdWandVisualStartPositionOffset, sbdWandVisualEndPositionOffset, num);
		positionOffset += sbdWandInertiaPositionOffset * SBD_EaseInCubic(num);
		return Tool2D.IgnoreZPoint(SBD_GetWandPosition(direction, positionOffset)) + vector;
	}

	private Transform SBD_GetRedBladeAnchorTransform()
	{
		if (boss15Wand == null)
		{
			return null;
		}
		if (!(boss15Wand.RedBladeRotateCenter != null))
		{
			return boss15Wand.transform;
		}
		return boss15Wand.RedBladeRotateCenter;
	}

	private float SBD_GetCurrentSlashVisualProgress()
	{
		float num = SBD_GetWandSlashDuration();
		if (!(num <= 0f))
		{
			return SBD_EaseOutCubic(Mathf.Clamp01(sbdStageTimer / num));
		}
		return 1f;
	}

	private float SBD_GetCurrentSlashVisualAngle()
	{
		return Mathf.Lerp(SBD_GetVisualSlashArcStartAngle(), SBD_GetVisualSlashArcEndAngle(), SBD_GetCurrentSlashVisualProgress());
	}

	private Vector3 SBD_GetSlashBoxHalfSize(float length, float width)
	{
		return new Vector3(Mathf.Max(0f, length) * 0.5f, Mathf.Max(0f, width) * 0.5f, 1f);
	}

	private Quaternion SBD_GetSlashBoxRotation(Vector3 direction)
	{
		return Quaternion.Euler(0f, 0f, GetDirectionAngle(direction));
	}

	private void SBD_EnterSlashGapOrEndDelayStage()
	{
		sbdCurrentSlashIndex++;
		if (sbdCurrentSlashIndex >= SBD_GetSlashCount())
		{
			SBD_EnterThrowBladeHoldStage();
			return;
		}
		sbdStage = Boss15SBDStage.SlashGap;
		sbdStageTimer = 0f;
		sbdPreparedSlashStartDirection = sbdCurrentSlashDirection;
	}

	private void SBD_UpdateSlashGapStage()
	{
		sbdStageTimer += Time.deltaTime;
		SBD_UpdateMoveSpeedRatio(1f);
		SBD_MoveToPlayerByCurrentRatio();
		SBD_UpdateWandHoldMotion(SBD_GetVisualSlashArcEndAngle(), sbdWandVisualEndPositionOffset);
		SBD_UpdatePreparedSlashDirectionToPlayer();
		SetBossFaceDirection(sbdPreparedSlashStartDirection);
		if (sbdStageTimer >= SBD_GetSlashGapDuration())
		{
			SBD_EnterContinuousSlashStage();
		}
	}

	private void SBD_EnterThrowBladeHoldStage()
	{
		if (!SBD_CanUseThrowBladeFinisher())
		{
			SBD_EnterEndDelayStage();
			return;
		}
		sbdStage = Boss15SBDStage.ThrowBladeHold;
		sbdThrowBladeHoldRuntimeDuration = Mathf.Max(0f, SBD_P2ThrowBladeHoldDuration);
		sbdStageTimer = 0f;
		sbdCurrentMoveSpeedRatio = 0f;
		SBD_KillWandMotionTween();
		SBD_CaptureThrowBladeOrbitPose();
		SBD_UpdateThrowBladeBossMotion();
		SBD_ApplyThrowBladeOrbitPose();
		if (SBD_GetThrowBladeHoldDuration() <= 0f)
		{
			SBD_EnterThrowBladeSpinStage();
		}
	}

	private void SBD_UpdateThrowBladeHoldStage()
	{
		sbdStageTimer += Time.deltaTime;
		SBD_UpdateThrowBladeBossMotion();
		SBD_ApplyThrowBladeOrbitPose();
		if (sbdStageTimer >= SBD_GetThrowBladeHoldDuration())
		{
			SBD_EnterThrowBladeSpinStage();
		}
	}

	private void SBD_EnterThrowBladeSpinStage()
	{
		if (!SBD_CanUseThrowBladeFinisher())
		{
			SBD_EnterEndDelayStage();
			return;
		}
		sbdStage = Boss15SBDStage.ThrowBladeSpin;
		sbdStageTimer = 0f;
		sbdThrowBladeSpinAccumulatedAngle = 0f;
		sbdThrowBladeSpinCurrentSpeed = 0f;
		SBD_ResetSlashDamageRuntime();
		SBD_UpdateThrowBladeBossMotion();
		SBD_PlayBladeParticles();
		SBD_ApplyThrowBladeOrbitPose();
		if (SBD_GetThrowBladeRequiredSpinAngle() <= 0f || SBD_GetThrowBladeSpinSpeed() <= 0f)
		{
			SBD_EnterThrowBladeReleaseWaitStage();
		}
	}

	private void SBD_UpdateThrowBladeSpinStage()
	{
		sbdStageTimer += Time.deltaTime;
		SBD_UpdateThrowBladeBossMotion();
		SBD_RotateThrowBladeOrbit(Time.deltaTime, stopAtRequiredCircleCount: true);
		if (sbdThrowBladeSpinAccumulatedAngle >= SBD_GetThrowBladeRequiredSpinAngle())
		{
			SBD_EnterThrowBladeReleaseWaitStage();
		}
	}

	private void SBD_EnterThrowBladeReleaseWaitStage()
	{
		if (!SBD_CanUseThrowBladeFinisher())
		{
			SBD_EnterEndDelayStage();
			return;
		}
		sbdStage = Boss15SBDStage.ThrowBladeReleaseWait;
		sbdStageTimer = 0f;
		SBD_UpdateThrowBladeBossMotion();
		SBD_ApplyThrowBladeOrbitPose();
		if (SBD_GetThrowBladeSpinSpeed() <= 0f || SBD_IsThrowBladeFacingPlayer())
		{
			SBD_EnterThrowBladeFlyingStage();
		}
	}

	private void SBD_UpdateThrowBladeReleaseWaitStage()
	{
		sbdStageTimer += Time.deltaTime;
		SBD_UpdateThrowBladeBossMotion();
		float directionAngle = GetDirectionAngle(SBD_GetThrowBladeBladeDirection());
		float directionAngle2 = GetDirectionAngle(SBD_GetThrowBladeDirectionToPlayer());
		float num = sbdThrowBladeOrbitAngle;
		SBD_RotateThrowBladeOrbit(Time.deltaTime, stopAtRequiredCircleCount: false);
		float directionAngle3 = GetDirectionAngle(SBD_GetThrowBladeDirectionToPlayer());
		if (SBD_GetThrowBladeSpinSpeed() <= 0f || SBD_IsThrowBladeFacingPlayer() || SBD_DidThrowBladeSweepPastPlayer(directionAngle, directionAngle2, directionAngle3, sbdThrowBladeOrbitAngle - num))
		{
			SBD_EnterThrowBladeFlyingStage();
		}
	}

	private bool SBD_DidThrowBladeSweepPastPlayer(float startBladeAngle, float startTargetAngle, float targetAngle, float signedSweep)
	{
		float num = SBD_GetThrowBladeReleaseAngle();
		if (Mathf.Abs(Mathf.DeltaAngle(startBladeAngle, startTargetAngle)) <= num)
		{
			return true;
		}
		if (Mathf.Abs(signedSweep) <= 0.0001f)
		{
			return false;
		}
		float num2 = Mathf.Sign(signedSweep);
		float num3 = Mathf.Repeat((startTargetAngle - startBladeAngle) * num2, 360f);
		float num4 = Mathf.DeltaAngle(startTargetAngle, targetAngle) * num2;
		return num3 <= Mathf.Max(0f, Mathf.Abs(signedSweep) - num4) + num;
	}

	private void SBD_EnterThrowBladeFlyingStage()
	{
		if (!SBD_CanReleaseAfterLastBladeWave())
		{
			return;
		}
		if (!SBD_CanUseThrowBladeFinisher())
		{
			SBD_EnterEndDelayStage();
			return;
		}
		sbdHandReleaseTime = Time.time;
		sbdHandReleaseOffset = ((HandTransform != null) ? (HandTransform.position - base.transform.position) : Vector3.zero);
		sbdHandReleaseUp = ((HandTransform != null) ? (Quaternion.Euler(0f, 0f, 0f - HandGripAngleOffset) * HandTransform.up) : Vector3.up);
		sbdStage = Boss15SBDStage.ThrowBladeFlying;
		Boss15_StartSubHandSwordRelease();
		sbdStageTimer = 0f;
		sbdThrowBladeFlyDistance = 0f;
		sbdThrowBladeCenterPosition = SBD_GetRedBladeCenterPosition();
		sbdThrowBladeFlyDirection = SBD_GetThrowBladeReleaseDirection();
		SBD_CacheThrowBladeWallDistanceSpeedRatio();
		SBD_ClearThrowBladeWallHit();
		SBD_ClearThrowBladeWallClip();
		sbdThrowBladeWallInsertAngleOffset = SBD_GetRandomThrowBladeWallInsertAngleOffset();
		sbdThrowBladeFlyingSignedSpinSpeed = SBD_CalculateThrowBladeWallStickSpinSpeed();
		SBD_StartThrowBladeReleaseSelfKnockback();
		SBD_ResetSlashDamageRuntime();
		SBD_UpdateThrowBladeBossMotion();
		SBD_ApplyThrowBladeDetachedPose(sbdThrowBladeCenterPosition, boss15Wand.transform.rotation);
		SBD_PlayBladeParticles();
		SBD_PlayBladeRotateParticle();
		boss15Wand?.StopOffhandMoveFadeParticle();
		if (SBD_GetThrowBladeFlySpeed() <= 0f)
		{
			SBD_EnterThrowBladeWallHoldStage();
		}
	}

	private void SBD_UpdateThrowBladeFlyingStage()
	{
		float num = Mathf.Min(Time.deltaTime, 1f / 30f);
		sbdStageTimer += num;
		SBD_UpdateThrowBladeBossMotion();
		if (boss15Wand == null)
		{
			SBD_EnterEndDelayStage();
			return;
		}
		float num2 = SBD_GetThrowBladeProtectedFlySpeed();
		float num3 = num2 * num;
		Vector3 vector = sbdThrowBladeCenterPosition;
		SBD_BladeDamagePose start = SBD_CaptureBladeDamagePose(vector);
		float num4 = SBD_GetThrowBladeFlyingSpinSignedSpeed();
		Vector3 vector2 = vector + sbdThrowBladeFlyDirection * num3;
		Quaternion rotation = SBD_GetThrowBladeRotationAfterTime(boss15Wand.transform.rotation, num);
		if (SBD_TryGetThrowBladeWallHit(vector, sbdThrowBladeFlyDirection, num3, out var hitCenter, out var hitNormal, out var hitDistance))
		{
			hitNormal = SBD_GetThrowBladeWallNormalFacingRoom(hitCenter, hitNormal, sbdThrowBladeFlyDirection);
			float num5 = ((num2 <= 0f) ? 0f : (hitDistance / num2));
			Quaternion quaternion = SBD_GetThrowBladeRotationAfterTime(boss15Wand.transform.rotation, num5);
			SBD_SweepBladeDamage(start, SBD_GetDetachedBladeDamagePose(hitCenter, quaternion), num4 * num5);
			SBD_SetThrowBladeWallHit(hitCenter, hitNormal);
			quaternion = SBD_PrepareThrowBladeWallStickPose(hitCenter, sbdThrowBladeWallHitNormal, quaternion);
			SBD_PlayThrowBladeWallHitEffects(sbdThrowBladeFlyDirection);
			sbdThrowBladeCenterPosition = sbdThrowBladeWallStickCenterPosition;
			SBD_ApplyThrowBladeDetachedPose(sbdThrowBladeCenterPosition, quaternion);
			SBD_EnterThrowBladeWallHoldStage();
			return;
		}
		sbdThrowBladeFlyDistance += num3;
		if (SBD_GetThrowBladeMaxFlyDistance() > 0f && sbdThrowBladeFlyDistance >= SBD_GetThrowBladeMaxFlyDistance())
		{
			float num6 = sbdThrowBladeFlyDistance - SBD_GetThrowBladeMaxFlyDistance();
			sbdThrowBladeCenterPosition = vector2 - sbdThrowBladeFlyDirection * Mathf.Max(0f, num6);
			float num7 = Mathf.Max(0f, num3 - num6);
			float num8 = ((num2 <= 0f) ? 0f : (num7 / num2));
			Quaternion rotation2 = SBD_GetThrowBladeRotationAfterTime(boss15Wand.transform.rotation, num8);
			SBD_ApplyThrowBladeDetachedPose(sbdThrowBladeCenterPosition, rotation2);
			SBD_SweepBladeDamage(start, SBD_CaptureBladeDamagePose(sbdThrowBladeCenterPosition), num4 * num8);
			SBD_EnterThrowBladeWallHoldStage();
		}
		else
		{
			sbdThrowBladeCenterPosition = vector2;
			SBD_ApplyThrowBladeDetachedPose(sbdThrowBladeCenterPosition, rotation);
			SBD_SweepBladeDamage(start, SBD_CaptureBladeDamagePose(sbdThrowBladeCenterPosition), num4 * num);
		}
	}

	private void SBD_EnterThrowBladeWallHoldStage()
	{
		if (!SBD_CanUseThrowBladeFinisher())
		{
			SBD_EnterEndDelayStage();
			return;
		}
		sbdStage = Boss15SBDStage.ThrowBladeWallHold;
		sbdStageTimer = 0f;
		sbdThrowBladeCenterPosition = (sbdThrowBladeWallStickPosePrepared ? sbdThrowBladeWallStickCenterPosition : SBD_GetRedBladeCenterPosition());
		SBD_PrepareThrowBladeWallPrePullPose();
		SBD_UpdateThrowBladeBossMotion();
		SBD_ApplyThrowBladeWallClip();
		SBD_StopBladeParticles();
		SBD_StopBladeRotateParticle();
		boss15Wand?.StopOffhandMoveFadeParticle();
	}

	private void SBD_UpdateThrowBladeWallHoldStage()
	{
		sbdStageTimer += Time.deltaTime;
		SBD_UpdateThrowBladeBossMotion();
		SBD_UpdateThrowBladeWallPrePullMotion();
		SBD_UpdateThrowBladeDamage();
		if (sbdStageTimer >= SBD_GetThrowBladeWallHoldRequiredDuration())
		{
			SBD_EnterThrowBladeReturnStage();
		}
	}

	private float SBD_GetThrowBladeReturnSpinSignedAngle(float returnDistance)
	{
		float num = Mathf.Max(1f, returnDistance / Mathf.Max(0.01f, SBD_ThrowBladeReturnSpinReferenceDistance));
		return Mathf.Ceil(SBD_GetThrowBladeReturnSpinCircleCount() * num) * 360f * SBD_GetThrowBladeSpinDirectionSign();
	}

	private float SBD_GetThrowBladeReturnProgress(float progress, float endSlope)
	{
		progress = Mathf.Clamp01(progress);
		return Mathf.Lerp(SBD_EaseOutCubic(progress), progress, Mathf.Clamp01(endSlope));
	}

	private Quaternion SBD_GetThrowBladeReturnRotation(float progress)
	{
		float num = SBD_GetThrowBladeReturnProgress(progress, sbdThrowBladeReturnRotationEndSlope);
		return Quaternion.AngleAxis(sbdThrowBladeReturnAngleTravel * num, Vector3.forward) * sbdThrowBladeReturnStartRotation;
	}

	private void SBD_CacheThrowBladeCatchMotion(float returnDistance)
	{
		sbdThrowBladeReturnAngleTravel = Mathf.DeltaAngle(sbdThrowBladeReturnStartRotation.eulerAngles.z, HandWandTransform.rotation.eulerAngles.z) + sbdThrowBladeReturnSpinSignedAngle;
		float num = Mathf.Max(0.0001f, SBD_GetThrowBladeReturnDuration());
		float num2 = Mathf.Max(0f, SBD_ThrowBladeCatchBrakeDuration);
		float num3 = Mathf.Clamp(SBD_ThrowBladeCatchOvershootAngle, 0f, 60f);
		float num4 = ((num2 <= 0f) ? 0f : (2f * num3 / num2));
		if (Mathf.Abs(sbdThrowBladeReturnSpinSignedAngle) > 0.0001f)
		{
			num4 = Mathf.Max(num4, Mathf.Max(0f, SBD_ThrowBladeReturnMinSpinSpeed));
			float num5 = Mathf.Ceil(Mathf.Max(0f, num4 * num - Mathf.Abs(sbdThrowBladeReturnAngleTravel)) / 360f) * 360f * Mathf.Sign(sbdThrowBladeReturnSpinSignedAngle);
			sbdThrowBladeReturnSpinSignedAngle += num5;
			sbdThrowBladeReturnAngleTravel += num5;
		}
		float num6 = Mathf.Abs(sbdThrowBladeReturnAngleTravel);
		float num7 = Mathf.Min(num4, num6 / num);
		sbdThrowBladeReturnRotationEndSlope = ((num6 <= 0.0001f) ? 0f : (num7 * num / num6));
		sbdThrowBladeCatchRuntimeBrakeDuration = ((num7 <= 0.0001f) ? 0f : Mathf.Min(num2, 2f * num3 / num7));
		sbdThrowBladeCatchRuntimeAngle = num7 * sbdThrowBladeCatchRuntimeBrakeDuration * 0.5f * Mathf.Sign(sbdThrowBladeReturnAngleTravel);
		sbdThrowBladeCatchRuntimeReboundDuration = Mathf.Max(Mathf.Max(0f, SBD_ThrowBladeCatchReboundDuration), sbdThrowBladeCatchRuntimeBrakeDuration * 0.75f);
		sbdThrowBladeReturnFadeStartDistance = Mathf.Min(returnDistance, Mathf.Max(0.01f, SBD_ThrowBladeReturnBladeFadeDistance));
		sbdThrowBladeReturnFadeProgress = 0f;
		sbdThrowBladeCatchRecoilDirection = GetSafeDirection(SBD_GetThrowBladeReturnTargetCenterPosition() - sbdThrowBladeReturnStartPosition);
		sbdThrowBladeCatchRecoilTimer = 0f;
	}

	private void SBD_EnterThrowBladeReturnStage()
	{
		if (boss15Wand == null || HandWandTransform == null)
		{
			Boss15_EnterWandFollowHandState();
			EndCurrentCastingSkill(0f - SBD_GetSkillEndBonusWaitTime());
			return;
		}
		SBD_PlaySlashPullFromWallSEOnce();
		sbdStage = Boss15SBDStage.ThrowBladeReturn;
		sbdStageTimer = 0f;
		sbdThrowBladeReturnStartPosition = SBD_GetRedBladeCenterPosition();
		float magnitude = Tool2D.IgnoreZPoint(SBD_GetThrowBladeReturnTargetCenterPosition() - sbdThrowBladeReturnStartPosition).magnitude;
		sbdThrowBladeReturnRuntimeDuration = magnitude / Mathf.Max(0.01f, SBD_ThrowBladeReturnSpeed);
		sbdThrowBladeReturnStartRotation = boss15Wand.transform.rotation;
		sbdThrowBladeReturnSpinSignedAngle = SBD_GetThrowBladeReturnSpinSignedAngle(magnitude);
		SBD_CacheThrowBladeCatchMotion(magnitude);
		sbdThrowBladeCenterPosition = sbdThrowBladeReturnStartPosition;
		sbdThrowBladeReturnParticlesStarted = false;
		SBD_ClearThrowBladeReleaseSelfKnockback();
		SBD_ResetSlashDamageRuntime();
		SBD_UpdateThrowBladeBossMotion();
		SBD_StopBladeParticles(clear: true);
		SBD_StopBladeRotateParticle(clear: true);
		SBD_ClearThrowBladeWallClip();
		boss15Wand.StopOffhandMoveFadeParticle();
		if (SBD_GetThrowBladeReturnDuration() <= 0f)
		{
			SBD_FinishThrowBladeReturn();
		}
	}

	private void SBD_UpdateThrowBladeReturnStage()
	{
		float num = Mathf.Min(Time.deltaTime, 1f / 30f);
		float num2 = sbdStageTimer;
		sbdStageTimer += num;
		SBD_UpdateThrowBladeBossMotion();
		if (boss15Wand == null || HandWandTransform == null)
		{
			SBD_FinishThrowBladeReturn();
			return;
		}
		float num3 = SBD_GetThrowBladeReturnDuration();
		SBD_BladeDamagePose start = SBD_CaptureBladeDamagePose(sbdThrowBladeCenterPosition);
		float progress = ((num3 <= 0f) ? 1f : Mathf.Clamp01(num2 / num3));
		float num4 = ((num3 <= 0f) ? 1f : Mathf.Clamp01(sbdStageTimer / num3));
		float num5 = SBD_GetThrowBladeReturnProgress(num4, 0.25f);
		Vector3 vector = SBD_GetThrowBladeReturnTargetCenterPosition();
		sbdThrowBladeCenterPosition = Vector3.Lerp(sbdThrowBladeReturnStartPosition, vector, num5);
		SBD_ApplyThrowBladeDetachedPose(sbdThrowBladeCenterPosition, SBD_GetThrowBladeReturnRotation(num4));
		if (num5 > 0f && sbdThrowBladeReturnFadeProgress <= 0f)
		{
			SBD_StartThrowBladeReturnParticles();
		}
		SBD_UpdateThrowBladeReturnVisual(vector);
		if (sbdThrowBladeReturnFadeProgress < 1f)
		{
			float signedAngle = sbdThrowBladeReturnAngleTravel * (SBD_GetThrowBladeReturnProgress(num4, sbdThrowBladeReturnRotationEndSlope) - SBD_GetThrowBladeReturnProgress(progress, sbdThrowBladeReturnRotationEndSlope));
			SBD_SweepBladeDamage(start, SBD_CaptureBladeDamagePose(sbdThrowBladeCenterPosition), signedAngle);
		}
		if (num4 >= 1f)
		{
			SBD_FinishThrowBladeReturn(Mathf.Max(0f, sbdStageTimer - num3));
		}
	}

	private void SBD_UpdateThrowBladeReturnVisual(Vector3 targetCenter)
	{
		float magnitude = Tool2D.IgnoreZPoint(targetCenter - sbdThrowBladeCenterPosition).magnitude;
		float num = Mathf.Min(0.2f, sbdThrowBladeReturnFadeStartDistance * 0.25f);
		float num2 = ((sbdThrowBladeReturnFadeStartDistance <= 0.0001f) ? 1f : Mathf.Clamp01((sbdThrowBladeReturnFadeStartDistance - magnitude) / Mathf.Max(0.0001f, sbdThrowBladeReturnFadeStartDistance - num)));
		if (!(num2 <= sbdThrowBladeReturnFadeProgress))
		{
			sbdThrowBladeReturnFadeProgress = num2;
			SBD_StopBladeParticles(num2 >= 1f);
			SBD_StopBladeRotateParticle(num2 >= 1f);
			boss15Wand.SetRedGiantBladeVisualProgress(SBS_EaseInOut(num2));
		}
	}

	private void SBD_StartThrowBladeReturnParticles()
	{
		if (!sbdThrowBladeReturnParticlesStarted)
		{
			sbdThrowBladeReturnParticlesStarted = true;
			SBD_PlayBladeParticles();
			SBD_PlayBladeRotateParticle();
		}
	}

	private void SBD_FinishThrowBladeReturn(float catchElapsed = 0f)
	{
		if (boss15Wand == null || HandWandTransform == null)
		{
			SBD_FinishThrowBladeFadeOut();
			return;
		}
		sbdStage = Boss15SBDStage.ThrowBladeCatch;
		sbdStageTimer = catchElapsed;
		SBD_StopBladeParticles(clear: true);
		SBD_StopBladeRotateParticle(clear: true);
		boss15Wand.SetRedGiantBladeVisualProgress(1f);
		boss15Wand.StopOffhandMoveFadeParticle();
		SBD_ApplyThrowBladeCatchPose(SBD_GetThrowBladeCatchAngle(), 1f);
		SBD_UpdateThrowBladeCatchBossMotion(catchElapsed);
		if (sbdStageTimer >= SBD_GetThrowBladeCatchDuration())
		{
			SBD_EnterThrowBladeFadeOutStage();
		}
	}

	private float SBD_GetThrowBladeCatchDuration()
	{
		return sbdThrowBladeCatchRuntimeBrakeDuration + sbdThrowBladeCatchRuntimeReboundDuration;
	}

	private float SBD_GetThrowBladeCatchAngle()
	{
		float num = sbdThrowBladeCatchRuntimeBrakeDuration;
		float num2 = sbdThrowBladeCatchRuntimeReboundDuration;
		if (sbdStageTimer < num)
		{
			float num3 = Mathf.Clamp01(sbdStageTimer / num);
			return sbdThrowBladeCatchRuntimeAngle * num3 * (2f - num3);
		}
		float progress = ((num2 <= 0f) ? 1f : Mathf.Clamp01((sbdStageTimer - num) / num2));
		return sbdThrowBladeCatchRuntimeAngle * (1f - SBS_EaseInOut(progress));
	}

	private void SBD_UpdateThrowBladeCatchBossMotion(float deltaTime)
	{
		sbdThrowBladeCatchRecoilTimer += Mathf.Max(0f, deltaTime);
		float num = Mathf.Max(0f, SBD_ThrowBladeCatchSelfKnockbackDuration);
		float num2 = ((num <= 0f) ? 0f : (1f - Mathf.Clamp01(sbdThrowBladeCatchRecoilTimer / num)));
		float num3 = Mathf.Max(0f, SBD_ThrowBladeCatchSelfKnockbackSpeed) * num2 * num2;
		SetBossMove(SBD_ClampThrowBladeBossMotionInsideRoom(sbdThrowBladeCatchRecoilDirection * num3), instantMove: true);
	}

	private void SBD_UpdateThrowBladeCatchStage()
	{
		sbdStageTimer += Mathf.Min(Time.deltaTime, 1f / 30f);
		SBD_UpdateThrowBladeCatchBossMotion(Time.deltaTime);
		if (boss15Wand == null || HandWandTransform == null)
		{
			SBD_FinishThrowBladeFadeOut();
			return;
		}
		SBD_ApplyThrowBladeCatchPose(SBD_GetThrowBladeCatchAngle(), 1f);
		if (sbdStageTimer >= SBD_GetThrowBladeCatchDuration())
		{
			SBD_EnterThrowBladeFadeOutStage();
		}
	}

	private void SBD_EnterThrowBladeFadeOutStage()
	{
		if (boss15Wand == null || HandWandTransform == null)
		{
			Boss15_EnterWandFollowHandState();
			EndCurrentCastingSkill(0f - SBD_GetSkillEndBonusWaitTime());
			return;
		}
		sbdStage = Boss15SBDStage.ThrowBladeFadeOut;
		sbdStageTimer = 0f;
		SBD_ClearThrowBladeReleaseSelfKnockback();
		SBD_ClearThrowBladeWallClip();
		SBD_StopBladeParticles();
		SBD_StopBladeRotateParticle();
		boss15Wand.StopOffhandMoveFadeParticle();
		SBD_ApplyThrowBladeCatchPose(0f, 1f);
		boss15Wand.SetRedGiantBladeVisualProgress(1f);
		if (SBD_GetThrowBladeReturnFadeOutDuration() <= 0f)
		{
			SBD_FinishThrowBladeFadeOut();
		}
	}

	private void SBD_UpdateThrowBladeFadeOutStage()
	{
		sbdStageTimer += Time.deltaTime;
		SBD_UpdateThrowBladeCatchBossMotion(Time.deltaTime);
		if (boss15Wand == null || HandWandTransform == null)
		{
			SBD_FinishThrowBladeFadeOut();
			return;
		}
		float num = SBD_GetThrowBladeReturnFadeOutDuration();
		float progress = ((num <= 0f) ? 1f : Mathf.Clamp01(sbdStageTimer / num));
		SBD_ApplyThrowBladeCatchPose(0f, 1f - SBS_EaseInOut(progress));
		if (sbdStageTimer >= num)
		{
			SBD_FinishThrowBladeFadeOut();
		}
	}

	private void SBD_FinishThrowBladeFadeOut()
	{
		Boss15_EnterWandFollowHandState();
		EndCurrentCastingSkill(0f - SBD_GetSkillEndBonusWaitTime());
	}

	private void SBD_EnterEndDelayStage()
	{
		sbdStage = Boss15SBDStage.EndDelay;
		sbdStageTimer = 0f;
		sbdWandReturnStarted = false;
		SBD_StopBladeRotateParticle();
		SBD_PlayBladeFadeOut(SBD_GetWandBladeFadeOutDuration(), SBD_IsP1EndTransition() ? Ease.OutCubic : Ease.InCubic);
		if (SBD_IsP1EndTransition())
		{
			SBD_StartWandReturnToHandMotion();
		}
	}

	private bool SBD_IsP1EndTransition()
	{
		if (currentSkill == Boss15Skills.SpellBreakerWithThrowBlade && sbdStage == Boss15SBDStage.EndDelay)
		{
			return !SBD_IsPhase2ThrowBladeVariant();
		}
		return false;
	}

	private void SBD_UpdateEndDelayStage()
	{
		sbdStageTimer += Time.deltaTime;
		SBD_UpdateMoveSpeedRatio(1f);
		SBD_MoveToPlayerByCurrentRatio();
		if (!sbdWandReturnStarted)
		{
			SBD_UpdateWandHoldMotion(SBD_GetVisualSlashArcEndAngle(), sbdWandVisualEndPositionOffset);
		}
		float num = (SBD_IsP1EndTransition() ? 0f : Mathf.Max(SBD_GetWandReturnDelay(), SBD_GetWandBladeFadeOutDuration()));
		if (!sbdWandReturnStarted && sbdStageTimer >= num)
		{
			SBD_StartWandReturnToHandMotion();
		}
		float num2 = Mathf.Max(SBD_GetAfterLastSlashEndDelay(), SBD_GetWandBladeFadeOutDuration(), num + SBD_GetWandReturnToHandDuration() + Mathf.Max(0f, 0.18f));
		if (sbdStageTimer >= num2 && (!sbdWandReturnStarted || sbdWandReturnFinished))
		{
			EndCurrentCastingSkill(0f - SBD_GetSkillEndBonusWaitTime());
		}
	}

	private int SBD_GetSlashCount()
	{
		int b = (SBD_IsPhase2ThrowBladeVariant() ? SBD_SlashCount : SBD_P1SlashCount);
		return Mathf.Max(1, b);
	}

	private BigDouble SBD_GetSlashDamage()
	{
		return SBD_Damage;
	}

	private float SBD_GetSlashGapDuration()
	{
		return Mathf.Max(0f, SBD_SlashGapDuration);
	}

	private float SBD_GetChargeDuration()
	{
		return Mathf.Max(0f, SBD_ChargeDuration);
	}

	private float SBD_GetFirstSlashChargeExtraDuration()
	{
		return Mathf.Max(0f, SBD_FirstSlashChargeExtraDuration);
	}

	private float SBD_GetSlashStopDuration()
	{
		return Mathf.Max(0f, SBD_SlashStopDuration);
	}

	private float SBD_GetAfterLastSlashEndDelay()
	{
		return Mathf.Max(0f, SBD_AfterLastSlashEndDelay);
	}

	private float SBD_GetSkillMoveSpeed()
	{
		return GetCurrentMoveSpeed() * Mathf.Max(0f, SBD_SkillMoveSpeedRatio);
	}

	private float SBD_GetChargeMoveSpeedRatio()
	{
		return Mathf.Max(0f, SBD_ChargeMoveSpeedRatio);
	}

	private float SBD_GetMoveSpeedRatioLerpDuration()
	{
		return Mathf.Max(0f, SBD_MoveSpeedRatioLerpDuration);
	}

	private float SBD_GetBetweenSlashFaceTurnDuration()
	{
		return Mathf.Max(0f, SBD_BetweenSlashFaceTurnDuration);
	}

	private float SBD_GetSlashSectorRadius()
	{
		return Mathf.Max(0f, SBD_SlashSectorRadius);
	}

	private float SBD_GetSlashSectorAngle()
	{
		return Mathf.Clamp(SBD_SlashSectorAngle, 0f, 360f);
	}

	private float SBD_GetWarningTurnDurationValue()
	{
		return SBD_WarningTurnDuration;
	}

	private float SBD_GetWarningLockBeforeSlashTime()
	{
		return Mathf.Max(0f, SBD_WarningLockBeforeSlashTime);
	}

	private float SBD_GetSlashKnockback()
	{
		return Mathf.Max(0f, SBD_SlashKnockback);
	}

	private float SBD_GetSlashBoxLength()
	{
		return Mathf.Max(0f, SBD_SlashBoxLength);
	}

	private float SBD_GetSlashBoxWidth()
	{
		return Mathf.Max(0f, SBD_SlashBoxWidth);
	}

	private float SBD_GetSlashBoxGizmoHoldDuration()
	{
		return Mathf.Max(0f, SBD_SlashBoxGizmoHoldDuration);
	}

	private float SBD_GetSkillEndBonusWaitTime()
	{
		return Mathf.Max(0f, SBD_SkillEndBonusWaitTime);
	}

	private float SBD_GetWandDistance()
	{
		return Mathf.Max(0f, SBD_WandDistance);
	}

	private float SBD_GetWandMoveToSlashStartDuration()
	{
		return Mathf.Max(0f, SBD_WandMoveToSlashStartDuration);
	}

	private float SBD_GetWandBladeFadeInDuration()
	{
		return Mathf.Max(0f, SBD_WandBladeFadeInDuration) + Mathf.Max(0f, SBD_WandTransformExtraDuration);
	}

	private float SBD_GetWandSlashDuration()
	{
		return Mathf.Max(0f, SBD_WandSlashDuration);
	}

	private float SBD_GetWandBladeFadeOutDuration()
	{
		return Mathf.Max(0f, SBD_IsP1EndTransition() ? SBD_P1BladeFadeOutDuration : SBD_WandBladeFadeOutDuration);
	}

	private float SBD_GetWandReturnDelay()
	{
		return Mathf.Max(0f, SBD_WandReturnDelay);
	}

	private float SBD_GetWandReturnToHandDuration()
	{
		return Mathf.Max(0f, SBD_IsP1EndTransition() ? SBD_P1EndTransitionDuration : SBD_WandReturnToHandDuration);
	}

	private void SBD_UpdateSelfKnockbackMotion()
	{
		float num = Mathf.Max(0f, SBD_SelfKnockbackSpeed);
		if (num <= 0f)
		{
			SetBossMove(Vector3.zero, instantMove: true);
			return;
		}
		float num2 = Mathf.Max(SBD_GetSlashStopDuration(), SBD_GetWandSlashDuration());
		float progress = ((num2 <= 0f) ? 1f : Mathf.Clamp01(sbdStageTimer / num2));
		float num3 = num * (1f - SBD_EaseOutCubic(progress));
		SetBossMove(GetSafeDirection(sbdCurrentSlashDirection) * num3, instantMove: true);
	}

	private bool SBD_GetSlashClockwise(int slashIndex)
	{
		if (slashIndex % 2 != 0)
		{
			return !sbdFirstSlashClockwiseThisCast;
		}
		return sbdFirstSlashClockwiseThisCast;
	}

	private void SBD_StartWandChargeMotion(bool playBladeFadeIn)
	{
		if (!(boss15Wand == null))
		{
			Boss15_EnterWandSkillControlledState();
			SBD_KillWandMotionTween();
			sbdWandChargeStartPosition = boss15Wand.transform.position;
			sbdWandChargeStartRotation = boss15Wand.transform.rotation;
			sbdWandChargeIsFirstSlash = playBladeFadeIn;
			sbdWandFirstChargeBladeFadeInStarted = !playBladeFadeIn;
			sbdWandFirstChargeBladeFadeInStartTime = -1f;
			if (playBladeFadeIn)
			{
				sbdWandChargeHandStartOffset = ((HandTransform != null) ? HandTransform.position : boss15Wand.GetHandGripPosition(boss15Wand.HandTransformPos)) - base.transform.position;
				sbdWandChargeHandStartUp = ((HandTransform != null) ? (Quaternion.Euler(0f, 0f, 0f - HandGripAngleOffset) * HandTransform.up) : Vector3.up);
			}
			SBD_UpdateWandChargeMotion();
		}
	}

	private void SBD_UpdateWandChargeMotion()
	{
		if (boss15Wand == null || currentWandState != Boss15WandState.SkillControlled)
		{
			return;
		}
		if (sbdWandChargeIsFirstSlash && !sbdWandFirstChargeBladeFadeInStarted)
		{
			float num = SBD_GetFirstChargeBladeFadeInDelay();
			float t = SBS_EaseInOut((num <= 0f) ? 1f : Mathf.Clamp01(sbdStageTimer / num));
			Vector3 directionByAngle = GetDirectionByAngle(SBD_GetVisualSlashArcStartAngle());
			Vector3 b = SBD_GetWandPosition(directionByAngle, sbdWandVisualStartPositionOffset);
			boss15Wand.transform.SetPositionAndRotation(Vector3.Lerp(sbdWandChargeStartPosition, b, t), Quaternion.Slerp(sbdWandChargeStartRotation, SBD_GetWandRotation(directionByAngle), t));
			boss15Wand.SyncBladeMotionVisuals();
			SBD_TryStartFirstChargeBladeFadeIn();
			return;
		}
		float chargeProgress = Mathf.Clamp01(sbdStageTimer / GetSBDChargeDuration());
		float num2 = SBD_GetWandChargeTrackingRatio(chargeProgress);
		float num3 = (sbdWandChargeIsFirstSlash ? Mathf.Max(1f, 3f) : 1f);
		float num4 = SBD_GetFirstChargeTrackingSpeedMultiplier();
		float num5 = SBD_GetWandMoveToSlashStartDuration();
		float num6 = (sbdWandChargeIsFirstSlash ? num3 : 1f);
		float progress = ((num5 <= 0f) ? 1f : Mathf.Clamp01(sbdStageTimer * num6 / num5));
		progress = SBD_EaseOutCubic(progress);
		float num7 = (sbdWandChargeIsFirstSlash ? Mathf.Max(num2 * num4, num4) : num2);
		float num8 = (sbdWandChargeIsFirstSlash ? Mathf.Max(num2 * num4, num4) : num2);
		float angle = SBD_GetVisualSlashArcStartAngle();
		Vector3 directionByAngle2 = GetDirectionByAngle(angle);
		Vector3 b2 = SBD_GetWandPosition(directionByAngle2, sbdWandVisualStartPositionOffset);
		Quaternion quaternion = SBD_GetWandRotation(directionByAngle2);
		Quaternion b3 = quaternion;
		if (progress < 1f)
		{
			b2 = Vector3.Lerp(sbdWandChargeStartPosition, b2, progress);
		}
		float num9 = progress;
		if (sbdWandChargeIsFirstSlash)
		{
			float num10 = SBD_GetFirstChargeBladeFadeInDelay();
			num9 = ((num10 <= 0f) ? 1f : SBD_EaseOutCubic(Mathf.Clamp01(sbdStageTimer * num3 / num10)));
		}
		if (num9 < 1f)
		{
			b3 = Quaternion.Slerp(sbdWandChargeStartRotation, quaternion, num9);
		}
		float t2 = 1f - Mathf.Exp((0f - Mathf.Max(0f, 12f)) * num7 * Time.deltaTime);
		float t3 = 1f - Mathf.Exp((0f - Mathf.Max(0f, 12f)) * num8 * Time.deltaTime);
		boss15Wand.transform.position = Vector3.Lerp(boss15Wand.transform.position, b2, t2);
		boss15Wand.transform.rotation = Quaternion.Slerp(boss15Wand.transform.rotation, b3, t3);
		SBD_TryStartFirstChargeBladeFadeIn();
	}

	private void SBD_UpdateWandHoldMotion(float angle, Vector3 positionOffset)
	{
		if (!(boss15Wand == null) && currentWandState == Boss15WandState.SkillControlled)
		{
			Vector3 directionByAngle = GetDirectionByAngle(angle);
			float num = SBD_GetPostSlashRecoveryRatio();
			Vector3 b = SBD_GetWandPosition(directionByAngle, positionOffset + sbdWandInertiaPositionOffset * (1f - num));
			Quaternion b2 = SBD_GetWandRotation(directionByAngle);
			float num2 = SBD_GetPostSlashAnchorBlendRatio(num);
			float t = 1f - Mathf.Exp((0f - Mathf.Max(0f, 12f)) * num2 * Time.deltaTime);
			float t2 = 1f - Mathf.Exp((0f - Mathf.Max(0f, 12f)) * num2 * Time.deltaTime);
			boss15Wand.transform.position = Vector3.Lerp(boss15Wand.transform.position, b, t);
			boss15Wand.transform.rotation = Quaternion.Slerp(boss15Wand.transform.rotation, b2, t2);
			SBD_UpdateWandPostSlashInertia(num);
		}
	}

	private void SBD_StartWandSlashMotion()
	{
		if (boss15Wand == null)
		{
			return;
		}
		Boss15_EnterWandSkillControlledState();
		SBD_KillWandMotionTween();
		float startAngle = SBD_GetVisualSlashArcStartAngle();
		float endAngle = SBD_GetVisualSlashArcEndAngle();
		float num = SBD_GetWandSlashDuration();
		sbdWandPostSlashRecoveryTimer = 0f;
		SBD_PlayBladeParticles();
		SBD_PlaySlashSE();
		SBD_BladeDamagePose previousPose = SBD_CaptureBladeDamagePose(SBD_GetWandAttackCenter() + sbdWandVisualStartPositionOffset);
		float previousAngle = startAngle + Mathf.DeltaAngle(startAngle, GetDirectionAngle(-boss15Wand.transform.up));
		if (num <= 0f)
		{
			SBD_ApplyWandAngle(endAngle, sbdWandVisualEndPositionOffset + sbdWandInertiaPositionOffset);
			SBD_SweepBladeDamage(previousPose, SBD_CaptureBladeDamagePose(SBD_GetWandAttackCenter() + sbdWandVisualEndPositionOffset + sbdWandInertiaPositionOffset), endAngle - previousAngle);
			SBD_StartWandPostSlashInertia();
			sbdWandMotionTween = null;
			return;
		}
		DG.Tweening.Sequence sequence = DOTween.Sequence();
		sequence.Append(DOTween.To(() => 0f, delegate(float progress)
		{
			float num2 = Mathf.Lerp(startAngle, endAngle, SBD_EaseOutCubic(progress));
			Vector3 vector = Vector3.Lerp(sbdWandVisualStartPositionOffset, sbdWandVisualEndPositionOffset, Mathf.Clamp01(progress));
			vector += sbdWandInertiaPositionOffset * SBD_EaseInCubic(progress);
			SBD_ApplyWandAngle(num2, vector);
			SBD_BladeDamagePose sBD_BladeDamagePose = SBD_CaptureBladeDamagePose(SBD_GetWandAttackCenter() + vector);
			if (sbdStage == Boss15SBDStage.SlashStop)
			{
				SBD_SweepBladeDamage(previousPose, sBD_BladeDamagePose, num2 - previousAngle);
			}
			previousPose = sBD_BladeDamagePose;
			previousAngle = num2;
		}, 1f, num).SetEase(Ease.Linear));
		sbdWandMotionTween = sequence.OnComplete(SBD_StartWandPostSlashInertia);
	}

	private void SBD_StartWandPostSlashInertia()
	{
		if (!SBD_ShouldKeepBladeParticlesForThrowFinisher())
		{
			SBD_StopBladeParticles();
		}
		float num = Mathf.Max(0f, 0.6f);
		float maxInclusive = Mathf.Max(num, 1.1f);
		float num2 = Mathf.Max(0f, 45f);
		float maxInclusive2 = Mathf.Max(num2, 70f);
		float num3 = SBD_GetSlashSweepSign();
		sbdWandPostSlashRecoveryTimer = 0f;
		sbdWandPostSlashVelocity = SBD_GetWandSlashTangentDirection() * UnityEngine.Random.Range(num, maxInclusive);
		sbdWandPostSlashAngularVelocity = num3 * UnityEngine.Random.Range(num2, maxInclusive2);
	}

	private bool SBD_ShouldKeepBladeParticlesForThrowFinisher()
	{
		if (sbdCurrentSlashIndex >= SBD_GetSlashCount() - 1)
		{
			return SBD_CanUseThrowBladeFinisher();
		}
		return false;
	}

	private void SBD_UpdateWandPostSlashInertia(float recoveryRatio)
	{
		if (!(boss15Wand == null))
		{
			float num = 1f - Mathf.Clamp01(recoveryRatio);
			if (num <= 0f)
			{
				sbdWandPostSlashVelocity = Vector3.zero;
				sbdWandPostSlashAngularVelocity = 0f;
				return;
			}
			float deltaTime = Time.deltaTime;
			boss15Wand.transform.position += sbdWandPostSlashVelocity * num * deltaTime;
			boss15Wand.transform.rotation = Quaternion.AngleAxis(sbdWandPostSlashAngularVelocity * num * deltaTime, Vector3.forward) * boss15Wand.transform.rotation;
			float num2 = Mathf.Exp((0f - Mathf.Max(0f, 2.5f)) * deltaTime);
			sbdWandPostSlashVelocity *= num2;
			sbdWandPostSlashAngularVelocity *= num2;
		}
	}

	private void SBD_StartWandReturnToHandMotion()
	{
		sbdWandReturnStarted = true;
		sbdWandReturnFinished = false;
		if (boss15Wand == null || HandWandTransform == null)
		{
			sbdWandReturnFinished = true;
			Boss15_EnterWandFollowHandState();
			return;
		}
		SBD_KillWandMotionTween();
		float num = SBD_GetWandReturnToHandDuration();
		if (num <= 0f)
		{
			Boss15_EnterWandSettlingToHandState();
			return;
		}
		Vector3 startPosition = boss15Wand.transform.position;
		Vector3 startBossPosition = base.transform.position;
		bool smoothP1Return = SBD_IsP1EndTransition();
		Quaternion startRotation = boss15Wand.transform.rotation;
		sbdWandMotionTween = DOTween.To(() => 0f, delegate(float progress)
		{
			if (!(boss15Wand == null) && !(HandWandTransform == null))
			{
				float num2 = (smoothP1Return ? SBD_EaseInOut(progress) : SBD_EaseInOutBack(progress, 1.70158f));
				float t = (smoothP1Return ? num2 : SBD_EaseInOut(SBD_GetLeadProgress(progress, 0.45f)));
				Vector3 a = (smoothP1Return ? (startPosition + base.transform.position - startBossPosition) : startPosition);
				boss15Wand.transform.position = Vector3.LerpUnclamped(a, Boss15_GetWandRestPosition(), num2);
				boss15Wand.transform.rotation = (smoothP1Return ? SBD_GetP1EndReturnRotation(startRotation, HandWandTransform.rotation, progress) : Quaternion.Slerp(startRotation, HandWandTransform.rotation, t));
			}
		}, 1f, num).SetEase(Ease.Linear).OnComplete(delegate
		{
			sbdWandMotionTween = null;
			Boss15_EnterWandSettlingToHandState();
		});
	}

	private Quaternion SBD_GetP1EndReturnRotation(Quaternion start, Quaternion target, float progress)
	{
		float num = Mathf.DeltaAngle(start.eulerAngles.z, target.eulerAngles.z);
		float num2 = Mathf.Sign(num) * Mathf.Min(Mathf.Max(0f, SBD_P1EndRotationOvershootAngle), Mathf.Abs(num) * 0.25f);
		float num3 = Mathf.Clamp(SBD_P1EndRotationFinishRatio, 0.1f, 0.9f);
		return Quaternion.AngleAxis((progress < num3) ? ((num + num2) * SBD_EaseOutCubic(progress / num3)) : (num + num2 * (1f - SBD_EaseInOut((progress - num3) / (1f - num3)))), Vector3.forward) * start;
	}

	private void SBD_KillWandMotionTween()
	{
		sbdWandMotionTween?.Kill();
		sbdWandMotionTween = null;
	}

	private void SBD_RandomizeWandVisualOffsets()
	{
		float num = Mathf.Max(0f, 3f);
		float maxInclusive = Mathf.Max(num, 7f);
		float num2 = Mathf.Max(0f, 15f);
		float maxInclusive2 = Mathf.Max(num2, 30f);
		float num3 = Mathf.Max(0f, 0.2f);
		float num4 = Mathf.Max(0f, 0.25f);
		float maxInclusive3 = Mathf.Max(num4, 0.55f);
		float num5 = SBD_GetSlashSweepSign();
		sbdWandVisualStartAngleOffset = (0f - num5) * UnityEngine.Random.Range(num, maxInclusive);
		sbdWandVisualEndAngleOffset = num5 * UnityEngine.Random.Range(num2, maxInclusive2);
		Vector2 vector = UnityEngine.Random.insideUnitCircle * num3;
		Vector2 vector2 = UnityEngine.Random.insideUnitCircle * num3;
		sbdWandVisualStartPositionOffset = new Vector3(vector.x, vector.y, 0f);
		sbdWandVisualEndPositionOffset = new Vector3(vector2.x, vector2.y, 0f);
		sbdWandInertiaPositionOffset = SBD_GetWandSlashTangentDirection() * UnityEngine.Random.Range(num4, maxInclusive3);
	}

	private float SBD_GetSlashArcStartAngle()
	{
		float num = SBD_GetSlashSectorAngle() * 0.5f;
		return GetDirectionAngle(sbdCurrentSlashDirection) + (sbdCurrentSlashClockwise ? num : (0f - num));
	}

	private float SBD_GetSlashArcEndAngle()
	{
		float num = SBD_GetSlashSectorAngle() * 0.5f;
		return GetDirectionAngle(sbdCurrentSlashDirection) + (sbdCurrentSlashClockwise ? (0f - num) : num);
	}

	private float SBD_GetVisualSlashArcStartAngle()
	{
		return SBD_GetSlashArcStartAngle() + sbdWandVisualStartAngleOffset;
	}

	private float SBD_GetVisualSlashArcEndAngle()
	{
		return SBD_GetSlashArcEndAngle() + sbdWandVisualEndAngleOffset;
	}

	private float SBD_GetSlashSweepSign()
	{
		if (!sbdCurrentSlashClockwise)
		{
			return 1f;
		}
		return -1f;
	}

	private float SBD_GetSlashSweptAngle(Vector3 direction)
	{
		return Mathf.Repeat((GetDirectionAngle(direction) - SBD_GetSlashArcStartAngle()) * SBD_GetSlashSweepSign(), 360f);
	}

	private Vector3 SBD_GetWandSlashTangentDirection()
	{
		Vector3 directionByAngle = GetDirectionByAngle(SBD_GetVisualSlashArcEndAngle());
		float num = SBD_GetSlashSweepSign();
		return new Vector3((0f - directionByAngle.y) * num, directionByAngle.x * num, 0f).normalized;
	}

	private void SBD_ApplyWandAngle(float angle, Vector3 positionOffset)
	{
		Vector3 directionByAngle = GetDirectionByAngle(angle);
		boss15Wand.transform.position = SBD_GetWandPosition(directionByAngle, positionOffset);
		boss15Wand.transform.rotation = SBD_GetWandRotation(directionByAngle);
	}

	private Vector3 SBD_GetWandAttackCenter()
	{
		return Tool2D.IgnoreZPoint(base.transform.position) + Vector3.up * SBD_WandAttackHeightOffset;
	}

	private Vector3 SBD_GetWandPosition(Vector3 direction, Vector3 positionOffset)
	{
		Vector3 result = SBD_GetWandAttackCenter() + GetSafeDirection(direction) * SBD_GetWandDistance() + Tool2D.IgnoreZPoint(positionOffset);
		if (boss15Wand != null)
		{
			result.z = boss15Wand.transform.position.z;
		}
		return result;
	}

	private Quaternion SBD_GetWandRotation(Vector3 direction)
	{
		return Quaternion.FromToRotation(Vector3.down, GetSafeDirection(direction));
	}

	private float SBD_EaseOutCubic(float progress)
	{
		progress = Mathf.Clamp01(progress);
		return 1f - Mathf.Pow(1f - progress, 3f);
	}

	private float SBD_EaseInCubic(float progress)
	{
		progress = Mathf.Clamp01(progress);
		return progress * progress * progress;
	}

	private float SBD_GetPostSlashRecoveryRatio()
	{
		float num = Mathf.Max(0f, 0.42f);
		if (num <= 0f)
		{
			return 1f;
		}
		sbdWandPostSlashRecoveryTimer += Time.deltaTime;
		return Mathf.Clamp01(sbdWandPostSlashRecoveryTimer / num);
	}

	private float SBD_GetPostSlashAnchorBlendRatio(float recoveryRatio)
	{
		return Mathf.Lerp(Mathf.Clamp01(0.18f), 1f, SBD_EaseInCubic(recoveryRatio));
	}

	private float SBD_GetWandChargeTrackingRatio(float chargeProgress)
	{
		float a = Mathf.Clamp01(0.2f);
		float num = Mathf.Clamp(0.6f, 0.01f, 1f);
		float progress = Mathf.Clamp01(chargeProgress / num);
		return Mathf.Lerp(a, 1f, SBD_EaseInOut(progress));
	}

	private float SBD_GetFirstChargeBladeFadeInDelay()
	{
		return Mathf.Max(0.18f, SBD_GetWandMoveToSlashStartDuration());
	}

	private float SBD_GetFirstChargeHandGripProgress()
	{
		float num = SBD_GetWandBladeFadeInDuration();
		float num2 = Mathf.Clamp(SBD_WandFirstGripFinishLeadTime, 0f, num);
		float num3 = SBD_GetFirstChargeBladeFadeInDelay() + num - num2;
		return SBS_EaseInOut((num3 <= 0f) ? 1f : Mathf.Clamp01(sbdStageTimer / num3));
	}

	private float SBD_GetFirstChargeTrackingSpeedMultiplier()
	{
		if (!sbdWandChargeIsFirstSlash)
		{
			return 1f;
		}
		float num = Mathf.Max(1f, 3f);
		float num2 = SBD_GetFirstChargeBladeFadeInDelay();
		if (sbdStageTimer < num2)
		{
			return num;
		}
		float num3 = Mathf.Max(0f, 0.12f);
		if (num3 <= 0f)
		{
			return 1f;
		}
		float progress = Mathf.Clamp01((sbdStageTimer - num2) / num3);
		return Mathf.Lerp(num, 1f, SBD_EaseOutCubic(progress));
	}

	private void SBD_TryStartFirstChargeBladeFadeIn()
	{
		if (sbdWandChargeIsFirstSlash && !sbdWandFirstChargeBladeFadeInStarted && !(sbdStageTimer < SBD_GetFirstChargeBladeFadeInDelay()))
		{
			sbdWandFirstChargeBladeFadeInStarted = true;
			sbdWandFirstChargeBladeFadeInStartTime = sbdStageTimer;
			SBD_PlayBladeFadeIn(SBD_GetWandBladeFadeInDuration(), Ease.InSine);
		}
	}

	private void SBD_PlayBladeFadeIn(float duration, Ease ease)
	{
		boss15Wand?.PlayRedGiantBladeFadeIn(duration, ease);
	}

	private void SBD_PlayBladeFadeOut(float duration, Ease ease)
	{
		boss15Wand?.PlayRedGiantBladeFadeOut(duration, ease);
	}

	private void SBD_PlayBladeParticles()
	{
		boss15Wand?.PlayRedGiantBladeParticles();
	}

	private void SBD_StopBladeParticles(bool clear = false)
	{
		boss15Wand?.StopRedGiantBladeParticles(clear);
	}

	private void SBD_PlayBladeRotateParticle()
	{
		boss15Wand?.PlayBladeRotateParticle();
	}

	private void SBD_StopBladeRotateParticle(bool clear = false)
	{
		boss15Wand?.StopBladeRotateParticle(clear);
	}

	private float SBD_EaseInOut(float progress)
	{
		progress = Mathf.Clamp01(progress);
		return progress * progress * (3f - 2f * progress);
	}

	private float SBD_EaseInOutBack(float progress, float overshoot)
	{
		progress = Mathf.Clamp01(progress);
		overshoot = Mathf.Max(0f, overshoot) * 1.525f;
		if (!(progress < 0.5f))
		{
			return (Mathf.Pow(2f * progress - 2f, 2f) * ((overshoot + 1f) * (2f * progress - 2f) + overshoot) + 2f) * 0.5f;
		}
		return Mathf.Pow(2f * progress, 2f) * ((overshoot + 1f) * 2f * progress - overshoot) * 0.5f;
	}

	private float SBD_GetLeadProgress(float progress, float leadRatio)
	{
		leadRatio = Mathf.Clamp01(leadRatio);
		if (leadRatio >= 0.999f)
		{
			return 1f;
		}
		return Mathf.Clamp01(progress / Mathf.Max(0.0001f, 1f - leadRatio));
	}

	private void SBD_UpdateMoveSpeedRatio(float targetRatio)
	{
		targetRatio = Mathf.Max(0f, targetRatio);
		float num = SBD_GetMoveSpeedRatioLerpDuration();
		sbdCurrentMoveSpeedRatio = ((num <= 0f) ? targetRatio : Mathf.MoveTowards(sbdCurrentMoveSpeedRatio, targetRatio, Time.deltaTime / num));
	}

	private void SBD_MoveToPlayerByCurrentRatio()
	{
		if (PlayerMgr.Inst == null)
		{
			SetBossMove(Vector3.zero);
			return;
		}
		float num = Mathf.Max(0f, CloseToPlayerStopMotionDistance);
		if (GetToPlayerDistance() <= num)
		{
			SetBossMove(Vector3.zero);
		}
		else
		{
			SetBossMove(GetToPlayerDirection() * SBD_GetSkillMoveSpeed() * Mathf.Max(0f, sbdCurrentMoveSpeedRatio));
		}
	}

	private void SBD_UpdateSlashAimDirection()
	{
		if (!sbdSlashAimLocked)
		{
			float sBDWarningTurnDuration = GetSBDWarningTurnDuration();
			float num = Mathf.Clamp01(sbdStageTimer / sBDWarningTurnDuration);
			Vector3 safeDirection = GetSafeDirection(GetToPlayerDirection());
			float directionAngle = GetDirectionAngle(sbdSlashStartDirection);
			float directionAngle2 = GetDirectionAngle(safeDirection);
			float num2 = Mathf.DeltaAngle(directionAngle, directionAngle2);
			sbdCurrentSlashDirection = GetDirectionByAngle(directionAngle + num2 * num);
			if (num >= 1f)
			{
				sbdSlashAimLocked = true;
			}
		}
	}

	private void SBD_UpdatePreparedSlashDirectionToPlayer()
	{
		Vector3 safeDirection = GetSafeDirection(GetToPlayerDirection());
		float num = SBD_GetBetweenSlashFaceTurnDuration();
		if (num <= 0f)
		{
			sbdPreparedSlashStartDirection = safeDirection;
			return;
		}
		float maxRadiansDelta = MathF.PI * Time.deltaTime / num;
		sbdPreparedSlashStartDirection = Vector3.RotateTowards(sbdPreparedSlashStartDirection, safeDirection, maxRadiansDelta, 0f).normalized;
	}

	private float GetSBDChargeDuration()
	{
		float num = SBD_GetChargeDuration();
		if (sbdCurrentSlashIndex == 0)
		{
			num += SBD_GetFirstSlashChargeExtraDuration() + Mathf.Max(0f, SBD_WandTransformExtraDuration);
			num = Mathf.Max(num, SBD_GetFirstChargeBladeFadeInDelay() + SBD_GetWandBladeFadeInDuration());
		}
		return Mathf.Max(0.0001f, num);
	}

	private float GetSBDWarningTurnDuration()
	{
		float sBDChargeDuration = GetSBDChargeDuration();
		float max = Mathf.Max(0.0001f, sBDChargeDuration - SBD_GetWarningLockBeforeSlashTime());
		return Mathf.Clamp((SBD_GetWarningTurnDurationValue() > 0f) ? SBD_GetWarningTurnDurationValue() : sBDChargeDuration, 0.0001f, max);
	}

	private void SBD_DrawSlashBoxDamageGizmos()
	{
		if (!SBD_ShowSlashBoxDamageGizmos)
		{
			return;
		}
		Vector3 center2;
		Vector3 direction2;
		float length2;
		float width2;
		if (Application.isPlaying)
		{
			if (currentSkill == Boss15Skills.SpellBreakerWithThrowBlade)
			{
				if (sbdStage == Boss15SBDStage.SlashStop && SBD_TryGetSlashBox(out var center, out var direction, out var length, out var width))
				{
					SBD_RecordSlashBoxGizmo(center, direction, length, width);
					SBD_DrawSlashBoxGizmo(center, direction, length, width, active: true);
				}
				else if (sbdHasSlashBoxGizmo && !(Time.time - sbdSlashBoxGizmoLastUpdateTime > SBD_GetSlashBoxGizmoHoldDuration()))
				{
					SBD_DrawSlashBoxGizmo(sbdSlashBoxGizmoCenter, sbdSlashBoxGizmoDirection, sbdSlashBoxGizmoLength, sbdSlashBoxGizmoWidth, active: false);
				}
			}
		}
		else if (TestSkill == Boss15Skills.SpellBreakerWithThrowBlade && SBD_TryGetSlashBoxPreview(out center2, out direction2, out length2, out width2))
		{
			SBD_DrawSlashBoxGizmo(center2, direction2, length2, width2, active: false);
		}
	}

	private bool SBD_TryGetSlashBoxPreview(out Vector3 center, out Vector3 direction, out float length, out float width)
	{
		length = SBD_GetSlashBoxLength();
		width = SBD_GetSlashBoxWidth();
		if (length <= 0f || width <= 0f)
		{
			center = Vector3.zero;
			direction = Vector3.right;
			return false;
		}
		direction = GetSafeDirection(isFaceRight ? Vector3.right : Vector3.left);
		Vector3 vector = SBD_GetWandPosition(direction, Vector3.zero);
		center = ((boss15Wand != null) ? Tool2D.IgnoreZPoint(SBD_GetRedBladeCenterPositionForRootPose(vector, SBD_GetWandRotation(direction))) : Tool2D.IgnoreZPoint(vector));
		center += direction * Mathf.Max(0f, SBD_SlashBoxForwardOffset);
		return true;
	}

	private void SBD_RecordSlashBoxGizmo(Vector3 center, Vector3 direction, float length, float width)
	{
		sbdHasSlashBoxGizmo = true;
		sbdSlashBoxGizmoCenter = center;
		sbdSlashBoxGizmoDirection = GetSafeDirection(direction);
		sbdSlashBoxGizmoLength = Mathf.Max(0f, length);
		sbdSlashBoxGizmoWidth = Mathf.Max(0f, width);
		sbdSlashBoxGizmoLastUpdateTime = Time.time;
	}

	private void SBD_DrawSlashBoxGizmo(Vector3 center, Vector3 direction, float length, float width, bool active)
	{
		length = Mathf.Max(0f, length);
		width = Mathf.Max(0f, width);
		if (!(length <= 0f) && !(width <= 0f))
		{
			Color color = Gizmos.color;
			Matrix4x4 matrix = Gizmos.matrix;
			Vector3 size = SBD_GetSlashBoxHalfSize(length, width) * 2f;
			Gizmos.matrix = Matrix4x4.TRS(center, SBD_GetSlashBoxRotation(direction), Vector3.one);
			Gizmos.color = (active ? new Color(0.1f, 1f, 0.2f, 0.22f) : new Color(1f, 0.85f, 0.05f, 0.16f));
			Gizmos.DrawCube(Vector3.zero, size);
			Gizmos.color = (active ? new Color(0.1f, 1f, 0.2f, 1f) : new Color(1f, 0.85f, 0.05f, 0.85f));
			Gizmos.DrawWireCube(Vector3.zero, size);
			Gizmos.matrix = matrix;
			Gizmos.color = color;
		}
	}

	private void SBD_ResetRuntimeState()
	{
		subHandSwordReleaseTime = float.NegativeInfinity;
		sbdHasLastBladeWaveSector = false;
		sbdLastBladeWaveOrigin = Vector3.zero;
		sbdLastBladeWavePassageResolved = false;
		sbdThrowBladeReactionEndTime = 0f;
		sbdLastBladeWaveAngle = 0f;
		sbdLastBladeWaveHalfAngle = 0f;
		sbdThrowBladeHoldRuntimeDuration = 0f;
		SBD_KillWandMotionTween();
		SBD_ClearThrowBladeWallClip();
		SBD_StopBladeRotateParticle(clear: true);
		sbdStage = Boss15SBDStage.None;
		sbdCurrentSlashIndex = 0;
		sbdStageTimer = 0f;
		sbdCurrentMoveSpeedRatio = 1f;
		sbdSlashAimLocked = false;
		sbdWandReturnStarted = false;
		sbdWandVisualStartAngleOffset = 0f;
		sbdWandVisualEndAngleOffset = 0f;
		sbdWandVisualStartPositionOffset = Vector3.zero;
		sbdWandVisualEndPositionOffset = Vector3.zero;
		sbdWandInertiaPositionOffset = Vector3.zero;
		sbdWandPostSlashVelocity = Vector3.zero;
		sbdWandPostSlashAngularVelocity = 0f;
		sbdWandPostSlashRecoveryTimer = 0f;
		sbdWandChargeIsFirstSlash = false;
		sbdWandFirstChargeBladeFadeInStarted = false;
		sbdWandReturnFinished = false;
		sbdThrowBladeOrbitAngle = 0f;
		sbdThrowBladeOrbitPositionOffset = Vector3.zero;
		sbdThrowBladeSpinAccumulatedAngle = 0f;
		sbdThrowBladeSpinCurrentSpeed = 0f;
		sbdThrowBladeCenterPosition = Vector3.zero;
		sbdThrowBladeFlyDirection = Vector3.right;
		sbdThrowBladeFlyDistance = 0f;
		sbdThrowBladeHasWallHit = false;
		sbdThrowBladeWallPullSEPlayed = false;
		sbdThrowBladeWallHitPoint = Vector3.zero;
		sbdThrowBladeWallHitNormal = Vector3.right;
		sbdThrowBladeWallInsertAngleOffset = 0f;
		sbdThrowBladeWallStickCenterPosition = Vector3.zero;
		sbdThrowBladeWallStickRotation = Quaternion.identity;
		sbdThrowBladeWallPrePullCenterPosition = Vector3.zero;
		sbdThrowBladeWallPrePullRotation = Quaternion.identity;
		sbdThrowBladeWallStickPosePrepared = false;
		sbdThrowBladeWallStickSpinSpeedAligned = false;
		SBD_ClearThrowBladeWallRotationCorrection();
		sbdThrowBladeReleaseSelfKnockbackDirection = Vector3.zero;
		sbdThrowBladeReleaseSelfKnockbackTimer = 0f;
		sbdThrowBladeReturnStartPosition = Vector3.zero;
		sbdThrowBladeReturnRuntimeDuration = 0f;
		sbdWandFirstChargeBladeFadeInStartTime = -1f;
		sbdWandChargeHandStartOffset = Vector3.zero;
		sbdWandChargeHandStartUp = Vector3.up;
		sbdThrowBladeCatchRuntimeBrakeDuration = 0f;
		sbdThrowBladeCatchRuntimeReboundDuration = 0f;
		sbdThrowBladeReturnAngleTravel = 0f;
		sbdThrowBladeReturnRotationEndSlope = 0f;
		sbdThrowBladeCatchRuntimeAngle = 0f;
		sbdThrowBladeReturnFadeStartDistance = 0f;
		sbdThrowBladeReturnFadeProgress = 0f;
		sbdThrowBladeCatchRecoilDirection = Vector3.zero;
		sbdThrowBladeCatchRecoilTimer = 0f;
		sbdThrowBladeWallDistanceSpeedRatio = 1f;
		sbdThrowBladeReturnStartRotation = Quaternion.identity;
		sbdThrowBladeReturnSpinSignedAngle = 0f;
		sbdThrowBladeFlyingSignedSpinSpeed = 0f;
		sbdThrowBladeReturnParticlesStarted = false;
		sbdPreparedSlashStartDirection = GetSafeDirection(GetToPlayerDirection());
		sbdHasSlashBoxGizmo = false;
		sbdSlashBoxGizmoCenter = Vector3.zero;
		sbdSlashBoxGizmoDirection = Vector3.right;
		sbdSlashBoxGizmoLength = 0f;
		sbdSlashBoxGizmoWidth = 0f;
		sbdSlashBoxGizmoLastUpdateTime = 0f;
		SBD_ResetSlashDamageRuntime();
	}

	private float SBS_EaseOutCubic(float progress)
	{
		progress = Mathf.Clamp01(progress);
		return 1f - Mathf.Pow(1f - progress, 3f);
	}

	private float SBS_EaseInOut(float progress)
	{
		progress = Mathf.Clamp01(progress);
		return progress * progress * (3f - 2f * progress);
	}

	private void Boss15_InitializeBodySpine()
	{
		bodySpineWeak3Started = false;
		bodySpineOneShotSkill = Boss15Skills.None;
		if (BossBodySpine == null)
		{
			return;
		}
		BossBodySpine.Initialize(overwrite: false);
		if (BossBodySpine.Skeleton != null && BossBodySpine.AnimationState != null)
		{
			SkeletonData data = BossBodySpine.Skeleton.Data;
			bodySpineIdle = data.FindAnimation("Idle");
			bodySpineMove = data.FindAnimation("Move");
			bodySpineAttack1 = data.FindAnimation("Attack_1");
			bodySpineAttack2 = data.FindAnimation("Attack_2");
			bodySpineWeak1 = data.FindAnimation("Weak_1");
			bodySpineWeak2 = data.FindAnimation("Weak_2");
			bodySpineWeak3 = data.FindAnimation("Weak_3");
			if (bodySpineIdle == null || bodySpineMove == null || bodySpineAttack1 == null || bodySpineAttack2 == null || bodySpineWeak1 == null || bodySpineWeak2 == null || bodySpineWeak3 == null)
			{
				Debug.LogWarning("Boss15 的身体 Spine 缺少 Idle、Move、Attack_1/2 或 Weak_1/2/3 动画。", this);
			}
			BossBodySpine.AnimationState.ClearTrack(0);
			BossBodySpine.Skeleton.SetToSetupPose();
			if (bodySpineIdle != null)
			{
				BossBodySpine.AnimationState.SetAnimation(0, bodySpineIdle, loop: true).MixDuration = 0f;
			}
			BossBodySpine.Update(0f);
		}
	}

	private void Boss15_UpdateBodySpine()
	{
		if (!base.isActiveAndEnabled || BossBodySpine == null || BossBodySpine.AnimationState == null || currentBossState == Boss15State.P1ToP2)
		{
			return;
		}
		Spine.AnimationState animationState = BossBodySpine.AnimationState;
		TrackEntry current = animationState.GetCurrent(0);
		if ((current != null && current.Animation == bodySpineWeak3 && !current.IsComplete) || (current != null && current.Animation == bodySpineAttack1 && !current.IsComplete && Boss15_CanContinueBodySpineOneShot()))
		{
			return;
		}
		Spine.Animation animation = Boss15_GetBodySpineLoop();
		if (animation != null && (current == null || current.Animation != animation || !current.Loop))
		{
			bool num = current != null && (current.Animation == bodySpineAttack1 || current.Animation == bodySpineAttack2);
			TrackEntry trackEntry = animationState.SetAnimation(0, animation, loop: true);
			if (num || animation == bodySpineAttack2)
			{
				trackEntry.MixDuration = 0.04f;
			}
		}
	}

	private Spine.Animation Boss15_GetBodySpineLoop()
	{
		if (currentSkillState == Boss15SkillState.CastingSkill && !DisableBossAction)
		{
			switch (currentSkill)
			{
			case Boss15Skills.SpellBreakerWithThrowBlade:
				switch (sbdStage)
				{
				case Boss15SBDStage.ThrowBladeSpin:
				case Boss15SBDStage.ThrowBladeReleaseWait:
					return bodySpineAttack2;
				case Boss15SBDStage.ThrowBladeFlying:
				case Boss15SBDStage.ThrowBladeWallHold:
				case Boss15SBDStage.ThrowBladeReturn:
				case Boss15SBDStage.ThrowBladeFadeOut:
				case Boss15SBDStage.ThrowBladeCatch:
					return bodySpineIdle;
				default:
					return bodySpineMove;
				}
			case Boss15Skills.ArrowShootWallAndTeleport:
				return bodySpineIdle;
			case Boss15Skills.GroundWaveHammer:
				return bodySpineMove;
			case Boss15Skills.LaserHitWallAndReboundBullet:
				if (lhbStage == Boss15LHBStage.Laser)
				{
					return bodySpineAttack2;
				}
				if (lhbStage == Boss15LHBStage.Warning)
				{
					return bodySpineMove;
				}
				break;
			case Boss15Skills.MeteorStrike:
			case Boss15Skills.ButterflyStorm:
				return bodySpineAttack2;
			}
		}
		float num = Mathf.Max(0f, BodySpineMoveThreshold);
		if (!(myPpt != null) || base.IsLocked || !(base.CurrentMotion.sqrMagnitude > num * num))
		{
			return bodySpineIdle;
		}
		return bodySpineMove;
	}

	private bool Boss15_CanContinueBodySpineOneShot()
	{
		if (DisableBossAction || currentSkillState != Boss15SkillState.CastingSkill || currentSkill != bodySpineOneShotSkill)
		{
			return false;
		}
		switch (currentSkill)
		{
		case Boss15Skills.SpellBreakerWithThrowBlade:
			return sbdStage == Boss15SBDStage.SlashStop;
		case Boss15Skills.ArrowShootWallAndTeleport:
			if (aswStage != Boss15ASWStage.ShootPrepare)
			{
				return aswStage != Boss15ASWStage.Phase2VolleyCharge;
			}
			return false;
		case Boss15Skills.GroundWaveHammer:
			return true;
		default:
			return false;
		}
	}

	private void Boss15_PlayBodySpineSingleCast(float maxDuration = 0f)
	{
		if (base.isActiveAndEnabled && !DisableBossAction && currentBossState != Boss15State.P1ToP2 && currentSkillState == Boss15SkillState.CastingSkill && bodySpineAttack1 != null && !(BossBodySpine == null) && BossBodySpine.AnimationState != null)
		{
			bodySpineOneShotSkill = currentSkill;
			TrackEntry trackEntry = BossBodySpine.AnimationState.SetAnimation(0, bodySpineAttack1, loop: false);
			if (maxDuration > 0f)
			{
				trackEntry.TimeScale = Mathf.Max(1f, bodySpineAttack1.Duration / Mathf.Max(0.01f, maxDuration));
			}
			trackEntry.MixDuration = Mathf.Min(0.04f, bodySpineAttack1.Duration / trackEntry.TimeScale * 0.25f);
		}
	}

	private void Boss15_BeginPhaseBodySpine()
	{
		bodySpineWeak3Started = false;
		bodySpineOneShotSkill = Boss15Skills.None;
		if (BossBodySpine == null || BossBodySpine.AnimationState == null)
		{
			return;
		}
		Spine.AnimationState animationState = BossBodySpine.AnimationState;
		if (bodySpineWeak1 != null)
		{
			animationState.SetAnimation(0, bodySpineWeak1, loop: false);
			if (bodySpineWeak2 != null)
			{
				animationState.AddAnimation(0, bodySpineWeak2, loop: true, bodySpineWeak1.Duration);
			}
		}
		else if (bodySpineWeak2 != null)
		{
			animationState.SetAnimation(0, bodySpineWeak2, loop: true);
		}
	}

	private void Boss15_UpdatePhaseBodySpine()
	{
		if (bodySpineWeak3Started || bodySpineWeak3 == null || BossBodySpine == null || BossBodySpine.AnimationState == null)
		{
			return;
		}
		Spine.AnimationState animationState = BossBodySpine.AnimationState;
		TrackEntry current = animationState.GetCurrent(0);
		if (current != null && current.Animation == bodySpineWeak1 && !current.IsComplete)
		{
			return;
		}
		float num = BossBodySpine.timeScale * animationState.TimeScale;
		if (!(num <= 0f))
		{
			float num2 = Mathf.Max(p1EndRestStart + p1EndRestDuration, p1EndRecoveryEnd) - bodySpineWeak3.Duration / num - Mathf.Max(0f, BodySpineWeak3ExtraLeadTime);
			if (!(p1EndElapsed < num2))
			{
				bodySpineWeak3Started = true;
				animationState.SetAnimation(0, bodySpineWeak3, loop: false);
			}
		}
	}

	private Vector3 Boss15_GetWandRestPosition()
	{
		return HandWandTransform.position + new Vector3(isFaceRight ? WandRestOutwardOffset : (0f - WandRestOutwardOffset), WandRestHeightOffset, 0f);
	}

	private void OnEnable()
	{
		P1End_StopWeakParticles(clear: true);
		Boss15_PauseWandHandParticle(WandHandParticleSpawnPauseDuration);
	}

	public override void EveryInitialCallback()
	{
		Boss15_PauseWandHandParticle(WandHandParticleSpawnPauseDuration);
		Boss15_InitializeBodySpine();
		LHB_MigrateLegacyAttackModeSettings();
		currentSkill = Boss15Skills.None;
		currentSkillTimer = 0f;
		currentSkillState = Boss15SkillState.Idle;
		currentBossState = Boss15State.Phase1;
		noCastTimeRemaining = Mathf.Max(0f, SpawnNoCastDuration);
		if (BossSwitchPhaseHPPercent <= 0f)
		{
			BossSwitchPhaseHPPercent = 50f;
		}
		bossActionDisableHandled = false;
		p1ToP2Triggered = false;
		p1ToP2Timer = 0f;
		p1ToP2StartHp = 0.0;
		p1ToP2RecoverTargetHp = 0.0;
		p2ConstParticleStarted = false;
		Boss15SkillCounter = 0;
		lastPoolSkill = Boss15Skills.None;
		ShuffleBoss15SkillPoolForNextCycle();
		sbdNextFirstSlashClockwise = UnityEngine.Random.value < 0.5f;
		SBD_ResetRuntimeState();
		ASW_ResetRuntimeState();
		GWH_ResetRuntimeState(recycleGroundEffects: true);
		MS_ResetRuntimeState();
		BFS_ResetRuntimeState();
		LHB_ResetRuntimeState();
		MoveEnterPhase(Boss15MoveState.Initial);
		Boss15_RecycleWand();
		Boss15_CreateWand();
		StopP1ToP2Visuals(includeP2ConstParticle: true);
		RestorePhaseSwitchProtection();
		lockCurrentFaceDirection = false;
		if (ModelFlipTransform != null)
		{
			modelFlipScaleX = ModelFlipTransform.localScale.x;
			renderedFaceRight = null;
		}
		UpdateBossFacing(instantFlip: true);
	}

	public override void Update()
	{
		base.Update();
		if (DisableBossAction)
		{
			StopBossActionByDisable();
			Boss15_UpdateBodySpine();
		}
		else
		{
			bossActionDisableHandled = false;
			UpdateBossState();
			Boss15_UpdateBodySpine();
		}
	}

	private void LateUpdate()
	{
		if (!(deathPresentationWand != null))
		{
			Boss15_UpdateLaserHandGripBlend();
			Boss15_UpdateHandVisual();
			Boss15_UpdateSubHandVisual();
			Boss15_UpdateHandFireVisuals();
			if (wandHandParticleEmissionPaused && Time.frameCount > wandHandParticlePauseFrame && Time.time >= wandHandParticleResumeTime)
			{
				Boss15_ResumeWandHandParticle();
			}
		}
	}

	private void Boss15_PauseWandHandParticle(float duration)
	{
		if (!p1EndWeakParticlesActive && (!(WandHandParticle == null) || !(SubHandParticle == null)))
		{
			if (!wandHandParticleEmissionPaused)
			{
				wandHandParticleEmissionWasEnabled = WandHandParticle != null && WandHandParticle.emission.enabled;
				subHandParticleEmissionWasEnabled = SubHandParticle != null && SubHandParticle.emission.enabled;
				wandHandParticleResumeTime = Time.time;
			}
			if (WandHandParticle != null)
			{
				ParticleSystem.EmissionModule emission = WandHandParticle.emission;
				emission.enabled = false;
			}
			if (SubHandParticle != null)
			{
				ParticleSystem.EmissionModule emission2 = SubHandParticle.emission;
				emission2.enabled = false;
			}
			wandHandParticleEmissionPaused = true;
			wandHandParticlePauseFrame = Time.frameCount;
			wandHandParticleResumeTime = Mathf.Max(wandHandParticleResumeTime, Time.time + Mathf.Max(0f, duration));
		}
	}

	private void Boss15_ResumeWandHandParticle()
	{
		if (wandHandParticleEmissionPaused)
		{
			if (WandHandParticle != null)
			{
				ParticleSystem.EmissionModule emission = WandHandParticle.emission;
				emission.enabled = wandHandParticleEmissionWasEnabled;
			}
			if (SubHandParticle != null)
			{
				ParticleSystem.EmissionModule emission2 = SubHandParticle.emission;
				emission2.enabled = subHandParticleEmissionWasEnabled;
			}
			wandHandParticleEmissionPaused = false;
		}
	}

	private void Boss15_CacheHandPose()
	{
		Boss15_CacheSubHandPose();
		if (!(HandTransform == null) && !(cachedHandTransform == HandTransform))
		{
			cachedHandTransform = HandTransform;
			handDefaultLocalPosition = HandTransform.localPosition;
			handDefaultLocalRotation = HandTransform.localRotation;
			handDefaultLocalScale = HandTransform.localScale;
		}
	}

	private void Boss15_RestoreHandPose()
	{
		Boss15_RestoreSubHandPose();
		Boss15_CacheHandPose();
		if (!(HandTransform == null))
		{
			HandTransform.localPosition = handDefaultLocalPosition;
			HandTransform.localRotation = handDefaultLocalRotation;
			HandTransform.localScale = handDefaultLocalScale;
		}
	}

	private void Boss15_UpdateHandVisual()
	{
		Boss15_CacheHandPose();
		if (HandTransform == null || P1End_UpdateMainHandVisual())
		{
			return;
		}
		if (boss15Wand == null || boss15Wand.HandTransformPos == null)
		{
			Boss15_RestoreHandPose();
			return;
		}
		Boss15SBDStage boss15SBDStage = sbdStage;
		bool flag = boss15SBDStage == Boss15SBDStage.ThrowBladeReturn || boss15SBDStage == Boss15SBDStage.ThrowBladeCatch || boss15SBDStage == Boss15SBDStage.ThrowBladeFadeOut;
		Transform transform = ((currentSkill == Boss15Skills.SpellBreakerWithThrowBlade && !flag && boss15Wand.RedGiantBladeSprite != null && boss15Wand.RedGiantBladeSprite.enabled && boss15Wand.SwordHandTransformPos != null) ? boss15Wand.SwordHandTransformPos : boss15Wand.HandTransformPos);
		Vector3 position = boss15Wand.GetHandGripPosition(transform);
		position += boss15Wand.transform.up * (Mathf.Max(0f, LHB_MainHandForwardOffset) * laserHandGripBlend);
		float scaleRatio = 1f;
		if (currentSkill == Boss15Skills.GroundWaveHammer && gwhStage != 0)
		{
			position -= boss15Wand.transform.up * Mathf.Max(0f, GWH_HandGripDownOffset);
		}
		Vector3 vector = transform.TransformVector(Vector3.up).normalized;
		if (currentSkill == Boss15Skills.GroundWaveHammer && gwhStage != 0)
		{
			vector = GWH_GetHandUpDirection(vector);
		}
		if (currentSkill == Boss15Skills.SpellBreakerWithThrowBlade)
		{
			boss15SBDStage = sbdStage;
			if ((boss15SBDStage == Boss15SBDStage.ThrowBladeFlying || boss15SBDStage == Boss15SBDStage.ThrowBladeWallHold || boss15SBDStage == Boss15SBDStage.ThrowBladeReturn) && HandWandTransform != null)
			{
				Vector3 handGripPositionForRootPose = boss15Wand.GetHandGripPositionForRootPose(Boss15_GetWandRestPosition(), HandWandTransform.rotation);
				float num = Mathf.Clamp01((Time.time - sbdHandReleaseTime) / Mathf.Max(0.01f, SBD_ThrowHandDuration));
				float t = SBS_EaseInOut(num);
				float num2 = Mathf.Sin(num * MathF.PI);
				position = Vector3.Lerp(base.transform.position + sbdHandReleaseOffset, handGripPositionForRootPose, t) + (sbdThrowBladeFlyDirection * Mathf.Max(0f, SBD_ThrowHandDistance) + Vector3.up * Mathf.Max(0f, SBD_ThrowHandArcHeight)) * num2;
				vector = Vector3.Slerp(sbdHandReleaseUp, HandWandTransform.up, t);
				float progress = Mathf.Clamp01((Time.time - sbdHandReleaseTime - SBD_ThrowHandDuration) / Mathf.Max(0.01f, SBD_ThrowHandRetractDuration));
				float num3 = SBS_EaseInOut(progress);
				float num4 = (isFaceRight ? 1f : (-1f));
				float num5 = Mathf.Sin((Time.time - sbdHandReleaseTime) * 4f) * Mathf.Max(0f, SBD_ThrowHandIdleSway);
				position += (Vector3.left * num4 * Mathf.Max(0f, SBD_ThrowHandRetractDistance) + Vector3.up * (-0.1f + num5)) * num3;
				vector = Quaternion.Euler(0f, 0f, num4 * 25f * num3) * vector;
				float num6 = SBS_EaseInOut(SBD_GetThrowBladeCatchPrepareProgress());
				Vector3 visualAnchorPositionForRootPose = boss15Wand.GetVisualAnchorPositionForRootPose(boss15Wand.HandTransformPos, SBD_GetThrowBladeCatchRootPosition(1f), HandWandTransform.rotation);
				Vector3 b = HandWandTransform.rotation * Quaternion.Inverse(boss15Wand.transform.rotation) * boss15Wand.HandTransformPos.TransformVector(Vector3.up).normalized;
				position = Vector3.Lerp(position, visualAnchorPositionForRootPose, num6);
				vector = Vector3.Slerp(vector, b, num6);
				scaleRatio = Mathf.Lerp(1f, Mathf.Clamp(SBD_ThrowHandRetractScale, 0.8f, 1f), num3 * (1f - num6));
			}
		}
		if (currentSkill == Boss15Skills.SpellBreakerWithThrowBlade && sbdStage == Boss15SBDStage.Charge && sbdWandChargeIsFirstSlash)
		{
			Transform transform2 = ((boss15Wand.SwordHandTransformPos != null) ? boss15Wand.SwordHandTransformPos : boss15Wand.HandTransformPos);
			float t2 = SBD_GetFirstChargeHandGripProgress();
			position = Vector3.Lerp(base.transform.position + sbdWandChargeHandStartOffset, boss15Wand.GetHandGripPosition(transform2), t2);
			vector = Vector3.Slerp(sbdWandChargeHandStartUp, transform2.TransformVector(Vector3.up).normalized, t2);
		}
		if (SBD_IsP1EndTransition())
		{
			Transform transform3 = ((boss15Wand.SwordHandTransformPos != null) ? boss15Wand.SwordHandTransformPos : boss15Wand.HandTransformPos);
			float num7 = SBD_GetWandReturnToHandDuration() * Mathf.Clamp(SBD_P1EndRotationFinishRatio, 0.1f, 0.9f);
			float t3 = SBS_EaseInOut((num7 <= 0f) ? 1f : Mathf.Clamp01(sbdStageTimer / num7));
			position = Vector3.Lerp(boss15Wand.GetHandGripPosition(transform3), boss15Wand.GetHandGripPosition(boss15Wand.HandTransformPos), t3);
			vector = Vector3.Slerp(transform3.TransformVector(Vector3.up).normalized, boss15Wand.HandTransformPos.TransformVector(Vector3.up).normalized, t3);
		}
		HandTransform.position = position;
		vector = Quaternion.Euler(0f, 0f, HandGripAngleOffset) * vector;
		Boss15_ApplyHandOrientation(HandTransform, handDefaultLocalScale, vector, scaleRatio);
	}

	protected override void BossDeadStay()
	{
		deathPresentationWand = boss15Wand;
		boss15Wand = null;
		deathPresentationWand?.FreezeForDeathPresentation();
		SEMgr.Inst?.PlaySE("SE_Boss15Sigh");
		base.BossDeadStay();
	}

	private void OnDestroy()
	{
		Boss15_RecycleWand();
	}

	private void OnDisable()
	{
		Boss15_ResumeWandHandParticle();
		modelFlipTween?.Kill();
		modelFlipTween = null;
		StopP1ToP2Visuals(includeP2ConstParticle: true);
		RestorePhaseSwitchProtection();
		SBD_ResetRuntimeState();
		ASW_ResetRuntimeState();
		GWH_ResetRuntimeState(recycleGroundEffects: true);
		MS_ResetRuntimeState();
		BFS_ResetRuntimeState();
		LHB_ResetRuntimeState();
		Boss15_RecycleWand(base.gameObject.activeInHierarchy);
	}

	public override void AfterDead(ref TakeDamageInfo_Dots info)
	{
		base.AfterDead(ref info);
		StopP1ToP2Visuals(includeP2ConstParticle: true);
		ClearPhaseSwitchProtectionForDead();
		SBD_ResetRuntimeState();
		ASW_ResetRuntimeState();
		GWH_RecycleAllGroundEffects();
		MS_ResetRuntimeState();
		BFS_ResetRuntimeState();
		LHB_ResetRuntimeState();
		Boss15_RecycleWand();
	}

	private void UpdateBossState()
	{
		TryEnterP1ToP2Phase();
		if (currentBossState == Boss15State.P1ToP2)
		{
			UpdateP1ToP2Phase();
			UpdateBossFacing();
			Boss15_UpdateWand();
		}
		else
		{
			GWH_UpdateGroundEffects();
			UpdateBossMove();
			UpdateBossSkill();
			UpdateBossFacing();
			Boss15_UpdateWand();
		}
	}

	private void TryEnterP1ToP2Phase()
	{
		if (UseTestPhase)
		{
			if (TestPhase == Boss15State.P1ToP2 && !p1ToP2Triggered && currentBossState != Boss15State.P1ToP2)
			{
				EnterP1ToP2Phase(GetComponentData<UnitProperty_Dots>());
			}
		}
		else
		{
			if (p1ToP2Triggered || currentBossState != 0 || BossSwitchPhaseHPPercent <= 0f)
			{
				return;
			}
			UnitProperty_Dots componentData = GetComponentData<UnitProperty_Dots>();
			if (!(componentData.unitCfg.maxHP <= 0.0) && !(componentData.unitCfg.currentHP <= 0.0))
			{
				float normalizedPercent = GetNormalizedPercent(BossSwitchPhaseHPPercent);
				if (!(componentData.unitCfg.currentHP / componentData.unitCfg.maxHP > normalizedPercent))
				{
					EnterP1ToP2Phase(componentData);
				}
			}
		}
	}

	private void EnterP1ToP2Phase(UnitProperty_Dots ppt)
	{
		p1ToP2Triggered = true;
		currentBossState = Boss15State.P1ToP2;
		p1ToP2Timer = 0f;
		p1ToP2StartHp = BigDouble.Clamp(ppt.unitCfg.currentHP, 0.0, ppt.unitCfg.maxHP);
		p1ToP2RecoverTargetHp = GetP1ToP2RecoverTargetHp(ppt);
		p2ConstParticleStarted = false;
		RegisterPhaseSwitchProtection();
		P1End_BeginPresentation();
		StopParticleList(P1ToP2ChargeParticle, clear: true);
		StopParticleList(P2ConstParticle, clear: true);
	}

	private void UpdateP1ToP2Phase()
	{
		P1End_UpdatePresentation(Time.deltaTime);
	}

	private void UpdateP1ToP2HpRecover(float progress)
	{
		UnitProperty_Dots componentData = GetComponentData<UnitProperty_Dots>();
		if (!(componentData.unitCfg.maxHP <= 0.0))
		{
			componentData.unitCfg.currentHP = p1ToP2StartHp + (p1ToP2RecoverTargetHp - p1ToP2StartHp) * progress;
			SetComponentData(componentData);
			if (myPpt != null)
			{
				myPpt.unitCfg.currentHP = componentData.unitCfg.currentHP;
			}
		}
	}

	private BigDouble GetP1ToP2RecoverTargetHp(UnitProperty_Dots ppt)
	{
		if (ppt.unitCfg.maxHP <= 0.0)
		{
			return BigDouble.Max(0.0, p1ToP2StartHp);
		}
		float normalizedPercent = GetNormalizedPercent(BossSwitchPhaseHPPercent);
		BigDouble right = ppt.unitCfg.maxHP * (1f - normalizedPercent);
		return BigDouble.Min(ppt.unitCfg.maxHP, p1ToP2StartHp + BigDouble.Max(0.0, right));
	}

	private void EnterPhase2()
	{
		P1End_FinishPresentation();
		currentBossState = Boss15State.Phase2;
		Boss15SkillCounter = 0;
		ShuffleBoss15SkillPoolForNextCycle();
		int num = Boss15SkillPool.IndexOf(Boss15Skills.MeteorStrike);
		if (num > 0)
		{
			List<Boss15Skills> boss15SkillPool = Boss15SkillPool;
			List<Boss15Skills> boss15SkillPool2 = Boss15SkillPool;
			int index = num;
			Boss15Skills boss15Skills = Boss15SkillPool[num];
			Boss15Skills boss15Skills2 = Boss15SkillPool[0];
			Boss15Skills boss15Skills4 = (boss15SkillPool[0] = boss15Skills);
			boss15Skills4 = (boss15SkillPool2[index] = boss15Skills2);
		}
		p1ToP2Timer = 0f;
		UpdateP1ToP2HpRecover(1f);
		RestorePhaseSwitchProtection();
		if (!p2ConstParticleStarted)
		{
			p2ConstParticleStarted = true;
			PlayParticleList(P2ConstParticle);
		}
		MoveEnterPhase(Boss15MoveState.CloseToPlayer);
		EnterSkillWaitingState(0f);
		noCastTimeRemaining = Mathf.Max(0f, Phase2NoCastDuration);
	}

	private void StopCurrentBossSkillForPhaseSwitch()
	{
		GWH_RecycleAllGroundEffects();
		SBD_ResetRuntimeState();
		ASW_ResetRuntimeState();
		GWH_ResetRuntimeState(recycleGroundEffects: true);
		MS_ResetRuntimeState();
		BFS_ResetRuntimeState();
		LHB_ResetRuntimeState();
		Boss15_ResetWandSkillVisual();
		SetBossFacingLock(isLock: false);
		currentSkill = Boss15Skills.None;
		currentSkillTimer = 0f;
		currentSkillState = Boss15SkillState.Idle;
	}

	private void RegisterPhaseSwitchProtection()
	{
		if (!isPhaseSwitchProtectionActive)
		{
			UnitProperty_Dots componentData = GetComponentData<UnitProperty_Dots>();
			phaseSwitchPreviousCcEnabled = base.CC_Self.enabled;
			phaseSwitchPreviousCanBeTarget = componentData.CanBeTarget;
			phaseSwitchPreviousCanTouch = componentData.CanTouch;
			P1End_CacheBossRoomBounds();
			base.CC_Self.enabled = false;
			SetDotsCCEnable(isOpen: false);
			myPpt.InvincibleRegister();
			componentData = GetComponentData<UnitProperty_Dots>();
			componentData.CanBeTarget = false;
			componentData.CanTouch = false;
			SetComponentData(componentData);
			if (myPpt != null)
			{
				myPpt.CanBeTarget = false;
				myPpt.CanTouch = false;
			}
			isPhaseSwitchProtectionActive = true;
		}
	}

	private void RestorePhaseSwitchProtection()
	{
		if (isPhaseSwitchProtectionActive)
		{
			base.CC_Self.enabled = phaseSwitchPreviousCcEnabled;
			SetDotsCCEnable(phaseSwitchPreviousCcEnabled);
			myPpt.InvincibleUnregister();
			UnitProperty_Dots componentData = GetComponentData<UnitProperty_Dots>();
			componentData.CanBeTarget = phaseSwitchPreviousCanBeTarget;
			componentData.CanTouch = phaseSwitchPreviousCanTouch;
			SetComponentData(componentData);
			if (myPpt != null)
			{
				myPpt.CanBeTarget = phaseSwitchPreviousCanBeTarget;
				myPpt.CanTouch = phaseSwitchPreviousCanTouch;
			}
			isPhaseSwitchProtectionActive = false;
		}
	}

	private void ClearPhaseSwitchProtectionForDead()
	{
		if (isPhaseSwitchProtectionActive)
		{
			myPpt.InvincibleUnregister();
			isPhaseSwitchProtectionActive = false;
		}
	}

	private void StopP1ToP2Visuals(bool includeP2ConstParticle)
	{
		P1End_ResetPresentation();
		StopParticleList(P1ToP2ChargeParticle);
		if (includeP2ConstParticle)
		{
			StopParticleList(P2ConstParticle, clear: true);
			p2ConstParticleStarted = false;
		}
	}

	private void PlayParticleList(List<ParticleSystem> particles)
	{
		if (particles == null)
		{
			return;
		}
		for (int i = 0; i < particles.Count; i++)
		{
			if (!(particles[i] == null))
			{
				particles[i].Play(withChildren: true);
			}
		}
	}

	private void StopParticleList(List<ParticleSystem> particles, bool clear = false)
	{
		if (particles == null)
		{
			return;
		}
		ParticleSystemStopBehavior stopBehavior = ((!clear) ? ParticleSystemStopBehavior.StopEmitting : ParticleSystemStopBehavior.StopEmittingAndClear);
		for (int i = 0; i < particles.Count; i++)
		{
			if (!(particles[i] == null))
			{
				particles[i].Stop(withChildren: true, stopBehavior);
			}
		}
	}

	private float GetNormalizedPercent(float value)
	{
		return Mathf.Clamp01((value > 1f) ? (value / 100f) : value);
	}

	private void StopBossActionByDisable()
	{
		SetBossMove(Vector3.zero, instantMove: true);
		if (bossActionDisableHandled)
		{
			return;
		}
		bossActionDisableHandled = true;
		GWH_RecycleAllGroundEffects();
		if (currentSkillState == Boss15SkillState.CastingSkill || currentSkill != 0)
		{
			SBD_ResetRuntimeState();
			ASW_ResetRuntimeState();
			GWH_ResetRuntimeState(recycleGroundEffects: true);
			MS_ResetRuntimeState();
			BFS_ResetRuntimeState();
			LHB_ResetRuntimeState();
			Boss15_ResetWandSkillVisual();
			currentSkill = Boss15Skills.None;
			currentSkillTimer = 0f;
			currentSkillState = Boss15SkillState.Idle;
			SetBossFacingLock(isLock: false);
			if (currentMoveState == Boss15MoveState.CustomMotion)
			{
				MoveEnterPhase(Boss15MoveState.CloseToPlayer);
			}
		}
	}

	private void Boss15_CreateWand()
	{
		currentWandState = Boss15WandState.None;
		if (HandWandTransform == null)
		{
			Debug.LogError("Boss15 无法生成法杖：HandWandTransform 未绑定，请绑定 Model/WandRoot 定位节点。", this);
		}
		else
		{
			if (ObjPoolMgr.Inst == null)
			{
				return;
			}
			GameObject gO = ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss15_Wand", Boss15_GetWandRestPosition(), HandWandTransform.rotation);
			if (!(gO == null))
			{
				boss15Wand = gO.GetComponent<Boss15Wand>();
				if (boss15Wand == null)
				{
					ObjPoolMgr.Inst.RecycleGO(gO);
				}
				else
				{
					Boss15_EnterWandFollowHandState();
				}
			}
		}
	}

	private void Boss15_EnterWandFollowHandState()
	{
		SBD_KillWandMotionTween();
		currentWandState = Boss15WandState.FollowHand;
		sbdWandReturnFinished = true;
		wandFollowBlendTimer = 0f;
		boss15Wand?.ResetRedGiantBladeVisual();
		boss15Wand?.ResetHammerVisual();
		boss15Wand?.ResetMagicBowVisual(1f);
		boss15Wand?.StopOffhandMoveFadeParticle();
		Boss15_UpdateWandFollowHand();
	}

	private void Boss15_EnterWandSettlingToHandState(float durationOverride = -1f)
	{
		if (boss15Wand == null || HandWandTransform == null)
		{
			Boss15_EnterWandFollowHandState();
			return;
		}
		if ((wandSettleDuration = Mathf.Max(0f, (durationOverride >= 0f) ? durationOverride : 0.18f)) <= 0f)
		{
			Boss15_EnterWandFollowHandState();
			return;
		}
		currentWandState = Boss15WandState.SettlingToHand;
		wandFollowBlendTimer = 0f;
		wandFollowBlendStartPosition = boss15Wand.transform.position;
		wandFollowBlendStartRotation = boss15Wand.transform.rotation;
		boss15Wand.ResetRedGiantBladeVisual();
		boss15Wand.ResetHammerVisual();
		boss15Wand.ResetMagicBowVisual(1f);
		boss15Wand.StopOffhandMoveFadeParticle();
	}

	private void Boss15_EnterWandSkillControlledState(bool resetBladeVisual = false)
	{
		currentWandState = Boss15WandState.SkillControlled;
		if (!(boss15Wand == null))
		{
			boss15Wand.transform.SetParent(null, worldPositionStays: true);
			if (resetBladeVisual)
			{
				boss15Wand.ResetRedGiantBladeVisual();
				boss15Wand.ResetHammerVisual();
				boss15Wand.ResetMagicBowVisual(1f);
				boss15Wand.StopOffhandMoveFadeParticle();
			}
		}
	}

	private void Boss15_ResetWandSkillVisual()
	{
		SBD_KillWandMotionTween();
		GWH_KillWandMotionTween();
		Boss15WandState boss15WandState = currentWandState;
		if (boss15WandState == Boss15WandState.SkillControlled || boss15WandState == Boss15WandState.SettlingToHand)
		{
			Boss15_EnterWandFollowHandState();
			return;
		}
		boss15Wand?.ResetRedGiantBladeVisual();
		boss15Wand?.ResetHammerVisual();
		boss15Wand?.ResetMagicBowVisual(1f);
		boss15Wand?.StopOffhandMoveFadeParticle();
	}

	private void Boss15_UpdateWand()
	{
		switch (currentWandState)
		{
		case Boss15WandState.FollowHand:
			Boss15_UpdateWandFollowHand();
			break;
		case Boss15WandState.SettlingToHand:
			Boss15_UpdateWandSettlingToHand();
			break;
		default:
			throw new ArgumentOutOfRangeException();
		case Boss15WandState.None:
		case Boss15WandState.SkillControlled:
			break;
		}
		ASW_UpdateArrows();
	}

	private void Boss15_UpdateWandFollowHand()
	{
		if (!(boss15Wand == null) && !(HandWandTransform == null))
		{
			Transform transform = boss15Wand.transform;
			if (transform.parent != null)
			{
				transform.SetParent(null, worldPositionStays: true);
			}
			transform.SetPositionAndRotation(Boss15_GetWandRestPosition(), HandWandTransform.rotation);
			transform.localScale = Vector3.one;
		}
	}

	private void Boss15_UpdateWandSettlingToHand()
	{
		if (boss15Wand == null || HandWandTransform == null)
		{
			Boss15_EnterWandFollowHandState();
			return;
		}
		float num = Mathf.Max(0f, wandSettleDuration);
		if (num <= 0f)
		{
			Boss15_EnterWandFollowHandState();
			return;
		}
		Transform transform = boss15Wand.transform;
		if (transform.parent != null)
		{
			transform.SetParent(null, worldPositionStays: true);
		}
		wandFollowBlendTimer += Time.deltaTime;
		float num2 = SBS_EaseInOut(Mathf.Clamp01(wandFollowBlendTimer / num));
		transform.position = Vector3.Lerp(wandFollowBlendStartPosition, Boss15_GetWandRestPosition(), num2);
		transform.rotation = Quaternion.Slerp(wandFollowBlendStartRotation, HandWandTransform.rotation, num2);
		transform.localScale = Vector3.one;
		if (num2 >= 1f)
		{
			Boss15_EnterWandFollowHandState();
		}
	}

	private void Boss15_RecycleWand(bool preserveDeathWand = false)
	{
		if (!preserveDeathWand && deathPresentationWand != null)
		{
			deathPresentationWand.gameObject.SetActive(value: false);
			deathPresentationWand = null;
		}
		if (deathPresentationWand == null)
		{
			Boss15_RestoreHandPose();
		}
		SBD_KillWandMotionTween();
		GWH_KillWandMotionTween();
		currentWandState = Boss15WandState.None;
		if (!(boss15Wand == null))
		{
			GameObject gameObject = boss15Wand.gameObject;
			boss15Wand = null;
			if (gameObject != null)
			{
				gameObject.SetActive(value: false);
			}
		}
	}

	private void UpdateBossMove()
	{
		switch (currentMoveState)
		{
		case Boss15MoveState.Initial:
			SetBossMove(Vector3.zero, instantMove: true);
			currentMoveTimer += Time.deltaTime;
			if (currentMoveTimer >= Mathf.Max(0f, InitialMoveIdleDuration))
			{
				MoveEnterPhase(Boss15MoveState.CloseToPlayer);
			}
			break;
		case Boss15MoveState.CloseToPlayer:
			UpdateCloseToPlayerMove();
			break;
		case Boss15MoveState.CustomMotion:
			break;
		}
	}

	private void UpdateBossSkill()
	{
		noCastTimeRemaining = Mathf.Max(0f, noCastTimeRemaining - Time.deltaTime);
		switch (currentSkillState)
		{
		case Boss15SkillState.Idle:
			EnterSkillWaitingState(0f);
			break;
		case Boss15SkillState.WaitingForNextSkill:
			if (currentMoveState != 0)
			{
				currentSkillTimer += Time.deltaTime;
				if (noCastTimeRemaining <= 0f && currentSkillTimer >= Mathf.Max(0f, (GetCurrentBossState() == Boss15State.Phase1) ? Phase1SkillBaseInterval : Phase2SkillBaseInterval))
				{
					CastSkill();
				}
			}
			break;
		case Boss15SkillState.CastingSkill:
			switch (currentSkill)
			{
			case Boss15Skills.None:
				EndCurrentCastingSkill();
				break;
			case Boss15Skills.SpellBreakerWithThrowBlade:
				SBD_UpdateSpellBreakerWithThrowBlade();
				break;
			case Boss15Skills.GroundWaveHammer:
				GWH_UpdateGroundWaveHammer();
				break;
			case Boss15Skills.ArrowShootWallAndTeleport:
				ASW_UpdateArrowShootWallAndTeleport();
				break;
			case Boss15Skills.LaserHitWallAndReboundBullet:
				LHB_UpdateLaserHitWallAndReboundBullet();
				break;
			case Boss15Skills.MeteorStrike:
				MS_UpdateMeteorStrike();
				break;
			case Boss15Skills.ButterflyStorm:
				BFS_UpdateButterflyStorm();
				break;
			default:
				throw new ArgumentOutOfRangeException();
			}
			break;
		default:
			throw new ArgumentOutOfRangeException();
		}
	}

	private void UpdateBossFacing(bool instantFlip = false)
	{
		if (!lockCurrentFaceDirection && !(ModelFlipTransform == null))
		{
			FaceToPlayer();
			ApplyBossFacing(instantFlip);
		}
	}

	private void SetBossFacingLock(bool isLock)
	{
		lockCurrentFaceDirection = isLock;
	}

	private void SetBossFaceDirection(Vector3 direction, bool lockFacing = true, bool instantFlip = false)
	{
		if (!(Mathf.Abs(direction.x) <= 0.001f))
		{
			isFaceRight = direction.x > 0f;
			lockCurrentFaceDirection = lockFacing;
			ApplyBossFacing(instantFlip);
		}
	}

	private void ApplyBossFacing(bool instantFlip = false)
	{
		if (!(ModelFlipTransform == null))
		{
			if (renderedFaceRight != isFaceRight)
			{
				float num = (instantFlip ? 0f : Mathf.Max(0f, ModelFlipDuration));
				Boss15_PauseWandHandParticle(num + Mathf.Max(0f, WandHandParticleTurnPauseDuration));
			}
			float num2 = (isFaceRight ? Mathf.Abs(modelFlipScaleX) : (0f - Mathf.Abs(modelFlipScaleX)));
			if (instantFlip)
			{
				modelFlipTween?.Kill();
				modelFlipTween = null;
				ModelFlipTransform.localScale = new Vector3(num2, ModelFlipTransform.localScale.y, ModelFlipTransform.localScale.z);
				renderedFaceRight = isFaceRight;
			}
			else if (renderedFaceRight != isFaceRight)
			{
				modelFlipTween?.Kill();
				modelFlipTween = ModelFlipTransform.DOScaleX(num2, Mathf.Max(0f, ModelFlipDuration));
				renderedFaceRight = isFaceRight;
			}
		}
	}

	private void FaceToPlayer()
	{
		if (!(PlayerMgr.Inst == null))
		{
			isFaceRight = PlayerMgr.Inst.PlayerPoint.x >= base.transform.position.x;
		}
	}

	private void UpdateCloseToPlayerMove()
	{
		if (PlayerMgr.Inst == null)
		{
			SetBossMove(Vector3.zero);
			return;
		}
		float toPlayerDistance = GetToPlayerDistance();
		float num = Mathf.Max(0f, CloseToPlayerStopMotionDistance);
		float closeToPlayerRestartMotionDistance = GetCloseToPlayerRestartMotionDistance(num);
		if (closeToPlayerStoppedByDistance)
		{
			if (toPlayerDistance <= closeToPlayerRestartMotionDistance)
			{
				SetBossMove(Vector3.zero);
				return;
			}
			closeToPlayerStoppedByDistance = false;
		}
		if (toPlayerDistance <= num)
		{
			closeToPlayerStoppedByDistance = true;
			SetBossMove(Vector3.zero);
		}
		else
		{
			SetBossMove(GetToPlayerDirection() * GetCurrentMoveSpeed());
		}
	}

	private void MoveEnterPhase(Boss15MoveState targetState, bool keepCurrentMotion = false)
	{
		currentMoveState = targetState;
		switch (targetState)
		{
		case Boss15MoveState.Initial:
			currentMoveTimer = 0f;
			closeToPlayerStoppedByDistance = false;
			SetBossMove(Vector3.zero, instantMove: true);
			break;
		case Boss15MoveState.CloseToPlayer:
			currentMoveTimer = 0f;
			closeToPlayerStoppedByDistance = false;
			break;
		case Boss15MoveState.CustomMotion:
			currentMoveTimer = 0f;
			closeToPlayerStoppedByDistance = false;
			if (!keepCurrentMotion)
			{
				SetBossMove(Vector3.zero, instantMove: true);
			}
			break;
		}
	}

	private void SetBossMove(Vector3 motion, bool instantMove = false)
	{
		motion = Tool2D.IgnoreZPoint(motion);
		if (instantMove)
		{
			base.CurrentMotion = motion;
		}
		else
		{
			SetMove(motion, isFlip: false);
		}
	}

	private Vector3 GetToPlayerDirection()
	{
		if (PlayerMgr.Inst == null)
		{
			return Vector3.zero;
		}
		Vector3 vector = Tool2D.IgnoreZPoint(PlayerMgr.Inst.PlayerPoint - base.transform.position);
		if (!(vector.sqrMagnitude <= 0.0001f))
		{
			return vector.normalized;
		}
		return Vector3.zero;
	}

	private float GetToPlayerDistance()
	{
		if (!(PlayerMgr.Inst == null))
		{
			return Tool2D.IgnoreZDistance(base.transform.position, PlayerMgr.Inst.PlayerPoint);
		}
		return 0f;
	}

	private Boss15State GetCurrentBossState()
	{
		if (!UseTestPhase || TestPhase == Boss15State.P1ToP2)
		{
			return currentBossState;
		}
		return TestPhase;
	}

	private float GetCurrentMoveSpeed()
	{
		float b = ((GetCurrentBossState() == Boss15State.Phase1) ? Phase1MoveSpeedRatio : 1f);
		return base.MoveSpeed * Mathf.Max(0f, b);
	}

	private float GetCloseToPlayerRestartMotionDistance(float stopDistance)
	{
		if (CloseToPlayerRestartMotionDistance <= 0f)
		{
			return stopDistance;
		}
		return Mathf.Max(stopDistance, CloseToPlayerRestartMotionDistance);
	}

	private void EnterSkillWaitingState(float timer)
	{
		currentSkill = Boss15Skills.None;
		currentSkillTimer = timer;
		currentSkillState = Boss15SkillState.WaitingForNextSkill;
	}

	private void CastSkill()
	{
		if (TestSkill != 0)
		{
			CastTargetSkill(TestSkill);
		}
		else
		{
			CastSkillFromPool(ref Boss15SkillPool, ref Boss15SkillCounter);
		}
	}

	private void CastSkillFromPool(ref List<Boss15Skills> skillPool, ref int skillCounter)
	{
		if (skillPool == null || skillPool.Count <= 0)
		{
			return;
		}
		for (int i = 0; i < skillPool.Count; i++)
		{
			if (skillCounter >= skillPool.Count)
			{
				ShuffleBoss15SkillPoolForNextCycle(ref skillPool);
				skillCounter = 0;
			}
			Boss15Skills boss15Skills = skillPool[skillCounter++];
			if (CanCastPoolSkill(boss15Skills))
			{
				lastPoolSkill = boss15Skills;
				CastTargetSkill(boss15Skills);
				break;
			}
		}
	}

	private bool CanCastPoolSkill(Boss15Skills skill)
	{
		if (GetCurrentBossState() != Boss15State.Phase2 && Phase2OnlySkills != null)
		{
			return !Phase2OnlySkills.Contains(skill);
		}
		return true;
	}

	private void CastTargetSkill(Boss15Skills targetSkill)
	{
		currentSkill = targetSkill;
		currentSkillTimer = 0f;
		currentSkillState = ((targetSkill != 0) ? Boss15SkillState.CastingSkill : Boss15SkillState.Idle);
		switch (targetSkill)
		{
		case Boss15Skills.SpellBreakerWithThrowBlade:
			SBD_StartSpellBreakerWithThrowBlade();
			break;
		case Boss15Skills.GroundWaveHammer:
			GWH_StartGroundWaveHammer();
			break;
		case Boss15Skills.ArrowShootWallAndTeleport:
			ASW_StartArrowShootWallAndTeleport();
			break;
		case Boss15Skills.LaserHitWallAndReboundBullet:
			LHB_StartLaserHitWallAndReboundBullet();
			break;
		case Boss15Skills.MeteorStrike:
			MS_StartMeteorStrike();
			break;
		case Boss15Skills.ButterflyStorm:
			BFS_StartButterflyStorm();
			break;
		default:
			throw new ArgumentOutOfRangeException("targetSkill", targetSkill, null);
		case Boss15Skills.None:
			break;
		}
	}

	private void EndCurrentCastingSkill(float nextSkillWaitTimeOffset = 0f)
	{
		int num;
		Vector3 vector;
		if (currentSkill == Boss15Skills.LaserHitWallAndReboundBullet)
		{
			num = ((boss15Wand != null) ? 1 : 0);
			if (num != 0)
			{
				vector = boss15Wand.transform.position;
				goto IL_0032;
			}
		}
		else
		{
			num = 0;
		}
		vector = Vector3.zero;
		goto IL_0032;
		IL_0032:
		Vector3 position = vector;
		Quaternion rotation = ((num != 0) ? boss15Wand.transform.rotation : Quaternion.identity);
		if (nextSkillWaitTimeOffset < 0f)
		{
			nextSkillWaitTimeOffset = Mathf.Min(0f, nextSkillWaitTimeOffset + Mathf.Max(0f, SkillEndWaitReduction));
		}
		SBD_ResetRuntimeState();
		ASW_ResetRuntimeState(recycleArrows: false);
		GWH_ResetRuntimeState();
		MS_ResetRuntimeState();
		BFS_ResetRuntimeState();
		LHB_ResetRuntimeState();
		Boss15_ResetWandSkillVisual();
		if (num != 0 && boss15Wand != null)
		{
			boss15Wand.transform.SetPositionAndRotation(position, rotation);
			Boss15_EnterWandSettlingToHandState(LHB_WandReturnDuration);
		}
		SetBossFacingLock(isLock: false);
		MoveEnterPhase(Boss15MoveState.CloseToPlayer);
		EnterSkillWaitingState(nextSkillWaitTimeOffset);
	}

	private Vector3 GetSafeDirection(Vector3 direction)
	{
		direction = Tool2D.IgnoreZPoint(direction);
		if (direction.sqrMagnitude <= 0.0001f)
		{
			if (!isFaceRight)
			{
				return Vector3.left;
			}
			return Vector3.right;
		}
		return direction.normalized;
	}

	private float GetDirectionAngle(Vector3 direction)
	{
		direction = GetSafeDirection(direction);
		return Mathf.Atan2(direction.y, direction.x) * 57.29578f;
	}

	private Vector3 GetDirectionByAngle(float angle)
	{
		float f = angle * (MathF.PI / 180f);
		return new Vector3(Mathf.Cos(f), Mathf.Sin(f), 0f).normalized;
	}

	private void ShuffleBoss15SkillPoolForNextCycle()
	{
		ShuffleBoss15SkillPoolForNextCycle(ref Boss15SkillPool);
	}

	private void ShuffleBoss15SkillPoolForNextCycle(ref List<Boss15Skills> skillPool)
	{
		if (skillPool == null || skillPool.Count <= 1)
		{
			return;
		}
		skillPool = GeneralTool.ListShuffle(skillPool);
		if (lastPoolSkill == Boss15Skills.None)
		{
			return;
		}
		for (int i = 0; i < skillPool.Count; i++)
		{
			if (!CanCastPoolSkill(skillPool[i]))
			{
				continue;
			}
			if (skillPool[i] != lastPoolSkill)
			{
				break;
			}
			for (int j = i + 1; j < skillPool.Count; j++)
			{
				if (skillPool[j] != lastPoolSkill && CanCastPoolSkill(skillPool[j]))
				{
					List<Boss15Skills> obj = skillPool;
					int index = i;
					List<Boss15Skills> list = skillPool;
					int index2 = j;
					Boss15Skills boss15Skills = skillPool[j];
					Boss15Skills boss15Skills2 = skillPool[i];
					Boss15Skills boss15Skills4 = (obj[index] = boss15Skills);
					boss15Skills4 = (list[index2] = boss15Skills2);
					break;
				}
			}
			break;
		}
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

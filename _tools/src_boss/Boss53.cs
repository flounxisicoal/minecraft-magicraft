using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Entities;
using Unity.Physics.Stateful;
using UnityEngine;
using UnityEngine.AI;

public class Boss53 : UnitBase, IDotsCollisionReceiver, IDotsPhysicsReciever
{
	public enum MonsterState
	{
		Idle,
		SelectSkill,
		PreLeapDownAttack,
		LeapDownAttack,
		AfterLeapDownAttack,
		PreFullSalvo,
		FullSalvo,
		AfterFullSalvo,
		PreMiniLightBullet,
		MiniLightBullet,
		AfterMiniLightBullet,
		PreDodgeMiniLightBullet,
		DodgeMiniLightBullet,
		AfterDodgeMiniLightBullet,
		PreRotateStrafe,
		RotateStrafe,
		AfterRotateStrafe,
		PreChargeLightBullet,
		ChargeLightBullet,
		AfterChargeLightBullet,
		PreTripleChargeLightBullet,
		TripleChargeLightBullet,
		AfterTripleChargeLightBullet,
		PreStraightLaser,
		StraightLaser,
		AfterStraightLaser,
		PreCrossLaser,
		CrossLaser,
		AfterCrossLaser,
		PreRotateLaser,
		RotateLaser,
		AfterRotateLaser,
		PreClusterMissile,
		ClusterMissile,
		AfterClusterMissile,
		PreMultiClusterMissile,
		MultiClusterMissile,
		AfterMultiClusterMissile,
		PreCombinedArmsAttack,
		CombinedArmsAttack,
		AfterCombinedArmsAttack,
		SecondStage,
		PreMissileCorridor,
		MissileCorridor,
		AfterMissileCorridor,
		PreLaserMissileCorridor,
		LaserMissileCorridor,
		AfterLaserMissileCorridor,
		PreConvergingBombardment,
		ConvergingBombardment,
		AfterConvergingBombardment,
		BornIdle
	}

	public enum MoveState
	{
		Idle,
		LockMove,
		MoveDecision,
		FallowPlayer,
		MoveToTarget,
		PreJumpToTarget,
		JumpToTarget,
		JumpSlide,
		AfterJumpToTarget,
		JumpFinished,
		WallBlockWalk
	}

	public enum Boss53SkillType
	{
		LeapDownAttack,
		FullSalvo,
		MiniLightBullet,
		DodgeMiniLightBullet,
		RotateStrafe,
		ChargeLightBullet,
		TripleChargeLightBullet,
		StraightLaser,
		CrossLaser,
		RotateLaser,
		ClusterMissile,
		CombinedArmsAttack,
		MissileCorridor,
		LaserMissileCorridor,
		MultiClusterMissile
	}

	public enum Boss53InterferenceType
	{
		None,
		Missile,
		MiniLightBullet,
		Random
	}

	[Serializable]
	public class Boss53ComboStep
	{
		public Boss53SkillType skill;

		public float intervalBeforeSkill = 0.3f;
	}

	[Serializable]
	public class Boss53ComboItem
	{
		public string comboName;

		public bool secondStageOnly;

		public int weight = 1;

		public float intervalAfterComb = 1f;

		public Boss53ComboStep[] steps = Array.Empty<Boss53ComboStep>();
	}

	public static Boss53 Inst;

	public new float MoveSpeed;

	public MeshRenderer outLineMeshRender;

	[Header("普通移动")]
	public float stepMoveTurnSpeed = 360f;

	private Vector3 stepLimitedMotion;

	private Vector3 moveTargetPoint;

	private float followPlayerDuration;

	[Header("移动决策")]
	public float moveDecisionStraightChance = 1f;

	public float moveDecisionFollowChance = 1f;

	public float moveDecisionJumpChance = 1f;

	public float moveDecisionStraightSideDistance = 5f;

	public float moveDecisionFollowDuration = 2f;

	public float moveDecisionJumpReferenceDistance = 6f;

	[Min(0f)]
	[Header("防堵墙撤离")]
	public float moveDecisionBlockDistance = 7f;

	[Range(0f, 90f)]
	public float moveDecisionBlockCheckAngle = 15f;

	[Range(0f, 1f)]
	[Tooltip("后方有足够空间时选择步行撤离的概率，其余情况使用撤离跳。")]
	public float wallBlockWalkChance = 0.5f;

	[Min(0f)]
	public float wallBlockWalkDistance = 3f;

	[Header("跳跃移动")]
	public float jumpMoveDistance = 6f;

	public float jumpMoveTime = 0.6f;

	[Range(0f, 1f)]
	public float jumpMoveEndSpeedRatio = 0.35f;

	public float jumpMovePrepareTime = 0.25f;

	public float jumpMoveSlideDistance = 1f;

	public float jumpMoveSlideDeceleration = 30f;

	public float jumpMoveSlideStopSpeed = 0.1f;

	public float jumpMoveBodyRecoverTime = 0.2f;

	public float jumpMoveAfterTime = 0.1f;

	public ShockParam jumpMoveLandShock = new ShockParam(0.06f, 10f, 0.12f);

	private bool jumpMovePrepareStarted;

	private float jumpMovePrepareTimer;

	private float jumpMoveAirTime;

	private float jumpMoveAirSpeed;

	private float jumpMoveAirEndSpeed;

	private float jumpMoveAirDeceleration;

	private float jumpMoveSlideSpeed;

	private float jumpMoveSlideMovedDistance;

	private Vector3 jumpMoveRequestPoint;

	private Vector3 jumpMoveStartPoint;

	private Vector3 jumpMoveLandPoint;

	private Vector3 jumpMoveDirection;

	private bool skipJumpInNextMoveDecision;

	private bool skipFollowInNextMoveDecision;

	public Boss53_MovePerformence movePerformence;

	public Boss53_Turret rotateStrafeTurret;

	public StateVariableMgr varMgr = new StateVariableMgr();

	public MonsterState _state;

	private bool stateQuit;

	private bool changedState;

	private float stateExistTime;

	public StateVariableMgr varMoveMgr = new StateVariableMgr();

	public MoveState _moveState;

	private bool moveStateQuit;

	private bool changedMoveState;

	private float moveStateExistTime;

	[Header("二阶段")]
	[Range(0f, 1f)]
	public float secondStageHpRatio = 0.5f;

	public bool secondStageOverride;

	public float secondStageMoveSpeed;

	public int secondStageInterferenceMissileCount;

	public int secondStageInterferenceBulletCountl;

	private bool inSecondStage;

	[Header("连招池")]
	public Boss53ComboItem[] comboPoolItems = Array.Empty<Boss53ComboItem>();

	private int currentComboIndex = -1;

	private int currentComboStepIndex;

	private Boss53SkillType nextComboSkill;

	private bool hasNextComboSkill;

	private float selectSkillWaitTime;

	private bool selectSkillWallBlockChecked;

	[Header("干扰技能")]
	public float interferenceMissileFirstDelay = 0.5f;

	public float interferenceMissileFireInterval = 1f;

	public int interferenceMissileCount = 3;

	public float interferenceMiniLightBulletFirstDelay = 0.25f;

	public float interferenceMiniLightBulletFireInterval = 0.35f;

	public int interferenceMiniLightBulletCount = 6;

	private Boss53InterferenceType preparedInterferenceType;

	private Boss53InterferenceType activeInterferenceType;

	private float preparedInterferenceDelay;

	private float interferenceStartTimer;

	private bool interferenceActivationPending;

	private bool interferenceStartedForCurrentSkill;

	private int interferenceFiredCount;

	private float interferenceFireTimer;

	[Header("音效")]
	public float miniLightBulletShootSEMinInterval = 0.12f;

	public float missileShootSEMinInterval = 0.15f;

	public float clusterMissileShootSEMinInterval = 0.2f;

	public float moveStepSEMinInterval = 0.05f;

	public float jumpMoveTakeoffSEMinInterval = 0.1f;

	public float jumpMoveLandSEMinInterval = 0.1f;

	public float leapDownAttackJumpSEMinInterval = 0.1f;

	public float leapDownAttackLandSEMinInterval = 0.1f;

	[Header("导弹走廊")]
	public float missileCorridorPreTime = 0.5f;

	public int missileCorridorMissileCount = 12;

	public float missileCorridorFirstDelay;

	public float missileCorridorFireInterval = 0.18f;

	public float missileCorridorPredictTime = 0.35f;

	public float missileCorridorHalfWidth = 2.2f;

	public float missileCorridorLineSpacing = 1.25f;

	public float missileCorridorRandomRadius = 0.45f;

	public float missileCorridorNavMeshMaxFixDistance = 0.5f;

	public float missileCorridorAfterTime = 0.4f;

	public Boss53InterferenceType missileCorridorInterference;

	public float missileCorridorInterferenceDelay;

	private Vector3 missileCorridorAttackDirection;

	private Vector3 missileCorridorSideDirection;

	private Vector3 missileCorridorCenter;

	private int missileCorridorFiredCount;

	private float missileCorridorTimer;

	private bool missileCorridorPatternPrepared;

	[Header("激光导弹走廊")]
	public float laserMissileCorridorPreTime = 0.5f;

	public float laserMissileCorridorLaserDelay = 0.8f;

	public float laserMissileCorridorAfterTime = 0.4f;

	public Boss53InterferenceType laserMissileCorridorInterference;

	public float laserMissileCorridorInterferenceDelay;

	private readonly List<Boss53_Laser> laserMissileCorridorActiveLasers = new List<Boss53_Laser>();

	private readonly List<Vector3> laserMissileCorridorLaserStartPoints = new List<Vector3>();

	private readonly List<Vector3> laserMissileCorridorLaserDirections = new List<Vector3>();

	private bool laserMissileCorridorLaserCreated;

	private bool laserMissileCorridorUseCrossLaser;

	private bool laserMissileCorridorLaserMoveLocked;

	private bool laserMissileCorridorLaserCompleted;

	private float laserMissileCorridorLaserStartTime;

	private float laserMissileCorridorLaserFireStartTime;

	private Vector3 laserMissileCorridorCrossTargetCenter;

	private Vector3 laserMissileCorridorCrossBaseDirection;

	[Header("复合武装连携")]
	public float combinedArmsPreTime = 0.5f;

	public float combinedArmsMiniBulletDuration = 2.2f;

	public float combinedArmsMiniBulletInterval = 0.14f;

	public float combinedArmsClusterMissileDelay = 0.65f;

	public int combinedArmsMissileCount = 8;

	public float combinedArmsMissileStartDelay = 0.5f;

	public float combinedArmsMissileInterval = 0.18f;

	public float combinedArmsMissilePredictTime = 0.35f;

	public float combinedArmsMissileCorridorHalfWidth = 2.2f;

	public float combinedArmsMissileLineSpacing = 1.25f;

	public float combinedArmsMissileRandomRadius = 0.45f;

	public float combinedArmsMissileNavMeshMaxFixDistance = 0.5f;

	public string combinedArmsLaserPrefabName = "EF_Boss53_Laser";

	public int combinedArmsLaserCount = 3;

	public float combinedArmsLaserStartDelay = 1.4f;

	public float combinedArmsLaserSpreadAngle = 90f;

	public float combinedArmsLaserChargeTime = 0.8f;

	public float combinedArmsLaserStartDistance = 2f;

	public float combinedArmsLaserStartHeight = 3f;

	public float combinedArmsLaserStartTiltAngle = 25f;

	public float combinedArmsLaserEndTiltAngle = 89f;

	public float combinedArmsLaserLiftTime = 1.5f;

	public float combinedArmsAfterTime = 0.4f;

	public Boss53InterferenceType combinedArmsInterference;

	public float combinedArmsInterferenceDelay;

	private readonly List<Boss53_Laser> combinedArmsActiveLasers = new List<Boss53_Laser>();

	private readonly List<Vector3> combinedArmsLaserStartPoints = new List<Vector3>();

	private readonly List<Vector3> combinedArmsLaserDirections = new List<Vector3>();

	private Vector3 combinedArmsAttackDirection;

	private Vector3 combinedArmsSideDirection;

	private Vector3 combinedArmsMissileCenter;

	private int combinedArmsMissileFiredCount;

	private int combinedArmsMiniBulletFiredCount;

	private float combinedArmsMissileTimer;

	private float combinedArmsMiniBulletTimer;

	private float combinedArmsClusterMissileWaitStartTime;

	private bool combinedArmsMissilePatternPrepared;

	private bool combinedArmsClusterMissileFired;

	private bool combinedArmsLasersCreated;

	private bool combinedArmsLasersFired;

	[Header("泰山陨石坠")]
	public float leapHeight = 3f;

	public float leapTime = 0.8f;

	[Range(0f, 1f)]
	public float leapDownAttackShadowMinLengthRatio = 0.8f;

	public float radius;

	public float crackStartRadius;

	public int damage = 20;

	public float knockBack;

	public ShockParam leapDownAttackLandShock = new ShockParam(0.12f, 12f, 0.2f);

	public float leapDownAttackAfterTime;

	public Boss53InterferenceType leapDownAttackInterference;

	public float leapDownAttackInterferenceDelay;

	public LineRenderer[] leapDownAttackWarningLines = new LineRenderer[4];

	public float leapDownAttackWarningWidth = 3f;

	public float leapDownAttackWarningLength = 84f;

	private Vector3 leapTargetPoint;

	[Header("直线连续火焰")]
	public float StartOffsetDistance = 1f;

	public float FirstSpawnDelay;

	public float SpawnInterval = 0.15f;

	public float SpawnDistance = 1f;

	public int MaxSpawnCount = 20;

	public float MaxDistance = 30f;

	public bool StopWhenOutOfNavMesh = true;

	public float NavMeshCheckTolerance = 0.35f;

	[Header("全弹发射")]
	public Transform fullSalvoLauncherA;

	public Transform fullSalvoLauncherB;

	public Vector3 fullSalvoLauncherAOffset;

	public Vector3 fullSalvoLauncherBOffset;

	public Vector3 fullSalvoLauncherForwardAxis = Vector3.forward;

	public int fullSalvoMissileCount = 6;

	public float fullSalvoFireInterval = 0.15f;

	public float fullSalvoLauncherAFirstDelay;

	public float fullSalvoLauncherBFirstDelay = 0.08f;

	public float fullSalvoMissileInitialHeight = 0.8f;

	public VariableFloat fullSalvoCenterRadius = new VariableFloat(VariableType.Fixed, 0.5f, 0.5f);

	public VariableFloat fullSalvoScatterRadius = new VariableFloat(VariableType.Random, 1.5f, 3f);

	public VariableFloat fullSalvoPredictTime = new VariableFloat(VariableType.Fixed, 0.3f, 0.3f);

	public float fullSalvoNavMeshMaxFixDistance = 0.1f;

	public float fullSalvoAfterTime = 0.4f;

	public Boss53InterferenceType fullSalvoInterference;

	public float fullSalvoInterferenceDelay;

	private int fullSalvoLauncherAFiredCount;

	private int fullSalvoLauncherBFiredCount;

	private float fullSalvoLauncherATimer;

	private float fullSalvoLauncherBTimer;

	private bool useConvergingBombardmentForNextFullSalvo;

	[Header("收束轰炸")]
	public float convergingBombardmentPreTime = 0.4f;

	public float convergingBombardmentRadius = 8f;

	[Tooltip("穿过中心后允许扩大的结束半径，下一步超过该半径时结束技能。")]
	public float convergingBombardmentExpandEndRadius = 4f;

	public float convergingBombardmentCenterLockRadius = 4f;

	public float convergingBombardmentRadiusStep = 0.6f;

	public float convergingBombardmentAngleStep = 18f;

	[Range(0f, 1f)]
	public float convergingBombardmentClockwiseChance = 0.5f;

	public float convergingBombardmentFirstDelay;

	public float convergingBombardmentStepInterval = 0.12f;

	public float convergingBombardmentNavMeshMaxFixDistance = 0.1f;

	public float convergingBombardmentAfterTime = 0.4f;

	private Vector3 convergingBombardmentCenter;

	private float convergingBombardmentStartAngle;

	private int convergingBombardmentRotationSign;

	private int convergingBombardmentStepIndex;

	private float convergingBombardmentTimer;

	private bool convergingBombardmentCenterLocked;

	[Header("小型激光弹")]
	public Transform miniLightBulletLauncherA;

	public Transform miniLightBulletLauncherB;

	public Vector3 miniLightBulletLauncherAOffset;

	public Vector3 miniLightBulletLauncherBOffset;

	public Vector3 miniLightBulletLauncherForwardAxis = Vector3.forward;

	public float miniLightBulletDuration = 2f;

	public float miniLightBulletFireInterval = 0.08f;

	public float miniLightBulletDamage = 10f;

	public float miniLightBulletSpeed = 8f;

	public float miniLightBulletRandomAngle;

	public float miniLightBulletCreateHeightOffset;

	public float miniLightBulletFireEffectRecycleTime = 1f;

	public float miniLightBulletAfterTime = 0.3f;

	public Boss53InterferenceType miniLightBulletInterference;

	public float miniLightBulletInterferenceDelay;

	private int miniLightBulletFiredCount;

	private float miniLightBulletTimer;

	[Header("闪避激光弹")]
	public float dodgeMiniLightBulletFireInterval = 0.08f;

	[Range(0f, 1f)]
	public float dodgeMiniLightBulletToPlayerRatio = 0.35f;

	public float dodgeMiniLightBulletChargeLightBulletChargeTime = 0.35f;

	public float dodgeMiniLightBulletAfterTime = 0.3f;

	public Boss53InterferenceType dodgeMiniLightBulletInterference;

	public float dodgeMiniLightBulletInterferenceDelay;

	[Header("旋转扫射")]
	public float rotateStrafeMoveDistance = 5f;

	public float rotateStrafeWarmUpTime = 0.4f;

	public float rotateStrafeRotateTime = 2f;

	public float rotateStrafeRotateSpeed = 360f;

	public float rotateStrafeFireInterval = 0.08f;

	public float rotateStrafeAfterTime = 0.3f;

	public Boss53InterferenceType rotateStrafeInterference;

	public float rotateStrafeInterferenceDelay;

	private Vector3 rotateStrafeTargetPoint;

	private int rotateStrafeRotateSign = 1;

	[Header("蓄力光弹")]
	public float chargeLightBulletChargeTime = 0.6f;

	public int chargeLightBulletFanCount = 5;

	public float chargeLightBulletFanSpreadAngle = 60f;

	public float chargeLightBulletAfterTime = 0.3f;

	public Boss53InterferenceType chargeLightBulletInterference;

	public float chargeLightBulletInterferenceDelay;

	[Header("三连发蓄力光弹")]
	public float tripleChargeLightBulletFirstChargeTime = 0.6f;

	public float tripleChargeLightBulletNextChargeTime = 0.25f;

	public float tripleChargeLightBulletAfterTime = 0.3f;

	public Boss53InterferenceType tripleChargeLightBulletInterference;

	public float tripleChargeLightBulletInterferenceDelay;

	private int tripleChargeLightBulletFiredCount;

	private float tripleChargeLightBulletTimer;

	[Tooltip("激光全部射到地面后，开始移动前的停顿时间。")]
	[Header("激光公共节奏")]
	public float laserHitGroundPauseTime = 0.35f;

	[Tooltip("直线和交叉激光开火时，Boss 根节点沿射击反方向滑行的距离。")]
	public float laserRootRecoilDistance = 0.18f;

	[Tooltip("直线和交叉激光开火时，Boss 根节点完成后坐滑行所需的时间。")]
	public float laserRootRecoilTime = 0.1f;

	private bool laserFireAnimationStateActive;

	private bool laserBodyRecoveryStarted;

	private bool independentLaserPreRecycleFadeStarted;

	private bool laserRootRecoilActive;

	private bool laserRootRecoilStartedThisFrame;

	private Vector3 laserRootRecoilStartPoint;

	private Vector3 laserRootRecoilDirection;

	private float laserRootRecoilDistanceRemaining;

	private float laserRootRecoilSpeed;

	private float laserRootRecoilDeceleration;

	[Header("直线激光")]
	public string straightLaserPrefabName = "EF_Boss53_Laser";

	public int straightLaserCount = 5;

	public float straightLaserSpreadAngle = 60f;

	public float straightLaserStartDistance = 1.5f;

	public float straightLaserStartHeight = 2f;

	public float straightLaserStartTiltAngle = 25f;

	public float straightLaserEndTiltAngle = 89f;

	public float straightLaserChargeTime = 0.5f;

	public float straightLaserLiftTime = 1.2f;

	public float straightLaserAfterTime = 0.3f;

	public Boss53InterferenceType straightLaserInterference;

	public float straightLaserInterferenceDelay;

	private readonly List<Boss53_Laser> straightLaserActiveLasers = new List<Boss53_Laser>();

	private readonly List<Vector3> straightLaserStartPoints = new List<Vector3>();

	private readonly List<Vector3> straightLaserDirections = new List<Vector3>();

	private bool straightLaserMoveLocked;

	private float straightLaserMoveStartTime;

	[Header("交叉激光")]
	public string crossLaserPrefabName = "EF_Boss53_Laser";

	public int crossLaserCount = 5;

	public float crossLaserSpreadAngle = 60f;

	[Tooltip("外圈终点编号，从 1 开始。数组长度需与激光数量一致，且每个编号只能出现一次。")]
	public int[] crossLaserEndPointOrder = new int[5] { 4, 2, 5, 1, 3 };

	public float crossLaserStartDistance = 1.5f;

	public float crossLaserOuterDistance = 10f;

	public float crossLaserMoveTime = 1.2f;

	public float crossLaserAccelerateTime = 0.3f;

	public float crossLaserStartHeight = 2f;

	public float crossLaserChargeTime = 0.5f;

	public float crossLaserAfterTime = 0.3f;

	public Boss53InterferenceType crossLaserInterference;

	public float crossLaserInterferenceDelay;

	private readonly List<Boss53_Laser> crossLaserActiveLasers = new List<Boss53_Laser>();

	private bool crossLaserMoveLocked;

	private float crossLaserMoveStartTime;

	private Vector3 crossLaserTargetCenter;

	private Vector3 crossLaserBaseDirection;

	[Header("旋转激光")]
	public string rotateLaserPrefabName = "EF_Boss53_Laser";

	public int rotateLaserCount = 8;

	public float rotateLaserStartAngleOffset;

	public float rotateLaserStartDistance = 1.5f;

	public float rotateLaserStartHeight = 2f;

	public float rotateLaserStartGroundDistance = 1f;

	public float rotateLaserEndGroundDistance = 10f;

	public float rotateLaserChargeTime = 0.5f;

	public float rotateLaserLiftTime = 1.2f;

	public float rotateLaserReturnTime = 1.2f;

	public float rotateLaserRotateSpeed = 120f;

	public float rotateLaserRotateAccelerateTime = 0.3f;

	public float rotateLaserAfterTime = 0.3f;

	public Boss53InterferenceType rotateLaserInterference;

	public float rotateLaserInterferenceDelay;

	private readonly List<Boss53_Laser> rotateLaserActiveLasers = new List<Boss53_Laser>();

	private readonly List<float> rotateLaserBaseAngles = new List<float>();

	private readonly List<Vector3> rotateLaserStartPoints = new List<Vector3>();

	private readonly List<Vector3> rotateLaserDirections = new List<Vector3>();

	private bool rotateLaserMoveLocked;

	private float rotateLaserMoveStartTime;

	private float rotateLaserCurrentAngle;

	private int rotateLaserRotateSign = 1;

	[Header("导弹开火特效")]
	public float missileFireEffectRecycleTime = 2f;

	[Header("集束导弹")]
	public Transform clusterMissileLauncher;

	public Vector3 clusterMissileLauncherOffset;

	public Vector3 clusterMissileLauncherForwardAxis = Vector3.forward;

	public float clusterMissileInitialHeight = 0.8f;

	public float clusterMissileAfterTime = 0.5f;

	public Boss53InterferenceType clusterMissileInterference;

	public float clusterMissileInterferenceDelay;

	[Tooltip("生命值比例首次低于或等于该值时，在当前技能正常结束后强制释放一次多枚集束导弹。")]
	[Range(0f, 1f)]
	[Header("多枚集束导弹")]
	public float multiClusterMissileGuaranteedCastHpRatio = 0.3f;

	public float multiClusterMissileLaunchInterval = 0.3f;

	public float multiClusterMissileOrbitRadius = 6f;

	public float multiClusterMissileCenterSmoothTime = 0.2f;

	public float multiClusterMissileInitialAngle = 45f;

	public float multiClusterMissileOrbitAngularSpeed = 60f;

	public float multiClusterMissileOrbitMoveSpeed = 10f;

	public float multiClusterMissileOrbitTurnSpeed = 240f;

	public float multiClusterMissileOrbitAcceleration = 18f;

	public float multiClusterMissileOrbitSlowRadius = 2f;

	public float multiClusterMissileOrbitDuration = 1.5f;

	[Tooltip("最短盘旋时间结束后，首组母弹对角轴与玩家移动方向小于该夹角时开始轰炸。")]
	public float multiClusterMissileFirstPairAlignmentAngle = 10f;

	[Tooltip("首组在圆环内等待预转向和速度共线的最长时间；超时后直接释放，避免技能卡住。")]
	public float multiClusterMissileFirstPairAlignmentMaxWait = 1f;

	[Tooltip("玩家移动速度低于该值时视为静止，首组不再等待速度共线。")]
	public float multiClusterMissilePlayerMotionMinSpeed = 0.1f;

	[Tooltip("第一组释放后，第二组继续跟随玩家盘旋多久才开始预转向。预转向完成后立即轰炸，不等待玩家速度共线。")]
	public float multiClusterMissileSecondPairDelay = 1.5f;

	public float multiClusterMissileAimTurnSpeed = 720f;

	public float multiClusterMissileAimAngle = 3f;

	[Tooltip("多枚集束导弹进入直线轰炸后的母弹移动速度。")]
	public float multiClusterMissileBombingMoveSpeed = 4f;

	[Tooltip("每枚母弹在直线轰炸期间依次投放的子导弹数量。")]
	public int multiClusterMissileBombingMissileCount = 8;

	[Tooltip("同一枚母弹连续投放两枚子导弹之间的时间间隔。")]
	public float multiClusterMissileBombingMissileInterval = 0.15f;

	[Tooltip("一列子导弹轰炸轨迹的实际宽度。单枚母弹相邻轨道中心距为该值的两倍，中间空隙由对角母弹填补。")]
	public float multiClusterMissileTrackWidth = 2f;

	public float multiClusterMissileAfterTime = 0.5f;

	public Boss53InterferenceType multiClusterMissileInterference;

	public float multiClusterMissileInterferenceDelay;

	private Boss53MultiClusterMissileContext multiClusterMissileContext;

	private int multiClusterMissileFiredCount;

	private float multiClusterMissileFireTimer;

	private bool multiClusterMissileGuaranteedCastTriggered;

	public Entity thisEntity { get; set; }

	public MonsterState state
	{
		get
		{
			return _state;
		}
		set
		{
			if (_state == MonsterState.LeapDownAttack && value != MonsterState.LeapDownAttack)
			{
				HideLeapDownAttackFireWarning();
				movePerformence.SetAnimationLegShadowLengthScale(1f);
			}
			stateExistTime = 0f;
			stateQuit = true;
			_state = value;
			varMgr.Clear();
		}
	}

	public MoveState moveState
	{
		get
		{
			return _moveState;
		}
		set
		{
			moveStateExistTime = 0f;
			moveStateQuit = true;
			_moveState = value;
			varMoveMgr.Clear();
		}
	}

	public override void EveryInitialCallback()
	{
		Inst = this;
		CancelMultiClusterMissileSkill();
		HideLeapDownAttackFireWarning();
		rotateStrafeTurret.SetTrackPlayer(enable: false);
		state = MonsterState.BornIdle;
		currentComboIndex = -1;
		currentComboStepIndex = 0;
		hasNextComboSkill = false;
		selectSkillWaitTime = 0f;
		selectSkillWallBlockChecked = false;
		inSecondStage = false;
		multiClusterMissileGuaranteedCastTriggered = false;
		combinedArmsActiveLasers.Clear();
		combinedArmsLasersCreated = false;
		combinedArmsLasersFired = false;
		laserMissileCorridorActiveLasers.Clear();
		laserMissileCorridorLaserStartPoints.Clear();
		laserMissileCorridorLaserDirections.Clear();
		laserMissileCorridorLaserCreated = false;
		laserMissileCorridorLaserCompleted = false;
		StopInterference();
		moveState = MoveState.LockMove;
		varMoveMgr.Clear();
		stepLimitedMotion = Vector3.zero;
		skipFollowInNextMoveDecision = false;
		laserFireAnimationStateActive = false;
		laserBodyRecoveryStarted = false;
		independentLaserPreRecycleFadeStarted = false;
		laserRootRecoilActive = false;
		laserRootRecoilStartedThisFrame = false;
		laserRootRecoilStartPoint = Vector3.zero;
		laserRootRecoilDirection = Vector3.zero;
		laserRootRecoilDistanceRemaining = 0f;
		laserRootRecoilSpeed = 0f;
		laserRootRecoilDeceleration = 0f;
	}

	public override void SingleInitialCallback()
	{
		base.SingleInitialCallback();
		movePerformence.StepStarted += PlayMoveStepSE;
		myPpt.RemoveMRFromArray(outLineMeshRender);
	}

	private void PlayMoveStepSE()
	{
		SEMgr.Inst.boss53Move.PlaySE(SEPlayMode.Replay, 3, Mathf.Max(0f, moveStepSEMinInterval));
	}

	private void SetBossMove(Vector3 desiredMotion)
	{
		desiredMotion = Tool2D.IgnoreZPoint(desiredMotion);
		movePerformence.SetDesiredMoveSpeed(desiredMotion.magnitude);
		if (desiredMotion.sqrMagnitude <= 0.001f)
		{
			ClearBossMoveLock();
			SetMove(Vector3.zero);
			return;
		}
		if (!movePerformence.IsStepping)
		{
			stepLimitedMotion = desiredMotion;
			SetMove(desiredMotion);
			return;
		}
		Vector3 vector = ((stepLimitedMotion.sqrMagnitude > 0.001f) ? stepLimitedMotion : Tool2D.IgnoreZPoint(base.CurrentMotion));
		if (vector.sqrMagnitude <= 0.001f)
		{
			vector = desiredMotion;
		}
		Vector3 vector2 = Vector3.RotateTowards(vector.normalized, desiredMotion.normalized, stepMoveTurnSpeed * (MathF.PI / 180f) * Time.deltaTime, 0f);
		stepLimitedMotion = vector2 * desiredMotion.magnitude;
		SetMove(stepLimitedMotion);
	}

	private void ClearBossMoveLock()
	{
		stepLimitedMotion = Vector3.zero;
	}

	private void EnterMoveDecision()
	{
		moveState = MoveState.MoveDecision;
	}

	public void MoveToPlayer()
	{
		MoveTo(PlayerMgr.Inst.PlayerPoint);
	}

	public void MoveTo(Vector3 targetPoint)
	{
		moveTargetPoint = Tool2D.GetNavMeshPointIngoreZ(targetPoint);
		moveState = MoveState.MoveToTarget;
	}

	public void FollowPlayer(float duration)
	{
		followPlayerDuration = duration;
		moveState = MoveState.FallowPlayer;
	}

	public void JumpMoveToPlayer()
	{
		JumpMoveTo(PlayerMgr.Inst.PlayerPoint);
	}

	public void JumpMoveTo(Vector3 targetPoint)
	{
		jumpMoveRequestPoint = Tool2D.GetNavMeshPointIngoreZ(targetPoint);
		moveState = MoveState.PreJumpToTarget;
	}

	private void PrepareJumpMove()
	{
		jumpMoveStartPoint = Tool2D.IgnoreZPoint(base.transform.position);
		Vector3 vector = Tool2D.IgnoreZPoint(jumpMoveRequestPoint - jumpMoveStartPoint);
		float magnitude = vector.magnitude;
		jumpMoveDirection = ((magnitude > 0.001f) ? (vector / magnitude) : Tool2D.GetDir());
		jumpMoveLandPoint = Tool2D.GetNavMeshPointIngoreZ(jumpMoveStartPoint + jumpMoveDirection * jumpMoveDistance);
		float num = Tool2D.IgnoreZDistance(jumpMoveStartPoint, jumpMoveLandPoint);
		jumpMoveAirTime = Mathf.Max(jumpMoveTime, 0.01f);
		float num2 = Mathf.Clamp01(jumpMoveEndSpeedRatio);
		jumpMoveAirSpeed = 2f * num / (jumpMoveAirTime * (1f + num2));
		jumpMoveAirEndSpeed = jumpMoveAirSpeed * num2;
		jumpMoveAirDeceleration = (jumpMoveAirSpeed - jumpMoveAirEndSpeed) / jumpMoveAirTime;
		movePerformence.StartLeapMovePerformance(jumpMoveStartPoint, jumpMoveLandPoint, jumpMoveAirTime);
	}

	private bool IsJumpMoveState()
	{
		if (moveState != MoveState.PreJumpToTarget && moveState != MoveState.JumpToTarget && moveState != MoveState.JumpSlide)
		{
			return moveState == MoveState.AfterJumpToTarget;
		}
		return true;
	}

	private bool IsFollowMoveBlockedByCurrentSkill()
	{
		if (state != MonsterState.PreMultiClusterMissile && state != MonsterState.MultiClusterMissile)
		{
			return state == MonsterState.AfterMultiClusterMissile;
		}
		return true;
	}

	private bool IsPlayerWallBlocked(out Vector3 navSelfPoint, out Vector3 retreatDirection)
	{
		Vector3 vector = Tool2D.IgnoreZPoint(base.transform.position);
		Vector3 vector2 = Tool2D.IgnoreZPoint(PlayerMgr.Inst.PlayerPoint);
		float num = Vector3.Distance(vector, vector2);
		navSelfPoint = vector;
		retreatDirection = Vector3.zero;
		float num2 = Mathf.Max(0f, moveDecisionBlockDistance);
		if (num2 <= 0f)
		{
			return false;
		}
		Vector3 vector3;
		if (num > 0.001f)
		{
			vector3 = (vector2 - vector) / num;
		}
		else
		{
			vector3 = Tool2D.IgnoreZPoint(vector2 - LevelMgr.Inst.CurrentRoomCtrller.CenterPoint);
			if (vector3.sqrMagnitude <= 0.001f)
			{
				vector3 = Vector3.up;
			}
			else
			{
				vector3.Normalize();
			}
		}
		navSelfPoint = Tool2D.GetNavMeshPoint(vector);
		retreatDirection = -vector3;
		float num3 = Mathf.Clamp(moveDecisionBlockCheckAngle, 0f, 90f);
		Vector3 normalized = Tool2D.GetDir(vector3, num3).normalized;
		Vector3 normalized2 = Tool2D.GetDir(vector3, 0f - num3).normalized;
		Vector3 targetPosition = navSelfPoint + normalized * num2;
		Vector3 targetPosition2 = navSelfPoint + normalized2 * num2;
		NavMeshHit hit;
		bool num4 = NavMesh.Raycast(navSelfPoint, targetPosition, out hit, 16);
		bool flag = NavMesh.Raycast(navSelfPoint, targetPosition2, out hit, 16);
		return num4 || flag;
	}

	private void StartWallBlockJump(Vector3 navSelfPoint, Vector3 retreatDirection)
	{
		float num = Mathf.Max(0f, jumpMoveDistance);
		Vector3 vector = navSelfPoint + retreatDirection * num;
		if (!NavMesh.Raycast(navSelfPoint, vector, out var _, 16))
		{
			JumpMoveTo(vector);
			return;
		}
		Vector3 vector2 = Tool2D.IgnoreZPoint(LevelMgr.Inst.CurrentRoomCtrller.CenterPoint - navSelfPoint);
		if (vector2.sqrMagnitude <= 0.001f)
		{
			vector2 = retreatDirection;
		}
		else
		{
			vector2.Normalize();
		}
		JumpMoveTo(navSelfPoint + vector2 * num);
	}

	private bool TryStartWallBlockEscape()
	{
		if (moveState == MoveState.WallBlockWalk)
		{
			return true;
		}
		if (moveState == MoveState.LockMove || !IsPlayerWallBlocked(out var navSelfPoint, out var retreatDirection))
		{
			return false;
		}
		Vector3 vector = navSelfPoint + retreatDirection * wallBlockWalkDistance;
		if (wallBlockWalkDistance > 0f && MoveSpeed > 0f && (wallBlockWalkChance >= 1f || UnityEngine.Random.value < wallBlockWalkChance) && !NavMesh.Raycast(navSelfPoint, vector, out var _, 16))
		{
			ClearBossMoveLock();
			moveTargetPoint = Tool2D.IgnoreZPoint(vector);
			moveState = MoveState.WallBlockWalk;
		}
		else
		{
			StartWallBlockJump(navSelfPoint, retreatDirection);
		}
		return true;
	}

	private void ExecuteMoveDecision()
	{
		if (!changedMoveState)
		{
			return;
		}
		if (!base.HaveTarget)
		{
			GetNearestTargetPlayerFirst();
			if (!base.HaveTarget)
			{
				moveState = MoveState.Idle;
				return;
			}
		}
		if (TryStartWallBlockEscape())
		{
			return;
		}
		Vector3 vector = Tool2D.IgnoreZPoint(base.transform.position);
		Vector3 vector2 = Tool2D.IgnoreZPoint(PlayerMgr.Inst.PlayerPoint);
		Vector3 vector3 = vector2 - vector;
		float magnitude = vector3.magnitude;
		Vector3 vector4 = ((magnitude > 0.001f) ? (vector3 / magnitude) : Tool2D.GetDir());
		float num = Mathf.Max(0f, moveDecisionStraightChance);
		float num2 = Mathf.Max(0f, moveDecisionFollowChance);
		float num3 = Mathf.Max(0f, moveDecisionJumpChance);
		if (IsFollowMoveBlockedByCurrentSkill())
		{
			num2 = 0f;
		}
		if (skipFollowInNextMoveDecision)
		{
			skipFollowInNextMoveDecision = false;
			num2 = 0f;
		}
		if (skipJumpInNextMoveDecision)
		{
			skipJumpInNextMoveDecision = false;
			num3 = 0f;
		}
		float num4 = num + num2 + num3;
		if (num4 <= 0f)
		{
			MoveToPlayer();
			return;
		}
		float num5 = UnityEngine.Random.Range(0f, num4);
		if (num5 < num)
		{
			Vector3 normalized = Tool2D.GetDir(vector4, 90f * ((UnityEngine.Random.value < 0.5f) ? (-1f) : 1f)).normalized;
			MoveTo(vector2 + normalized * moveDecisionStraightSideDistance);
			return;
		}
		if (num5 < num + num2)
		{
			skipFollowInNextMoveDecision = true;
			FollowPlayer(moveDecisionFollowDuration);
			return;
		}
		float num6 = Mathf.Max(0.001f, moveDecisionJumpReferenceDistance);
		float num7 = (magnitude - num6) / num6;
		float num8 = Mathf.Clamp01(Mathf.Abs(num7));
		Vector3 obj = ((num7 >= 0f) ? vector4 : (-vector4));
		Vector3 vector5 = Tool2D.GetDir(vector4, 90f).normalized;
		Vector3 rhs = Tool2D.IgnoreZPoint(LevelMgr.Inst.CurrentRoomCtrller.CenterPoint - vector);
		if (Vector3.Dot(vector5, rhs) < 0f)
		{
			vector5 = -vector5;
		}
		Vector3 normalized2 = (obj * num8 + vector5 * (1f - num8)).normalized;
		JumpMoveTo(vector + normalized2 * jumpMoveDistance);
	}

	private void MoveUpdate()
	{
		if (moveStateQuit)
		{
			moveStateQuit = false;
			changedMoveState = true;
		}
		else
		{
			changedMoveState = false;
		}
		moveStateExistTime += Time.deltaTime;
		switch (moveState)
		{
		case MoveState.LockMove:
			_ = changedMoveState;
			break;
		case MoveState.MoveDecision:
			if (changedMoveState)
			{
				ClearBossMoveLock();
			}
			ExecuteMoveDecision();
			break;
		case MoveState.Idle:
			ClearBossMoveLock();
			SetMove(Vector3.zero);
			if (movePerformence.ConsumePoseResetComplete())
			{
				AnimaPlay("Boss53_Idle", 0.15f);
			}
			if (state != MonsterState.BornIdle && !(moveStateExistTime <= 2.5f))
			{
				if (!base.HaveTarget)
				{
					GetNearestTargetPlayerFirst();
				}
				if (base.HaveTarget)
				{
					AnimaStop(0.1f);
					movePerformence.ExitAnimationState();
					EnterMoveDecision();
				}
			}
			break;
		case MoveState.FallowPlayer:
			if (IsFollowMoveBlockedByCurrentSkill())
			{
				ClearBossMoveLock();
				SetMove(Vector3.zero);
				EnterMoveDecision();
				break;
			}
			if (changedMoveState)
			{
				ClearBossMoveLock();
			}
			if (followPlayerDuration > 0f && moveStateExistTime >= followPlayerDuration)
			{
				ClearBossMoveLock();
				SetMove(Vector3.zero);
				EnterMoveDecision();
				break;
			}
			if (!base.HaveTarget)
			{
				GetNearestTargetPlayerFirst();
				if (!base.HaveTarget)
				{
					ClearBossMoveLock();
					SetMove(Vector3.zero);
					moveState = MoveState.Idle;
					break;
				}
			}
			GetNavInfo(base.TargetPoint);
			if (!navInfo.allCornerArrived)
			{
				SetBossMove(ToPointDir(navInfo.ToGoPoint) * MoveSpeed);
			}
			else
			{
				ClearBossMoveLock();
				SetMove(Vector3.zero);
			}
			CheckNavInfo();
			break;
		case MoveState.WallBlockWalk:
		{
			if (!IsPlayerWallBlocked(out var navSelfPoint, out var retreatDirection))
			{
				SetBossMove(Vector3.zero);
				EnterMoveDecision();
				break;
			}
			Vector3 vector = Tool2D.IgnoreZPoint(moveTargetPoint - base.transform.position);
			float num = 0.5f + 2f * wallBlockWalkDistance / Mathf.Max(MoveSpeed, 0.1f);
			if (vector.magnitude <= Mathf.Max(0.1f, MoveSpeed * Time.deltaTime) || moveStateExistTime >= num)
			{
				SetBossMove(Vector3.zero);
				StartWallBlockJump(navSelfPoint, retreatDirection);
			}
			else
			{
				SetBossMove(vector.normalized * MoveSpeed);
			}
			break;
		}
		case MoveState.MoveToTarget:
			if (changedMoveState)
			{
				GetNavInfo(moveTargetPoint);
			}
			if (!navInfo.allCornerArrived)
			{
				SetBossMove(ToPointDir(navInfo.ToGoPoint) * MoveSpeed);
			}
			else
			{
				ClearBossMoveLock();
				SetMove(Vector3.zero);
				EnterMoveDecision();
			}
			CheckNavInfo();
			break;
		case MoveState.PreJumpToTarget:
			if (changedMoveState)
			{
				ClearBossMoveLock();
				SetMove(Vector3.zero);
				base.CurrentMotion = Vector3.zero;
				movePerformence.EnterProceduralState();
				jumpMovePrepareStarted = false;
				jumpMovePrepareTimer = 0f;
			}
			SetMove(Vector3.zero);
			if (!jumpMovePrepareStarted && movePerformence.isPoseResetComplete)
			{
				jumpMovePrepareStarted = true;
				jumpMovePrepareTimer = 0f;
				movePerformence.StartLeapPreparePerformance(jumpMovePrepareTime);
				PlayMoveStepSE();
			}
			if (jumpMovePrepareStarted)
			{
				jumpMovePrepareTimer += Time.deltaTime;
				if (jumpMovePrepareTimer >= jumpMovePrepareTime)
				{
					PrepareJumpMove();
					SEMgr.Inst.boss53Leap.PlaySE(SEPlayMode.Replay, 3, Mathf.Max(0f, jumpMoveTakeoffSEMinInterval));
					moveState = MoveState.JumpToTarget;
				}
			}
			break;
		case MoveState.JumpToTarget:
			if (changedMoveState)
			{
				ClearBossMoveLock();
				base.CurrentMotion = jumpMoveDirection * jumpMoveAirSpeed;
			}
			jumpMoveAirSpeed = Mathf.MoveTowards(jumpMoveAirSpeed, jumpMoveAirEndSpeed, jumpMoveAirDeceleration * Time.deltaTime);
			base.CurrentMotion = jumpMoveDirection * jumpMoveAirSpeed;
			SetMove(base.CurrentMotion);
			if (moveStateExistTime >= jumpMoveAirTime)
			{
				moveState = MoveState.JumpSlide;
			}
			break;
		case MoveState.JumpSlide:
			if (changedMoveState)
			{
				jumpMoveSlideMovedDistance = 0f;
				jumpMoveSlideSpeed = jumpMoveAirSpeed;
				base.CurrentMotion = jumpMoveDirection * jumpMoveSlideSpeed;
				movePerformence.StartLeapSlidePerformance(jumpMoveAirSpeed / Mathf.Max(jumpMoveSlideDeceleration, 0.01f));
				CamController.Inst.SetShock(jumpMoveLandShock);
				SEMgr.Inst.boss53Down.PlaySE(SEPlayMode.Replay, 3, Mathf.Max(0f, jumpMoveLandSEMinInterval));
			}
			jumpMoveSlideSpeed = Mathf.MoveTowards(jumpMoveSlideSpeed, 0f, jumpMoveSlideDeceleration * Time.deltaTime);
			jumpMoveSlideMovedDistance += jumpMoveSlideSpeed * Time.deltaTime;
			SetMove(jumpMoveDirection * jumpMoveSlideSpeed);
			if (jumpMoveSlideSpeed <= jumpMoveSlideStopSpeed || jumpMoveSlideMovedDistance >= jumpMoveSlideDistance)
			{
				moveState = MoveState.AfterJumpToTarget;
			}
			break;
		case MoveState.AfterJumpToTarget:
			if (changedMoveState)
			{
				ClearBossMoveLock();
				SetMove(Vector3.zero);
				base.CurrentMotion = Vector3.zero;
				movePerformence.StartLeapRecoverPerformance(jumpMoveBodyRecoverTime);
			}
			if (moveStateExistTime >= jumpMoveBodyRecoverTime + jumpMoveAfterTime)
			{
				movePerformence.ExitProceduralState();
				moveState = MoveState.JumpFinished;
			}
			break;
		case MoveState.JumpFinished:
			if (changedMoveState)
			{
				ClearBossMoveLock();
				SetMove(Vector3.zero);
				base.CurrentMotion = Vector3.zero;
				skipJumpInNextMoveDecision = true;
			}
			EnterMoveDecision();
			break;
		}
	}

	public override void Update()
	{
		base.Update();
		if (state == MonsterState.BornIdle && base.IsLocked)
		{
			return;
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
		case MonsterState.BornIdle:
			if (changedState)
			{
				movePerformence.EnterAnimationState();
				moveState = MoveState.Idle;
			}
			SetMove(Vector3.zero, isFlip: false);
			base.CurrentMotion = Vector3.zero;
			if (stateExistTime >= 1.5f)
			{
				rotateStrafeTurret.SetTrackPlayer(enable: true);
				AnimaStop(0.1f);
				movePerformence.ExitAnimationState();
				EnterMoveDecision();
				EnterNextSkill();
			}
			break;
		case MonsterState.Idle:
			if (changedState)
			{
				movePerformence.EnterAnimationState();
				moveState = MoveState.Idle;
			}
			if (stateExistTime >= 3f)
			{
				EnterNextSkill();
			}
			break;
		case MonsterState.SelectSkill:
			if (changedState)
			{
				PrepareNextComboSkill();
			}
			if (!hasNextComboSkill)
			{
				break;
			}
			if (!selectSkillWallBlockChecked)
			{
				if (IsJumpMoveState())
				{
					break;
				}
				selectSkillWallBlockChecked = true;
				TryStartWallBlockEscape();
			}
			if (!(stateExistTime < selectSkillWaitTime) && !IsJumpMoveState())
			{
				hasNextComboSkill = false;
				EnterSkill(nextComboSkill);
				PrepareSkillInterference(nextComboSkill);
			}
			break;
		case MonsterState.SecondStage:
			if (changedState)
			{
				movePerformence.EnterAnimationState();
				base.CurrentMotion = Vector3.zero;
				moveState = MoveState.LockMove;
			}
			if (movePerformence.ConsumePoseResetComplete())
			{
				AnimaPlay("Boss53_SecondStage", 0.15f);
			}
			break;
		case MonsterState.PreLeapDownAttack:
			if (changedState)
			{
				movePerformence.EnterAnimationState();
				base.CurrentMotion = Vector3.zero;
				moveState = MoveState.LockMove;
			}
			if (movePerformence.ConsumePoseResetComplete())
			{
				AnimaPlay("Boss53_LeapDownAttackPre", 0.15f);
			}
			break;
		case MonsterState.LeapDownAttack:
		{
			if (changedState)
			{
				StartPreparedInterference();
				AnimaPlay("Boss53_LeapDownAttack", 0f);
				leapTargetPoint = PlayerMgr.Inst.PlayerPoint;
				leapTargetPoint = Tool2D.GetNavMeshPointIngoreZ(leapTargetPoint);
				LeapDownAttack(leapTargetPoint);
				ShowLeapDownAttackFireWarning(leapTargetPoint);
				Vector3 vector26 = Tool2D.IgnoreZPoint(base.transform.position);
				Vector3 vector27 = Tool2D.IgnoreZPoint(leapTargetPoint - vector26);
				float magnitude = vector27.magnitude;
				Vector3 vector28 = ((magnitude > 0.01f) ? vector27.normalized : Tool2D.GetDir());
				float num35 = Mathf.Max(leapTime, 0.01f);
				float num36 = magnitude / num35;
				float num37 = -8f * leapHeight / (num35 * num35);
				float upForce = (0f - num37) * num35 * 0.5f;
				base.Rigid.linearVelocity = vector28 * num36;
				SyncDotsVelocity();
				JumpStart_Dots(upForce, num37);
				SEMgr.Inst.boss53LeapDown.PlaySE(SEPlayMode.Replay, 3, Mathf.Max(0f, leapDownAttackJumpSEMinInterval));
			}
			float t4 = Mathf.Clamp01(Mathf.Max(0f, 0f - base.transform.position.z) / Mathf.Max(leapHeight, 0.01f));
			float t5 = Mathf.SmoothStep(0f, 1f, t4);
			float animationLegShadowLengthScale = Mathf.Lerp(1f, Mathf.Clamp01(leapDownAttackShadowMinLengthRatio), t5);
			movePerformence.SetAnimationLegShadowLengthScale(animationLegShadowLengthScale);
			if (base.isFalling && base.transform.position.z >= 0f)
			{
				JumpStop_Dots();
				base.Rigid.linearVelocity = Vector3.zero;
				SyncDotsVelocity();
				CamController.Inst.SetShock(leapDownAttackLandShock);
				SEMgr.Inst.boss53LeapDownLand.PlaySE(SEPlayMode.Replay, 3, Mathf.Max(0f, leapDownAttackLandSEMinInterval));
				state = MonsterState.AfterLeapDownAttack;
			}
			break;
		}
		case MonsterState.AfterLeapDownAttack:
			if (changedState)
			{
				HideLeapDownAttackFireWarning();
				AnimaPlay("Boss53_LeapDownAttackAfter", 0f);
				StraightGriundFire(base.transform.position + Vector3.up * crackStartRadius, Vector3.up);
				StraightGriundFire(base.transform.position + Vector3.down * crackStartRadius, Vector3.down);
				StraightGriundFire(base.transform.position + Vector3.left * crackStartRadius, Vector3.left);
				StraightGriundFire(base.transform.position + Vector3.right * crackStartRadius, Vector3.right);
				StraightGriundFire(base.transform.position + (Vector3.up + Vector3.left) * (0.7f * crackStartRadius), Vector3.up + Vector3.left);
				StraightGriundFire(base.transform.position + (Vector3.down + Vector3.right) * (0.7f * crackStartRadius), Vector3.down + Vector3.right);
				StraightGriundFire(base.transform.position + (Vector3.left + Vector3.down) * (0.7f * crackStartRadius), Vector3.left + Vector3.down);
				StraightGriundFire(base.transform.position + (Vector3.right + Vector3.up) * (0.7f * crackStartRadius), Vector3.right + Vector3.up);
			}
			if (stateExistTime >= leapDownAttackAfterTime)
			{
				EnterNextSkill(skipWallBlockCheck: true);
			}
			break;
		case MonsterState.PreFullSalvo:
			if (changedState)
			{
				state = MonsterState.FullSalvo;
			}
			break;
		case MonsterState.FullSalvo:
			if (changedState)
			{
				StartPreparedInterference();
				fullSalvoLauncherAFiredCount = 0;
				fullSalvoLauncherBFiredCount = 0;
				fullSalvoLauncherATimer = 0f - fullSalvoLauncherAFirstDelay;
				fullSalvoLauncherBTimer = 0f - fullSalvoLauncherBFirstDelay;
			}
			UpdateFullSalvoLauncher(fullSalvoLauncherA, fullSalvoLauncherAOffset, ref fullSalvoLauncherATimer, ref fullSalvoLauncherAFiredCount);
			UpdateFullSalvoLauncher(fullSalvoLauncherB, fullSalvoLauncherBOffset, ref fullSalvoLauncherBTimer, ref fullSalvoLauncherBFiredCount);
			if (fullSalvoLauncherAFiredCount >= fullSalvoMissileCount && fullSalvoLauncherBFiredCount >= fullSalvoMissileCount)
			{
				state = MonsterState.AfterFullSalvo;
			}
			break;
		case MonsterState.AfterFullSalvo:
			_ = changedState;
			if (stateExistTime >= fullSalvoAfterTime)
			{
				EnterNextSkill();
			}
			break;
		case MonsterState.PreConvergingBombardment:
			if (stateExistTime >= convergingBombardmentPreTime)
			{
				state = MonsterState.ConvergingBombardment;
			}
			break;
		case MonsterState.ConvergingBombardment:
			if (changedState)
			{
				StartPreparedInterference();
				PrepareConvergingBombardment();
			}
			UpdateConvergingBombardment();
			if (convergingBombardmentStepIndex >= GetConvergingBombardmentTotalStepCount())
			{
				state = MonsterState.AfterConvergingBombardment;
			}
			break;
		case MonsterState.AfterConvergingBombardment:
			if (stateExistTime >= convergingBombardmentAfterTime)
			{
				EnterNextSkill();
			}
			break;
		case MonsterState.PreMiniLightBullet:
			if (changedState)
			{
				state = MonsterState.MiniLightBullet;
			}
			break;
		case MonsterState.MiniLightBullet:
			if (changedState)
			{
				StartPreparedInterference();
				miniLightBulletFiredCount = 0;
				miniLightBulletTimer = 0f;
			}
			UpdateMiniLightBullet();
			if (stateExistTime >= miniLightBulletDuration)
			{
				state = MonsterState.AfterMiniLightBullet;
			}
			break;
		case MonsterState.AfterMiniLightBullet:
			_ = changedState;
			if (stateExistTime >= miniLightBulletAfterTime)
			{
				EnterNextSkill();
			}
			break;
		case MonsterState.PreDodgeMiniLightBullet:
			if (changedState)
			{
				state = MonsterState.DodgeMiniLightBullet;
			}
			break;
		case MonsterState.DodgeMiniLightBullet:
			if (changedState)
			{
				StartPreparedInterference();
				miniLightBulletFiredCount = 0;
				miniLightBulletTimer = 0f;
				Vector3 vector17 = Tool2D.IgnoreZPoint(PlayerMgr.Inst.PlayerPoint - base.transform.position);
				Vector3 b = ((vector17.sqrMagnitude > 0.001f) ? vector17.normalized : Tool2D.GetDir());
				Vector3 vector18 = new Vector3(0f - b.y, b.x, 0f);
				if (UnityEngine.Random.value < 0.5f)
				{
					vector18 = -vector18;
				}
				Vector3 normalized6 = Vector3.Lerp(vector18, b, dodgeMiniLightBulletToPlayerRatio).normalized;
				JumpMoveTo(base.transform.position + normalized6 * jumpMoveDistance);
			}
			if (moveState == MoveState.JumpToTarget)
			{
				UpdateMiniLightBullet(dodgeMiniLightBulletFireInterval);
			}
			else if (moveState == MoveState.JumpSlide || moveState == MoveState.AfterJumpToTarget || moveState == MoveState.JumpFinished)
			{
				state = MonsterState.AfterDodgeMiniLightBullet;
			}
			break;
		case MonsterState.AfterDodgeMiniLightBullet:
			if (changedState)
			{
				ShootDodgeChargeLightBullet();
			}
			if (stateExistTime >= dodgeMiniLightBulletChargeLightBulletChargeTime + dodgeMiniLightBulletAfterTime)
			{
				EnterNextSkill();
			}
			break;
		case MonsterState.PreRotateStrafe:
			if (changedState)
			{
				state = MonsterState.RotateStrafe;
			}
			break;
		case MonsterState.RotateStrafe:
		{
			if (changedState)
			{
				StartPreparedInterference();
				moveState = MoveState.LockMove;
				ClearBossMoveLock();
				miniLightBulletFiredCount = 0;
				miniLightBulletTimer = 0f;
				rotateStrafeRotateSign = ((!(UnityEngine.Random.value < 0.5f)) ? 1 : (-1));
				rotateStrafeTurret.SetTrackPlayer(enable: false);
				Vector3 vector9 = Tool2D.IgnoreZPoint(base.transform.position);
				Vector3 vector10 = Tool2D.IgnoreZPoint(PlayerMgr.Inst.PlayerPoint - vector9);
				Vector3 vector11 = ((vector10.sqrMagnitude > 0.001f) ? vector10.normalized : Tool2D.GetDir());
				Vector3 vector12 = new Vector3(0f - vector11.y, vector11.x, 0f);
				if (UnityEngine.Random.value < 0.5f)
				{
					vector12 = -vector12;
				}
				rotateStrafeTargetPoint = Tool2D.GetNavMeshPointIngoreZ(vector9 + vector12 * rotateStrafeMoveDistance);
				GetNavInfo(rotateStrafeTargetPoint);
			}
			GetNavInfo(rotateStrafeTargetPoint);
			if (!navInfo.allCornerArrived)
			{
				SetBossMove(ToPointDir(navInfo.ToGoPoint) * MoveSpeed);
			}
			else
			{
				ClearBossMoveLock();
				SetMove(Vector3.zero);
			}
			CheckNavInfo();
			float num7 = stateExistTime - rotateStrafeWarmUpTime;
			float num8 = rotateStrafeRotateSpeed;
			if (num7 < 0f)
			{
				float t3 = Mathf.Clamp01(stateExistTime / Mathf.Max(0.01f, rotateStrafeWarmUpTime));
				num8 *= Mathf.SmoothStep(0f, 1f, t3);
			}
			Vector3 localEulerAngles = rotateStrafeTurret.turretRotateRoot.localEulerAngles;
			localEulerAngles.y += num8 * (float)rotateStrafeRotateSign * Time.deltaTime;
			rotateStrafeTurret.turretRotateRoot.localEulerAngles = localEulerAngles;
			if (num7 >= 0f)
			{
				UpdateMiniLightBullet(rotateStrafeWarmUpTime + rotateStrafeRotateTime, rotateStrafeFireInterval);
			}
			if (stateExistTime >= rotateStrafeWarmUpTime + rotateStrafeRotateTime)
			{
				state = MonsterState.AfterRotateStrafe;
			}
			break;
		}
		case MonsterState.AfterRotateStrafe:
			if (changedState)
			{
				rotateStrafeTurret.SetTrackPlayer(enable: true);
				ClearBossMoveLock();
				SetMove(Vector3.zero);
				EnterMoveDecision();
			}
			if (stateExistTime >= rotateStrafeAfterTime)
			{
				EnterNextSkill();
			}
			break;
		case MonsterState.PreChargeLightBullet:
			if (changedState)
			{
				state = MonsterState.ChargeLightBullet;
			}
			break;
		case MonsterState.ChargeLightBullet:
			if (changedState)
			{
				StartPreparedInterference();
				ShootChargeLightBulletFromLauncher(miniLightBulletLauncherA, miniLightBulletLauncherAOffset);
				ShootChargeLightBulletFromLauncher(miniLightBulletLauncherB, miniLightBulletLauncherBOffset);
				state = MonsterState.AfterChargeLightBullet;
			}
			break;
		case MonsterState.AfterChargeLightBullet:
			_ = changedState;
			if (stateExistTime >= chargeLightBulletChargeTime + chargeLightBulletAfterTime)
			{
				EnterNextSkill();
			}
			break;
		case MonsterState.PreTripleChargeLightBullet:
			if (changedState)
			{
				state = MonsterState.TripleChargeLightBullet;
			}
			break;
		case MonsterState.TripleChargeLightBullet:
			if (changedState)
			{
				StartPreparedInterference();
				tripleChargeLightBulletFiredCount = 0;
				tripleChargeLightBulletTimer = 0f;
				ShootTripleChargeLightBulletRound(tripleChargeLightBulletFirstChargeTime);
			}
			tripleChargeLightBulletTimer += Time.deltaTime;
			if (tripleChargeLightBulletFiredCount < 3)
			{
				float num22 = ((tripleChargeLightBulletFiredCount == 1) ? tripleChargeLightBulletFirstChargeTime : tripleChargeLightBulletNextChargeTime);
				if (tripleChargeLightBulletTimer >= num22)
				{
					tripleChargeLightBulletTimer = 0f;
					ShootTripleChargeLightBulletRound(tripleChargeLightBulletNextChargeTime);
				}
			}
			else if (tripleChargeLightBulletTimer >= tripleChargeLightBulletNextChargeTime)
			{
				state = MonsterState.AfterTripleChargeLightBullet;
			}
			break;
		case MonsterState.AfterTripleChargeLightBullet:
			if (stateExistTime >= tripleChargeLightBulletAfterTime)
			{
				EnterNextSkill();
			}
			break;
		case MonsterState.PreStraightLaser:
			if (changedState)
			{
				state = MonsterState.StraightLaser;
			}
			break;
		case MonsterState.StraightLaser:
		{
			if (changedState)
			{
				StartPreparedInterference();
				StartLaserChargeBodyPerformance(straightLaserChargeTime);
				straightLaserMoveLocked = false;
				straightLaserMoveStartTime = -1f;
				straightLaserActiveLasers.Clear();
				straightLaserStartPoints.Clear();
				straightLaserDirections.Clear();
				Vector3 vector = Tool2D.IgnoreZPoint(base.transform.position);
				Vector3 vector2 = Tool2D.IgnoreZPoint(PlayerMgr.Inst.PlayerPoint - vector);
				Vector3 oldDir = ((vector2.sqrMagnitude > 0.001f) ? vector2.normalized : Tool2D.GetDir());
				int num2 = Mathf.Max(1, straightLaserCount);
				float num3 = straightLaserSpreadAngle * 0.5f;
				for (int k = 0; k < num2; k++)
				{
					float degree = ((num2 == 1) ? 0f : Mathf.Lerp(0f - num3, num3, (float)k / (float)(num2 - 1)));
					Vector3 normalized = Tool2D.GetDir(oldDir, degree).normalized;
					Vector3 vector3 = vector + normalized * straightLaserStartDistance;
					Vector3 straightLaserEndPoint = GetStraightLaserEndPoint(vector3, normalized, straightLaserStartTiltAngle);
					Boss53_Laser component = ObjPoolMgr.Inst.GetGO("Prefabs/EF/" + straightLaserPrefabName, vector3).GetComponent<Boss53_Laser>();
					component.Initialize(vector3, straightLaserStartHeight, straightLaserEndPoint, straightLaserChargeTime);
					straightLaserActiveLasers.Add(component);
					straightLaserStartPoints.Add(vector3);
					straightLaserDirections.Add(normalized);
				}
			}
			if (!straightLaserMoveLocked)
			{
				Vector3 vector4 = Tool2D.IgnoreZPoint(base.transform.position);
				Vector3 vector5 = Tool2D.IgnoreZPoint(PlayerMgr.Inst.PlayerPoint - vector4);
				Vector3 vector6 = ((vector5.sqrMagnitude > 0.001f) ? vector5.normalized : Tool2D.GetDir());
				int count = straightLaserActiveLasers.Count;
				float num4 = straightLaserSpreadAngle * 0.5f;
				for (int l = 0; l < count; l++)
				{
					float degree2 = ((count == 1) ? 0f : Mathf.Lerp(0f - num4, num4, (float)l / (float)(count - 1)));
					Vector3 normalized2 = Tool2D.GetDir(vector6, degree2).normalized;
					Vector3 vector7 = vector4 + normalized2 * straightLaserStartDistance;
					straightLaserDirections[l] = normalized2;
					straightLaserStartPoints[l] = vector7;
					straightLaserActiveLasers[l].UpdateChargeStartPoint(vector7, straightLaserStartHeight);
				}
				if (stateExistTime >= straightLaserChargeTime && !IsJumpMoveState())
				{
					rotateStrafeTurret.SetTrackPlayer(enable: false);
					ClearBossMoveLock();
					SetMove(Vector3.zero);
					base.CurrentMotion = Vector3.zero;
					moveState = MoveState.LockMove;
					straightLaserMoveLocked = true;
					StartLaserFireRootPerformance(vector6, enableRootRecoil: true);
					for (int m = 0; m < straightLaserActiveLasers.Count; m++)
					{
						straightLaserActiveLasers[m].BeginFireToGround();
					}
				}
			}
			if (laserRootRecoilActive)
			{
				UpdateStraightLaserStartPointsForRootRecoil();
			}
			if (straightLaserMoveLocked && straightLaserMoveStartTime < 0f && HaveAllLasersHitGround(straightLaserActiveLasers))
			{
				straightLaserMoveStartTime = stateExistTime + Mathf.Max(0f, laserHitGroundPauseTime);
			}
			bool flag = straightLaserMoveStartTime >= 0f && stateExistTime >= straightLaserMoveStartTime;
			float t2 = (flag ? Mathf.Clamp01((stateExistTime - straightLaserMoveStartTime) / Mathf.Max(straightLaserLiftTime, 0.01f)) : 0f);
			float tiltAngle2 = Mathf.Lerp(straightLaserStartTiltAngle, straightLaserEndTiltAngle, t2);
			for (int n = 0; n < straightLaserActiveLasers.Count; n++)
			{
				straightLaserActiveLasers[n].target.position = GetStraightLaserEndPoint(straightLaserStartPoints[n], straightLaserDirections[n], tiltAngle2);
			}
			if (flag)
			{
				float remainingTime = straightLaserMoveStartTime + straightLaserLiftTime - stateExistTime;
				TryStartLaserBodyRecovery(remainingTime);
			}
			if (flag && stateExistTime >= straightLaserMoveStartTime + straightLaserLiftTime)
			{
				state = MonsterState.AfterStraightLaser;
			}
			break;
		}
		case MonsterState.AfterStraightLaser:
			if (changedState)
			{
				EndLaserFireRootPerformance();
				if (!independentLaserPreRecycleFadeStarted)
				{
					for (int i = 0; i < straightLaserActiveLasers.Count; i++)
					{
						straightLaserActiveLasers[i].RecycleLaser();
					}
				}
				rotateStrafeTurret.SetTrackPlayer(enable: true);
				ClearBossMoveLock();
				EnterMoveDecision();
			}
			if (!independentLaserPreRecycleFadeStarted)
			{
				float t = Mathf.Clamp01(stateExistTime / Mathf.Max(straightLaserAfterTime, 0.01f));
				float tiltAngle = Mathf.Lerp(straightLaserEndTiltAngle, 89.9f, t);
				for (int j = 0; j < straightLaserActiveLasers.Count; j++)
				{
					straightLaserActiveLasers[j].target.position = GetStraightLaserEndPoint(straightLaserStartPoints[j], straightLaserDirections[j], tiltAngle);
				}
			}
			if (stateExistTime >= straightLaserAfterTime)
			{
				straightLaserActiveLasers.Clear();
				straightLaserStartPoints.Clear();
				straightLaserDirections.Clear();
				independentLaserPreRecycleFadeStarted = false;
				EnterNextSkill();
			}
			break;
		case MonsterState.PreCrossLaser:
			if (changedState)
			{
				state = MonsterState.CrossLaser;
			}
			break;
		case MonsterState.CrossLaser:
		{
			if (changedState)
			{
				StartPreparedInterference();
				StartLaserChargeBodyPerformance(crossLaserChargeTime);
				crossLaserMoveLocked = false;
				crossLaserMoveStartTime = -1f;
				crossLaserActiveLasers.Clear();
				Vector3 vector19 = Tool2D.IgnoreZPoint(base.transform.position);
				Vector3 vector20 = Tool2D.IgnoreZPoint(PlayerMgr.Inst.PlayerPoint - vector19);
				Vector3 vector21 = ((vector20.sqrMagnitude > 0.001f) ? vector20.normalized : Tool2D.GetDir());
				crossLaserTargetCenter = vector19;
				crossLaserBaseDirection = vector21;
				int num23 = Mathf.Max(1, crossLaserCount);
				float num24 = crossLaserSpreadAngle * 0.5f;
				for (int num25 = 0; num25 < num23; num25++)
				{
					float degree3 = ((num23 == 1) ? 0f : Mathf.Lerp(0f - num24, num24, (float)num25 / (float)(num23 - 1)));
					Vector3 normalized7 = Tool2D.GetDir(vector21, degree3).normalized;
					Vector3 vector22 = vector19 + normalized7 * crossLaserStartDistance;
					Vector3 crossLaserEndPoint = GetCrossLaserEndPoint(vector19, vector21, num25, num23, 0f, crossLaserStartDistance);
					Boss53_Laser component3 = ObjPoolMgr.Inst.GetGO("Prefabs/EF/" + crossLaserPrefabName, vector22).GetComponent<Boss53_Laser>();
					component3.Initialize(vector22, crossLaserStartHeight, crossLaserEndPoint, crossLaserChargeTime);
					crossLaserActiveLasers.Add(component3);
				}
			}
			if (!crossLaserMoveLocked)
			{
				Vector3 vector23 = Tool2D.IgnoreZPoint(base.transform.position);
				Vector3 vector24 = Tool2D.IgnoreZPoint(PlayerMgr.Inst.PlayerPoint - vector23);
				Vector3 vector25 = ((vector24.sqrMagnitude > 0.001f) ? vector24.normalized : Tool2D.GetDir());
				int num26 = Mathf.Max(1, crossLaserCount);
				float num27 = crossLaserSpreadAngle * 0.5f;
				for (int num28 = 0; num28 < crossLaserActiveLasers.Count; num28++)
				{
					float degree4 = ((num26 == 1) ? 0f : Mathf.Lerp(0f - num27, num27, (float)num28 / (float)(num26 - 1)));
					Vector3 normalized8 = Tool2D.GetDir(vector25, degree4).normalized;
					Vector3 startPoint2 = vector23 + normalized8 * crossLaserStartDistance;
					crossLaserActiveLasers[num28].UpdateChargeStartPoint(startPoint2, crossLaserStartHeight);
				}
				crossLaserTargetCenter = vector23;
				crossLaserBaseDirection = vector25;
				if (stateExistTime >= crossLaserChargeTime && !IsJumpMoveState())
				{
					rotateStrafeTurret.SetTrackPlayer(enable: false);
					ClearBossMoveLock();
					SetMove(Vector3.zero);
					base.CurrentMotion = Vector3.zero;
					moveState = MoveState.LockMove;
					crossLaserMoveLocked = true;
					crossLaserTargetCenter = vector23;
					StartLaserFireRootPerformance(vector25, enableRootRecoil: true);
					for (int num29 = 0; num29 < crossLaserActiveLasers.Count; num29++)
					{
						crossLaserActiveLasers[num29].BeginFireToGround();
					}
				}
			}
			if (laserRootRecoilActive)
			{
				UpdateCrossLaserStartPointsForRootRecoil();
			}
			if (crossLaserMoveLocked && crossLaserMoveStartTime < 0f && HaveAllLasersHitGround(crossLaserActiveLasers))
			{
				crossLaserMoveStartTime = stateExistTime + Mathf.Max(0f, laserHitGroundPauseTime);
			}
			bool flag3 = crossLaserMoveStartTime >= 0f && stateExistTime >= crossLaserMoveStartTime;
			float num30 = 0f;
			if (flag3)
			{
				float num31 = stateExistTime - crossLaserMoveStartTime;
				float num32 = Mathf.Min(crossLaserAccelerateTime, crossLaserMoveTime);
				float num33 = 1f / Mathf.Max(crossLaserMoveTime - num32 * 0.5f, 0.01f);
				num30 = ((num31 < num32) ? (0.5f * num33 * num31 * num31 / Mathf.Max(num32, 0.01f)) : (num33 * (num31 - num32 * 0.5f)));
				num30 = Mathf.Clamp01(num30);
			}
			float outerRingDistance = Mathf.Lerp(crossLaserStartDistance, crossLaserOuterDistance, num30);
			for (int num34 = 0; num34 < crossLaserActiveLasers.Count; num34++)
			{
				crossLaserActiveLasers[num34].target.position = GetCrossLaserEndPoint(crossLaserTargetCenter, crossLaserBaseDirection, num34, crossLaserActiveLasers.Count, num30, outerRingDistance);
			}
			if (flag3)
			{
				float remainingTime3 = crossLaserMoveStartTime + crossLaserMoveTime - stateExistTime;
				TryStartIndependentLaserPreRecycleFade(remainingTime3, crossLaserActiveLasers);
				TryStartLaserBodyRecovery(remainingTime3);
			}
			if (flag3 && stateExistTime >= crossLaserMoveStartTime + crossLaserMoveTime)
			{
				CompleteIndependentLaserPreRecycleFade(crossLaserActiveLasers);
				state = MonsterState.AfterCrossLaser;
			}
			break;
		}
		case MonsterState.AfterCrossLaser:
			if (changedState)
			{
				EndLaserFireRootPerformance();
				if (!independentLaserPreRecycleFadeStarted)
				{
					for (int num20 = 0; num20 < crossLaserActiveLasers.Count; num20++)
					{
						crossLaserActiveLasers[num20].RecycleLaser();
					}
				}
				rotateStrafeTurret.SetTrackPlayer(enable: true);
				ClearBossMoveLock();
				EnterMoveDecision();
			}
			if (!independentLaserPreRecycleFadeStarted)
			{
				for (int num21 = 0; num21 < crossLaserActiveLasers.Count; num21++)
				{
					crossLaserActiveLasers[num21].target.position = GetCrossLaserEndPoint(crossLaserTargetCenter, crossLaserBaseDirection, num21, crossLaserActiveLasers.Count, 1f, crossLaserOuterDistance);
				}
			}
			if (stateExistTime >= crossLaserAfterTime)
			{
				crossLaserActiveLasers.Clear();
				independentLaserPreRecycleFadeStarted = false;
				EnterNextSkill();
			}
			break;
		case MonsterState.PreRotateLaser:
			if (changedState)
			{
				state = MonsterState.RotateLaser;
			}
			break;
		case MonsterState.RotateLaser:
		{
			if (changedState)
			{
				StartPreparedInterference();
				StartLaserChargeBodyPerformance(rotateLaserChargeTime);
				rotateLaserMoveLocked = false;
				rotateLaserMoveStartTime = -1f;
				rotateLaserCurrentAngle = 0f;
				rotateLaserRotateSign = ((!(UnityEngine.Random.value < 0.5f)) ? 1 : (-1));
				rotateLaserActiveLasers.Clear();
				rotateLaserBaseAngles.Clear();
				rotateLaserStartPoints.Clear();
				rotateLaserDirections.Clear();
				Vector3 vector13 = Tool2D.IgnoreZPoint(base.transform.position);
				int num9 = Mathf.Max(1, rotateLaserCount);
				for (int num10 = 0; num10 < num9; num10++)
				{
					float num11 = rotateLaserStartAngleOffset + (float)num10 * 360f / (float)num9;
					Vector3 normalized4 = Tool2D.GetDir(num11).normalized;
					Vector3 vector14 = vector13 + normalized4 * rotateLaserStartDistance;
					Vector3 rotateLaserEndPoint = GetRotateLaserEndPoint(vector14, normalized4, 0f);
					Boss53_Laser component2 = ObjPoolMgr.Inst.GetGO("Prefabs/EF/" + rotateLaserPrefabName, vector14).GetComponent<Boss53_Laser>();
					component2.Initialize(vector14, rotateLaserStartHeight, rotateLaserEndPoint, rotateLaserChargeTime);
					rotateLaserActiveLasers.Add(component2);
					rotateLaserBaseAngles.Add(num11);
					rotateLaserStartPoints.Add(vector14);
					rotateLaserDirections.Add(normalized4);
				}
			}
			if (!rotateLaserMoveLocked && stateExistTime >= rotateLaserChargeTime && !IsJumpMoveState())
			{
				rotateStrafeTurret.SetTrackPlayer(enable: false);
				ClearBossMoveLock();
				SetMove(Vector3.zero);
				base.CurrentMotion = Vector3.zero;
				moveState = MoveState.LockMove;
				rotateLaserMoveLocked = true;
				StartLaserFireRootPerformance(Vector3.zero, enableRootRecoil: false);
				for (int num12 = 0; num12 < rotateLaserActiveLasers.Count; num12++)
				{
					rotateLaserActiveLasers[num12].BeginFireToGround();
				}
			}
			if (rotateLaserMoveLocked && rotateLaserMoveStartTime < 0f && HaveAllLasersHitGround(rotateLaserActiveLasers))
			{
				rotateLaserMoveStartTime = stateExistTime + Mathf.Max(0f, laserHitGroundPauseTime);
			}
			bool flag2 = rotateLaserMoveStartTime >= 0f && stateExistTime >= rotateLaserMoveStartTime;
			if (flag2)
			{
				float num13 = stateExistTime - rotateLaserMoveStartTime;
				float num14 = ((rotateLaserRotateAccelerateTime > 0f) ? Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(num13 / rotateLaserRotateAccelerateTime)) : 1f);
				float num15 = rotateLaserRotateSpeed * num14 * (float)rotateLaserRotateSign * Time.deltaTime;
				rotateLaserCurrentAngle -= num15;
				Vector3 localEulerAngles2 = rotateStrafeTurret.turretRotateRoot.localEulerAngles;
				localEulerAngles2.y += num15;
				rotateStrafeTurret.turretRotateRoot.localEulerAngles = localEulerAngles2;
			}
			float distanceProgress = 0f;
			if (flag2)
			{
				float num16 = stateExistTime - rotateLaserMoveStartTime;
				float num17 = Mathf.Max(rotateLaserLiftTime, 0.01f);
				float num18 = Mathf.Max(rotateLaserReturnTime, 0.01f);
				distanceProgress = ((num16 <= num17) ? Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(num16 / num17)) : Mathf.SmoothStep(1f, 0f, Mathf.Clamp01((num16 - num17) / num18)));
			}
			Vector3 vector15 = Tool2D.IgnoreZPoint(base.transform.position);
			for (int num19 = 0; num19 < rotateLaserActiveLasers.Count; num19++)
			{
				Vector3 normalized5 = Tool2D.GetDir(rotateLaserBaseAngles[num19] + rotateLaserCurrentAngle).normalized;
				Vector3 vector16 = vector15 + normalized5 * rotateLaserStartDistance;
				rotateLaserDirections[num19] = normalized5;
				rotateLaserStartPoints[num19] = vector16;
				rotateLaserActiveLasers[num19].UpdateStartPoint(vector16, rotateLaserStartHeight);
				rotateLaserActiveLasers[num19].target.position = GetRotateLaserEndPoint(vector16, normalized5, distanceProgress);
			}
			if (flag2)
			{
				float remainingTime2 = rotateLaserMoveStartTime + rotateLaserLiftTime + rotateLaserReturnTime - stateExistTime;
				TryStartIndependentLaserPreRecycleFade(remainingTime2, rotateLaserActiveLasers);
				TryStartLaserBodyRecovery(remainingTime2);
			}
			if (flag2 && stateExistTime >= rotateLaserMoveStartTime + rotateLaserLiftTime + rotateLaserReturnTime)
			{
				CompleteIndependentLaserPreRecycleFade(rotateLaserActiveLasers);
				state = MonsterState.AfterRotateLaser;
			}
			break;
		}
		case MonsterState.AfterRotateLaser:
			if (changedState)
			{
				EndLaserFireRootPerformance();
				if (!independentLaserPreRecycleFadeStarted)
				{
					for (int num5 = 0; num5 < rotateLaserActiveLasers.Count; num5++)
					{
						rotateLaserActiveLasers[num5].RecycleLaser();
					}
				}
				rotateStrafeTurret.SetTrackPlayer(enable: true);
				ClearBossMoveLock();
				EnterMoveDecision();
			}
			if (!independentLaserPreRecycleFadeStarted)
			{
				Vector3 vector8 = Tool2D.IgnoreZPoint(base.transform.position);
				for (int num6 = 0; num6 < rotateLaserActiveLasers.Count; num6++)
				{
					Vector3 normalized3 = Tool2D.GetDir(rotateLaserBaseAngles[num6] + rotateLaserCurrentAngle).normalized;
					Vector3 startPoint = vector8 + normalized3 * rotateLaserStartDistance;
					rotateLaserActiveLasers[num6].target.position = GetRotateLaserEndPoint(startPoint, normalized3, 0f);
				}
			}
			if (stateExistTime >= rotateLaserAfterTime)
			{
				rotateLaserActiveLasers.Clear();
				rotateLaserBaseAngles.Clear();
				rotateLaserStartPoints.Clear();
				rotateLaserDirections.Clear();
				independentLaserPreRecycleFadeStarted = false;
				EnterNextSkill();
			}
			break;
		case MonsterState.PreClusterMissile:
			if (changedState)
			{
				state = MonsterState.ClusterMissile;
			}
			break;
		case MonsterState.ClusterMissile:
			if (changedState)
			{
				StartPreparedInterference();
				FireClusterMissileSkill();
				state = MonsterState.AfterClusterMissile;
			}
			break;
		case MonsterState.AfterClusterMissile:
			_ = changedState;
			if (stateExistTime >= clusterMissileAfterTime)
			{
				EnterNextSkill();
			}
			break;
		case MonsterState.PreMultiClusterMissile:
			if (changedState)
			{
				state = MonsterState.MultiClusterMissile;
			}
			break;
		case MonsterState.MultiClusterMissile:
			if (changedState)
			{
				StartPreparedInterference();
				BeginMultiClusterMissileSkill();
			}
			UpdateMultiClusterMissileSkill();
			break;
		case MonsterState.AfterMultiClusterMissile:
			if (stateExistTime >= multiClusterMissileAfterTime)
			{
				EnterNextSkill();
			}
			break;
		case MonsterState.PreMissileCorridor:
			if (changedState)
			{
				rotateStrafeTurret.SetTrackPlayer(enable: true);
				ClearBossMoveLock();
				SetMove(Vector3.zero);
				base.CurrentMotion = Vector3.zero;
				moveState = MoveState.LockMove;
			}
			SetMove(Vector3.zero);
			if (stateExistTime >= missileCorridorPreTime)
			{
				state = MonsterState.MissileCorridor;
			}
			break;
		case MonsterState.MissileCorridor:
			if (changedState)
			{
				StartPreparedInterference();
				PrepareMissileCorridor();
			}
			SetMove(Vector3.zero);
			UpdateMissileCorridor();
			if (missileCorridorFiredCount >= Mathf.Max(0, missileCorridorMissileCount))
			{
				state = MonsterState.AfterMissileCorridor;
			}
			break;
		case MonsterState.AfterMissileCorridor:
			if (changedState)
			{
				rotateStrafeTurret.SetTrackPlayer(enable: true);
				ClearBossMoveLock();
				SetMove(Vector3.zero);
				base.CurrentMotion = Vector3.zero;
				EnterMoveDecision();
			}
			if (stateExistTime >= missileCorridorAfterTime)
			{
				EnterNextSkill();
			}
			break;
		case MonsterState.PreLaserMissileCorridor:
			if (changedState)
			{
				rotateStrafeTurret.SetTrackPlayer(enable: true);
				ClearBossMoveLock();
				SetMove(Vector3.zero);
				base.CurrentMotion = Vector3.zero;
				moveState = MoveState.LockMove;
			}
			SetMove(Vector3.zero);
			if (stateExistTime >= laserMissileCorridorPreTime)
			{
				state = MonsterState.LaserMissileCorridor;
			}
			break;
		case MonsterState.LaserMissileCorridor:
			if (changedState)
			{
				StartPreparedInterference();
				PrepareMissileCorridor();
				PrepareLaserMissileCorridorLaser();
			}
			SetMove(Vector3.zero);
			UpdateMissileCorridor();
			if (!laserMissileCorridorLaserCreated && stateExistTime >= Mathf.Max(0f, laserMissileCorridorLaserDelay))
			{
				CreateLaserMissileCorridorLaser();
			}
			UpdateLaserMissileCorridorLaser();
			if (missileCorridorFiredCount >= Mathf.Max(0, missileCorridorMissileCount) && laserMissileCorridorLaserCompleted)
			{
				state = MonsterState.AfterLaserMissileCorridor;
			}
			break;
		case MonsterState.AfterLaserMissileCorridor:
			if (changedState)
			{
				RecycleLaserMissileCorridorLasers();
				rotateStrafeTurret.SetTrackPlayer(enable: true);
				ClearBossMoveLock();
				SetMove(Vector3.zero);
				base.CurrentMotion = Vector3.zero;
				EnterMoveDecision();
			}
			if (stateExistTime >= laserMissileCorridorAfterTime)
			{
				EnterNextSkill();
			}
			break;
		case MonsterState.PreCombinedArmsAttack:
			if (changedState)
			{
				rotateStrafeTurret.SetTrackPlayer(enable: true);
				ClearBossMoveLock();
				SetMove(Vector3.zero);
				base.CurrentMotion = Vector3.zero;
				moveState = MoveState.LockMove;
			}
			SetMove(Vector3.zero);
			if (stateExistTime >= combinedArmsPreTime)
			{
				state = MonsterState.CombinedArmsAttack;
			}
			break;
		case MonsterState.CombinedArmsAttack:
		{
			if (changedState)
			{
				StartPreparedInterference();
				PrepareCombinedArmsAttack();
			}
			SetMove(Vector3.zero);
			UpdateCombinedArmsMissiles();
			UpdateCombinedArmsMiniBullets();
			UpdateCombinedArmsClusterMissile();
			if (!combinedArmsLasersCreated && stateExistTime >= combinedArmsLaserStartDelay)
			{
				CreateCombinedArmsLasers();
			}
			UpdateCombinedArmsLasers();
			float num = combinedArmsLaserStartDelay + combinedArmsLaserChargeTime + combinedArmsLaserLiftTime;
			if (combinedArmsLasersCreated && stateExistTime >= num)
			{
				state = MonsterState.AfterCombinedArmsAttack;
			}
			break;
		}
		case MonsterState.AfterCombinedArmsAttack:
			if (changedState)
			{
				RecycleCombinedArmsLasers();
				rotateStrafeTurret.SetTrackPlayer(enable: true);
				ClearBossMoveLock();
				SetMove(Vector3.zero);
				base.CurrentMotion = Vector3.zero;
				EnterMoveDecision();
			}
			if (stateExistTime >= combinedArmsAfterTime)
			{
				EnterNextSkill();
			}
			break;
		default:
			throw new ArgumentOutOfRangeException();
		}
		UpdateInterference();
		UpdateLaserRootRecoil();
		MoveUpdate();
	}

	public override void AnimaAction(string animaName)
	{
		switch (animaName)
		{
		case "PreLeapDownAttack":
			state = MonsterState.LeapDownAttack;
			break;
		case "AfterLeapDownAttack":
			movePerformence.ExitAnimationState();
			AnimaStop(0.1f);
			EnterMoveDecision();
			break;
		case "SecondStage":
			if (state == MonsterState.SecondStage)
			{
				movePerformence.ExitAnimationState();
				AnimaStop(0.1f);
				EnterMoveDecision();
				EnterSkill(Boss53SkillType.RotateLaser);
				PrepareSkillInterference(Boss53SkillType.RotateLaser);
			}
			break;
		}
	}

	private void EnterNextSkill(bool skipWallBlockCheck = false)
	{
		StopInterference();
		RecycleLaserMissileCorridorLasers();
		if (!inSecondStage && (secondStageOverride || base.CurrentHPRatio <= secondStageHpRatio))
		{
			inSecondStage = true;
			currentComboIndex = -1;
			currentComboStepIndex = 0;
			hasNextComboSkill = false;
			selectSkillWaitTime = 0f;
			MoveSpeed = secondStageMoveSpeed;
			interferenceMissileCount = secondStageInterferenceMissileCount;
			interferenceMiniLightBulletCount = secondStageInterferenceBulletCountl;
			state = MonsterState.SecondStage;
			return;
		}
		if (!multiClusterMissileGuaranteedCastTriggered && base.CurrentHPRatio <= multiClusterMissileGuaranteedCastHpRatio)
		{
			multiClusterMissileGuaranteedCastTriggered = true;
			if (state != MonsterState.AfterMultiClusterMissile)
			{
				currentComboIndex = -1;
				currentComboStepIndex = 0;
				hasNextComboSkill = false;
				selectSkillWaitTime = 0f;
				EnterSkill(Boss53SkillType.MultiClusterMissile);
				PrepareSkillInterference(Boss53SkillType.MultiClusterMissile);
				return;
			}
		}
		selectSkillWallBlockChecked = skipWallBlockCheck;
		state = MonsterState.SelectSkill;
	}

	private void PrepareNextComboSkill()
	{
		selectSkillWaitTime = 0f;
		hasNextComboSkill = false;
		if (!HasAvailableComboStep())
		{
			if (currentComboIndex >= 0 && currentComboIndex < comboPoolItems.Length)
			{
				selectSkillWaitTime += Mathf.Max(0f, comboPoolItems[currentComboIndex].intervalAfterComb);
			}
			SelectNewCombo();
		}
		if (HasAvailableComboStep())
		{
			Boss53ComboStep boss53ComboStep = comboPoolItems[currentComboIndex].steps[currentComboStepIndex];
			nextComboSkill = boss53ComboStep.skill;
			selectSkillWaitTime += Mathf.Max(0f, boss53ComboStep.intervalBeforeSkill);
			hasNextComboSkill = true;
			currentComboStepIndex++;
		}
	}

	private bool HasAvailableComboStep()
	{
		if (currentComboIndex >= 0 && currentComboIndex < comboPoolItems.Length && comboPoolItems[currentComboIndex].steps != null)
		{
			return currentComboStepIndex < comboPoolItems[currentComboIndex].steps.Length;
		}
		return false;
	}

	private void SelectNewCombo()
	{
		int num = currentComboIndex;
		currentComboIndex = -1;
		currentComboStepIndex = 0;
		if (comboPoolItems == null || comboPoolItems.Length == 0)
		{
			return;
		}
		bool flag = false;
		for (int i = 0; i < comboPoolItems.Length; i++)
		{
			if (i != num && IsSelectableCombo(i))
			{
				flag = true;
				break;
			}
		}
		int num2 = 0;
		for (int j = 0; j < comboPoolItems.Length; j++)
		{
			if (IsSelectableCombo(j) && (!flag || j != num))
			{
				num2 += comboPoolItems[j].weight;
			}
		}
		if (num2 <= 0)
		{
			return;
		}
		int num3 = UnityEngine.Random.Range(0, num2);
		for (int k = 0; k < comboPoolItems.Length; k++)
		{
			if (IsSelectableCombo(k) && (!flag || k != num))
			{
				num3 -= comboPoolItems[k].weight;
				if (num3 < 0)
				{
					currentComboIndex = k;
					currentComboStepIndex = 0;
					break;
				}
			}
		}
	}

	private bool IsSelectableCombo(int comboIndex)
	{
		if (comboPoolItems == null || comboIndex < 0 || comboIndex >= comboPoolItems.Length)
		{
			return false;
		}
		Boss53ComboItem boss53ComboItem = comboPoolItems[comboIndex];
		if (boss53ComboItem != null && (!boss53ComboItem.secondStageOnly || inSecondStage) && boss53ComboItem.weight > 0 && boss53ComboItem.steps != null)
		{
			return boss53ComboItem.steps.Length != 0;
		}
		return false;
	}

	private void EnterSkill(Boss53SkillType skill)
	{
		switch (skill)
		{
		case Boss53SkillType.LeapDownAttack:
			state = MonsterState.PreLeapDownAttack;
			break;
		case Boss53SkillType.FullSalvo:
			state = (useConvergingBombardmentForNextFullSalvo ? MonsterState.PreConvergingBombardment : MonsterState.PreFullSalvo);
			useConvergingBombardmentForNextFullSalvo = !useConvergingBombardmentForNextFullSalvo;
			break;
		case Boss53SkillType.MiniLightBullet:
			state = MonsterState.PreMiniLightBullet;
			break;
		case Boss53SkillType.DodgeMiniLightBullet:
			state = MonsterState.PreDodgeMiniLightBullet;
			break;
		case Boss53SkillType.RotateStrafe:
			state = MonsterState.PreRotateStrafe;
			break;
		case Boss53SkillType.ChargeLightBullet:
			state = MonsterState.PreChargeLightBullet;
			break;
		case Boss53SkillType.TripleChargeLightBullet:
			state = MonsterState.PreTripleChargeLightBullet;
			break;
		case Boss53SkillType.StraightLaser:
			state = MonsterState.PreStraightLaser;
			break;
		case Boss53SkillType.CrossLaser:
			state = MonsterState.PreCrossLaser;
			break;
		case Boss53SkillType.RotateLaser:
			state = MonsterState.PreRotateLaser;
			break;
		case Boss53SkillType.ClusterMissile:
			state = MonsterState.PreClusterMissile;
			break;
		case Boss53SkillType.CombinedArmsAttack:
			state = MonsterState.PreCombinedArmsAttack;
			break;
		case Boss53SkillType.MissileCorridor:
			state = MonsterState.PreMissileCorridor;
			break;
		case Boss53SkillType.LaserMissileCorridor:
			state = MonsterState.PreLaserMissileCorridor;
			break;
		case Boss53SkillType.MultiClusterMissile:
			state = MonsterState.PreMultiClusterMissile;
			break;
		}
	}

	private void PrepareSkillInterference(Boss53SkillType skill)
	{
		preparedInterferenceType = GetConfiguredInterferenceType(skill);
		preparedInterferenceDelay = Mathf.Max(0f, GetConfiguredInterferenceDelay(skill));
		activeInterferenceType = Boss53InterferenceType.None;
		interferenceStartTimer = 0f;
		interferenceActivationPending = false;
		interferenceStartedForCurrentSkill = false;
		interferenceFiredCount = 0;
		interferenceFireTimer = 0f;
	}

	private void StartPreparedInterference()
	{
		if (interferenceStartedForCurrentSkill)
		{
			return;
		}
		interferenceStartedForCurrentSkill = true;
		if (preparedInterferenceType != 0)
		{
			interferenceStartTimer = preparedInterferenceDelay;
			interferenceActivationPending = true;
			if (interferenceStartTimer <= 0f)
			{
				ActivatePreparedInterference();
			}
		}
	}

	private void ActivatePreparedInterference()
	{
		if (interferenceActivationPending)
		{
			interferenceActivationPending = false;
			activeInterferenceType = preparedInterferenceType;
			if (activeInterferenceType == Boss53InterferenceType.Random)
			{
				activeInterferenceType = ((UnityEngine.Random.value < 0.5f) ? Boss53InterferenceType.Missile : Boss53InterferenceType.MiniLightBullet);
			}
			interferenceFiredCount = 0;
			interferenceFireTimer = ((activeInterferenceType == Boss53InterferenceType.Missile) ? (0f - Mathf.Max(0f, interferenceMissileFirstDelay)) : (0f - Mathf.Max(0f, interferenceMiniLightBulletFirstDelay)));
		}
	}

	private void UpdateInterference()
	{
		UpdateInterferenceStartDelay();
		switch (activeInterferenceType)
		{
		case Boss53InterferenceType.Missile:
			UpdateMissileInterference();
			break;
		case Boss53InterferenceType.MiniLightBullet:
			UpdateMiniLightBulletInterference();
			break;
		}
	}

	private void UpdateInterferenceStartDelay()
	{
		if (interferenceActivationPending)
		{
			interferenceStartTimer -= Time.deltaTime;
			if (interferenceStartTimer <= 0f)
			{
				ActivatePreparedInterference();
			}
		}
	}

	private void UpdateMissileInterference()
	{
		int num = Mathf.Max(0, interferenceMissileCount);
		if (interferenceFiredCount >= num)
		{
			activeInterferenceType = Boss53InterferenceType.None;
			return;
		}
		float num2 = Mathf.Max(interferenceMissileFireInterval, 0.01f);
		interferenceFireTimer += Time.deltaTime;
		while (interferenceFireTimer >= 0f && interferenceFiredCount < num)
		{
			FireInterferenceMissile(interferenceFiredCount);
			interferenceFiredCount++;
			interferenceFireTimer -= num2;
		}
		if (interferenceFiredCount >= num)
		{
			activeInterferenceType = Boss53InterferenceType.None;
		}
	}

	private void FireInterferenceMissile(int missileIndex)
	{
		bool num = missileIndex % 2 == 0;
		Transform transform = (num ? fullSalvoLauncherA : fullSalvoLauncherB);
		Vector3 position = (num ? fullSalvoLauncherAOffset : fullSalvoLauncherBOffset);
		Vector3 startPos = transform.TransformPoint(position);
		Vector3 normalized = Tool2D.IgnoreZPoint(transform.TransformDirection(fullSalvoLauncherForwardAxis)).normalized;
		if (normalized.sqrMagnitude <= 0.001f)
		{
			normalized = Tool2D.IgnoreZPoint(transform.up).normalized;
		}
		int missileIndex2 = missileIndex / 2;
		Vector3 fullSalvoMissileTargetPoint = GetFullSalvoMissileTargetPoint(missileIndex2);
		Missile(fullSalvoMissileTargetPoint, startPos, normalized, fullSalvoMissileInitialHeight);
	}

	private void UpdateMiniLightBulletInterference()
	{
		int num = Mathf.Max(0, interferenceMiniLightBulletCount);
		if (interferenceFiredCount >= num)
		{
			activeInterferenceType = Boss53InterferenceType.None;
			return;
		}
		float num2 = Mathf.Max(interferenceMiniLightBulletFireInterval, 0.01f);
		interferenceFireTimer += Time.deltaTime;
		while (interferenceFireTimer >= 0f && interferenceFiredCount < num)
		{
			bool num3 = interferenceFiredCount % 2 == 0;
			Transform launcher = (num3 ? miniLightBulletLauncherA : miniLightBulletLauncherB);
			Vector3 localOffset = (num3 ? miniLightBulletLauncherAOffset : miniLightBulletLauncherBOffset);
			ShootMiniLightBulletFromLauncher(launcher, localOffset);
			interferenceFiredCount++;
			interferenceFireTimer -= num2;
		}
		if (interferenceFiredCount >= num)
		{
			activeInterferenceType = Boss53InterferenceType.None;
		}
	}

	private void StopInterference()
	{
		preparedInterferenceType = Boss53InterferenceType.None;
		activeInterferenceType = Boss53InterferenceType.None;
		preparedInterferenceDelay = 0f;
		interferenceStartTimer = 0f;
		interferenceActivationPending = false;
		interferenceStartedForCurrentSkill = false;
		interferenceFiredCount = 0;
		interferenceFireTimer = 0f;
	}

	private Boss53InterferenceType GetConfiguredInterferenceType(Boss53SkillType skill)
	{
		return skill switch
		{
			Boss53SkillType.LeapDownAttack => leapDownAttackInterference, 
			Boss53SkillType.FullSalvo => fullSalvoInterference, 
			Boss53SkillType.MiniLightBullet => miniLightBulletInterference, 
			Boss53SkillType.DodgeMiniLightBullet => dodgeMiniLightBulletInterference, 
			Boss53SkillType.RotateStrafe => rotateStrafeInterference, 
			Boss53SkillType.ChargeLightBullet => chargeLightBulletInterference, 
			Boss53SkillType.TripleChargeLightBullet => tripleChargeLightBulletInterference, 
			Boss53SkillType.StraightLaser => straightLaserInterference, 
			Boss53SkillType.CrossLaser => crossLaserInterference, 
			Boss53SkillType.RotateLaser => rotateLaserInterference, 
			Boss53SkillType.ClusterMissile => clusterMissileInterference, 
			Boss53SkillType.CombinedArmsAttack => combinedArmsInterference, 
			Boss53SkillType.MissileCorridor => missileCorridorInterference, 
			Boss53SkillType.LaserMissileCorridor => laserMissileCorridorInterference, 
			Boss53SkillType.MultiClusterMissile => multiClusterMissileInterference, 
			_ => Boss53InterferenceType.None, 
		};
	}

	private float GetConfiguredInterferenceDelay(Boss53SkillType skill)
	{
		return skill switch
		{
			Boss53SkillType.LeapDownAttack => leapDownAttackInterferenceDelay, 
			Boss53SkillType.FullSalvo => fullSalvoInterferenceDelay, 
			Boss53SkillType.MiniLightBullet => miniLightBulletInterferenceDelay, 
			Boss53SkillType.DodgeMiniLightBullet => dodgeMiniLightBulletInterferenceDelay, 
			Boss53SkillType.RotateStrafe => rotateStrafeInterferenceDelay, 
			Boss53SkillType.ChargeLightBullet => chargeLightBulletInterferenceDelay, 
			Boss53SkillType.TripleChargeLightBullet => tripleChargeLightBulletInterferenceDelay, 
			Boss53SkillType.StraightLaser => straightLaserInterferenceDelay, 
			Boss53SkillType.CrossLaser => crossLaserInterferenceDelay, 
			Boss53SkillType.RotateLaser => rotateLaserInterferenceDelay, 
			Boss53SkillType.ClusterMissile => clusterMissileInterferenceDelay, 
			Boss53SkillType.CombinedArmsAttack => combinedArmsInterferenceDelay, 
			Boss53SkillType.MissileCorridor => missileCorridorInterferenceDelay, 
			Boss53SkillType.LaserMissileCorridor => laserMissileCorridorInterferenceDelay, 
			Boss53SkillType.MultiClusterMissile => multiClusterMissileInterferenceDelay, 
			_ => 0f, 
		};
	}

	private void AnimaPlay(string animaName, float fadeTime)
	{
		base.Anima.enabled = true;
		base.Anima.CrossFade(animaName, fadeTime, 0, 0f);
		base.Anima.Update(0f);
	}

	private void AnimaStop(float fadeTime)
	{
		base.Anima.CrossFade("Boss53_Null", fadeTime, 0, 0f);
		base.Anima.Update(0f);
		base.Anima.enabled = false;
	}

	private void StartLaserChargeBodyPerformance(float chargeTime)
	{
		EndLaserFireRootPerformance();
		laserBodyRecoveryStarted = false;
		independentLaserPreRecycleFadeStarted = false;
		movePerformence.StartLaserBodyCharge(chargeTime);
	}

	private void StartLaserFireRootPerformance(Vector3 fireDirection, bool enableRootRecoil)
	{
		StopLaserRootRecoil();
		movePerformence.StopLaserBodyShake();
		movePerformence.EnterAnimationState();
		AnimaStop(0.1f);
		laserFireAnimationStateActive = true;
		laserBodyRecoveryStarted = false;
		movePerformence.StartLaserBodySink();
		if (!enableRootRecoil)
		{
			movePerformence.StartLaserBodyShake();
			return;
		}
		Vector3 normalized = Tool2D.IgnoreZPoint(fireDirection).normalized;
		float num = Mathf.Max(0f, laserRootRecoilDistance);
		float num2 = Mathf.Max(0.01f, laserRootRecoilTime);
		if (normalized.sqrMagnitude <= 0.001f || num <= 0f)
		{
			movePerformence.StartLaserBodyShake();
			return;
		}
		laserRootRecoilStartPoint = Tool2D.IgnoreZPoint(base.transform.position);
		Vector3 vector = Tool2D.IgnoreZPoint(Tool2D.GetNavMeshPointIngoreZ(laserRootRecoilStartPoint - normalized * num) - laserRootRecoilStartPoint);
		float magnitude = vector.magnitude;
		if (magnitude <= 0.001f)
		{
			movePerformence.StartLaserBodyShake();
			return;
		}
		laserRootRecoilDirection = vector / magnitude;
		laserRootRecoilDistanceRemaining = magnitude;
		laserRootRecoilSpeed = magnitude * 2f / num2;
		laserRootRecoilDeceleration = laserRootRecoilSpeed / num2;
		laserRootRecoilActive = true;
		laserRootRecoilStartedThisFrame = true;
		base.CurrentMotion = laserRootRecoilDirection * laserRootRecoilSpeed;
	}

	private void UpdateLaserRootRecoil()
	{
		if (!laserRootRecoilActive)
		{
			return;
		}
		if (laserRootRecoilStartedThisFrame)
		{
			laserRootRecoilStartedThisFrame = false;
			return;
		}
		Vector3 vector = Tool2D.IgnoreZPoint(base.transform.position);
		float num = Mathf.Max(0f, Vector3.Dot(vector - laserRootRecoilStartPoint, laserRootRecoilDirection));
		float num2 = Mathf.Max(0f, laserRootRecoilDistanceRemaining - num);
		if (num2 <= 0.001f)
		{
			StopLaserRootRecoil();
			movePerformence.StartLaserBodyShake();
		}
		else
		{
			float a = Mathf.Sqrt(2f * laserRootRecoilDeceleration * num2);
			float b = num2 / Mathf.Max(Time.deltaTime, 0.0001f);
			base.CurrentMotion = laserRootRecoilDirection * Mathf.Min(a, b);
		}
	}

	private void TryStartLaserBodyRecovery(float remainingTime)
	{
		float num = Mathf.Max(0f, movePerformence.laserBodyRecoverTime);
		if (!laserBodyRecoveryStarted && !laserRootRecoilActive && !(num <= 0f) && !(remainingTime > num) && !(remainingTime <= 0f))
		{
			laserBodyRecoveryStarted = true;
			movePerformence.StartLaserBodyRecover(remainingTime);
		}
	}

	private void TryStartIndependentLaserPreRecycleFade(float remainingTime, List<Boss53_Laser> lasers)
	{
		for (int i = 0; i < lasers.Count; i++)
		{
			if (lasers[i].TryBeginPreRecycleFade(remainingTime))
			{
				independentLaserPreRecycleFadeStarted = true;
			}
		}
	}

	private void CompleteIndependentLaserPreRecycleFade(List<Boss53_Laser> lasers)
	{
		if (independentLaserPreRecycleFadeStarted)
		{
			for (int i = 0; i < lasers.Count; i++)
			{
				lasers[i].RecycleLaser();
			}
			lasers.Clear();
		}
	}

	private void UpdateStraightLaserStartPointsForRootRecoil()
	{
		Vector3 vector = Tool2D.IgnoreZPoint(base.transform.position);
		int num = Mathf.Min(straightLaserActiveLasers.Count, straightLaserDirections.Count);
		for (int i = 0; i < num; i++)
		{
			Vector3 vector2 = vector + straightLaserDirections[i] * straightLaserStartDistance;
			straightLaserStartPoints[i] = vector2;
			straightLaserActiveLasers[i].UpdateStartPoint(vector2, straightLaserStartHeight);
		}
	}

	private void UpdateCrossLaserStartPointsForRootRecoil()
	{
		Vector3 vector = Tool2D.IgnoreZPoint(base.transform.position);
		int count = crossLaserActiveLasers.Count;
		float num = crossLaserSpreadAngle * 0.5f;
		for (int i = 0; i < count; i++)
		{
			float degree = ((count == 1) ? 0f : Mathf.Lerp(0f - num, num, (float)i / (float)(count - 1)));
			Vector3 normalized = Tool2D.GetDir(crossLaserBaseDirection, degree).normalized;
			Vector3 startPoint = vector + normalized * crossLaserStartDistance;
			crossLaserActiveLasers[i].UpdateStartPoint(startPoint, crossLaserStartHeight);
		}
	}

	private void StopLaserRootRecoil()
	{
		if (laserRootRecoilActive)
		{
			laserRootRecoilActive = false;
			laserRootRecoilStartedThisFrame = false;
			laserRootRecoilStartPoint = Vector3.zero;
			laserRootRecoilDirection = Vector3.zero;
			laserRootRecoilDistanceRemaining = 0f;
			laserRootRecoilSpeed = 0f;
			laserRootRecoilDeceleration = 0f;
			base.CurrentMotion = Vector3.zero;
		}
	}

	private void EndLaserFireRootPerformance()
	{
		StopLaserRootRecoil();
		movePerformence.StopLaserBodyShake();
		movePerformence.StopLaserBodyVerticalPerformance();
		laserBodyRecoveryStarted = false;
		if (laserFireAnimationStateActive)
		{
			laserFireAnimationStateActive = false;
			movePerformence.ExitAnimationState();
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

	protected override void BossDeadStay()
	{
		EndLaserFireRootPerformance();
		rotateStrafeTurret.SetTrackPlayer(enable: false);
		movePerformence.SetAnimationLegShadowLengthScale(1f);
		HideLeapDownAttackFireWarning();
		StopInterference();
		CancelMultiClusterMissileSkill();
		RecycleAllActiveLasers();
		base.BossDeadStay();
	}

	public override void AfterDead(ref TakeDamageInfo_Dots info)
	{
		EndLaserFireRootPerformance();
		rotateStrafeTurret.SetTrackPlayer(enable: false);
		movePerformence.SetAnimationLegShadowLengthScale(1f);
		HideLeapDownAttackFireWarning();
		StopInterference();
		CancelMultiClusterMissileSkill();
		RecycleAllActiveLasers();
		base.AfterDead(ref info);
	}

	private void RecycleAllActiveLasers()
	{
		RecycleLaserList(straightLaserActiveLasers);
		straightLaserStartPoints.Clear();
		straightLaserDirections.Clear();
		straightLaserMoveLocked = false;
		straightLaserMoveStartTime = -1f;
		RecycleLaserList(crossLaserActiveLasers);
		crossLaserMoveLocked = false;
		crossLaserMoveStartTime = -1f;
		RecycleLaserList(rotateLaserActiveLasers);
		rotateLaserBaseAngles.Clear();
		rotateLaserStartPoints.Clear();
		rotateLaserDirections.Clear();
		rotateLaserMoveLocked = false;
		rotateLaserMoveStartTime = -1f;
		RecycleCombinedArmsLasers();
		RecycleLaserMissileCorridorLasers();
		independentLaserPreRecycleFadeStarted = false;
	}

	private void RecycleLaserList(List<Boss53_Laser> lasers)
	{
		for (int i = 0; i < lasers.Count; i++)
		{
			if (lasers[i] != null)
			{
				lasers[i].RecycleLaser();
			}
		}
		lasers.Clear();
	}

	private bool HaveAllLasersHitGround(List<Boss53_Laser> lasers)
	{
		if (lasers.Count <= 0)
		{
			return false;
		}
		for (int i = 0; i < lasers.Count; i++)
		{
			if (!lasers[i].HasHitGround)
			{
				return false;
			}
		}
		return true;
	}

	private void UpdateMiniLightBullet()
	{
		UpdateMiniLightBullet(miniLightBulletDuration, miniLightBulletFireInterval);
	}

	private void UpdateMiniLightBullet(float fireInterval)
	{
		miniLightBulletTimer += Time.deltaTime;
		while (miniLightBulletTimer >= 0f)
		{
			bool num = miniLightBulletFiredCount % 2 == 0;
			Transform launcher = (num ? miniLightBulletLauncherA : miniLightBulletLauncherB);
			Vector3 localOffset = (num ? miniLightBulletLauncherAOffset : miniLightBulletLauncherBOffset);
			ShootMiniLightBulletFromLauncher(launcher, localOffset);
			miniLightBulletFiredCount++;
			if (!(fireInterval <= 0f))
			{
				miniLightBulletTimer -= fireInterval;
				continue;
			}
			break;
		}
	}

	private void UpdateMiniLightBullet(float duration, float fireInterval)
	{
		miniLightBulletTimer += Time.deltaTime;
		while (stateExistTime < duration && miniLightBulletTimer >= 0f)
		{
			bool num = miniLightBulletFiredCount % 2 == 0;
			Transform launcher = (num ? miniLightBulletLauncherA : miniLightBulletLauncherB);
			Vector3 localOffset = (num ? miniLightBulletLauncherAOffset : miniLightBulletLauncherBOffset);
			ShootMiniLightBulletFromLauncher(launcher, localOffset);
			miniLightBulletFiredCount++;
			if (!(fireInterval <= 0f))
			{
				miniLightBulletTimer -= fireInterval;
			}
		}
	}

	private void ShootDodgeChargeLightBullet()
	{
		ShootChargeLightBulletFromLauncher(miniLightBulletLauncherA, miniLightBulletLauncherAOffset, dodgeMiniLightBulletChargeLightBulletChargeTime);
		ShootChargeLightBulletFromLauncher(miniLightBulletLauncherB, miniLightBulletLauncherBOffset, dodgeMiniLightBulletChargeLightBulletChargeTime);
	}

	private void ShootMiniLightBulletFromLauncher(Transform launcher, Vector3 localOffset)
	{
		Vector3 miniLightBulletMuzzlePosition = GetMiniLightBulletMuzzlePosition(launcher, localOffset);
		Vector3 miniLightBulletSpawnPosition = GetMiniLightBulletSpawnPosition(launcher, localOffset);
		Vector3 normalized = Tool2D.IgnoreZPoint(launcher.TransformDirection(miniLightBulletLauncherForwardAxis)).normalized;
		normalized = Quaternion.AngleAxis(UnityEngine.Random.Range((0f - miniLightBulletRandomAngle) * 0.5f, miniLightBulletRandomAngle * 0.5f), Vector3.forward) * normalized;
		PlayMiniLightBulletFireEffect(miniLightBulletMuzzlePosition, normalized);
		ShootMiniLightBullet(miniLightBulletSpawnPosition, normalized, miniLightBulletSpeed, miniLightBulletDamage);
	}

	private Vector3 GetMiniLightBulletMuzzlePosition(Transform launcher, Vector3 localOffset)
	{
		return launcher.TransformPoint(localOffset);
	}

	private Vector3 GetMiniLightBulletSpawnPosition(Transform launcher, Vector3 localOffset)
	{
		return GetMiniLightBulletMuzzlePosition(launcher, localOffset) + Vector3.down * miniLightBulletCreateHeightOffset;
	}

	private void PlayMiniLightBulletFireEffect(Vector3 startPos, Vector3 direction)
	{
		ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss53_LightBulletFire", startPos, miniLightBulletFireEffectRecycleTime).transform.right = Tool2D.IgnoreZPoint(direction).normalized;
	}

	private void LeapDownAttack(Vector3 position)
	{
		ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss53_LeapDownAttack", position).GetComponent<Boss53_LeapDownAttack>().Initialize(position, leapTime, radius, damage, knockBack);
	}

	private void ShowLeapDownAttackFireWarning(Vector3 center)
	{
		HideLeapDownAttackFireWarning();
		Vector3 center2 = Tool2D.IgnoreZPoint(center);
		float maxDistance = Mathf.Max(0f, leapDownAttackWarningLength) * 0.5f;
		int num = Mathf.Min(4, leapDownAttackWarningLines.Length);
		for (int i = 0; i < num; i++)
		{
			LineRenderer lineRenderer = leapDownAttackWarningLines[i];
			Vector3 dir = Tool2D.GetDir((float)i * 45f);
			Vector3 leapDownAttackWarningEndPoint = GetLeapDownAttackWarningEndPoint(center2, -dir, maxDistance);
			Vector3 leapDownAttackWarningEndPoint2 = GetLeapDownAttackWarningEndPoint(center2, dir, maxDistance);
			lineRenderer.positionCount = 10;
			lineRenderer.widthMultiplier = Mathf.Max(0f, leapDownAttackWarningWidth);
			lineRenderer.enabled = true;
			for (int j = 0; j < lineRenderer.positionCount; j++)
			{
				Vector3 rootPoint = Vector3.Lerp(leapDownAttackWarningEndPoint, leapDownAttackWarningEndPoint2, (float)j / (float)(lineRenderer.positionCount - 1));
				lineRenderer.SetPosition(j, Tool2D.GetLayerPoint(rootPoint, LayerCorrectType.GroundEffect));
			}
		}
	}

	private Vector3 GetLeapDownAttackWarningEndPoint(Vector3 center, Vector3 direction, float maxDistance)
	{
		Vector3 result = center + direction * maxDistance;
		if (!StopWhenOutOfNavMesh || maxDistance <= 0f)
		{
			return result;
		}
		float num = Mathf.Max(0.25f, SpawnDistance);
		float num2 = 0f;
		result = center;
		while (num2 < maxDistance)
		{
			num2 = Mathf.Min(num2 + num, maxDistance);
			Vector3 vector = center + direction * num2;
			if (IsStraightGroundCrackOutOfNavMesh(vector))
			{
				break;
			}
			result = vector;
		}
		return result;
	}

	private void HideLeapDownAttackFireWarning()
	{
		for (int i = 0; i < leapDownAttackWarningLines.Length; i++)
		{
			leapDownAttackWarningLines[i].enabled = false;
		}
	}

	private void Missile(Vector3 targetPos, Vector3 startPos, Vector3 direction, float initialHeight)
	{
		SEMgr.Inst.boss53MissileShoot.PlaySE(SEPlayMode.Replay, 3, Mathf.Max(0f, missileShootSEMinInterval));
		Vector3 point = startPos - Vector3.up * initialHeight;
		PlayMissileFireEffect(startPos, direction);
		ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss53_Missile", point).GetComponent<Boss53_Missile>().Initialize(targetPos, direction, initialHeight);
	}

	private void PlayMissileFireEffect(Vector3 startPos, Vector3 direction)
	{
		ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss53_MissileHit", startPos, missileFireEffectRecycleTime).transform.right = Tool2D.IgnoreZPoint(direction).normalized;
	}

	private void PrepareMissileCorridor()
	{
		missileCorridorFiredCount = 0;
		missileCorridorTimer = 0f - Mathf.Max(0f, missileCorridorFirstDelay);
		missileCorridorPatternPrepared = false;
		ClearBossMoveLock();
		SetMove(Vector3.zero);
		base.CurrentMotion = Vector3.zero;
		moveState = MoveState.LockMove;
	}

	private void UpdateMissileCorridor()
	{
		int num = Mathf.Max(0, missileCorridorMissileCount);
		if (missileCorridorFiredCount >= num)
		{
			return;
		}
		missileCorridorTimer += Time.deltaTime;
		if (!(missileCorridorTimer < 0f))
		{
			if (!missileCorridorPatternPrepared)
			{
				PrepareMissileCorridorPattern();
			}
			float num2 = Mathf.Max(missileCorridorFireInterval, 0.01f);
			while (missileCorridorTimer >= 0f && missileCorridorFiredCount < num)
			{
				FireMissileCorridorMissile(missileCorridorFiredCount);
				missileCorridorFiredCount++;
				missileCorridorTimer -= num2;
			}
		}
	}

	private void PrepareMissileCorridorPattern()
	{
		Vector3 vector = Tool2D.IgnoreZPoint(base.transform.position);
		Vector3 vector2 = Tool2D.IgnoreZPoint(PlayerMgr.Inst.PlayerPoint);
		Vector3 vector3 = Tool2D.IgnoreZPoint(PlayerMgr.Inst.PlayerCtrller.CurrentMotion);
		Vector3 vector4 = vector2 - vector;
		Vector3 vector5 = ((vector4.sqrMagnitude > 0.001f) ? vector4.normalized : Tool2D.GetDir());
		missileCorridorAttackDirection = new Vector3(0f - vector5.y, vector5.x, 0f);
		if (vector3.sqrMagnitude > 0.04f && Vector3.Dot(missileCorridorAttackDirection, vector3) < 0f)
		{
			missileCorridorAttackDirection = -missileCorridorAttackDirection;
		}
		missileCorridorSideDirection = new Vector3(0f - missileCorridorAttackDirection.y, missileCorridorAttackDirection.x, 0f);
		missileCorridorCenter = vector2 + vector3 * missileCorridorPredictTime;
		missileCorridorPatternPrepared = true;
	}

	private void FireMissileCorridorMissile(int missileIndex)
	{
		bool num = missileIndex % 2 == 0;
		Transform transform = (num ? fullSalvoLauncherA : fullSalvoLauncherB);
		Vector3 position = (num ? fullSalvoLauncherAOffset : fullSalvoLauncherBOffset);
		Vector3 startPos = transform.TransformPoint(position);
		Vector3 normalized = Tool2D.IgnoreZPoint(transform.TransformDirection(fullSalvoLauncherForwardAxis)).normalized;
		if (normalized.sqrMagnitude <= 0.001f)
		{
			normalized = Tool2D.IgnoreZPoint(transform.up).normalized;
		}
		int num2 = missileIndex % 3;
		int num3 = missileIndex / 3;
		int num4 = Mathf.Max(1, Mathf.CeilToInt((float)missileCorridorMissileCount / 3f));
		float num5 = ((float)num3 - (float)(num4 - 1) * 0.5f) * missileCorridorLineSpacing;
		float num6 = (float)(num2 - 1) * missileCorridorHalfWidth;
		Vector3 vector = missileCorridorCenter + missileCorridorAttackDirection * num5 + missileCorridorSideDirection * num6;
		Vector2 vector2 = UnityEngine.Random.insideUnitCircle * Mathf.Max(0f, missileCorridorRandomRadius);
		Vector3 vector3 = vector + new Vector3(vector2.x, vector2.y, 0f);
		Vector3 navMeshPointIngoreZ = Tool2D.GetNavMeshPointIngoreZ(vector3);
		if (!(Tool2D.IgnoreZDistance(vector3, navMeshPointIngoreZ) > Mathf.Max(0f, missileCorridorNavMeshMaxFixDistance)))
		{
			Missile(navMeshPointIngoreZ, startPos, normalized, fullSalvoMissileInitialHeight);
		}
	}

	private void PrepareLaserMissileCorridorLaser()
	{
		RecycleLaserMissileCorridorLasers();
		laserMissileCorridorLaserCreated = false;
		laserMissileCorridorUseCrossLaser = false;
		laserMissileCorridorLaserMoveLocked = false;
		laserMissileCorridorLaserCompleted = false;
		laserMissileCorridorLaserStartTime = 0f;
		laserMissileCorridorLaserFireStartTime = 0f;
		laserMissileCorridorCrossTargetCenter = Vector3.zero;
		laserMissileCorridorCrossBaseDirection = Vector3.zero;
	}

	private void CreateLaserMissileCorridorLaser()
	{
		laserMissileCorridorUseCrossLaser = UnityEngine.Random.value < 0.5f;
		laserMissileCorridorLaserCreated = true;
		laserMissileCorridorLaserCompleted = false;
		laserMissileCorridorLaserMoveLocked = false;
		laserMissileCorridorLaserStartTime = stateExistTime;
		laserMissileCorridorLaserFireStartTime = 0f;
		if (laserMissileCorridorUseCrossLaser)
		{
			CreateLaserMissileCorridorCrossLaser();
		}
		else
		{
			CreateLaserMissileCorridorStraightLaser();
		}
	}

	private void CreateLaserMissileCorridorStraightLaser()
	{
		Vector3 vector = Tool2D.IgnoreZPoint(base.transform.position);
		Vector3 vector2 = Tool2D.IgnoreZPoint(PlayerMgr.Inst.PlayerPoint - vector);
		Vector3 oldDir = ((vector2.sqrMagnitude > 0.001f) ? vector2.normalized : Tool2D.GetDir());
		int num = Mathf.Max(1, straightLaserCount);
		float num2 = straightLaserSpreadAngle * 0.5f;
		for (int i = 0; i < num; i++)
		{
			float degree = ((num == 1) ? 0f : Mathf.Lerp(0f - num2, num2, (float)i / (float)(num - 1)));
			Vector3 normalized = Tool2D.GetDir(oldDir, degree).normalized;
			Vector3 vector3 = vector + normalized * straightLaserStartDistance;
			Vector3 straightLaserEndPoint = GetStraightLaserEndPoint(vector3, normalized, straightLaserStartTiltAngle);
			Boss53_Laser component = ObjPoolMgr.Inst.GetGO("Prefabs/EF/" + straightLaserPrefabName, vector3).GetComponent<Boss53_Laser>();
			component.Initialize(vector3, straightLaserStartHeight, straightLaserEndPoint, straightLaserChargeTime);
			laserMissileCorridorActiveLasers.Add(component);
			laserMissileCorridorLaserStartPoints.Add(vector3);
			laserMissileCorridorLaserDirections.Add(normalized);
		}
	}

	private void CreateLaserMissileCorridorCrossLaser()
	{
		Vector3 vector = Tool2D.IgnoreZPoint(base.transform.position);
		Vector3 vector2 = Tool2D.IgnoreZPoint(PlayerMgr.Inst.PlayerPoint - vector);
		Vector3 vector3 = ((vector2.sqrMagnitude > 0.001f) ? vector2.normalized : Tool2D.GetDir());
		laserMissileCorridorCrossTargetCenter = vector;
		laserMissileCorridorCrossBaseDirection = vector3;
		int num = Mathf.Max(1, crossLaserCount);
		float num2 = crossLaserSpreadAngle * 0.5f;
		for (int i = 0; i < num; i++)
		{
			float degree = ((num == 1) ? 0f : Mathf.Lerp(0f - num2, num2, (float)i / (float)(num - 1)));
			Vector3 normalized = Tool2D.GetDir(vector3, degree).normalized;
			Vector3 vector4 = vector + normalized * crossLaserStartDistance;
			Vector3 crossLaserEndPoint = GetCrossLaserEndPoint(vector, vector3, i, num, 0f, crossLaserStartDistance);
			Boss53_Laser component = ObjPoolMgr.Inst.GetGO("Prefabs/EF/" + crossLaserPrefabName, vector4).GetComponent<Boss53_Laser>();
			component.Initialize(vector4, crossLaserStartHeight, crossLaserEndPoint, crossLaserChargeTime);
			laserMissileCorridorActiveLasers.Add(component);
		}
	}

	private void UpdateLaserMissileCorridorLaser()
	{
		if (laserMissileCorridorLaserCreated && !laserMissileCorridorLaserCompleted)
		{
			float laserElapsedTime = stateExistTime - laserMissileCorridorLaserStartTime;
			laserMissileCorridorLaserCompleted = (laserMissileCorridorUseCrossLaser ? UpdateLaserMissileCorridorCrossLaser(laserElapsedTime) : UpdateLaserMissileCorridorStraightLaser(laserElapsedTime));
		}
	}

	private bool UpdateLaserMissileCorridorStraightLaser(float laserElapsedTime)
	{
		if (!laserMissileCorridorLaserMoveLocked)
		{
			Vector3 vector = Tool2D.IgnoreZPoint(base.transform.position);
			Vector3 vector2 = Tool2D.IgnoreZPoint(PlayerMgr.Inst.PlayerPoint - vector);
			Vector3 oldDir = ((vector2.sqrMagnitude > 0.001f) ? vector2.normalized : Tool2D.GetDir());
			int count = laserMissileCorridorActiveLasers.Count;
			float num = straightLaserSpreadAngle * 0.5f;
			for (int i = 0; i < count; i++)
			{
				float degree = ((count == 1) ? 0f : Mathf.Lerp(0f - num, num, (float)i / (float)(count - 1)));
				Vector3 normalized = Tool2D.GetDir(oldDir, degree).normalized;
				Vector3 vector3 = vector + normalized * straightLaserStartDistance;
				laserMissileCorridorLaserDirections[i] = normalized;
				laserMissileCorridorLaserStartPoints[i] = vector3;
				laserMissileCorridorActiveLasers[i].UpdateChargeStartPoint(vector3, straightLaserStartHeight);
			}
			if (laserElapsedTime >= straightLaserChargeTime && !IsJumpMoveState())
			{
				LockLaserMissileCorridorForLaserFire(laserElapsedTime);
				for (int j = 0; j < laserMissileCorridorActiveLasers.Count; j++)
				{
					laserMissileCorridorActiveLasers[j].BeginFireToGround();
				}
			}
		}
		float t = (laserMissileCorridorLaserMoveLocked ? Mathf.Clamp01((laserElapsedTime - laserMissileCorridorLaserFireStartTime) / Mathf.Max(straightLaserLiftTime, 0.01f)) : 0f);
		float tiltAngle = Mathf.Lerp(straightLaserStartTiltAngle, straightLaserEndTiltAngle, t);
		for (int k = 0; k < laserMissileCorridorActiveLasers.Count; k++)
		{
			laserMissileCorridorActiveLasers[k].target.position = GetStraightLaserEndPoint(laserMissileCorridorLaserStartPoints[k], laserMissileCorridorLaserDirections[k], tiltAngle);
		}
		if (laserMissileCorridorLaserMoveLocked)
		{
			return laserElapsedTime >= laserMissileCorridorLaserFireStartTime + straightLaserLiftTime;
		}
		return false;
	}

	private bool UpdateLaserMissileCorridorCrossLaser(float laserElapsedTime)
	{
		if (!laserMissileCorridorLaserMoveLocked)
		{
			Vector3 vector = Tool2D.IgnoreZPoint(base.transform.position);
			Vector3 vector2 = Tool2D.IgnoreZPoint(PlayerMgr.Inst.PlayerPoint - vector);
			Vector3 oldDir = ((vector2.sqrMagnitude > 0.001f) ? vector2.normalized : Tool2D.GetDir());
			int count = laserMissileCorridorActiveLasers.Count;
			float num = crossLaserSpreadAngle * 0.5f;
			for (int i = 0; i < count; i++)
			{
				float degree = ((count == 1) ? 0f : Mathf.Lerp(0f - num, num, (float)i / (float)(count - 1)));
				Vector3 normalized = Tool2D.GetDir(oldDir, degree).normalized;
				Vector3 startPoint = vector + normalized * crossLaserStartDistance;
				laserMissileCorridorActiveLasers[i].UpdateChargeStartPoint(startPoint, crossLaserStartHeight);
			}
			laserMissileCorridorCrossTargetCenter = vector;
			laserMissileCorridorCrossBaseDirection = oldDir;
			if (laserElapsedTime >= crossLaserChargeTime && !IsJumpMoveState())
			{
				LockLaserMissileCorridorForLaserFire(laserElapsedTime);
				laserMissileCorridorCrossTargetCenter = vector;
				for (int j = 0; j < laserMissileCorridorActiveLasers.Count; j++)
				{
					laserMissileCorridorActiveLasers[j].BeginFireToGround();
				}
			}
		}
		float num2 = 0f;
		if (laserMissileCorridorLaserMoveLocked)
		{
			float num3 = laserElapsedTime - laserMissileCorridorLaserFireStartTime;
			float num4 = Mathf.Min(crossLaserAccelerateTime, crossLaserMoveTime);
			float num5 = 1f / Mathf.Max(crossLaserMoveTime - num4 * 0.5f, 0.01f);
			num2 = ((num3 < num4) ? (0.5f * num5 * num3 * num3 / Mathf.Max(num4, 0.01f)) : (num5 * (num3 - num4 * 0.5f)));
			num2 = Mathf.Clamp01(num2);
		}
		float outerRingDistance = Mathf.Lerp(crossLaserStartDistance, crossLaserOuterDistance, num2);
		for (int k = 0; k < laserMissileCorridorActiveLasers.Count; k++)
		{
			laserMissileCorridorActiveLasers[k].target.position = GetCrossLaserEndPoint(laserMissileCorridorCrossTargetCenter, laserMissileCorridorCrossBaseDirection, k, laserMissileCorridorActiveLasers.Count, num2, outerRingDistance);
		}
		if (laserMissileCorridorLaserMoveLocked)
		{
			return laserElapsedTime >= laserMissileCorridorLaserFireStartTime + crossLaserMoveTime;
		}
		return false;
	}

	private void LockLaserMissileCorridorForLaserFire(float laserElapsedTime)
	{
		rotateStrafeTurret.SetTrackPlayer(enable: false);
		ClearBossMoveLock();
		SetMove(Vector3.zero);
		base.CurrentMotion = Vector3.zero;
		moveState = MoveState.LockMove;
		laserMissileCorridorLaserMoveLocked = true;
		laserMissileCorridorLaserFireStartTime = laserElapsedTime;
	}

	private void RecycleLaserMissileCorridorLasers()
	{
		for (int i = 0; i < laserMissileCorridorActiveLasers.Count; i++)
		{
			if (laserMissileCorridorActiveLasers[i] != null)
			{
				laserMissileCorridorActiveLasers[i].RecycleLaser();
			}
		}
		laserMissileCorridorActiveLasers.Clear();
		laserMissileCorridorLaserStartPoints.Clear();
		laserMissileCorridorLaserDirections.Clear();
		laserMissileCorridorLaserCreated = false;
		laserMissileCorridorLaserMoveLocked = false;
		laserMissileCorridorLaserCompleted = false;
	}

	private void PrepareCombinedArmsAttack()
	{
		combinedArmsMissileFiredCount = 0;
		combinedArmsMiniBulletFiredCount = 0;
		combinedArmsMissileTimer = Mathf.Max(combinedArmsMissileInterval, 0.01f);
		combinedArmsMiniBulletTimer = Mathf.Max(combinedArmsMiniBulletInterval, 0.01f);
		combinedArmsClusterMissileWaitStartTime = -1f;
		combinedArmsMissilePatternPrepared = false;
		combinedArmsClusterMissileFired = false;
		combinedArmsLasersCreated = false;
		combinedArmsLasersFired = false;
		combinedArmsActiveLasers.Clear();
		combinedArmsLaserStartPoints.Clear();
		combinedArmsLaserDirections.Clear();
		ClearBossMoveLock();
		SetMove(Vector3.zero);
		base.CurrentMotion = Vector3.zero;
		moveState = MoveState.LockMove;
	}

	private void UpdateCombinedArmsMissiles()
	{
		if (stateExistTime < combinedArmsMissileStartDelay)
		{
			return;
		}
		if (!combinedArmsMissilePatternPrepared)
		{
			PrepareCombinedArmsMissilePattern();
		}
		if (combinedArmsMissileFiredCount < combinedArmsMissileCount)
		{
			float num = Mathf.Max(combinedArmsMissileInterval, 0.01f);
			combinedArmsMissileTimer += Time.deltaTime;
			while (combinedArmsMissileTimer >= num && combinedArmsMissileFiredCount < combinedArmsMissileCount)
			{
				combinedArmsMissileTimer -= num;
				FireCombinedArmsMissile(combinedArmsMissileFiredCount);
				combinedArmsMissileFiredCount++;
			}
		}
	}

	private void PrepareCombinedArmsMissilePattern()
	{
		Vector3 vector = Tool2D.IgnoreZPoint(base.transform.position);
		Vector3 vector2 = Tool2D.IgnoreZPoint(PlayerMgr.Inst.PlayerPoint);
		Vector3 vector3 = Tool2D.IgnoreZPoint(PlayerMgr.Inst.PlayerCtrller.CurrentMotion);
		Vector3 vector4 = vector2 - vector;
		Vector3 vector5 = ((vector4.sqrMagnitude > 0.001f) ? vector4.normalized : Tool2D.GetDir());
		combinedArmsAttackDirection = new Vector3(0f - vector5.y, vector5.x, 0f);
		if (vector3.sqrMagnitude > 0.04f && Vector3.Dot(combinedArmsAttackDirection, vector3) < 0f)
		{
			combinedArmsAttackDirection = -combinedArmsAttackDirection;
		}
		combinedArmsSideDirection = new Vector3(0f - combinedArmsAttackDirection.y, combinedArmsAttackDirection.x, 0f);
		combinedArmsMissileCenter = vector2 + vector3 * combinedArmsMissilePredictTime;
		combinedArmsMissilePatternPrepared = true;
	}

	private void FireCombinedArmsMissile(int missileIndex)
	{
		bool num = missileIndex % 2 == 0;
		Transform transform = (num ? fullSalvoLauncherA : fullSalvoLauncherB);
		Vector3 position = (num ? fullSalvoLauncherAOffset : fullSalvoLauncherBOffset);
		Vector3 startPos = transform.TransformPoint(position);
		Vector3 normalized = Tool2D.IgnoreZPoint(transform.TransformDirection(fullSalvoLauncherForwardAxis)).normalized;
		int num2 = missileIndex / 2;
		int num3 = Mathf.Max(1, Mathf.CeilToInt((float)combinedArmsMissileCount * 0.5f));
		float num4 = ((float)num2 - (float)(num3 - 1) * 0.5f) * combinedArmsMissileLineSpacing;
		float num5 = (num ? (0f - combinedArmsMissileCorridorHalfWidth) : combinedArmsMissileCorridorHalfWidth);
		Vector3 vector = combinedArmsMissileCenter + combinedArmsAttackDirection * num4 + combinedArmsSideDirection * num5;
		Vector2 vector2 = UnityEngine.Random.insideUnitCircle * Mathf.Max(0f, combinedArmsMissileRandomRadius);
		Vector3 vector3 = vector + new Vector3(vector2.x, vector2.y, 0f);
		Vector3 navMeshPointIngoreZ = Tool2D.GetNavMeshPointIngoreZ(vector3);
		if (!(Tool2D.IgnoreZDistance(vector3, navMeshPointIngoreZ) > combinedArmsMissileNavMeshMaxFixDistance))
		{
			Missile(navMeshPointIngoreZ, startPos, normalized, fullSalvoMissileInitialHeight);
		}
	}

	private void UpdateCombinedArmsMiniBullets()
	{
		if (stateExistTime >= combinedArmsMiniBulletDuration)
		{
			return;
		}
		float num = Mathf.Max(combinedArmsMiniBulletInterval, 0.01f);
		combinedArmsMiniBulletTimer += Time.deltaTime;
		while (combinedArmsMiniBulletTimer >= num)
		{
			combinedArmsMiniBulletTimer -= num;
			bool num2 = combinedArmsMiniBulletFiredCount % 2 == 0;
			Transform launcher = (num2 ? miniLightBulletLauncherA : miniLightBulletLauncherB);
			Vector3 localOffset = (num2 ? miniLightBulletLauncherAOffset : miniLightBulletLauncherBOffset);
			ShootMiniLightBulletFromLauncher(launcher, localOffset);
			combinedArmsMiniBulletFiredCount++;
			if (combinedArmsClusterMissileWaitStartTime < 0f)
			{
				combinedArmsClusterMissileWaitStartTime = stateExistTime;
			}
		}
	}

	private void UpdateCombinedArmsClusterMissile()
	{
		if (!combinedArmsClusterMissileFired && !(combinedArmsClusterMissileWaitStartTime < 0f) && stateExistTime - combinedArmsClusterMissileWaitStartTime >= Mathf.Max(0f, combinedArmsClusterMissileDelay))
		{
			FireCombinedArmsClusterMissile();
		}
	}

	private void FireCombinedArmsClusterMissile()
	{
		combinedArmsClusterMissileFired = true;
		Vector3 vector = clusterMissileLauncher.TransformPoint(clusterMissileLauncherOffset);
		Vector3 vector2 = vector - Vector3.up * clusterMissileInitialHeight;
		Vector3 normalized = Tool2D.IgnoreZPoint(PlayerMgr.Inst.PlayerPoint - vector2).normalized;
		if (normalized.sqrMagnitude <= 0.001f)
		{
			normalized = Tool2D.IgnoreZPoint(clusterMissileLauncher.TransformDirection(clusterMissileLauncherForwardAxis)).normalized;
		}
		ShootClusterMissile(vector, normalized, clusterMissileInitialHeight);
	}

	private void CreateCombinedArmsLasers()
	{
		combinedArmsLasersCreated = true;
		combinedArmsActiveLasers.Clear();
		combinedArmsLaserStartPoints.Clear();
		combinedArmsLaserDirections.Clear();
		Vector3 vector = Tool2D.IgnoreZPoint(base.transform.position);
		Vector3 vector2 = Tool2D.IgnoreZPoint(PlayerMgr.Inst.PlayerPoint - vector);
		Vector3 oldDir = ((vector2.sqrMagnitude > 0.001f) ? vector2.normalized : Tool2D.GetDir());
		int num = Mathf.Max(1, combinedArmsLaserCount);
		float num2 = combinedArmsLaserSpreadAngle * 0.5f;
		for (int i = 0; i < num; i++)
		{
			float degree = ((num == 1) ? 0f : Mathf.Lerp(0f - num2, num2, (float)i / (float)(num - 1)));
			Vector3 normalized = Tool2D.GetDir(oldDir, degree).normalized;
			Vector3 vector3 = vector + normalized * combinedArmsLaserStartDistance;
			Vector3 combinedArmsStraightLaserEndPoint = GetCombinedArmsStraightLaserEndPoint(vector3, normalized, combinedArmsLaserStartTiltAngle);
			Boss53_Laser component = ObjPoolMgr.Inst.GetGO("Prefabs/EF/" + combinedArmsLaserPrefabName, vector3).GetComponent<Boss53_Laser>();
			component.Initialize(vector3, combinedArmsLaserStartHeight, combinedArmsStraightLaserEndPoint, combinedArmsLaserChargeTime);
			combinedArmsActiveLasers.Add(component);
			combinedArmsLaserStartPoints.Add(vector3);
			combinedArmsLaserDirections.Add(normalized);
		}
	}

	private void UpdateCombinedArmsLasers()
	{
		if (!combinedArmsLasersCreated)
		{
			return;
		}
		float num = combinedArmsLaserStartDelay + combinedArmsLaserChargeTime;
		if (!combinedArmsLasersFired)
		{
			UpdateCombinedArmsLaserChargeDirection();
			if (stateExistTime >= num)
			{
				combinedArmsLasersFired = true;
				rotateStrafeTurret.SetTrackPlayer(enable: false);
				for (int i = 0; i < combinedArmsActiveLasers.Count; i++)
				{
					combinedArmsActiveLasers[i].BeginFireToGround();
				}
			}
		}
		if (combinedArmsLasersFired)
		{
			float t = Mathf.Clamp01((stateExistTime - num) / Mathf.Max(combinedArmsLaserLiftTime, 0.01f));
			float tiltAngle = Mathf.Lerp(combinedArmsLaserStartTiltAngle, combinedArmsLaserEndTiltAngle, t);
			for (int j = 0; j < combinedArmsActiveLasers.Count; j++)
			{
				combinedArmsActiveLasers[j].target.position = GetCombinedArmsStraightLaserEndPoint(combinedArmsLaserStartPoints[j], combinedArmsLaserDirections[j], tiltAngle);
			}
		}
	}

	private void UpdateCombinedArmsLaserChargeDirection()
	{
		Vector3 vector = Tool2D.IgnoreZPoint(base.transform.position);
		Vector3 vector2 = Tool2D.IgnoreZPoint(PlayerMgr.Inst.PlayerPoint - vector);
		Vector3 oldDir = ((vector2.sqrMagnitude > 0.001f) ? vector2.normalized : Tool2D.GetDir());
		int count = combinedArmsActiveLasers.Count;
		float num = combinedArmsLaserSpreadAngle * 0.5f;
		for (int i = 0; i < count; i++)
		{
			float degree = ((count == 1) ? 0f : Mathf.Lerp(0f - num, num, (float)i / (float)(count - 1)));
			Vector3 normalized = Tool2D.GetDir(oldDir, degree).normalized;
			Vector3 vector3 = vector + normalized * combinedArmsLaserStartDistance;
			combinedArmsLaserDirections[i] = normalized;
			combinedArmsLaserStartPoints[i] = vector3;
			combinedArmsActiveLasers[i].UpdateChargeStartPoint(vector3, combinedArmsLaserStartHeight);
		}
	}

	private Vector3 GetCombinedArmsStraightLaserEndPoint(Vector3 startPoint, Vector3 direction, float tiltAngle)
	{
		float num = Mathf.Clamp(tiltAngle, 0.1f, 89.9f);
		float num2 = combinedArmsLaserStartHeight * Mathf.Tan(num * (MathF.PI / 180f));
		return Tool2D.IgnoreZPoint(startPoint + direction * num2);
	}

	private void RecycleCombinedArmsLasers()
	{
		for (int i = 0; i < combinedArmsActiveLasers.Count; i++)
		{
			if (combinedArmsActiveLasers[i] != null)
			{
				combinedArmsActiveLasers[i].RecycleLaser();
			}
		}
		combinedArmsActiveLasers.Clear();
		combinedArmsLaserStartPoints.Clear();
		combinedArmsLaserDirections.Clear();
		combinedArmsLasersCreated = false;
		combinedArmsLasersFired = false;
	}

	private void ShootMiniLightBullet(Vector3 startPos, Vector3 direction, float speed, BigDouble damage)
	{
		SEMgr.Inst.boss53MiniLightBulletShoot.PlaySE(SEPlayMode.Replay, 3, Mathf.Max(0f, miniLightBulletShootSEMinInterval));
		ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss53_MiniLightBullet", startPos).GetComponent<Boss53_NormalBullet>().Initialize(startPos, direction, speed, damage);
	}

	private void ShootChargeLightBulletFromLauncher(Transform launcher, Vector3 localOffset)
	{
		ShootChargeLightBulletFromLauncher(launcher, localOffset, chargeLightBulletChargeTime);
	}

	private void ShootTripleChargeLightBulletRound(float chargeTime)
	{
		ShootChargeLightBulletFromLauncher(miniLightBulletLauncherA, miniLightBulletLauncherAOffset, chargeTime, tripleChargeLightBulletFiredCount == 0);
		ShootChargeLightBulletFromLauncher(miniLightBulletLauncherB, miniLightBulletLauncherBOffset, chargeTime, playChargeSE: false);
		tripleChargeLightBulletFiredCount++;
	}

	private void ShootChargeLightBulletFromLauncher(Transform launcher, Vector3 localOffset, float chargeTime, bool playChargeSE = true)
	{
		Vector3 miniLightBulletMuzzlePosition = GetMiniLightBulletMuzzlePosition(launcher, localOffset);
		Boss53_ChargeLightBullet component = ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss53_ChargeLightBullet", miniLightBulletMuzzlePosition).GetComponent<Boss53_ChargeLightBullet>();
		component.chargeTime = chargeTime;
		component.Initialize(miniLightBulletMuzzlePosition, () => GetMiniLightBulletMuzzlePosition(launcher, localOffset), delegate
		{
			Vector3 miniLightBulletSpawnPosition = GetMiniLightBulletSpawnPosition(launcher, localOffset);
			return Tool2D.IgnoreZPoint(PlayerMgr.Inst.PlayerPoint - miniLightBulletSpawnPosition).normalized;
		}, delegate(Vector3 _, Vector3 direction)
		{
			ShootChargeLightBulletFan(GetMiniLightBulletSpawnPosition(launcher, localOffset), direction);
		}, CanContinueChargeLightBullet, playChargeSE);
	}

	private bool CanContinueChargeLightBullet()
	{
		if (!base.deadStayed && myPpt != null)
		{
			return !myPpt.AlreadyDead;
		}
		return false;
	}

	private void ShootChargeLightBulletFan(Vector3 shootPosition, Vector3 centerDirection)
	{
		if (!CanContinueChargeLightBullet())
		{
			return;
		}
		centerDirection = Tool2D.IgnoreZPoint(centerDirection).normalized;
		if (!(centerDirection.sqrMagnitude <= 0.001f))
		{
			int num = Mathf.Max(1, chargeLightBulletFanCount);
			float num2 = Mathf.Max(0f, chargeLightBulletFanSpreadAngle) * 0.5f;
			for (int i = 0; i < num; i++)
			{
				Vector3 direction = Quaternion.AngleAxis((num <= 1) ? 0f : Mathf.Lerp(0f - num2, num2, (float)i / ((float)num - 1f)), Vector3.forward) * centerDirection;
				ShootMiniLightBullet(shootPosition, direction, miniLightBulletSpeed, miniLightBulletDamage);
			}
		}
	}

	private Vector3 GetStraightLaserEndPoint(Vector3 startPoint, Vector3 direction, float tiltAngle)
	{
		float num = Mathf.Clamp(tiltAngle, 0.1f, 89.9f);
		float num2 = straightLaserStartHeight * Mathf.Tan(num * (MathF.PI / 180f));
		return Tool2D.IgnoreZPoint(startPoint + direction * num2);
	}

	private int GetCrossLaserTargetIndex(int index, int count)
	{
		if (count <= 1)
		{
			return index;
		}
		if (crossLaserEndPointOrder.Length != count)
		{
			return index;
		}
		if (crossLaserEndPointOrder.Length == count)
		{
			return Mathf.Clamp(crossLaserEndPointOrder[index] - 1, 0, count - 1);
		}
		int num = count / 2;
		if (count % 2 == 1 && index == num)
		{
			return index;
		}
		if (((index < num) ? index : (count - 1 - index)) % 2 != 0)
		{
			return index;
		}
		return count - 1 - index;
	}

	private Vector3 GetCrossLaserEndPoint(Vector3 centerPoint, Vector3 baseDirection, int startIndex, int count, float curveProgress, float outerRingDistance)
	{
		float num = crossLaserSpreadAngle * 0.5f;
		float a = ((count == 1) ? 0f : Mathf.Lerp(0f - num, num, (float)startIndex / (float)(count - 1)));
		int crossLaserTargetIndex = GetCrossLaserTargetIndex(startIndex, count);
		float b = ((count == 1) ? 0f : Mathf.Lerp(0f - num, num, (float)crossLaserTargetIndex / (float)(count - 1)));
		float degree = Mathf.Lerp(a, b, curveProgress);
		Vector3 normalized = Tool2D.GetDir(baseDirection, degree).normalized;
		return Tool2D.IgnoreZPoint(centerPoint + normalized * outerRingDistance);
	}

	private Vector3 GetRotateLaserEndPoint(Vector3 startPoint, Vector3 direction, float distanceProgress)
	{
		float num = Mathf.Lerp(rotateLaserStartGroundDistance, rotateLaserEndGroundDistance, Mathf.Clamp01(distanceProgress));
		return Tool2D.IgnoreZPoint(startPoint + direction * num);
	}

	private void ShootClusterMissile(Vector3 startPos, Vector3 direction)
	{
		ShootClusterMissile(startPos, direction, 0f);
	}

	private void ShootClusterMissile(Vector3 startPos, Vector3 direction, float initialHeight)
	{
		CreateClusterMissileObject(startPos, direction, initialHeight, out var groundStartPos).Initialize(groundStartPos, direction, initialHeight, this);
	}

	private Boss53_ClusterMissile CreateClusterMissileObject(Vector3 startPos, Vector3 direction, float initialHeight, out Vector3 groundStartPos)
	{
		SEMgr.Inst.boss53ClusterMissileShoot.PlaySE(SEPlayMode.Replay, 3, Mathf.Max(0f, clusterMissileShootSEMinInterval));
		PlayMissileFireEffect(startPos, direction);
		groundStartPos = startPos - Vector3.up * initialHeight;
		return ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss53_ClusterMissile", groundStartPos).GetComponent<Boss53_ClusterMissile>();
	}

	private void FireClusterMissileSkill()
	{
		GetClusterMissileLaunchData(out var startPos, out var direction);
		ShootClusterMissile(startPos, direction, clusterMissileInitialHeight);
	}

	private void GetClusterMissileLaunchData(out Vector3 startPos, out Vector3 direction)
	{
		startPos = clusterMissileLauncher.TransformPoint(clusterMissileLauncherOffset);
		direction = Tool2D.IgnoreZPoint(clusterMissileLauncher.TransformDirection(clusterMissileLauncherForwardAxis)).normalized;
		if (direction.sqrMagnitude <= 0.001f)
		{
			direction = Tool2D.IgnoreZPoint(clusterMissileLauncher.up).normalized;
		}
	}

	private void BeginMultiClusterMissileSkill()
	{
		CancelMultiClusterMissileSkill();
		float num = ((UnityEngine.Random.value < 0.5f) ? (-1f) : 1f);
		Boss53MultiClusterMissileConfig boss53MultiClusterMissileConfig = default(Boss53MultiClusterMissileConfig);
		boss53MultiClusterMissileConfig.orbitRadius = multiClusterMissileOrbitRadius;
		boss53MultiClusterMissileConfig.centerSmoothTime = multiClusterMissileCenterSmoothTime;
		boss53MultiClusterMissileConfig.orbitAngularSpeed = Mathf.Abs(multiClusterMissileOrbitAngularSpeed) * num;
		boss53MultiClusterMissileConfig.orbitMoveSpeed = multiClusterMissileOrbitMoveSpeed;
		boss53MultiClusterMissileConfig.orbitTurnSpeed = multiClusterMissileOrbitTurnSpeed;
		boss53MultiClusterMissileConfig.orbitAcceleration = multiClusterMissileOrbitAcceleration;
		boss53MultiClusterMissileConfig.orbitSlowRadius = multiClusterMissileOrbitSlowRadius;
		boss53MultiClusterMissileConfig.orbitDuration = multiClusterMissileOrbitDuration;
		boss53MultiClusterMissileConfig.firstPairAlignmentAngle = multiClusterMissileFirstPairAlignmentAngle;
		boss53MultiClusterMissileConfig.firstPairAlignmentMaxWait = multiClusterMissileFirstPairAlignmentMaxWait;
		boss53MultiClusterMissileConfig.playerMotionMinSpeed = multiClusterMissilePlayerMotionMinSpeed;
		boss53MultiClusterMissileConfig.secondPairDelay = multiClusterMissileSecondPairDelay;
		boss53MultiClusterMissileConfig.aimTurnSpeed = multiClusterMissileAimTurnSpeed;
		boss53MultiClusterMissileConfig.aimAngle = multiClusterMissileAimAngle;
		boss53MultiClusterMissileConfig.bombingMoveSpeed = multiClusterMissileBombingMoveSpeed;
		boss53MultiClusterMissileConfig.bombingMissileCount = multiClusterMissileBombingMissileCount;
		boss53MultiClusterMissileConfig.bombingMissileInterval = multiClusterMissileBombingMissileInterval;
		boss53MultiClusterMissileConfig.trackWidth = multiClusterMissileTrackWidth;
		Boss53MultiClusterMissileConfig config = boss53MultiClusterMissileConfig;
		multiClusterMissileContext = new Boss53MultiClusterMissileContext(config, multiClusterMissileInitialAngle);
		multiClusterMissileFiredCount = 0;
		multiClusterMissileFireTimer = 0f;
	}

	private void UpdateMultiClusterMissileSkill()
	{
		if (multiClusterMissileContext == null || multiClusterMissileContext.IsFinished)
		{
			multiClusterMissileContext = null;
			state = MonsterState.AfterMultiClusterMissile;
			return;
		}
		multiClusterMissileFireTimer += Time.deltaTime;
		while (multiClusterMissileFiredCount < 4 && multiClusterMissileFireTimer >= 0f)
		{
			FireMultiClusterMissile(multiClusterMissileFiredCount);
			multiClusterMissileFiredCount++;
			if (multiClusterMissileLaunchInterval > 0f)
			{
				multiClusterMissileFireTimer -= multiClusterMissileLaunchInterval;
			}
		}
	}

	private void FireMultiClusterMissile(int slotIndex)
	{
		GetClusterMissileLaunchData(out var startPos, out var direction);
		CreateClusterMissileObject(startPos, direction, clusterMissileInitialHeight, out var groundStartPos).InitializeMulti(groundStartPos, direction, clusterMissileInitialHeight, multiClusterMissileContext, slotIndex, this);
	}

	private void CancelMultiClusterMissileSkill()
	{
		if (multiClusterMissileContext != null)
		{
			multiClusterMissileContext.Cancel();
			multiClusterMissileContext = null;
		}
	}

	private void UpdateFullSalvoLauncher(Transform launcher, Vector3 localOffset, ref float timer, ref int firedCount)
	{
		if (firedCount >= fullSalvoMissileCount)
		{
			return;
		}
		timer += Time.deltaTime;
		if (timer < 0f)
		{
			return;
		}
		while (firedCount < fullSalvoMissileCount && timer >= 0f)
		{
			if (TryGetFullSalvoMissileTargetPoint(firedCount, out var targetPoint))
			{
				Vector3 startPos = launcher.TransformPoint(localOffset);
				Vector3 normalized = Tool2D.IgnoreZPoint(launcher.TransformDirection(fullSalvoLauncherForwardAxis)).normalized;
				if (normalized.sqrMagnitude <= 0.001f)
				{
					normalized = Tool2D.IgnoreZPoint(launcher.up).normalized;
				}
				Missile(targetPoint, startPos, normalized, fullSalvoMissileInitialHeight);
			}
			firedCount++;
			if (!(fullSalvoFireInterval <= 0f))
			{
				timer -= fullSalvoFireInterval;
			}
		}
	}

	private Vector3 GetFullSalvoMissileTargetPoint(int missileIndex)
	{
		return Tool2D.GetNavMeshPointIngoreZ(GetFullSalvoMissileRawTargetPoint(missileIndex));
	}

	private Vector3 GetFullSalvoMissileRawTargetPoint(int missileIndex)
	{
		Vector3 vector = PlayerMgr.Inst.PlayerPoint + PlayerMgr.Inst.PlayerCtrller.CurrentMotion * fullSalvoPredictTime.RandomResult();
		float num = ((missileIndex <= 0) ? fullSalvoCenterRadius.RandomResult() : fullSalvoScatterRadius.RandomResult());
		return vector + Tool2D.GetDir() * num;
	}

	private bool TryGetFullSalvoMissileTargetPoint(int missileIndex, out Vector3 targetPoint)
	{
		Vector3 fullSalvoMissileRawTargetPoint = GetFullSalvoMissileRawTargetPoint(missileIndex);
		targetPoint = Tool2D.GetNavMeshPointIngoreZ(fullSalvoMissileRawTargetPoint);
		return Tool2D.IgnoreZDistance(fullSalvoMissileRawTargetPoint, targetPoint) <= Mathf.Max(0f, fullSalvoNavMeshMaxFixDistance);
	}

	private void PrepareConvergingBombardment()
	{
		convergingBombardmentCenterLocked = false;
		UpdateConvergingBombardmentCenter();
		convergingBombardmentStartAngle = UnityEngine.Random.Range(0f, 180f);
		convergingBombardmentRotationSign = ((!(UnityEngine.Random.value < Mathf.Clamp01(convergingBombardmentClockwiseChance))) ? 1 : (-1));
		convergingBombardmentStepIndex = 0;
		convergingBombardmentTimer = 0f - Mathf.Max(0f, convergingBombardmentFirstDelay);
	}

	private void UpdateConvergingBombardmentCenter()
	{
		convergingBombardmentCenter = Tool2D.GetNavMeshPointIngoreZ(PlayerMgr.Inst.PlayerPoint);
	}

	private void UpdateConvergingBombardmentCenterLock(int stepIndex)
	{
		if (!convergingBombardmentCenterLocked)
		{
			float num = Mathf.Clamp(convergingBombardmentCenterLockRadius, 0f, Mathf.Max(0f, convergingBombardmentRadius));
			if (GetConvergingBombardmentStepRadius(stepIndex) > num)
			{
				UpdateConvergingBombardmentCenter();
				return;
			}
			convergingBombardmentCenter = Tool2D.GetNavMeshPointIngoreZ(PlayerMgr.Inst.PlayerPoint);
			convergingBombardmentCenterLocked = true;
		}
	}

	private void UpdateConvergingBombardment()
	{
		convergingBombardmentTimer += Time.deltaTime;
		int convergingBombardmentTotalStepCount = GetConvergingBombardmentTotalStepCount();
		while (convergingBombardmentStepIndex < convergingBombardmentTotalStepCount && convergingBombardmentTimer >= 0f)
		{
			UpdateConvergingBombardmentCenterLock(convergingBombardmentStepIndex);
			FireConvergingBombardmentStep(convergingBombardmentStepIndex);
			convergingBombardmentStepIndex++;
			if (!(convergingBombardmentStepInterval <= 0f))
			{
				convergingBombardmentTimer -= convergingBombardmentStepInterval;
			}
		}
	}

	private int GetConvergingBombardmentCenterStepIndex()
	{
		float num = Mathf.Max(0f, convergingBombardmentRadius);
		float num2 = Mathf.Max(0.01f, convergingBombardmentRadiusStep);
		return Mathf.CeilToInt(num / num2);
	}

	private int GetConvergingBombardmentTotalStepCount()
	{
		int convergingBombardmentCenterStepIndex = GetConvergingBombardmentCenterStepIndex();
		float num = Mathf.Clamp(convergingBombardmentExpandEndRadius, 0f, Mathf.Max(0f, convergingBombardmentRadius));
		int i;
		for (i = 0; i < convergingBombardmentCenterStepIndex && GetConvergingBombardmentStepRadius(convergingBombardmentCenterStepIndex + i + 1) <= num; i++)
		{
		}
		return convergingBombardmentCenterStepIndex + i + 1;
	}

	private float GetConvergingBombardmentStepRadius(int stepIndex)
	{
		int convergingBombardmentCenterStepIndex = GetConvergingBombardmentCenterStepIndex();
		if (convergingBombardmentCenterStepIndex <= 0)
		{
			return 0f;
		}
		float f = (float)Mathf.Abs(stepIndex - convergingBombardmentCenterStepIndex) / (float)convergingBombardmentCenterStepIndex;
		return Mathf.Max(0f, convergingBombardmentRadius) * Mathf.Sqrt(f);
	}

	private void FireConvergingBombardmentStep(int stepIndex)
	{
		float convergingBombardmentStepRadius = GetConvergingBombardmentStepRadius(stepIndex);
		Vector3 vector = Quaternion.AngleAxis(convergingBombardmentStartAngle + (float)convergingBombardmentRotationSign * convergingBombardmentAngleStep * (float)stepIndex, Vector3.forward) * Vector3.right;
		if (convergingBombardmentStepRadius <= 0.001f)
		{
			bool num = stepIndex % 2 == 0;
			Transform launcher = (num ? fullSalvoLauncherA : fullSalvoLauncherB);
			Vector3 localOffset = (num ? fullSalvoLauncherAOffset : fullSalvoLauncherBOffset);
			TryFireConvergingBombardmentMissile(launcher, localOffset, convergingBombardmentCenter);
		}
		else
		{
			TryFireConvergingBombardmentMissile(fullSalvoLauncherA, fullSalvoLauncherAOffset, convergingBombardmentCenter + vector * convergingBombardmentStepRadius);
			TryFireConvergingBombardmentMissile(fullSalvoLauncherB, fullSalvoLauncherBOffset, convergingBombardmentCenter - vector * convergingBombardmentStepRadius);
		}
	}

	private void TryFireConvergingBombardmentMissile(Transform launcher, Vector3 localOffset, Vector3 rawTargetPoint)
	{
		Vector3 navMeshPointIngoreZ = Tool2D.GetNavMeshPointIngoreZ(rawTargetPoint);
		if (!(Tool2D.IgnoreZDistance(rawTargetPoint, navMeshPointIngoreZ) > Mathf.Max(0f, convergingBombardmentNavMeshMaxFixDistance)))
		{
			Vector3 startPos = launcher.TransformPoint(localOffset);
			Vector3 normalized = Tool2D.IgnoreZPoint(launcher.TransformDirection(fullSalvoLauncherForwardAxis)).normalized;
			if (normalized.sqrMagnitude <= 0.001f)
			{
				normalized = Tool2D.IgnoreZPoint(launcher.up).normalized;
			}
			Missile(navMeshPointIngoreZ, startPos, normalized, fullSalvoMissileInitialHeight);
		}
	}

	private void GroundFire(Vector3 position)
	{
		ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss53_GroundFire", position).GetComponent<Boss53_GroundFire>().Initialize(position);
	}

	private void StraightGriundFire(Vector3 startPoint, Vector3 direction)
	{
		StartCoroutine(StraightGriundFireCoroutine(startPoint, direction));
	}

	private IEnumerator StraightGriundFireCoroutine(Vector3 startPoint, Vector3 direction)
	{
		Vector3 fixedStartPoint = Tool2D.IgnoreZPoint(startPoint);
		Vector3 fixedDirection = Tool2D.IgnoreZPoint(direction).normalized;
		if (FirstSpawnDelay > 0f)
		{
			yield return new WaitForSeconds(FirstSpawnDelay);
		}
		int spawnCount = 0;
		float traveledDistance = StartOffsetDistance;
		Vector3 vector = fixedStartPoint + fixedDirection * traveledDistance;
		while (spawnCount < MaxSpawnCount && traveledDistance <= MaxDistance && (!StopWhenOutOfNavMesh || !IsStraightGroundCrackOutOfNavMesh(vector)))
		{
			GroundFire(vector);
			spawnCount++;
			yield return new WaitForSeconds(SpawnInterval);
			traveledDistance += SpawnDistance;
			vector = fixedStartPoint + fixedDirection * traveledDistance;
		}
	}

	private bool IsStraightGroundCrackOutOfNavMesh(Vector3 point)
	{
		Vector3 navMeshPointIngoreZ = Tool2D.GetNavMeshPointIngoreZ(point);
		return Vector3.Distance(Tool2D.IgnoreZPoint(point), Tool2D.IgnoreZPoint(navMeshPointIngoreZ)) > NavMeshCheckTolerance;
	}
}
You are not using the latest version of the tool, please update.
Latest version is '11.3.0.10298' (yours is '9.0.0.7889')

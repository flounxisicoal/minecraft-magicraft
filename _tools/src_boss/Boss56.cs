using System;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using Spine;
using Spine.Unity;
using Unity.Entities;
using Unity.Physics.Stateful;
using Unity.Transforms;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Serialization;

public class Boss56 : UnitBase, IDotsCollisionReceiver, IDotsPhysicsReciever
{
	public enum Boss56ActionType
	{
		None,
		SummonElite,
		SwitchPhase_SummonToGunBlade,
		GunBlade,
		SwitchPhase_GunBladeToMix,
		Mix
	}

	private enum CommanderGears
	{
		None,
		ScabbardBlade,
		LHandBlade,
		LHandPistol,
		RHandBlade,
		Controller
	}

	private enum E55Phase
	{
		FirstWave,
		WaitForSecondTeleportWarning,
		SecondTeleport,
		WaitForFinalTeleportWarning,
		FinalTeleport,
		FinalAttack,
		Finish
	}

	private class SDSSecondWaveShotData
	{
		public Vector3 Direction;

		public float LockTime;

		public float FireTime;
	}

	private class SCSBoxFlashBladeLightSpawnData
	{
		public Vector3 Position;

		public float ForwardOffset;

		public bool IsExtraTargetEffect;
	}

	private class SCSBoxFlashBladeLightTargetHitData
	{
		public Entity Entity;

		public Vector3 Position;

		public float ForwardOffset;

		public bool IsPlayer;
	}

	public enum AnimationActions
	{
		None,
		WalkNoWeapon,
		WalkWithWeapon,
		UseRemote,
		BladeCommand,
		PistalShoot,
		ThrowGrenade,
		IdleNoWeapon,
		IdleWithWeapon
	}

	public enum Boss56SkillType
	{
		None = 0,
		E51CannonWave = 1,
		E53RotateBall = 2,
		E50BombWave = 3,
		E57MissileWave = 4,
		E56MissileChain = 6,
		E55HexAttackCombo = 7,
		E59LaserRoad = 8,
		E58ThunderEnchantment = 9,
		E52BulletRoadRoller = 10,
		SThrowGrenades = 21,
		SSlashStabSlash = 22,
		SFastDashShoot = 23,
		SStackDonutSlash = 24,
		SGrenadeRingSlash = 25,
		SToCenterCrossSlash = 26,
		SWaveSlash = 27,
		SDashShoot = 29
	}

	public enum Boss56State
	{
		BornIdle,
		PhaseSwitch,
		Battle
	}

	public enum Boss56MoveState
	{
		Idle,
		Close,
		SkillMotion,
		StopMotion
	}

	public static Boss56 Inst;

	public ParticleSystem ChargeParticle;

	public ParticleSystem GunBladeChargeParticle;

	public ParticleSystem GunBladeSwitchPhaseParticle;

	[Header("Test Params")]
	public Boss56SkillType TestSkill;

	public bool DisableBossAction;

	public AnimationActions TestActions;

	public bool TestUseLegacyAnimator;

	public Boss56ActionType TestActionType;

	public bool TestActionTypeContinueToNextPhase;

	public float TestSwitchPhaseReplayDelay;

	[Header("Boss State")]
	private Boss56SkillType currentSkill;

	private Boss56State bossState;

	private float unitTimer;

	private float skillTimer;

	private float skillEnterTimer;

	public float BornIdleDuration;

	public float Phase2SkillComboBaseCastInterval;

	private bool isPhase2;

	public int SummonEliteSkillCountToGunBlade;

	public float SummonEliteHpPercentToGunBlade;

	[Header("Summon To GunBlade Phase Switch")]
	public float SummonToGunBladePhaseSwitchStartDelay = 1f;

	public bool SummonToGunBladeCameraFocusEnabled = true;

	public float SummonToGunBladeCameraFocusSize = 10f;

	public float SummonToGunBladeCameraBossFocusYOffset = 0.5f;

	public float SummonToGunBladeCameraMoveToBossDuration = 0.25f;

	public float SummonToGunBladeCameraMoveToBossOvershoot = 0.45f;

	[FormerlySerializedAs("SummonToGunBladeCameraFocusInDuration")]
	public float SummonToGunBladeCameraZoomInDuration = 0.25f;

	public float SummonToGunBladeChargeStartDelayAfterZoomInStart = 0.08f;

	public float SummonToGunBladeDarkenDuration;

	public float SummonToGunBladeRestoreColorDuration;

	public float SummonToGunBladeAnimationSwitchDelayAfterAngerAuraStart = 0.1f;

	public float SummonToGunBladeAngerAuraZoomOutExtraSize = 3f;

	public float SummonToGunBladeAngerAuraZoomOutDuration = 0.18f;

	public float SummonToGunBladeAngerAuraZoomReboundExtraSize = 0.35f;

	public float SummonToGunBladeAngerAuraZoomReboundDuration = 0.16f;

	public float SummonToGunBladeCameraHoldAfterAngerAuraDuration = 0.25f;

	public float SummonToGunBladeCameraReturnToPlayerDuration = 1.4f;

	public Ease SummonToGunBladeCameraReturnToPlayerEase = Ease.InOutSine;

	[FormerlySerializedAs("SummonToGunBladeCameraRecoverDuration")]
	public float SummonToGunBladeCameraZoomRecoverDuration = 1.2f;

	public float SummonToGunBladeAfterIdleDelay;

	[Header("Summon To GunBlade Shadow")]
	public Transform SummonToGunBladeShadowTransform;

	public SpriteRenderer SummonToGunBladeShadowSprite;

	public Color SummonToGunBladeShadowColor = Color.black;

	public float SummonToGunBladeShadowTransparency = 0.65f;

	public float SummonToGunBladeShadowFadeInDuration = -1f;

	public float SummonToGunBladeShadowFadeInSpeed = 2f;

	public float SummonToGunBladeShadowFadeOutSpeed = 4f;

	public float SummonToGunBladeShadowScalePadding = 2f;

	public bool SummonToGunBladeShadowFitRoom = true;

	[Header("GunBlade To Mix Phase Switch")]
	[FormerlySerializedAs("PhaseSwitchDuration")]
	public float GunBladeToMixPhaseSwitchDuration;

	public float GunBladeToMixPhaseSwitchStartDelay = 0.75f;

	public float GunBladeToMixShadowFadeOutDuration = 1.2f;

	public float GunBladeToMixEliteMarkFadeInDuration = 1.2f;

	public float GunBladeToMixHoldAfterRecoverDuration = 0.25f;

	public int GunBladeSkillCountToMix;

	public float GunBladeHpPercentToMix;

	public int MixSummonEliteSkillWeight = 1;

	public int MixGunBladeSkillWeight = 1;

	private Boss56ActionType currentActionType = Boss56ActionType.SummonElite;

	private Boss56ActionType currentSkillActionType = Boss56ActionType.SummonElite;

	private Boss56ActionType phaseSwitchTargetActionType;

	private AnimationActions currentAnimationAction;

	private SpriteRenderer[] legacyBodyRenderers;

	private MeshRenderer spineBodyRenderer;

	public ParticleSystem AngerAura;

	private bool summonEliteHpGunBladeSwitchTriggered;

	private bool gunBladeHpMixSwitchTriggered;

	private Coroutine summonToGunBladeRoutine;

	private Coroutine summonToGunBladeStartDelayRoutine;

	private Coroutine gunBladeToMixStartDelayRoutine;

	private Coroutine summonToGunBladeShadowRoutine;

	private Tween summonToGunBladeColorTween;

	private Tween summonToGunBladeCameraMoveTween;

	private CameraFocusSizeData summonToGunBladeCameraFocusData;

	private Transform summonToGunBladeCameraAnchor;

	private bool summonToGunBladeCameraFollowLerpChanged;

	private float summonToGunBladeCameraPreviousFollowLerp;

	private bool isSummonToGunBladePhaseSwitchRunning;

	private bool isWaitingSummonToGunBladePhaseSwitchStart;

	private bool isWaitingGunBladeToMixPhaseSwitchStart;

	private bool isSummonToGunBladeCameraFocusActive;

	private bool isSummonToGunBladePlayerInvincibleActive;

	private bool isPhaseSwitchProtectionActive;

	private bool phaseSwitchPreviousCcEnabled;

	private bool phaseSwitchPreviousCanBeTarget;

	private bool phaseSwitchPreviousCanTouch;

	private bool gunBladeToMixPhaseSwitchRecoverVisualsStarted;

	private bool isTestingSummonToGunBladeSwitch;

	private bool isWaitingTestSwitchPhaseReplay;

	private Boss56ActionType appliedTestActionType;

	private bool appliedTestActionTypeContinueToNextPhase;

	private bool stopActionByStageClear;

	private readonly List<Color> bossBodySpriteDefaultColors = new List<Color>();

	private readonly List<SpriteRenderer> summonToGunBladeColorSprites = new List<SpriteRenderer>();

	private readonly List<Color> summonToGunBladeColorSourceColors = new List<Color>();

	public float BossShoulderHeight;

	public List<ParticleSystem> EliteMarkParticles;

	public SpriteRenderer EliteMarkSprite;

	public float EliteMarkFadeOutDuration = 0.4f;

	public float EliteMarkFadeInDuration = 0.4f;

	private Tween eliteMarkSpriteAlphaTween;

	[Header("Boss Facing")]
	public Transform ModelTransform;

	private bool isFaceRight = true;

	private bool lockCurrentFaceDirection = true;

	private float modelScaleX = 1f;

	[Header("Move Params")]
	public float NormalMoveSpeed;

	[FormerlySerializedAs("P2WalkSpeed")]
	public float GunBladeMoveSpeed;

	public float MixMoveSpeed;

	private Boss56MoveState moveState;

	public float MinClosePlayerDistance;

	public float RecheckTargetInterval;

	private float castSkillStopMotionTimer;

	[Header("SkillCommanParam")]
	public float EnergyBulletRectKnockback = 7f;

	public ParticleSystem BossPistolChargeParticle;

	private bool bossPistolChargeParticlePlayedThisSkill;

	public SpriteRenderer RightHandBladeSprite;

	private bool rightHandBladeSpriteHiddenByDashEffect;

	private bool rightHandBladeSpriteEnabledBeforeDashEffect;

	private Tween selfTeleportDashEffectTween;

	private int selfTeleportDashEffectToken;

	private const float TeleportLandingRecoveryDuration = 1.5f;

	private bool isTeleportLandingRecoveryActive;

	private float teleportLandingRecoveryEndTime;

	private bool teleportLandingPreviousCanTouch;

	[Header("Boss装备")]
	public Transform ScabbardBladeTransform;

	public Transform BeltControllerTransform;

	public Transform LHandBladeTransform;

	public Transform LHandPistolTransform;

	public Transform RHandBladeTransform;

	public Transform RHandControllerTransform;

	public Transform PistolShootTransform;

	public Transform ArmLUTransform;

	private Bone spinePistolArm;

	private Slot spinePistolSlot;

	private Slot flashPistolSlot;

	private RegionAttachment spinePistolAttachment;

	private Vector2 spineMuzzleOffset;

	private Vector2 spineMuzzleAxis;

	private float? spinePistolAnimationRotation;

	private Pose legacyMuzzleLocalPose;

	[Header("Boss闪烁效果")]
	public float FlashDashStartAt;

	public float DashEndRecoverTime;

	public float FlashDashBodyAlpha;

	public AnimationCurve DashBlurEffectCurve;

	public SkeletonAnimation BossBodySpine;

	public SkeletonAnimation BossFlashSpine;

	public Material BossFlashBlurMaterial;

	public List<SpriteRenderer> BossBodySprites;

	public float DashMaxBlurPower;

	public float DashMaxSpeedLinePower;

	public float SpeedUpStartDistance;

	public float SpeedUpMinRatio;

	private float DashingRemainTimer;

	private const string DashSlowWalkPose = "Idle_NoWeapon";

	private const string DashFastWalkPose = "Idle_WithWeaponForward";

	private const string DashFastWalkBackwardPose = "Idle_WithWeaponBackward";

	private const string PistolShootPose = "PistalShoot";

	private const string PrepareSlash2Pose = "PrepareSlash2";

	private const string PrepareSlash3Pose = "PrepareSlash3";

	private const string AfterSlash1Pose = "SlashDone1";

	private const string AfterSlash2Pose = "SlashDone2";

	private MeshRenderer flashSpineRenderer;

	private MeshFilter flashSpineMeshFilter;

	private MaterialPropertyBlock flashSpineProperties;

	private Vector3 flashBlurDirection;

	private float flashBlurAmount;

	private readonly Matrix4x4[] flashTrailMatrices = new Matrix4x4[16];

	[Header("精英51飞机交叉轰炸")]
	public float TCB_ShootInterval;

	public float TCB_DroneSideDistance;

	public float TCB_FirstCallWaitTime;

	public int TCB_TargetWave;

	private int TCB_WaveCount;

	private int TCB_ShootCount;

	private float TCB_ShootTimer;

	private bool TCB_IsHorizontal;

	public float TCB_DroneSpawnDistance;

	private int TCB_DroneDir;

	private Vector3 TCB_CenterPoint;

	public float TCB_EndSkillBonusWaitTime;

	public float TCB_FinalWaveEndDelay = 0.25f;

	public float TCB_NewWaveBonusWaitTime;

	private GameObject TCB_NewWaveFirstDrone;

	private List<Boss56Elite51Bomb> TCB_DroneList = new List<Boss56Elite51Bomb>();

	private float TCB_NewWaveChaseTimer;

	private float TCB_FinalWaveEndTimer;

	private Vector3 TCB_ToCenterVector;

	public float TCB_BombDamageRange;

	public float TCB_CastSkillStopMotionTime;

	[Header("精英50密集火力网")]
	public float TPB_ShootInterval;

	public float TPB_SpawnDistance;

	public float TPB_StartSummonAt;

	public float TPB_SkillDuration;

	public float TPB_BombDamageRange;

	public float TPB_BombSpawnDistance;

	public float TPB_AfterSkillBonusWaitTime;

	public float TPB_LandTime;

	private List<Boss56_Elite50Bomb> TPB_DroneList = new List<Boss56_Elite50Bomb>();

	private bool TPB_IsCannonSpawn;

	public float TPB_FirstWaveDelayShootInterval;

	public float TPB_SecondWaveBonusDelayShootInterval;

	public float TPB_CastSkillStopMotionTime;

	public float TPB_FirstBombToShooterDistanceRatio;

	[Header("多台精英53旋转飞弹")]
	public float TWR_FirstWaveShootTime;

	public float TWR_SecondsWaveShootTime;

	public float TWR_FinalWaveShootTime;

	private List<Boss56Elite53RotateBall> TWR_DroneList = new List<Boss56Elite53RotateBall>();

	private int TWR_SkillStage;

	private float TWR_ShootTimer;

	public float TWR_FWVerticalDistance;

	public float TWR_SWHorizontalDistance;

	public Vector2 TWR_TWSquareLength;

	public float TWR_TWBottomLineLengthRatio;

	public float TWR_SkillDuration;

	public float TWR_EndSkillBonusWaitTime;

	public float TWR_NormalBallRotateSpeed;

	public float TWR_FinalWaveBallRotateSpeed;

	public float TWR_CastSkillStopMotionTime;

	[Header("精英57洗地")]
	public float TTM_SkillDuration;

	public Vector3 TTM_BossShiftPos;

	public Vector3 TTM_E57ShiftPos;

	public float TTM_MechSpawnAt;

	public float TTM_HMechSpawnRadius;

	public float TTM_HMechSpawnBaseDistanceToCenter;

	public float TTM_HMechSpawnAngleGap;

	[FormerlySerializedAs("TTM_HMechSpawnCount")]
	public int TTM_HMechSideSpawnCount;

	public float TTM_AfterSkillBonusWaitTime;

	private List<Boss56Elite57Shooter> TTM_HMechList = new List<Boss56Elite57Shooter>();

	public float TTM_CWStartShootAt;

	public float TTM_CWShootInterval;

	public float TTM_CWMachShootVisualEffectInterval;

	public float TTM_CWSwitchDirectionInterval;

	public float TTM_CWMaxShiftDistance;

	public float TTM_CWToPlayerBaseTime;

	public float TTM_CWWaveDuration;

	public float TTM_CWWaveMoveSpeed;

	public float TTM_CWWaveShootInterval;

	public float TTM_CWDamageRange;

	public float TTM_CWLandDuration;

	public float TTM_CWMaxInitialShift;

	public float TTM_CastSkillStopMotionTime;

	private float TTM_CWShootTimer;

	private float TTM_CWMachShootTimer;

	private float TTM_CWSwitchSideTimer;

	private bool TTM_CWIsShootFromLeftSide;

	private bool TTM_CWIsEvenAttack;

	private List<(float duration, Vector3 currentPos, Vector3 moveDir, float shootTimer, int shootCount)> TTM_CWDataList = new List<(float, Vector3, Vector3, float, int)>();

	[Header("精英56导弹狂欢")]
	public float TDC_StartSummonAt;

	public float TDC_FistWaveStartTime;

	public float TDC_WaveInterval;

	public List<int> TDC_GiantBombWave;

	public int TDC_ShootTotalWave;

	public float TDC_GiantBombToCenterDistance;

	public float TDC_AfterFinalWaveDelayDestroyDogTime;

	public float TDC_AfterSkillBonusWaitTime;

	public float TDC_MissileMaxAngleShift;

	public float TDC_CastSkillStopMotionTime;

	private int TDC_CurrentWave;

	private float TDC_ShootTimer;

	private List<Boss56Elite56DogShooter> TDC_DogList = new List<Boss56Elite56DogShooter>();

	[Header("精英55 六芒射击")]
	public float THC_FirstWaveTime;

	public float THC_SecondWaveTime;

	public float THC_FinalWaveStartMoveTime;

	public float THC_FinalWaveTime;

	public float THC_AfterFinalWaveDelayEndTime;

	public float THC_FirstWaveDistance;

	public float THC_SecondWaveDistance;

	public float THC_FinalWaveDistance;

	public float THC_AfterSkillBonusWaitTime;

	public float THC_CastSkillStopMotionTime;

	private float THC_SpawnWaveTimer;

	private E55Phase THC_Phase;

	private Vector3 THC_SecondWaveCenter;

	private float THC_BaseAngle;

	private List<Boss56E55HexShooter> THC_DroneList = new List<Boss56E55HexShooter>();

	private int THC_PrewarmStep;

	[Header("精英59激光阵")]
	public float TLR_WaveSpawnInterval;

	public int TLR_TotalWaveCount;

	public float TLR_RoadBlockPercent;

	public float TLR_DelayRecycleTowerDuration;

	public float TLR_AfterSkillBonusWaitTime;

	public float TLR_LaserWidth;

	public float TLR_LaserGroundAreaExistTime;

	public float TLR_LaserMoveSpeed;

	public float TLR_LaserLife;

	public float TLR_LaserSpawnInterval;

	public float TLR_LaserDistance;

	public float TLR_CastSkillStopMotionTime;

	private int TLR_CurrentWaveCount;

	private bool TLR_IsStartFromLeft;

	private float TLR_WaveTimer;

	private Boss56Elite59LaserTower TLR_TargetTower;

	[Header("精英58地雷阵")]
	public float TBM_SkillDuration;

	public float TBM_MachSpawnAt;

	public float TBM_MachShootPillarAt;

	public float TBM_PillarPillarMineSetRadius;

	public float TBM_FirstThunderBallDelayShootDuration;

	public float TBM_DelayRecycleMachDuration;

	public float TBM_AfterSkillBonusWaitTime;

	public float TBM_MaxAuraRange;

	public float TBM_AuraExpandDuration;

	public float TBM_ThunderBallShootInterval;

	public float TBM_ThunderBallRotateAngleSpeedUpSpeed;

	public float TBM_ThunderBallRotateMaxAngleSpeed;

	public float TBM_ThunderBallStopRotateAt;

	public int TBM_ThunderBallInitialAnglePerShoot;

	public int TBM_WaveBallCount;

	public int TBM_WaveAngle;

	public float TBM_CastSkillStopMotionTime;

	private int TBM_ThunderBallShootCounter;

	private float TBM_ThunderBallCurrentAngle;

	private bool TBM_IsPillarSpawn;

	private float TBM_ShooTimer;

	private Boss56Elite58ThunderMach TBM_Mach;

	private bool TBM_isEvenSkill = true;

	private static bool TBM_IsClockWise = true;

	private const float UseRemoteRemoteSingnalEventTime = 0.76f;

	private static readonly int Alpha = Shader.PropertyToID("_Alpha");

	private static readonly int BlurAmount = Shader.PropertyToID("_BlurAmount");

	private static readonly int LineStrength = Shader.PropertyToID("_LineStrength");

	private static readonly int Direction = Shader.PropertyToID("_Direction");

	private static readonly int BlurOrigin = Shader.PropertyToID("_BlurOrigin");

	private static readonly int BlurDistance = Shader.PropertyToID("_BlurDistance");

	private bool TBM_IsReadyToEnd;

	[Header("精英52连续压路机")]
	public float TRR_SpawnAt;

	public float TRR_SpawnDistance;

	public float TRR_AfterSpawnDelayAttackTime;

	public float TRR_AfterFinalWaveDelayRecycleMachTime;

	public float TRR_AfterSkillBonusWaitTime;

	public int TRR_TotalAttackWave;

	public float TRR_WaveSpawnInterval;

	public float TRR_SideAttackRadius;

	public float TRR_CenterAttackRadius;

	public float TRR_FinalLastWaveRadius;

	public float TRR_FinalWaveScatter;

	public float TRR_FinalWaveBonusHoverTime;

	public float TRR_CastSkillStopMotionTime;

	private bool TRR_SSIsEvenShoot;

	private bool TRR_UseSideAttack;

	private float TRR_ShootTimer;

	private int TRR_CurrentWaveCount;

	private List<Boss56Elite52RoadRoller> TRR_MachList = new List<Boss56Elite52RoadRoller>();

	[Header("扇形雷区")]
	public float STG_FlashToPlayerDistance;

	public float STG_StartThrowAt;

	public int STG_GrenadeCount;

	public float STG_MaxRange;

	public float STG_MaxScatter;

	public float STG_ExplosionRange;

	public float STG_DamageRangeShrink;

	public float STG_ExplosionDamage;

	public int STG_MinSafeAreaCount;

	public int STG_MaxSafeAreaCount;

	public float STG_SafeAreaRadius;

	public float STG_SafeAreaCenterRandomRadius;

	public float STG_GrenadePointRandomRatio = 0.35f;

	public float STG_BaseExplosionDelayTime;

	public float STG_BonusExplosionDelayPerDistance;

	public float STG_MoveToTargetPointDuration;

	public float STG_AfterThrowEndTime;

	public float STG_StartMoveAfterThrowTime;

	public float STG_SkillEndBonusWaitTime;

	private bool STG_IsGrenadeInitialized;

	[Header("斩一下戳一下再斩一下")]
	public float SDL_FSRadius;

	public float SDL_FSAngle;

	public float SDL_FSDelay;

	public float SDL_FSToPlayerDistance;

	public float SDL_EndFSStartDSDelay;

	public float SDL_DSWidth;

	public float SDL_DSOverPlayerDistance;

	public float SDL_DSSlashDelay;

	public float SDL_EndDSStartSSDelay;

	public float SDL_SSRadius;

	public float SDL_SSAngle;

	public float SDL_SSDelay;

	public float SDL_FSDamage;

	public float SDL_DSDamage;

	public float SDL_SSDamage;

	public float SDL_Knockback;

	public bool SDL_DSExpandFromCenter;

	public float SDL_AfterSkillBonusWaitTime;

	public float SDL_StartFSDelay = 0.1f;

	public float SDL_SectorDamageRangeShrink = 0.05f;

	private int SDL_SkillStage;

	private float SDL_StageTimer;

	private float SDL_FSWarningDelay;

	private Vector3 SDL_FSOrigin;

	private Vector3 SDL_FSDir;

	private Vector3 SDL_DSStart;

	private Vector3 SDL_DSEnd;

	private Vector3 SDL_DSDir;

	private float SDL_DSLength;

	private Vector3 SDL_SSOrigin;

	private Vector3 SDL_SSDir;

	[Header("左右散射+直线连射")]
	[FormerlySerializedAs("SDS_FirstWaveShootCount")]
	public float SDS_FirstWaveBurstBulletCount;

	[FormerlySerializedAs("SDS_FirstWaveFlashCount")]
	public int SDS_FirstWaveTeleportCount;

	public float SDS_FirstWaveTeleportDistance;

	public float SDS_FirstWaveTeleportSectorAngle;

	[FormerlySerializedAs("SDS_FirstWaveShootSectorAngle")]
	public float SDS_FirstWaveBurstSectorAngle;

	public int SDS_FirstWaveMuzzleFlashCount = 1;

	public float SDS_FirstWaveMuzzleFlashSectorAngle;

	public float SDS_FirstWaveBulletSpeed;

	public VariableFloat SDS_BulletLifeTime = new VariableFloat(VariableType.Fixed, 5f, 0f);

	public float SDS_FirstWaveShootDelay;

	public float SDS_FirstWaveDashRecoverTime = 0.08f;

	[FormerlySerializedAs("SDS_FirstWaveInterval")]
	public float SDS_FirstWaveAfterShootTeleportDelay;

	public float SDS_SecondWaveTeleportDistance;

	public float SDS_SecondWaveStartDelay;

	public int SDS_SecondWaveWarningCount;

	public float SDS_SecondWaveWarningInterval;

	public float SDS_SecondWaveWarningDuration;

	public float SDS_SecondWaveWarningLockPercent;

	public float SDS_SecondWaveBoxLength;

	public float SDS_SecondWaveBoxWidth;

	public float SDS_SecondWaveBoxDamage;

	public ShockParam SDS_SecondWaveBoxShotShock = new ShockParam(0.06f, 10f, 0.12f);

	public float SDS_SecondWaveMuzzleFlashForwardOffset;

	public float SDS_SecondWaveAfterFinalShotDelay;

	public float SDS_ArmAimMaxAngle = 45f;

	public bool SDS_SecondWaveBoxExpandFromCenter;

	public float SDS_BoxKnockback;

	public float SDS_BulletSpawnHeight;

	public float SDS_AfterSkillBonusWaitTime;

	private int SDS_SkillStage;

	private float SDS_StageTimer;

	private int SDS_FirstWaveCounter;

	private bool SDS_FirstWaveShot;

	private float SDS_CurrentDashShootDelay;

	private int SDS_SecondWaveCounter;

	private float SDS_SecondWaveTimer;

	private float SDS_SecondWaveFinishTimer;

	private bool SDS_FirstWaveStartFromLeft;

	private Vector3 SDS_FirstWaveLockedPlayerPoint;

	private readonly List<SDSSecondWaveShotData> SDS_SecondWaveActiveShots = new List<SDSSecondWaveShotData>();

	private SDSSecondWaveShotData SDS_LastSecondWaveShot;

	private const float SDS_TeleportRoomEdgePadding = 0.75f;

	private const float SDS_SecondWaveTeleportRoomEdgePadding = 2f;

	[Header("叠加圆环斩击加直线攻击")]
	public float SCS_FirstTeleportDistance;

	public float SCS_FirstTeleportMinDistance;

	public float SCS_PlayerEdgeCheckXDistance;

	public float SCS_PlayerEdgeCheckYDistance;

	public int SCS_TeleportPointSampleCount = 12;

	public float SCS_FirstTeleportSideWeight = 0.7f;

	public float SCS_FirstTeleportSideAngle = 90f;

	public float SCS_FirstTeleportAvoidCurrentAngle = 60f;

	public float SCS_TeleportRoomEdgePadding = 0.75f;

	public float SCS_FirstRingStartDelay;

	public float SCS_RingRadius;

	public float SCS_DonutWidth;

	public float SCS_DonutDamageRangeShrink;

	public float SCS_RingsDistance;

	public float SCS_TotalRingMoveDistance;

	public float SCS_RingSpawnInterval;

	public float SCS_RingWarningDuration;

	public float SCS_RingDamage = 10f;

	public float SCS_DonutSlashEffectDuration = 2f;

	public float SCS_StartSecondWaveDelay;

	public float SCS_SecondWaveChargeVisualDelay = 0.2f;

	public float SCS_SecondWaveChargeVisualSwitchBlurDuration = 0.08f;

	public float SCS_SecondWaveChargeVisualSwitchBlurRatio = 0.25f;

	public float SCS_BoxWarningDuration;

	public float SCS_BoxWarningLockPercent = 1f;

	public float SCS_BoxLength;

	public float SCS_BoxBackwardLength = 1.5f;

	public float SCS_BoxWidth;

	public float SCS_BoxDamage = 10f;

	public float SCS_BoxFlashBladeLightAreaPercent = 100f;

	public float SCS_BoxFlashBladeLightSpawnDuration = 0.2f;

	public int SCS_BoxFlashBladeLightExtraTargetEffectLimit = 10;

	public float SCS_BoxFlashBladeLightAvoidTargetRadius = 1f;

	public float SCS_BoxFlashBladeLightAvoidTargetAngle = 45f;

	public float SCS_BoxAfterSlashSpriteHoldDuration = 0.5f;

	public float SCS_BoxAfterSlashBlurEndPercent = 0.6f;

	public float SCS_Knockback;

	public bool SCS_BoxExpandFromCenter;

	public float SCS_AfterSkillBonusWaitTime;

	private bool SCS_FirstWaveWarningFinished;

	private bool SCS_SecondWaveFinished;

	private bool SCS_SecondWaveFaceLockActive;

	private bool SCS_SecondWavePreviousLockFaceDirection;

	private bool SCS_SecondWaveChargeVisualActive;

	private bool SCS_SecondWaveChargeVisualSwitching;

	private bool SCS_SecondWaveSlashStarted;

	private Vector3 SCS_SecondWaveCurrentDirection;

	[Header("外圈雷+圆斩")]
	public float SGS_TeleportDistance;

	public int SGS_TeleportPointSampleCount = 12;

	public float SGS_TeleportRoomEdgePadding = 0.75f;

	public float SGS_StartThrowDelay;

	public int SGS_OuterGrenadeCount;

	public float SGS_OuterGrenadeInnerRadius;

	public float SGS_OuterGrenadeOuterRadius;

	public int SGS_InnerGrenadeCount;

	public float SGS_InnerGrenadeRadius;

	public float SGS_GrenadeRange;

	public float SGS_OuterGrenadeRange;

	public float SGS_InnerGrenadeRange;

	public float SGS_GrenadeDamage;

	public float SGS_GrenadeBaseExplosionDelayTime;

	public float SGS_GrenadeBonusExplosionDelayPerDistance;

	public float SGS_GrenadeMoveToTargetPointDuration;

	public float SGS_GrenadeThrowSweepDuration;

	public float SGS_InnerGrenadeFuseTime;

	public float SGS_StartSlashDelay;

	public float SGS_SlashRadius;

	public float SGS_SlashAngle = 270f;

	public float SGS_SlashChargeDuration;

	public float SGS_SlashPrepareVisualStartDelay = 0.2f;

	public float SGS_SlashTurnSpeed;

	public float SGS_SlashTrackDuration;

	public float SGS_SlashPrepareVisualBlurDuration = 0.08f;

	public float SGS_SlashPrepareVisualBlurRatio = 0.35f;

	public float SGS_SlashAttackVisualBlurDuration = 0.08f;

	public float SGS_SlashAttackVisualBlurRatio = 0.6f;

	public float SGS_AfterSlashSpriteHoldDuration = 0.5f;

	public float SGS_SlashDamage;

	public float SGS_SlashKnockback;

	public float SGS_SlashDamageRangeShrink;

	public float SGS_AfterSkillBonusWaitTime;

	private bool SGS_IsSkillFinished;

	private bool SGS_SlashFaceLockActive;

	private bool SGS_PreviousLockFaceDirection;

	private bool SGS_SlashPrepareVisualActive;

	private bool SGS_SlashPrepareVisualBlurring;

	private Vector3 SGS_SlashCurrentDirection;

	[Header("居中散弹+中心十字斩")]
	public int SCC_ThirdWaveTeleportCount;

	public float SCC_ThirdWaveTeleportDistance;

	public float SCC_ThirdWaveShootDelay;

	public float SCC_ThirdWaveInterval;

	public float SCC_ThirdWaveShootCount;

	public float SCC_ThirdWaveShootSectorAngle;

	public float SCC_ThirdWaveBaseAngleScatter;

	public int SCC_ThirdWaveShootThickness;

	public float SCC_ThirdWaveThicknessAngleInterval;

	public float SCC_ThirdWaveBulletSpeed;

	public VariableFloat SCC_BulletLifeTime = new VariableFloat(VariableType.Fixed, 5f, 0f);

	public int SCC_ThirdWaveMuzzleFlashCount = 3;

	public float SCC_ThirdWaveMuzzleFlashSectorAngle;

	public float SCC_ThirdWaveMuzzleFlashDistance = 0.8f;

	public float SCC_ThirdStartFourthDelay;

	public float SCC_FourthWaveWarningDuration;

	public float SCC_FourthWaveWarningFollowPlayerPercent = 0.5f;

	public float SCC_FourthWaveBoxLength;

	public float SCC_FourthWaveBoxWidth;

	public float SCC_FourthWaveBaseAngle;

	public float SCC_FourthWaveBoxDamage;

	public bool SCC_FourthWaveBoxExpandFromCenter;

	public float SCC_FourthWaveSlashLineEffectDuration = 1f;

	public float SCC_FourthWavePreSlashTeleportLeadTime = 0.3f;

	public float SCC_FourthWaveSlashTeleportDistanceRatio = 0.5f;

	public float SCC_FourthWaveTeleportRoomEdgePadding = 0.75f;

	public float SCC_FourthWaveAfterSlashSpriteHoldDuration = 0.5f;

	public float SCC_FourthWaveAfterSlashBlurEndPercent = 0.6f;

	public float SCC_BoxKnockback;

	public float SCC_BulletSpawnHeight;

	public float SCC_AfterSkillBonusWaitTime;

	private int SCC_SkillStage;

	private float SCC_StageTimer;

	private int SCC_ThirdWaveCounter;

	private bool SCC_ThirdWaveShot;

	private float SCC_CurrentThirdDashShootDelay;

	private Vector3 SCC_ThirdWaveCenter;

	private bool SCC_ThirdWaveClockwise;

	private bool SCC_NextThirdWaveClockwise = true;

	private bool SCC_FourthWaveWarningCreated;

	private bool SCC_FourthWaveSlashTeleported;

	private bool SCC_FourthWaveDamageDealt;

	private bool SCC_FourthWaveAfterSlashPoseFinished;

	private bool SCC_FourthWaveFaceLockActive;

	private bool SCC_FourthWavePreviousLockFaceDirection;

	private bool SCC_FourthWaveSlashPoseFaceRight;

	private Vector3 SCC_FourthWaveCenter;

	private readonly List<BoxWarningArea> SCC_FourthWaveWarnings = new List<BoxWarningArea>();

	[Header("波浪圆弧斩")]
	public float SWS_TeleportDistance;

	public float SWS_MinTeleportDistance;

	public float SWS_MaxTeleportDistance;

	public float SWS_TeleportAngleOffset;

	public float SWS_StartDelay;

	public float SWS_MaxAdvanceDistance;

	public float SWS_AdvancePerSlash;

	public float SWS_RectWidth;

	public float SWS_BaseWidth;

	public float SWS_FinalWidth;

	public float SWS_ArcOuterRadius;

	public float SWS_RingWidth;

	public float SWS_FirstSlashDelay;

	public float SWS_BonusDelayPerSlash;

	public float SWS_Damage;

	public float SWS_Knockback;

	public float SWS_DamageRangeShrink;

	public float SWS_TeleportEndRecoverTime = 0.18f;

	public float SWS_GunBladeChargeParticleDelay = 0.15f;

	public float SWS_SlashAttackVisualBlurDuration = 0.16f;

	public float SWS_SlashAttackVisualBlurRatio = 0.6f;

	public float SWS_AfterSkillBonusWaitTime;

	private float SWS_StageTimer;

	private bool SWS_WarningCreated;

	private float SWS_EndDelay;

	private bool SWS_SlashVisualActive;

	private bool SWS_SlashVisualBlurring;

	private bool SWS_SlashAttackVisualActive;

	private bool SWS_SlashFaceLockActive;

	private bool SWS_PreviousLockFaceDirection;

	private Vector3 SWS_SlashCurrentDirection;

	[Header("滑步狙击弹 +矩形射击")]
	public int SSB_RepeatCount = 3;

	public int SSB_DashCountPerWave = 1;

	public float SSB_SideRadius;

	public float SSB_AfterPlayerDistance;

	public float SSB_PlayerMoveOppositeMinAngle = 150f;

	public float SSB_PlayerMoveOppositeMaxAngle = 210f;

	public float SSB_FirstDashTeleportBeforePlayerDistance = -1f;

	public float SSB_SafeDirectionProbeDistance = 7f;

	public float SSB_MinDashTurnAngle = 30f;

	public float SSB_EndPointExtraDashCheckDistance = 1f;

	public float SSB_MinPlayerDistanceAtDashEnd = 3f;

	public float SSB_ClosePlayerBonusDashDistance = 2f;

	public float SSB_DashSpeed;

	public float SSB_BetweenDashDelay;

	public float SSB_DashShootDistanceInterval;

	public float SSB_DashShootIgnoredStartDistance = 2f;

	public float SSB_DashShootDistanceIntervalDecreasePerWave;

	public float SSB_DashShootUnsafeAimOffset = 2.5f;

	public float SSB_DashShootStopBeforeEndDistance = -1f;

	public float SSB_DashShootSEInterval = 0.12f;

	public float SSB_BulletSpeed;

	public VariableFloat SSB_BulletLifeTime = new VariableFloat(VariableType.Fixed, 5f, 0f);

	public float SSB_BulletSpawnHeight;

	public int SSB_FirstWaveBoxCount;

	public int SSB_BonusBoxCountPerWave;

	public float SSB_BoxSectorAngle;

	public float SSB_BoxLength;

	public float SSB_BoxWidth;

	public float SSB_BoxWarningDuration;

	public float SSB_BoxLockDuration;

	public float SSB_BoxSafeGapAngle = 16f;

	public bool SSB_BoxExpandFromCenter;

	public float SSB_BoxDamage;

	public float SSB_BoxKnockback;

	public ShockParam SSB_BoxShotShock = new ShockParam(0.1f, 14f, 0.16f);

	public float SSB_BoxStartDelayAfterDash;

	public float SSB_BetweenWaveDelay;

	public float SSB_AfterSkillBonusWaitTime;

	private bool SSB_IsSkillFinished;

	private int SSB_DashEffectToken;

	private bool SSB_IsBoxAiming;

	private Vector3 SSB_CurrentBoxAimDirection;

	private List<Boss56SkillType> Phase2SummonEliteSkillPool = new List<Boss56SkillType>
	{
		Boss56SkillType.E50BombWave,
		Boss56SkillType.E51CannonWave,
		Boss56SkillType.E53RotateBall,
		Boss56SkillType.E57MissileWave,
		Boss56SkillType.E56MissileChain,
		Boss56SkillType.E55HexAttackCombo,
		Boss56SkillType.E59LaserRoad,
		Boss56SkillType.E52BulletRoadRoller
	};

	private int Phase2SummonEliteSkillCounter;

	private List<Boss56SkillType> Phase2GunBladeSkillPool = new List<Boss56SkillType>
	{
		Boss56SkillType.SThrowGrenades,
		Boss56SkillType.SFastDashShoot,
		Boss56SkillType.SStackDonutSlash,
		Boss56SkillType.SGrenadeRingSlash,
		Boss56SkillType.SToCenterCrossSlash,
		Boss56SkillType.SWaveSlash,
		Boss56SkillType.SDashShoot
	};

	private int Phase2GunBladeSkillCounter;

	private int Phase2MixSkillCycleCounter;

	private readonly List<Boss56Grenade> activeGunBladeGrenades = new List<Boss56Grenade>();

	private readonly List<Boss56Bullet> activeGunBladeBullets = new List<Boss56Bullet>();

	public Entity thisEntity { get; set; }

	public override void SingleInitialCallback()
	{
		myPpt.SAnima = BossBodySpine;
		legacyBodyRenderers = base.Anima.GetComponentsInChildren<SpriteRenderer>(includeInactive: true);
		spineBodyRenderer = base.SAnima.GetComponent<MeshRenderer>();
		BossBodySpine.UpdateTiming = Spine.Unity.UpdateTiming.InLateUpdate;
		spinePistolArm = base.SAnima.Skeleton.FindBone("bone8");
		spinePistolSlot = base.SAnima.Skeleton.FindSlot("枪");
		spinePistolAttachment = (RegionAttachment)base.SAnima.Skeleton.GetAttachment("枪", "枪");
		float f = spinePistolAttachment.Rotation * (MathF.PI / 180f);
		spineMuzzleAxis = new Vector2(Mathf.Cos(f), Mathf.Sin(f));
		Vector2 vector = new Vector2(0f - spineMuzzleAxis.y, spineMuzzleAxis.x);
		spineMuzzleOffset = new Vector2(spinePistolAttachment.X, spinePistolAttachment.Y) + spineMuzzleAxis * (spinePistolAttachment.Width * spinePistolAttachment.ScaleX * 0.47f) + vector * (spinePistolAttachment.Height * spinePistolAttachment.ScaleY * 0.22f);
		legacyMuzzleLocalPose = new Pose(PistolShootTransform.localPosition, PistolShootTransform.localRotation);
		flashSpineRenderer = BossFlashSpine.GetComponent<MeshRenderer>();
		flashSpineMeshFilter = BossFlashSpine.GetComponent<MeshFilter>();
		flashSpineProperties = new MaterialPropertyBlock();
		BossFlashSpine.enabled = false;
		BossFlashSpine.CustomMaterialOverride[BossFlashSpine.skeletonDataAsset.atlasAssets[0].PrimaryMaterial] = BossFlashBlurMaterial;
		flashPistolSlot = BossFlashSpine.Skeleton.FindSlot("枪");
		myPpt.RemoveMRFromArray(flashSpineRenderer);
	}

	public override void EveryInitialCallback()
	{
		Inst = this;
		isTeleportLandingRecoveryActive = false;
		UnitProperty_Dots componentData = GetComponentData<UnitProperty_Dots>();
		componentData.CanTouch = true;
		SetComponentData(componentData);
		unitTimer = 0f;
		TCB_IsHorizontal = true;
		skillEnterTimer = 0f;
		Phase2SummonEliteSkillPool = GeneralTool.ListShuffle(Phase2SummonEliteSkillPool);
		Phase2GunBladeSkillPool = GeneralTool.ListShuffle(Phase2GunBladeSkillPool);
		ExcludePhaseSwitchSpritesFromBossColorControls();
		CacheBossBodySpriteDefaultColors();
		Phase2SummonEliteSkillCounter = 0;
		Phase2GunBladeSkillCounter = 0;
		Phase2MixSkillCycleCounter = 0;
		SCC_NextThirdWaveClockwise = true;
		currentActionType = Boss56ActionType.SummonElite;
		currentSkillActionType = Boss56ActionType.SummonElite;
		phaseSwitchTargetActionType = Boss56ActionType.None;
		summonEliteHpGunBladeSwitchTriggered = false;
		gunBladeHpMixSwitchTriggered = false;
		appliedTestActionType = Boss56ActionType.None;
		appliedTestActionTypeContinueToNextPhase = false;
		stopActionByStageClear = false;
		activeGunBladeGrenades.Clear();
		activeGunBladeBullets.Clear();
		StopSummonToGunBladeStartDelay();
		StopGunBladeToMixStartDelay();
		StopSummonToGunBladePhaseSwitchVisuals(immediate: true);
		StopGunBladeToMixPhaseSwitchVisuals();
		RestoreSummonToGunBladePlayerProtection();
		summonToGunBladeRoutine = null;
		isSummonToGunBladePhaseSwitchRunning = false;
		summonToGunBladeColorTween?.Kill();
		summonToGunBladeColorTween = null;
		ResetEliteMarkPhaseSwitchVisuals();
		SetSummonToGunBladeShadowAlpha(0f);
		if (SummonToGunBladeShadowSprite != null)
		{
			SummonToGunBladeShadowSprite.enabled = false;
		}
		base.SAnima.AnimationState.ClearTrack(0);
		base.SAnima.Skeleton.SetToSetupPose();
		SetSpineBodyBrightness(1f);
		BossEnterState(Boss56State.BornIdle);
		TBM_IsClockWise = UnityEngine.Random.Range(0f, 1f) <= 0.5f;
		castSkillStopMotionTimer = 0f;
		ResetDashEffect();
		isPhase2 = true;
	}

	private void OnEnable()
	{
		EventMgr.EndlessStageClear = (Action)Delegate.Combine(EventMgr.EndlessStageClear, new Action(OnEndlessStageClear));
		BossBodySpine.UpdateWorld += ApplySpinePistolAim;
		BossBodySpine.UpdateComplete += SyncSpinePistolMuzzle;
	}

	protected override void BossDeadStay()
	{
		ForceStopCurrentGunBladeSkill();
		ForceRecyclePhase2SummonElites();
		base.BossDeadStay();
	}

	private void OnDisable()
	{
		EventMgr.EndlessStageClear = (Action)Delegate.Remove(EventMgr.EndlessStageClear, new Action(OnEndlessStageClear));
		BossBodySpine.UpdateWorld -= ApplySpinePistolAim;
		BossBodySpine.UpdateComplete -= SyncSpinePistolMuzzle;
		ForceStopCurrentGunBladeSkill();
		StopSummonToGunBladeStartDelay();
		StopGunBladeToMixStartDelay();
		StopSummonToGunBladePhaseSwitchVisuals(immediate: true);
		StopGunBladeToMixPhaseSwitchVisuals();
		RestoreSummonToGunBladePlayerProtection();
		isSummonToGunBladePhaseSwitchRunning = false;
		EndTeleportLandingRecovery();
		DestroySummonToGunBladeCameraAnchor();
		eliteMarkSpriteAlphaTween?.Kill();
		eliteMarkSpriteAlphaTween = null;
		ForceRecyclePhase2SummonElites();
	}

	private void OnEndlessStageClear()
	{
		stopActionByStageClear = true;
		StopSummonToGunBladeStartDelay();
		StopGunBladeToMixStartDelay();
		ForceStopCurrentGunBladeSkill();
		ForceRecyclePhase2SummonElites();
	}

	public override void Update()
	{
		base.Update();
		if (isTeleportLandingRecoveryActive && Time.time >= teleportLandingRecoveryEndTime)
		{
			EndTeleportLandingRecovery();
		}
		if (Input.GetKeyDown(KeyCode.B))
		{
			PlayAnimation(TestActions);
		}
		if (Input.GetKeyDown(KeyCode.N))
		{
			SelfTeleport(LevelMgr.Inst.CurrentRoomCtrller.CenterPoint + UnityEngine.Random.insideUnitSphere.IgnoreZ().normalized * 4f, "Idle_NoWeapon");
		}
		if (DashingRemainTimer > 0f)
		{
			DashingRemainTimer -= Time.deltaTime;
		}
		if (!DisableBossAction && !stopActionByStageClear)
		{
			UpdateTestActionTypeState();
			UpdateBossState();
			TTM_UpdateShootEffect(Time.deltaTime);
		}
	}

	private void LateUpdate()
	{
		if ((bool)spineBodyRenderer && spineBodyRenderer.forceRenderingOff)
		{
			UpdateLegacyPistolAim();
		}
		if (!flashSpineRenderer || !flashSpineRenderer.enabled)
		{
			return;
		}
		float num = flashBlurAmount * 3f;
		flashSpineProperties.SetColor(GameConstManaged.shaderColorIndex, myPpt.BaseColor);
		flashSpineProperties.SetVector(BlurOrigin, BossFlashSpine.transform.position);
		flashSpineProperties.SetFloat(BlurDistance, num);
		flashSpineRenderer.SetPropertyBlock(flashSpineProperties);
		if (num <= 0f || flashBlurDirection == Vector3.zero)
		{
			return;
		}
		Matrix4x4 localToWorldMatrix = BossFlashSpine.transform.localToWorldMatrix;
		for (int i = 0; i < flashTrailMatrices.Length; i++)
		{
			Vector3 vector = flashBlurDirection * (num * (float)(i + 1) / (float)(flashTrailMatrices.Length + 1));
			Matrix4x4 matrix4x = localToWorldMatrix;
			matrix4x.m03 -= vector.x;
			matrix4x.m13 -= vector.y;
			flashTrailMatrices[i] = matrix4x;
		}
		RenderParams renderParams = new RenderParams(BossFlashBlurMaterial);
		renderParams.matProps = flashSpineProperties;
		renderParams.layer = BossFlashSpine.gameObject.layer;
		renderParams.renderingLayerMask = flashSpineRenderer.renderingLayerMask;
		renderParams.lightProbeUsage = flashSpineRenderer.lightProbeUsage;
		renderParams.receiveShadows = flashSpineRenderer.receiveShadows;
		renderParams.shadowCastingMode = ShadowCastingMode.Off;
		RenderParams rparams = renderParams;
		Mesh sharedMesh = flashSpineMeshFilter.sharedMesh;
		if (SystemInfo.supportsInstancing)
		{
			Graphics.RenderMeshInstanced(in rparams, sharedMesh, 0, flashTrailMatrices);
			return;
		}
		Matrix4x4[] array = flashTrailMatrices;
		foreach (Matrix4x4 objectToWorld in array)
		{
			Graphics.RenderMesh(in rparams, sharedMesh, 0, objectToWorld, null);
		}
	}

	private void UpdateLegacyPistolAim()
	{
		if (!(ArmLUTransform == null) && TryGetCurrentPistolArmAimDirection(out var direction))
		{
			Transform parent = ArmLUTransform.parent;
			Vector3 vector = ((parent != null) ? parent.InverseTransformDirection(direction) : direction);
			float num = Mathf.Atan2(vector.y, vector.x) * 57.29578f;
			float num2 = Mathf.Max(0f, SDS_ArmAimMaxAngle);
			float target = num + 70f;
			float z = 90f + Mathf.Clamp(Mathf.DeltaAngle(90f, target), 0f - num2, num2);
			ArmLUTransform.localRotation = Quaternion.Euler(0f, 0f, z);
		}
	}

	private void ApplySpinePistolAim(ISkeletonAnimation _)
	{
		if (currentAnimationAction == AnimationActions.PistalShoot && spinePistolSlot != null && !spineBodyRenderer.forceRenderingOff && spinePistolSlot.Attachment == spinePistolAttachment && TryGetCurrentPistolArmAimDirection(out var direction))
		{
			Vector2 vector = BossBodySpine.transform.InverseTransformVector(direction);
			Vector2 spinePistolBarrelAxis = GetSpinePistolBarrelAxis(spinePistolSlot.Bone);
			spinePistolArm.Parent.GetWorldToLocalMatrix(out var ia, out var ib, out var ic, out var id);
			Vector2 to = new Vector2(ia * vector.x + ib * vector.y, ic * vector.x + id * vector.y);
			Vector2 from = new Vector2(ia * spinePistolBarrelAxis.x + ib * spinePistolBarrelAxis.y, ic * spinePistolBarrelAxis.x + id * spinePistolBarrelAxis.y);
			float num = Mathf.Max(0f, SDS_ArmAimMaxAngle);
			spinePistolAnimationRotation = spinePistolArm.Rotation;
			spinePistolArm.Rotation += Mathf.Clamp(Vector2.SignedAngle(from, to), 0f - num, num);
		}
	}

	private void SyncSpinePistolMuzzle(ISkeletonAnimation _)
	{
		float? num = spinePistolAnimationRotation;
		if (num.HasValue)
		{
			float valueOrDefault = num.GetValueOrDefault();
			spinePistolArm.Rotation = valueOrDefault;
			spinePistolAnimationRotation = null;
		}
		if (spinePistolSlot != null && !spineBodyRenderer.forceRenderingOff && spinePistolSlot.Attachment == spinePistolAttachment)
		{
			GetSpinePistolMuzzleWorldPose(spinePistolSlot.Bone, BossBodySpine.transform, out var position, out var direction);
			PistolShootTransform.SetPositionAndRotation(position, Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * 57.29578f));
		}
	}

	private Vector2 GetSpinePistolBarrelAxis(Bone gun)
	{
		return new Vector2(gun.A * spineMuzzleAxis.x + gun.B * spineMuzzleAxis.y, gun.C * spineMuzzleAxis.x + gun.D * spineMuzzleAxis.y);
	}

	private void GetSpinePistolMuzzleWorldPose(Bone gun, Transform spineTransform, out Vector3 position, out Vector3 direction)
	{
		position = spineTransform.TransformPoint(gun.GetSkeletonSpacePosition(spineMuzzleOffset));
		direction = GetSafeDirection(spineTransform.TransformVector(GetSpinePistolBarrelAxis(gun)));
	}

	private bool TryGetSpinePistolMuzzlePose(out Vector3 position, out Vector3 direction)
	{
		position = default(Vector3);
		direction = default(Vector3);
		if (spineBodyRenderer.forceRenderingOff)
		{
			return false;
		}
		if (flashSpineRenderer.enabled && flashPistolSlot.Attachment == spinePistolAttachment)
		{
			GetSpinePistolMuzzleWorldPose(flashPistolSlot.Bone, BossFlashSpine.transform, out position, out direction);
			return true;
		}
		BossBodySpine.Update(0f);
		if (spinePistolSlot.Attachment != spinePistolAttachment)
		{
			return false;
		}
		GetSpinePistolMuzzleWorldPose(spinePistolSlot.Bone, BossBodySpine.transform, out position, out direction);
		return true;
	}

	private bool TryGetCurrentPistolArmAimDirection(out Vector3 direction)
	{
		if (currentSkill == Boss56SkillType.SFastDashShoot && SDS_SkillStage >= 1)
		{
			return SDS_TryGetCurrentSecondWaveAimDirection(out direction);
		}
		if (currentSkill == Boss56SkillType.SDashShoot && SSB_IsBoxAiming && SSB_CurrentBoxAimDirection.sqrMagnitude > 0.0001f)
		{
			direction = SSB_CurrentBoxAimDirection.normalized;
			return true;
		}
		direction = Vector3.zero;
		return false;
	}

	private void UpdateTestActionTypeState()
	{
		if (TestActionType == Boss56ActionType.None)
		{
			appliedTestActionType = Boss56ActionType.None;
			appliedTestActionTypeContinueToNextPhase = false;
			isTestingSummonToGunBladeSwitch = false;
			isWaitingTestSwitchPhaseReplay = false;
			return;
		}
		if (TestActionTypeContinueToNextPhase)
		{
			if (appliedTestActionType != TestActionType || !appliedTestActionTypeContinueToNextPhase)
			{
				StartContinueToNextPhaseTestAction(TestActionType);
			}
			return;
		}
		appliedTestActionType = TestActionType;
		appliedTestActionTypeContinueToNextPhase = false;
		if (TestActionType != Boss56ActionType.SwitchPhase_SummonToGunBlade)
		{
			isTestingSummonToGunBladeSwitch = false;
			isWaitingTestSwitchPhaseReplay = false;
		}
		else if (summonToGunBladeRoutine == null && !isWaitingTestSwitchPhaseReplay)
		{
			StartTestSummonToGunBladeSwitch();
		}
	}

	private void StartContinueToNextPhaseTestAction(Boss56ActionType testActionType)
	{
		appliedTestActionType = testActionType;
		appliedTestActionTypeContinueToNextPhase = true;
		isWaitingTestSwitchPhaseReplay = false;
		switch (testActionType)
		{
		case Boss56ActionType.SummonElite:
		case Boss56ActionType.GunBlade:
		case Boss56ActionType.Mix:
			StartTestBattleAction(testActionType);
			break;
		case Boss56ActionType.SwitchPhase_SummonToGunBlade:
			StartTestSummonToGunBladeSwitch(loopAfterComplete: false);
			break;
		case Boss56ActionType.SwitchPhase_GunBladeToMix:
			StartTestGunBladeToMixSwitch();
			break;
		default:
			throw new ArgumentOutOfRangeException("testActionType", testActionType, null);
		case Boss56ActionType.None:
			break;
		}
	}

	private void StartTestBattleAction(Boss56ActionType actionType)
	{
		StopSummonToGunBladeStartDelay();
		StopGunBladeToMixStartDelay();
		isTestingSummonToGunBladeSwitch = false;
		phaseSwitchTargetActionType = Boss56ActionType.None;
		currentActionType = actionType;
		currentSkillActionType = ((actionType == Boss56ActionType.Mix) ? Boss56ActionType.SummonElite : actionType);
		currentSkill = Boss56SkillType.None;
		skillTimer = 0f;
		skillEnterTimer = 0f;
		ResetTestActionPhaseCounters(actionType);
		BossEnterState(Boss56State.Battle);
		MoveEnterState(Boss56MoveState.Idle);
	}

	private void StartTestGunBladeToMixSwitch()
	{
		StopSummonToGunBladeStartDelay();
		isTestingSummonToGunBladeSwitch = false;
		ResetTestActionPhaseCounters(Boss56ActionType.Mix);
		StartGunBladeToMixPhaseSwitch();
	}

	private void ResetTestActionPhaseCounters(Boss56ActionType actionType)
	{
		switch (actionType)
		{
		case Boss56ActionType.SummonElite:
			Phase2SummonEliteSkillCounter = 0;
			summonEliteHpGunBladeSwitchTriggered = false;
			break;
		case Boss56ActionType.GunBlade:
			Phase2GunBladeSkillCounter = 0;
			gunBladeHpMixSwitchTriggered = false;
			break;
		case Boss56ActionType.Mix:
			Phase2MixSkillCycleCounter = 0;
			break;
		default:
			throw new ArgumentOutOfRangeException("actionType", actionType, null);
		case Boss56ActionType.None:
		case Boss56ActionType.SwitchPhase_SummonToGunBlade:
		case Boss56ActionType.SwitchPhase_GunBladeToMix:
			break;
		}
	}

	private void CacheBossBodySpriteDefaultColors()
	{
		bossBodySpriteDefaultColors.Clear();
		if (BossBodySprites == null)
		{
			return;
		}
		foreach (SpriteRenderer bossBodySprite in BossBodySprites)
		{
			bossBodySpriteDefaultColors.Add((bossBodySprite == null) ? Color.white : bossBodySprite.color);
		}
	}

	private void ExcludePhaseSwitchSpritesFromBossColorControls()
	{
		ExcludeSpriteFromBossColorControls(SummonToGunBladeShadowSprite);
		ExcludeSpriteFromBossColorControls(EliteMarkSprite);
	}

	private void ExcludeSpriteFromBossColorControls(SpriteRenderer sprite)
	{
		if (!(sprite == null))
		{
			myPpt?.RemoveSRFromArray(sprite);
			BossBodySprites?.RemoveAll((SpriteRenderer bodySprite) => bodySprite == sprite);
		}
	}

	private void HideAllGears()
	{
		LHandBladeTransform.gameObject.SetActive(value: false);
		LHandPistolTransform.gameObject.SetActive(value: false);
		RHandBladeTransform.gameObject.SetActive(value: false);
		RHandControllerTransform.gameObject.SetActive(value: false);
		ScabbardBladeTransform.gameObject.SetActive(value: true);
		BeltControllerTransform.gameObject.SetActive(value: true);
	}

	private void UpdateTargetGear(CommanderGears targetGear, bool isVisible)
	{
		switch (targetGear)
		{
		case CommanderGears.ScabbardBlade:
			ScabbardBladeTransform.gameObject.SetActive(isVisible);
			break;
		case CommanderGears.LHandBlade:
			LHandBladeTransform.gameObject.SetActive(isVisible);
			break;
		case CommanderGears.LHandPistol:
			LHandPistolTransform.gameObject.SetActive(isVisible);
			break;
		case CommanderGears.RHandBlade:
			RHandBladeTransform.gameObject.SetActive(isVisible);
			break;
		case CommanderGears.Controller:
			BeltControllerTransform.gameObject.SetActive(value: true);
			RHandControllerTransform.gameObject.SetActive(value: false);
			break;
		default:
			throw new ArgumentOutOfRangeException("targetGear", targetGear, null);
		case CommanderGears.None:
			break;
		}
	}

	private void PlayAnimation(AnimationActions targetAnima)
	{
		currentAnimationAction = targetAnima;
		HideAllGears();
		var (text, text2, loop) = GetAnimationPlayback(targetAnima);
		if (text == null)
		{
			return;
		}
		base.Anima.Play(text, 0, 0f);
		if (targetAnima == AnimationActions.WalkWithWeapon || targetAnima == AnimationActions.PistalShoot || targetAnima == AnimationActions.IdleWithWeapon)
		{
			UpdateTargetGear(CommanderGears.RHandBlade, isVisible: true);
			UpdateTargetGear(CommanderGears.LHandPistol, isVisible: true);
		}
		bool flag = TestUseLegacyAnimator || text2 == null;
		SpriteRenderer[] array = legacyBodyRenderers;
		for (int i = 0; i < array.Length; i++)
		{
			array[i].forceRenderingOff = !flag;
		}
		spineBodyRenderer.forceRenderingOff = flag;
		if (flag)
		{
			PistolShootTransform.SetLocalPositionAndRotation(legacyMuzzleLocalPose.position, legacyMuzzleLocalPose.rotation);
		}
		Spine.AnimationState animationState = base.SAnima.AnimationState;
		if (text2 == null)
		{
			animationState.ClearTrack(0);
			return;
		}
		TrackEntry trackEntry = animationState.SetAnimation(0, text2, loop);
		if (targetAnima == AnimationActions.UseRemote || targetAnima == AnimationActions.BladeCommand)
		{
			animationState.AddAnimation(0, "Idle_NoWeapon", loop: true, trackEntry.AnimationEnd);
		}
	}

	private void PlayAnimationIfChanged(AnimationActions targetAnima)
	{
		if (currentAnimationAction != targetAnima || !IsAnimatorInOrEnteringState(targetAnima))
		{
			PlayAnimation(targetAnima);
		}
	}

	private bool IsAnimatorInOrEnteringState(AnimationActions targetAnima)
	{
		string item = GetAnimationPlayback(targetAnima).animatorState;
		if (string.IsNullOrEmpty(item))
		{
			return false;
		}
		if (base.Anima.GetCurrentAnimatorStateInfo(0).IsName(item))
		{
			return true;
		}
		if (base.Anima.IsInTransition(0))
		{
			return base.Anima.GetNextAnimatorStateInfo(0).IsName(item);
		}
		return false;
	}

	private static (string animatorState, string spineAnimation, bool loop) GetAnimationPlayback(AnimationActions targetAnima)
	{
		return targetAnima switch
		{
			AnimationActions.WalkNoWeapon => (animatorState: "Walk_NoBlade", spineAnimation: "Walk_NoWeapon", loop: true), 
			AnimationActions.WalkWithWeapon => (animatorState: "Walk", spineAnimation: "Walk_WithBlade", loop: true), 
			AnimationActions.UseRemote => (animatorState: "UseRemote", spineAnimation: "UseRemote", loop: false), 
			AnimationActions.BladeCommand => (animatorState: "BladeCMD", spineAnimation: "BladeCMD", loop: false), 
			AnimationActions.PistalShoot => (animatorState: "PistalShoot", spineAnimation: "PistalShoot", loop: false), 
			AnimationActions.ThrowGrenade => (animatorState: "ThrowGrenade", spineAnimation: "ThrowGrenade", loop: false), 
			AnimationActions.IdleNoWeapon => (animatorState: "Idle_NoWeapon", spineAnimation: "Idle_NoWeapon", loop: true), 
			AnimationActions.IdleWithWeapon => (animatorState: "Idle_WithBlade", spineAnimation: "Idle_WithBlade", loop: true), 
			_ => (animatorState: null, spineAnimation: null, loop: false), 
		};
	}

	public override void AnimaAction(string animaName)
	{
		if (!(animaName == "RemoteSingnal"))
		{
			if (animaName == "CommandShockWave")
			{
				PlayBoss56CommandShockWaveSE();
			}
		}
		else
		{
			PlayBoss56RemoteSingnalSE();
			StartGunBladeToMixPhaseSwitchRecoverVisualsByRemoteEvent();
		}
	}

	private void UpdateBossState()
	{
		switch (bossState)
		{
		case Boss56State.BornIdle:
			unitTimer += Time.deltaTime;
			if (unitTimer >= 1.5f)
			{
				BossEnterState(Boss56State.Battle);
			}
			break;
		case Boss56State.Battle:
			UpdateMoveState();
			UpdateFaceDirection();
			UpdateSkillState();
			UpdateBossP2SkillState();
			break;
		case Boss56State.PhaseSwitch:
			if (IsSummonToGunBladePhaseSwitch() || isTestingSummonToGunBladeSwitch)
			{
				break;
			}
			unitTimer += Time.deltaTime;
			if (unitTimer >= GetGunBladeToMixPhaseSwitchDuration())
			{
				bool num = phaseSwitchTargetActionType == Boss56ActionType.Mix;
				currentActionType = phaseSwitchTargetActionType;
				phaseSwitchTargetActionType = Boss56ActionType.None;
				if (num)
				{
					StopGunBladeToMixPhaseSwitchVisuals();
				}
				BossEnterState(Boss56State.Battle);
				if (num)
				{
					skillEnterTimer = Mathf.Max(skillEnterTimer, Phase2SkillComboBaseCastInterval);
				}
			}
			break;
		}
	}

	private void CastTargetSkill(Boss56SkillType targetSkill)
	{
		currentSkill = targetSkill;
		castSkillStopMotionTimer = 0f;
		switch (targetSkill)
		{
		case Boss56SkillType.E51CannonWave:
			TCB_ShootTimer = 0f - TCB_FirstCallWaitTime;
			TCB_WaveCount = 0;
			TCB_ShootCount = 0;
			TCB_FinalWaveEndTimer = 0f;
			TCB_DroneDir = ((UnityEngine.Random.Range(0f, 1f) <= 0.5f) ? 1 : (-1));
			TCB_NewWaveChaseTimer = TCB_NewWaveBonusWaitTime;
			TCB_NewWaveFirstDrone = null;
			TCB_DroneList.Clear();
			castSkillStopMotionTimer = TCB_CastSkillStopMotionTime;
			PlayAnimation(AnimationActions.BladeCommand);
			ChargeParticle.Play();
			break;
		case Boss56SkillType.E53RotateBall:
			TWR_DroneList.Clear();
			TWR_SkillStage = 0;
			TWR_ShootTimer = 0f;
			SelfTeleport(Tool2D.GetNavMeshPointIngoreZ(LevelMgr.Inst.CurrentRoomCtrller.CenterPoint), "Idle_NoWeapon");
			castSkillStopMotionTimer = TWR_CastSkillStopMotionTime;
			PlayAnimation(AnimationActions.UseRemote);
			break;
		case Boss56SkillType.E50BombWave:
			TPB_IsCannonSpawn = false;
			TPB_DroneList.Clear();
			castSkillStopMotionTimer = TPB_CastSkillStopMotionTime;
			PlayAnimation(AnimationActions.BladeCommand);
			ChargeParticle.Play();
			break;
		case Boss56SkillType.E57MissileWave:
			TTM_HMechList.Clear();
			TTM_CWShootTimer = TTM_CWShootInterval;
			TTM_CWDataList.Clear();
			TTM_CWMachShootTimer = TTM_CWMachShootVisualEffectInterval;
			TTM_CWSwitchSideTimer = 0f;
			TTM_CWIsShootFromLeftSide = UnityEngine.Random.Range(0f, 1f) <= 0.5f;
			castSkillStopMotionTimer = TTM_CastSkillStopMotionTime;
			PlayAnimation(AnimationActions.BladeCommand);
			ChargeParticle.Play();
			SelfTeleport(Tool2D.GetNavMeshPointIngoreZ(LevelMgr.Inst.CurrentRoomCtrller.CenterPoint) + new Vector3(0f, TTM_HMechSpawnBaseDistanceToCenter / 2f, 0f), "Idle_NoWeapon");
			break;
		case Boss56SkillType.E56MissileChain:
			TDC_CurrentWave = 0;
			TDC_ShootTimer = 0f - TDC_FistWaveStartTime;
			TDC_DogList.Clear();
			castSkillStopMotionTimer = TDC_CastSkillStopMotionTime;
			PlayAnimation(AnimationActions.BladeCommand);
			ChargeParticle.Play();
			break;
		case Boss56SkillType.E55HexAttackCombo:
			THC_SpawnWaveTimer = 0f;
			THC_Phase = E55Phase.FirstWave;
			THC_PrewarmStep = 0;
			THC_BaseAngle = 0f;
			THC_DroneList.Clear();
			castSkillStopMotionTimer = THC_CastSkillStopMotionTime;
			PlayAnimation(AnimationActions.UseRemote);
			break;
		case Boss56SkillType.E59LaserRoad:
			TLR_CurrentWaveCount = 0;
			TLR_IsStartFromLeft = LevelMgr.Inst.CurrentRoomCtrller.CenterPoint.x >= PlayerMgr.Inst.PlayerPoint.x;
			TLR_WaveTimer = 0f;
			TLR_TargetTower = null;
			SelfTeleport(Tool2D.GetNavMeshPointIngoreZ(LevelMgr.Inst.CurrentRoomCtrller.CenterPoint - new Vector3(0f, 2f, 0f)), "Idle_NoWeapon");
			castSkillStopMotionTimer = TLR_CastSkillStopMotionTime;
			PlayAnimation(AnimationActions.UseRemote);
			break;
		case Boss56SkillType.E58ThunderEnchantment:
			TBM_ShooTimer = 0f;
			TBM_IsPillarSpawn = false;
			TBM_Mach = null;
			TBM_ThunderBallShootCounter = 0;
			TBM_ThunderBallCurrentAngle = 0f;
			TBM_IsReadyToEnd = false;
			SelfTeleport(Tool2D.GetNavMeshPointIngoreZ(LevelMgr.Inst.CurrentRoomCtrller.CenterPoint - new Vector3(0f, 2f, 0f)), "Idle_NoWeapon");
			castSkillStopMotionTimer = TBM_CastSkillStopMotionTime;
			PlayAnimation(AnimationActions.UseRemote);
			break;
		case Boss56SkillType.E52BulletRoadRoller:
			TRR_UseSideAttack = false;
			TRR_ShootTimer = 0f;
			TRR_CurrentWaveCount = 0;
			TRR_MachList.Clear();
			TRR_SSIsEvenShoot = true;
			castSkillStopMotionTimer = TRR_CastSkillStopMotionTime;
			PlayAnimation(AnimationActions.BladeCommand);
			ChargeParticle.Play();
			break;
		case Boss56SkillType.SThrowGrenades:
		{
			skillTimer = 0f;
			STG_IsGrenadeInitialized = false;
			Vector3 vector = ((PlayerMgr.Inst.PlayerCtrller.CurrentMotion == Vector3.zero) ? Tool2D.GetDir(UnityEngine.Random.Range(0f, 360f)) : (-PlayerMgr.Inst.PlayerCtrller.CurrentMotion.normalized));
			Vector3 startPoint = PlayerMgr.Inst.PlayerPoint + vector * STG_FlashToPlayerDistance;
			SelfTeleport(Tool2D.GetNavMeshPointIngoreZ(startPoint), "Idle_NoWeapon");
			StartCoroutine(STG_PlayThrowGrenadeAfterFlashEffect(DashingRemainTimer));
			break;
		}
		case Boss56SkillType.SSlashStabSlash:
			skillTimer = 0f;
			SDL_SkillStage = 0;
			SDL_StageTimer = 0f;
			SDL_FSDir = GetSafeDirection(base.transform.position - PlayerMgr.Inst.PlayerPoint);
			SDL_FSOrigin = Tool2D.GetNavMeshPointIngoreZ(PlayerMgr.Inst.PlayerPoint + SDL_FSDir * SDL_FSToPlayerDistance);
			SDL_FSDir = GetSafeDirection(PlayerMgr.Inst.PlayerPoint - SDL_FSOrigin);
			SDL_FSWarningDelay = SelfTeleport(SDL_FSOrigin, "Idle_NoWeapon") + SDL_StartFSDelay;
			break;
		case Boss56SkillType.SFastDashShoot:
			skillTimer = 0f;
			SDS_SkillStage = 0;
			SDS_FirstWaveCounter = 0;
			SDS_SecondWaveCounter = 0;
			SDS_SecondWaveTimer = 0f;
			SDS_SecondWaveFinishTimer = -1f;
			SDS_SecondWaveActiveShots.Clear();
			SDS_LastSecondWaveShot = null;
			SDS_FirstWaveStartFromLeft = UnityEngine.Random.Range(0f, 1f) <= 0.5f;
			ResetBossPistolChargeParticleOnce();
			PlayAnimation(AnimationActions.PistalShoot);
			SDS_StartFirstWaveDashShoot();
			break;
		case Boss56SkillType.SStackDonutSlash:
			skillTimer = 0f;
			SCS_FirstWaveWarningFinished = false;
			SCS_SecondWaveFinished = false;
			SCS_SecondWaveFaceLockActive = false;
			SCS_StartStackDonutSlash();
			break;
		case Boss56SkillType.SGrenadeRingSlash:
			skillTimer = 0f;
			SGS_IsSkillFinished = false;
			SGS_SlashPrepareVisualActive = false;
			SGS_SlashPrepareVisualBlurring = false;
			SGS_SlashCurrentDirection = Vector3.zero;
			SGS_ReleaseSlashFaceLock();
			SGS_StartGrenadeRingSlash();
			break;
		case Boss56SkillType.SToCenterCrossSlash:
			skillTimer = 0f;
			SCC_StartToCenterCrossSlash();
			break;
		case Boss56SkillType.SWaveSlash:
			SWS_StartWaveSlash();
			break;
		case Boss56SkillType.SDashShoot:
			SSB_StartDashShoot();
			break;
		default:
			throw new ArgumentOutOfRangeException("targetSkill", targetSkill, null);
		case Boss56SkillType.None:
			break;
		}
		MoveEnterState(Boss56MoveState.SkillMotion);
	}

	private float SelfTeleport(Vector3 targetPoint, string targetPose, bool useExactPose = false, bool flashPoseFacePlayer = false, string exactEndPose = null, float endSpriteHoldDuration = 0f, bool lockFacingDuringEndSpriteHold = false, bool updateAnimationAfterEndSpriteHold = false, float endSpriteHoldBlurEndPercent = 0f, Action endSpriteHoldCompleteCallback = null, bool updateFaceToPlayerOnLanding = true, float dashEndRecoverTimeOverride = -1f)
	{
		PlayBoss56FlashStepSE();
		SetBossBodyAlphaForDash(FlashDashBodyAlpha);
		Vector3 startPoint = base.transform.position.IgnoreZ();
		Vector3 playerPointIgnoreZ = PlayerMgr.Inst.PlayerPointIgnoreZ;
		string pose = (useExactPose ? targetPose : GetSelfTeleportStartPose(targetPose));
		string endDashPose = ((exactEndPose != null) ? exactEndPose : (useExactPose ? targetPose : GetSelfTeleportEndPose(targetPose, startPoint, targetPoint.IgnoreZ(), playerPointIgnoreZ)));
		float num = Tool2D.IgnoreZDistance(base.transform.position, targetPoint);
		float dashSpeedRatio = 1f;
		bool flag = DashingRemainTimer > 0f;
		if (num < SpeedUpStartDistance)
		{
			dashSpeedRatio *= num / SpeedUpStartDistance;
		}
		float b = ((dashEndRecoverTimeOverride >= 0f) ? dashEndRecoverTimeOverride : DashEndRecoverTime);
		b = Mathf.Max(0f, b);
		PlayFlashPose(pose);
		SyncFlashSpineFacingForTeleport(flashPoseFacePlayer);
		Vector3 normalized = (targetPoint - base.transform.position).IgnoreZ().normalized;
		SetFlashBlurDirection(normalized);
		float value = ((endSpriteHoldBlurEndPercent > 1f) ? (endSpriteHoldBlurEndPercent * 0.01f) : endSpriteHoldBlurEndPercent);
		value = Mathf.Clamp01(value);
		float b2 = FlashDashStartAt + b;
		if (endSpriteHoldDuration > 0f && value > 0f)
		{
			float num2 = Mathf.Max(SpeedUpMinRatio, dashSpeedRatio);
			b2 = (flag ? 0f : (FlashDashStartAt * num2)) + b * num2 + endSpriteHoldDuration * value;
		}
		int dashEffectToken = ++selfTeleportDashEffectToken;
		selfTeleportDashEffectTween?.Kill();
		selfTeleportDashEffectTween = DOVirtual.Float((DashingRemainTimer > 0f) ? 0.5f : 0f, 1f, Mathf.Max(0.0001f, b2), delegate(float t)
		{
			if (dashEffectToken == selfTeleportDashEffectToken)
			{
				SyncFlashSpineFacingForTeleport(flashPoseFacePlayer);
				float num3 = DashBlurEffectCurve.Evaluate(t);
				SetFlashBlurStrength(num3 * DashMaxBlurPower * Mathf.Max(0.4f, dashSpeedRatio), num3 * DashMaxSpeedLinePower);
			}
		}).SetEase(Ease.Linear).OnComplete(delegate
		{
			if (dashEffectToken == selfTeleportDashEffectToken)
			{
				SetFlashBlurStrength(0f, 0f);
				selfTeleportDashEffectTween = null;
			}
		});
		dashSpeedRatio = Mathf.Max(SpeedUpMinRatio, dashSpeedRatio);
		StartCoroutine(FlashDash(targetPoint, dashSpeedRatio, normalized, endDashPose, flashPoseFacePlayer, endSpriteHoldDuration, lockFacingDuringEndSpriteHold, updateAnimationAfterEndSpriteHold, value, endSpriteHoldCompleteCallback, updateFaceToPlayerOnLanding, b));
		DashingRemainTimer = (FlashDashStartAt + b) * dashSpeedRatio;
		if (!flag)
		{
			return FlashDashStartAt * dashSpeedRatio;
		}
		return 0f;
	}

	private string GetSelfTeleportStartPose(string defaultPose)
	{
		if (defaultPose == "PistalShoot")
		{
			return defaultPose;
		}
		if (GetCurrentTeleportActionType() != Boss56ActionType.GunBlade)
		{
			return defaultPose;
		}
		return "Idle_WithWeaponForward";
	}

	private string GetSelfTeleportEndPose(string defaultPose, Vector3 startPoint, Vector3 targetPoint, Vector3 lockedPlayerPoint)
	{
		if (defaultPose == "PistalShoot")
		{
			return defaultPose;
		}
		if (GetCurrentTeleportActionType() != Boss56ActionType.GunBlade)
		{
			return defaultPose;
		}
		if (!IsSameHorizontalSideOfPlayer(startPoint, targetPoint, lockedPlayerPoint))
		{
			return "Idle_WithWeaponBackward";
		}
		return "Idle_WithWeaponForward";
	}

	private bool IsSameHorizontalSideOfPlayer(Vector3 startPoint, Vector3 targetPoint, Vector3 playerPoint)
	{
		float f = startPoint.x - playerPoint.x;
		float f2 = targetPoint.x - playerPoint.x;
		if (Mathf.Abs(f) <= 0.001f || Mathf.Abs(f2) <= 0.001f)
		{
			return true;
		}
		return Mathf.Sign(f) == Mathf.Sign(f2);
	}

	private void SetBossBodyAlphaForDash(float alpha)
	{
		base.SAnima.Skeleton.A = alpha;
		if (BossBodySprites != null)
		{
			foreach (SpriteRenderer bossBodySprite in BossBodySprites)
			{
				if (bossBodySprite != null)
				{
					bossBodySprite.material.SetFloat(Alpha, alpha);
				}
			}
		}
		HideRightHandBladeLightForDash();
	}

	private void HideRightHandBladeLightForDash()
	{
		if (!(RightHandBladeSprite == null) && !rightHandBladeSpriteHiddenByDashEffect)
		{
			rightHandBladeSpriteEnabledBeforeDashEffect = RightHandBladeSprite.enabled;
			rightHandBladeSpriteHiddenByDashEffect = true;
			RightHandBladeSprite.enabled = false;
		}
	}

	private void RestoreRightHandBladeLightAfterDash()
	{
		if (!(RightHandBladeSprite == null) && rightHandBladeSpriteHiddenByDashEffect)
		{
			RightHandBladeSprite.enabled = rightHandBladeSpriteEnabledBeforeDashEffect;
			rightHandBladeSpriteHiddenByDashEffect = false;
		}
	}

	private void StopSelfTeleportDashEffectTween()
	{
		selfTeleportDashEffectToken++;
		selfTeleportDashEffectTween?.Kill();
		selfTeleportDashEffectTween = null;
	}

	private void ResetDashEffect()
	{
		StopSelfTeleportDashEffectTween();
		base.SAnima.Skeleton.A = 1f;
		if (BossBodySprites != null)
		{
			foreach (SpriteRenderer bossBodySprite in BossBodySprites)
			{
				if (bossBodySprite != null)
				{
					bossBodySprite.material.SetFloat(Alpha, 1f);
				}
			}
		}
		RestoreRightHandBladeLightAfterDash();
		SetFlashBlurStrength(0f, 0f);
		flashSpineRenderer.enabled = false;
	}

	private void PlayFlashPose(string pose)
	{
		Spine.AnimationState animationState = BossFlashSpine.AnimationState;
		flashSpineRenderer.enabled = true;
		if (!(animationState.GetCurrent(0)?.Animation.Name == pose))
		{
			animationState.ClearTrack(0);
			BossFlashSpine.Skeleton.SetToSetupPose();
			animationState.SetAnimation(0, pose, loop: false).TimeScale = 0f;
			BossFlashSpine.Update(0f);
			BossFlashSpine.LateUpdateMesh();
		}
	}

	private void SetFlashBlurDirection(Vector3 direction)
	{
		flashBlurDirection = direction.IgnoreZ().normalized;
		flashSpineProperties.SetVector(Direction, flashBlurDirection);
	}

	private void SetFlashBlurStrength(float blur, float lines)
	{
		flashBlurAmount = blur;
		flashSpineProperties.SetFloat(BlurAmount, blur);
		flashSpineProperties.SetFloat(LineStrength, lines);
	}

	private void SyncFlashSpineFacing()
	{
		SyncFlashSpineFacing(isFaceRight);
	}

	private void SyncFlashSpineFacingForTeleport(bool facePlayer)
	{
		if (facePlayer)
		{
			SyncFlashSpineFacing(PlayerMgr.Inst.PlayerPoint.x >= base.transform.position.x);
		}
		else
		{
			SyncFlashSpineFacing();
		}
	}

	private void SyncFlashSpineFacing(Vector3 direction)
	{
		SyncFlashSpineFacing((Mathf.Abs(direction.x) > 0.001f) ? (direction.x >= 0f) : isFaceRight);
	}

	private void SyncFlashSpineFacing(bool faceRight)
	{
		Transform transform = BossFlashSpine.transform;
		Vector3 localScale = transform.localScale;
		if (localScale.x >= 0f != faceRight)
		{
			localScale.x = 0f - localScale.x;
			transform.localScale = localScale;
			Vector3 localPosition = transform.localPosition;
			localPosition.x = 0f - localPosition.x;
			transform.localPosition = localPosition;
		}
	}

	private IEnumerator FlashDash(Vector3 targetPoint, float DashSpeedRatio, Vector3 toTargetDir, string endDashPose, bool flashPoseFacePlayer = false, float endSpriteHoldDuration = 0f, bool lockFacingDuringEndSpriteHold = false, bool updateAnimationAfterEndSpriteHold = false, float endSpriteHoldBlurEndPercent = 0f, Action endSpriteHoldCompleteCallback = null, bool updateFaceToPlayerOnLanding = true, float dashEndRecoverTime = -1f)
	{
		yield return new WaitForSeconds((DashingRemainTimer > 0f) ? 0f : (FlashDashStartAt * DashSpeedRatio));
		BeginTeleportLandingRecovery();
		base.transform.position = targetPoint;
		SyncDotsPosition();
		if (updateFaceToPlayerOnLanding)
		{
			FaceToPlayer();
			UpdateFaceDirection();
		}
		PlayFlashPose(endDashPose);
		SyncFlashSpineFacingForTeleport(flashPoseFacePlayer);
		SetFlashBlurDirection(-toTargetDir);
		bool previousLockCurrentFaceDirection = lockCurrentFaceDirection;
		if (lockFacingDuringEndSpriteHold)
		{
			lockCurrentFaceDirection = true;
		}
		float b = ((dashEndRecoverTime >= 0f) ? dashEndRecoverTime : DashEndRecoverTime);
		yield return new WaitForSeconds(Mathf.Max(0f, b) * DashSpeedRatio);
		if (endSpriteHoldDuration > 0f)
		{
			PlayFlashPose(endDashPose);
			if (endSpriteHoldBlurEndPercent <= 0f)
			{
				SetFlashBlurStrength(0f, 0f);
			}
			yield return new WaitForSeconds(endSpriteHoldDuration);
		}
		if (lockFacingDuringEndSpriteHold)
		{
			lockCurrentFaceDirection = !updateAnimationAfterEndSpriteHold && previousLockCurrentFaceDirection;
		}
		ResetDashEffect();
		if (updateAnimationAfterEndSpriteHold && (currentSkill == Boss56SkillType.None || currentSkill == Boss56SkillType.SToCenterCrossSlash))
		{
			FaceToPlayer();
			UpdateFaceDirection();
			PlayAnimationIfChanged(GetCurrentIdleAnimation());
		}
		endSpriteHoldCompleteCallback?.Invoke();
	}

	private void BeginTeleportLandingRecovery()
	{
		UnitProperty_Dots componentData = GetComponentData<UnitProperty_Dots>();
		if (!componentData.isDead && !componentData.disabled)
		{
			if (!isTeleportLandingRecoveryActive)
			{
				teleportLandingPreviousCanTouch = (isPhaseSwitchProtectionActive ? phaseSwitchPreviousCanTouch : componentData.CanTouch);
			}
			isTeleportLandingRecoveryActive = true;
			teleportLandingRecoveryEndTime = Time.time + 1.5f;
			componentData.CanTouch = false;
			SetComponentData(componentData);
		}
	}

	private void EndTeleportLandingRecovery()
	{
		if (isTeleportLandingRecoveryActive)
		{
			isTeleportLandingRecoveryActive = false;
			if (!isPhaseSwitchProtectionActive && !(myPpt == null) && EntityIsValid(myPpt.myEntity))
			{
				UnitProperty_Dots componentData = GetComponentData<UnitProperty_Dots>();
				componentData.CanTouch = teleportLandingPreviousCanTouch && !componentData.isDead && !componentData.disabled;
				SetComponentData(componentData);
			}
		}
	}

	private void CreateTeammateTeleportEffect(Vector3 spawnPos, Vector3 direction, float scale)
	{
		GameObject gO = ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss56_TeleportJump", spawnPos.IgnoreZ() + new Vector3(0f, 0f, -0.8f), 2f);
		gO.transform.right = direction;
		gO.transform.localScale = Vector3.one * scale;
	}

	private void PrewarmE55SkillStep()
	{
		switch (THC_PrewarmStep)
		{
		case 0:
			if (ParticleEffectPlayback.UseGlobalParticles)
			{
				GlobalParticleEmitSystem.TryPreload(UnitVfxCatalog.Catch.Type, UnitVfxCatalog.Catch.Name);
			}
			THC_PrewarmStep++;
			break;
		case 1:
			if (ParticleEffectPlayback.UseGlobalParticles)
			{
				GlobalParticleEmitSystem.TryPreload(UnitVfxCatalog.Hex.Type, UnitVfxCatalog.Hex.Name);
			}
			THC_PrewarmStep++;
			break;
		case 2:
			if (ObjPoolMgr.Inst.PreloadGOStep("Prefabs/EF/EF_Boss52_HorizontalLaserDrone", 36))
			{
				THC_PrewarmStep++;
			}
			break;
		}
	}

	private void PrepareE55TeleportWarnings(Vector3 center, float angle, float distance)
	{
		float num = 360f / (float)THC_DroneList.Count;
		for (int i = 0; i < THC_DroneList.Count; i++)
		{
			THC_DroneList[i].PrepareTeleportWarning(center + Tool2D.GetDir(angle + num * (float)i) * distance);
		}
	}

	private void UpdateE55TeleportWarnings(float remainingTime)
	{
		foreach (Boss56E55HexShooter tHC_Drone in THC_DroneList)
		{
			tHC_Drone.UpdateTeleportWarning(Mathf.Clamp01(1f - remainingTime / tHC_Drone.TeleportWaitTime));
		}
	}

	private void ForceRecyclePhase2SummonElites()
	{
		if (!(ObjPoolMgr.Inst == null))
		{
			RecyclePhase2EliteList(TCB_DroneList);
			TCB_NewWaveFirstDrone = null;
			RecyclePhase2EliteList(TPB_DroneList);
			RecyclePhase2EliteList(TWR_DroneList);
			RecyclePhase2EliteList(TTM_HMechList);
			TTM_CWDataList.Clear();
			RecyclePhase2EliteList(TDC_DogList);
			RecyclePhase2EliteList(THC_DroneList);
			RecyclePhase2Elite(ref TLR_TargetTower);
			RecyclePhase2Elite(ref TBM_Mach);
			RecyclePhase2EliteList(TRR_MachList);
		}
	}

	private void RecyclePhase2EliteList<T>(List<T> eliteList) where T : Component
	{
		if (eliteList != null)
		{
			for (int num = eliteList.Count - 1; num >= 0; num--)
			{
				RecyclePhase2Elite(eliteList[num]);
			}
			eliteList.Clear();
		}
	}

	private void RecyclePhase2Elite<T>(ref T elite) where T : Component
	{
		if (elite != null)
		{
			RecyclePhase2Elite(elite);
		}
		elite = null;
	}

	private void RecyclePhase2Elite(Component elite)
	{
		if (elite == null)
		{
			return;
		}
		GameObject gameObject = elite.gameObject;
		if (gameObject == null || !gameObject.activeInHierarchy)
		{
			return;
		}
		if (base.isActiveAndEnabled)
		{
			gameObject.GetComponent<Boss56EliteProjectionTransition>().PlayExit();
		}
		gameObject.SendMessage("EndSkill", SendMessageOptions.DontRequireReceiver);
		if (!(gameObject == null) && gameObject.activeInHierarchy)
		{
			MonoBehaviour[] components = gameObject.GetComponents<MonoBehaviour>();
			for (int i = 0; i < components.Length; i++)
			{
				components[i].StopAllCoroutines();
			}
			gameObject.transform.DOKill();
			ObjPoolMgr.Inst.RecycleGO(gameObject);
		}
	}

	private void ForceStopCurrentGunBladeSkill()
	{
		if (IsGunBladeSkill(currentSkill))
		{
			StopAllCoroutines();
			StopGunBladeSkillTweens();
			StopGunBladeSkillParticles();
			ClearGunBladeSkillRuntimeState();
			SetMove(Vector3.zero, instantLerp: true);
			DashingRemainTimer = 0f;
			castSkillStopMotionTimer = 0f;
			skillTimer = 0f;
			currentSkill = Boss56SkillType.None;
		}
		RecycleActiveGunBladeProjectiles();
	}

	private bool IsGunBladeSkill(Boss56SkillType skill)
	{
		if ((uint)(skill - 21) <= 6u || skill == Boss56SkillType.SDashShoot)
		{
			return true;
		}
		return false;
	}

	private void StopGunBladeSkillTweens()
	{
		ResetDashEffect();
		SSB_DashEffectToken++;
		base.transform.DOKill();
	}

	private void StopGunBladeSkillParticles()
	{
		SCC_StopGunBladeChargeParticle();
		StopParticle(BossPistolChargeParticle);
	}

	private void StopParticle(ParticleSystem particle)
	{
		if (!(particle == null))
		{
			particle.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmitting);
		}
	}

	private void ClearGunBladeSkillRuntimeState()
	{
		SDS_SecondWaveActiveShots.Clear();
		SDS_LastSecondWaveShot = null;
		SSB_IsSkillFinished = true;
		SSB_IsBoxAiming = false;
		SSB_CurrentBoxAimDirection = Vector3.zero;
		bossPistolChargeParticlePlayedThisSkill = false;
		SCS_ReleaseSecondWaveFaceLock();
		SCS_FirstWaveWarningFinished = true;
		SCS_SecondWaveFinished = true;
		SCS_SecondWaveChargeVisualActive = false;
		SCS_SecondWaveChargeVisualSwitching = false;
		SCS_SecondWaveSlashStarted = false;
		SGS_ReleaseSlashFaceLock();
		SGS_IsSkillFinished = true;
		SGS_SlashPrepareVisualActive = false;
		SGS_SlashPrepareVisualBlurring = false;
		SCC_ReleaseFourthWaveFaceLock();
		SCC_FourthWaveWarningCreated = true;
		SCC_FourthWaveSlashTeleported = true;
		SCC_FourthWaveDamageDealt = true;
		SCC_FourthWaveAfterSlashPoseFinished = true;
		SCC_FourthWaveWarnings.Clear();
		SWS_ReleaseSlashFaceLock();
		SWS_WarningCreated = true;
		SWS_SlashVisualActive = false;
		SWS_SlashVisualBlurring = false;
		SWS_SlashAttackVisualActive = false;
	}

	private void RegisterActiveGunBladeGrenade(Boss56Grenade grenade)
	{
		RegisterActiveGunBladeProjectile(activeGunBladeGrenades, grenade);
	}

	private void RegisterActiveGunBladeBullet(Boss56Bullet bullet)
	{
		RegisterActiveGunBladeProjectile(activeGunBladeBullets, bullet);
	}

	private void RegisterActiveGunBladeProjectile<T>(List<T> projectiles, T projectile) where T : Component
	{
		if (!(projectile == null))
		{
			PruneInactiveGunBladeProjectiles(projectiles);
			if (!projectiles.Contains(projectile))
			{
				projectiles.Add(projectile);
			}
		}
	}

	private void PruneInactiveGunBladeProjectiles<T>(List<T> projectiles) where T : Component
	{
		if (projectiles == null)
		{
			return;
		}
		for (int num = projectiles.Count - 1; num >= 0; num--)
		{
			T val = projectiles[num];
			if (val == null || val.gameObject == null || !val.gameObject.activeInHierarchy)
			{
				projectiles.RemoveAt(num);
			}
		}
	}

	private void RecycleActiveGunBladeProjectiles()
	{
		RecycleActiveGunBladeProjectileList(activeGunBladeGrenades);
		RecycleActiveGunBladeProjectileList(activeGunBladeBullets);
	}

	private void RecycleActiveGunBladeProjectileList<T>(List<T> projectiles) where T : Component
	{
		if (projectiles == null)
		{
			return;
		}
		if (ObjPoolMgr.Inst == null)
		{
			projectiles.Clear();
			return;
		}
		for (int num = projectiles.Count - 1; num >= 0; num--)
		{
			T val = projectiles[num];
			if (!(val == null) && !(val.gameObject == null) && val.gameObject.activeInHierarchy)
			{
				GameObject gameObject = val.gameObject;
				MonoBehaviour[] componentsInChildren = gameObject.GetComponentsInChildren<MonoBehaviour>(includeInactive: true);
				for (int i = 0; i < componentsInChildren.Length; i++)
				{
					componentsInChildren[i].StopAllCoroutines();
				}
				Transform[] componentsInChildren2 = gameObject.GetComponentsInChildren<Transform>(includeInactive: true);
				for (int i = 0; i < componentsInChildren2.Length; i++)
				{
					componentsInChildren2[i].DOKill();
				}
				ObjPoolMgr.Inst.RecycleGO(gameObject);
			}
		}
		projectiles.Clear();
	}

	private void EndCurrentCastingSkill()
	{
		skillEnterTimer = 0f;
		switch (currentSkill)
		{
		case Boss56SkillType.E51CannonWave:
			skillEnterTimer -= TCB_EndSkillBonusWaitTime;
			break;
		case Boss56SkillType.E53RotateBall:
			skillEnterTimer -= TWR_EndSkillBonusWaitTime;
			break;
		case Boss56SkillType.E50BombWave:
			skillEnterTimer -= TPB_AfterSkillBonusWaitTime;
			break;
		case Boss56SkillType.E57MissileWave:
			skillEnterTimer -= TTM_AfterSkillBonusWaitTime;
			foreach (Boss56Elite57Shooter tTM_HMech in TTM_HMechList)
			{
				Vector3 position5 = tTM_HMech.transform.position;
				CreateTeammateTeleportEffect(position5 + Vector3.up * 0.5f, (position5.x <= Tool2D.GetRoomCornerPoint(MapCornerType.MiddleCenter).x) ? Vector3.left : Vector3.right, 1.2f);
				Boss56EliteProjectionTransition.Recycle(tTM_HMech.gameObject);
			}
			break;
		case Boss56SkillType.E56MissileChain:
			skillEnterTimer -= TDC_AfterSkillBonusWaitTime;
			foreach (Boss56Elite56DogShooter tDC_Dog in TDC_DogList)
			{
				Vector3 position2 = tDC_Dog.transform.position;
				CreateTeammateTeleportEffect(position2 + Vector3.up * 0.5f, (position2.x >= Tool2D.GetRoomCornerPoint(MapCornerType.MiddleCenter).x) ? Vector3.right : Vector3.left, 1.2f);
				Boss56EliteProjectionTransition.Recycle(tDC_Dog.gameObject);
			}
			break;
		case Boss56SkillType.E55HexAttackCombo:
			foreach (Boss56E55HexShooter tHC_Drone in THC_DroneList)
			{
				Vector3 position3 = tHC_Drone.transform.position;
				CreateTeammateTeleportEffect(position3 + Vector3.up * 0.3f, (position3.x >= Tool2D.GetRoomCornerPoint(MapCornerType.MiddleCenter).x) ? Vector3.right : Vector3.left, 1f);
				Boss56EliteProjectionTransition.Recycle(tHC_Drone.gameObject);
			}
			skillEnterTimer -= THC_AfterSkillBonusWaitTime;
			break;
		case Boss56SkillType.E59LaserRoad:
		{
			skillEnterTimer -= TLR_AfterSkillBonusWaitTime;
			Vector3 position4 = TLR_TargetTower.transform.position;
			CreateTeammateTeleportEffect(position4 + Vector3.up * 0.5f, (position4.x >= Tool2D.GetRoomCornerPoint(MapCornerType.MiddleCenter).x) ? Vector3.right : Vector3.left, 1.2f);
			Boss56EliteProjectionTransition.Recycle(TLR_TargetTower.gameObject);
			break;
		}
		case Boss56SkillType.E58ThunderEnchantment:
		{
			skillEnterTimer -= TBM_AfterSkillBonusWaitTime;
			TBM_IsClockWise = !TBM_IsClockWise;
			Vector3 position = TBM_Mach.transform.position;
			CreateTeammateTeleportEffect(position + Vector3.up * 0.5f, (position.x >= Tool2D.GetRoomCornerPoint(MapCornerType.MiddleCenter).x) ? Vector3.right : Vector3.left, 1.2f);
			Boss56EliteProjectionTransition.Recycle(TBM_Mach.gameObject);
			break;
		}
		case Boss56SkillType.E52BulletRoadRoller:
		{
			skillEnterTimer -= TRR_AfterSkillBonusWaitTime;
			float num = UnityEngine.Random.Range(0f, 360f);
			foreach (Boss56Elite52RoadRoller tRR_Mach in TRR_MachList)
			{
				CreateTeammateTeleportEffect(tRR_Mach.transform.position + Vector3.up * 0.35f, Tool2D.GetDir(num), 1.1f);
				Boss56EliteProjectionTransition.Recycle(tRR_Mach.gameObject);
				num += 120f;
			}
			break;
		}
		case Boss56SkillType.SSlashStabSlash:
			skillEnterTimer -= SDL_AfterSkillBonusWaitTime;
			break;
		case Boss56SkillType.SFastDashShoot:
			skillEnterTimer -= SDS_AfterSkillBonusWaitTime;
			break;
		case Boss56SkillType.SStackDonutSlash:
			SCS_ReleaseSecondWaveFaceLock();
			skillEnterTimer -= SCS_AfterSkillBonusWaitTime;
			break;
		case Boss56SkillType.SGrenadeRingSlash:
			SGS_StopSlashVisual();
			skillEnterTimer -= SGS_AfterSkillBonusWaitTime;
			break;
		case Boss56SkillType.SToCenterCrossSlash:
			SCC_ReleaseFourthWaveFaceLock();
			skillEnterTimer -= SCC_AfterSkillBonusWaitTime;
			break;
		case Boss56SkillType.SWaveSlash:
			SWS_StopSlashVisual();
			skillEnterTimer -= SWS_AfterSkillBonusWaitTime;
			break;
		case Boss56SkillType.SDashShoot:
			skillEnterTimer -= SSB_AfterSkillBonusWaitTime;
			break;
		default:
			throw new ArgumentOutOfRangeException();
		case Boss56SkillType.None:
		case Boss56SkillType.SThrowGrenades:
			break;
		}
		skillTimer = 0f;
		currentSkill = Boss56SkillType.None;
		MoveEnterState(Boss56MoveState.Idle);
	}

	private void BossEnterState(Boss56State state)
	{
		bossState = state;
		switch (state)
		{
		case Boss56State.BornIdle:
			PlayAnimation(GetCurrentIdleAnimation());
			isFaceRight = true;
			lockCurrentFaceDirection = false;
			modelScaleX = Mathf.Abs(ModelTransform.localScale.x);
			UpdateFaceDirection();
			break;
		case Boss56State.PhaseSwitch:
			unitTimer = 0f;
			currentSkill = Boss56SkillType.None;
			MoveEnterState(Boss56MoveState.Idle);
			SetMove(Vector3.zero, instantLerp: true);
			if (IsSummonToGunBladePhaseSwitch() && !isSummonToGunBladePhaseSwitchRunning && summonToGunBladeRoutine == null)
			{
				summonToGunBladeRoutine = StartCoroutine(SummonToGunBladePhaseSwitchRoutine(isTestLoop: false));
			}
			break;
		case Boss56State.Battle:
			skillEnterTimer = 0f;
			break;
		}
	}

	private void UpdateSkillState()
	{
		if (!isPhase2)
		{
			return;
		}
		UpdateBattleActionTransition();
		if (bossState == Boss56State.Battle && !isWaitingSummonToGunBladePhaseSwitchStart && !isWaitingGunBladeToMixPhaseSwitchStart && currentSkill == Boss56SkillType.None)
		{
			skillEnterTimer += Time.deltaTime;
			if (skillEnterTimer >= Phase2SkillComboBaseCastInterval)
			{
				BattleCastSkill();
			}
		}
	}

	private IEnumerator TWR_DelayPlayAnimation(float delayTime)
	{
		yield return new WaitForSeconds(delayTime);
		MoveEnterState(Boss56MoveState.SkillMotion);
		castSkillStopMotionTimer = TWR_CastSkillStopMotionTime;
		PlayAnimation(AnimationActions.BladeCommand);
		ChargeParticle.Play();
	}

	private IEnumerator STG_PlayThrowGrenadeAfterFlashEffect(float delayTime)
	{
		yield return new WaitForSeconds(Mathf.Max(0f, delayTime));
		if (currentSkill == Boss56SkillType.SThrowGrenades)
		{
			PlayAnimation(AnimationActions.ThrowGrenade);
		}
	}

	private void BattleCastSkill()
	{
		if (TestSkill != 0 && (Phase2SummonEliteSkillPool.Contains(TestSkill) || Phase2GunBladeSkillPool.Contains(TestSkill)))
		{
			currentSkillActionType = GetActionTypeBySkill(TestSkill);
			CastTargetSkill(TestSkill);
			return;
		}
		switch (GetCurrentActionType())
		{
		case Boss56ActionType.SummonElite:
			CastSkillFromPool(ref Phase2SummonEliteSkillPool, ref Phase2SummonEliteSkillCounter, Boss56ActionType.SummonElite);
			break;
		case Boss56ActionType.GunBlade:
			CastSkillFromPool(ref Phase2GunBladeSkillPool, ref Phase2GunBladeSkillCounter, Boss56ActionType.GunBlade);
			break;
		case Boss56ActionType.Mix:
			CastMixSkill();
			break;
		default:
			throw new ArgumentOutOfRangeException();
		case Boss56ActionType.None:
		case Boss56ActionType.SwitchPhase_SummonToGunBlade:
		case Boss56ActionType.SwitchPhase_GunBladeToMix:
			break;
		}
	}

	private Boss56ActionType GetCurrentActionType()
	{
		if (TestActionType != 0 && !TestActionTypeContinueToNextPhase)
		{
			return TestActionType;
		}
		return currentActionType;
	}

	private Boss56ActionType GetCurrentTeleportActionType()
	{
		if (GetCurrentActionType() != Boss56ActionType.Mix)
		{
			return GetCurrentActionType();
		}
		return currentSkillActionType;
	}

	private float GetCurrentMoveSpeed()
	{
		return GetCurrentActionType() switch
		{
			Boss56ActionType.GunBlade => GunBladeMoveSpeed, 
			Boss56ActionType.Mix => MixMoveSpeed, 
			_ => NormalMoveSpeed, 
		};
	}

	private AnimationActions GetCurrentWalkAnimation()
	{
		if (GetCurrentLocomotionActionType() != Boss56ActionType.GunBlade)
		{
			return AnimationActions.WalkNoWeapon;
		}
		return AnimationActions.WalkWithWeapon;
	}

	private AnimationActions GetCurrentIdleAnimation()
	{
		if (GetCurrentLocomotionActionType() != Boss56ActionType.GunBlade)
		{
			return AnimationActions.IdleNoWeapon;
		}
		return AnimationActions.IdleWithWeapon;
	}

	private Boss56ActionType GetCurrentLocomotionActionType()
	{
		if (GetCurrentActionType() != Boss56ActionType.Mix || currentSkill == Boss56SkillType.None)
		{
			return GetCurrentActionType();
		}
		return currentSkillActionType;
	}

	private void CastSkillFromPool(ref List<Boss56SkillType> skillPool, ref int skillCounter, Boss56ActionType skillActionType)
	{
		if (skillPool != null && skillPool.Count > 0)
		{
			if (skillCounter >= skillPool.Count)
			{
				ShuffleSkillPoolForNextCycle(ref skillPool);
				skillCounter = 0;
			}
			currentSkillActionType = skillActionType;
			CastTargetSkill(skillPool[skillCounter]);
			skillCounter++;
		}
	}

	private void CastMixSkill()
	{
		int num = Mathf.Max(0, MixSummonEliteSkillWeight);
		int num2 = Mathf.Max(0, MixGunBladeSkillWeight);
		int num3 = num + num2;
		if (num3 <= 0)
		{
			num = 1;
			num2 = 1;
			num3 = 2;
		}
		int num4 = Phase2MixSkillCycleCounter % num3;
		Phase2MixSkillCycleCounter++;
		if ((num <= 0 || num4 >= num) && num2 > 0)
		{
			CastSkillFromPool(ref Phase2GunBladeSkillPool, ref Phase2GunBladeSkillCounter, Boss56ActionType.GunBlade);
		}
		else
		{
			CastSkillFromPool(ref Phase2SummonEliteSkillPool, ref Phase2SummonEliteSkillCounter, Boss56ActionType.SummonElite);
		}
	}

	private Boss56ActionType GetActionTypeBySkill(Boss56SkillType targetSkill)
	{
		if (Phase2GunBladeSkillPool.Contains(targetSkill))
		{
			return Boss56ActionType.GunBlade;
		}
		if (Phase2SummonEliteSkillPool.Contains(targetSkill))
		{
			return Boss56ActionType.SummonElite;
		}
		return GetCurrentActionType();
	}

	private void ShuffleSkillPoolForNextCycle(ref List<Boss56SkillType> skillPool)
	{
		if (skillPool == null || skillPool.Count <= 1)
		{
			return;
		}
		List<Boss56SkillType> obj = skillPool;
		Boss56SkillType boss56SkillType = obj[obj.Count - 1];
		skillPool = GeneralTool.ListShuffle(skillPool);
		if (skillPool.Count <= 1 || skillPool[0] != boss56SkillType)
		{
			return;
		}
		for (int i = 1; i < skillPool.Count; i++)
		{
			if (skillPool[i] != boss56SkillType)
			{
				List<Boss56SkillType> obj2 = skillPool;
				List<Boss56SkillType> list = skillPool;
				int index = i;
				Boss56SkillType boss56SkillType2 = skillPool[i];
				Boss56SkillType boss56SkillType3 = skillPool[0];
				Boss56SkillType boss56SkillType5 = (obj2[0] = boss56SkillType2);
				boss56SkillType5 = (list[index] = boss56SkillType3);
				break;
			}
		}
	}

	private void MoveSkillToFirstInPool(ref List<Boss56SkillType> skillPool, Boss56SkillType targetSkill)
	{
		if (skillPool == null)
		{
			skillPool = new List<Boss56SkillType>();
		}
		int num = skillPool.IndexOf(targetSkill);
		if (num < 0)
		{
			skillPool.Insert(0, targetSkill);
		}
		else if (num != 0)
		{
			List<Boss56SkillType> obj = skillPool;
			List<Boss56SkillType> list = skillPool;
			int index = num;
			Boss56SkillType boss56SkillType = skillPool[num];
			Boss56SkillType boss56SkillType2 = skillPool[0];
			Boss56SkillType boss56SkillType4 = (obj[0] = boss56SkillType);
			boss56SkillType4 = (list[index] = boss56SkillType2);
		}
	}

	private void PrepareGunBladeFirstSkillAfterPhaseSwitch()
	{
		MoveSkillToFirstInPool(ref Phase2GunBladeSkillPool, Boss56SkillType.SToCenterCrossSlash);
		Phase2GunBladeSkillCounter = 0;
	}

	private void StartPhaseSwitch(Boss56ActionType targetActionType)
	{
		if (targetActionType == Boss56ActionType.GunBlade)
		{
			StartSummonToGunBladePhaseSwitchAfterDelay();
			return;
		}
		phaseSwitchTargetActionType = targetActionType;
		BossEnterState(Boss56State.PhaseSwitch);
	}

	private void StartSummonToGunBladePhaseSwitchAfterDelay()
	{
		if (!isWaitingSummonToGunBladePhaseSwitchStart && summonToGunBladeRoutine == null && !isSummonToGunBladePhaseSwitchRunning)
		{
			phaseSwitchTargetActionType = Boss56ActionType.GunBlade;
			currentSkill = Boss56SkillType.None;
			skillTimer = 0f;
			skillEnterTimer = 0f;
			SetMove(Vector3.zero, instantLerp: true);
			MoveEnterState(Boss56MoveState.Idle);
			float num = Mathf.Max(0f, SummonToGunBladePhaseSwitchStartDelay);
			if (num <= 0f)
			{
				BossEnterState(Boss56State.PhaseSwitch);
				return;
			}
			isWaitingSummonToGunBladePhaseSwitchStart = true;
			summonToGunBladeStartDelayRoutine = StartCoroutine(SummonToGunBladePhaseSwitchStartDelayRoutine(num));
		}
	}

	private IEnumerator SummonToGunBladePhaseSwitchStartDelayRoutine(float delay)
	{
		yield return new WaitForSeconds(delay);
		summonToGunBladeStartDelayRoutine = null;
		isWaitingSummonToGunBladePhaseSwitchStart = false;
		if (stopActionByStageClear || bossState != Boss56State.Battle || currentActionType != Boss56ActionType.SummonElite)
		{
			if (phaseSwitchTargetActionType == Boss56ActionType.GunBlade)
			{
				phaseSwitchTargetActionType = Boss56ActionType.None;
			}
		}
		else
		{
			phaseSwitchTargetActionType = Boss56ActionType.GunBlade;
			BossEnterState(Boss56State.PhaseSwitch);
		}
	}

	private void StopSummonToGunBladeStartDelay()
	{
		if (summonToGunBladeStartDelayRoutine != null)
		{
			StopCoroutine(summonToGunBladeStartDelayRoutine);
			summonToGunBladeStartDelayRoutine = null;
		}
		isWaitingSummonToGunBladePhaseSwitchStart = false;
	}

	private void StartTestSummonToGunBladeSwitch(bool loopAfterComplete = true)
	{
		if (summonToGunBladeRoutine == null && !isSummonToGunBladePhaseSwitchRunning)
		{
			StopSummonToGunBladeStartDelay();
			StopGunBladeToMixStartDelay();
			isTestingSummonToGunBladeSwitch = true;
			isWaitingTestSwitchPhaseReplay = false;
			currentActionType = Boss56ActionType.SummonElite;
			phaseSwitchTargetActionType = Boss56ActionType.GunBlade;
			currentSkill = Boss56SkillType.None;
			skillTimer = 0f;
			skillEnterTimer = 0f;
			MoveEnterState(Boss56MoveState.Idle);
			PlayAnimationIfChanged(AnimationActions.IdleNoWeapon);
			RestoreBossBodySpriteColorsForTest();
			ResetEliteMarkPhaseSwitchVisuals();
			bossState = Boss56State.PhaseSwitch;
			summonToGunBladeRoutine = StartCoroutine(SummonToGunBladePhaseSwitchRoutine(loopAfterComplete));
		}
	}

	private bool IsSummonToGunBladePhaseSwitch()
	{
		return phaseSwitchTargetActionType == Boss56ActionType.GunBlade;
	}

	private IEnumerator SummonToGunBladePhaseSwitchRoutine(bool isTestLoop)
	{
		if (isSummonToGunBladePhaseSwitchRunning)
		{
			yield break;
		}
		isSummonToGunBladePhaseSwitchRunning = true;
		PlayBoss56SwitchPhaseChargeSE();
		SetMove(Vector3.zero, instantLerp: true);
		MoveEnterState(Boss56MoveState.Idle);
		PlayAnimation(AnimationActions.IdleNoWeapon);
		FaceToPlayer();
		UpdateFaceDirection();
		RegisterPhaseSwitchProtection();
		RegisterSummonToGunBladePlayerProtection();
		yield return PlaySummonToGunBladePhaseSwitchSequence();
		if (SummonToGunBladeAfterIdleDelay > 0f)
		{
			yield return new WaitForSeconds(SummonToGunBladeAfterIdleDelay);
		}
		StopSummonToGunBladePhaseSwitchVisuals(immediate: false);
		summonToGunBladeRoutine = null;
		RestorePhaseSwitchProtection();
		RestoreSummonToGunBladePlayerProtection();
		if (isTestLoop && TestActionType == Boss56ActionType.SwitchPhase_SummonToGunBlade && !TestActionTypeContinueToNextPhase)
		{
			phaseSwitchTargetActionType = Boss56ActionType.None;
			isWaitingTestSwitchPhaseReplay = true;
			isSummonToGunBladePhaseSwitchRunning = false;
			yield return new WaitForSeconds(Mathf.Max(0f, TestSwitchPhaseReplayDelay));
			isWaitingTestSwitchPhaseReplay = false;
			if (TestActionType == Boss56ActionType.SwitchPhase_SummonToGunBlade)
			{
				StartTestSummonToGunBladeSwitch();
			}
		}
		else
		{
			PrepareGunBladeFirstSkillAfterPhaseSwitch();
			currentActionType = Boss56ActionType.GunBlade;
			phaseSwitchTargetActionType = Boss56ActionType.None;
			isTestingSummonToGunBladeSwitch = false;
			BossEnterState(Boss56State.Battle);
			skillEnterTimer = Mathf.Max(skillEnterTimer, Phase2SkillComboBaseCastInterval);
			isSummonToGunBladePhaseSwitchRunning = false;
		}
	}

	private IEnumerator PlaySummonToGunBladePhaseSwitchSequence()
	{
		bool cameraFocusStarted = StartSummonToGunBladeCameraFocus();
		if (cameraFocusStarted)
		{
			yield return MoveSummonToGunBladeCameraToBoss();
		}
		if (cameraFocusStarted)
		{
			StartSummonToGunBladeCameraZoomIn();
		}
		float chargeStartDelay = (cameraFocusStarted ? Mathf.Min(Mathf.Max(0f, SummonToGunBladeChargeStartDelayAfterZoomInStart), Mathf.Max(0f, SummonToGunBladeCameraZoomInDuration)) : 0f);
		if (chargeStartDelay > 0f)
		{
			yield return new WaitForSeconds(chargeStartDelay);
		}
		StartSummonToGunBladePhaseSwitchVisuals();
		SetMove(Vector3.zero, instantLerp: true);
		yield return PlaySummonToGunBladeBodyDarkenRoutine();
		float num = (cameraFocusStarted ? Mathf.Max(0f, SummonToGunBladeCameraZoomInDuration - chargeStartDelay - Mathf.Max(0f, SummonToGunBladeDarkenDuration)) : 0f);
		if (num > 0f)
		{
			yield return new WaitForSeconds(num);
		}
		float num2 = Mathf.Max(0f, SummonToGunBladeAnimationSwitchDelayAfterAngerAuraStart);
		PlaySummonToGunBladeAngerAura();
		if (num2 > 0f)
		{
			yield return new WaitForSeconds(num2);
		}
		Coroutine coroutine = (cameraFocusStarted ? StartCoroutine(PlaySummonToGunBladeCameraAngerAuraZoomOutRoutine()) : null);
		PlayAnimation(AnimationActions.IdleWithWeapon);
		PrepareSummonToGunBladeBodyRestoreAfterAnimationSwitch();
		Coroutine bodyRestoreRoutine = StartCoroutine(PlaySummonToGunBladeBodyRestoreRoutine());
		if (coroutine != null)
		{
			yield return coroutine;
		}
		float num3 = (cameraFocusStarted ? Mathf.Max(0f, SummonToGunBladeCameraHoldAfterAngerAuraDuration) : 0f);
		if (num3 > 0f)
		{
			yield return new WaitForSeconds(num3);
		}
		if (cameraFocusStarted)
		{
			yield return RecoverSummonToGunBladeCameraFocusRoutine(immediate: false);
		}
		if (bodyRestoreRoutine != null)
		{
			yield return bodyRestoreRoutine;
		}
	}

	private void StartSummonToGunBladePhaseSwitchVisuals()
	{
		PlayGunBladeSwitchPhaseParticle();
		StartSummonToGunBladeShadow();
		HideEliteMarkForGunBladePhase();
	}

	private void StopSummonToGunBladePhaseSwitchVisuals(bool immediate)
	{
		StopGunBladeSwitchPhaseParticle();
		StopSummonToGunBladeCameraFocus(immediate);
		if (immediate)
		{
			StopSummonToGunBladeShadowImmediately();
		}
	}

	private bool StartSummonToGunBladeCameraFocus()
	{
		if (!SummonToGunBladeCameraFocusEnabled || CamController.Inst == null || SummonToGunBladeCameraFocusSize <= 0f)
		{
			return false;
		}
		EnsureSummonToGunBladeCameraAnchor();
		if (summonToGunBladeCameraAnchor == null)
		{
			return false;
		}
		RemoveSummonToGunBladeCameraFocusData();
		summonToGunBladeCameraFocusData = new CameraFocusSizeData(0f, 10, 1000000f, 0f, Mathf.Max(0f, SummonToGunBladeCameraZoomRecoverDuration));
		CamController.Inst.AddNewCameraFocusRequirement(summonToGunBladeCameraFocusData);
		summonToGunBladeCameraAnchor.position = CamController.Inst.transform.position;
		EnableSummonToGunBladeScriptedCameraFollow();
		CamController.Inst.SetFollow(summonToGunBladeCameraAnchor);
		isSummonToGunBladeCameraFocusActive = true;
		return true;
	}

	private void EnsureSummonToGunBladeCameraAnchor()
	{
		if (!(summonToGunBladeCameraAnchor != null))
		{
			GameObject gameObject = new GameObject("Boss56_SummonToGunBladeCameraAnchor");
			summonToGunBladeCameraAnchor = gameObject.transform;
		}
	}

	private void EnableSummonToGunBladeScriptedCameraFollow()
	{
		if (!(CamController.Inst == null))
		{
			if (!summonToGunBladeCameraFollowLerpChanged)
			{
				summonToGunBladeCameraPreviousFollowLerp = CamController.Inst.followLerp;
				summonToGunBladeCameraFollowLerpChanged = true;
			}
			CamController.Inst.followLerp = 10000f;
			CamController.Inst.MouseOffsetPauseAndReset();
		}
	}

	private void DisableSummonToGunBladeScriptedCameraFollow()
	{
		if (CamController.Inst != null)
		{
			if (summonToGunBladeCameraFollowLerpChanged)
			{
				CamController.Inst.followLerp = summonToGunBladeCameraPreviousFollowLerp;
			}
			CamController.Inst.MouseOffsetContinue();
		}
		summonToGunBladeCameraFollowLerpChanged = false;
	}

	private IEnumerator MoveSummonToGunBladeCameraToBoss()
	{
		if (!(summonToGunBladeCameraAnchor == null))
		{
			summonToGunBladeCameraMoveTween?.Kill();
			float num = Mathf.Max(0f, SummonToGunBladeCameraMoveToBossDuration);
			Vector3 position = base.transform.position;
			position.y += SummonToGunBladeCameraBossFocusYOffset;
			position.z = summonToGunBladeCameraAnchor.position.z;
			if (num <= 0f)
			{
				summonToGunBladeCameraAnchor.position = position;
				yield break;
			}
			summonToGunBladeCameraMoveTween = summonToGunBladeCameraAnchor.DOMove(position, num).SetEase(Ease.OutBack, Mathf.Max(0f, SummonToGunBladeCameraMoveToBossOvershoot));
			yield return summonToGunBladeCameraMoveTween.WaitForCompletion();
			summonToGunBladeCameraMoveTween = null;
		}
	}

	private void StartSummonToGunBladeCameraZoomIn()
	{
		SetSummonToGunBladeCameraExtraFocusSize(GetSummonToGunBladeCameraZoomInExtraSize(), SummonToGunBladeCameraZoomInDuration);
	}

	private IEnumerator PlaySummonToGunBladeCameraAngerAuraZoomOutRoutine()
	{
		if (summonToGunBladeCameraFocusData == null || CamController.Inst == null)
		{
			yield break;
		}
		float summonToGunBladeCameraZoomInExtraSize = GetSummonToGunBladeCameraZoomInExtraSize();
		float zoomOutExtraSize = summonToGunBladeCameraZoomInExtraSize + Mathf.Max(0f, SummonToGunBladeAngerAuraZoomOutExtraSize);
		float num = Mathf.Max(0f, SummonToGunBladeAngerAuraZoomOutDuration);
		SetSummonToGunBladeCameraExtraFocusSize(zoomOutExtraSize, num);
		if (num > 0f)
		{
			yield return new WaitForSeconds(num);
		}
		float num2 = Mathf.Max(0f, SummonToGunBladeAngerAuraZoomReboundExtraSize);
		float num3 = Mathf.Max(0f, SummonToGunBladeAngerAuraZoomReboundDuration);
		if (!(num2 <= 0f) || !(num3 <= 0f))
		{
			SetSummonToGunBladeCameraExtraFocusSize(zoomOutExtraSize - num2, num3);
			if (num3 > 0f)
			{
				yield return new WaitForSeconds(num3);
			}
		}
	}

	private float GetSummonToGunBladeCameraZoomInExtraSize()
	{
		if (!(CamController.Inst == null))
		{
			return SummonToGunBladeCameraFocusSize - CamController.Inst.FocusOriginalSize;
		}
		return 0f;
	}

	private void SetSummonToGunBladeCameraExtraFocusSize(float extraFocusSize, float duration)
	{
		if (summonToGunBladeCameraFocusData != null && !(CamController.Inst == null))
		{
			duration = Mathf.Max(0f, duration);
			summonToGunBladeCameraFocusData.extraFocusSize = extraFocusSize;
			summonToGunBladeCameraFocusData.focusSizeSmoothDuration = duration;
			summonToGunBladeCameraFocusData.hasDuration = true;
			summonToGunBladeCameraFocusData.buffDuration = 1000000f;
			CamController.Inst.SetSpecificFocusSizeMoveDuration(extraFocusSize, duration);
		}
	}

	private void StopSummonToGunBladeCameraFocus(bool immediate)
	{
		if (immediate)
		{
			ForceStopSummonToGunBladeCameraFocus();
		}
	}

	private IEnumerator RecoverSummonToGunBladeCameraFocusRoutine(bool immediate)
	{
		if (immediate)
		{
			ForceStopSummonToGunBladeCameraFocus();
		}
		else
		{
			if (!isSummonToGunBladeCameraFocusActive)
			{
				yield break;
			}
			float zoomRecoverDuration = Mathf.Max(0f, SummonToGunBladeCameraZoomRecoverDuration);
			float returnDuration = Mathf.Max(0f, SummonToGunBladeCameraReturnToPlayerDuration);
			if (CamController.Inst != null)
			{
				if (summonToGunBladeCameraFocusData != null)
				{
					summonToGunBladeCameraFocusData.OnExitFocusSizeSmoothChangeDuratio = zoomRecoverDuration;
					summonToGunBladeCameraFocusData.buffDuration = 0f;
					summonToGunBladeCameraFocusData.hasDuration = true;
				}
				CamController.Inst.SetSpecificFocusSizeMoveDuration(0f, zoomRecoverDuration);
			}
			yield return MoveSummonToGunBladeCameraBackToPlayer(returnDuration);
			DisableSummonToGunBladeScriptedCameraFollow();
			float num = Mathf.Max(0f, zoomRecoverDuration - returnDuration);
			if (num > 0f)
			{
				yield return new WaitForSeconds(num);
			}
			RemoveSummonToGunBladeCameraFocusData();
			isSummonToGunBladeCameraFocusActive = false;
		}
	}

	private IEnumerator MoveSummonToGunBladeCameraBackToPlayer(float duration)
	{
		if (CamController.Inst == null || PlayerMgr.Inst == null || PlayerMgr.Inst.PlayerT == null)
		{
			yield break;
		}
		if (summonToGunBladeCameraAnchor == null)
		{
			CamController.Inst.SetFollow(PlayerMgr.Inst.PlayerT);
			yield break;
		}
		summonToGunBladeCameraMoveTween?.Kill();
		summonToGunBladeCameraAnchor.position = CamController.Inst.transform.position;
		Vector3 startPosition = summonToGunBladeCameraAnchor.position;
		if (duration <= 0f)
		{
			Vector3 position = PlayerMgr.Inst.PlayerT.position;
			position.z = startPosition.z;
			summonToGunBladeCameraAnchor.position = position;
		}
		else
		{
			summonToGunBladeCameraMoveTween = DOVirtual.Float(0f, 1f, duration, delegate(float progress)
			{
				if (!(summonToGunBladeCameraAnchor == null) && !(PlayerMgr.Inst == null) && !(PlayerMgr.Inst.PlayerT == null))
				{
					Vector3 position2 = PlayerMgr.Inst.PlayerT.position;
					position2.z = startPosition.z;
					summonToGunBladeCameraAnchor.position = Vector3.LerpUnclamped(startPosition, position2, progress);
				}
			}).SetEase(SummonToGunBladeCameraReturnToPlayerEase);
			yield return summonToGunBladeCameraMoveTween.WaitForCompletion();
			summonToGunBladeCameraMoveTween = null;
		}
		if (CamController.Inst != null && PlayerMgr.Inst != null && PlayerMgr.Inst.PlayerT != null)
		{
			CamController.Inst.SetFollow(PlayerMgr.Inst.PlayerT);
		}
	}

	private void ForceStopSummonToGunBladeCameraFocus()
	{
		summonToGunBladeCameraMoveTween?.Kill();
		summonToGunBladeCameraMoveTween = null;
		RemoveSummonToGunBladeCameraFocusData();
		if (CamController.Inst != null && PlayerMgr.Inst != null && PlayerMgr.Inst.PlayerT != null)
		{
			CamController.Inst.SetFollow(PlayerMgr.Inst.PlayerT);
		}
		DisableSummonToGunBladeScriptedCameraFollow();
		isSummonToGunBladeCameraFocusActive = false;
	}

	private void DestroySummonToGunBladeCameraAnchor()
	{
		if (!(summonToGunBladeCameraAnchor == null))
		{
			UnityEngine.Object.Destroy(summonToGunBladeCameraAnchor.gameObject);
			summonToGunBladeCameraAnchor = null;
		}
	}

	private void RemoveSummonToGunBladeCameraFocusData()
	{
		if (summonToGunBladeCameraFocusData == null || CamController.Inst == null || CamController.Inst.ExtraFocusSizeRequirementList == null)
		{
			summonToGunBladeCameraFocusData = null;
			return;
		}
		CamController.Inst.ExtraFocusSizeRequirementList.Remove(summonToGunBladeCameraFocusData);
		summonToGunBladeCameraFocusData = null;
	}

	private void PlayGunBladeSwitchPhaseParticle()
	{
		if (!(GunBladeSwitchPhaseParticle == null))
		{
			GunBladeSwitchPhaseParticle.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
			GunBladeSwitchPhaseParticle.Play(withChildren: true);
		}
	}

	private void StopGunBladeSwitchPhaseParticle()
	{
		if (!(GunBladeSwitchPhaseParticle == null))
		{
			GunBladeSwitchPhaseParticle.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmitting);
		}
	}

	private void StartSummonToGunBladeShadow()
	{
		if (!(SummonToGunBladeShadowSprite == null))
		{
			float summonToGunBladeShadowTargetAlpha = GetSummonToGunBladeShadowTargetAlpha();
			if (summonToGunBladeShadowRoutine == null && (!SummonToGunBladeShadowSprite.enabled || !(SummonToGunBladeShadowSprite.color.a >= summonToGunBladeShadowTargetAlpha - 0.001f)))
			{
				UpdateSummonToGunBladeShadowTransform();
				SetSummonToGunBladeShadowAlpha(0f);
				SummonToGunBladeShadowSprite.enabled = false;
				StartSummonToGunBladeShadowFade(summonToGunBladeShadowTargetAlpha, GetSummonToGunBladeShadowFadeInDuration(), disableWhenFinished: false);
			}
		}
	}

	private void FadeOutSummonToGunBladeShadow()
	{
		FadeOutSummonToGunBladeShadow(GetSummonToGunBladeShadowFadeOutDuration());
	}

	private void FadeOutSummonToGunBladeShadow(float fadeOutDuration)
	{
		if (!(SummonToGunBladeShadowSprite == null))
		{
			StartSummonToGunBladeShadowFade(0f, Mathf.Max(0f, fadeOutDuration), disableWhenFinished: true);
		}
	}

	private void StopSummonToGunBladeShadowImmediately()
	{
		if (summonToGunBladeShadowRoutine != null)
		{
			StopCoroutine(summonToGunBladeShadowRoutine);
			summonToGunBladeShadowRoutine = null;
		}
		SetSummonToGunBladeShadowAlpha(0f);
		if (SummonToGunBladeShadowSprite != null)
		{
			SummonToGunBladeShadowSprite.enabled = false;
		}
	}

	private void StartSummonToGunBladeShadowFade(float targetAlpha, float duration, bool disableWhenFinished, float startDelay = 0f)
	{
		if (summonToGunBladeShadowRoutine != null)
		{
			StopCoroutine(summonToGunBladeShadowRoutine);
		}
		summonToGunBladeShadowRoutine = StartCoroutine(SummonToGunBladeShadowFadeRoutine(targetAlpha, duration, disableWhenFinished, startDelay));
	}

	private IEnumerator SummonToGunBladeShadowFadeRoutine(float targetAlpha, float duration, bool disableWhenFinished, float startDelay)
	{
		targetAlpha = Mathf.Clamp01(targetAlpha);
		startDelay = Mathf.Max(0f, startDelay);
		duration = Mathf.Max(0f, duration);
		if (startDelay > 0f)
		{
			yield return new WaitForSeconds(startDelay);
		}
		if (SummonToGunBladeShadowSprite == null)
		{
			summonToGunBladeShadowRoutine = null;
			yield break;
		}
		SummonToGunBladeShadowSprite.enabled = true;
		float startAlpha = SummonToGunBladeShadowSprite.color.a;
		if (duration <= 0f)
		{
			SetSummonToGunBladeShadowAlpha(targetAlpha);
		}
		else
		{
			float timer = 0f;
			while (SummonToGunBladeShadowSprite != null && timer < duration)
			{
				timer += Time.deltaTime;
				SetSummonToGunBladeShadowAlpha(Mathf.Lerp(startAlpha, targetAlpha, Mathf.Clamp01(timer / duration)));
				yield return null;
			}
		}
		if (SummonToGunBladeShadowSprite != null)
		{
			SetSummonToGunBladeShadowAlpha(targetAlpha);
			if (disableWhenFinished && targetAlpha <= 0f)
			{
				SummonToGunBladeShadowSprite.enabled = false;
			}
		}
		summonToGunBladeShadowRoutine = null;
	}

	private float GetSummonToGunBladeShadowFadeInDuration()
	{
		if (SummonToGunBladeShadowFadeInDuration >= 0f)
		{
			return Mathf.Max(0f, SummonToGunBladeShadowFadeInDuration);
		}
		float num = Mathf.Max(0f, SummonToGunBladeShadowFadeInSpeed);
		if (num <= 0f)
		{
			return 0f;
		}
		return GetSummonToGunBladeShadowTargetAlpha() / num;
	}

	private float GetSummonToGunBladeShadowFadeOutDuration()
	{
		if (SummonToGunBladeShadowSprite == null)
		{
			return 0f;
		}
		float num = Mathf.Max(0f, SummonToGunBladeShadowFadeOutSpeed);
		if (num <= 0f)
		{
			return 0f;
		}
		return SummonToGunBladeShadowSprite.color.a / num;
	}

	private void UpdateSummonToGunBladeShadowTransform()
	{
		if (!(SummonToGunBladeShadowTransform == null))
		{
			Vector3 position = ((LevelMgr.Inst != null && LevelMgr.Inst.CurrentRoomCtrller != null) ? LevelMgr.Inst.CurrentRoomCtrller.CenterPoint : base.transform.position);
			position.z = SummonToGunBladeShadowTransform.position.z;
			SummonToGunBladeShadowTransform.position = position;
			if (SummonToGunBladeShadowFitRoom && !(LevelMgr.Inst == null) && !(LevelMgr.Inst.CurrentRoomCtrller == null))
			{
				Vector2 roomScale = LevelMgr.Inst.CurrentRoomCtrller.RoomScale;
				float num = Mathf.Max(0f, SummonToGunBladeShadowScalePadding);
				Vector3 localScale = SummonToGunBladeShadowTransform.localScale;
				SummonToGunBladeShadowTransform.localScale = new Vector3(Mathf.Max(0.0001f, roomScale.x + num * 2f), Mathf.Max(0.0001f, roomScale.y + num * 2f), localScale.z);
			}
		}
	}

	private float GetSummonToGunBladeShadowTargetAlpha()
	{
		float num = SummonToGunBladeShadowTransparency;
		if (num > 1f)
		{
			num *= 0.01f;
		}
		return Mathf.Clamp01(num);
	}

	private void SetSummonToGunBladeShadowAlpha(float alpha)
	{
		if (!(SummonToGunBladeShadowSprite == null))
		{
			Color summonToGunBladeShadowColor = SummonToGunBladeShadowColor;
			summonToGunBladeShadowColor.a = Mathf.Clamp01(alpha);
			SummonToGunBladeShadowSprite.color = summonToGunBladeShadowColor;
			ResetSummonToGunBladeShadowMaterialColor();
		}
	}

	private void ResetSummonToGunBladeShadowMaterialColor()
	{
		if (SummonToGunBladeShadowSprite == null)
		{
			return;
		}
		Material material = SummonToGunBladeShadowSprite.material;
		if (!(material == null))
		{
			Color summonToGunBladeShadowColor = SummonToGunBladeShadowColor;
			summonToGunBladeShadowColor.a = 1f;
			if (material.HasProperty(GameConstManaged.shaderColorIndex))
			{
				material.SetColor(GameConstManaged.shaderColorIndex, summonToGunBladeShadowColor);
			}
			if (material.HasProperty(GameConstManaged.shaderBaseColorIndex))
			{
				material.SetColor(GameConstManaged.shaderBaseColorIndex, summonToGunBladeShadowColor);
			}
			if (material.HasProperty(Alpha))
			{
				material.SetFloat(Alpha, 1f);
			}
		}
	}

	private void HideEliteMarkForGunBladePhase()
	{
		StopEliteMarkParticlesEmitting();
		FadeEliteMarkSpriteAlpha(0f, EliteMarkFadeOutDuration);
	}

	private void RestoreEliteMarkForMixPhaseSwitch()
	{
		PlayEliteMarkParticles();
		FadeEliteMarkSpriteAlpha(1f, GetGunBladeToMixEliteMarkFadeInDuration());
	}

	private float GetGunBladeToMixEliteMarkFadeInDuration()
	{
		return Mathf.Max(Mathf.Max(0f, EliteMarkFadeInDuration), Mathf.Max(0f, GunBladeToMixEliteMarkFadeInDuration));
	}

	private void ResetEliteMarkPhaseSwitchVisuals()
	{
		eliteMarkSpriteAlphaTween?.Kill();
		eliteMarkSpriteAlphaTween = null;
		SetEliteMarkSpriteAlpha(1f);
		PlayEliteMarkParticles();
	}

	private void StopEliteMarkParticlesEmitting()
	{
		if (EliteMarkParticles == null)
		{
			return;
		}
		foreach (ParticleSystem eliteMarkParticle in EliteMarkParticles)
		{
			if (!(eliteMarkParticle == null))
			{
				eliteMarkParticle.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmitting);
			}
		}
	}

	private void PlayEliteMarkParticles()
	{
		if (EliteMarkParticles == null)
		{
			return;
		}
		foreach (ParticleSystem eliteMarkParticle in EliteMarkParticles)
		{
			if (!(eliteMarkParticle == null))
			{
				eliteMarkParticle.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
				eliteMarkParticle.Play(withChildren: true);
			}
		}
	}

	private void FadeEliteMarkSpriteAlpha(float targetAlpha, float duration)
	{
		if (EliteMarkSprite == null)
		{
			return;
		}
		eliteMarkSpriteAlphaTween?.Kill();
		targetAlpha = Mathf.Clamp01(targetAlpha);
		duration = Mathf.Max(0f, duration);
		if (duration <= 0f)
		{
			SetEliteMarkSpriteAlpha(targetAlpha);
			eliteMarkSpriteAlphaTween = null;
		}
		else
		{
			eliteMarkSpriteAlphaTween = DOVirtual.Float(EliteMarkSprite.color.a, targetAlpha, duration, SetEliteMarkSpriteAlpha).SetEase(Ease.Linear).OnComplete(delegate
			{
				eliteMarkSpriteAlphaTween = null;
			});
		}
	}

	private void SetEliteMarkSpriteAlpha(float alpha)
	{
		if (!(EliteMarkSprite == null))
		{
			Color color = EliteMarkSprite.color;
			color.a = Mathf.Clamp01(alpha);
			EliteMarkSprite.color = color;
		}
	}

	private void RestoreBossBodySpriteColorsForTest()
	{
		summonToGunBladeColorTween?.Kill();
		summonToGunBladeColorTween = null;
		ClearSummonToGunBladeBodyColorState();
		if (BossBodySprites == null)
		{
			return;
		}
		for (int i = 0; i < BossBodySprites.Count; i++)
		{
			SpriteRenderer spriteRenderer = BossBodySprites[i];
			if (!(spriteRenderer == null))
			{
				spriteRenderer.color = ((i < bossBodySpriteDefaultColors.Count) ? bossBodySpriteDefaultColors[i] : Color.white);
			}
		}
	}

	private void PlaySummonToGunBladeAngerAura()
	{
		AngerAura?.Play();
		StartCoroutine(PlayBoss56ChargeBurstSEAfterDelay(0.1f));
	}

	private IEnumerator PlayBoss56ChargeBurstSEAfterDelay(float delay)
	{
		if (delay > 0f)
		{
			yield return new WaitForSeconds(delay);
		}
		if (isSummonToGunBladePhaseSwitchRunning)
		{
			PlayBoss56ChargeBurstSE();
		}
	}

	private IEnumerator PlaySummonToGunBladeBodyDarkenRoutine()
	{
		summonToGunBladeColorTween?.Kill();
		CacheSummonToGunBladeBodyColorState();
		float num = Mathf.Max(0f, SummonToGunBladeDarkenDuration);
		if (num <= 0f)
		{
			SetSpineBodyBrightness(0f);
			for (int i = 0; i < summonToGunBladeColorSprites.Count; i++)
			{
				summonToGunBladeColorSprites[i].color = Color.black;
			}
			yield break;
		}
		summonToGunBladeColorTween = DOVirtual.Float(0f, 1f, num, delegate(float t)
		{
			SetSpineBodyBrightness(1f - t);
			for (int j = 0; j < summonToGunBladeColorSprites.Count; j++)
			{
				summonToGunBladeColorSprites[j].color = Color.Lerp(summonToGunBladeColorSourceColors[j], Color.black, t);
			}
		}).SetEase(Ease.Linear);
		yield return summonToGunBladeColorTween.WaitForCompletion();
		summonToGunBladeColorTween = null;
	}

	private IEnumerator PlaySummonToGunBladeBodyRestoreRoutine()
	{
		summonToGunBladeColorTween?.Kill();
		int spriteCount = Mathf.Min(summonToGunBladeColorSprites.Count, summonToGunBladeColorSourceColors.Count);
		float num = Mathf.Max(0f, SummonToGunBladeRestoreColorDuration);
		if (num <= 0f)
		{
			for (int i = 0; i < spriteCount; i++)
			{
				if (summonToGunBladeColorSprites[i] != null)
				{
					summonToGunBladeColorSprites[i].color = summonToGunBladeColorSourceColors[i];
				}
			}
			ClearSummonToGunBladeBodyColorState();
			yield break;
		}
		summonToGunBladeColorTween = DOVirtual.Float(0f, 1f, num, delegate(float t)
		{
			SetSpineBodyBrightness(t);
			for (int j = 0; j < spriteCount; j++)
			{
				if (!(summonToGunBladeColorSprites[j] == null))
				{
					summonToGunBladeColorSprites[j].color = Color.Lerp(Color.black, summonToGunBladeColorSourceColors[j], t);
				}
			}
		}).SetEase(Ease.Linear);
		yield return summonToGunBladeColorTween.WaitForCompletion();
		for (int k = 0; k < spriteCount; k++)
		{
			if (summonToGunBladeColorSprites[k] != null)
			{
				summonToGunBladeColorSprites[k].color = summonToGunBladeColorSourceColors[k];
			}
		}
		summonToGunBladeColorTween = null;
		ClearSummonToGunBladeBodyColorState();
	}

	private void PrepareSummonToGunBladeBodyRestoreAfterAnimationSwitch()
	{
		SetSpineBodyBrightness(0f);
		summonToGunBladeColorSprites.Clear();
		summonToGunBladeColorSourceColors.Clear();
		if (BossBodySprites != null)
		{
			for (int i = 0; i < BossBodySprites.Count; i++)
			{
				SpriteRenderer spriteRenderer = BossBodySprites[i];
				if (!(spriteRenderer == null))
				{
					AddSummonToGunBladeColorSprite(spriteRenderer, GetBossBodySpriteDefaultColor(i, spriteRenderer));
				}
			}
		}
		AddSummonToGunBladeColorSprite(RightHandBladeSprite, (RightHandBladeSprite == null) ? Color.white : RightHandBladeSprite.color);
		AddSummonToGunBladeGearColorSprites(RHandBladeTransform);
		AddSummonToGunBladeGearColorSprites(LHandPistolTransform);
		for (int j = 0; j < summonToGunBladeColorSprites.Count; j++)
		{
			if (summonToGunBladeColorSprites[j] != null)
			{
				summonToGunBladeColorSprites[j].color = Color.black;
			}
		}
	}

	private void CacheSummonToGunBladeBodyColorState()
	{
		summonToGunBladeColorSprites.Clear();
		summonToGunBladeColorSourceColors.Clear();
		if (BossBodySprites == null)
		{
			return;
		}
		foreach (SpriteRenderer bossBodySprite in BossBodySprites)
		{
			if (!(bossBodySprite == null))
			{
				AddSummonToGunBladeColorSprite(bossBodySprite, bossBodySprite.color);
			}
		}
	}

	private void AddSummonToGunBladeGearColorSprites(Transform gearRoot)
	{
		if (gearRoot == null)
		{
			return;
		}
		SpriteRenderer[] componentsInChildren = gearRoot.GetComponentsInChildren<SpriteRenderer>(includeInactive: true);
		foreach (SpriteRenderer spriteRenderer in componentsInChildren)
		{
			if (!(spriteRenderer == null))
			{
				AddSummonToGunBladeColorSprite(spriteRenderer, spriteRenderer.color);
			}
		}
	}

	private void AddSummonToGunBladeColorSprite(SpriteRenderer sprite, Color targetColor)
	{
		if (!(sprite == null) && summonToGunBladeColorSprites.IndexOf(sprite) < 0)
		{
			summonToGunBladeColorSprites.Add(sprite);
			summonToGunBladeColorSourceColors.Add(targetColor);
		}
	}

	private Color GetBossBodySpriteDefaultColor(int index, SpriteRenderer fallbackSprite)
	{
		if (index >= 0 && index < bossBodySpriteDefaultColors.Count)
		{
			return bossBodySpriteDefaultColors[index];
		}
		if (!(fallbackSprite == null))
		{
			return fallbackSprite.color;
		}
		return Color.white;
	}

	private void ClearSummonToGunBladeBodyColorState()
	{
		SetSpineBodyBrightness(1f);
		summonToGunBladeColorSprites.Clear();
		summonToGunBladeColorSourceColors.Clear();
	}

	private void SetSpineBodyBrightness(float brightness)
	{
		Skeleton skeleton = base.SAnima.Skeleton;
		skeleton.R = brightness;
		skeleton.G = brightness;
		skeleton.B = brightness;
	}

	private void RegisterPhaseSwitchProtection()
	{
		if (!isPhaseSwitchProtectionActive)
		{
			UnitProperty_Dots componentData = GetComponentData<UnitProperty_Dots>();
			phaseSwitchPreviousCcEnabled = base.CC_Self.enabled;
			phaseSwitchPreviousCanBeTarget = componentData.CanBeTarget;
			phaseSwitchPreviousCanTouch = (isTeleportLandingRecoveryActive ? teleportLandingPreviousCanTouch : componentData.CanTouch);
			base.CC_Self.enabled = false;
			SetDotsCCEnable(isOpen: false);
			componentData.InvincibleRegister();
			componentData.CanBeTarget = false;
			componentData.CanTouch = false;
			SetComponentData(componentData);
			isPhaseSwitchProtectionActive = true;
		}
	}

	private void RestorePhaseSwitchProtection()
	{
		if (isPhaseSwitchProtectionActive)
		{
			base.CC_Self.enabled = phaseSwitchPreviousCcEnabled;
			SetDotsCCEnable(phaseSwitchPreviousCcEnabled);
			UnitProperty_Dots componentData = GetComponentData<UnitProperty_Dots>();
			componentData.InvincibleUnregister();
			componentData.CanBeTarget = phaseSwitchPreviousCanBeTarget;
			componentData.CanTouch = phaseSwitchPreviousCanTouch && !isTeleportLandingRecoveryActive;
			SetComponentData(componentData);
			isPhaseSwitchProtectionActive = false;
		}
	}

	private void RegisterSummonToGunBladePlayerProtection()
	{
		if (!isSummonToGunBladePlayerInvincibleActive && !(PlayerMgr.Inst == null) && PlayerMgr.Inst.TryGetPlayerPpt(out var _))
		{
			PlayerMgr.Inst.InvincibleRegister();
			isSummonToGunBladePlayerInvincibleActive = true;
		}
	}

	private void RestoreSummonToGunBladePlayerProtection()
	{
		if (isSummonToGunBladePlayerInvincibleActive)
		{
			if (PlayerMgr.Inst != null)
			{
				PlayerMgr.Inst.InvincibleUnregister();
			}
			isSummonToGunBladePlayerInvincibleActive = false;
		}
	}

	private void UpdateBattleActionTransition()
	{
		if (currentSkill != 0 || isWaitingGunBladeToMixPhaseSwitchStart || (TestActionType != 0 && !TestActionTypeContinueToNextPhase))
		{
			return;
		}
		switch (currentActionType)
		{
		case Boss56ActionType.SummonElite:
			if (ShouldSwitchFromSummonEliteToGunBlade())
			{
				StartPhaseSwitch(Boss56ActionType.GunBlade);
			}
			break;
		case Boss56ActionType.GunBlade:
			if (ShouldSwitchFromGunBladeToMix())
			{
				StartGunBladeToMixPhaseSwitchAfterDelay();
			}
			break;
		default:
			throw new ArgumentOutOfRangeException();
		case Boss56ActionType.None:
		case Boss56ActionType.Mix:
			break;
		}
	}

	private bool ShouldSwitchFromSummonEliteToGunBlade()
	{
		if (IsSummonEliteHpBelowGunBladeSwitchPercent())
		{
			summonEliteHpGunBladeSwitchTriggered = true;
		}
		int num = ((SummonEliteSkillCountToGunBlade > 0) ? SummonEliteSkillCountToGunBlade : Phase2SummonEliteSkillPool.Count);
		if (num <= 0 || Phase2SummonEliteSkillCounter < num)
		{
			return summonEliteHpGunBladeSwitchTriggered;
		}
		return true;
	}

	private bool IsSummonEliteHpBelowGunBladeSwitchPercent()
	{
		if (summonEliteHpGunBladeSwitchTriggered || SummonEliteHpPercentToGunBlade <= 0f)
		{
			return false;
		}
		UnitProperty_Dots componentData = GetComponentData<UnitProperty_Dots>();
		if (componentData.unitCfg.maxHP <= 0.0)
		{
			return false;
		}
		float num = ((SummonEliteHpPercentToGunBlade > 1f) ? (SummonEliteHpPercentToGunBlade / 100f) : SummonEliteHpPercentToGunBlade);
		return componentData.unitCfg.currentHP / componentData.unitCfg.maxHP <= num;
	}

	private bool ShouldSwitchFromGunBladeToMix()
	{
		if (IsGunBladeHpBelowMixSwitchPercent())
		{
			gunBladeHpMixSwitchTriggered = true;
		}
		int num = ((GunBladeSkillCountToMix > 0) ? GunBladeSkillCountToMix : Phase2GunBladeSkillPool.Count);
		if (num <= 0 || Phase2GunBladeSkillCounter < num)
		{
			return gunBladeHpMixSwitchTriggered;
		}
		return true;
	}

	private bool IsGunBladeHpBelowMixSwitchPercent()
	{
		if (gunBladeHpMixSwitchTriggered || GunBladeHpPercentToMix <= 0f)
		{
			return false;
		}
		UnitProperty_Dots componentData = GetComponentData<UnitProperty_Dots>();
		if (componentData.unitCfg.maxHP <= 0.0)
		{
			return false;
		}
		float num = ((GunBladeHpPercentToMix > 1f) ? (GunBladeHpPercentToMix / 100f) : GunBladeHpPercentToMix);
		return componentData.unitCfg.currentHP / componentData.unitCfg.maxHP <= num;
	}

	private void StartGunBladeToMixPhaseSwitchAfterDelay()
	{
		if (!isWaitingGunBladeToMixPhaseSwitchStart && currentActionType != Boss56ActionType.SwitchPhase_GunBladeToMix)
		{
			float num = Mathf.Max(0f, GunBladeToMixPhaseSwitchStartDelay);
			if (num <= 0f)
			{
				StartGunBladeToMixPhaseSwitch();
				return;
			}
			phaseSwitchTargetActionType = Boss56ActionType.Mix;
			currentSkill = Boss56SkillType.None;
			skillTimer = 0f;
			skillEnterTimer = 0f;
			isWaitingGunBladeToMixPhaseSwitchStart = true;
			gunBladeToMixStartDelayRoutine = StartCoroutine(GunBladeToMixPhaseSwitchStartDelayRoutine(num));
		}
	}

	private IEnumerator GunBladeToMixPhaseSwitchStartDelayRoutine(float delay)
	{
		yield return new WaitForSeconds(delay);
		gunBladeToMixStartDelayRoutine = null;
		isWaitingGunBladeToMixPhaseSwitchStart = false;
		if (stopActionByStageClear || bossState != Boss56State.Battle || currentActionType != Boss56ActionType.GunBlade || currentSkill != 0)
		{
			if (phaseSwitchTargetActionType == Boss56ActionType.Mix)
			{
				phaseSwitchTargetActionType = Boss56ActionType.None;
			}
		}
		else
		{
			StartGunBladeToMixPhaseSwitch();
		}
	}

	private void StopGunBladeToMixStartDelay()
	{
		if (gunBladeToMixStartDelayRoutine != null)
		{
			StopCoroutine(gunBladeToMixStartDelayRoutine);
			gunBladeToMixStartDelayRoutine = null;
		}
		isWaitingGunBladeToMixPhaseSwitchStart = false;
		if (phaseSwitchTargetActionType == Boss56ActionType.Mix && currentActionType != Boss56ActionType.SwitchPhase_GunBladeToMix)
		{
			phaseSwitchTargetActionType = Boss56ActionType.None;
		}
	}

	private void StartGunBladeToMixPhaseSwitch()
	{
		StopGunBladeToMixStartDelay();
		phaseSwitchTargetActionType = Boss56ActionType.Mix;
		currentActionType = Boss56ActionType.SwitchPhase_GunBladeToMix;
		currentSkillActionType = Boss56ActionType.SummonElite;
		currentSkill = Boss56SkillType.None;
		skillTimer = 0f;
		skillEnterTimer = 0f;
		gunBladeToMixPhaseSwitchRecoverVisualsStarted = false;
		BossEnterState(Boss56State.PhaseSwitch);
		StartGunBladeToMixPhaseSwitchVisuals();
	}

	private void StartGunBladeToMixPhaseSwitchVisuals()
	{
		SetMove(Vector3.zero, instantLerp: true);
		FaceToPlayer();
		UpdateFaceDirection();
		RegisterPhaseSwitchProtection();
		PlayAnimation(AnimationActions.UseRemote);
		PlayGunBladeToMixChargeParticle();
	}

	private void StartGunBladeToMixPhaseSwitchRecoverVisualsByRemoteEvent()
	{
		if (bossState == Boss56State.PhaseSwitch && currentActionType == Boss56ActionType.SwitchPhase_GunBladeToMix && phaseSwitchTargetActionType == Boss56ActionType.Mix)
		{
			StartGunBladeToMixPhaseSwitchRecoverVisuals();
		}
	}

	private void StartGunBladeToMixPhaseSwitchRecoverVisuals()
	{
		if (!gunBladeToMixPhaseSwitchRecoverVisualsStarted)
		{
			gunBladeToMixPhaseSwitchRecoverVisualsStarted = true;
			FadeOutSummonToGunBladeShadow(Mathf.Max(0f, GunBladeToMixShadowFadeOutDuration));
			RestoreEliteMarkForMixPhaseSwitch();
		}
	}

	private void StopGunBladeToMixPhaseSwitchVisuals()
	{
		RestorePhaseSwitchProtection();
		StopParticle(ChargeParticle);
		gunBladeToMixPhaseSwitchRecoverVisualsStarted = false;
	}

	private float GetGunBladeToMixPhaseSwitchDuration()
	{
		float num = Mathf.Max(Mathf.Max(0f, GunBladeToMixShadowFadeOutDuration), GetGunBladeToMixEliteMarkFadeInDuration());
		float b = 0.76f + num + Mathf.Max(0f, GunBladeToMixHoldAfterRecoverDuration);
		return Mathf.Max(Mathf.Max(0f, GunBladeToMixPhaseSwitchDuration), b);
	}

	private void PlayGunBladeToMixChargeParticle()
	{
		if (!(ChargeParticle == null))
		{
			ChargeParticle.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
			ChargeParticle.Play(withChildren: true);
		}
	}

	private void UpdateBossP2SkillState()
	{
		skillTimer += Time.deltaTime;
		switch (currentSkill)
		{
		case Boss56SkillType.E51CannonWave:
			if (TCB_WaveCount >= TCB_TargetWave)
			{
				TCB_DroneList.RemoveAll((Boss56Elite51Bomb drone) => drone == null || !drone.gameObject.activeInHierarchy);
				if (TCB_DroneList.Count > 0)
				{
					TCB_FinalWaveEndTimer = 0f;
					break;
				}
				TCB_FinalWaveEndTimer += Time.deltaTime;
				if (TCB_FinalWaveEndTimer >= Mathf.Max(0f, TCB_FinalWaveEndDelay))
				{
					EndCurrentCastingSkill();
				}
				break;
			}
			TCB_ShootTimer += Time.deltaTime;
			if (TCB_ShootTimer >= TCB_ShootInterval)
			{
				TCB_ShootTimer -= TCB_ShootInterval;
				if (TCB_ShootCount == 0)
				{
					TCB_CenterPoint = PlayerMgr.Inst.PlayerPoint;
				}
				Vector3 vector8 = new Vector3(TCB_IsHorizontal ? 1 : 0, (!TCB_IsHorizontal) ? 1 : 0, 0f) * TCB_DroneDir;
				Vector3 vector9 = TCB_CenterPoint + Tool2D.GetDir(vector8, 90f) * TCB_ShootCount * TCB_DroneSideDistance + vector8 * TCB_DroneSpawnDistance;
				TCB_ToCenterVector = vector8 * TCB_DroneSpawnDistance;
				CreateTeammateTeleportEffect(vector9 + Vector3.up * 0.5f, vector8, 1.5f);
				Boss56Elite51Bomb component6 = ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss56_Bombardment", vector9).GetComponent<Boss56Elite51Bomb>();
				component6.InitialData(myPpt.myEntity, -vector8, (TCB_ShootCount == 0) ? TCB_NewWaveBonusWaitTime : 0f, TCB_BombDamageRange);
				TCB_DroneList.Add(component6);
				if (TCB_ShootCount == 0)
				{
					TCB_NewWaveFirstDrone = component6.gameObject;
				}
				if (TCB_ShootCount != 0)
				{
					vector8 = new Vector3(TCB_IsHorizontal ? 1 : 0, (!TCB_IsHorizontal) ? 1 : 0, 0f) * TCB_DroneDir;
					vector9 = TCB_CenterPoint + Tool2D.GetDir(vector8, -90f) * TCB_ShootCount * TCB_DroneSideDistance + vector8 * TCB_DroneSpawnDistance;
					CreateTeammateTeleportEffect(vector9 + Vector3.up * 0.5f, vector8, 1.5f);
					component6 = ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss56_Bombardment", vector9).GetComponent<Boss56Elite51Bomb>();
					component6.InitialData(myPpt.myEntity, -vector8, 0f, TCB_BombDamageRange);
					TCB_DroneList.Add(component6);
				}
				TCB_ShootCount++;
				TCB_DroneDir *= -1;
				if (TCB_ShootCount >= 2)
				{
					TCB_ShootCount = 0;
					TCB_WaveCount++;
					TCB_IsHorizontal = !TCB_IsHorizontal;
				}
			}
			break;
		case Boss56SkillType.E53RotateBall:
		{
			TWR_ShootTimer += Time.deltaTime;
			if (TWR_SkillStage == 0 && TWR_ShootTimer >= TWR_FirstWaveShootTime)
			{
				TWR_ShootTimer -= TWR_FirstWaveShootTime;
				Vector3 vector2 = new Vector3(0f, TWR_FWVerticalDistance, 0f);
				Boss56Elite53RotateBall component2 = ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss56_RingWalker", base.transform.position + vector2).GetComponent<Boss56Elite53RotateBall>();
				component2.InitializeData(myPpt.myEntity, isClockWiseRotate: true, TWR_NormalBallRotateSpeed);
				TWR_DroneList.Add(component2);
				CreateTeammateTeleportEffect(base.transform.position + vector2, -vector2, 1f);
				vector2 = new Vector3(0f, 0f - TWR_FWVerticalDistance, 0f);
				component2 = ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss56_RingWalker", base.transform.position + vector2).GetComponent<Boss56Elite53RotateBall>();
				component2.InitializeData(myPpt.myEntity, isClockWiseRotate: false, TWR_NormalBallRotateSpeed);
				TWR_DroneList.Add(component2);
				CreateTeammateTeleportEffect(base.transform.position + vector2, -vector2, 1f);
				TWR_SkillStage++;
			}
			if (TWR_SkillStage == 1 && TWR_ShootTimer >= TWR_SecondsWaveShootTime)
			{
				TWR_ShootTimer -= TWR_SecondsWaveShootTime;
				PlayAnimation(AnimationActions.UseRemote);
				Vector3 vector3 = new Vector3(TWR_SWHorizontalDistance, 0f, 0f);
				Boss56Elite53RotateBall component3 = ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss56_RingWalker", base.transform.position + vector3).GetComponent<Boss56Elite53RotateBall>();
				component3.InitializeData(myPpt.myEntity, isClockWiseRotate: true, TWR_NormalBallRotateSpeed);
				TWR_DroneList.Add(component3);
				CreateTeammateTeleportEffect(base.transform.position + vector3, -vector3, 1f);
				vector3 = new Vector3(0f - TWR_SWHorizontalDistance, 0f, 0f);
				component3 = ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss56_RingWalker", base.transform.position + vector3).GetComponent<Boss56Elite53RotateBall>();
				component3.InitializeData(myPpt.myEntity, isClockWiseRotate: false, TWR_NormalBallRotateSpeed);
				TWR_DroneList.Add(component3);
				CreateTeammateTeleportEffect(base.transform.position + vector3, -vector3, 1f);
				TWR_SkillStage++;
			}
			if (TWR_SkillStage == 2 && TWR_ShootTimer >= TWR_FinalWaveShootTime)
			{
				SelfTeleport(Tool2D.GetNavMeshPointIngoreZ(LevelMgr.Inst.CurrentRoomCtrller.CenterPoint + new Vector3(0f, 3f, 0f)), "Idle_NoWeapon");
				StartCoroutine(TWR_DelayPlayAnimation(0.4f));
				for (int j = 0; j < TWR_DroneList.Count; j++)
				{
					Boss56Elite53RotateBall boss56Elite53RotateBall = TWR_DroneList[j];
					Vector3 position = base.transform.position;
					switch (j)
					{
					case 0:
						position += new Vector3((0f - TWR_TWSquareLength.x) / 2f, TWR_TWSquareLength.y / 2f, 0f);
						boss56Elite53RotateBall.ApplyOneShootCount(isClockWise: true, TWR_FinalWaveBallRotateSpeed);
						break;
					case 1:
						position += new Vector3(TWR_TWSquareLength.x / 2f, TWR_TWSquareLength.y / 2f, 0f);
						boss56Elite53RotateBall.ApplyOneShootCount(isClockWise: false, TWR_FinalWaveBallRotateSpeed);
						break;
					case 2:
						position += new Vector3((0f - TWR_TWSquareLength.x) / 2f * TWR_TWBottomLineLengthRatio, (0f - TWR_TWSquareLength.y) / 2f, 0f);
						boss56Elite53RotateBall.ApplyOneShootCount(isClockWise: true, TWR_FinalWaveBallRotateSpeed);
						break;
					case 3:
						position += new Vector3(TWR_TWSquareLength.x / 2f * TWR_TWBottomLineLengthRatio, (0f - TWR_TWSquareLength.y) / 2f, 0f);
						boss56Elite53RotateBall.ApplyOneShootCount(isClockWise: false, TWR_FinalWaveBallRotateSpeed);
						break;
					}
					boss56Elite53RotateBall.transform.DOMove(position, 0.5f);
				}
				TWR_SkillStage++;
			}
			if (TWR_SkillStage != 3 || !(TWR_ShootTimer >= TWR_SkillDuration))
			{
				break;
			}
			Vector3 roomCornerPoint = Tool2D.GetRoomCornerPoint(MapCornerType.MiddleCenter);
			foreach (Boss56Elite53RotateBall tWR_Drone in TWR_DroneList)
			{
				Vector3 position2 = tWR_Drone.transform.position;
				CreateTeammateTeleportEffect(position2, (position2 - roomCornerPoint).normalized, 1f);
				Boss56EliteProjectionTransition.Recycle(tWR_Drone.gameObject);
			}
			TWR_DroneList.Clear();
			EndCurrentCastingSkill();
			break;
		}
		case Boss56SkillType.E50BombWave:
		{
			if (skillTimer <= TPB_StartSummonAt)
			{
				break;
			}
			if (!TPB_IsCannonSpawn)
			{
				TPB_IsCannonSpawn = true;
				Vector3 centerPoint = LevelMgr.Inst.CurrentRoomCtrller.CenterPoint;
				float num2 = LevelMgr.Inst.CurrentRoomCtrller.roomCfg.theme8Width;
				int num3 = Mathf.CeilToInt((float)LevelMgr.Inst.CurrentRoomCtrller.roomCfg.theme8Height / 2f / TPB_SpawnDistance);
				bool flag = PlayerMgr.Inst.PlayerPoint.x >= centerPoint.x;
				int num4 = Mathf.FloorToInt(num2 / 2f / TPB_BombSpawnDistance) + 1;
				for (int k = 0; k < Mathf.Min(2, num3); k++)
				{
					List<float> list2 = new List<float>();
					for (int l = k; l < num3; l += 2)
					{
						list2.Add(TPB_FirstWaveDelayShootInterval + TPB_SecondWaveBonusDelayShootInterval * (float)l);
					}
					int num5 = (flag ? 1 : (-1));
					Vector3 vector4 = (flag ? Vector3.right : Vector3.left);
					for (int m = 1 - num3; m < num3; m++)
					{
						Vector3 vector5 = centerPoint + new Vector3(num2 / 2f * (float)num5, TPB_SpawnDistance * (float)m, 0f);
						Boss56_Elite50Bomb component4 = ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss56_ProjectileBoomber", vector5).GetComponent<Boss56_Elite50Bomb>();
						CreateTeammateTeleportEffect(vector5, (m < 0) ? (-vector4) : vector4, 1f);
						List<Vector3> list3 = new List<Vector3>();
						for (int n = 0; n <= num4; n++)
						{
							list3.Add(vector5 + new Vector3((0f - TPB_BombSpawnDistance) * 2f * ((float)n + TPB_FirstBombToShooterDistanceRatio) * (float)num5, 0f, 0f));
						}
						component4.InitialData(myPpt.myEntity, list3, TPB_ShootInterval, TPB_LandTime, TPB_BombDamageRange, list2);
						TPB_DroneList.Add(component4);
					}
					flag = !flag;
				}
			}
			if (!(skillTimer >= TPB_SkillDuration))
			{
				break;
			}
			float x = Tool2D.GetRoomCornerPoint(MapCornerType.MiddleCenter).x;
			foreach (Boss56_Elite50Bomb tPB_Drone in TPB_DroneList)
			{
				Vector3 position3 = tPB_Drone.transform.position;
				CreateTeammateTeleportEffect(position3, (position3.x >= x) ? Vector3.right : Vector3.left, 1f);
				Boss56EliteProjectionTransition.Recycle(tPB_Drone.gameObject);
			}
			TPB_DroneList.Clear();
			EndCurrentCastingSkill();
			break;
		}
		case Boss56SkillType.E57MissileWave:
			if (skillTimer <= TTM_MechSpawnAt)
			{
				break;
			}
			if (skillTimer >= TTM_SkillDuration)
			{
				EndCurrentCastingSkill();
				break;
			}
			if (TTM_HMechList.Count <= 0)
			{
				Vector3 vector11 = LevelMgr.Inst.CurrentRoomCtrller.CenterPoint + TTM_E57ShiftPos - new Vector3(0f, TTM_HMechSpawnRadius, 0f);
				float x2 = Tool2D.GetRoomCornerPoint(MapCornerType.MiddleCenter).x;
				for (int num10 = 0; num10 < TTM_HMechSideSpawnCount; num10++)
				{
					Vector3 vector12 = vector11 + Tool2D.GetDir(TTM_HMechSpawnAngleGap * (0.5f + (float)num10)) * TTM_HMechSpawnRadius;
					Boss56Elite57Shooter component8 = ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss56_TinymissileShooter", vector12).GetComponent<Boss56Elite57Shooter>();
					bool flag3 = vector12.x >= x2;
					component8.SetFacing(flag3);
					CreateTeammateTeleportEffect(vector12 + Vector3.up * 0.5f, flag3 ? Vector3.left : Vector3.right, 1.2f);
					TTM_HMechList.Insert(0, component8);
					vector12 = vector11 + Tool2D.GetDir(TTM_HMechSpawnAngleGap * (-0.5f - (float)num10)) * TTM_HMechSpawnRadius;
					component8 = ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss56_TinymissileShooter", vector12).GetComponent<Boss56Elite57Shooter>();
					flag3 = vector12.x >= x2;
					component8.SetFacing(flag3);
					CreateTeammateTeleportEffect(vector12 + Vector3.up * 0.5f, flag3 ? Vector3.left : Vector3.right, 1.2f);
					TTM_HMechList.Add(component8);
				}
			}
			if (skillTimer <= TTM_MechSpawnAt + TTM_CWStartShootAt)
			{
				break;
			}
			TTM_CWMachShootTimer += Time.deltaTime;
			if (TTM_CWMachShootTimer >= TTM_CWMachShootVisualEffectInterval)
			{
				TTM_CWMachShootTimer -= TTM_CWMachShootVisualEffectInterval;
				for (int num11 = 0; num11 < 6; num11++)
				{
					TTM_HMechList[num11].CastVerticalAttack(Vector3.zero, Vector3.zero, 0f);
				}
			}
			TTM_CWShootTimer += Time.deltaTime;
			if (TTM_CWShootTimer >= TTM_CWShootInterval)
			{
				TTM_CWShootTimer -= TTM_CWShootInterval;
				Vector3 normalized2 = new Vector3((!TTM_CWIsShootFromLeftSide) ? 1 : (-1), 1f, 0f).normalized;
				Vector3 self = PlayerMgr.Inst.PlayerPoint + normalized2 * TTM_CWToPlayerBaseTime * TTM_CWWaveMoveSpeed + Tool2D.GetDir(normalized2, 90f) * UnityEngine.Random.Range(0f - TTM_CWMaxInitialShift, TTM_CWMaxInitialShift);
				normalized2 *= TTM_CWWaveMoveSpeed;
				TTM_CWDataList.Add((TTM_CWWaveDuration, self.IgnoreZ(), -normalized2, 0f, 3));
				TTM_CWIsEvenAttack = !TTM_CWIsEvenAttack;
				TTM_CWIsShootFromLeftSide = UnityEngine.Random.Range(0f, 1f) >= 0.5f;
			}
			break;
		case Boss56SkillType.E56MissileChain:
		{
			if (skillTimer <= TDC_StartSummonAt)
			{
				break;
			}
			if (TDC_DogList.Count == 0)
			{
				for (int num6 = 0; num6 < 6; num6++)
				{
					Vector3 vector6 = base.transform.position;
					switch (num6)
					{
					case 0:
						vector6 = Tool2D.GetRoomCornerPoint(MapCornerType.UpperLeft);
						break;
					case 1:
						vector6 = Tool2D.GetRoomCornerPoint(MapCornerType.UpperRight);
						break;
					case 2:
						vector6 = Tool2D.GetRoomCornerPoint(MapCornerType.LowerLeft);
						break;
					case 3:
						vector6 = Tool2D.GetRoomCornerPoint(MapCornerType.LowerRight);
						break;
					case 4:
						vector6 = Tool2D.GetRoomCornerPoint(MapCornerType.MiddleLeft);
						break;
					case 5:
						vector6 = Tool2D.GetRoomCornerPoint(MapCornerType.MiddleRight);
						break;
					}
					Boss56Elite56DogShooter component5 = ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss56_DogCombo", vector6).GetComponent<Boss56Elite56DogShooter>();
					CreateTeammateTeleportEffect(vector6 + Vector3.up * 0.5f, (vector6.x >= Tool2D.GetRoomCornerPoint(MapCornerType.MiddleCenter).x) ? Vector3.left : Vector3.right, 1.2f);
					component5.InitialOwnerData(myPpt.myEntity);
					TDC_DogList.Add(component5);
				}
			}
			bool flag2 = false;
			TDC_ShootTimer += Time.deltaTime;
			if (TDC_CurrentWave < TDC_ShootTotalWave && TDC_ShootTimer >= TDC_WaveInterval)
			{
				TDC_ShootTimer -= TDC_WaveInterval;
				for (int num7 = 0; num7 < TDC_DogList.Count; num7++)
				{
					if (TDC_GiantBombWave.Contains(TDC_CurrentWave) && num7 < 4)
					{
						Vector3 centerPoint2 = LevelMgr.Inst.CurrentRoomCtrller.CenterPoint;
						Vector3 vector7 = default(Vector3);
						switch (num7)
						{
						case 0:
							vector7 = new Vector3(1f, 1f, 0f).normalized;
							break;
						case 1:
							vector7 = new Vector3(1f, -1f, 0f).normalized;
							break;
						case 2:
							vector7 = new Vector3(-1f, 1f, 0f).normalized;
							break;
						case 3:
							vector7 = new Vector3(-1f, -1f, 0f).normalized;
							break;
						}
						flag2 = true;
						centerPoint2 += vector7 * TDC_GiantBombToCenterDistance;
						TDC_DogList[num7].ShootGiantBomb(centerPoint2, 0.5f);
					}
					else
					{
						TDC_DogList[num7].ShootSplitBomb();
						TDC_DogList[num7].SetCannonShiftAngle((float)UnityEngine.Random.Range(-1, 2) * TDC_MissileMaxAngleShift);
					}
				}
				TDC_CurrentWave++;
			}
			if (flag2)
			{
				PlayAnimation(AnimationActions.UseRemote);
			}
			if (TDC_CurrentWave >= TDC_ShootTotalWave && TDC_ShootTimer >= TDC_AfterFinalWaveDelayDestroyDogTime)
			{
				EndCurrentCastingSkill();
			}
			break;
		}
		case Boss56SkillType.E55HexAttackCombo:
			if (THC_Phase != 0)
			{
				PrewarmE55SkillStep();
			}
			THC_SpawnWaveTimer += Time.deltaTime;
			if (THC_Phase == E55Phase.FirstWave && THC_SpawnWaveTimer >= THC_FirstWaveTime)
			{
				THC_SpawnWaveTimer -= THC_FirstWaveTime;
				Vector3 playerPoint = PlayerMgr.Inst.PlayerPoint;
				for (int num15 = 0; num15 < 3; num15++)
				{
					Vector3 vector15 = Tool2D.GetDir(THC_BaseAngle + (float)(120 * num15)) * THC_FirstWaveDistance;
					Vector3 vector16 = playerPoint + vector15;
					Boss56E55HexShooter component10 = ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss56_TeleShooter", vector16).GetComponent<Boss56E55HexShooter>();
					CreateTeammateTeleportEffect(vector16 + Vector3.up * 0.3f, vector15.normalized, 1f);
					component10.InitialData(myPpt.myEntity, playerPoint);
					component10.CastCatchSkill();
					THC_DroneList.Add(component10);
				}
				THC_BaseAngle += 60f;
				THC_Phase = E55Phase.WaitForSecondTeleportWarning;
			}
			if (THC_Phase == E55Phase.WaitForSecondTeleportWarning && THC_SpawnWaveTimer >= THC_SecondWaveTime - THC_DroneList[0].TeleportWaitTime)
			{
				THC_SecondWaveCenter = PlayerMgr.Inst.PlayerPoint;
				PrepareE55TeleportWarnings(THC_SecondWaveCenter, THC_BaseAngle + 60f, THC_SecondWaveDistance * 2f);
				THC_Phase = E55Phase.SecondTeleport;
			}
			if (THC_Phase == E55Phase.SecondTeleport)
			{
				if (THC_SpawnWaveTimer < THC_SecondWaveTime)
				{
					UpdateE55TeleportWarnings(THC_SecondWaveTime - THC_SpawnWaveTimer);
					break;
				}
				THC_SpawnWaveTimer -= THC_SecondWaveTime;
				for (int num16 = 0; num16 < 3; num16++)
				{
					Boss56E55HexShooter boss56E55HexShooter = THC_DroneList[num16];
					boss56E55HexShooter.CompleteTeleport();
					boss56E55HexShooter.CastHexSkill();
				}
				for (int num17 = 0; num17 < 3; num17++)
				{
					Vector3 vector17 = Tool2D.GetDir(THC_BaseAngle + (float)(120 * num17)) * THC_SecondWaveDistance;
					Vector3 vector18 = THC_SecondWaveCenter - vector17;
					Boss56E55HexShooter component11 = ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss56_TeleShooter", vector18).GetComponent<Boss56E55HexShooter>();
					CreateTeammateTeleportEffect(vector18 + Vector3.up * 0.3f, vector17.normalized, 1f);
					component11.InitialData(myPpt.myEntity, THC_SecondWaveCenter);
					component11.CastCatchSkill();
					THC_DroneList.Add(component11);
				}
				THC_Phase = E55Phase.WaitForFinalTeleportWarning;
			}
			if (THC_Phase == E55Phase.WaitForFinalTeleportWarning && THC_SpawnWaveTimer >= THC_FinalWaveStartMoveTime - THC_DroneList[0].TeleportWaitTime)
			{
				PrepareE55TeleportWarnings(PlayerMgr.Inst.PlayerPoint, 0f, THC_FinalWaveDistance);
				THC_Phase = E55Phase.FinalTeleport;
			}
			if (THC_Phase == E55Phase.FinalTeleport)
			{
				if (THC_SpawnWaveTimer < THC_FinalWaveStartMoveTime)
				{
					UpdateE55TeleportWarnings(THC_FinalWaveStartMoveTime - THC_SpawnWaveTimer);
					break;
				}
				THC_SpawnWaveTimer -= THC_FinalWaveStartMoveTime;
				float moveDuration = THC_FinalWaveTime - THC_FinalWaveStartMoveTime - 0.05f;
				for (int num18 = 0; num18 < 6; num18++)
				{
					Boss56E55HexShooter boss56E55HexShooter2 = THC_DroneList[num18];
					Vector3 position4 = boss56E55HexShooter2.transform.position;
					Vector3 vector19 = boss56E55HexShooter2.CompleteTeleport(moveDuration);
					CreateTeammateTeleportEffect(position4 + Vector3.up * 0.3f, (position4 - vector19).normalized, 1f);
				}
				THC_Phase = E55Phase.FinalAttack;
			}
			if (THC_Phase == E55Phase.FinalAttack && THC_SpawnWaveTimer >= THC_FinalWaveTime)
			{
				THC_SpawnWaveTimer -= THC_FinalWaveTime;
				for (int num19 = 0; num19 < 6; num19++)
				{
					THC_DroneList[num19].CastHexSkill(THC_FinalWaveDistance);
				}
				THC_Phase = E55Phase.Finish;
			}
			if (THC_Phase == E55Phase.Finish && THC_SpawnWaveTimer >= THC_AfterFinalWaveDelayEndTime)
			{
				EndCurrentCastingSkill();
			}
			break;
		case Boss56SkillType.E59LaserRoad:
			if (TLR_TargetTower == null)
			{
				Vector3 roomCornerPoint3 = Tool2D.GetRoomCornerPoint(MapCornerType.MiddleCenter);
				Boss56Elite59LaserTower component7 = ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss56_LaserControlTower", roomCornerPoint3).GetComponent<Boss56Elite59LaserTower>();
				CreateTeammateTeleportEffect(roomCornerPoint3 + Vector3.up * 0.5f, Vector3.right, 1.2f);
				component7.InitialData(myPpt.myEntity, TLR_LaserWidth, TLR_LaserGroundAreaExistTime, TLR_LaserMoveSpeed, TLR_LaserLife, TLR_RoadBlockPercent, TLR_LaserSpawnInterval, TLR_LaserDistance);
				TLR_TargetTower = component7;
			}
			TLR_WaveTimer += Time.deltaTime;
			if (TLR_WaveTimer >= TLR_WaveSpawnInterval && TLR_CurrentWaveCount < TLR_TotalWaveCount)
			{
				TLR_WaveTimer -= TLR_WaveSpawnInterval;
				TLR_TargetTower.CastLaserRoadSkill(TLR_IsStartFromLeft, TLR_CurrentWaveCount % 2 != 0);
				TLR_IsStartFromLeft = !TLR_IsStartFromLeft;
				TLR_CurrentWaveCount++;
			}
			if (TLR_CurrentWaveCount == TLR_TotalWaveCount && TLR_WaveTimer >= TLR_DelayRecycleTowerDuration)
			{
				EndCurrentCastingSkill();
			}
			break;
		case Boss56SkillType.E58ThunderEnchantment:
		{
			if (skillTimer <= TBM_MachSpawnAt)
			{
				break;
			}
			if (TBM_Mach == null)
			{
				Vector3 roomCornerPoint2 = Tool2D.GetRoomCornerPoint(MapCornerType.MiddleCenter);
				TBM_Mach = ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss56_ThunderMach", roomCornerPoint2).GetComponent<Boss56Elite58ThunderMach>();
				CreateTeammateTeleportEffect(roomCornerPoint2 + Vector3.up * 0.5f, Vector3.left, 1.2f);
				TBM_Mach.InitializeData(TBM_PillarPillarMineSetRadius, TBM_ThunderBallRotateAngleSpeedUpSpeed, TBM_ThunderBallRotateMaxAngleSpeed, TBM_ThunderBallStopRotateAt, TBM_MaxAuraRange, TBM_AuraExpandDuration);
			}
			TBM_ShooTimer += Time.deltaTime;
			float num8 = (TBM_IsPillarSpawn ? TBM_ThunderBallShootInterval : TBM_MachShootPillarAt);
			if (TBM_ShooTimer >= num8 && skillTimer < TBM_SkillDuration)
			{
				TBM_ShooTimer -= num8;
				if (TBM_IsPillarSpawn)
				{
					TBM_Mach.ShootThunderBall(TBM_WaveBallCount, TBM_WaveAngle);
					TBM_ThunderBallCurrentAngle += TBM_ThunderBallInitialAnglePerShoot * (TBM_IsClockWise ? 1 : (-1));
					TBM_ThunderBallShootCounter++;
				}
				else
				{
					Vector3 vector10 = Tool2D.GetRoomCornerPoint(MapCornerType.MiddleCenter) + new Vector3(0f, TBM_PillarPillarMineSetRadius * (float)(TBM_isEvenSkill ? 1 : (-1)), 0f);
					List<Vector3> list4 = new List<Vector3>();
					list4.Add(vector10);
					for (int num9 = 0; num9 < 4; num9++)
					{
						list4.Add(vector10 + Tool2D.GetDir(-90 + 60 * num9 * ((!TBM_isEvenSkill) ? 1 : (-1))) * TBM_PillarPillarMineSetRadius * 2f);
					}
					TBM_Mach.StartSpawnPillar(list4, TBM_isEvenSkill);
					TBM_IsPillarSpawn = true;
					TBM_ShooTimer -= TBM_FirstThunderBallDelayShootDuration;
				}
			}
			if (skillTimer >= TBM_SkillDuration)
			{
				if (!TBM_IsReadyToEnd)
				{
					TBM_IsReadyToEnd = true;
					TBM_Mach.ReadyToEnd(TBM_DelayRecycleMachDuration);
					TBM_ShooTimer = 0f;
				}
				if (TBM_ShooTimer >= TBM_DelayRecycleMachDuration)
				{
					EndCurrentCastingSkill();
				}
			}
			break;
		}
		case Boss56SkillType.E52BulletRoadRoller:
			if (skillTimer <= TRR_SpawnAt)
			{
				break;
			}
			if (TRR_MachList.Count <= 0)
			{
				for (int num12 = 0; num12 < 3; num12++)
				{
					Vector3 vector13 = Tool2D.GetDir(120 * num12) * TRR_SpawnDistance;
					Vector3 vector14 = LevelMgr.Inst.CurrentRoomCtrller.CenterPoint + vector13;
					Boss56Elite52RoadRoller component9 = ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss56_RoadRoller", vector14).GetComponent<Boss56Elite52RoadRoller>();
					CreateTeammateTeleportEffect(vector14 + Vector3.up * 0.3f, -vector13, 1.1f);
					component9.InitializeData(myPpt.myEntity);
					TRR_MachList.Add(component9);
				}
				TRR_ShootTimer -= TRR_AfterSpawnDelayAttackTime;
			}
			TRR_ShootTimer += Time.deltaTime;
			if (TRR_CurrentWaveCount < TRR_TotalAttackWave && TRR_ShootTimer >= TRR_WaveSpawnInterval)
			{
				TRR_ShootTimer -= TRR_WaveSpawnInterval;
				int num13 = TRR_TotalAttackWave - TRR_CurrentWaveCount;
				bool flag4 = num13 == 1 || num13 == 2;
				List<(Vector3, float)> list5 = TRR_GetMachAttackPointsList();
				for (int num14 = 0; num14 < TRR_MachList.Count; num14++)
				{
					TRR_MachList[num14].AttackNewTarget(list5[num14].Item1, list5[num14].Item2, flag4 ? TRR_FinalWaveBonusHoverTime : 0f);
				}
				TRR_UseSideAttack = !TRR_UseSideAttack;
				TRR_CurrentWaveCount++;
			}
			if (TRR_CurrentWaveCount >= TRR_TotalAttackWave && TRR_ShootTimer >= TRR_AfterFinalWaveDelayRecycleMachTime)
			{
				EndCurrentCastingSkill();
			}
			break;
		case Boss56SkillType.SThrowGrenades:
			if (skillTimer < STG_StartThrowAt)
			{
				break;
			}
			if (skillTimer >= STG_AfterThrowEndTime)
			{
				EndCurrentCastingSkill();
			}
			if (!STG_IsGrenadeInitialized)
			{
				STG_IsGrenadeInitialized = true;
				Vector3 normalized = Tool2D.IgnoreZV2ToV1(PlayerMgr.Inst.PlayerPoint, base.transform.position).normalized;
				List<Vector4> safeAreas = STG_GenerateSafeAreas(base.transform.position, normalized, STG_MaxRange, STG_MaxScatter);
				List<Vector3> list = STG_GenerateUniformGrenadePoints(base.transform.position, normalized, STG_MaxRange, STG_MaxScatter, STG_GrenadeCount, safeAreas);
				if (list.Count > 0)
				{
					PlayBoss56ThrowGrenadeSE();
				}
				for (int i = 0; i < list.Count; i++)
				{
					Vector3 vector = list[i];
					float num = Tool2D.IgnoreZDistance(base.transform.position, vector);
					Boss56Grenade component = ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss56_CommanderGrenade", base.transform.position.IgnoreZ() + new Vector3(0f, 0f, -0.5f)).GetComponent<Boss56Grenade>();
					component.InitialData(STG_BaseExplosionDelayTime + num * STG_BonusExplosionDelayPerDistance, STG_ExplosionRange, STG_ExplosionDamage, vector, STG_MoveToTargetPointDuration, Mathf.Max(0f, STG_ExplosionRange - STG_DamageRangeShrink));
					RegisterActiveGunBladeGrenade(component);
				}
			}
			break;
		case Boss56SkillType.SSlashStabSlash:
			SDL_UpdateSlashStabSlash();
			break;
		case Boss56SkillType.SFastDashShoot:
			SDS_UpdateFastDashShoot();
			break;
		case Boss56SkillType.SStackDonutSlash:
			SCS_UpdateStackDonutSlash();
			break;
		case Boss56SkillType.SGrenadeRingSlash:
			SGS_UpdateGrenadeRingSlash();
			break;
		case Boss56SkillType.SToCenterCrossSlash:
			SCC_UpdateToCenterCrossSlash();
			break;
		case Boss56SkillType.SWaveSlash:
			SWS_UpdateWaveSlash();
			break;
		case Boss56SkillType.SDashShoot:
			SSB_UpdateDashShoot();
			break;
		default:
			throw new ArgumentOutOfRangeException();
		case Boss56SkillType.None:
			break;
		}
	}

	private void SDS_UpdateFastDashShoot()
	{
		SDS_StageTimer += Time.deltaTime;
		switch (SDS_SkillStage)
		{
		case 0:
		{
			if (!SDS_FirstWaveShot && SDS_StageTimer >= SDS_CurrentDashShootDelay)
			{
				SDS_FirstWaveShot = true;
				SDS_CreateFirstWaveBurstShoot(base.transform.position.IgnoreZ(), SDS_FirstWaveLockedPlayerPoint);
			}
			float num2 = SDS_CurrentDashShootDelay + Mathf.Max(0f, SDS_FirstWaveAfterShootTeleportDelay);
			if (!(SDS_StageTimer < num2))
			{
				SDS_FirstWaveCounter++;
				if (SDS_FirstWaveCounter < Mathf.Max(1, SDS_FirstWaveTeleportCount))
				{
					SDS_StartFirstWaveDashShoot();
				}
				else
				{
					SDS_StartSecondWavePrepare();
				}
			}
			break;
		}
		case 1:
			SDS_UpdateSecondWaveFacing();
			if (!(SDS_StageTimer < SDS_SecondWaveStartDelay))
			{
				SDS_SkillStage = 2;
				SDS_StageTimer = 0f;
				SDS_SecondWaveTimer = 0f;
				SDS_SecondWaveFinishTimer = -1f;
			}
			break;
		case 2:
		{
			SDS_UpdateSecondWaveFacing();
			PlayAnimationIfChanged(AnimationActions.PistalShoot);
			int num = Mathf.Max(0, SDS_SecondWaveWarningCount);
			if (num <= 0)
			{
				EndCurrentCastingSkill();
				break;
			}
			SDS_SecondWaveTimer += Time.deltaTime;
			if (SDS_SecondWaveCounter < num && (SDS_SecondWaveCounter == 0 || SDS_SecondWaveTimer >= SDS_SecondWaveWarningInterval))
			{
				SDS_SecondWaveTimer = 0f;
				SDS_SecondWaveCounter++;
				SDS_StartLockedBoxWarning();
				SDS_UpdateSecondWaveFacing();
				PlayBossPistolChargeParticleOnce();
			}
			if (SDS_SecondWaveCounter >= num && SDS_SecondWaveActiveShots.Count <= 0)
			{
				if (SDS_SecondWaveFinishTimer < 0f)
				{
					SDS_SecondWaveFinishTimer = 0f;
				}
				else
				{
					SDS_SecondWaveFinishTimer += Time.deltaTime;
				}
				if (SDS_SecondWaveFinishTimer >= Mathf.Max(0f, SDS_SecondWaveAfterFinalShotDelay))
				{
					EndCurrentCastingSkill();
				}
			}
			else
			{
				SDS_SecondWaveFinishTimer = -1f;
			}
			break;
		}
		}
	}

	private bool SDS_TryGetCurrentSecondWaveAimDirection(out Vector3 direction)
	{
		SDSSecondWaveShotData sDSSecondWaveShotData = ((SDS_SecondWaveActiveShots.Count > 0) ? SDS_SecondWaveActiveShots[0] : null);
		SDSSecondWaveShotData sDSSecondWaveShotData2 = sDSSecondWaveShotData ?? SDS_LastSecondWaveShot;
		if (sDSSecondWaveShotData2 == null)
		{
			direction = Vector3.zero;
			return false;
		}
		direction = GetSafeDirection(sDSSecondWaveShotData2.Direction);
		if (sDSSecondWaveShotData == null || SDS_LastSecondWaveShot == null || Time.time >= sDSSecondWaveShotData.FireTime)
		{
			return true;
		}
		float num = Mathf.InverseLerp(Mathf.Max(SDS_LastSecondWaveShot.FireTime, sDSSecondWaveShotData.LockTime), sDSSecondWaveShotData.FireTime, Time.time);
		Vector3 safeDirection = GetSafeDirection(SDS_LastSecondWaveShot.Direction);
		float num2 = Vector2.SignedAngle((Vector2)safeDirection, (Vector2)direction);
		direction = Tool2D.GetDir(safeDirection, num2 * num);
		return true;
	}

	private void SDS_UpdateSecondWaveFacing()
	{
		if (SDS_TryGetCurrentSecondWaveAimDirection(out var direction))
		{
			isFaceRight = direction.x >= 0f;
			UpdateFaceDirection();
		}
		else
		{
			FaceToPlayer();
		}
	}

	private void SSB_StartDashShoot()
	{
		skillTimer = 0f;
		SSB_IsSkillFinished = false;
		SSB_IsBoxAiming = false;
		SSB_CurrentBoxAimDirection = Vector3.zero;
		ResetBossPistolChargeParticleOnce();
		StartCoroutine(SSB_DashShootRoutine());
	}

	private void SSB_UpdateDashShoot()
	{
		if (SSB_IsSkillFinished)
		{
			EndCurrentCastingSkill();
		}
	}

	private IEnumerator SSB_DashShootRoutine()
	{
		int repeatCount = Mathf.Max(1, SSB_RepeatCount);
		int dashCountPerWave = Mathf.Max(1, SSB_DashCountPerWave);
		bool hasPreviousDashSide = false;
		Vector3 previousDashSide = Vector3.zero;
		Vector3 previousDashDirection = Vector3.zero;
		for (int wave = 0; wave < repeatCount; wave++)
		{
			if (currentSkill != Boss56SkillType.SDashShoot)
			{
				yield break;
			}
			for (int dashIndex = 0; dashIndex < dashCountPerWave; dashIndex++)
			{
				Vector3 playerPointIgnoreZ = PlayerMgr.Inst.PlayerPointIgnoreZ;
				Vector3 startPoint = base.transform.position.IgnoreZ();
				SSB_GetDashLine(startPoint, playerPointIgnoreZ, hasPreviousDashSide, previousDashSide, previousDashDirection, out var endPoint, out var currentDashSide, out var currentDashDirection);
				previousDashSide = currentDashSide;
				previousDashDirection = currentDashDirection;
				hasPreviousDashSide = true;
				yield return SSB_DashMoveAndShoot(startPoint, endPoint, playerPointIgnoreZ, wave);
				if (currentSkill != Boss56SkillType.SDashShoot)
				{
					yield break;
				}
				if (dashIndex < dashCountPerWave - 1 && SSB_BetweenDashDelay > 0f)
				{
					yield return new WaitForSeconds(SSB_BetweenDashDelay);
				}
			}
			if (currentSkill != Boss56SkillType.SDashShoot)
			{
				yield break;
			}
			if (SSB_BoxStartDelayAfterDash > 0f)
			{
				yield return new WaitForSeconds(SSB_BoxStartDelayAfterDash);
			}
			if (currentSkill != Boss56SkillType.SDashShoot)
			{
				yield break;
			}
			yield return SSB_LockedBoxFanRoutine(wave);
			if (wave < repeatCount - 1 && SSB_BetweenWaveDelay > 0f)
			{
				yield return new WaitForSeconds(SSB_BetweenWaveDelay);
			}
		}
		SSB_IsSkillFinished = true;
	}

	private void SSB_GetDashLine(Vector3 startPoint, Vector3 lockedPlayerPoint, bool hasPreviousDashSide, Vector3 previousDashSide, Vector3 previousDashDirection, out Vector3 endPoint, out Vector3 currentDashSide, out Vector3 currentDashDirection)
	{
		Vector3 safeDirection = GetSafeDirection(lockedPlayerPoint - startPoint);
		currentDashSide = (hasPreviousDashSide ? SSB_GetWideTurnSideDirection(previousDashSide, safeDirection) : SSB_GetWallSideDirection(lockedPlayerPoint, safeDirection));
		Vector3 vector = lockedPlayerPoint + currentDashSide * Mathf.Max(0f, SSB_SideRadius);
		float num = Mathf.Max(0.0001f, Tool2D.IgnoreZDistance(startPoint, vector));
		currentDashDirection = GetSafeDirection(vector - startPoint);
		if (hasPreviousDashSide)
		{
			currentDashDirection = SSB_GetMinTurnDashDirection(previousDashDirection, currentDashDirection, currentDashSide);
		}
		vector = startPoint + currentDashDirection * num;
		endPoint = vector + currentDashDirection * Mathf.Max(0f, SSB_AfterPlayerDistance);
	}

	private Vector3 SSB_GetMinTurnDashDirection(Vector3 previousDirection, Vector3 targetDirection, Vector3 sideDirection)
	{
		float num = Mathf.Clamp(SSB_MinDashTurnAngle, 0f, 180f);
		previousDirection = GetSafeDirection(previousDirection);
		targetDirection = GetSafeDirection(targetDirection);
		if (num <= 0f)
		{
			return targetDirection;
		}
		float f = Tool2D.IgnoreZAngleWithSign(previousDirection, targetDirection);
		if (Mathf.Abs(f) >= num)
		{
			return targetDirection;
		}
		float num2 = ((Mathf.Abs(f) > 0.001f) ? Mathf.Sign(f) : 0f);
		if (num2 == 0f)
		{
			float f2 = Tool2D.IgnoreZAngleWithSign(previousDirection, sideDirection);
			num2 = ((Mathf.Abs(f2) > 0.001f) ? Mathf.Sign(f2) : 1f);
		}
		return GetSafeDirection(Tool2D.GetDir(previousDirection, num2 * num));
	}

	private Vector3 SSB_GetWideTurnSideDirection(Vector3 previousDashSide, Vector3 toPlayer)
	{
		Vector3 dir = Tool2D.GetDir(toPlayer, 90f);
		Vector3 dir2 = Tool2D.GetDir(toPlayer, -90f);
		if (previousDashSide.sqrMagnitude <= 0.0001f)
		{
			return dir;
		}
		float num = Vector3.Angle(previousDashSide, dir);
		float num2 = Vector3.Angle(previousDashSide, dir2);
		if (!(num >= num2))
		{
			return dir2;
		}
		return dir;
	}

	private Vector3 SSB_GetWallSideDirection(Vector3 lockedPlayerPoint, Vector3 toPlayer)
	{
		Vector3 dir = Tool2D.GetDir(toPlayer, 90f);
		Vector3 dir2 = Tool2D.GetDir(toPlayer, -90f);
		float num = Mathf.Max(0f, SSB_SideRadius);
		Vector3 point = lockedPlayerPoint + dir * num;
		Vector3 point2 = lockedPlayerPoint + dir2 * num;
		float num2 = SSB_GetNearestWallDistance(point);
		float num3 = SSB_GetNearestWallDistance(point2);
		if (!(num2 <= num3))
		{
			return dir2;
		}
		return dir;
	}

	private float SSB_GetNearestWallDistance(Vector3 point)
	{
		SDS_GetCurrentRoomRect(out var minX, out var maxX, out var minY, out var maxY);
		float a = Mathf.Min(Mathf.Abs(point.x - minX), Mathf.Abs(maxX - point.x));
		float b = Mathf.Min(Mathf.Abs(point.y - minY), Mathf.Abs(maxY - point.y));
		return Mathf.Min(a, b);
	}

	private IEnumerator SSB_DashMoveAndShoot(Vector3 startPoint, Vector3 endPoint, Vector3 lockedPlayerPoint, int wave)
	{
		Vector3 vector = Tool2D.IgnoreZPoint(endPoint - startPoint);
		float totalDistance = vector.magnitude;
		if (totalDistance <= 0.0001f)
		{
			yield break;
		}
		Vector3 dashDirection = vector / totalDistance;
		float dashSpeed = Mathf.Max(0.0001f, SSB_DashSpeed);
		Vector3 targetEndPoint = endPoint.IgnoreZ();
		float bonusDashDistance = Mathf.Max(0f, SSB_ClosePlayerBonusDashDistance);
		float duration = (totalDistance + bonusDashDistance) / dashSpeed;
		float shootInterval = Mathf.Max(0.05f, SSB_DashShootDistanceInterval - SSB_DashShootDistanceIntervalDecreasePerWave * (float)wave);
		float nextShootDistance = Mathf.Max(0f, SSB_DashShootIgnoredStartDistance) + shootInterval;
		float movedDistance = 0f;
		float shootSETimer = 0f;
		bool shootSEActive = false;
		bool checkedExtraDash = false;
		SSB_StartDashBlur(dashDirection, duration);
		while (movedDistance < totalDistance)
		{
			if (currentSkill != Boss56SkillType.SDashShoot)
			{
				yield break;
			}
			float deltaTime = Time.deltaTime;
			float num = Mathf.Min(totalDistance - movedDistance, dashSpeed * deltaTime);
			movedDistance += num;
			base.transform.position = startPoint + dashDirection * movedDistance;
			SyncDotsPosition();
			SSB_SyncDashBlurFacingToPlayer();
			if (shootSEActive)
			{
				SSB_UpdateDashShootSE(ref shootSETimer, deltaTime);
			}
			if (!checkedExtraDash)
			{
				SSB_TryExtendDashEndPoint(dashDirection, ref targetEndPoint, ref totalDistance, movedDistance, bonusDashDistance, ref checkedExtraDash);
			}
			for (; movedDistance >= nextShootDistance; nextShootDistance += shootInterval)
			{
				Vector3 self = startPoint + dashDirection * nextShootDistance;
				SSB_CreateBullet(self.IgnoreZ(), lockedPlayerPoint);
				if (!shootSEActive)
				{
					PlayBoss56PistalShootSE();
					shootSEActive = true;
					shootSETimer = 0f;
				}
			}
			yield return null;
		}
		base.transform.position = targetEndPoint.IgnoreZ();
		SyncDotsPosition();
		SSB_SyncDashBlurFacingToPlayer();
	}

	private void SSB_UpdateDashShootSE(ref float shootSETimer, float deltaTime)
	{
		float num = Mathf.Max(0.01f, SSB_DashShootSEInterval);
		shootSETimer += deltaTime;
		if (!(shootSETimer < num))
		{
			shootSETimer = Mathf.Repeat(shootSETimer, num);
			PlayBoss56PistalShootSE();
		}
	}

	private void SSB_TryExtendDashEndPoint(Vector3 dashDirection, ref Vector3 targetEndPoint, ref float totalDistance, float movedDistance, float bonusDashDistance, ref bool checkedExtraDash)
	{
		float num = Mathf.Max(0f, SSB_EndPointExtraDashCheckDistance);
		if (!(totalDistance - movedDistance > num))
		{
			checkedExtraDash = true;
			float num2 = Mathf.Max(0f, SSB_MinPlayerDistanceAtDashEnd);
			if (!(bonusDashDistance <= 0f) && !(num2 <= 0f) && !(Tool2D.IgnoreZDistance(base.transform.position, PlayerMgr.Inst.PlayerPointIgnoreZ) >= num2))
			{
				targetEndPoint += dashDirection * bonusDashDistance;
				totalDistance += bonusDashDistance;
			}
		}
	}

	private void SSB_StartDashBlur(Vector3 dashDirection, float duration)
	{
		int token = ++SSB_DashEffectToken;
		SetBossBodyAlphaForDash(FlashDashBodyAlpha);
		dashDirection = GetSafeDirection(dashDirection);
		PlayFlashPose("Idle_WithWeaponBackward");
		SSB_SyncDashBlurFacingToPlayer();
		SetFlashBlurDirection(dashDirection);
		DashingRemainTimer = Mathf.Max(0f, duration + DashEndRecoverTime);
		DOVirtual.Float(0f, 1f, Mathf.Max(0.0001f, duration + DashEndRecoverTime), delegate(float t)
		{
			if (token == SSB_DashEffectToken)
			{
				float num = DashBlurEffectCurve.Evaluate(t);
				SetFlashBlurStrength(num * DashMaxBlurPower, num * DashMaxSpeedLinePower);
			}
		}).SetEase(Ease.Linear).OnComplete(delegate
		{
			if (token == SSB_DashEffectToken)
			{
				ResetDashEffect();
			}
		});
	}

	private void SSB_SyncDashBlurFacingToPlayer()
	{
		SyncFlashSpineFacing(PlayerMgr.Inst.PlayerPoint.x >= base.transform.position.x);
	}

	private void SSB_CreateBullet(Vector3 shootOrigin, Vector3 targetPoint)
	{
		Vector3 safeDirection = GetSafeDirection(targetPoint - shootOrigin);
		Vector3 vector = shootOrigin.IgnoreZ() + new Vector3(0f, 0f, SSB_BulletSpawnHeight);
		if (TryGetSpinePistolMuzzlePose(out var position, out var direction))
		{
			position += shootOrigin - base.transform.position;
		}
		else
		{
			position = vector;
			direction = safeDirection;
		}
		SDS_CreateMuzzleFlash("EF_Boss56_MuzzleFlashSmall", position, direction);
		Boss56Bullet component = ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss56_Bullet", vector).GetComponent<Boss56Bullet>();
		component.Initialize(safeDirection, Mathf.Max(0f, SSB_BulletSpeed), myPpt.myEntity, SSB_BulletLifeTime);
		RegisterActiveGunBladeBullet(component);
	}

	private IEnumerator SSB_LockedBoxFanRoutine(int wave)
	{
		PlayAnimationIfChanged(AnimationActions.PistalShoot);
		int boxCount = Mathf.Max(1, SSB_FirstWaveBoxCount + SSB_BonusBoxCountPerWave * wave);
		float duration = Mathf.Max(0.0001f, SSB_BoxWarningDuration);
		float lockDuration = Mathf.Clamp(SSB_BoxLockDuration, 0f, duration);
		float length = Mathf.Max(0.0001f, SSB_BoxLength);
		float width = Mathf.Max(0.0001f, SSB_BoxWidth);
		List<BoxWarningArea> warnings = new List<BoxWarningArea>();
		Vector3 origin = base.transform.position.IgnoreZ();
		Vector3 baseDirection = SSB_UpdateBoxAimState(origin);
		Vector3[] directions = SSB_GetBoxFanDirections(baseDirection, boxCount);
		SSB_IsBoxAiming = true;
		PlayBossPistolChargeParticleOnce();
		for (int i = 0; i < boxCount; i++)
		{
			Vector3 self = origin + directions[i] * length * 0.5f;
			BoxWarningArea component = ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss56_SlashBoxWarningArea", self.IgnoreZ()).GetComponent<BoxWarningArea>();
			component.Register(directions[i], length, width, duration, SSB_BoxExpandFromCenter);
			warnings.Add(component);
		}
		float timer = 0f;
		while (timer < duration)
		{
			if (currentSkill != Boss56SkillType.SDashShoot)
			{
				SSB_IsBoxAiming = false;
				yield break;
			}
			PlayAnimationIfChanged(AnimationActions.PistalShoot);
			if (timer < lockDuration)
			{
				origin = base.transform.position.IgnoreZ();
				baseDirection = SSB_UpdateBoxAimState(origin);
				directions = SSB_GetBoxFanDirections(baseDirection, boxCount);
				for (int j = 0; j < warnings.Count; j++)
				{
					warnings[j].transform.position = origin + directions[j] * length * 0.5f;
					warnings[j].transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(directions[j].y, directions[j].x) * 57.29578f);
				}
			}
			else
			{
				SSB_UpdateBoxAimState(origin);
			}
			timer += Time.deltaTime;
			yield return null;
		}
		HashSet<Entity> damagedEntities = new HashSet<Entity>();
		PlayBoss56PistalCannonSE();
		PlayBoss56RectShotShock(SSB_BoxShotShock, GetAverageDirection(directions));
		for (int k = 0; k < directions.Length; k++)
		{
			FireRectShoot(origin, directions[k], length, width, Math.Max(0f, SSB_BoxDamage), damagedEntities);
		}
		SSB_IsBoxAiming = false;
	}

	private Vector3 SSB_UpdateBoxAimState(Vector3 origin)
	{
		Vector3 result = (SSB_CurrentBoxAimDirection = GetSafeDirection(PlayerMgr.Inst.PlayerPointIgnoreZ - origin));
		isFaceRight = result.x >= 0f;
		UpdateFaceDirection();
		return result;
	}

	private Vector3[] SSB_GetBoxFanDirections(Vector3 baseDirection, int count)
	{
		Vector3[] array = new Vector3[Mathf.Max(1, count)];
		float num = Mathf.Max(0f, SSB_BoxSectorAngle);
		if (array.Length == 1 || num <= 0f)
		{
			array[0] = GetSafeDirection(baseDirection);
			return array;
		}
		for (int i = 0; i < array.Length; i++)
		{
			float degree = (0f - num) * 0.5f + num / (float)(array.Length - 1) * (float)i;
			array[i] = Tool2D.GetDir(baseDirection, degree);
		}
		return array;
	}

	private Vector3 GetAverageDirection(Vector3[] directions)
	{
		if (directions == null || directions.Length == 0)
		{
			return Vector3.zero;
		}
		Vector3 zero = Vector3.zero;
		for (int i = 0; i < directions.Length; i++)
		{
			zero += GetSafeDirection(directions[i]);
		}
		if (zero.sqrMagnitude <= 0.0001f)
		{
			return GetSafeDirection(directions[0]);
		}
		return GetSafeDirection(zero);
	}

	private void SWS_StartWaveSlash()
	{
		skillTimer = 0f;
		SWS_WarningCreated = false;
		SWS_EndDelay = 0f;
		SWS_SlashVisualActive = false;
		SWS_SlashVisualBlurring = false;
		SWS_SlashAttackVisualActive = false;
		SWS_SlashCurrentDirection = Vector3.zero;
		SWS_ReleaseSlashFaceLock();
		SCC_StopGunBladeChargeParticle();
		Vector3 vector = SWS_GetTeleportPoint();
		Vector3 safeDirection = GetSafeDirection(vector.IgnoreZ() - base.transform.position.IgnoreZ());
		Vector3 safeDirection2 = GetSafeDirection(PlayerMgr.Inst.PlayerPointIgnoreZ - vector.IgnoreZ());
		SWS_SlashCurrentDirection = safeDirection2;
		SWS_LockSlashFaceDirection(safeDirection);
		float landingDelay = SelfTeleport(vector, "PrepareSlash2", useExactPose: true, flashPoseFacePlayer: false, "PrepareSlash3", 0f, lockFacingDuringEndSpriteHold: false, updateAnimationAfterEndSpriteHold: false, 0f, SWS_StartSlashPrepareVisualFromCurrentPosition, updateFaceToPlayerOnLanding: false, SWS_GetTeleportEndRecoverTime());
		SWS_StageTimer = 0f - DashingRemainTimer;
		StartCoroutine(SWS_PlayChargeParticleAfterLandingRoutine(landingDelay, vector));
	}

	private Vector3 SWS_GetTeleportPoint()
	{
		Vector3 playerPointIgnoreZ = PlayerMgr.Inst.PlayerPointIgnoreZ;
		Vector3 vector = Tool2D.IgnoreZPoint(LevelMgr.Inst.CurrentRoomCtrller.CenterPoint);
		Vector3 safeDirection = GetSafeDirection(playerPointIgnoreZ - vector);
		safeDirection = Tool2D.GetDir();
		float num = ((SWS_MinTeleportDistance > 0f) ? SWS_MinTeleportDistance : SWS_TeleportDistance);
		float num2 = ((SWS_MaxTeleportDistance > 0f) ? SWS_MaxTeleportDistance : SWS_TeleportDistance);
		if (num2 < num)
		{
			float num3 = num2;
			float num4 = num;
			num = num3;
			num2 = num4;
		}
		float num5 = UnityEngine.Random.Range(Mathf.Max(0f, num), Mathf.Max(0f, num2));
		return Tool2D.GetNavMeshPointIngoreZ(playerPointIgnoreZ + safeDirection * num5);
	}

	private void SWS_UpdateWaveSlash()
	{
		SWS_StageTimer += Time.deltaTime;
		if (SWS_SlashVisualActive && !SWS_WarningCreated && !SWS_SlashAttackVisualActive)
		{
			SWS_UpdateSlashPrepareVisual(GetSafeDirection(PlayerMgr.Inst.PlayerPointIgnoreZ - base.transform.position.IgnoreZ()));
		}
		else if (SWS_SlashVisualActive)
		{
			SWS_UpdateCurrentSlashVisual();
		}
		if (!SWS_WarningCreated)
		{
			if (SWS_StageTimer < SWS_StartDelay)
			{
				return;
			}
			SWS_WarningCreated = true;
			SWS_CreateWaveSlashWarnings();
		}
		if (SWS_StageTimer >= SWS_EndDelay)
		{
			EndCurrentCastingSkill();
		}
	}

	private void SWS_CreateWaveSlashWarnings()
	{
		float num = Mathf.Max(0.0001f, SWS_AdvancePerSlash);
		float num2 = Mathf.Max(num, SWS_MaxAdvanceDistance);
		int num3 = Mathf.Max(1, Mathf.CeilToInt(num2 / num));
		Vector3 vector = base.transform.position.IgnoreZ();
		Vector3 safeDirection = GetSafeDirection(PlayerMgr.Inst.PlayerPointIgnoreZ - vector);
		Vector3 dir = Tool2D.GetDir(safeDirection, 90f);
		float b = ((SWS_BaseWidth > 0f) ? SWS_BaseWidth : SWS_RectWidth);
		float b2 = ((SWS_FinalWidth > 0f) ? SWS_FinalWidth : SWS_RectWidth);
		b = Mathf.Max(0.0001f, b);
		b2 = Mathf.Max(0.0001f, b2);
		SWS_SlashCurrentDirection = safeDirection;
		if (SWS_SlashVisualActive)
		{
			SWS_UpdateSlashPrepareVisual(safeDirection);
		}
		else
		{
			SWS_StartSlashPrepareVisual(safeDirection);
		}
		float num4 = ((UnityEngine.Random.value < 0.5f) ? 1f : (-1f));
		float num5 = 0f;
		for (int i = 0; i < num3; i++)
		{
			float num6 = (float)i * num;
			float num7 = num6 + num;
			float num8 = Mathf.Lerp(b, b2, num6 / num2) * 0.5f;
			float num9 = Mathf.Lerp(b, b2, num7 / num2) * 0.5f;
			float num10 = num4 * ((i % 2 == 0) ? 1f : (-1f));
			Vector3 startPoint = vector + safeDirection * num6 + dir * (num8 * num10);
			Vector3 endPoint = vector + safeDirection * num7 - dir * (num9 * num10);
			float num11 = Mathf.Max(0.0001f, SWS_FirstSlashDelay + SWS_BonusDelayPerSlash * (float)i);
			num5 = Mathf.Max(num5, num11);
			SWS_CreateSingleWaveSlash(startPoint, endPoint, safeDirection, dir, num11);
		}
		SWS_EndDelay = SWS_StartDelay + num5 + 0.05f;
	}

	private void SWS_CreateSingleWaveSlash(Vector3 startPoint, Vector3 endPoint, Vector3 forward, Vector3 side, float delay)
	{
		Vector3 vector = endPoint - startPoint;
		float num = Mathf.Max(0.0001f, vector.magnitude);
		float num2 = ((SWS_ArcOuterRadius > 0f) ? Mathf.Max(SWS_ArcOuterRadius, num * 0.5f + 0.0001f) : (num * 0.75f));
		float num3 = Mathf.Sqrt(Mathf.Max(0.0001f, num2 * num2 - num * num * 0.25f));
		Vector3 dir = Tool2D.GetDir(vector.normalized, 90f);
		Vector3 vector2 = (startPoint + endPoint) * 0.5f;
		Vector3 vector3 = vector2 + dir * num3;
		Vector3 vector4 = vector2 - dir * num3;
		Vector3 vector5 = ((Vector3.Dot(vector3 - vector2, forward) < Vector3.Dot(vector4 - vector2, forward)) ? vector3 : vector4);
		Vector3 safeDirection = GetSafeDirection(startPoint - vector5);
		Vector3 safeDirection2 = GetSafeDirection(endPoint - vector5);
		Vector3 safeDirection3 = GetSafeDirection(vector2 - vector5);
		float sectorAngle = Mathf.Clamp(Vector3.Angle(safeDirection, safeDirection2), 0.1f, 360f);
		float num4 = Mathf.Max(0f, num2 - Mathf.Max(0.0001f, SWS_RingWidth));
		float innerRadiusRatio = Mathf.Clamp01(num4 / num2);
		bool clockwise = Vector3.Dot(endPoint - startPoint, side) < 0f;
		SectorWarningArea component = ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss56_SlashSectorWarningArea", vector5.IgnoreZ()).GetComponent<SectorWarningArea>();
		component.transform.right = safeDirection3;
		component.transform.localScale = Vector3.one * (num2 * 2f);
		component.RegisterDonutAngular(sectorAngle, innerRadiusRatio, delay, clockwise);
		StartCoroutine(SWS_DelayDealWaveSlashDamage(vector5, safeDirection3, num4, num2, sectorAngle, delay, clockwise, forward));
	}

	private IEnumerator SWS_DelayDealWaveSlashDamage(Vector3 center, Vector3 direction, float innerRadius, float outerRadius, float sectorAngle, float delay, bool clockwise, Vector3 attackDirection)
	{
		yield return new WaitForSeconds(Mathf.Max(0f, delay));
		SWS_StartSlashAttackVisual(attackDirection);
		PlayBoss56SlashSE();
		SWS_CreateWaveSlashEffect(center, direction, outerRadius, clockwise);
		if (DealAnnularSectorDamageDots(center, direction, innerRadius, outerRadius, sectorAngle, Math.Max(0f, SWS_Damage), SWS_Knockback, SWS_DamageRangeShrink, clockwise))
		{
			PlayBoss56SlashHitSE();
		}
	}

	private IEnumerator SWS_PlayChargeParticleAfterLandingRoutine(float landingDelay, Vector3 landingPoint)
	{
		if (landingDelay > 0f)
		{
			yield return new WaitForSeconds(landingDelay);
		}
		if (currentSkill == Boss56SkillType.SWaveSlash)
		{
			SWS_LockSlashFaceDirection(SWS_SlashCurrentDirection = GetSafeDirection(PlayerMgr.Inst.PlayerPointIgnoreZ - landingPoint.IgnoreZ()));
			float num = Mathf.Max(0f, SWS_GunBladeChargeParticleDelay);
			if (num > 0f)
			{
				yield return new WaitForSeconds(num);
			}
			if (currentSkill == Boss56SkillType.SWaveSlash && !SWS_SlashAttackVisualActive)
			{
				PlayBoss56ChargeSE();
				SCC_PlayGunBladeChargeParticle();
			}
		}
	}

	private void SWS_StartSlashPrepareVisualFromCurrentPosition()
	{
		if (currentSkill != Boss56SkillType.SWaveSlash)
		{
			return;
		}
		if (SWS_WarningCreated || SWS_SlashAttackVisualActive)
		{
			SWS_UpdateCurrentSlashVisual();
			return;
		}
		Vector3 direction = ((SWS_SlashCurrentDirection.sqrMagnitude > 0.0001f) ? SWS_SlashCurrentDirection : GetSafeDirection(PlayerMgr.Inst.PlayerPointIgnoreZ - base.transform.position.IgnoreZ()));
		Vector3 direction2 = PlayerMgr.Inst.PlayerPointIgnoreZ - base.transform.position.IgnoreZ();
		if (direction2.sqrMagnitude > 0.0001f)
		{
			direction = GetSafeDirection(direction2);
		}
		SWS_StartSlashPrepareVisual(direction);
	}

	private void SWS_StartSlashPrepareVisual(Vector3 direction)
	{
		direction = GetSafeDirection(direction);
		SWS_SlashCurrentDirection = direction;
		SWS_SlashVisualActive = true;
		SWS_SlashVisualBlurring = false;
		SWS_SlashAttackVisualActive = false;
		SWS_UpdateSlashPrepareVisual(direction);
	}

	private void SWS_UpdateSlashPrepareVisual(Vector3 direction)
	{
		direction = GetSafeDirection(direction);
		SWS_SlashCurrentDirection = direction;
		SWS_LockSlashFaceDirection(direction);
		if (!SWS_SlashVisualBlurring)
		{
			PlaySlashBlurPose(direction, "PrepareSlash3", 0f, 0f, null);
		}
	}

	private void SWS_StartSlashAttackVisual(Vector3 direction)
	{
		if (currentSkill == Boss56SkillType.SWaveSlash)
		{
			direction = GetSafeDirection(direction);
			SWS_SlashCurrentDirection = direction;
			if (SWS_SlashAttackVisualActive || SWS_SlashVisualBlurring)
			{
				SWS_UpdateSlashAttackVisual(direction);
				return;
			}
			SWS_SlashVisualActive = true;
			SWS_SlashAttackVisualActive = true;
			SCC_StopGunBladeChargeParticle();
			StartCoroutine(SWS_SlashAttackVisualBlurRoutine(direction));
		}
	}

	private void SWS_UpdateSlashAttackVisual(Vector3 direction)
	{
		direction = GetSafeDirection(direction);
		SWS_SlashCurrentDirection = direction;
		SWS_LockSlashFaceDirection(direction);
		if (!SWS_SlashVisualBlurring)
		{
			PlaySlashBlurPose(direction, "PrepareSlash2", 0f, 0f, null);
		}
	}

	private void SWS_UpdateCurrentSlashVisual()
	{
		if (!SWS_SlashVisualBlurring)
		{
			Vector3 direction = ((SWS_SlashCurrentDirection.sqrMagnitude > 0.0001f) ? SWS_SlashCurrentDirection : GetSafeDirection(PlayerMgr.Inst.PlayerPointIgnoreZ - base.transform.position.IgnoreZ()));
			if (SWS_SlashAttackVisualActive)
			{
				SWS_UpdateSlashAttackVisual(direction);
			}
			else
			{
				SWS_UpdateSlashPrepareVisual(direction);
			}
		}
	}

	private IEnumerator SWS_SlashAttackVisualBlurRoutine(Vector3 direction)
	{
		float duration = SWS_GetSlashAttackVisualBlurDuration();
		float blurStrengthRatio = SDS_NormalizePercent(SWS_SlashAttackVisualBlurRatio);
		if (duration <= 0f || blurStrengthRatio <= 0f)
		{
			SWS_UpdateSlashAttackVisual(direction);
			yield break;
		}
		SWS_SlashVisualBlurring = true;
		float timer = 0f;
		while (timer < duration)
		{
			if (currentSkill != Boss56SkillType.SWaveSlash)
			{
				SWS_StopSlashVisual();
				yield break;
			}
			Vector3 direction2 = ((SWS_SlashCurrentDirection.sqrMagnitude > 0.0001f) ? SWS_SlashCurrentDirection : direction);
			direction2 = GetSafeDirection(direction2);
			SWS_LockSlashFaceDirection(direction2);
			float num = (1f - Mathf.Clamp01(timer / duration)) * blurStrengthRatio;
			Vector3 value = SWS_GetHorizontalBlurDirection(direction2);
			PlaySlashBlurPose(direction2, "PrepareSlash2", num * DashMaxBlurPower, num * DashMaxSpeedLinePower, value);
			timer += Time.deltaTime;
			yield return null;
		}
		SWS_SlashVisualBlurring = false;
		if (currentSkill == Boss56SkillType.SWaveSlash && SWS_SlashVisualActive)
		{
			SWS_UpdateSlashAttackVisual(SWS_SlashCurrentDirection);
		}
	}

	private float SWS_GetTeleportEndRecoverTime()
	{
		if (!(SWS_TeleportEndRecoverTime > 0f))
		{
			return DashEndRecoverTime;
		}
		return SWS_TeleportEndRecoverTime;
	}

	private float SWS_GetSlashAttackVisualBlurDuration()
	{
		if (!(SWS_SlashAttackVisualBlurDuration > 0f))
		{
			return 0.16f;
		}
		return SWS_SlashAttackVisualBlurDuration;
	}

	private void PlaySlashBlurPose(Vector3 direction, string pose, float blurAmount, float lineStrength, Vector3? effectDirection = null)
	{
		direction = GetSafeDirection(direction);
		SetBossBodyAlphaForDash(0f);
		PlayFlashPose(pose);
		SetFlashBlurDirection(effectDirection.HasValue ? GetSafeDirection(effectDirection.Value) : direction);
		SetFlashBlurStrength(blurAmount, lineStrength);
		SyncFlashSpineFacing(direction);
	}

	private Vector3 SWS_GetHorizontalBlurDirection(Vector3 direction)
	{
		direction = GetSafeDirection(direction);
		return new Vector3((direction.x >= 0f) ? 1f : (-1f), 0f, 0f);
	}

	private void SWS_LockSlashFaceDirection(Vector3 direction)
	{
		if (!SWS_SlashFaceLockActive)
		{
			SWS_PreviousLockFaceDirection = lockCurrentFaceDirection;
			SWS_SlashFaceLockActive = true;
		}
		lockCurrentFaceDirection = false;
		isFaceRight = GetSafeDirection(direction).x >= 0f;
		UpdateFaceDirection();
		lockCurrentFaceDirection = true;
	}

	private void SWS_ReleaseSlashFaceLock()
	{
		if (SWS_SlashFaceLockActive)
		{
			lockCurrentFaceDirection = SWS_PreviousLockFaceDirection;
			SWS_SlashFaceLockActive = false;
		}
	}

	private void SWS_StopSlashVisual()
	{
		SWS_SlashVisualActive = false;
		SWS_SlashVisualBlurring = false;
		SWS_SlashAttackVisualActive = false;
		SCC_StopGunBladeChargeParticle();
		SWS_ReleaseSlashFaceLock();
		ResetDashEffect();
	}

	private void SWS_CreateWaveSlashEffect(Vector3 center, Vector3 direction, float outerRadius, bool clockwise)
	{
		GameObject obj = CreateSDLSlashEffect("EF_Boss56_SlashAngle_120", center, direction, outerRadius);
		Vector3 localScale = obj.transform.localScale;
		localScale.y = Mathf.Abs(localScale.y) * (clockwise ? 1f : (-1f));
		obj.transform.localScale = localScale;
	}

	private bool DealAnnularSectorDamageDots(Vector3 center, Vector3 direction, float innerRadius, float outerRadius, float angle, BigDouble damage, float knockback, float damageRangeShrink, bool clockwise)
	{
		float num = Mathf.Max(0f, damageRangeShrink);
		float num2 = Mathf.Max(0f, innerRadius + num);
		float num3 = Mathf.Max(0f, outerRadius - num);
		if (num3 <= num2)
		{
			return false;
		}
		float num4 = ((outerRadius > 0.0001f) ? (Mathf.Atan2(num, outerRadius) * 57.29578f) : 0f);
		float halfAngle = Mathf.Max(0f, angle * 0.5f - num4);
		List<UnitDotsSyncSystem.DistanceHitResult> list = new List<UnitDotsSyncSystem.DistanceHitResult>();
		UnitDotsSyncSystem.GetCollidersInRange(center, num3, GameConst.Filter_MonsterAoe, list);
		HashSet<Entity> hashSet = new HashSet<Entity>();
		bool result = false;
		for (int i = 0; i < list.Count; i++)
		{
			UnitDotsSyncSystem.DistanceHitResult distanceHitResult = list[i];
			Entity entity = distanceHitResult.entity;
			if (hashSet.Contains(entity))
			{
				continue;
			}
			Vector3 dotsDamageCheckPoint = GetDotsDamageCheckPoint(entity, distanceHitResult.point);
			Vector3 direction2 = Tool2D.IgnoreZPoint(dotsDamageCheckPoint - center);
			float magnitude = direction2.magnitude;
			if (magnitude < num2 || magnitude > num3 || !IsTargetInSector(center, direction, num3, halfAngle, dotsDamageCheckPoint))
			{
				continue;
			}
			switch (UnitDotsSyncSystem.GetLayer(entity))
			{
			case 16777216u:
			{
				UnitDotsSyncSystem.ProcessHitSpell(entity, damage, out var _);
				hashSet.Add(entity);
				break;
			}
			case 512u:
			case 32768u:
			case 131072u:
			case 2097152u:
				if (UnitDotsSyncSystem.HasComponent<UnitProperty_Dots>(entity))
				{
					TakeDamageInfo_Dots info = TakeDamageInfo_Dots.NewInfo(myPpt.myEntity);
					info.damage = damage;
					info.knockbackForce = GetSafeDirection(direction2) * knockback;
					UnitDotsSyncSystem.AddTakeDamageRequest(entity, info);
					hashSet.Add(entity);
					result = true;
					CreateSlashHitEffect(dotsDamageCheckPoint, Tool2D.IgnoreZPoint(dotsDamageCheckPoint - center), clockwise);
				}
				break;
			}
		}
		return result;
	}

	private void CreateSlashHitEffect(Vector3 hitPoint, Vector3? direction = null, bool? clockwise = null)
	{
		Vector3 direction2 = (direction.HasValue ? Tool2D.IgnoreZPoint(direction.Value) : Tool2D.GetDir(UnityEngine.Random.Range(0f, 360f)));
		if (direction2.sqrMagnitude <= 0.0001f)
		{
			direction2 = Tool2D.GetDir(UnityEngine.Random.Range(0f, 360f));
		}
		GameObject gO = ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss56_SlashHit", hitPoint.IgnoreZ() + new Vector3(0f, 0f, -0.4f), 1f);
		gO.transform.right = GetSafeDirection(direction2);
		Vector3 localScale = gO.transform.localScale;
		localScale.y = Mathf.Abs(localScale.y) * ((clockwise == true) ? (-1f) : 1f);
		gO.transform.localScale = localScale;
	}

	private void SDS_StartFirstWaveDashShoot()
	{
		SDS_StageTimer = 0f;
		SDS_FirstWaveShot = false;
		SDS_FirstWaveLockedPlayerPoint = PlayerMgr.Inst.PlayerPointIgnoreZ;
		Vector3 targetPoint = SDS_GetFirstWaveTeleportPoint(SDS_FirstWaveCounter, SDS_FirstWaveLockedPlayerPoint);
		SelfTeleport(targetPoint, (SDS_FirstWaveCounter == 0) ? "Idle_NoWeapon" : "PistalShoot", useExactPose: false, flashPoseFacePlayer: false, null, 0f, lockFacingDuringEndSpriteHold: false, updateAnimationAfterEndSpriteHold: false, 0f, null, updateFaceToPlayerOnLanding: true, Mathf.Max(0f, SDS_FirstWaveDashRecoverTime));
		SDS_CurrentDashShootDelay = DashingRemainTimer + Mathf.Max(0f, SDS_FirstWaveShootDelay);
	}

	private void SDS_StartSecondWavePrepare()
	{
		SDS_SkillStage = 1;
		SelfTeleport(SDS_GetSecondWaveTeleportPoint(SDS_SecondWaveTeleportDistance), "PistalShoot");
		SDS_StageTimer = 0f - DashingRemainTimer;
		SDS_SecondWaveCounter = 0;
		SDS_SecondWaveTimer = 0f;
		SDS_SecondWaveFinishTimer = -1f;
		SDS_SecondWaveActiveShots.Clear();
		SDS_LastSecondWaveShot = null;
	}

	private void ResetBossPistolChargeParticleOnce()
	{
		bossPistolChargeParticlePlayedThisSkill = false;
	}

	private void PlayBossPistolChargeParticleOnce()
	{
		if (bossPistolChargeParticlePlayedThisSkill)
		{
			return;
		}
		bossPistolChargeParticlePlayedThisSkill = true;
		PlayBoss55CannonChargeSE();
		if (!(BossPistolChargeParticle == null))
		{
			if (!spineBodyRenderer.forceRenderingOff)
			{
				BossBodySpine.Update(0f);
			}
			BossPistolChargeParticle.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
			BossPistolChargeParticle.Play(withChildren: true);
		}
	}

	private void PlayBoss56PistalShootSE()
	{
		SEMgr.Inst.boss56PistalShoot.PlaySE();
	}

	private void PlayBoss56PistalCannonSE()
	{
		SEMgr.Inst.boss56PistalCannon.PlaySE();
	}

	private void PlayBoss56PistalCannonHitSE()
	{
		SEMgr.Inst.boss56PistalCannonHit.PlaySE();
	}

	private void PlayBoss56RectShotShock(ShockParam shockParam, Vector3 shootDirection)
	{
		if (!(shockParam.radius <= 0f) && !(shockParam.speed <= 0f) && !(shockParam.time <= 0f))
		{
			CamController.Inst.SetShock(shockParam, -GetSafeDirection(shootDirection));
		}
	}

	private void PlayBoss55CannonChargeSE()
	{
		SEMgr.Inst.boss55CannonCharge.PlaySE();
	}

	private void PlayBoss56CrossSlashSE()
	{
		SEMgr.Inst.boss56CrossSlash.PlaySE();
	}

	private void PlayBoss56SlashSE()
	{
		SEMgr.Inst.boss56Slash.PlaySE();
	}

	private void PlayBoss56SlashHitSE()
	{
		SEMgr.Inst.boss56SlashHit.PlaySE();
	}

	private void PlayBoss56SlashHitLowSE()
	{
		SEMgr.Inst.boss56SlashHitLow.PlaySE();
	}

	private void PlayBoss56FlashStepSE()
	{
		SEMgr.Inst.boss56FlashStep.PlaySE();
	}

	private void PlayBoss56ChargeSE()
	{
		SEMgr.Inst.boss56Charge.PlaySE();
	}

	private void PlayBoss56ChargeShortSE()
	{
		SEMgr.Inst.boss56ChargeShort.PlaySE();
	}

	private void PlayBoss56ChargeBurstSE()
	{
		SEMgr.Inst.boss56ChargeBurst.PlaySE();
	}

	private void PlayBoss56SwitchPhaseChargeSE()
	{
		SEMgr.Inst.boss56SwitchPhaseCharge.PlaySE();
	}

	private void PlayBoss56RemoteSingnalSE()
	{
		SEMgr.Inst.boss56RemoteSingnal.PlaySE();
	}

	private void PlayBoss56CommandShockWaveSE()
	{
		SEMgr.Inst.boss56CommandShockWave.PlaySE();
	}

	private void PlayBoss56ThrowGrenadeSE()
	{
		SEMgr.Inst.boss56ThrowGrenade.PlaySE();
	}

	private Vector3 SDS_GetFirstWaveTeleportPoint(int pointIndex, Vector3 lockedPlayerPoint)
	{
		Vector3 oldDir = ((SDS_FirstWaveStartFromLeft ? (pointIndex % 2 == 0) : ((byte)(pointIndex % 2) != 0)) ? Vector3.left : Vector3.right);
		float degree = UnityEngine.Random.Range(0f - SDS_FirstWaveTeleportSectorAngle, SDS_FirstWaveTeleportSectorAngle);
		Vector3 dir = Tool2D.GetDir(oldDir, degree);
		return Tool2D.IgnoreZPoint(lockedPlayerPoint + dir * Mathf.Max(0f, SDS_FirstWaveTeleportDistance));
	}

	private Vector3 SDS_GetSecondWaveTeleportPoint(float distance)
	{
		Vector3 playerPointIgnoreZ = PlayerMgr.Inst.PlayerPointIgnoreZ;
		Vector3 vector = Tool2D.IgnoreZPoint(LevelMgr.Inst.CurrentRoomCtrller.CenterPoint);
		Vector3 vector2 = ((playerPointIgnoreZ.y >= vector.y) ? Vector3.up : Vector3.down);
		Vector3 point = playerPointIgnoreZ + vector2 * Mathf.Max(0f, distance);
		point = SDS_ClampPointInsideCurrentRoom(point, 2f);
		Vector3 navMeshPointIngoreZ = Tool2D.GetNavMeshPointIngoreZ(point);
		return SDS_ClampPointInsideCurrentRoom(navMeshPointIngoreZ, 2f);
	}

	private Vector3 SDS_ClampPointInsideCurrentRoom(Vector3 point, float edgePadding = 0.75f)
	{
		SDS_GetCurrentRoomRect(out var minX, out var maxX, out var minY, out var maxY);
		edgePadding = Mathf.Max(0f, edgePadding);
		if (maxX - minX > edgePadding * 2f)
		{
			minX += edgePadding;
			maxX -= edgePadding;
		}
		if (maxY - minY > edgePadding * 2f)
		{
			minY += edgePadding;
			maxY -= edgePadding;
		}
		point.x = Mathf.Clamp(point.x, minX, maxX);
		point.y = Mathf.Clamp(point.y, minY, maxY);
		point.z = 0f;
		return point;
	}

	private void SDS_GetCurrentRoomRect(out float minX, out float maxX, out float minY, out float maxY)
	{
		Vector3 vector = Tool2D.IgnoreZPoint(LevelMgr.Inst.CurrentRoomCtrller.CenterPoint);
		RoomConfig roomCfg = LevelMgr.Inst.CurrentRoomCtrller.roomCfg;
		float num = ((roomCfg.theme8Width > 0) ? roomCfg.theme8Width : roomCfg.width);
		float num2 = ((roomCfg.theme8Height > 0) ? roomCfg.theme8Height : roomCfg.height);
		if (num <= 0f)
		{
			num = LevelMgr.Inst.CurrentRoomCtrller.RoomScale.x;
		}
		if (num2 <= 0f)
		{
			num2 = LevelMgr.Inst.CurrentRoomCtrller.RoomScale.y;
		}
		minX = vector.x - num * 0.5f;
		maxX = vector.x + num * 0.5f;
		minY = vector.y - num2 * 0.5f;
		maxY = vector.y + num2 * 0.5f;
	}

	private void SDS_CreateFirstWaveBurstShoot(Vector3 shootOrigin, Vector3 lockedPlayerPoint)
	{
		int num = Mathf.Max(0, Mathf.RoundToInt(SDS_FirstWaveBurstBulletCount));
		float num2 = Mathf.Max(0f, SDS_FirstWaveBurstSectorAngle);
		if (num <= 0)
		{
			return;
		}
		Vector3 position;
		Vector3 direction;
		bool flag = TryGetSpinePistolMuzzlePose(out position, out direction);
		if (!flag)
		{
			position = SDS_GetPistolShootOrigin(shootOrigin);
		}
		Vector3 safeDirection = GetSafeDirection(lockedPlayerPoint - position);
		PlayBoss56PistalShootSE();
		SDS_CreateFirstWaveMuzzleFlashes(position, flag ? direction : safeDirection, Mathf.Max(0f, SDS_FirstWaveMuzzleFlashSectorAngle));
		if (num == 1)
		{
			SDS_CreateBullet(position, safeDirection, SDS_FirstWaveBulletSpeed);
			return;
		}
		for (int i = 0; i < num; i++)
		{
			float degree = (0f - num2) * 0.5f + num2 / (float)(num - 1) * (float)i;
			SDS_CreateBullet(position, Tool2D.GetDir(safeDirection, degree), SDS_FirstWaveBulletSpeed);
		}
	}

	private void SDS_CreateBullet(Vector3 shootOrigin, Vector3 shootDirection, float bulletSpeed)
	{
		Boss56Bullet component = ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss56_Bullet", shootOrigin.IgnoreZ() + new Vector3(0f, 0f, SDS_BulletSpawnHeight)).GetComponent<Boss56Bullet>();
		component.Initialize(GetSafeDirection(shootDirection), Mathf.Max(0f, bulletSpeed), myPpt.myEntity, SDS_BulletLifeTime);
		RegisterActiveGunBladeBullet(component);
	}

	private Vector3 SDS_GetPistolShootOrigin(Vector3 fallbackOrigin)
	{
		if (!(PistolShootTransform != null))
		{
			return fallbackOrigin;
		}
		return PistolShootTransform.position;
	}

	private void SDS_CreateFirstWaveMuzzleFlashes(Vector3 origin, Vector3 shootDirection, float sectorAngle)
	{
		int num = Mathf.Max(0, SDS_FirstWaveMuzzleFlashCount);
		if (num <= 0)
		{
			return;
		}
		if (num == 1)
		{
			SDS_CreateMuzzleFlash("EF_Boss56_MuzzleFlashSmall", origin + new Vector3(0f, 0f, SDS_BulletSpawnHeight), shootDirection);
			return;
		}
		for (int i = 0; i < num; i++)
		{
			float degree = (0f - sectorAngle) * 0.5f + sectorAngle / (float)(num - 1) * (float)i;
			SDS_CreateMuzzleFlash("EF_Boss56_MuzzleFlashSmall", origin + new Vector3(0f, 0f, SDS_BulletSpawnHeight), Tool2D.GetDir(shootDirection, degree));
		}
	}

	private BoxWarningArea CreateCenteredBoxWarning(Vector3 center, Vector3 direction, float length, float width, float duration, bool expandFromCenter)
	{
		BoxWarningArea component = ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss56_SlashBoxWarningArea", center.IgnoreZ()).GetComponent<BoxWarningArea>();
		component.Register(direction, length, width, duration, expandFromCenter);
		return component;
	}

	private void SDS_StartLockedBoxWarning()
	{
		Vector3 origin = base.transform.position.IgnoreZ();
		float num = Mathf.Max(0.0001f, SDS_SecondWaveWarningDuration);
		float num2 = SDS_NormalizePercent(SDS_SecondWaveWarningLockPercent);
		float length = Mathf.Max(0.0001f, SDS_SecondWaveBoxLength);
		float width = Mathf.Max(0.0001f, SDS_SecondWaveBoxWidth);
		float time = Time.time;
		SDSSecondWaveShotData sDSSecondWaveShotData = new SDSSecondWaveShotData
		{
			Direction = SDS_GetSecondWaveAimDirection(origin),
			LockTime = time + num * num2,
			FireTime = time + num
		};
		SDS_SecondWaveActiveShots.Add(sDSSecondWaveShotData);
		StartCoroutine(SDS_LockedBoxWarningRoutine(origin, num, length, width, sDSSecondWaveShotData));
	}

	private float SDS_NormalizePercent(float percent)
	{
		if (percent > 1f)
		{
			percent *= 0.01f;
		}
		return Mathf.Clamp01(percent);
	}

	private IEnumerator SDS_LockedBoxWarningRoutine(Vector3 origin, float duration, float length, float width, SDSSecondWaveShotData shotData)
	{
		Vector3 direction = shotData.Direction;
		BoxWarningArea warning = ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss56_SlashBoxWarningArea", origin + direction * length * 0.5f).GetComponent<BoxWarningArea>();
		warning.Register(direction, length, width, duration, SDS_SecondWaveBoxExpandFromCenter);
		while (Time.time < shotData.FireTime)
		{
			if (Time.time < shotData.LockTime)
			{
				direction = (shotData.Direction = SDS_GetSecondWaveAimDirection(origin));
				warning.transform.position = origin + direction * length * 0.5f;
				warning.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * 57.29578f);
			}
			yield return null;
		}
		SDS_UpdateSecondWaveFacing();
		SDS_FireLockedBoxShot(origin, direction, length, width);
		shotData.FireTime = Time.time;
		SDS_LastSecondWaveShot = shotData;
		SDS_SecondWaveActiveShots.Remove(shotData);
	}

	private Vector3 SDS_GetSecondWaveAimDirection(Vector3 origin)
	{
		Vector3 vector = PlayerMgr.Inst.PlayerPointIgnoreZ + new Vector3(0f, BossShoulderHeight, 0f);
		return GetSafeDirection(vector - origin);
	}

	private void SDS_FireLockedBoxShot(Vector3 origin, Vector3 direction, float length, float width)
	{
		if (!TryGetSpinePistolMuzzlePose(out var position, out var direction2))
		{
			position = SDS_GetPistolShootOrigin(origin);
			direction2 = ((PistolShootTransform != null) ? GetSafeDirection(PistolShootTransform.right) : GetSafeDirection(direction));
		}
		PlayBoss56PistalCannonSE();
		PlayBoss56RectShotShock(SDS_SecondWaveBoxShotShock, direction);
		SDS_CreateMuzzleFlash("EF_Boss56_MuzzleFlashLarge", position, direction2, alignUp: true);
		FireRectShoot(origin, direction, length, width, Math.Max(0f, SDS_SecondWaveBoxDamage));
	}

	private void FireRectShoot(Vector3 origin, Vector3 direction, float length, float width, BigDouble damage, HashSet<Entity> damagedEntities = null)
	{
		CreateEnergyBullet(origin, direction, length, width);
		if (DealBoxDamageDots(origin, direction, length, width, damage, EnergyBulletRectKnockback, damagedEntities, out var hitPoint, null, createSlashHitEffect: false, randomSlashHitDirection: false, null))
		{
			CreateEnergyBulletHit(hitPoint, direction);
			PlayBoss56PistalCannonHitSE();
		}
	}

	private void CreateEnergyBullet(Vector3 origin, Vector3 direction, float length, float width)
	{
		Vector3 safeDirection = GetSafeDirection(direction);
		Vector3 self = origin + direction * 2.4f;
		GameObject gO = ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss56_EnergyBullet", self.IgnoreZ() + new Vector3(0f, 0f, -1.3f), 2f);
		gO.transform.right = safeDirection;
		gO.transform.localScale = new Vector3(1f, width / 3f, 1f);
	}

	private void CreateEnergyBulletHit(Vector3 hitPoint, Vector3 direction)
	{
		ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss56_EnergyBulletHit", hitPoint.IgnoreZ() - direction * 0.5f + new Vector3(0f, 0f, -0.8f), 1f).transform.right = GetSafeDirection(direction);
	}

	private void SDS_CreateMuzzleFlash(string effectName, Vector3 origin, Vector3 direction, bool alignUp = false)
	{
		GameObject gO = ObjPoolMgr.Inst.GetGO("Prefabs/EF/" + effectName, origin.IgnoreZ(), 1f);
		if (alignUp)
		{
			gO.transform.up = GetSafeDirection(direction);
			gO.transform.Rotate(Vector3.forward, 90f, Space.World);
		}
		else
		{
			gO.transform.right = GetSafeDirection(direction);
		}
	}

	private void SCC_StartToCenterCrossSlash()
	{
		SCC_ReleaseFourthWaveFaceLock();
		SCC_SkillStage = 0;
		SCC_StageTimer = 0f;
		SCC_ThirdWaveCounter = 0;
		SCC_FourthWaveWarningCreated = false;
		SCC_ThirdWaveCenter = PlayerMgr.Inst.PlayerPointIgnoreZ;
		SCC_ThirdWaveClockwise = SCC_NextThirdWaveClockwise;
		SCC_NextThirdWaveClockwise = !SCC_NextThirdWaveClockwise;
		SCC_StartThirdWaveDashShoot();
	}

	private void SCC_UpdateToCenterCrossSlash()
	{
		SCC_StageTimer += Time.deltaTime;
		switch (SCC_SkillStage)
		{
		case 0:
		{
			if (!SCC_ThirdWaveShot && SCC_StageTimer >= SCC_CurrentThirdDashShootDelay)
			{
				SCC_ThirdWaveShot = true;
				SCC_CreateThirdWaveEvenThickShoot(base.transform.position.IgnoreZ(), GetSafeDirection(SCC_ThirdWaveCenter - base.transform.position.IgnoreZ()));
			}
			float num6 = Mathf.Max(SCC_ThirdWaveInterval, SCC_CurrentThirdDashShootDelay);
			if (!(SCC_StageTimer < num6))
			{
				SCC_ThirdWaveCounter++;
				if (SCC_ThirdWaveCounter < Mathf.Max(1, SCC_ThirdWaveTeleportCount))
				{
					SCC_StartThirdWaveDashShoot();
				}
				else
				{
					SCC_StartFourthWavePrepare();
				}
			}
			break;
		}
		case 1:
		{
			float num = Mathf.Max(0f, SCC_ThirdStartFourthDelay);
			float num2 = Mathf.Max(0.0001f, SCC_FourthWaveWarningDuration);
			if (SCC_StageTimer < num)
			{
				break;
			}
			if (!SCC_FourthWaveWarningCreated)
			{
				SCC_FourthWaveWarningCreated = true;
				SCC_CreateFourthWaveCrossWarnings();
				SCC_StartFourthWaveChargeVisual();
			}
			float num3 = SCC_StageTimer - num;
			float num4 = num2 * SDS_NormalizePercent(SCC_FourthWaveWarningFollowPlayerPercent);
			if (!SCC_FourthWaveSlashTeleported && num3 < num4)
			{
				SCC_UpdateFourthWaveWarningCenter(PlayerMgr.Inst.PlayerPointIgnoreZ);
			}
			if (!SCC_FourthWaveSlashTeleported)
			{
				float num5 = Mathf.Clamp(SCC_FourthWavePreSlashTeleportLeadTime, 0f, num2);
				if (SCC_StageTimer >= num + num2 - num5)
				{
					SCC_StartFourthWaveSlashTeleport();
				}
			}
			if (!SCC_FourthWaveDamageDealt && SCC_StageTimer >= num + num2)
			{
				SCC_FourthWaveDamageDealt = true;
				SCC_StopGunBladeChargeParticle();
				SCC_DealFourthWaveCrossDamage();
				SCC_TryEndFourthWaveAfterSlashPose();
			}
			break;
		}
		}
	}

	private void SCC_StartThirdWaveDashShoot()
	{
		SCC_StageTimer = 0f;
		SCC_ThirdWaveShot = false;
		int num = Mathf.Max(1, SCC_ThirdWaveTeleportCount);
		float num2 = (SCC_ThirdWaveClockwise ? (-1f) : 1f);
		Vector3 dir = Tool2D.GetDir(360f / (float)num * (float)SCC_ThirdWaveCounter * num2);
		Vector3 targetPoint = SCC_ThirdWaveCenter + dir * Mathf.Max(0f, SCC_ThirdWaveTeleportDistance);
		SCC_CurrentThirdDashShootDelay = SelfTeleport(targetPoint, "Idle_WithWeaponBackward", useExactPose: true, flashPoseFacePlayer: true) + Mathf.Max(0f, SCC_ThirdWaveShootDelay);
	}

	private void SCC_StartFourthWavePrepare()
	{
		SCC_SkillStage = 1;
		SCC_StageTimer = 0f;
		SCC_FourthWaveWarningCreated = false;
		SCC_FourthWaveSlashTeleported = false;
		SCC_FourthWaveDamageDealt = false;
		SCC_FourthWaveAfterSlashPoseFinished = false;
		SCC_FourthWaveFaceLockActive = false;
		SCC_FourthWaveCenter = PlayerMgr.Inst.PlayerPointIgnoreZ;
	}

	private void SCC_CreateThirdWaveEvenThickShoot(Vector3 shootOrigin, Vector3 shootDirection)
	{
		int num = Mathf.Max(0, Mathf.RoundToInt(SCC_ThirdWaveShootCount));
		if (num % 2 != 0)
		{
			num++;
		}
		float num2 = Mathf.Max(0f, SCC_ThirdWaveShootSectorAngle);
		int num3 = Mathf.Max(1, SCC_ThirdWaveShootThickness);
		if (num <= 0)
		{
			return;
		}
		float num4 = Mathf.Max(0f, SCC_ThirdWaveBaseAngleScatter);
		if (num4 > 0f)
		{
			shootDirection = Tool2D.GetDir(shootDirection, UnityEngine.Random.Range(0f - num4, num4));
		}
		PlayBoss56PistalShootSE();
		SCC_CreateThirdWaveMuzzleFlashes(shootOrigin, shootDirection);
		float num5 = Mathf.Max(0f, SCC_ThirdWaveThicknessAngleInterval);
		for (int i = 0; i < num3; i++)
		{
			float degree = ((float)i - (float)(num3 - 1) * 0.5f) * num5;
			Vector3 dir = Tool2D.GetDir(shootDirection, degree);
			for (int j = 0; j < num; j++)
			{
				float degree2 = (0f - num2) * 0.5f + num2 / (float)(num - 1) * (float)j;
				Vector3 dir2 = Tool2D.GetDir(dir, degree2);
				SCC_CreateBullet(shootOrigin, dir2, SCC_ThirdWaveBulletSpeed);
			}
		}
	}

	private void SCC_CreateBullet(Vector3 shootOrigin, Vector3 shootDirection, float bulletSpeed)
	{
		Boss56Bullet component = ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss56_Bullet", shootOrigin.IgnoreZ() + new Vector3(0f, 0f, SCC_BulletSpawnHeight)).GetComponent<Boss56Bullet>();
		component.Initialize(GetSafeDirection(shootDirection), Mathf.Max(0f, bulletSpeed), myPpt.myEntity, SCC_BulletLifeTime);
		RegisterActiveGunBladeBullet(component);
	}

	private void SCC_CreateThirdWaveMuzzleFlashes(Vector3 shootOrigin, Vector3 shootDirection)
	{
		int num = Mathf.Max(0, SCC_ThirdWaveMuzzleFlashCount);
		if (num > 0)
		{
			float num2 = ((SCC_ThirdWaveMuzzleFlashSectorAngle > 0f) ? SCC_ThirdWaveMuzzleFlashSectorAngle : Mathf.Max(0f, SCC_ThirdWaveShootSectorAngle));
			float num3 = Mathf.Max(0f, SCC_ThirdWaveMuzzleFlashDistance);
			Vector3 position;
			Vector3 direction;
			bool flag = TryGetSpinePistolMuzzlePose(out position, out direction);
			for (int i = 0; i < num; i++)
			{
				float degree = ((num == 1) ? 0f : ((0f - num2) * 0.5f + num2 / (float)(num - 1) * (float)i));
				Vector3 dir = Tool2D.GetDir(flag ? direction : shootDirection, degree);
				Vector3 origin = (flag ? position : (shootOrigin.IgnoreZ() + dir * num3 + new Vector3(0f, 0f, SCC_BulletSpawnHeight)));
				SDS_CreateMuzzleFlash("EF_Boss56_MuzzleFlashSmall", origin, dir);
			}
		}
	}

	private void SCC_CreateFourthWaveCrossWarnings()
	{
		float duration = Mathf.Max(0.0001f, SCC_FourthWaveWarningDuration);
		float length = Mathf.Max(0.0001f, SCC_FourthWaveBoxLength);
		float width = Mathf.Max(0.0001f, SCC_FourthWaveBoxWidth);
		Vector3 dir = Tool2D.GetDir(SCC_FourthWaveBaseAngle);
		Vector3 dir2 = Tool2D.GetDir(dir, 90f);
		PlayBoss56ChargeSE();
		SCC_FourthWaveWarnings.Clear();
		SCC_FourthWaveCenter = PlayerMgr.Inst.PlayerPointIgnoreZ;
		SCC_FourthWaveWarnings.Add(CreateCenteredBoxWarning(SCC_FourthWaveCenter, dir, length, width, duration, SCC_FourthWaveBoxExpandFromCenter));
		SCC_FourthWaveWarnings.Add(CreateCenteredBoxWarning(SCC_FourthWaveCenter, dir2, length, width, duration, SCC_FourthWaveBoxExpandFromCenter));
	}

	private void SCC_UpdateFourthWaveWarningCenter(Vector3 center)
	{
		SCC_FourthWaveCenter = center.IgnoreZ();
		for (int num = SCC_FourthWaveWarnings.Count - 1; num >= 0; num--)
		{
			BoxWarningArea boxWarningArea = SCC_FourthWaveWarnings[num];
			if (boxWarningArea == null || !boxWarningArea.gameObject.activeInHierarchy)
			{
				SCC_FourthWaveWarnings.RemoveAt(num);
			}
			else
			{
				boxWarningArea.transform.position = SCC_FourthWaveCenter;
			}
		}
	}

	private void SCC_StartFourthWaveChargeVisual()
	{
		SetBossBodyAlphaForDash(0f);
		PlayFlashPose("PrepareSlash3");
		SetFlashBlurStrength(0f, 0f);
		FaceToPlayer();
		UpdateFaceDirection();
		SCC_FourthWaveSlashPoseFaceRight = isFaceRight;
		SCC_LockFourthWaveFaceDirection();
		SyncFlashSpineFacing();
		SCC_PlayGunBladeChargeParticle();
	}

	private void SCC_StartFourthWaveSlashTeleport()
	{
		SCC_FourthWaveSlashTeleported = true;
		float num = Mathf.Max(0.0001f, SCC_FourthWaveBoxLength);
		Vector3 vector = SCC_FourthWaveCenter.IgnoreZ();
		Vector3 direction = base.transform.position.IgnoreZ() - vector;
		if (direction.sqrMagnitude <= 0.0001f)
		{
			direction = PlayerMgr.Inst.PlayerPointIgnoreZ - vector;
		}
		Vector3 vector2 = -GetSafeDirection(direction);
		Vector3 point = vector + vector2 * num * Mathf.Max(0f, SCC_FourthWaveSlashTeleportDistanceRatio);
		point = SCC_GetRoomNavPoint(point);
		isFaceRight = SCC_FourthWaveSlashPoseFaceRight;
		SelfTeleport(point, "PrepareSlash3", useExactPose: true, flashPoseFacePlayer: false, "SlashDone2", Mathf.Max(0f, SCC_FourthWaveAfterSlashSpriteHoldDuration), lockFacingDuringEndSpriteHold: true, updateAnimationAfterEndSpriteHold: false, SCC_FourthWaveAfterSlashBlurEndPercent, SCC_OnFourthWaveAfterSlashPoseFinished, updateFaceToPlayerOnLanding: false);
	}

	private void SCC_LockFourthWaveFaceDirection()
	{
		if (!SCC_FourthWaveFaceLockActive)
		{
			SCC_FourthWavePreviousLockFaceDirection = lockCurrentFaceDirection;
			SCC_FourthWaveFaceLockActive = true;
			lockCurrentFaceDirection = true;
		}
	}

	private void SCC_ReleaseFourthWaveFaceLock()
	{
		if (SCC_FourthWaveFaceLockActive)
		{
			lockCurrentFaceDirection = SCC_FourthWavePreviousLockFaceDirection;
			SCC_FourthWaveFaceLockActive = false;
		}
	}

	private void SCC_OnFourthWaveAfterSlashPoseFinished()
	{
		SCC_FourthWaveAfterSlashPoseFinished = true;
		SCC_TryEndFourthWaveAfterSlashPose();
	}

	private void SCC_TryEndFourthWaveAfterSlashPose()
	{
		if (currentSkill == Boss56SkillType.SToCenterCrossSlash && SCC_FourthWaveDamageDealt && SCC_FourthWaveAfterSlashPoseFinished)
		{
			SCC_ReleaseFourthWaveFaceLock();
			EndCurrentCastingSkill();
		}
	}

	private Vector3 SCC_GetRoomNavPoint(Vector3 point)
	{
		Vector3 startPoint = SCC_ClampPointInsideCurrentRoom(point);
		return SCC_ClampPointInsideCurrentRoom(Tool2D.GetNavMeshPointIngoreZ(startPoint));
	}

	private Vector3 SCC_ClampPointInsideCurrentRoom(Vector3 point)
	{
		SDS_GetCurrentRoomRect(out var minX, out var maxX, out var minY, out var maxY);
		float num = Mathf.Max(0f, SCC_FourthWaveTeleportRoomEdgePadding);
		if (maxX - minX > num * 2f)
		{
			minX += num;
			maxX -= num;
		}
		if (maxY - minY > num * 2f)
		{
			minY += num;
			maxY -= num;
		}
		point.x = Mathf.Clamp(point.x, minX, maxX);
		point.y = Mathf.Clamp(point.y, minY, maxY);
		point.z = 0f;
		return point;
	}

	private void SCC_PlayGunBladeChargeParticle()
	{
		if (!(GunBladeChargeParticle == null))
		{
			GunBladeChargeParticle.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
			GunBladeChargeParticle.Play(withChildren: true);
		}
	}

	private void SCC_StopGunBladeChargeParticle()
	{
		if (!(GunBladeChargeParticle == null))
		{
			GunBladeChargeParticle.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmitting);
		}
	}

	private void SCC_DealFourthWaveCrossDamage()
	{
		float num = Mathf.Max(0.0001f, SCC_FourthWaveBoxLength);
		float width = Mathf.Max(0.0001f, SCC_FourthWaveBoxWidth);
		Vector3 dir = Tool2D.GetDir(SCC_FourthWaveBaseAngle);
		Vector3 dir2 = Tool2D.GetDir(dir, 90f);
		Vector3 firstStartPoint = SCC_FourthWaveCenter - dir * num * 0.5f;
		Vector3 secondStartPoint = SCC_FourthWaveCenter - dir2 * num * 0.5f;
		PlayBoss56CrossSlashSE();
		SCC_CreateFourthWaveSlashLineEffect(dir, num, width);
		SCC_CreateFourthWaveSlashLineEffect(dir2, num, width);
		if (DealTwoBoxDamageDots(firstStartPoint, dir, secondStartPoint, dir2, num, width, Math.Max(0f, SCC_FourthWaveBoxDamage), SCC_BoxKnockback, createSlashHitEffect: true, randomSlashHitDirection: true, null))
		{
			PlayBoss56SlashHitSE();
		}
	}

	private void SCC_CreateFourthWaveSlashLineEffect(Vector3 direction, float length, float width)
	{
		GameObject gO = ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss56_SlashLine", SCC_FourthWaveCenter.IgnoreZ(), Mathf.Max(0.0001f, SCC_FourthWaveSlashLineEffectDuration));
		gO.transform.right = GetSafeDirection(direction);
		if (gO.TryGetComponent<Boss56SlashLine3SliceController>(out var component))
		{
			component.slashWidth = Mathf.Max(0.0001f, width);
			component.Play(Mathf.Max(0.0001f, length));
		}
	}

	private void SGS_StartGrenadeRingSlash()
	{
		Vector3 targetPoint = SGS_GetTeleportPoint();
		float teleportDelay = SelfTeleport(targetPoint, "Idle_NoWeapon");
		StartCoroutine(SGS_GrenadeRingSlashRoutine(teleportDelay, DashingRemainTimer));
	}

	private void SGS_UpdateGrenadeRingSlash()
	{
		if (SGS_IsSkillFinished)
		{
			EndCurrentCastingSkill();
		}
	}

	private IEnumerator SGS_GrenadeRingSlashRoutine(float teleportDelay, float teleportVisualDuration)
	{
		float num = Mathf.Max(Mathf.Max(0f, teleportDelay), Mathf.Max(0f, teleportVisualDuration));
		if (num > 0f)
		{
			yield return new WaitForSeconds(num);
		}
		if (currentSkill != Boss56SkillType.SGrenadeRingSlash)
		{
			yield break;
		}
		PlayAnimation(AnimationActions.ThrowGrenade);
		float num2 = Mathf.Max(0f, SGS_StartThrowDelay);
		if (num2 > 0f)
		{
			yield return new WaitForSeconds(num2);
		}
		if (currentSkill != Boss56SkillType.SGrenadeRingSlash)
		{
			yield break;
		}
		Vector3 origin = base.transform.position.IgnoreZ();
		yield return SGS_ThrowGrenadesRoutine(origin);
		if (currentSkill == Boss56SkillType.SGrenadeRingSlash)
		{
			yield return SGS_WaitBeforeSlashPrepare();
			if (currentSkill == Boss56SkillType.SGrenadeRingSlash)
			{
				yield return SGS_TrackingSlashRoutine(origin);
			}
		}
	}

	private IEnumerator SGS_WaitBeforeSlashPrepare()
	{
		float num = Mathf.Max(0f, SGS_StartSlashDelay);
		if (num > 0f)
		{
			yield return new WaitForSeconds(num);
		}
		else
		{
			yield return null;
		}
	}

	private Vector3 SGS_GetTeleportPoint()
	{
		Vector3 playerPointIgnoreZ = PlayerMgr.Inst.PlayerPointIgnoreZ;
		float num = Mathf.Max(0f, SGS_TeleportDistance);
		int num2 = Mathf.Max(1, SGS_TeleportPointSampleCount);
		for (int i = 0; i < num2; i++)
		{
			Vector3 dir = Tool2D.GetDir(UnityEngine.Random.Range(0f, 360f));
			Vector3 point = playerPointIgnoreZ + dir * num;
			if (SGS_IsPointInsideCurrentRoom(point))
			{
				return SGS_GetRoomNavPoint(point);
			}
		}
		Vector3 vector = Tool2D.IgnoreZPoint(LevelMgr.Inst.CurrentRoomCtrller.CenterPoint);
		Vector3 safeDirection = GetSafeDirection(vector - playerPointIgnoreZ);
		return SGS_GetRoomNavPoint(playerPointIgnoreZ + safeDirection * num);
	}

	private IEnumerator SGS_ThrowGrenadesRoutine(Vector3 origin)
	{
		List<Vector3> points = new List<Vector3>();
		bool clockwise = UnityEngine.Random.value < 0.5f;
		SGS_AddAnnulusGrenadePoints(points, origin, SGS_OuterGrenadeCount, SGS_OuterGrenadeInnerRadius, SGS_OuterGrenadeOuterRadius, clockwise);
		float outerExplosionRadius = SGS_GetGrenadeExplosionRadius(SGS_OuterGrenadeRange);
		float outerThrowInterval = SGS_GetGrenadeThrowInterval(points.Count);
		bool throwGrenadeSEPlayed = false;
		for (int i = 0; i < points.Count; i++)
		{
			if (currentSkill != Boss56SkillType.SGrenadeRingSlash)
			{
				yield break;
			}
			if (!throwGrenadeSEPlayed)
			{
				throwGrenadeSEPlayed = true;
				PlayBoss56ThrowGrenadeSE();
			}
			SGS_CreateGrenade(origin, points[i], outerExplosionRadius);
			if (outerThrowInterval > 0f && i < points.Count - 1)
			{
				yield return new WaitForSeconds(outerThrowInterval);
			}
		}
		points.Clear();
		SGS_AddCircleGrenadePoints(points, origin, SGS_InnerGrenadeCount, SGS_InnerGrenadeRadius);
		float explosionRadius = SGS_GetGrenadeExplosionRadius(SGS_InnerGrenadeRange);
		float fuseTime = SGS_GetInnerGrenadeFuseTime();
		for (int j = 0; j < points.Count; j++)
		{
			if (currentSkill != Boss56SkillType.SGrenadeRingSlash)
			{
				break;
			}
			if (!throwGrenadeSEPlayed)
			{
				throwGrenadeSEPlayed = true;
				PlayBoss56ThrowGrenadeSE();
			}
			SGS_CreateGrenade(origin, points[j], explosionRadius, fuseTime);
		}
	}

	private void SGS_AddAnnulusGrenadePoints(List<Vector3> points, Vector3 center, int count, float innerRadius, float outerRadius, bool clockwise)
	{
		count = Mathf.Max(0, count);
		innerRadius = Mathf.Max(0f, innerRadius);
		outerRadius = Mathf.Max(innerRadius, outerRadius);
		if (count > 0 && !(outerRadius <= 0f))
		{
			float num = UnityEngine.Random.Range(0f, 360f);
			float num2 = 360f / (float)count * (clockwise ? (-1f) : 1f);
			float a = innerRadius * innerRadius;
			float b = outerRadius * outerRadius;
			for (int i = 0; i < count; i++)
			{
				float degree = num + (float)i * num2;
				float t = Mathf.Repeat(((float)i + 0.5f) * 0.618034f, 1f);
				float num3 = Mathf.Sqrt(Mathf.Lerp(a, b, t));
				points.Add(center + Tool2D.GetDir(degree) * num3);
			}
		}
	}

	private void SGS_AddCircleGrenadePoints(List<Vector3> points, Vector3 center, int count, float radius)
	{
		count = Mathf.Max(0, count);
		radius = Mathf.Max(0f, radius);
		if (count <= 0)
		{
			return;
		}
		if (radius <= 0f)
		{
			points.Add(center);
			return;
		}
		float num = UnityEngine.Random.Range(0f, 360f);
		float num2 = 360f / (float)count;
		for (int i = 0; i < count; i++)
		{
			float degree = num + (float)i * num2;
			points.Add(center + Tool2D.GetDir(degree) * radius);
		}
	}

	private void SGS_CreateGrenade(Vector3 origin, Vector3 targetPos, float explosionRadius)
	{
		targetPos = Tool2D.IgnoreZPoint(targetPos);
		float num = Tool2D.IgnoreZDistance(origin, targetPos);
		float fuseTime = SGS_GrenadeBaseExplosionDelayTime + num * SGS_GrenadeBonusExplosionDelayPerDistance;
		SGS_CreateGrenade(origin, targetPos, explosionRadius, fuseTime);
	}

	private void SGS_CreateGrenade(Vector3 origin, Vector3 targetPos, float explosionRadius, float fuseTime)
	{
		targetPos = Tool2D.IgnoreZPoint(targetPos);
		Boss56Grenade component = ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss56_CommanderGrenade", origin.IgnoreZ() + new Vector3(0f, 0f, -0.5f)).GetComponent<Boss56Grenade>();
		component.InitialData(fuseTime, explosionRadius, SGS_GrenadeDamage, targetPos, SGS_GrenadeMoveToTargetPointDuration);
		RegisterActiveGunBladeGrenade(component);
	}

	private float SGS_GetGrenadeExplosionRadius(float configuredRadius)
	{
		if (!(configuredRadius > 0f))
		{
			return SGS_GrenadeRange;
		}
		return configuredRadius;
	}

	private float SGS_GetGrenadeThrowInterval(int grenadeCount)
	{
		if (grenadeCount <= 1)
		{
			return 0f;
		}
		return Mathf.Max(0f, SGS_GrenadeThrowSweepDuration) / (float)(grenadeCount - 1);
	}

	private float SGS_GetInnerGrenadeFuseTime()
	{
		if (!(SGS_InnerGrenadeFuseTime > 0f))
		{
			return SGS_GrenadeBaseExplosionDelayTime;
		}
		return SGS_InnerGrenadeFuseTime;
	}

	private IEnumerator SGS_TrackingSlashRoutine(Vector3 origin)
	{
		float duration = Mathf.Max(0.0001f, SGS_SlashChargeDuration);
		float radius = Mathf.Max(0.0001f, SGS_SlashRadius);
		float angle = ((SGS_SlashAngle <= 0f) ? 270f : SGS_SlashAngle);
		float trackDuration = ((SGS_SlashTrackDuration > 0f) ? Mathf.Min(SGS_SlashTrackDuration, duration) : duration);
		float prepareVisualStartDelay = Mathf.Clamp(SGS_SlashPrepareVisualStartDelay, 0f, duration);
		Vector3 direction = (SGS_SlashCurrentDirection = GetSafeDirection(PlayerMgr.Inst.PlayerPointIgnoreZ - origin));
		SectorWarningArea warning = CreateSlashSectorWarning(origin, direction, radius, angle, duration);
		float timer = 0f;
		bool prepareVisualStarted = false;
		while (timer < duration)
		{
			if (currentSkill != Boss56SkillType.SGrenadeRingSlash)
			{
				SGS_StopSlashVisual();
				yield break;
			}
			if (timer < trackDuration)
			{
				Vector3 safeDirection = GetSafeDirection(PlayerMgr.Inst.PlayerPointIgnoreZ - origin);
				direction = SGS_RotateSlashDirection(direction, safeDirection);
			}
			warning.transform.right = direction;
			SGS_SlashCurrentDirection = direction;
			if (!prepareVisualStarted && timer >= prepareVisualStartDelay)
			{
				prepareVisualStarted = true;
				SGS_StartSlashPrepareVisual(direction);
				PlayBoss56ChargeSE();
			}
			if (prepareVisualStarted)
			{
				SGS_UpdateSlashPrepareVisual(direction);
			}
			else
			{
				PlayAnimationIfChanged(AnimationActions.ThrowGrenade);
			}
			timer += Time.deltaTime;
			yield return null;
		}
		if (currentSkill != Boss56SkillType.SGrenadeRingSlash)
		{
			SGS_StopSlashVisual();
			yield break;
		}
		SGS_SlashCurrentDirection = direction;
		if (!prepareVisualStarted)
		{
			SGS_StartSlashPrepareVisual(direction);
			PlayBoss56ChargeSE();
		}
		SGS_UpdateSlashPrepareVisual(direction);
		PlayBoss56SlashSE();
		SGS_CreateSlashEffect(origin, direction, radius);
		if (DealSectorDamageDots(origin, direction, radius, angle, Math.Max(0f, SGS_SlashDamage), SGS_SlashKnockback, SGS_SlashDamageRangeShrink, createSlashHitEffect: true, (Mathf.Abs(direction.x) > 0.001f) ? (direction.x >= 0f) : isFaceRight))
		{
			PlayBoss56SlashHitSE();
		}
		yield return SGS_SlashAfterVisualRoutine(direction);
		if (currentSkill == Boss56SkillType.SGrenadeRingSlash)
		{
			SGS_IsSkillFinished = true;
		}
	}

	private void SGS_StartSlashPrepareVisual(Vector3 direction)
	{
		direction = GetSafeDirection(direction);
		SGS_SlashCurrentDirection = direction;
		if (SGS_SlashPrepareVisualActive)
		{
			SGS_UpdateSlashPrepareVisual(direction);
			return;
		}
		SGS_SlashPrepareVisualActive = true;
		SCC_PlayGunBladeChargeParticle();
		StartCoroutine(SGS_SlashPrepareVisualBlurRoutine(direction));
	}

	private void SGS_UpdateSlashPrepareVisual(Vector3 direction)
	{
		direction = GetSafeDirection(direction);
		SGS_SlashCurrentDirection = direction;
		SGS_LockSlashFaceDirection(direction);
		if (!SGS_SlashPrepareVisualBlurring)
		{
			PlaySlashBlurPose(direction, "PrepareSlash2", 0f, 0f, null);
		}
	}

	private IEnumerator SGS_SlashPrepareVisualBlurRoutine(Vector3 direction)
	{
		float duration = Mathf.Max(0f, SGS_SlashPrepareVisualBlurDuration);
		float blurStrengthRatio = SDS_NormalizePercent(SGS_SlashPrepareVisualBlurRatio);
		if (duration <= 0f || blurStrengthRatio <= 0f)
		{
			SGS_UpdateSlashPrepareVisual(direction);
			yield break;
		}
		SGS_SlashPrepareVisualBlurring = true;
		float timer = 0f;
		while (timer < duration)
		{
			if (currentSkill != Boss56SkillType.SGrenadeRingSlash || !SGS_SlashPrepareVisualActive)
			{
				SGS_SlashPrepareVisualBlurring = false;
				yield break;
			}
			Vector3 direction2 = ((SGS_SlashCurrentDirection.sqrMagnitude > 0.0001f) ? SGS_SlashCurrentDirection : GetSafeDirection(PlayerMgr.Inst.PlayerPointIgnoreZ - base.transform.position.IgnoreZ()));
			direction2 = GetSafeDirection(direction2);
			SGS_LockSlashFaceDirection(direction2);
			float num = (1f - Mathf.Clamp01(timer / duration)) * blurStrengthRatio;
			Vector3 value = SGS_GetHorizontalBlurDirection(direction2);
			PlaySlashBlurPose(direction2, "PrepareSlash2", num * DashMaxBlurPower, num * DashMaxSpeedLinePower * 0.5f, value);
			timer += Time.deltaTime;
			yield return null;
		}
		SGS_SlashPrepareVisualBlurring = false;
		if (currentSkill == Boss56SkillType.SGrenadeRingSlash && SGS_SlashPrepareVisualActive)
		{
			SGS_UpdateSlashPrepareVisual(SGS_SlashCurrentDirection);
		}
	}

	private IEnumerator SGS_SlashAfterVisualRoutine(Vector3 direction)
	{
		SGS_SlashPrepareVisualActive = false;
		SGS_SlashPrepareVisualBlurring = false;
		direction = GetSafeDirection(direction);
		SGS_LockSlashFaceDirection(direction);
		float duration = Mathf.Max(0f, SGS_SlashAttackVisualBlurDuration);
		float blurStrengthRatio = SDS_NormalizePercent(SGS_SlashAttackVisualBlurRatio);
		if (duration > 0f && blurStrengthRatio > 0f)
		{
			float timer = 0f;
			while (timer < duration)
			{
				if (currentSkill != Boss56SkillType.SGrenadeRingSlash)
				{
					SGS_StopSlashVisual();
					yield break;
				}
				float num = (1f - Mathf.Clamp01(timer / duration)) * blurStrengthRatio;
				Vector3 value = SGS_GetHorizontalBlurDirection(direction);
				PlaySlashBlurPose(direction, "PrepareSlash2", num * DashMaxBlurPower, num * DashMaxSpeedLinePower, value);
				timer += Time.deltaTime;
				yield return null;
			}
		}
		PlaySlashBlurPose(direction, "PrepareSlash3", 0f, 0f, null);
		float holdDuration = Mathf.Max(0f, SGS_AfterSlashSpriteHoldDuration);
		float holdTimer = 0f;
		while (holdTimer < holdDuration)
		{
			if (currentSkill != Boss56SkillType.SGrenadeRingSlash)
			{
				SGS_StopSlashVisual();
				break;
			}
			SGS_LockSlashFaceDirection(direction);
			PlaySlashBlurPose(direction, "PrepareSlash3", 0f, 0f, null);
			holdTimer += Time.deltaTime;
			yield return null;
		}
	}

	private Vector3 SGS_GetHorizontalBlurDirection(Vector3 direction)
	{
		direction = GetSafeDirection(direction);
		return new Vector3((direction.x >= 0f) ? 1f : (-1f), 0f, 0f);
	}

	private void SGS_LockSlashFaceDirection(Vector3 direction)
	{
		if (!SGS_SlashFaceLockActive)
		{
			SGS_PreviousLockFaceDirection = lockCurrentFaceDirection;
			SGS_SlashFaceLockActive = true;
		}
		lockCurrentFaceDirection = false;
		isFaceRight = GetSafeDirection(direction).x >= 0f;
		UpdateFaceDirection();
		lockCurrentFaceDirection = true;
	}

	private void SGS_ReleaseSlashFaceLock()
	{
		if (SGS_SlashFaceLockActive)
		{
			lockCurrentFaceDirection = SGS_PreviousLockFaceDirection;
			SGS_SlashFaceLockActive = false;
		}
	}

	private void SGS_StopSlashVisual()
	{
		SGS_SlashPrepareVisualActive = false;
		SGS_SlashPrepareVisualBlurring = false;
		SGS_ReleaseSlashFaceLock();
		ResetDashEffect();
	}

	private void SGS_CreateSlashEffect(Vector3 origin, Vector3 direction, float radius)
	{
		direction = GetSafeDirection(direction);
		GameObject obj = CreateSDLSlashEffect("EF_Boss56_SlashAngle_180", origin, direction, radius);
		Vector3 localScale = obj.transform.localScale;
		bool flag = ((Mathf.Abs(direction.x) > 0.001f) ? (direction.x >= 0f) : isFaceRight);
		localScale.y = Mathf.Abs(localScale.y) * (flag ? (-1f) : 1f);
		obj.transform.localScale = localScale;
	}

	private Vector3 SGS_RotateSlashDirection(Vector3 currentDirection, Vector3 targetDirection)
	{
		float num = Mathf.Max(0f, SGS_SlashTurnSpeed);
		if (num <= 0f)
		{
			return targetDirection;
		}
		float maxRadiansDelta = num * (MathF.PI / 180f) * Time.deltaTime;
		return Vector3.RotateTowards(currentDirection, targetDirection, maxRadiansDelta, 0f).normalized;
	}

	private bool SGS_IsPointInsideCurrentRoom(Vector3 point)
	{
		SGS_GetCurrentRoomUsableRect(out var minX, out var maxX, out var minY, out var maxY);
		if (point.x >= minX && point.x <= maxX && point.y >= minY)
		{
			return point.y <= maxY;
		}
		return false;
	}

	private Vector3 SGS_GetRoomNavPoint(Vector3 point)
	{
		Vector3 startPoint = SGS_ClampPointInsideCurrentRoom(point);
		return SGS_ClampPointInsideCurrentRoom(Tool2D.GetNavMeshPointIngoreZ(startPoint));
	}

	private Vector3 SGS_ClampPointInsideCurrentRoom(Vector3 point)
	{
		SGS_GetCurrentRoomUsableRect(out var minX, out var maxX, out var minY, out var maxY);
		point.x = Mathf.Clamp(point.x, minX, maxX);
		point.y = Mathf.Clamp(point.y, minY, maxY);
		point.z = 0f;
		return point;
	}

	private void SGS_GetCurrentRoomUsableRect(out float minX, out float maxX, out float minY, out float maxY)
	{
		SDS_GetCurrentRoomRect(out minX, out maxX, out minY, out maxY);
		float num = Mathf.Max(0f, SGS_TeleportRoomEdgePadding);
		if (maxX - minX > num * 2f)
		{
			minX += num;
			maxX -= num;
		}
		if (maxY - minY > num * 2f)
		{
			minY += num;
			maxY -= num;
		}
	}

	private void SCS_StartStackDonutSlash()
	{
		Vector3 vector = SCS_GetFirstWaveTeleportPoint();
		Vector3 firstWaveDirection = GetSafeDirection(PlayerMgr.Inst.PlayerPointIgnoreZ - vector);
		SCS_SecondWaveChargeVisualActive = false;
		SCS_SecondWaveChargeVisualSwitching = false;
		SCS_SecondWaveSlashStarted = false;
		SCS_SecondWaveCurrentDirection = Vector3.zero;
		isFaceRight = firstWaveDirection.x >= 0f;
		UpdateFaceDirection();
		SelfTeleport(vector, "PrepareSlash2", useExactPose: true, flashPoseFacePlayer: false, "PrepareSlash2", 0f, lockFacingDuringEndSpriteHold: false, updateAnimationAfterEndSpriteHold: false, 0f, delegate
		{
			StartCoroutine(SCS_FirstWaveRoutine(0f, firstWaveDirection));
		}, updateFaceToPlayerOnLanding: false);
	}

	private void SCS_UpdateStackDonutSlash()
	{
		SCS_TryEndStackDonutSlash();
	}

	private void SCS_TryEndStackDonutSlash()
	{
		if (currentSkill == Boss56SkillType.SStackDonutSlash && SCS_FirstWaveWarningFinished && SCS_SecondWaveFinished)
		{
			EndCurrentCastingSkill();
		}
	}

	private IEnumerator SCS_FirstWaveRoutine(float teleportDelay, Vector3 initialDirection)
	{
		float num = Mathf.Max(0f, teleportDelay);
		if (num > 0f)
		{
			yield return new WaitForSeconds(num);
		}
		if (currentSkill != Boss56SkillType.SStackDonutSlash)
		{
			yield break;
		}
		Vector3 origin = base.transform.position.IgnoreZ();
		Vector3 direction = GetSafeDirection(initialDirection);
		Vector3 direction2 = PlayerMgr.Inst.PlayerPointIgnoreZ - origin;
		if (direction2.sqrMagnitude > 0.0001f)
		{
			direction = GetSafeDirection(direction2);
		}
		PlayBoss56ChargeShortSE();
		yield return SCS_FirstWaveChargeVisualRoutine(direction, Mathf.Max(0f, SCS_FirstRingStartDelay));
		if (currentSkill != Boss56SkillType.SStackDonutSlash)
		{
			SCS_StopFirstWaveChargeVisual();
			yield break;
		}
		float spacing = Mathf.Max(0.0001f, SCS_RingsDistance);
		float num2 = Mathf.Max(0f, SCS_TotalRingMoveDistance);
		float warningDuration = Mathf.Max(0.0001f, SCS_RingWarningDuration);
		float spawnInterval = Mathf.Max(0f, SCS_RingSpawnInterval);
		int ringCount = ((SCS_RingsDistance <= 0.0001f) ? 1 : Mathf.Max(1, Mathf.CeilToInt(num2 / spacing) + 1));
		Vector3 lastRingCenter = origin;
		for (int ringIndex = 0; ringIndex < ringCount; ringIndex++)
		{
			if (currentSkill != Boss56SkillType.SStackDonutSlash)
			{
				break;
			}
			float num3 = spacing * (float)ringIndex;
			Vector3 vector = origin + direction * num3;
			bool clockwise = ringIndex % 2 == 0;
			SCS_CreateDonutWarning(vector, warningDuration, clockwise);
			StartCoroutine(SCS_DelayDealDonutDamage(vector, warningDuration, clockwise));
			lastRingCenter = vector;
			if (ringIndex < ringCount - 1)
			{
				if (spawnInterval > 0f)
				{
					yield return SCS_FirstWaveChargeVisualRoutine(direction, spawnInterval);
					continue;
				}
				SCS_ApplyFirstWaveChargeVisual(direction);
				yield return null;
			}
		}
		if (currentSkill != Boss56SkillType.SStackDonutSlash)
		{
			SCS_StopFirstWaveChargeVisual();
			yield break;
		}
		Vector3 targetPoint = SCS_GetRoomNavPoint(lastRingCenter + direction * spacing);
		isFaceRight = direction.x >= 0f;
		UpdateFaceDirection();
		float num4 = SelfTeleport(targetPoint, "PrepareSlash2", useExactPose: true, flashPoseFacePlayer: false, "SlashDone1", Mathf.Max(0f, SCS_SecondWaveChargeVisualDelay), lockFacingDuringEndSpriteHold: true, updateAnimationAfterEndSpriteHold: false, 0f, SCS_StartSecondWaveChargeVisualFromCurrentPosition, updateFaceToPlayerOnLanding: false);
		StartCoroutine(SCS_SecondWaveRoutine(num4 + Mathf.Max(0f, SCS_StartSecondWaveDelay)));
		yield return new WaitForSeconds(warningDuration);
		if (currentSkill == Boss56SkillType.SStackDonutSlash)
		{
			SCS_FirstWaveWarningFinished = true;
		}
	}

	private IEnumerator SCS_FirstWaveChargeVisualRoutine(Vector3 attackDirection, float duration)
	{
		SCS_ApplyFirstWaveChargeVisual(attackDirection);
		if (duration <= 0f)
		{
			yield break;
		}
		float timer = 0f;
		while (timer < duration)
		{
			if (currentSkill != Boss56SkillType.SStackDonutSlash)
			{
				yield break;
			}
			SCS_ApplyFirstWaveChargeVisual(attackDirection);
			timer += Time.deltaTime;
			yield return null;
		}
		SCS_ApplyFirstWaveChargeVisual(attackDirection);
	}

	private void SCS_ApplyFirstWaveChargeVisual(Vector3 attackDirection)
	{
		attackDirection = GetSafeDirection(attackDirection);
		isFaceRight = attackDirection.x >= 0f;
		UpdateFaceDirection();
		PlaySlashBlurPose(attackDirection, "PrepareSlash2", 0f, 0f, null);
	}

	private void SCS_StopFirstWaveChargeVisual()
	{
		ResetDashEffect();
	}

	private IEnumerator SCS_SecondWaveRoutine(float startDelay)
	{
		float num = Mathf.Max(0f, startDelay);
		if (num > 0f)
		{
			yield return new WaitForSeconds(num);
		}
		if (currentSkill != Boss56SkillType.SStackDonutSlash)
		{
			SCS_ReleaseSecondWaveFaceLock();
			ResetDashEffect();
			yield break;
		}
		Vector3 origin = base.transform.position.IgnoreZ();
		float duration = Mathf.Max(0.0001f, SCS_BoxWarningDuration);
		float lockDuration = duration * SDS_NormalizePercent(SCS_BoxWarningLockPercent);
		float forwardLength = Mathf.Max(0.0001f, SCS_BoxLength);
		float backwardLength = Mathf.Max(0f, SCS_BoxBackwardLength);
		float totalLength = Mathf.Max(0.0001f, forwardLength + backwardLength);
		float width = Mathf.Max(0.0001f, SCS_BoxWidth);
		Vector3 direction = GetSafeDirection(PlayerMgr.Inst.PlayerPointIgnoreZ - origin);
		Vector3 boxStart = SCS_GetSecondWaveBoxStartPoint(origin, direction, backwardLength);
		SCS_SecondWaveCurrentDirection = direction;
		BoxWarningArea warning = ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss56_SlashBoxWarningArea", boxStart + direction * totalLength * 0.5f).GetComponent<BoxWarningArea>();
		warning.Register(direction, totalLength, width, duration, SCS_BoxExpandFromCenter);
		float timer = 0f;
		while (timer < duration)
		{
			if (currentSkill != Boss56SkillType.SStackDonutSlash)
			{
				SCS_ReleaseSecondWaveFaceLock();
				ResetDashEffect();
				yield break;
			}
			if (timer < lockDuration)
			{
				direction = GetSafeDirection(PlayerMgr.Inst.PlayerPointIgnoreZ - origin);
				boxStart = SCS_GetSecondWaveBoxStartPoint(origin, direction, backwardLength);
				warning.transform.position = boxStart + direction * totalLength * 0.5f;
				warning.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * 57.29578f);
			}
			SCS_SecondWaveCurrentDirection = direction;
			if (SCS_SecondWaveChargeVisualActive)
			{
				SCS_UpdateSecondWaveChargeVisual(direction);
			}
			timer += Time.deltaTime;
			yield return null;
		}
		if (currentSkill != Boss56SkillType.SStackDonutSlash)
		{
			SCS_ReleaseSecondWaveFaceLock();
			ResetDashEffect();
			yield break;
		}
		SCS_SecondWaveCurrentDirection = direction;
		if (SCS_SecondWaveChargeVisualActive)
		{
			SCS_UpdateSecondWaveChargeVisual(direction);
		}
		else
		{
			isFaceRight = direction.x >= 0f;
			UpdateFaceDirection();
		}
		boxStart = SCS_GetSecondWaveBoxStartPoint(origin, direction, backwardLength);
		Vector3 targetPoint = SCS_GetRoomNavPoint(origin + direction * forwardLength);
		SCS_SecondWaveSlashStarted = true;
		float num2 = SelfTeleport(targetPoint, "PrepareSlash3", useExactPose: true, flashPoseFacePlayer: false, "SlashDone2", Mathf.Max(0f, SCS_BoxAfterSlashSpriteHoldDuration), lockFacingDuringEndSpriteHold: true, updateAnimationAfterEndSpriteHold: false, SCS_BoxAfterSlashBlurEndPercent, SCS_OnSecondWaveAfterSlashPoseFinished, updateFaceToPlayerOnLanding: false);
		if (num2 > 0f)
		{
			yield return new WaitForSeconds(num2);
		}
		List<SCSBoxFlashBladeLightTargetHitData> targetHits = new List<SCSBoxFlashBladeLightTargetHitData>();
		PlayBoss56CrossSlashSE();
		SCS_DealBoxDamage(boxStart, direction, totalLength, width, targetHits);
		StartCoroutine(SCS_CreateBoxFlashBladeLightEffectsRoutine(boxStart, direction, totalLength, width, targetHits));
	}

	private Vector3 SCS_GetSecondWaveBoxStartPoint(Vector3 origin, Vector3 direction, float backwardLength)
	{
		return origin.IgnoreZ() - GetSafeDirection(direction) * Mathf.Max(0f, backwardLength);
	}

	private void SCS_StartSecondWaveChargeVisualFromCurrentPosition()
	{
		if (currentSkill == Boss56SkillType.SStackDonutSlash && !SCS_SecondWaveSlashStarted && !SCS_SecondWaveFinished)
		{
			Vector3 direction = ((SCS_SecondWaveCurrentDirection.sqrMagnitude > 0.0001f) ? SCS_SecondWaveCurrentDirection : GetSafeDirection(PlayerMgr.Inst.PlayerPointIgnoreZ - base.transform.position.IgnoreZ()));
			SCS_StartSecondWaveChargeVisual(direction);
		}
	}

	private void SCS_StartSecondWaveChargeVisual(Vector3 direction)
	{
		direction = GetSafeDirection(direction);
		SCS_SecondWaveCurrentDirection = direction;
		if (SCS_SecondWaveChargeVisualActive)
		{
			SCS_UpdateSecondWaveChargeVisual(direction);
			return;
		}
		SCS_SecondWaveChargeVisualActive = true;
		SCC_PlayGunBladeChargeParticle();
		StartCoroutine(SCS_SecondWaveChargeVisualSwitchBlurRoutine(direction));
	}

	private void SCS_UpdateSecondWaveChargeVisual(Vector3 direction)
	{
		direction = GetSafeDirection(direction);
		SCS_SecondWaveCurrentDirection = direction;
		SCS_LockSecondWaveFaceDirection(direction);
		if (!SCS_SecondWaveChargeVisualSwitching)
		{
			PlaySlashBlurPose(direction, "PrepareSlash3", 0f, 0f, null);
		}
	}

	private IEnumerator SCS_SecondWaveChargeVisualSwitchBlurRoutine(Vector3 direction)
	{
		float duration = Mathf.Max(0f, SCS_SecondWaveChargeVisualSwitchBlurDuration);
		float blurStrengthRatio = SDS_NormalizePercent(SCS_SecondWaveChargeVisualSwitchBlurRatio);
		if (duration <= 0f || blurStrengthRatio <= 0f)
		{
			SCS_UpdateSecondWaveChargeVisual(direction);
			yield break;
		}
		SCS_SecondWaveChargeVisualSwitching = true;
		float timer = 0f;
		while (timer < duration)
		{
			if (currentSkill != Boss56SkillType.SStackDonutSlash || !SCS_SecondWaveChargeVisualActive)
			{
				SCS_SecondWaveChargeVisualSwitching = false;
				yield break;
			}
			Vector3 direction2 = ((SCS_SecondWaveCurrentDirection.sqrMagnitude > 0.0001f) ? SCS_SecondWaveCurrentDirection : GetSafeDirection(PlayerMgr.Inst.PlayerPointIgnoreZ - base.transform.position.IgnoreZ()));
			direction2 = GetSafeDirection(direction2);
			SCS_LockSecondWaveFaceDirection(direction2);
			float num = (1f - Mathf.Clamp01(timer / duration)) * blurStrengthRatio;
			Vector3 value = SCS_GetSecondWaveHorizontalBlurDirection(direction2);
			PlaySlashBlurPose(direction2, "PrepareSlash3", num * DashMaxBlurPower, num * DashMaxSpeedLinePower * 0.5f, value);
			timer += Time.deltaTime;
			yield return null;
		}
		SCS_SecondWaveChargeVisualSwitching = false;
		if (currentSkill == Boss56SkillType.SStackDonutSlash && SCS_SecondWaveChargeVisualActive)
		{
			SCS_UpdateSecondWaveChargeVisual(SCS_SecondWaveCurrentDirection);
		}
	}

	private Vector3 SCS_GetSecondWaveHorizontalBlurDirection(Vector3 direction)
	{
		direction = GetSafeDirection(direction);
		return new Vector3((direction.x >= 0f) ? 1f : (-1f), 0f, 0f);
	}

	private void SCS_LockSecondWaveFaceDirection(Vector3 direction)
	{
		if (!SCS_SecondWaveFaceLockActive)
		{
			SCS_SecondWavePreviousLockFaceDirection = lockCurrentFaceDirection;
			SCS_SecondWaveFaceLockActive = true;
		}
		lockCurrentFaceDirection = false;
		isFaceRight = GetSafeDirection(direction).x >= 0f;
		UpdateFaceDirection();
		lockCurrentFaceDirection = true;
	}

	private void SCS_ReleaseSecondWaveFaceLock()
	{
		if (SCS_SecondWaveFaceLockActive)
		{
			lockCurrentFaceDirection = SCS_SecondWavePreviousLockFaceDirection;
			SCS_SecondWaveFaceLockActive = false;
		}
	}

	private void SCS_OnSecondWaveAfterSlashPoseFinished()
	{
		SCS_SecondWaveChargeVisualActive = false;
		SCS_SecondWaveChargeVisualSwitching = false;
		SCS_ReleaseSecondWaveFaceLock();
		if (currentSkill == Boss56SkillType.SStackDonutSlash)
		{
			SCS_SecondWaveFinished = true;
			SCS_TryEndStackDonutSlash();
		}
	}

	private IEnumerator SCS_DelayDealDonutDamage(Vector3 center, float delay, bool clockwise)
	{
		yield return new WaitForSeconds(Mathf.Max(0f, delay));
		if (currentSkill == Boss56SkillType.SStackDonutSlash)
		{
			PlayBoss56SlashSE();
			SCS_CreateDonutSlashEffect(center, clockwise);
			if (SCS_DealDonutDamageDots(center, clockwise))
			{
				PlayBoss56SlashHitLowSE();
			}
		}
	}

	private void SCS_DealBoxDamage(Vector3 origin, Vector3 direction, float length, float width, List<SCSBoxFlashBladeLightTargetHitData> targetHits)
	{
		if (DealBoxDamageDots(origin, direction, length, width, Math.Max(0f, SCS_BoxDamage), SCS_Knockback, null, out var _, targetHits, createSlashHitEffect: true, randomSlashHitDirection: true, null))
		{
			PlayBoss56SlashHitLowSE();
		}
	}

	private IEnumerator SCS_CreateBoxFlashBladeLightEffectsRoutine(Vector3 origin, Vector3 direction, float length, float width, List<SCSBoxFlashBladeLightTargetHitData> targetHits)
	{
		List<SCSBoxFlashBladeLightSpawnData> spawnDataList = SCS_GetBoxFlashBladeLightSpawnData(origin, direction, length, width, targetHits);
		if (spawnDataList.Count <= 0)
		{
			yield break;
		}
		List<Vector3> avoidTargetPositions = SCS_GetBoxFlashBladeLightAvoidTargetPositions(targetHits);
		float spawnDuration = Mathf.Max(0f, SCS_BoxFlashBladeLightSpawnDuration);
		if (spawnDuration <= 0f || spawnDataList.Count <= 1)
		{
			for (int i = 0; i < spawnDataList.Count; i++)
			{
				SCS_CreateSingleBoxFlashBladeLightEffect(spawnDataList[i], avoidTargetPositions);
			}
			yield break;
		}
		int spawnIndex = 0;
		float elapsed = 0f;
		while (spawnIndex < spawnDataList.Count)
		{
			for (; spawnIndex < spawnDataList.Count && elapsed >= spawnDuration * (float)spawnIndex / (float)(spawnDataList.Count - 1); spawnIndex++)
			{
				SCS_CreateSingleBoxFlashBladeLightEffect(spawnDataList[spawnIndex], avoidTargetPositions);
			}
			if (spawnIndex >= spawnDataList.Count)
			{
				break;
			}
			yield return null;
			elapsed += Time.deltaTime;
		}
	}

	private void SCS_CreateSingleBoxFlashBladeLightEffect(SCSBoxFlashBladeLightSpawnData spawnData, List<Vector3> avoidTargetPositions)
	{
		GameObject gO = ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss56_FlashBladeLights", spawnData.Position.IgnoreZ());
		float z = (spawnData.IsExtraTargetEffect ? UnityEngine.Random.Range(0f, 360f) : SCS_GetBoxFlashBladeLightRandomAngle(spawnData.Position, avoidTargetPositions));
		gO.transform.rotation = Quaternion.Euler(0f, 0f, z);
	}

	private List<SCSBoxFlashBladeLightSpawnData> SCS_GetBoxFlashBladeLightSpawnData(Vector3 origin, Vector3 direction, float length, float width, List<SCSBoxFlashBladeLightTargetHitData> targetHits)
	{
		float num = SDS_NormalizePercent(SCS_BoxFlashBladeLightAreaPercent);
		int num2 = Mathf.CeilToInt(Mathf.Max(0f, length * width) * num);
		List<SCSBoxFlashBladeLightSpawnData> list = new List<SCSBoxFlashBladeLightSpawnData>();
		direction = GetSafeDirection(direction);
		if (num2 > 0)
		{
			Vector3 vector = new Vector3(0f - direction.y, direction.x, 0f);
			float num3 = Mathf.Max(0.0001f, length) / Mathf.Max(0.0001f, width);
			int num4 = Mathf.Max(1, Mathf.CeilToInt(Mathf.Sqrt((float)num2 / num3)));
			int num5 = Mathf.Max(1, Mathf.CeilToInt((float)num2 / (float)num4));
			int num6 = num5 * num4;
			List<int> list2 = new List<int>();
			for (int i = 0; i < num6; i++)
			{
				list2.Add(i);
			}
			float num7 = length / (float)num5;
			float num8 = width / (float)num4;
			for (int j = 0; j < num2; j++)
			{
				int index = UnityEngine.Random.Range(j, list2.Count);
				int value = list2[j];
				list2[j] = list2[index];
				list2[index] = value;
				int num9 = list2[j];
				int num10 = num9 / num4;
				int num11 = num9 % num4;
				float num12 = ((float)num10 + UnityEngine.Random.value) * num7;
				float num13 = ((float)num11 + UnityEngine.Random.value) * num8 - width * 0.5f;
				list.Add(new SCSBoxFlashBladeLightSpawnData
				{
					Position = origin + direction * num12 + vector * num13,
					ForwardOffset = num12,
					IsExtraTargetEffect = false
				});
			}
		}
		SCS_AddBoxFlashBladeLightTargetSpawnData(list, targetHits, length);
		list.Sort((SCSBoxFlashBladeLightSpawnData a, SCSBoxFlashBladeLightSpawnData b) => a.ForwardOffset.CompareTo(b.ForwardOffset));
		return list;
	}

	private void SCS_AddBoxFlashBladeLightTargetSpawnData(List<SCSBoxFlashBladeLightSpawnData> spawnDataList, List<SCSBoxFlashBladeLightTargetHitData> targetHits, float length)
	{
		if (targetHits == null || targetHits.Count <= 0)
		{
			return;
		}
		int num = Mathf.Max(0, SCS_BoxFlashBladeLightExtraTargetEffectLimit);
		int num2 = 0;
		for (int i = 0; i < targetHits.Count; i++)
		{
			SCSBoxFlashBladeLightTargetHitData sCSBoxFlashBladeLightTargetHitData = targetHits[i];
			if (sCSBoxFlashBladeLightTargetHitData.IsPlayer || num2 < num)
			{
				spawnDataList.Add(new SCSBoxFlashBladeLightSpawnData
				{
					Position = sCSBoxFlashBladeLightTargetHitData.Position,
					ForwardOffset = Mathf.Clamp(sCSBoxFlashBladeLightTargetHitData.ForwardOffset, 0f, length),
					IsExtraTargetEffect = true
				});
				if (!sCSBoxFlashBladeLightTargetHitData.IsPlayer)
				{
					num2++;
				}
			}
		}
	}

	private List<Vector3> SCS_GetBoxFlashBladeLightAvoidTargetPositions(List<SCSBoxFlashBladeLightTargetHitData> targetHits)
	{
		HashSet<Entity> hashSet = new HashSet<Entity>();
		bool flag = false;
		if (targetHits != null)
		{
			for (int i = 0; i < targetHits.Count; i++)
			{
				hashSet.Add(targetHits[i].Entity);
				if (targetHits[i].IsPlayer)
				{
					flag = true;
				}
			}
		}
		List<Vector3> list = new List<Vector3>();
		if (!flag)
		{
			list.Add(PlayerMgr.Inst.PlayerPointIgnoreZ);
		}
		List<UnitProperty> summonsPpts = PlayerMgr.Inst.summonsPpts;
		for (int j = 0; j < summonsPpts.Count; j++)
		{
			UnitProperty unitProperty = summonsPpts[j];
			if (!(unitProperty == null) && !hashSet.Contains(unitProperty.myEntity))
			{
				list.Add(unitProperty.transform.position.IgnoreZ());
			}
		}
		return list;
	}

	private float SCS_GetBoxFlashBladeLightRandomAngle(Vector3 position, List<Vector3> avoidTargetPositions)
	{
		for (int i = 0; i < 8; i++)
		{
			float num = UnityEngine.Random.Range(0f, 360f);
			if (!SCS_IsBoxFlashBladeLightFacingAvoidTarget(position, num, avoidTargetPositions))
			{
				return num;
			}
		}
		if (SCS_TryGetNearestBoxFlashBladeLightAvoidTarget(position, avoidTargetPositions, out var nearestTarget))
		{
			Vector3 safeDirection = GetSafeDirection(position.IgnoreZ() - nearestTarget.IgnoreZ());
			float num2 = Mathf.Clamp(SCS_BoxFlashBladeLightAvoidTargetAngle, 0f, 180f);
			float num3 = Mathf.Max(0f, 180f - num2);
			return Mathf.Atan2(safeDirection.y, safeDirection.x) * 57.29578f + UnityEngine.Random.Range(0f - num3, num3);
		}
		return UnityEngine.Random.Range(0f, 360f);
	}

	private bool SCS_IsBoxFlashBladeLightFacingAvoidTarget(Vector3 position, float angle, List<Vector3> avoidTargetPositions)
	{
		if (avoidTargetPositions == null || avoidTargetPositions.Count <= 0)
		{
			return false;
		}
		float num = Mathf.Max(0f, SCS_BoxFlashBladeLightAvoidTargetRadius);
		float num2 = Mathf.Clamp(SCS_BoxFlashBladeLightAvoidTargetAngle, 0f, 180f);
		if (num <= 0f || num2 <= 0f)
		{
			return false;
		}
		Vector3 from = new Vector3(Mathf.Cos(angle * (MathF.PI / 180f)), Mathf.Sin(angle * (MathF.PI / 180f)), 0f);
		float num3 = num * num;
		for (int i = 0; i < avoidTargetPositions.Count; i++)
		{
			Vector3 to = Tool2D.IgnoreZPoint(avoidTargetPositions[i] - position);
			if (!(to.sqrMagnitude <= 0.0001f) && !(to.sqrMagnitude > num3) && Vector3.Angle(from, to) <= num2)
			{
				return true;
			}
		}
		return false;
	}

	private bool SCS_TryGetNearestBoxFlashBladeLightAvoidTarget(Vector3 position, List<Vector3> avoidTargetPositions, out Vector3 nearestTarget)
	{
		nearestTarget = Vector3.zero;
		if (avoidTargetPositions == null || avoidTargetPositions.Count <= 0)
		{
			return false;
		}
		float num = Mathf.Max(0f, SCS_BoxFlashBladeLightAvoidTargetRadius);
		float num2 = num * num;
		float num3 = float.MaxValue;
		for (int i = 0; i < avoidTargetPositions.Count; i++)
		{
			float sqrMagnitude = Tool2D.IgnoreZPoint(avoidTargetPositions[i] - position).sqrMagnitude;
			if (!(sqrMagnitude <= 0.0001f) && !(sqrMagnitude > num2) && !(sqrMagnitude >= num3))
			{
				num3 = sqrMagnitude;
				nearestTarget = avoidTargetPositions[i];
			}
		}
		return num3 < float.MaxValue;
	}

	private Vector3 SCS_GetFirstWaveTeleportPoint()
	{
		Vector3 playerPointIgnoreZ = PlayerMgr.Inst.PlayerPointIgnoreZ;
		Vector3 roomCenter = Tool2D.IgnoreZPoint(LevelMgr.Inst.CurrentRoomCtrller.CenterPoint);
		float distance = Mathf.Max(0f, SCS_FirstTeleportDistance);
		int num = Mathf.Max(1, SCS_TeleportPointSampleCount);
		Vector3 currentDirection = SCS_GetFirstWaveCurrentTeleportDirection(playerPointIgnoreZ, roomCenter);
		bool flag = SCS_IsPlayerCloseToRoomEdge(playerPointIgnoreZ);
		if (flag && SCS_TryGetTeleportPointBetweenPlayerAndCenter(playerPointIgnoreZ, roomCenter, distance, currentDirection, out var targetPoint))
		{
			return targetPoint;
		}
		if (SCS_TryGetFirstWaveHorizontalSideTeleportPoint(playerPointIgnoreZ, distance, currentDirection, num, out targetPoint))
		{
			return targetPoint;
		}
		if (SCS_TryGetFirstWaveWeightedRandomTeleportPoint(playerPointIgnoreZ, distance, currentDirection, num, out targetPoint))
		{
			return targetPoint;
		}
		if (!flag && SCS_TryGetTeleportPointBetweenPlayerAndCenter(playerPointIgnoreZ, roomCenter, distance, currentDirection, out targetPoint))
		{
			return targetPoint;
		}
		int sampleCount = (flag ? (num * 2) : num);
		if (SCS_TryGetFirstWaveEvenRandomTeleportPoint(playerPointIgnoreZ, distance, currentDirection, sampleCount, out targetPoint))
		{
			return targetPoint;
		}
		return SCS_GetTeleportPointBetweenPlayerAndCenter(playerPointIgnoreZ, roomCenter, distance);
	}

	private Vector3 SCS_GetFirstWaveCurrentTeleportDirection(Vector3 playerPoint, Vector3 roomCenter)
	{
		Vector3 vector = Tool2D.IgnoreZPoint(base.transform.position - playerPoint);
		if (vector.sqrMagnitude > 0.0001f)
		{
			return vector.normalized;
		}
		Vector3 vector2 = Tool2D.IgnoreZPoint(playerPoint - roomCenter);
		if (vector2.sqrMagnitude > 0.0001f)
		{
			return vector2.normalized;
		}
		return Tool2D.GetDir(UnityEngine.Random.Range(0f, 360f));
	}

	private bool SCS_TryGetFirstWaveHorizontalSideTeleportPoint(Vector3 playerPoint, float distance, Vector3 currentDirection, int sampleCount, out Vector3 targetPoint)
	{
		targetPoint = Vector3.zero;
		Vector3 vector = SCS_GetFirstWavePreferredHorizontalSideDirection(playerPoint);
		if (vector.sqrMagnitude <= 0.0001f)
		{
			return false;
		}
		Vector3 targetPoint2;
		bool flag = SCS_TryGetFirstWaveHorizontalSideCandidate(playerPoint, distance, vector, currentDirection, sampleCount, out targetPoint2);
		Vector3 targetPoint3;
		bool flag2 = SCS_TryGetFirstWaveHorizontalSideCandidate(playerPoint, distance, -vector, currentDirection, sampleCount, out targetPoint3);
		if (flag && flag2)
		{
			targetPoint = targetPoint2;
			return true;
		}
		if (flag)
		{
			targetPoint = targetPoint2;
			return true;
		}
		if (flag2)
		{
			targetPoint = targetPoint3;
			return true;
		}
		return false;
	}

	private Vector3 SCS_GetFirstWavePreferredHorizontalSideDirection(Vector3 playerPoint)
	{
		float num = base.transform.position.x - playerPoint.x;
		if (Mathf.Abs(num) <= 0.0001f)
		{
			return Vector3.zero;
		}
		if (!(num > 0f))
		{
			return Vector3.right;
		}
		return Vector3.left;
	}

	private bool SCS_TryGetFirstWaveHorizontalSideCandidate(Vector3 playerPoint, float distance, Vector3 baseDirection, Vector3 currentDirection, int sampleCount, out Vector3 targetPoint)
	{
		if (SCS_TryGetFirstWaveTeleportPointAroundDirection(playerPoint, distance, baseDirection, currentDirection, sampleCount, out targetPoint, useRandomAngleOffset: true))
		{
			return true;
		}
		return SCS_TryGetFirstWaveTeleportPointAroundDirection(playerPoint, distance, baseDirection, currentDirection, sampleCount, out targetPoint);
	}

	private bool SCS_TryGetFirstWaveTeleportPointAroundDirection(Vector3 playerPoint, float distance, Vector3 baseDirection, Vector3 currentDirection, int sampleCount, out Vector3 targetPoint, bool useRandomAngleOffset = false)
	{
		targetPoint = Vector3.zero;
		baseDirection = GetSafeDirection(baseDirection);
		sampleCount = Mathf.Max(1, sampleCount);
		float halfAngle = Mathf.Clamp(SCS_FirstTeleportSideAngle, 0f, 180f);
		for (int i = 0; i < sampleCount; i++)
		{
			float degree = (useRandomAngleOffset ? SCS_GetBiasedSideAngleOffset(halfAngle) : SCS_GetSpreadAngleOffset(i, sampleCount, halfAngle));
			Vector3 dir = Tool2D.GetDir(baseDirection, degree);
			if (SCS_TryGetFirstWaveTeleportCandidate(playerPoint, distance, dir, currentDirection, out targetPoint))
			{
				return true;
			}
		}
		return false;
	}

	private float SCS_GetBiasedSideAngleOffset(float halfAngle)
	{
		if (halfAngle <= 0f)
		{
			return 0f;
		}
		return (UnityEngine.Random.value + UnityEngine.Random.value - 1f) * halfAngle;
	}

	private float SCS_GetSpreadAngleOffset(int index, int count, float halfAngle)
	{
		if (index <= 0 || halfAngle <= 0f)
		{
			return 0f;
		}
		int num = (index + 1) / 2;
		float num2 = ((index % 2 == 0) ? (-1f) : 1f);
		float num3 = Mathf.Clamp01((float)num / (float)Mathf.Max(1, (count + 1) / 2));
		return num2 * halfAngle * num3;
	}

	private bool SCS_TryGetFirstWaveWeightedRandomTeleportPoint(Vector3 playerPoint, float distance, Vector3 currentDirection, int sampleCount, out Vector3 targetPoint)
	{
		targetPoint = Vector3.zero;
		sampleCount = Mathf.Max(1, sampleCount);
		for (int i = 0; i < sampleCount; i++)
		{
			Vector3 direction = SCS_GetFirstWaveWeightedRandomTeleportDirection();
			if (SCS_TryGetFirstWaveTeleportCandidate(playerPoint, distance, direction, currentDirection, out targetPoint))
			{
				return true;
			}
		}
		return false;
	}

	private Vector3 SCS_GetFirstWaveWeightedRandomTeleportDirection()
	{
		if (UnityEngine.Random.value < SDS_NormalizePercent(SCS_FirstTeleportSideWeight))
		{
			Vector3 oldDir = ((UnityEngine.Random.value < 0.5f) ? Vector3.left : Vector3.right);
			float halfAngle = Mathf.Clamp(SCS_FirstTeleportSideAngle, 0f, 180f);
			return Tool2D.GetDir(oldDir, SCS_GetBiasedSideAngleOffset(halfAngle));
		}
		return Tool2D.GetDir(UnityEngine.Random.Range(0f, 360f));
	}

	private bool SCS_TryGetFirstWaveEvenRandomTeleportPoint(Vector3 playerPoint, float distance, Vector3 currentDirection, int sampleCount, out Vector3 targetPoint)
	{
		targetPoint = Vector3.zero;
		sampleCount = Mathf.Max(1, sampleCount);
		float num = 360f / (float)sampleCount;
		float num2 = UnityEngine.Random.Range(0f, num);
		for (int i = 0; i < sampleCount; i++)
		{
			Vector3 dir = Tool2D.GetDir(num2 + num * (float)i);
			if (SCS_TryGetFirstWaveTeleportCandidate(playerPoint, distance, dir, currentDirection, out targetPoint))
			{
				return true;
			}
		}
		return false;
	}

	private bool SCS_TryGetFirstWaveTeleportCandidate(Vector3 playerPoint, float distance, Vector3 direction, Vector3 currentDirection, out Vector3 targetPoint)
	{
		targetPoint = Vector3.zero;
		direction = GetSafeDirection(direction);
		Vector3 point = playerPoint + direction * distance;
		if (!SCS_IsPointInsideCurrentRoom(point))
		{
			return false;
		}
		Vector3 vector = SCS_GetRoomNavPoint(point);
		if (!SCS_IsFirstWaveTeleportAngleAllowed(playerPoint, vector, currentDirection))
		{
			return false;
		}
		targetPoint = vector;
		return true;
	}

	private bool SCS_TryGetTeleportPointBetweenPlayerAndCenter(Vector3 playerPoint, Vector3 roomCenter, float distance, Vector3 currentDirection, out Vector3 targetPoint)
	{
		targetPoint = Vector3.zero;
		Vector3 vector = roomCenter - playerPoint;
		vector.z = 0f;
		float magnitude = vector.magnitude;
		if (magnitude <= 0.0001f)
		{
			return false;
		}
		float num = Mathf.Min(Mathf.Max(0f, distance), magnitude);
		float num2 = Mathf.Clamp(SCS_FirstTeleportMinDistance, 0f, num);
		int num3 = Mathf.Max(1, SCS_TeleportPointSampleCount);
		Vector3 vector2 = vector / magnitude;
		for (int i = 0; i < num3; i++)
		{
			float num4 = ((i == 0 || num <= num2) ? num : UnityEngine.Random.Range(num2, num));
			Vector3 vector3 = SCS_GetRoomNavPoint(playerPoint + vector2 * num4);
			if (SCS_IsFirstWaveTeleportAngleAllowed(playerPoint, vector3, currentDirection))
			{
				targetPoint = vector3;
				return true;
			}
		}
		return false;
	}

	private bool SCS_IsFirstWaveTeleportAngleAllowed(Vector3 playerPoint, Vector3 targetPoint, Vector3 currentDirection)
	{
		float num = Mathf.Clamp(SCS_FirstTeleportAvoidCurrentAngle, 0f, 180f);
		if (num <= 0f)
		{
			return true;
		}
		Vector3 vector = Tool2D.IgnoreZPoint(targetPoint - playerPoint);
		if (vector.sqrMagnitude <= 0.0001f)
		{
			return false;
		}
		return Vector3.Angle(GetSafeDirection(currentDirection), vector.normalized) >= num;
	}

	private Vector3 SCS_GetTeleportPointBetweenPlayerAndCenter(Vector3 playerPoint, Vector3 roomCenter, float distance)
	{
		Vector3 vector = roomCenter - playerPoint;
		vector.z = 0f;
		float magnitude = vector.magnitude;
		if (magnitude <= 0.0001f)
		{
			return SCS_GetRoomNavPoint(playerPoint);
		}
		float num = Mathf.Min(Mathf.Max(0f, distance), magnitude);
		float num2 = Mathf.Clamp(SCS_FirstTeleportMinDistance, 0f, num);
		float num3 = ((num > num2) ? UnityEngine.Random.Range(num2, num) : num);
		return SCS_GetRoomNavPoint(playerPoint + vector / magnitude * num3);
	}

	private bool SCS_IsPlayerCloseToRoomEdge(Vector3 playerPoint)
	{
		SCS_GetCurrentRoomUsableRect(out var minX, out var maxX, out var minY, out var maxY);
		float num = Mathf.Max(0f, SCS_PlayerEdgeCheckXDistance);
		float num2 = Mathf.Max(0f, SCS_PlayerEdgeCheckYDistance);
		bool num3 = num > 0f && (playerPoint.x - minX < num || maxX - playerPoint.x < num);
		bool flag = num2 > 0f && (playerPoint.y - minY < num2 || maxY - playerPoint.y < num2);
		return num3 || flag;
	}

	private bool SCS_IsPointInsideCurrentRoom(Vector3 point)
	{
		SCS_GetCurrentRoomUsableRect(out var minX, out var maxX, out var minY, out var maxY);
		if (point.x >= minX && point.x <= maxX && point.y >= minY)
		{
			return point.y <= maxY;
		}
		return false;
	}

	private Vector3 SCS_GetRoomNavPoint(Vector3 point)
	{
		Vector3 startPoint = SCS_ClampPointInsideCurrentRoom(point);
		return SCS_ClampPointInsideCurrentRoom(Tool2D.GetNavMeshPointIngoreZ(startPoint));
	}

	private Vector3 SCS_ClampPointInsideCurrentRoom(Vector3 point)
	{
		SCS_GetCurrentRoomUsableRect(out var minX, out var maxX, out var minY, out var maxY);
		point.x = Mathf.Clamp(point.x, minX, maxX);
		point.y = Mathf.Clamp(point.y, minY, maxY);
		point.z = 0f;
		return point;
	}

	private void SCS_GetCurrentRoomUsableRect(out float minX, out float maxX, out float minY, out float maxY)
	{
		SDS_GetCurrentRoomRect(out minX, out maxX, out minY, out maxY);
		float num = Mathf.Max(0f, SCS_TeleportRoomEdgePadding);
		if (maxX - minX > num * 2f)
		{
			minX += num;
			maxX -= num;
		}
		if (maxY - minY > num * 2f)
		{
			minY += num;
			maxY -= num;
		}
	}

	private void SCS_CreateDonutWarning(Vector3 center, float duration, bool clockwise)
	{
		SCS_GetDonutRadii(out var innerRadius, out var outerRadius);
		float innerRadiusRatio = Mathf.Clamp01(innerRadius / outerRadius);
		SectorWarningArea component = ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss56_SlashSectorWarningArea", center.IgnoreZ()).GetComponent<SectorWarningArea>();
		component.transform.right = Vector3.right;
		component.transform.localScale = Vector3.one * (outerRadius * 2f);
		component.RegisterDonutAngular(360f, innerRadiusRatio, Mathf.Max(0.0001f, duration), clockwise);
	}

	private void SCS_CreateDonutSlashEffect(Vector3 center, bool clockwise)
	{
		SCS_GetDonutRadii(out var _, out var outerRadius);
		GameObject gO = ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss56_DonutSlash", center.IgnoreZ(), Mathf.Max(0.0001f, SCS_DonutSlashEffectDuration));
		gO.transform.localScale = Vector3.one * outerRadius;
		gO.transform.rotation = Quaternion.Euler(clockwise ? 0f : 180f, 0f, 0f);
	}

	private void SCS_GetDonutRadii(out float innerRadius, out float outerRadius)
	{
		float num = Mathf.Max(0.0001f, SCS_RingRadius);
		float num2 = Mathf.Max(0.0001f, SCS_DonutWidth);
		outerRadius = num;
		innerRadius = Mathf.Max(0f, num - num2);
	}

	private bool SCS_DealDonutDamageDots(Vector3 center, bool clockwise)
	{
		SCS_GetDonutDamageRadii(out var innerRadius, out var outerRadius);
		if (outerRadius <= innerRadius)
		{
			return false;
		}
		BigDouble damage = Math.Max(0f, SCS_RingDamage);
		HashSet<Entity> damagedEntities = new HashSet<Entity>();
		List<UnitDotsSyncSystem.DistanceHitResult> list = new List<UnitDotsSyncSystem.DistanceHitResult>();
		UnitDotsSyncSystem.GetCollidersInRange(center, outerRadius, GameConst.Filter_MonsterAoe, list);
		bool flag = false;
		for (int i = 0; i < list.Count; i++)
		{
			flag |= SCS_TryDealDonutDamageHit(center, innerRadius, outerRadius, damage, damagedEntities, list[i], clockwise);
		}
		return flag;
	}

	private bool SCS_TryDealDonutDamageHit(Vector3 center, float innerRadius, float outerRadius, BigDouble damage, HashSet<Entity> damagedEntities, UnitDotsSyncSystem.DistanceHitResult result, bool clockwise)
	{
		Entity entity = result.entity;
		Vector3 vector = result.point;
		Vector3 dotsDamageCheckPoint = GetDotsDamageCheckPoint(entity, vector);
		Vector3 vector2 = Tool2D.IgnoreZPoint(vector - center);
		Vector3 vector3 = Tool2D.IgnoreZPoint(dotsDamageCheckPoint - center);
		float magnitude = vector2.magnitude;
		float magnitude2 = vector3.magnitude;
		float magnitude3 = Tool2D.IgnoreZPoint(dotsDamageCheckPoint - vector).magnitude;
		float num = magnitude2 + magnitude3;
		if (magnitude > outerRadius || num < innerRadius)
		{
			return false;
		}
		if (damagedEntities.Contains(entity))
		{
			return false;
		}
		switch (UnitDotsSyncSystem.GetLayer(entity))
		{
		case 16777216u:
		{
			UnitDotsSyncSystem.ProcessHitSpell(entity, damage, out var _);
			damagedEntities.Add(entity);
			return false;
		}
		case 512u:
		case 32768u:
		case 131072u:
		case 2097152u:
			if (UnitDotsSyncSystem.HasComponent<UnitProperty_Dots>(entity))
			{
				TakeDamageInfo_Dots info = TakeDamageInfo_Dots.NewInfo(myPpt.myEntity);
				info.damage = damage;
				info.knockbackForce = GetSafeDirection((vector3.sqrMagnitude > 0.0001f) ? vector3 : vector2) * SCS_Knockback;
				UnitDotsSyncSystem.AddTakeDamageRequest(entity, info);
				damagedEntities.Add(entity);
				CreateSlashHitEffect(dotsDamageCheckPoint, (vector3.sqrMagnitude > 0.0001f) ? vector3 : vector2, clockwise);
				return true;
			}
			break;
		}
		return false;
	}

	private void SCS_GetDonutDamageRadii(out float innerRadius, out float outerRadius)
	{
		SCS_GetDonutRadii(out innerRadius, out outerRadius);
		float num = Mathf.Max(0f, SCS_DonutDamageRangeShrink);
		innerRadius += num;
		outerRadius = Mathf.Max(0f, outerRadius - num);
	}

	private void SDL_UpdateSlashStabSlash()
	{
		SDL_StageTimer += Time.deltaTime;
		switch (SDL_SkillStage)
		{
		case 0:
			if (!(SDL_StageTimer < SDL_FSWarningDelay))
			{
				CreateSlashSectorWarning(SDL_FSOrigin, SDL_FSDir, SDL_FSRadius, SDL_FSAngle, SDL_FSDelay);
				SDL_GotoNextStage();
			}
			break;
		case 1:
			if (!(SDL_StageTimer < SDL_FSDelay))
			{
				CreateSDLSlashEffect("EF_Boss56_SlashAngle_180", SDL_FSOrigin, SDL_FSDir, SDL_FSRadius);
				DealSectorDamageDots(SDL_FSOrigin, SDL_FSDir, SDL_FSRadius, SDL_FSAngle, GetSDLResolvedDamage(SDL_FSDamage));
				SDL_GotoNextStage();
			}
			break;
		case 2:
			if (!(SDL_StageTimer < SDL_EndFSStartDSDelay))
			{
				SDL_StartDirectSlash();
				SDL_GotoNextStage();
			}
			break;
		case 3:
			if (!(SDL_StageTimer < SDL_EndDSStartSSDelay))
			{
				SDL_GotoNextStage();
				SDL_SSOrigin = SDL_DSEnd.IgnoreZ();
				SDL_SSDir = GetSafeDirection(PlayerMgr.Inst.PlayerPoint - SDL_SSOrigin);
				CreateSlashSectorWarning(SDL_SSOrigin, SDL_SSDir, SDL_SSRadius, SDL_SSAngle, SDL_SSDelay);
			}
			break;
		case 4:
			if (!(SDL_StageTimer < SDL_SSDelay))
			{
				CreateSDLSlashEffect("EF_Boss56_SlashAngle_270", SDL_SSOrigin, SDL_SSDir, SDL_SSRadius);
				DealSectorDamageDots(SDL_SSOrigin, SDL_SSDir, SDL_SSRadius, SDL_SSAngle, GetSDLResolvedDamage(SDL_SSDamage));
				EndCurrentCastingSkill();
			}
			break;
		}
	}

	private void SDL_StartDirectSlash()
	{
		SDL_DSStart = base.transform.position.IgnoreZ();
		Vector3 playerPointIgnoreZ = PlayerMgr.Inst.PlayerPointIgnoreZ;
		SDL_DSDir = GetSafeDirection(playerPointIgnoreZ - SDL_DSStart);
		SDL_DSEnd = Tool2D.GetNavMeshPointIngoreZ(playerPointIgnoreZ + SDL_DSDir * SDL_DSOverPlayerDistance);
		SDL_DSLength = Tool2D.IgnoreZDistance(SDL_DSStart, SDL_DSEnd);
		SelfTeleport(SDL_DSEnd, "Idle_WithWeaponForward");
		CreateSlashBoxWarning(SDL_DSStart, SDL_DSEnd, SDL_DSWidth, SDL_DSSlashDelay, SDL_DSExpandFromCenter);
		StartCoroutine(SDL_DelayDealDirectSlashDamage(SDL_DSStart, SDL_DSDir, SDL_DSLength, SDL_DSWidth, SDL_DSSlashDelay, GetSDLResolvedDamage(SDL_DSDamage)));
	}

	private IEnumerator SDL_DelayDealDirectSlashDamage(Vector3 startPoint, Vector3 direction, float length, float width, float delay, BigDouble damage)
	{
		yield return new WaitForSeconds(Mathf.Max(0f, delay));
		DealBoxDamageDots(startPoint, direction, length, width, damage);
	}

	private void SDL_GotoNextStage()
	{
		SDL_SkillStage++;
		SDL_StageTimer = 0f;
	}

	private Vector3 GetSafeDirection(Vector3 direction)
	{
		direction.z = 0f;
		if (direction.sqrMagnitude <= 0.0001f)
		{
			return Tool2D.GetDir(UnityEngine.Random.Range(0f, 360f));
		}
		return direction.normalized;
	}

	private BigDouble GetSDLResolvedDamage(BigDouble configuredDamage)
	{
		return BigDouble.Max(0.0, configuredDamage);
	}

	private GameObject CreateSDLSlashEffect(string effectName, Vector3 origin, Vector3 direction, float radius)
	{
		GameObject gO = ObjPoolMgr.Inst.GetGO("Prefabs/EF/" + effectName, origin.IgnoreZ(), 2.5f);
		gO.transform.right = GetSafeDirection(direction);
		gO.transform.localScale = Vector3.one * Mathf.Max(0.0001f, radius);
		return gO;
	}

	private SectorWarningArea CreateSlashSectorWarning(Vector3 origin, Vector3 direction, float radius, float angle, float delay)
	{
		SectorWarningArea component = ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss56_SlashSectorWarningArea", origin.IgnoreZ()).GetComponent<SectorWarningArea>();
		component.transform.right = direction;
		component.transform.localScale = Vector3.one * Mathf.Max(0.0001f, radius * 2f);
		component.RegisterRadial(angle, Mathf.Max(0.0001f, delay));
		return component;
	}

	private void CreateSlashBoxWarning(Vector3 startPoint, Vector3 endPoint, float width, float delay, bool expandFromCenter)
	{
		Vector3 safeDirection = GetSafeDirection(endPoint - startPoint);
		float b = Tool2D.IgnoreZDistance(startPoint, endPoint);
		Vector3 self = (startPoint + endPoint) * 0.5f;
		ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss56_SlashBoxWarningArea", self.IgnoreZ()).GetComponent<BoxWarningArea>().Register(safeDirection, Mathf.Max(0.0001f, b), Mathf.Max(0.0001f, width), Mathf.Max(0.0001f, delay), expandFromCenter);
	}

	private void DealSectorDamage(Vector3 origin, Vector3 direction, float radius, float angle, BigDouble damage)
	{
		List<UnitProperty> targets = new List<UnitProperty>();
		AddPlayerTargets(targets, (UnitProperty targetPpt) => IsTargetInSector(origin, direction, radius, angle * 0.5f, targetPpt.transform.position));
		DealDamageToTargets(targets, origin, damage);
	}

	private bool DealSectorDamageDots(Vector3 origin, Vector3 direction, float radius, float angle, BigDouble damage)
	{
		return DealSectorDamageDots(origin, direction, radius, angle, damage, SDL_Knockback, SDL_SectorDamageRangeShrink, createSlashHitEffect: false, null);
	}

	private void DealCircleDamageDots(Vector3 origin, float radius, BigDouble damage, float knockback, float damageRangeShrink)
	{
		float num = Mathf.Max(0f, radius - Mathf.Max(0f, damageRangeShrink));
		if (num <= 0f)
		{
			return;
		}
		List<UnitDotsSyncSystem.DistanceHitResult> list = new List<UnitDotsSyncSystem.DistanceHitResult>();
		UnitDotsSyncSystem.GetCollidersInRange(origin, num, GameConst.Filter_MonsterAoe, list);
		HashSet<Entity> hashSet = new HashSet<Entity>();
		for (int i = 0; i < list.Count; i++)
		{
			UnitDotsSyncSystem.DistanceHitResult distanceHitResult = list[i];
			Entity entity = distanceHitResult.entity;
			if (hashSet.Contains(entity))
			{
				continue;
			}
			Vector3 direction = Tool2D.IgnoreZPoint(GetDotsDamageCheckPoint(entity, distanceHitResult.point) - origin);
			if (direction.sqrMagnitude > num * num)
			{
				continue;
			}
			switch (UnitDotsSyncSystem.GetLayer(entity))
			{
			case 16777216u:
			{
				UnitDotsSyncSystem.ProcessHitSpell(entity, damage, out var _);
				hashSet.Add(entity);
				break;
			}
			case 512u:
			case 32768u:
			case 131072u:
			case 2097152u:
				if (UnitDotsSyncSystem.HasComponent<UnitProperty_Dots>(entity))
				{
					TakeDamageInfo_Dots info = TakeDamageInfo_Dots.NewInfo(myPpt.myEntity);
					info.damage = damage;
					info.knockbackForce = GetSafeDirection(direction) * knockback;
					UnitDotsSyncSystem.AddTakeDamageRequest(entity, info);
					hashSet.Add(entity);
				}
				break;
			}
		}
	}

	private bool DealSectorDamageDots(Vector3 origin, Vector3 direction, float radius, float angle, BigDouble damage, float knockback, float damageRangeShrink, bool createSlashHitEffect = false, bool? slashHitClockwise = null)
	{
		damageRangeShrink = Mathf.Max(0f, damageRangeShrink);
		float radius2 = Mathf.Max(0f, radius - damageRangeShrink);
		float num = ((radius > 0.0001f) ? (Mathf.Atan2(damageRangeShrink, radius) * 57.29578f) : 0f);
		float halfAngle = Mathf.Max(0f, angle * 0.5f - num);
		List<UnitDotsSyncSystem.DistanceHitResult> list = new List<UnitDotsSyncSystem.DistanceHitResult>();
		UnitDotsSyncSystem.GetCollidersInRange(origin, radius2, GameConst.Filter_MonsterAoe, list);
		HashSet<Entity> hashSet = new HashSet<Entity>();
		bool result = false;
		for (int i = 0; i < list.Count; i++)
		{
			UnitDotsSyncSystem.DistanceHitResult distanceHitResult = list[i];
			Entity entity = distanceHitResult.entity;
			Vector3 dotsDamageCheckPoint = GetDotsDamageCheckPoint(entity, distanceHitResult.point);
			if (!IsTargetInSector(origin, direction, radius2, halfAngle, dotsDamageCheckPoint) || hashSet.Contains(entity))
			{
				continue;
			}
			switch (UnitDotsSyncSystem.GetLayer(entity))
			{
			case 16777216u:
			{
				UnitDotsSyncSystem.ProcessHitSpell(entity, damage, out var _);
				hashSet.Add(entity);
				break;
			}
			case 512u:
			case 32768u:
			case 131072u:
			case 2097152u:
				if (UnitDotsSyncSystem.HasComponent<UnitProperty_Dots>(entity))
				{
					TakeDamageInfo_Dots info = TakeDamageInfo_Dots.NewInfo(myPpt.myEntity);
					info.damage = damage;
					info.knockbackForce = GetSafeDirection(distanceHitResult.point - origin) * knockback;
					UnitDotsSyncSystem.AddTakeDamageRequest(entity, info);
					hashSet.Add(entity);
					result = true;
					if (createSlashHitEffect)
					{
						CreateSlashHitEffect(dotsDamageCheckPoint, Tool2D.IgnoreZPoint(dotsDamageCheckPoint - origin), slashHitClockwise);
					}
				}
				break;
			}
		}
		return result;
	}

	private Vector3 GetDotsDamageCheckPoint(Entity entity, Vector3 fallbackPoint)
	{
		if (UnitDotsSyncSystem.HasComponent<LocalTransform>(entity))
		{
			return UnitDotsSyncSystem.GetComponentData<LocalTransform>(entity).Position;
		}
		return fallbackPoint;
	}

	private void DealBoxDamageDots(Vector3 startPoint, Vector3 direction, float length, float width, BigDouble damage)
	{
		DealBoxDamageDots(startPoint, direction, length, width, damage, SDL_Knockback);
	}

	private void DealBoxDamageDots(Vector3 startPoint, Vector3 direction, float length, float width, BigDouble damage, float knockback)
	{
		DealBoxDamageDots(startPoint, direction, length, width, damage, knockback, null, out var _, null, createSlashHitEffect: false, randomSlashHitDirection: false, null);
	}

	private bool DealBoxDamageDots(Vector3 startPoint, Vector3 direction, float length, float width, BigDouble damage, float knockback, HashSet<Entity> damagedEntities, out Vector3 hitPoint, List<SCSBoxFlashBladeLightTargetHitData> targetHits = null, bool createSlashHitEffect = false, bool randomSlashHitDirection = false, bool? slashHitClockwise = null)
	{
		if (damagedEntities == null)
		{
			damagedEntities = new HashSet<Entity>();
		}
		return DealSingleBoxDamageDots(startPoint, direction, length, width, damage, knockback, damagedEntities, out hitPoint, targetHits, createSlashHitEffect, randomSlashHitDirection, slashHitClockwise);
	}

	private bool DealTwoBoxDamageDots(Vector3 firstStartPoint, Vector3 firstDirection, Vector3 secondStartPoint, Vector3 secondDirection, float length, float width, BigDouble damage, float knockback, bool createSlashHitEffect = false, bool randomSlashHitDirection = false, bool? slashHitClockwise = null)
	{
		HashSet<Entity> damagedEntities = new HashSet<Entity>();
		return DealSingleBoxDamageDots(firstStartPoint, firstDirection, length, width, damage, knockback, damagedEntities, createSlashHitEffect, randomSlashHitDirection, slashHitClockwise) | DealSingleBoxDamageDots(secondStartPoint, secondDirection, length, width, damage, knockback, damagedEntities, createSlashHitEffect, randomSlashHitDirection, slashHitClockwise);
	}

	private bool DealSingleBoxDamageDots(Vector3 startPoint, Vector3 direction, float length, float width, BigDouble damage, float knockback, HashSet<Entity> damagedEntities, bool createSlashHitEffect = false, bool randomSlashHitDirection = false, bool? slashHitClockwise = null)
	{
		Vector3 hitPoint;
		return DealSingleBoxDamageDots(startPoint, direction, length, width, damage, knockback, damagedEntities, out hitPoint, null, createSlashHitEffect, randomSlashHitDirection, slashHitClockwise);
	}

	private bool DealSingleBoxDamageDots(Vector3 startPoint, Vector3 direction, float length, float width, BigDouble damage, float knockback, HashSet<Entity> damagedEntities, out Vector3 hitPoint, List<SCSBoxFlashBladeLightTargetHitData> targetHits = null, bool createSlashHitEffect = false, bool randomSlashHitDirection = false, bool? slashHitClockwise = null)
	{
		List<UnitDotsSyncSystem.DistanceHitResult> list = new List<UnitDotsSyncSystem.DistanceHitResult>();
		UnitDotsSyncSystem.GetCollidersInRange(startPoint + direction * length * 0.5f, Mathf.Sqrt(length * length + width * width) * 0.5f, GameConst.Filter_MonsterAoe, list);
		Vector3 safeDirection = GetSafeDirection(direction);
		hitPoint = Vector3.zero;
		bool flag = false;
		for (int i = 0; i < list.Count; i++)
		{
			UnitDotsSyncSystem.DistanceHitResult distanceHitResult = list[i];
			if (!IsTargetInBox(startPoint, direction, length, width, distanceHitResult.point))
			{
				continue;
			}
			Entity entity = distanceHitResult.entity;
			if (damagedEntities.Contains(entity))
			{
				continue;
			}
			uint layer = UnitDotsSyncSystem.GetLayer(entity);
			switch (layer)
			{
			case 16777216u:
			{
				UnitDotsSyncSystem.ProcessHitSpell(entity, damage, out var _);
				damagedEntities.Add(entity);
				break;
			}
			case 512u:
			case 32768u:
			case 131072u:
			case 2097152u:
				if (UnitDotsSyncSystem.HasComponent<UnitProperty_Dots>(entity))
				{
					Vector3 dotsDamageCheckPoint = GetDotsDamageCheckPoint(entity, distanceHitResult.point);
					TakeDamageInfo_Dots info = TakeDamageInfo_Dots.NewInfo(myPpt.myEntity);
					info.damage = damage;
					info.knockbackForce = GetSafeDirection(distanceHitResult.point - startPoint) * knockback;
					UnitDotsSyncSystem.AddTakeDamageRequest(entity, info);
					damagedEntities.Add(entity);
					SCS_TryAddBoxFlashBladeLightTargetHit(targetHits, entity, layer, distanceHitResult.point, startPoint, safeDirection, length);
					if (createSlashHitEffect)
					{
						Vector3? direction2 = (randomSlashHitDirection ? ((Vector3?)null) : new Vector3?(Tool2D.IgnoreZPoint(dotsDamageCheckPoint - startPoint)));
						CreateSlashHitEffect(dotsDamageCheckPoint, direction2, slashHitClockwise);
					}
					if (!flag)
					{
						hitPoint = distanceHitResult.point;
						flag = true;
					}
				}
				break;
			}
		}
		return flag;
	}

	private void SCS_TryAddBoxFlashBladeLightTargetHit(List<SCSBoxFlashBladeLightTargetHitData> targetHits, Entity entity, uint layer, Vector3 fallbackPoint, Vector3 startPoint, Vector3 direction, float length)
	{
		if (targetHits != null && (layer == 512 || layer == 2097152))
		{
			Vector3 vector = GetDotsDamageCheckPoint(entity, fallbackPoint).IgnoreZ();
			float value = Vector3.Dot(Tool2D.IgnoreZPoint(vector - startPoint), direction);
			targetHits.Add(new SCSBoxFlashBladeLightTargetHitData
			{
				Entity = entity,
				Position = vector,
				ForwardOffset = Mathf.Clamp(value, 0f, length),
				IsPlayer = (layer == 512)
			});
		}
	}

	private void DealBoxDamage(Vector3 startPoint, Vector3 direction, float length, float width, BigDouble damage)
	{
		List<UnitProperty> targets = new List<UnitProperty>();
		AddPlayerTargets(targets, (UnitProperty targetPpt) => IsTargetInBox(startPoint, direction, length, width, targetPpt.transform.position));
		DealDamageToTargets(targets, startPoint, damage);
	}

	private void AddPlayerTargets(List<UnitProperty> targets, Func<UnitProperty, bool> checkTarget)
	{
		UnitProperty playerPpt = PlayerMgr.Inst.PlayerPpt;
		if (playerPpt != null && checkTarget(playerPpt))
		{
			targets.Add(playerPpt);
		}
		List<UnitProperty> summonsPpts = PlayerMgr.Inst.summonsPpts;
		for (int i = 0; i < summonsPpts.Count; i++)
		{
			UnitProperty unitProperty = summonsPpts[i];
			if (unitProperty != null && checkTarget(unitProperty))
			{
				targets.Add(unitProperty);
			}
		}
	}

	private bool IsTargetInSector(Vector3 origin, Vector3 direction, float radius, float halfAngle, Vector3 targetPoint)
	{
		radius = Mathf.Max(0f, radius);
		direction = GetSafeDirection(direction);
		Vector3 to = Tool2D.IgnoreZPoint(targetPoint - origin);
		if (to.sqrMagnitude > radius * radius)
		{
			return false;
		}
		return Vector3.Angle(direction, to) <= halfAngle;
	}

	private bool IsTargetInBox(Vector3 startPoint, Vector3 direction, float length, float width, Vector3 targetPoint)
	{
		length = Mathf.Max(0f, length);
		width = Mathf.Max(0f, width);
		direction = GetSafeDirection(direction);
		Vector3 vector = Tool2D.IgnoreZPoint(targetPoint - startPoint);
		float num = Vector3.Dot(vector, direction);
		if (num < 0f || num > length)
		{
			return false;
		}
		return (vector - direction * num).sqrMagnitude <= width * width * 0.25f;
	}

	private void DealDamageToTargets(List<UnitProperty> targets, Vector3 knockbackOrigin, BigDouble damage)
	{
		HashSet<UnitProperty> hashSet = new HashSet<UnitProperty>();
		foreach (UnitProperty target in targets)
		{
			if (!(target == null))
			{
				UnitProperty unitProperty = target;
				if (unitProperty.CanTouch && !hashSet.Contains(unitProperty))
				{
					TakeDamageInfo_Dots info = TakeDamageInfo_Dots.NewInfo(myPpt.myEntity);
					info.damage = damage;
					info.knockbackForce = GetSafeDirection(unitProperty.transform.position - knockbackOrigin) * SDL_Knockback;
					UnitDotsSyncSystem.AddTakeDamageRequest(unitProperty.myEntity, info);
					hashSet.Add(unitProperty);
				}
			}
		}
	}

	private List<Vector3> GeneratePointsInSectorXY(Vector3 origin, Vector3 forwardDir, float radius, float angleDeg, int count, float minDistance, int maxAttempts = 500)
	{
		List<Vector3> list = new List<Vector3>();
		forwardDir.z = 0f;
		forwardDir.Normalize();
		float num = angleDeg * 0.5f;
		int num2 = 0;
		while (list.Count < count && num2 < maxAttempts)
		{
			num2++;
			Vector3 vector = Quaternion.AngleAxis(UnityEngine.Random.Range(0f - num, num), Vector3.forward) * forwardDir;
			float num3 = Mathf.Sqrt(UnityEngine.Random.value) * radius;
			Vector3 vector2 = origin + vector * num3;
			vector2.z = origin.z;
			bool flag = true;
			foreach (Vector3 item in list)
			{
				if (Vector3.Distance(vector2, item) < minDistance)
				{
					flag = false;
					break;
				}
			}
			if (flag)
			{
				list.Add(vector2);
			}
		}
		return list;
	}

	private List<Vector4> STG_GenerateSafeAreas(Vector3 origin, Vector3 forwardDir, float radius, float angleDeg)
	{
		List<Vector4> list = new List<Vector4>();
		float num = Mathf.Max(0f, STG_ExplosionRange) + Mathf.Max(0f, STG_SafeAreaRadius);
		if (num <= 0f)
		{
			return list;
		}
		int num2 = Mathf.Max(0, STG_MinSafeAreaCount);
		int num3 = Mathf.Max(num2, STG_MaxSafeAreaCount);
		int num4 = UnityEngine.Random.Range(num2, num3 + 1);
		if (num4 <= 0)
		{
			return list;
		}
		Vector3 playerPointIgnoreZ = PlayerMgr.Inst.PlayerPointIgnoreZ;
		list.Add(new Vector4(playerPointIgnoreZ.x, playerPointIgnoreZ.y, 0f, num));
		forwardDir = GetSafeDirection(Tool2D.IgnoreZPoint(forwardDir));
		float num5 = Mathf.Max(STG_SafeAreaCenterRandomRadius, num * 1.25f);
		float minDistance = Mathf.Min(num * 1.35f, num5 * 0.75f);
		float num6 = Mathf.Max(0f, angleDeg) * 0.5f;
		for (int i = 1; i < num4; i++)
		{
			Vector3 vector = playerPointIgnoreZ;
			bool flag = false;
			for (int j = 0; j < 40; j++)
			{
				Vector3 vector2 = Tool2D.GetDir(UnityEngine.Random.Range(0f, 360f)) * (Mathf.Sqrt(UnityEngine.Random.value) * num5);
				Vector3 vector3 = Tool2D.IgnoreZPoint(playerPointIgnoreZ + vector2);
				if (STG_IsPointInsideSector(vector3, origin, forwardDir, radius, num6) && STG_IsSafeAreaCenterFarEnough(vector3, list, minDistance))
				{
					vector = vector3;
					flag = true;
					break;
				}
			}
			if (!flag)
			{
				float degree = ((num4 <= 1) ? 0f : Mathf.Lerp(0f - num6, num6, (float)i / (float)(num4 - 1)));
				vector = Tool2D.IgnoreZPoint(playerPointIgnoreZ + Tool2D.GetDir(forwardDir, degree) * num5);
			}
			list.Add(new Vector4(vector.x, vector.y, 0f, num));
		}
		return list;
	}

	private List<Vector3> STG_GenerateUniformGrenadePoints(Vector3 origin, Vector3 forwardDir, float radius, float angleDeg, int count, List<Vector4> safeAreas)
	{
		List<Vector3> list = new List<Vector3>();
		count = Mathf.Max(0, count);
		radius = Mathf.Max(0f, radius);
		if (count <= 0 || radius <= 0f)
		{
			return list;
		}
		forwardDir.z = 0f;
		forwardDir = GetSafeDirection(forwardDir);
		float num = Mathf.Max(0f, angleDeg) * 0.5f;
		int num2 = Mathf.Max(1, Mathf.CeilToInt(Mathf.Sqrt(count)));
		for (int i = 0; i < num2; i++)
		{
			float num3 = (float)i / (float)num2;
			float num4 = (float)(i + 1) / (float)num2;
			float num5 = radius * num3;
			float num6 = radius * num4;
			float num7 = radius * Mathf.Sqrt((num3 * num3 + num4 * num4) * 0.5f);
			float num8 = Mathf.Max(0.25f, num7 / radius);
			int num9 = Mathf.Max(1, Mathf.CeilToInt((float)count * num8 / (float)num2 * 1.5f));
			float num10 = Mathf.Clamp01(STG_GrenadePointRandomRatio);
			float num11 = ((num9 <= 1) ? 0f : (angleDeg / (float)num9));
			for (int j = 0; j < num9; j++)
			{
				float t = ((num9 <= 1) ? 0.5f : Mathf.Clamp01(((float)j + 0.5f + UnityEngine.Random.Range(-0.45f, 0.45f) * num10) / (float)num9));
				float num12 = Mathf.Lerp(0f - num, num, t);
				num12 += UnityEngine.Random.Range(0f - num11, num11) * 0.35f * num10;
				float t2 = Mathf.Clamp01(0.5f + UnityEngine.Random.Range(-0.45f, 0.45f) * num10);
				float num13 = Mathf.Sqrt(Mathf.Lerp(num5 * num5, num6 * num6, t2));
				Vector3 dir = Tool2D.GetDir(forwardDir, num12);
				Vector3 vector = Tool2D.IgnoreZPoint(origin + dir * num13);
				if (!STG_IsPointInSafeAreas(vector, safeAreas))
				{
					list.Add(vector);
				}
			}
		}
		STG_FillMissingUniformGrenadePoints(list, origin, forwardDir, radius, angleDeg, count, safeAreas);
		return STG_PickEvenlySpacedPoints(list, count);
	}

	private void STG_FillMissingUniformGrenadePoints(List<Vector3> points, Vector3 origin, Vector3 forwardDir, float radius, float angleDeg, int targetCount, List<Vector4> safeAreas)
	{
		int num = Mathf.Max(100, targetCount * 20);
		float num2 = Mathf.Max(0f, angleDeg) * 0.5f;
		int num3 = 0;
		while (points.Count < targetCount && num3 < num)
		{
			num3++;
			float degree = UnityEngine.Random.Range(0f - num2, num2);
			float num4 = Mathf.Sqrt(UnityEngine.Random.value) * radius;
			Vector3 vector = Tool2D.IgnoreZPoint(origin + Tool2D.GetDir(forwardDir, degree) * num4);
			if (!STG_IsPointInSafeAreas(vector, safeAreas))
			{
				points.Add(vector);
			}
		}
	}

	private List<Vector3> STG_PickEvenlySpacedPoints(List<Vector3> points, int count)
	{
		List<Vector3> list = new List<Vector3>();
		if (points.Count <= count)
		{
			return points;
		}
		float num = (float)points.Count / (float)count;
		float num2 = UnityEngine.Random.Range(0f, num);
		for (int i = 0; i < count; i++)
		{
			int index = Mathf.Clamp(Mathf.FloorToInt(num2 + (float)i * num), 0, points.Count - 1);
			list.Add(points[index]);
		}
		return list;
	}

	private bool STG_IsSafeAreaCenterFarEnough(Vector3 center, List<Vector4> safeAreas, float minDistance)
	{
		if (safeAreas == null || minDistance <= 0f)
		{
			return true;
		}
		Vector2 vector = new Vector2(center.x, center.y);
		for (int i = 0; i < safeAreas.Count; i++)
		{
			Vector4 vector2 = safeAreas[i];
			if ((vector - new Vector2(vector2.x, vector2.y)).sqrMagnitude < minDistance * minDistance)
			{
				return false;
			}
		}
		return true;
	}

	private bool STG_IsPointInsideSector(Vector3 point, Vector3 origin, Vector3 forwardDir, float radius, float halfAngle)
	{
		Vector3 vector = Tool2D.IgnoreZPoint(point - origin);
		float magnitude = vector.magnitude;
		if (magnitude > Mathf.Max(0f, radius))
		{
			return false;
		}
		if (magnitude <= 0.0001f)
		{
			return true;
		}
		return Vector3.Angle(forwardDir, vector / magnitude) <= halfAngle;
	}

	private bool STG_IsPointInSafeAreas(Vector3 point, List<Vector4> safeAreas)
	{
		if (safeAreas == null)
		{
			return false;
		}
		Vector2 vector = new Vector2(point.x, point.y);
		for (int i = 0; i < safeAreas.Count; i++)
		{
			Vector4 vector2 = safeAreas[i];
			float num = Mathf.Max(0f, vector2.w);
			if ((vector - new Vector2(vector2.x, vector2.y)).sqrMagnitude <= num * num)
			{
				return true;
			}
		}
		return false;
	}

	private void TTM_UpdateShootEffect(float deltaTime)
	{
		if (TTM_CWDataList.Count <= 0)
		{
			return;
		}
		bool useShortEffect = true;
		for (int num = TTM_CWDataList.Count - 1; num >= 0; num--)
		{
			(float, Vector3, Vector3, float, int) value = TTM_CWDataList[num];
			value.Item4 += deltaTime;
			value.Item2 += value.Item3 * deltaTime;
			value.Item1 -= deltaTime;
			if (value.Item4 >= TTM_CWWaveShootInterval)
			{
				value.Item4 -= TTM_CWWaveShootInterval;
				float num2 = (0f - TTM_CWMaxShiftDistance) * (float)(value.Item5 - 1) / 2f;
				for (int i = 0; i < value.Item5; i++)
				{
					Vector3 vector = value.Item2 + Tool2D.GetDir(value.Item3.normalized, 90f) * (num2 + TTM_CWMaxShiftDistance * (float)i) + new Vector3(0f, 0f, -20f);
					ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Elite57_Boss56SpecialLongMissile", vector).GetComponent<Boss56Elite57SpecialLongMissile>().InitialSubBombData(10.0, TTM_CWDamageRange, TTM_CWLandDuration, 0f, 40f, useShortEffect);
					ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Elite57_VShortMarker", vector.IgnoreZ(), TTM_CWLandDuration);
				}
			}
			TTM_CWDataList[num] = value;
			if (value.Item1 <= 0f)
			{
				TTM_CWDataList.RemoveAt(num);
			}
		}
	}

	private List<(Vector3 position, float rotateAngle)> TRR_GetMachAttackPointsList()
	{
		List<(Vector3, float)> list = new List<(Vector3, float)>();
		if (TRR_CurrentWaveCount == TRR_TotalAttackWave - 2)
		{
			float num = UnityEngine.Random.Range(0f, 360f);
			for (int i = 0; i < 3; i++)
			{
				float num2 = num + (float)(120 * i);
				list.Add((PlayerMgr.Inst.PlayerPoint + Tool2D.GetDir(num2) * TRR_FinalLastWaveRadius, num2 + 60f));
			}
			return list;
		}
		if (TRR_CurrentWaveCount == TRR_TotalAttackWave - 1)
		{
			float num3 = UnityEngine.Random.Range(0f, 360f);
			for (int j = 0; j < 3; j++)
			{
				list.Add((PlayerMgr.Inst.PlayerPoint, num3 + TRR_FinalWaveScatter * (float)j));
			}
			return list;
		}
		if (TRR_UseSideAttack)
		{
			int num4 = 8;
			float num5 = 360f / (float)num4;
			Vector3 vector = ((PlayerMgr.Inst.PlayerCtrller.CurrentMotion != Vector3.zero) ? PlayerMgr.Inst.PlayerCtrller.CurrentMotion.normalized : UnityEngine.Random.insideUnitSphere.IgnoreZ().normalized);
			float num6 = Mathf.Atan2(vector.y, vector.x) * 57.29578f + num5 / 2f;
			if (num6 < 0f)
			{
				num6 += 360f;
			}
			float num7 = (float)(Mathf.FloorToInt(num6 / num5) % num4) * num5 - 90f;
			for (int k = 0; k < 3; k++)
			{
				list.Add((PlayerMgr.Inst.PlayerPoint + Tool2D.GetDir(num7 - num5 + num5 * (float)k) * TRR_SideAttackRadius, num7 + 45f * (float)(k + 1)));
			}
		}
		else
		{
			int num8 = ((!TRR_SSIsEvenShoot) ? 60 : 0);
			for (int l = 0; l < 3; l++)
			{
				int num9 = num8 + 120 * l;
				list.Add((PlayerMgr.Inst.PlayerPoint + Tool2D.GetDir(num9) * TRR_CenterAttackRadius, num9 + 90));
			}
			TRR_SSIsEvenShoot = !TRR_SSIsEvenShoot;
		}
		return list;
	}

	private void UpdateMoveState()
	{
		switch (moveState)
		{
		case Boss56MoveState.Idle:
			SetMove(Vector3.zero);
			if (unitTimer < BornIdleDuration)
			{
				unitTimer += Time.deltaTime;
			}
			else if (GetToPlayerDistance() > MinClosePlayerDistance * 1.2f)
			{
				MoveEnterState(Boss56MoveState.Close);
			}
			else
			{
				unitTimer -= BornIdleDuration;
			}
			FaceToPlayer();
			break;
		case Boss56MoveState.Close:
			if (GetToPlayerDistance() > MinClosePlayerDistance)
			{
				SetMove(GetToPlayerDirection() * GetCurrentMoveSpeed());
				PlayAnimationIfChanged(GetCurrentWalkAnimation());
			}
			else
			{
				MoveEnterState(Boss56MoveState.Idle);
			}
			FaceToPlayer();
			break;
		case Boss56MoveState.StopMotion:
			FaceToPlayer();
			break;
		case Boss56MoveState.SkillMotion:
			switch (currentSkill)
			{
			case Boss56SkillType.None:
				SetMove(Vector3.zero);
				break;
			case Boss56SkillType.E51CannonWave:
			case Boss56SkillType.E50BombWave:
			case Boss56SkillType.E57MissileWave:
			case Boss56SkillType.E56MissileChain:
			case Boss56SkillType.E55HexAttackCombo:
			case Boss56SkillType.E52BulletRoadRoller:
				if (castSkillStopMotionTimer > 0f)
				{
					SetMove(Vector3.zero, instantLerp: true);
					castSkillStopMotionTimer -= Time.deltaTime;
					if (castSkillStopMotionTimer <= 0f)
					{
						MoveEnterState((GetToPlayerDistance() > MinClosePlayerDistance) ? Boss56MoveState.Close : Boss56MoveState.Idle);
					}
				}
				break;
			case Boss56SkillType.E53RotateBall:
				SetMove(Vector3.zero, instantLerp: true);
				break;
			case Boss56SkillType.E59LaserRoad:
			case Boss56SkillType.E58ThunderEnchantment:
				SetMove(Vector3.zero, instantLerp: true);
				break;
			case Boss56SkillType.SThrowGrenades:
				if (STG_IsGrenadeInitialized && skillTimer >= STG_StartThrowAt + STG_StartMoveAfterThrowTime)
				{
					float currentMoveSpeed = GetCurrentMoveSpeed();
					if (GetToPlayerDistance() > MinClosePlayerDistance && currentMoveSpeed > 0.001f)
					{
						SetMove(GetToPlayerDirection() * currentMoveSpeed);
						PlayAnimationIfChanged(GetCurrentWalkAnimation());
					}
					else
					{
						SetMove(Vector3.zero);
						PlayAnimationIfChanged(GetCurrentIdleAnimation());
					}
					FaceToPlayer();
				}
				else
				{
					SetMove(Vector3.zero, instantLerp: true);
				}
				break;
			case Boss56SkillType.SSlashStabSlash:
				SetMove(Vector3.zero, instantLerp: true);
				break;
			case Boss56SkillType.SFastDashShoot:
				SetMove(Vector3.zero, instantLerp: true);
				break;
			case Boss56SkillType.SStackDonutSlash:
				SetMove(Vector3.zero, instantLerp: true);
				break;
			case Boss56SkillType.SGrenadeRingSlash:
				SetMove(Vector3.zero, instantLerp: true);
				break;
			case Boss56SkillType.SToCenterCrossSlash:
				SetMove(Vector3.zero, instantLerp: true);
				break;
			case Boss56SkillType.SWaveSlash:
				SetMove(Vector3.zero, instantLerp: true);
				break;
			case Boss56SkillType.SDashShoot:
				SetMove(Vector3.zero, instantLerp: true);
				break;
			default:
				throw new ArgumentOutOfRangeException();
			}
			break;
		}
	}

	public void SetMove(Vector3 motion, bool instantLerp = false, float motionLerp = 0f)
	{
		float num = ((motionLerp > 0f) ? motionLerp : moveLerp);
		base.CurrentMotion = Tool2D.IgnoreZPoint(base.CurrentMotion);
		base.CurrentMotion = Vector3.Lerp(base.CurrentMotion, motion, instantLerp ? 1f : (num * Time.deltaTime));
	}

	public Vector3 GetToPlayerDirection()
	{
		return (PlayerMgr.Inst.PlayerPointIgnoreZ - Tool2D.IgnoreZPoint(base.transform.position)).normalized;
	}

	public float GetToPlayerDistance()
	{
		return Tool2D.IgnoreZDistance(base.transform.position, PlayerMgr.Inst.PlayerPoint);
	}

	private void MoveEnterState(Boss56MoveState state)
	{
		moveState = state;
		switch (moveState)
		{
		case Boss56MoveState.Idle:
			PlayAnimationIfChanged(GetCurrentIdleAnimation());
			break;
		case Boss56MoveState.Close:
			PlayAnimationIfChanged(GetCurrentWalkAnimation());
			break;
		case Boss56MoveState.SkillMotion:
		case Boss56MoveState.StopMotion:
			break;
		}
	}

	private void UpdateFaceDirection()
	{
		if (!lockCurrentFaceDirection)
		{
			Vector3 localScale = ModelTransform.localScale;
			float num = (isFaceRight ? modelScaleX : (0f - modelScaleX));
			if (localScale.x != num)
			{
				localScale.x = num;
				ModelTransform.localScale = localScale;
			}
		}
	}

	private void FaceToPlayer()
	{
		isFaceRight = PlayerMgr.Inst.PlayerPoint.x >= base.transform.position.x;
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

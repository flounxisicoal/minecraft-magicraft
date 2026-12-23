using System;
using System.Collections.Generic;
using Unity.Entities;
using Unity.Physics;
using Unity.Physics.Stateful;
using UnityEngine;

public class Boss51 : UnitBase, IDotsCollisionReceiver, IDotsPhysicsReciever
{
	public enum MonsterState
	{
		BornIdle,
		Idle,
		Move,
		JumpPrepare,
		Jump,
		JumpAfter,
		CannonCharge,
		Cannon,
		CannonAfter,
		StrafeCharge,
		Strafe,
		StarfeAfter,
		DashCharge,
		DashWarningLine,
		Dash,
		DashAfter,
		MoveStrafeCharge,
		MoveStrafe,
		UniformStrafeCharge,
		UniformStrafe,
		MoveStrafeAfter,
		LineAttackPrepare,
		LineAttack,
		SplitFirePrepare,
		SplitFire,
		TrackingDashCharge,
		TrackingDashWarningLine,
		TrackingDash,
		TrackingDashHitWall,
		TrackingDashAfter,
		Dead
	}

	private enum SecondStageOpening
	{
		WaitingForSecondStage,
		JumpPending,
		Complete
	}

	[Header("行动")]
	public MonsterState _state;

	public StateVariableMgr varMgr = new StateVariableMgr();

	private bool stateQuit;

	private bool changedState;

	private float stateExistTime;

	public static Boss51 Inst;

	public VariableFloat idleTime;

	public VariableFloat attackCdTime;

	private float attackCdTimer;

	[Header("通用表现")]
	public Transform tsf_Model;

	public Boss51_Hand hand;

	public Transform handAimCenter;

	public float handAimRadius;

	public float handAimUpRadius;

	[SerializeField]
	private IKWalkFacing walkFacing;

	[Header("技能配置")]
	public float jumpChance;

	public float paraMissileChance;

	public float strafeChance;

	public float dashChance;

	public float trackingDashChance;

	public float moveStrafeChance;

	public float uniformStrafeChance;

	public float lineAttackChance;

	public float splitFireChance;

	private int lastSkillIndex;

	public MonsterState testingState;

	public bool testingSkill;

	[Header("火焰时间配置")]
	public float quickFireChance;

	private float quickFireChanceAmount;

	private float slowFireChanceAmount;

	[Header("火焰榴弹")]
	public ParticleSystem cannonParticle;

	public float paraMissileShootInterval;

	public VariableInt paraMissileCount;

	public VariableFloat paramissileOffset;

	public float paraMissileFarChance;

	public VariableFloat paramissileOffsetFar;

	public float paraMissileFlyTime;

	public float paraMissileMoveSpeedFactor;

	[Header("跳砸，不要近战砸地了")]
	public float jumpPrepareTime;

	public float jumpTime;

	public ShockParam meleeShockParam;

	public float jumpAttackDamage;

	public float jumpAttackKnockBack;

	public float jumpAttackRadius;

	public float jumpGravity;

	public int jumpBulletCount;

	public VariableFloat jumpBulletTime;

	public VariableFloat jumpBulletSpeed;

	private WarningArea warningArea;

	private Vector3 jumpTargetPoint;

	[Header("冲刺")]
	public ParticleSystem dashPrepareParticle;

	public ParticleSystem dashParticle;

	public float dashChargeTime;

	public Vector3 dashDir;

	public LineRenderer dashWarningLine;

	public VariableFloat dashTime;

	public float dashSpeed;

	public VariableFloat dashAmount;

	public float dashWarningLineTime;

	private Vector3 dashStartPivot;

	private int dashAmountCounter;

	public float dashBulletInterval;

	public VariableFloat dashBulletTime;

	public VariableFloat dashBulletSpeed;

	[Header("追踪冲锋")]
	public float trackingDashSpeed;

	public float trackingDashTurnAnglePerMeter;

	public float trackingDashDuration;

	public float trackingDashWarningLineDistance;

	public float trackingDashBulletInterval;

	public int trackingDashBulletCount;

	public VariableFloat trackingDashBulletSpeed;

	public ShockParam trackingDashHitWallShock;

	private float trackingDashElapsedTime;

	private bool resumeTrackingDash;

	[Header("火焰子弹")]
	public VariableFloat strafeAmount;

	public float strafeChargeTime;

	public float strafeInterval;

	private float strafeIntervalTimer;

	public int strafeBulletAmount;

	public int strafeSectorCount;

	public float strafeSafeAngle;

	public float strafeBulletSpeed;

	public float strafeBulletHeight;

	public ParticleSystem strafeParticle;

	public ParticleSystem strafePrepareParticle;

	public float strafeRandomBulletInterval;

	public VariableFloat strafeRandomBulletSpeed;

	[Header("移动扫射")]
	public float moveStrafeMinBorderDistance;

	private bool moveStrafeStopped;

	public float moveStrafeBulletHeight;

	public float moveStrafeDuration;

	public float moveStrafeOffsetRange;

	public float moveStrafeSweepAngle;

	public float moveStrafeSweepPeriod;

	public VariableFloat moveStrafeBulletSpeed;

	private float moveStrafeShootIntervalTimer;

	public float moveStrafeShootInterval;

	public float moveStrafeMoveSpeedFactor;

	[Header("均匀扫射")]
	public float uniformStrafeOffsetRange;

	public float uniformStrafeShootInterval;

	public int uniformStrafeBulletAmount1;

	public float uniformStrafeBulletSpeed1;

	public int uniformStrafeBulletAmount2;

	public float uniformStrafeBulletSpeed2;

	public ParticleSystem flameThrowerParticle;

	[Header("火焰波动")]
	public float lineAttackRadius;

	public float lineAttackMinDistance;

	public float lineAttackPredictSpeed;

	public VariableFloat LineAttackAimOffset;

	public ShockParam lineAttackShock;

	public ShockParam lineAttackExplodeShock;

	public VariableInt lineAttackBulletCount;

	[Header("分裂火柱")]
	public ParticleSystem splitFireParticle;

	public float splitFireFromBorderDistance;

	public float splitFireInterval;

	public int splitFireCount;

	public VariableFloat splitFireOffsetRange;

	public float splitFireMinSpacing;

	private List<Boss51_CrossBurstFire> activeCrossBurstFires = new List<Boss51_CrossBurstFire>();

	[Header("音效")]
	public AudioSource AS_FlameThrower;

	public AudioSource AS_Lava;

	private float asFadeValue;

	private float finalSoundValue;

	[Header("二阶段")]
	public bool secondStageOverride;

	private SecondStageOpening secondStageOpening;

	private List<int> fireSkills = new List<int> { 0, 1, 3, 6, 8 };

	private int lastFireSkillIndex = -1;

	private int lastNonFireSkillIndex = -1;

	private List<UnitDotsSyncSystem.DistanceHitResult> distanceHits = new List<UnitDotsSyncSystem.DistanceHitResult>();

	private float lastStrafeAngle;

	public MonsterState state
	{
		get
		{
			return _state;
		}
		set
		{
			stateExistTime = 0f;
			stateQuit = true;
			_state = value;
			varMgr.Clear();
			if (value == MonsterState.MoveStrafe || value == MonsterState.UniformStrafe)
			{
				hand.BeginStrafeAim();
			}
		}
	}

	public Entity thisEntity { get; set; }

	private Vector3 StrafeStartPoint
	{
		get
		{
			Vector3 position = strafeParticle.transform.position;
			return new Vector3(position.x, position.y - strafeBulletHeight, 0f - strafeBulletHeight);
		}
	}

	internal bool IsMoveStrafing
	{
		get
		{
			MonsterState monsterState = state;
			return monsterState == MonsterState.MoveStrafe || monsterState == MonsterState.UniformStrafe;
		}
	}

	internal float MoveStrafeRecoveryElapsed => stateExistTime - moveStrafeDuration;

	internal Vector3 MoveStrafePlayerDirection => ToPointDir(PlayerMgr.Inst.PlayerPoint);

	private Vector3 FlameThrowerStartPoint
	{
		get
		{
			Vector3 position = hand.FlameThrowerAnchor.position;
			return new Vector3(position.x, position.y - moveStrafeBulletHeight, 0f - moveStrafeBulletHeight);
		}
	}

	public bool isSecondStage
	{
		get
		{
			UnitConfig unitCfg = GetComponentData<UnitProperty_Dots>(myPpt.myEntity).unitCfg;
			if (!secondStageOverride)
			{
				return unitCfg.currentHP / unitCfg.maxHP < 0.5;
			}
			return true;
		}
	}

	public override void EveryInitialCallback()
	{
		Inst = this;
		state = MonsterState.BornIdle;
		dashWarningLine.positionCount = 10;
		secondStageOpening = SecondStageOpening.WaitingForSecondStage;
		lastSkillIndex = GeneralTool.GetWeightRandom(jumpChance, paraMissileChance, strafeChance, dashChance, moveStrafeChance, uniformStrafeChance);
		lastFireSkillIndex = -1;
		attackCdTimer = 0f;
		attackCdTime.RandomResult();
		quickFireChanceAmount = 0f;
		slowFireChanceAmount = 0f;
	}

	private void OnEnable()
	{
		EventMgr.SoundVolumeChange = (Action)Delegate.Combine(EventMgr.SoundVolumeChange, new Action(SoundVolumeChange));
		SoundVolumeChange();
	}

	private void OnDisable()
	{
		EventMgr.SoundVolumeChange = (Action)Delegate.Remove(EventMgr.SoundVolumeChange, new Action(SoundVolumeChange));
	}

	private void SoundVolumeChange()
	{
		finalSoundValue = DataMgr.settingData.GetFinalSound();
		SetVolumes();
	}

	private void SetVolumes()
	{
		AS_FlameThrower.volume = finalSoundValue * asFadeValue;
		AS_Lava.volume = finalSoundValue * asFadeValue;
	}

	protected override void SetFlip(float motionX)
	{
		if (Mathf.Abs(motionX) > 0.01f)
		{
			tsf_Model.localScale = new Vector3(Mathf.Sign(motionX), 1f, 1f);
		}
	}

	public override void Update()
	{
		base.Update();
		if (base.IsLocked)
		{
			return;
		}
		if (stateQuit)
		{
			stateQuit = false;
			changedState = true;
			IKWalkFacing iKWalkFacing = walkFacing;
			MonsterState monsterState = state;
			iKWalkFacing.enabled = monsterState == MonsterState.Move || monsterState == MonsterState.Cannon || monsterState == MonsterState.Dash || monsterState == MonsterState.TrackingDash || monsterState == MonsterState.MoveStrafe || monsterState == MonsterState.UniformStrafe;
		}
		else
		{
			changedState = false;
		}
		float num = stateExistTime;
		stateExistTime += Time.deltaTime;
		if (IsMoveStrafing && MoveStrafeRecoveryElapsed > 0f)
		{
			if (num <= moveStrafeDuration)
			{
				flameThrowerParticle.Stop();
			}
			UpdateStrafeMovement();
			hand.UpdateRecoveryAim();
			FadeFlameThrower(MoveStrafeRecoveryElapsed);
			if (MoveStrafeRecoveryElapsed >= hand.aimBlendDuration)
			{
				state = MonsterState.MoveStrafeAfter;
			}
			return;
		}
		switch (state)
		{
		case MonsterState.BornIdle:
			if (changedState)
			{
				PlayStateAnimation("Idle");
			}
			bornIdleTimer += Time.deltaTime;
			attackCdTimer += Time.deltaTime;
			SetMove(Vector3.zero, isFlip: false);
			if (bornIdleTimer > 1.5f)
			{
				state = MonsterState.Idle;
			}
			break;
		case MonsterState.Idle:
			if (changedState)
			{
				PlayStateAnimation("Idle");
				idleTime.RandomResult();
			}
			if (stateExistTime > idleTime.result)
			{
				state = MonsterState.Move;
				break;
			}
			ChooseSkill();
			SetMove(Vector3.zero, isFlip: false);
			break;
		case MonsterState.Move:
			if (changedState)
			{
				PlayStateAnimation("Move");
			}
			ChooseSkill();
			SetMove(base.MoveSpeed * ToPointDir(PlayerMgr.Inst.PlayerPoint));
			break;
		case MonsterState.JumpPrepare:
		{
			Boss58DuoController.ArenaBoundary arenaBoundary = Boss58DuoController.GetArenaBoundary();
			Vector3 lossyScale = base.transform.lossyScale;
			float b = GetBodyColliderRadius() * Mathf.Max(Mathf.Abs(lossyScale.x), Mathf.Abs(lossyScale.y));
			float wallClearance = Mathf.Max(1.5f, b);
			Vector3 groundPoint;
			if (changedState)
			{
				GetNearestTargetPlayerFirst();
				Vector3 point = (base.HaveTarget ? base.TargetPoint : (arenaBoundary.Center + Tool2D.GetDir() * UnityEngine.Random.Range(0f, 10f)));
				if (!TryGetArenaGroundPoint(arenaBoundary, point, wallClearance, out jumpTargetPoint) && !TryGetArenaGroundPoint(arenaBoundary, base.transform.position, wallClearance, out jumpTargetPoint) && !TryGetArenaGroundPoint(arenaBoundary, arenaBoundary.Center, wallClearance, out jumpTargetPoint))
				{
					state = MonsterState.Move;
					break;
				}
				PlayStateAnimation("JumpPrepare");
				warningArea = ObjPoolMgr.Inst.GetGO("Prefabs/Mixed/WarningArea_Circle" + (GameMgr.IsHarmony_Static ? " Purple" : ""), jumpTargetPoint).GetComponent<WarningArea>();
				warningArea.Initialize(jumpAttackRadius, 1f, zoomDirect: false);
			}
			else if (base.HaveTarget && TryGetArenaGroundPoint(arenaBoundary, base.TargetPoint, wallClearance, out groundPoint))
			{
				jumpTargetPoint = groundPoint;
			}
			warningArea.transform.position = jumpTargetPoint;
			warningArea.tsf_Fill.localScale = Vector3.one * stateExistTime / (jumpPrepareTime + jumpTime) * jumpAttackRadius * 2f;
			SetMove(Vector3.zero, isFlip: false);
			SetFlip(ToPointDir(PlayerMgr.Inst.PlayerPoint).x);
			break;
		}
		case MonsterState.Jump:
			if (changedState)
			{
				PlayStateAnimation("Jump");
				PhysicsCollider pc = GetComponentData<PhysicsCollider>();
				DTool.SetCollider(in pc, 8192u, DTool.GetCollidesWith(8192u));
				SetComponentData(pc);
				UnitProperty_Dots componentData = GetComponentData<UnitProperty_Dots>();
				componentData.CanTouch = false;
				SetComponentData(componentData);
				float upForce = jumpTime * jumpGravity * -0.5f;
				JumpStart_Dots(upForce, jumpGravity);
				Vector3 linearVelocity = ToPointDistance(jumpTargetPoint) / jumpTime * ToPointDir(jumpTargetPoint).normalized;
				base.Rigid.linearVelocity = linearVelocity;
				SyncDotsVelocity();
			}
			warningArea.transform.position = jumpTargetPoint;
			warningArea.tsf_Fill.localScale = Vector3.one * (stateExistTime + jumpPrepareTime) / (jumpPrepareTime + jumpTime) * jumpAttackRadius * 2f;
			SetMove(Vector3.zero, isFlip: false);
			if (base.isFalling && base.transform.position.z >= 0f)
			{
				state = MonsterState.JumpAfter;
			}
			break;
		case MonsterState.JumpAfter:
			if (changedState)
			{
				PlayStateAnimation("JumpAfter");
				base.transform.position = jumpTargetPoint;
				JumpStop_Dots();
				base.Rigid.linearVelocity = Vector3.zero;
				SyncDotsVelocity();
				KnockGround();
				PhysicsCollider pc2 = GetComponentData<PhysicsCollider>();
				DTool.SetCollider(in pc2, 2048u, DTool.GetCollidesWith(2048u));
				SetComponentData(pc2);
				UnitProperty_Dots componentData2 = GetComponentData<UnitProperty_Dots>();
				componentData2.CanTouch = true;
				SetComponentData(componentData2);
				ObjPoolMgr.Inst.RecycleGO(warningArea.gameObject);
			}
			SetMove(Vector3.zero, isFlip: false);
			break;
		case MonsterState.CannonCharge:
			if (changedState)
			{
				PlayStateAnimation("CannonPrepare");
			}
			SetMove(Vector3.zero, isFlip: false);
			SetFlip(ToPointDir(PlayerMgr.Inst.PlayerPoint).x);
			break;
		case MonsterState.Cannon:
		{
			ref int reference4 = ref varMgr.RegInt(0);
			ref int reference5 = ref varMgr.RegInt(1);
			ref float reference6 = ref varMgr.RegFloat(0);
			if (changedState)
			{
				PlayStateAnimation("Cannon");
				reference4 = paraMissileCount.RandomResult() + 1;
				reference5 = Mathf.RoundToInt(paraMissileFarChance * (float)reference4);
			}
			reference6 += Time.deltaTime;
			if (reference6 > paraMissileShootInterval)
			{
				reference6 = 0f;
				bool flag3 = UnityEngine.Random.Range(0, reference4) < reference5;
				if (flag3)
				{
					reference5--;
				}
				ShootCannon(flag3);
				reference4--;
				if (reference4 == 0)
				{
					state = MonsterState.CannonAfter;
				}
			}
			SetMove(base.MoveSpeed * paraMissileMoveSpeedFactor * ToPointDir(PlayerMgr.Inst.PlayerPoint));
			break;
		}
		case MonsterState.CannonAfter:
			if (changedState)
			{
				PlayStateAnimation("CannonAfter");
			}
			SetMove(Vector3.zero, isFlip: false);
			SetFlip(ToPointDir(PlayerMgr.Inst.PlayerPoint).x);
			break;
		case MonsterState.StrafeCharge:
			if (changedState)
			{
				strafePrepareParticle.Play();
				PlayStateAnimation("StrafePrepare");
				strafeIntervalTimer = 0f;
				strafeAmount.RandomResult();
				SEMgr.Inst.boss51StrafePrepare.PlaySE();
			}
			SetMove(Vector3.zero, isFlip: false);
			break;
		case MonsterState.Strafe:
		{
			ref int reference9 = ref varMgr.RegInt(0);
			ref float reference10 = ref varMgr.RegFloat(0);
			if (changedState)
			{
				PlayStateAnimation("Strafe");
				Strafe(Tool2D.IgnoreZV2ToV1Normal(PlayerMgr.Inst.PlayerPoint, base.transform.position));
				reference9++;
				strafeParticle.Play();
			}
			reference10 += Time.deltaTime;
			while (reference10 > strafeRandomBulletInterval)
			{
				reference10 -= strafeRandomBulletInterval;
				float num7 = UnityEngine.Random.Range(0f, 360f);
				float num8 = 360f / (float)strafeSectorCount;
				Vector3 strafeStartPoint = StrafeStartPoint;
				for (int l = 0; l < strafeSectorCount; l++)
				{
					ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss51_Bullet", strafeStartPoint).GetComponent<Boss51Bullet>().InitializeSimple(Tool2D.GetDir(num7 + num8 * (float)l), strafeRandomBulletSpeed.RandomResult());
				}
			}
			strafeIntervalTimer += Time.deltaTime;
			if (strafeIntervalTimer > strafeInterval)
			{
				if ((float)reference9 >= strafeAmount.result)
				{
					state = MonsterState.StarfeAfter;
					break;
				}
				strafeIntervalTimer = 0f;
				Strafe(Tool2D.IgnoreZV2ToV1Normal(PlayerMgr.Inst.PlayerPoint, base.transform.position));
				reference9++;
			}
			SetMove(Vector3.zero, isFlip: false);
			break;
		}
		case MonsterState.StarfeAfter:
			if (changedState)
			{
				PlayStateAnimation("StrafeAfter");
				strafeParticle.Stop();
			}
			SetMove(Vector3.zero, isFlip: false);
			break;
		case MonsterState.DashCharge:
			if (changedState)
			{
				PlayStateAnimation("DashPrepare");
				dashDir = Tool2D.GetDir(Tool2D.IgnoreZV2ToV1Normal(PlayerMgr.Inst.PlayerPoint, base.transform.position), UnityEngine.Random.Range(-20f, 20f));
				dashAmountCounter = 0;
				dashAmount.RandomResult();
				dashTime.RandomResult();
				AS_Lava.Play();
			}
			asFadeValue = Mathf.Min(1f, stateExistTime / 0.5f);
			SetVolumes();
			SetFlip(ToPointDir(PlayerMgr.Inst.PlayerPoint).x);
			SetMove(Vector3.zero, isFlip: false);
			break;
		case MonsterState.Dash:
		{
			ref float reference7 = ref varMgr.RegFloat(0);
			if (changedState)
			{
				PlayStateAnimation("Dash");
				dashWarningLine.enabled = false;
				dashStartPivot = base.transform.position;
				SEMgr.Inst.boss51LavaDrop.PlaySE();
				CreateGroundFire(base.transform.position + Tool2D.GetDir() * UnityEngine.Random.Range(0f, 0.5f), isLineFire: false, isDashFire: true);
			}
			reference7 += Time.deltaTime;
			while (reference7 > dashBulletInterval)
			{
				reference7 -= dashBulletInterval;
				ShootSingleParaBullet(dashBulletSpeed, dashBulletTime);
			}
			SetMove(dashSpeed * dashDir);
			if (Tool2D.IgnoreZDistance(dashStartPivot, base.transform.position) >= 3f)
			{
				dashStartPivot = base.transform.position;
				SEMgr.Inst.boss51LavaDrop.PlaySE();
				CreateGroundFire(base.transform.position + Tool2D.GetDir() * UnityEngine.Random.Range(0f, 0.5f), isLineFire: false, isDashFire: true);
			}
			if (stateExistTime > dashTime.result)
			{
				if ((float)dashAmountCounter < dashAmount.result)
				{
					dashAmountCounter++;
					state = MonsterState.DashWarningLine;
				}
				else
				{
					state = MonsterState.DashAfter;
				}
			}
			break;
		}
		case MonsterState.DashWarningLine:
		{
			if (changedState)
			{
				PlayStateAnimation("DashAim");
				dashWarningLine.enabled = true;
				dashDir = Tool2D.GetDir(Tool2D.IgnoreZV2ToV1Normal(PlayerMgr.Inst.PlayerPoint, base.transform.position), UnityEngine.Random.Range(-20f, 20f));
				dashTime.RandomResult();
				dashParticle.Play();
			}
			for (int j = 0; j < dashWarningLine.positionCount; j++)
			{
				Vector3 rootPoint = Vector3.Lerp(base.transform.position, base.transform.position + dashDir * dashSpeed * dashTime.result, (float)j / (float)(dashWarningLine.positionCount - 1));
				dashWarningLine.SetPosition(j, Tool2D.GetLayerPoint(rootPoint, LayerCorrectType.GroundEffect));
			}
			SetFlip(ToPointDir(PlayerMgr.Inst.PlayerPoint).x);
			SetMove(Vector3.zero, isFlip: false);
			break;
		}
		case MonsterState.DashAfter:
			if (changedState)
			{
				PlayStateAnimation("DashAfter");
				dashParticle.Stop();
			}
			asFadeValue = Mathf.Max(0f, (0.5f - stateExistTime) / 0.5f);
			SetVolumes();
			if (asFadeValue == 0f)
			{
				AS_Lava.Stop();
			}
			SetMove(Vector3.zero, isFlip: false);
			break;
		case MonsterState.TrackingDashCharge:
			if (changedState)
			{
				PlayStateAnimation("DashPrepare");
				AS_Lava.Play();
			}
			asFadeValue = Mathf.Min(1f, stateExistTime / 0.5f);
			SetVolumes();
			SetFlip(ToPointDir(PlayerMgr.Inst.PlayerPoint).x);
			SetMove(Vector3.zero, isFlip: false);
			break;
		case MonsterState.TrackingDashWarningLine:
			if (changedState)
			{
				PlayStateAnimation("DashAim");
				dashWarningLine.enabled = true;
				dashParticle.Play();
				trackingDashElapsedTime = 0f;
				resumeTrackingDash = false;
				dashDir = Tool2D.IgnoreZV2ToV1Normal(PlayerMgr.Inst.PlayerPoint, base.transform.position);
			}
			UpdateTrackingDashWarningLine();
			SetFlip(dashDir.x);
			SetMove(Vector3.zero, isFlip: false);
			break;
		case MonsterState.TrackingDash:
		{
			ref float reference8 = ref varMgr.RegFloat(0);
			if (changedState)
			{
				PlayStateAnimation("Dash");
				dashStartPivot = base.transform.position;
				if (resumeTrackingDash)
				{
					dashDir = Tool2D.IgnoreZV2ToV1Normal(PlayerMgr.Inst.PlayerPoint, base.transform.position);
					resumeTrackingDash = false;
					dashParticle.Play();
				}
				else
				{
					SEMgr.Inst.boss51LavaDrop.PlaySE();
					CreateGroundFire(base.transform.position, isLineFire: false, isDashFire: true);
				}
			}
			Vector3 to = Tool2D.IgnoreZV2ToV1Normal(PlayerMgr.Inst.PlayerPoint, base.transform.position);
			dashDir = Tool2D.RotateTowardsAroundZAxis(dashDir, to, trackingDashTurnAnglePerMeter * trackingDashSpeed * Time.deltaTime);
			UpdateTrackingDashWarningLine();
			reference8 += Time.deltaTime;
			while (reference8 > trackingDashBulletInterval)
			{
				reference8 -= trackingDashBulletInterval;
				Vector3 dir = Tool2D.GetDir();
				float num4 = 360f / (float)trackingDashBulletCount;
				for (int k = 0; k < trackingDashBulletCount; k++)
				{
					ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss51_Bullet", base.transform.position + Vector3.back * moveStrafeBulletHeight).GetComponent<Boss51Bullet>().InitializeSimple(Tool2D.GetDir(dir, num4 * (float)k), trackingDashBulletSpeed.RandomResult());
				}
			}
			SetMove(trackingDashSpeed * dashDir);
			SetFlip(dashDir.x);
			trackingDashElapsedTime += Time.deltaTime;
			if (Tool2D.IgnoreZDistance(dashStartPivot, base.transform.position) >= 3f)
			{
				dashStartPivot = base.transform.position;
				SEMgr.Inst.boss51LavaDrop.PlaySE();
				CreateGroundFire(base.transform.position + Tool2D.GetDir() * UnityEngine.Random.Range(0f, 0.5f), isLineFire: false, isDashFire: true);
			}
			if (trackingDashElapsedTime > trackingDashDuration)
			{
				state = MonsterState.TrackingDashAfter;
			}
			break;
		}
		case MonsterState.TrackingDashHitWall:
			if (changedState)
			{
				PlayStateAnimation("DashHitWall");
				CamController.Inst.SetShock(trackingDashHitWallShock);
			}
			UpdateTrackingDashWarningLine();
			SetMove(Vector3.zero, isFlip: false);
			SetFlip(dashDir.x);
			break;
		case MonsterState.TrackingDashAfter:
			if (changedState)
			{
				PlayStateAnimation("DashAfter");
				dashWarningLine.enabled = false;
				dashParticle.Stop();
			}
			asFadeValue = Mathf.Max(0f, (0.5f - stateExistTime) / 0.5f);
			SetVolumes();
			if (asFadeValue == 0f)
			{
				AS_Lava.Stop();
			}
			SetMove(Vector3.zero, isFlip: false);
			break;
		case MonsterState.MoveStrafeCharge:
		case MonsterState.UniformStrafeCharge:
			if (changedState)
			{
				PlayStateAnimation("MoveStrafePrepare");
				SEMgr.Inst.boss51FlameThrowerStart.PlaySE();
				AS_FlameThrower.Play();
			}
			if (stateExistTime > strafeChargeTime)
			{
				state = ((state == MonsterState.UniformStrafeCharge) ? MonsterState.UniformStrafe : MonsterState.MoveStrafe);
				break;
			}
			SetFlip(ToPointDir(PlayerMgr.Inst.PlayerPoint).x);
			SetMove(Vector3.zero, isFlip: false);
			break;
		case MonsterState.MoveStrafe:
		{
			if (changedState)
			{
				moveStrafeShootIntervalTimer = 0f;
				AS_FlameThrower.Play();
				flameThrowerParticle.Play();
			}
			asFadeValue = Mathf.Min(1f, stateExistTime / 0.5f);
			SetVolumes();
			UpdateStrafeMovement();
			Vector3 playerPoint = PlayerMgr.Inst.PlayerPoint;
			if (!changedState)
			{
				Vector3 oldDir = Tool2D.IgnoreZV2ToV1Normal(playerPoint, FlameThrowerStartPoint);
				float degree = Mathf.Sin(stateExistTime / moveStrafeSweepPeriod * MathF.PI * 2f) * moveStrafeSweepAngle;
				hand.UpdateAim(Tool2D.GetDir(oldDir, degree));
			}
			moveStrafeShootIntervalTimer += Time.deltaTime;
			if (moveStrafeShootIntervalTimer > moveStrafeShootInterval)
			{
				moveStrafeShootIntervalTimer = 0f;
				MoveShoot(hand.AimDirection, playerPoint);
			}
			break;
		}
		case MonsterState.UniformStrafe:
		{
			if (changedState)
			{
				moveStrafeShootIntervalTimer = 0f;
				AS_FlameThrower.Play();
				flameThrowerParticle.Play();
			}
			asFadeValue = Mathf.Min(1f, stateExistTime / 0.5f);
			SetVolumes();
			UpdateStrafeMovement();
			Vector3 vector3 = PlayerMgr.Inst.PlayerPoint + PlayerMgr.Inst.PlayerCtrller.CurrentMotion * Tool2D.IgnoreZDistance(PlayerMgr.Inst.PlayerPoint, FlameThrowerStartPoint) / Mathf.Max(uniformStrafeBulletSpeed1, uniformStrafeBulletSpeed2);
			if (!changedState)
			{
				hand.UpdateAim(Tool2D.IgnoreZV2ToV1Normal(vector3, FlameThrowerStartPoint));
			}
			if (changedState)
			{
				UniformStrafeShoot(hand.AimDirection, vector3);
			}
			moveStrafeShootIntervalTimer += Time.deltaTime;
			if (moveStrafeShootIntervalTimer > uniformStrafeShootInterval)
			{
				moveStrafeShootIntervalTimer = 0f;
				UniformStrafeShoot(hand.AimDirection, vector3);
			}
			break;
		}
		case MonsterState.MoveStrafeAfter:
			if (changedState)
			{
				PlayStateAnimation("MoveStrafeAfter");
				moveStrafeShootIntervalTimer = 0f;
			}
			FadeFlameThrower(hand.aimBlendDuration + stateExistTime);
			SetMove(base.MoveSpeed * moveStrafeMoveSpeedFactor * ToPointDir(PlayerMgr.Inst.PlayerPoint));
			break;
		case MonsterState.LineAttackPrepare:
			if (changedState)
			{
				PlayStateAnimation("LineAttackPrepare");
			}
			SetFlip(ToPointDir(PlayerMgr.Inst.PlayerPoint).x);
			SetMove(Vector3.zero, isFlip: false);
			break;
		case MonsterState.LineAttack:
			if (changedState)
			{
				PlayStateAnimation("LineAttack");
				SetFlip(ToPointDir(PlayerMgr.Inst.PlayerPoint).x);
				SEMgr.Inst.boss51LineAttack.PlaySE();
				CamController.Inst.SetShock(lineAttackShock);
				Vector3 navMeshPointIngoreZ2 = Tool2D.GetNavMeshPointIngoreZ(Tool2D.GetDir() * LineAttackAimOffset.RandomResult() + PlayerMgr.Inst.PlayerPoint + PlayerMgr.Inst.PlayerCtrller.CurrentMotion * Tool2D.IgnoreZDistance(base.transform.position, PlayerMgr.Inst.PlayerPointIgnoreZ) / lineAttackPredictSpeed);
				float num5 = Tool2D.IgnoreZDistance(navMeshPointIngoreZ2, base.transform.position);
				Boss51_LineFire component2 = ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss51_LineFire", base.transform.position).GetComponent<Boss51_LineFire>();
				float num6 = num5 / (component2.distanceInterval / component2.timeInterval);
				Vector3 direction = Tool2D.IgnoreZV2ToV1Normal(navMeshPointIngoreZ2 + PlayerMgr.Inst.PlayerCtrller.CurrentMotion * num6, base.transform.position);
				component2.Initialize(base.transform.position, direction);
			}
			SetMove(Vector3.zero, isFlip: false);
			break;
		case MonsterState.SplitFirePrepare:
			if (changedState)
			{
				PlayStateAnimation("SplitFirePrepare");
			}
			SetFlip(ToPointDir(PlayerMgr.Inst.PlayerPoint).x);
			SetMove(Vector3.zero, isFlip: false);
			break;
		case MonsterState.SplitFire:
		{
			ref int reference = ref varMgr.RegInt(0);
			ref float reference2 = ref varMgr.RegFloat(0);
			ref bool reference3 = ref varMgr.RegBool(0);
			if (changedState)
			{
				SetFlip(ToPointDir(PlayerMgr.Inst.PlayerPoint).x);
				SEMgr.Inst.boss51LineAttack.PlaySE();
				CamController.Inst.SetShock(lineAttackShock);
				PlayStateAnimation("SplitFire");
				splitFireParticle.Play();
				reference3 = GeneralTool.ChanceResult(0.5f);
			}
			reference2 += Time.deltaTime;
			if (reference2 > splitFireInterval && reference < splitFireCount)
			{
				reference2 -= splitFireInterval;
				activeCrossBurstFires.RemoveAll((Boss51_CrossBurstFire crossBurstFire) => !crossBurstFire || !crossBurstFire.gameObject.activeInHierarchy);
				Vector3 vector = Boss58DuoController.GetArenaBoundary().Clamp(PlayerMgr.Inst.PlayerPointIgnoreZ, splitFireFromBorderDistance);
				Vector3 vector2 = default(Vector3);
				bool flag = false;
				for (int i = 0; i < 100; i++)
				{
					Vector3 navMeshPointIngoreZ = Tool2D.GetNavMeshPointIngoreZ(vector + Tool2D.GetDir() * splitFireOffsetRange.RandomResult());
					if (!Tool2D.PointOnNavMeshNearPlane(navMeshPointIngoreZ))
					{
						continue;
					}
					vector2 = navMeshPointIngoreZ;
					flag = true;
					bool flag2 = true;
					foreach (Boss51_CrossBurstFire activeCrossBurstFire in activeCrossBurstFires)
					{
						Vector3 lhs = vector2 - activeCrossBurstFire.transform.position;
						if (activeCrossBurstFire.IsDiagonal)
						{
							float num2 = Mathf.Abs(Vector3.Dot(lhs, Tool2D.GetDir(45f)));
							float num3 = Mathf.Abs(Vector3.Dot(lhs, Tool2D.GetDir(135f)));
							if (num2 <= splitFireMinSpacing || num3 <= splitFireMinSpacing)
							{
								flag2 = false;
								break;
							}
						}
						else if (Mathf.Abs(lhs.x) <= splitFireMinSpacing || Mathf.Abs(lhs.y) <= splitFireMinSpacing)
						{
							flag2 = false;
							break;
						}
					}
					if (flag2)
					{
						break;
					}
				}
				if (flag)
				{
					Boss51_CrossBurstFire component = ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss51_CrossBurstFire", vector2).GetComponent<Boss51_CrossBurstFire>();
					component.Initialize(reference3);
					activeCrossBurstFires.Add(component);
				}
				reference++;
			}
			SetMove(Vector3.zero, isFlip: false);
			break;
		}
		case MonsterState.Dead:
			if (changedState)
			{
				PlayStateAnimation("Dead");
				JumpStop_Dots();
			}
			SetMove(Vector3.zero, isFlip: false);
			break;
		}
	}

	public void ChooseSkill()
	{
		attackCdTimer += Time.deltaTime;
		if (!(attackCdTimer > attackCdTime.result))
		{
			return;
		}
		attackCdTimer = 0f;
		attackCdTime.RandomResult();
		if (testingSkill)
		{
			state = testingState;
			return;
		}
		if (secondStageOpening == SecondStageOpening.WaitingForSecondStage && isSecondStage)
		{
			secondStageOpening = SecondStageOpening.JumpPending;
			state = MonsterState.StrafeCharge;
			lastSkillIndex = 2;
			lastNonFireSkillIndex = 2;
			return;
		}
		if (secondStageOpening == SecondStageOpening.JumpPending)
		{
			secondStageOpening = SecondStageOpening.Complete;
			state = MonsterState.JumpPrepare;
			lastSkillIndex = 0;
			lastFireSkillIndex = 0;
			return;
		}
		bool flag = false;
		while (!flag)
		{
			UnitDotsSyncSystem.RayCastHitResult result;
			bool flag2 = UnitDotsSyncSystem.Raycast(new UnityEngine.Ray(base.transform.position, ToPointDir(PlayerMgr.Inst.PlayerPointIgnoreZ)), 999f, GameConst.Filter_Border, out result);
			float num = ((ToPointDistance(result.point) < lineAttackMinDistance) ? 0f : lineAttackChance);
			int num2 = GeneralTool.GetWeightRandom(0f, paraMissileChance, 0f, dashChance, moveStrafeChance, uniformStrafeChance, num, splitFireChance, trackingDashChance);
			if (isSecondStage)
			{
				num2 = GeneralTool.GetWeightRandom(jumpChance, paraMissileChance, strafeChance, dashChance, moveStrafeChance, uniformStrafeChance, num, splitFireChance, trackingDashChance);
			}
			if (num2 != lastSkillIndex && (fireSkills.Contains(num2) ^ fireSkills.Contains(lastSkillIndex)) && (!fireSkills.Contains(num2) || lastFireSkillIndex != num2) && (fireSkills.Contains(num2) || lastNonFireSkillIndex != num2))
			{
				if ((num2 == 4 || num2 == 5) && flag2 && ToPointDistance(result.point) < moveStrafeMinBorderDistance)
				{
					num2 = 7;
				}
				if (lastFireSkillIndex == 0 && num2 == 8)
				{
					num2 = 1;
				}
				lastSkillIndex = num2;
				if (fireSkills.Contains(num2))
				{
					lastFireSkillIndex = num2;
				}
				if (!fireSkills.Contains(num2))
				{
					lastNonFireSkillIndex = num2;
				}
				flag = true;
				switch (num2)
				{
				case 0:
					state = MonsterState.JumpPrepare;
					break;
				case 1:
					state = MonsterState.CannonCharge;
					break;
				case 2:
					state = MonsterState.StrafeCharge;
					break;
				case 3:
					state = MonsterState.DashCharge;
					break;
				case 4:
					state = MonsterState.MoveStrafeCharge;
					break;
				case 5:
					state = MonsterState.UniformStrafeCharge;
					break;
				case 6:
					state = MonsterState.LineAttackPrepare;
					break;
				case 7:
					state = MonsterState.SplitFirePrepare;
					break;
				case 8:
					state = MonsterState.TrackingDashCharge;
					break;
				}
				break;
			}
		}
	}

	public void ShootSingleParaBullet(VariableFloat speed, VariableFloat time, Vector3 point, float height)
	{
		ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss51_Bullet", Tool2D.IgnoreZPoint(point, 0f - height)).GetComponent<Boss51Bullet>().InitializePara(Tool2D.GetDir(), speed.RandomResult(), time.RandomResult());
	}

	public void ShootSingleParaBullet(VariableFloat speed, VariableFloat time)
	{
		ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss51_Bullet", Tool2D.IgnoreZPoint(base.transform.position, -1f)).GetComponent<Boss51Bullet>().InitializePara(Tool2D.GetDir(), speed.RandomResult(), time.RandomResult());
	}

	public void KnockGround()
	{
		CamController.Inst.SetShock(meleeShockParam);
		splitFireParticle.Play();
		for (int i = 0; i < jumpBulletCount; i++)
		{
			ShootSingleParaBullet(jumpBulletSpeed, jumpBulletTime);
		}
		ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss51_GroundFireBig", base.transform.position);
		SEMgr.Inst.boss51JumpGround.PlaySE();
		SEMgr.Inst.boss51JumpGroundFire.PlaySE();
		UnitDotsSyncSystem.GetCollidersInRange(base.transform.position, jumpAttackRadius, GameConst.Filter_MonsterAoe, distanceHits);
		foreach (UnitDotsSyncSystem.DistanceHitResult distanceHit in distanceHits)
		{
			Entity entity = distanceHit.entity;
			uint layer = UnitDotsSyncSystem.GetLayer(entity);
			TakeDamageInfo_Dots info = TakeDamageInfo_Dots.NewInfo(Inst.myPpt.myEntity);
			info.knockbackForce = Tool2D.IgnoreZV2ToV1Normal(distanceHit.point, base.transform.position) * jumpAttackKnockBack;
			info.damage = jumpAttackDamage;
			switch (layer)
			{
			case 512u:
			case 2097152u:
				UnitDotsSyncSystem.AddTakeDamageRequest(entity, info);
				break;
			case 32768u:
			case 131072u:
				UnitDotsSyncSystem.AddTakeDamageRequest(entity, info);
				break;
			}
		}
	}

	private void ShootCannon(bool isFar)
	{
		cannonParticle.Play();
		SEMgr.Inst.boss51Cannon.PlaySE().pitch = UnityEngine.Random.Range(0.9f, 1f);
		Vector3 vector = strafeParticle.transform.position - base.transform.position;
		Boss51_ParaMissile component = ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss51_ParaMissile", base.transform.position + new Vector3(vector.x, 0f, 0f - vector.y)).GetComponent<Boss51_ParaMissile>();
		float num = (isFar ? paramissileOffsetFar.RandomResult() : paramissileOffset.RandomResult());
		Vector3 startPoint = PlayerMgr.Inst.PlayerPoint + paraMissileFlyTime * UnityEngine.Random.value * PlayerMgr.Inst.PlayerCtrller.CurrentMotion + Tool2D.GetDir() * num;
		component.InitializeCannon(endPoint: Tool2D.GetNavMeshPointIngoreZ(startPoint), startPoint: component.transform.position, time: paraMissileFlyTime, master: thisEntity);
	}

	public void CreateGroundFire(Vector3 position, bool isLineFire = false, bool isDashFire = false)
	{
		position = Tool2D.IgnoreZPoint(position);
		quickFireChanceAmount += quickFireChance;
		slowFireChanceAmount += 1f - quickFireChance;
		if (quickFireChanceAmount < 1f && slowFireChanceAmount < 1f)
		{
			quickFireChanceAmount += quickFireChance;
			slowFireChanceAmount += 1f - quickFireChance;
		}
		bool flag = quickFireChanceAmount >= 1f;
		if (flag)
		{
			quickFireChanceAmount -= 1f;
		}
		else
		{
			slowFireChanceAmount -= 1f;
		}
		if (isLineFire)
		{
			SEMgr.Inst.boss51LineAttackSingle.PlaySE();
			lineAttackBulletCount.RandomResult();
			for (int i = 0; i < lineAttackBulletCount.result; i++)
			{
				ShootSingleParaBullet(dashBulletSpeed, dashBulletTime, position, 0f);
			}
			CamController.Inst.SetShock(lineAttackExplodeShock);
			UnitDotsSyncSystem.GetCollidersInRange(position, lineAttackRadius, GameConst.Filter_MonsterAoe, distanceHits);
			foreach (UnitDotsSyncSystem.DistanceHitResult distanceHit in distanceHits)
			{
				Entity entity = distanceHit.entity;
				uint layer = UnitDotsSyncSystem.GetLayer(entity);
				TakeDamageInfo_Dots info = TakeDamageInfo_Dots.NewInfo(Inst.myPpt.myEntity);
				info.knockbackForce = Tool2D.IgnoreZV2ToV1Normal(distanceHit.point, position) * jumpAttackKnockBack;
				info.damage = jumpAttackDamage;
				switch (layer)
				{
				case 512u:
				case 2097152u:
					UnitDotsSyncSystem.AddTakeDamageRequest(entity, info);
					break;
				case 32768u:
				case 131072u:
					UnitDotsSyncSystem.AddTakeDamageRequest(entity, info);
					break;
				}
			}
		}
		ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss51_GroundFire" + (isLineFire ? "Middle" : "") + (isDashFire ? "Dash" : ""), position).GetComponent<Monster313_GroundFire>().SetDuration(flag);
	}

	private static bool TryGetArenaGroundPoint(Boss58DuoController.ArenaBoundary arena, Vector3 point, float wallClearance, out Vector3 groundPoint)
	{
		groundPoint = arena.Clamp(Tool2D.IgnoreZPoint(point), wallClearance);
		if (!Tool2D.PointOnNavMeshNearPlane(groundPoint))
		{
			groundPoint = Tool2D.GetNavMeshPointIngoreZ(groundPoint);
			if (!Tool2D.PointOnNavMeshNearPlane(groundPoint))
			{
				return false;
			}
		}
		return arena.Contains(groundPoint, wallClearance);
	}

	private void PlayStateAnimation(string animationName)
	{
		Animator anima = base.Anima;
		(anima.IsInTransition(0) ? anima.GetNextAnimatorStateInfo(0) : anima.GetCurrentAnimatorStateInfo(0)).IsName("Base Layer.Move");
		_ = animationName == "Move";
		anima.Play(animationName);
	}

	private void FadeFlameThrower(float elapsed)
	{
		asFadeValue = Mathf.Max(0f, (0.5f - elapsed) / 0.5f);
		SetVolumes();
		if (asFadeValue == 0f)
		{
			AS_FlameThrower.Stop();
		}
	}

	private void UpdateStrafeMovement()
	{
		Vector3 moveStrafePlayerDirection = MoveStrafePlayerDirection;
		UnitDotsSyncSystem.RayCastHitResult result;
		bool flag = UnitDotsSyncSystem.Raycast(new UnityEngine.Ray(base.transform.position, moveStrafePlayerDirection), 999f, GameConst.Filter_Border, out result) && ToPointDistance(result.point) < moveStrafeMinBorderDistance;
		if (changedState || flag != moveStrafeStopped)
		{
			moveStrafeStopped = flag;
			string text = (flag ? "MoveStrafeIdle" : "MoveStrafe");
			if (changedState)
			{
				PlayStateAnimation(text);
			}
			else
			{
				float normalizedTimeOffset = Mathf.Repeat(base.Anima.GetCurrentAnimatorStateInfo(0).normalizedTime, 1f);
				base.Anima.CrossFade(text, 0.1f, 0, normalizedTimeOffset);
			}
		}
		SetMove(flag ? Vector3.zero : (base.MoveSpeed * moveStrafeMoveSpeedFactor * moveStrafePlayerDirection), isFlip: false);
		if (moveStrafePlayerDirection.x != 0f)
		{
			SetFlip(Mathf.Sign(moveStrafePlayerDirection.x));
		}
	}

	private void UpdateTrackingDashWarningLine()
	{
		for (int i = 0; i < dashWarningLine.positionCount; i++)
		{
			Vector3 rootPoint = Vector3.Lerp(base.transform.position, base.transform.position + dashDir * trackingDashWarningLineDistance, (float)i / (float)(dashWarningLine.positionCount - 1));
			dashWarningLine.SetPosition(i, Tool2D.GetLayerPoint(rootPoint, LayerCorrectType.GroundEffect));
		}
	}

	public void Strafe(Vector3 aimDir)
	{
		SEMgr.Inst.boss51Strafe.PlaySE();
		float num = 360f / (float)strafeBulletAmount;
		UnityEngine.Random.Range(1, strafeBulletAmount - 1);
		float num2 = 360f / (float)strafeSectorCount;
		Vector3 dir = Tool2D.GetDir(lastStrafeAngle += UnityEngine.Random.Range(num2 * 0.25f, num2 * 0.75f));
		Vector3 strafeStartPoint = StrafeStartPoint;
		for (int i = 0; i < strafeBulletAmount; i++)
		{
			if (!(num * (float)i % num2 < strafeSafeAngle))
			{
				Vector3 dir2 = Tool2D.GetDir(dir, num * (float)i);
				ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss51_Bullet", strafeStartPoint).GetComponent<Boss51Bullet>().InitializeSimple(dir2, strafeBulletSpeed);
			}
		}
	}

	public void MoveShoot(Vector3 aimDir, Vector3 aimPoint)
	{
		float x = Mathf.Max(1f, Tool2D.IgnoreZDistance(aimPoint, FlameThrowerStartPoint));
		float num = Mathf.Atan2(moveStrafeOffsetRange / 2f, x) * 57.29578f * 2f;
		Vector3 dir = Tool2D.GetDir(aimDir, UnityEngine.Random.Range((0f - num) / 2f, num / 2f));
		ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss51_Bullet", FlameThrowerStartPoint).GetComponent<Boss51Bullet>().InitializeSimple(dir, moveStrafeBulletSpeed.RandomResult());
	}

	public void UniformStrafeShoot(Vector3 aimDir, Vector3 aimPoint)
	{
		float x = Mathf.Max(1f, Tool2D.IgnoreZDistance(aimPoint, FlameThrowerStartPoint));
		float num = Mathf.Atan2(uniformStrafeOffsetRange / 2f, x) * 57.29578f * 2f;
		float num2 = num / (float)(uniformStrafeBulletAmount1 - 1);
		for (int i = 0; i < uniformStrafeBulletAmount1; i++)
		{
			Vector3 dir = Tool2D.GetDir(aimDir, (0f - num) / 2f + num2 * (float)i);
			ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss51_Bullet", FlameThrowerStartPoint).GetComponent<Boss51Bullet>().InitializeSimple(dir, uniformStrafeBulletSpeed1);
		}
		for (int j = 0; j < uniformStrafeBulletAmount2; j++)
		{
			Vector3 dir2 = Tool2D.GetDir(aimDir, (num2 * (float)(uniformStrafeBulletAmount1 - uniformStrafeBulletAmount2) - num) / 2f + num2 * (float)j);
			ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss51_Bullet", FlameThrowerStartPoint).GetComponent<Boss51Bullet>().InitializeSimple(dir2, uniformStrafeBulletSpeed2);
		}
	}

	protected override void BossDeadStay()
	{
		state = MonsterState.Dead;
		walkFacing.enabled = false;
		base.Rigid.isKinematic = true;
		SyncDotsRigidKindmatic();
		base.CC_Self.enabled = false;
		SetDotsCCEnable(isOpen: false);
		UnitProperty_Dots componentData = GetComponentData<UnitProperty_Dots>();
		componentData.BossDeadStay();
		SetComponentData(componentData);
		GetComponent<BossDeadCreateEffect>().CreateEffect();
		if (warningArea != null)
		{
			ObjPoolMgr.Inst.RecycleGO(warningArea.gameObject);
		}
		dashWarningLine.enabled = false;
		AS_FlameThrower.Stop();
		AS_Lava.Stop();
		dashParticle.Stop();
		strafeParticle.Stop();
		flameThrowerParticle.Stop();
	}

	public void OnCollisionEnter_Dots(StatefulCollisionEvent collision)
	{
		if ((state == MonsterState.Dash || state == MonsterState.TrackingDash) && UnitDotsSyncSystem.GetLayer(collision.GetOtherEntity(myPpt.myEntity)) == 65536 && state == MonsterState.Dash)
		{
			stateExistTime = 9f;
		}
	}

	public void OnCollisionExit_Dots(StatefulCollisionEvent collision)
	{
	}

	public void OnCollisionStay_Dots(StatefulCollisionEvent collision)
	{
	}

	public override void AnimaAction(string animaName)
	{
		switch (animaName)
		{
		case "ChangeStageFinish":
			state = MonsterState.Move;
			break;
		case "JumpPrepareFinish":
			state = MonsterState.Jump;
			break;
		case "JumpAfterFinish":
			state = MonsterState.Move;
			break;
		case "DashPrepareParticle":
			dashPrepareParticle.Play();
			SEMgr.Inst.boss51FlameThrowerStart.PlaySE();
			break;
		case "DashPrepareFinish":
			if (state == MonsterState.DashCharge)
			{
				state = MonsterState.DashWarningLine;
			}
			else if (state == MonsterState.TrackingDashCharge)
			{
				state = MonsterState.TrackingDashWarningLine;
			}
			break;
		case "DashAimFinish":
			if (state == MonsterState.DashWarningLine)
			{
				state = MonsterState.Dash;
			}
			else if (state == MonsterState.TrackingDashWarningLine)
			{
				state = MonsterState.TrackingDash;
			}
			break;
		case "TrackingDashHitWallFinish":
			if (state == MonsterState.TrackingDashHitWall)
			{
				resumeTrackingDash = true;
				state = MonsterState.TrackingDash;
			}
			break;
		case "StrafePrepareFinish":
			state = MonsterState.Strafe;
			break;
		case "StrafeFinish":
			state = MonsterState.Move;
			break;
		case "MoveStrafePrepareFinish":
			if (state == MonsterState.MoveStrafeCharge)
			{
				state = MonsterState.MoveStrafe;
			}
			else if (state == MonsterState.UniformStrafeCharge)
			{
				state = MonsterState.UniformStrafe;
			}
			break;
		case "CannonPrepareFinish":
			state = MonsterState.Cannon;
			break;
		case "LineAttackFinish":
			state = MonsterState.LineAttack;
			break;
		case "SplitFireFinish":
			state = MonsterState.SplitFire;
			break;
		}
	}
}
You are not using the latest version of the tool, please update.
Latest version is '11.3.0.10298' (yours is '9.0.0.7889')

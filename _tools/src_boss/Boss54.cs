using System.Collections.Generic;
using UnityEngine;

public class Boss54 : UnitBase
{
	public enum MonsterState
	{
		BornIdle,
		Split,
		Idle,
		RandomMove,
		Directional,
		LaserCharge,
		RotateLaserCharge,
		Laser,
		LaserAfter,
		TrackBullet,
		StrafeBulletBefore,
		StrafeBullet,
		StrafeBulletAfter,
		Teleport,
		TeleportAfter,
		Dead
	}

	public enum BossSize
	{
		Large,
		Medium,
		Small,
		ExtraSmall
	}

	public BossSize bossSize;

	[Header("分裂")]
	public float splitKnockbackForce;

	public Vector3 splitKnockbackDirection;

	public bool splitWait;

	private bool forceDead;

	[Header("状态")]
	public MonsterState _state;

	private bool stateQuit;

	private bool changedState;

	private float stateExistTime;

	public StateVariableMgr varMgr = new StateVariableMgr();

	[Header("行动")]
	public VariableFloat IdleTime;

	public VariableFloat randomMoveRadius;

	public VariableFloat attackCD;

	public VariableFloat keepTargetDistance;

	public float keepTargetAngleRange;

	public float keepBoss54Distance;

	public float moveToPlayerChance;

	public float DirectionalChance;

	public float LaserChance;

	public float RotateLaserChance;

	public float TrackChance;

	public float StrafeBulletChance;

	private float attackCDTimer;

	private bool escapingCorner;

	[Header("测试")]
	public bool isTestingSingleSkill;

	public MonsterState testSingleSkill;

	[Header("传送")]
	public Transform tsf_Model;

	public VariableFloat teleportKeepDistance;

	public float normalSkillTeleportChance;

	public float teleportAngleRange;

	[Header("多向攻击")]
	public List<int> directionalBulletCountList;

	public List<int> directionalBulletLayerCountList;

	public int directionalBulletPolygonSideCount;

	public float directionalBulletSpeedDecrease;

	public float directionalBulletSpeed;

	[Header("追踪攻击")]
	public List<int> trackBulletCountList;

	public float trackBulletDuration;

	public ParticleSystem bulletParticle;

	[Header("激光攻击")]
	public List<int> laserCountList;

	public List<int> laserRotateCountList;

	public List<int> laserDecorationCountList;

	public float laserPredictTime;

	public float laserOffsetRange;

	public float laserAfterAttackCDRecover;

	public ShockParam laserShockParam;

	private List<Boss54_Line> lasers = new List<Boss54_Line>();

	[Header("扫射子弹攻击")]
	public List<int> strifeBulletDirectionCountList;

	public float strifeBulletInterval;

	public float strifeBulletRotateSpeed;

	public List<float> strifeBulletSpeedList;

	public bool strifeBulletDouble;

	public static Boss54 Inst;

	private Vector3 roomCenterPoint;

	private float roomWidth;

	private float roomHeight;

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
		}
	}

	public int directionalBulletCount => directionalBulletCountList[(int)bossSize];

	public int directionalBulletLayerCount => directionalBulletLayerCountList[(int)bossSize];

	public int trackBulletCount => trackBulletCountList[(int)bossSize];

	public int laserCount => laserCountList[(int)bossSize];

	public int laserRotateCount => laserRotateCountList[(int)bossSize];

	public int laserDecorationCount => laserDecorationCountList[(int)bossSize];

	public bool isRotateLaser { get; private set; }

	public int strifeBulletDirectionCount => strifeBulletDirectionCountList[(int)bossSize];

	public float strifeBulletSpeed => strifeBulletSpeedList[(int)bossSize];

	public override void EveryInitialCallback()
	{
		forceDead = false;
		escapingCorner = false;
		isRotateLaser = false;
		roomCenterPoint = LevelMgr.Inst.CurrentRoomCtrller.CenterPoint;
		roomWidth = LevelMgr.Inst.CurrentRoomCtrller.roomCfg.theme8Width;
		roomHeight = LevelMgr.Inst.CurrentRoomCtrller.roomCfg.theme8Height;
		Inst = this;
		state = (Boss54_Spawner.Inst.isSummoningSplit ? MonsterState.Split : MonsterState.BornIdle);
		base.Rigid.isKinematic = false;
		SyncDotsRigidKindmatic();
		base.Anima.Play((state == MonsterState.Split) ? "Split" : "Born");
		base.Anima.Update(0f);
		SetFlip(0f - ToPointDir(Inst.transform.position).x);
		if (state == MonsterState.Split)
		{
			base.CC_Self.enabled = false;
			SetDotsCCEnable(isOpen: false);
			UnitProperty_Dots componentData = GetComponentData<UnitProperty_Dots>();
			componentData.CanTouch = false;
			componentData.CanBeTarget = false;
			componentData.InvincibleRegister();
			SetComponentData(componentData);
		}
		attackCD.RandomResult();
		attackCDTimer = attackCD.result / 2f;
	}

	private Vector3 GetRandomMovePoint()
	{
		escapingCorner = false;
		GetNearestTargetPlayerFirst();
		if (base.HaveTarget && ToTargetDistance() < keepTargetDistance.value1)
		{
			randomMoveRadius.RandomResult();
			Vector3 navMeshPointIngoreZ = Tool2D.GetNavMeshPointIngoreZ(base.transform.position, randomMoveRadius, -ToTargetDir(), keepTargetAngleRange);
			if (ToPointDistance(navMeshPointIngoreZ) < randomMoveRadius.value1)
			{
				escapingCorner = true;
				return Tool2D.GetNavMeshPointIngoreZ(base.transform.position, keepTargetDistance.RandomResult(), ToTargetDir(), keepTargetAngleRange);
			}
			return navMeshPointIngoreZ;
		}
		Boss54 boss = null;
		float magnitude = keepBoss54Distance;
		for (int i = 0; i < Boss54_Spawner.Inst.boss54List.Count; i++)
		{
			Boss54 boss2 = Boss54_Spawner.Inst.boss54List[i];
			if (!(boss2 == this) && !boss2.myPpt.AlreadyDead)
			{
				Vector3 vector = base.transform.position - boss2.transform.position;
				if (vector.magnitude < magnitude)
				{
					boss = boss2;
					magnitude = vector.magnitude;
				}
			}
		}
		if (boss != null)
		{
			randomMoveRadius.RandomResult();
			return Tool2D.GetNavMeshPointIngoreZ(base.transform.position + (base.transform.position - boss.transform.position).normalized * randomMoveRadius.result);
		}
		if (base.HaveTarget && Random.value < moveToPlayerChance)
		{
			if (ToTargetDistance() > keepTargetDistance.value2)
			{
				return Tool2D.GetNavMeshPointIngoreZ(base.transform.position, randomMoveRadius, ToTargetDir(), 20f);
			}
			return Tool2D.GetNavMeshPointIngoreZ(base.TargetPoint, keepTargetDistance, -ToTargetDir(), 20f);
		}
		randomMoveRadius.RandomResult();
		return Tool2D.GetNavMeshPointIngoreZ(base.transform.position, randomMoveRadius);
	}

	protected override void SetFlip(float motionX)
	{
		if (Mathf.Abs(motionX) > 0.01f)
		{
			Vector3 localScale = tsf_Model.localScale;
			localScale.x = Mathf.Abs(localScale.x) * (float)((!(motionX < 0f)) ? 1 : (-1));
			tsf_Model.localScale = localScale;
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
				base.Anima.Play("Idle");
				GetNearestTargetPlayerFirst();
			}
			if (stateExistTime > 1.5f)
			{
				state = MonsterState.RandomMove;
			}
			break;
		case MonsterState.Split:
			if (changedState)
			{
				base.Anima.Play("Split");
				GetNearestTargetPlayerFirst();
				UnitProperty_Dots componentData = GetComponentData<UnitProperty_Dots>();
				componentData.TakeKnockbackStable(splitKnockbackDirection * splitKnockbackForce);
				SetComponentData(componentData);
				SetFlip(0f - splitKnockbackDirection.x);
			}
			SetMove(Vector3.zero, isFlip: false);
			break;
		case MonsterState.RandomMove:
			if (changedState)
			{
				base.Anima.Play("Move");
				if (!escapingCorner)
				{
					GetNavInfo(GetRandomMovePoint());
				}
			}
			checkTargetIntervalTimer += Time.deltaTime;
			if (checkTargetIntervalTimer > 1f)
			{
				GetNearestTargetPlayerFirst();
			}
			if (navInfo.allCornerArrived)
			{
				stateExistTime = 0f;
				GetNavInfo(GetRandomMovePoint());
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
			}
			TryAttack();
			SetMove(Vector3.zero, isFlip: false);
			break;
		case MonsterState.Directional:
			if (changedState)
			{
				base.Anima.Play("Directional");
			}
			SetMove(Vector3.zero, isFlip: false);
			break;
		case MonsterState.LaserCharge:
			if (changedState)
			{
				base.Anima.Play("LaserCharge");
				isRotateLaser = false;
			}
			SetMove(Vector3.zero, isFlip: false);
			SetFlip(ToPointDir(PlayerMgr.Inst.PlayerPoint).x);
			break;
		case MonsterState.RotateLaserCharge:
			if (changedState)
			{
				base.Anima.Play("RotateLaserCharge");
				isRotateLaser = true;
			}
			SetMove(Vector3.zero, isFlip: false);
			SetFlip(ToPointDir(PlayerMgr.Inst.PlayerPoint).x);
			break;
		case MonsterState.Laser:
			if (changedState)
			{
				base.Anima.Play("Laser");
				for (int i = 0; i < lasers.Count; i++)
				{
					lasers[i].SetWarningFinish();
				}
				SetFlip(ToPointDir(PlayerMgr.Inst.PlayerPoint).x);
				CamController.Inst.SetShock(laserShockParam);
			}
			SetMove(Vector3.zero, isFlip: false);
			break;
		case MonsterState.LaserAfter:
			if (changedState)
			{
				base.Anima.Play("LaserAfter");
			}
			SetMove(Vector3.zero, isFlip: false);
			break;
		case MonsterState.TrackBullet:
		{
			ref float reference5 = ref varMgr.RegFloat(0);
			ref int reference6 = ref varMgr.RegInt(0);
			ref bool reference7 = ref varMgr.RegBool(0);
			if (changedState)
			{
				base.Anima.Play("Track");
				SetFlip(ToPointDir(PlayerMgr.Inst.PlayerPoint).x);
				reference5 = 0f;
				reference6 = 0;
				reference7 = false;
			}
			if (reference7)
			{
				reference5 += Time.deltaTime;
				float num2 = trackBulletDuration / (float)trackBulletCount;
				int num3 = 0;
				while (reference5 >= num2 && reference6 < trackBulletCount && num3 < 3)
				{
					num3++;
					reference5 -= num2;
					reference6++;
					SEMgr.Inst.boss54Straight.PlaySE();
					bulletParticle.Play();
					Boss54Bullet component = ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss54_TrackBullet", base.transform.position).GetComponent<Boss54Bullet>();
					Vector3 oldDir = Tool2D.IgnoreZV2ToV1Normal(PlayerMgr.Inst.PlayerPoint, base.transform.position);
					float degree = Random.Range(30f, 180f) * (float)((reference6 % 2 == 0) ? 1 : (-1));
					component.Initialize(Tool2D.GetDir(oldDir, degree).normalized, component.speed, myPpt.myEntity, bossSize);
				}
			}
			SetMove(Vector3.zero, isFlip: false);
			break;
		}
		case MonsterState.StrafeBulletBefore:
			if (changedState)
			{
				base.Anima.Play("ContinualCharge");
			}
			SetMove(Vector3.zero, isFlip: false);
			break;
		case MonsterState.StrafeBullet:
		{
			ref float reference = ref varMgr.RegFloat(0);
			ref float reference2 = ref varMgr.RegFloat(1);
			ref float reference3 = ref varMgr.RegFloat(2);
			ref float reference4 = ref varMgr.RegFloat(3);
			if (changedState)
			{
				base.Anima.Play("Continual");
				reference = 0f;
				reference2 = Random.Range(0f, 360f);
				reference4 = Random.Range(0f, 360f);
				reference3 = ((!(Random.value < 0.5f)) ? 1 : (-1));
			}
			if (Boss54_Spawner.Inst.actTime <= 0f)
			{
				state = MonsterState.StrafeBulletAfter;
				break;
			}
			reference += Time.deltaTime;
			reference2 += reference3 * strifeBulletRotateSpeed * Time.deltaTime;
			int num = 0;
			while (reference >= strifeBulletInterval && num < 3)
			{
				num++;
				reference -= strifeBulletInterval;
				StrafeBulletAttack(reference2, reference4);
			}
			SetMove(Vector3.zero, isFlip: false);
			break;
		}
		case MonsterState.StrafeBulletAfter:
			if (changedState)
			{
				base.Anima.Play("ContinualAfter");
			}
			SetMove(Vector3.zero, isFlip: false);
			break;
		case MonsterState.Teleport:
			if (changedState)
			{
				base.Anima.Play("Teleport");
			}
			SetMove(Vector3.zero, isFlip: false);
			break;
		case MonsterState.Dead:
			if (changedState)
			{
				base.Anima.Play("Dead");
			}
			SetMove(Vector3.zero, isFlip: false);
			break;
		case MonsterState.TeleportAfter:
			break;
		}
	}

	private void TryAttack()
	{
		if (splitWait)
		{
			Boss54 boss = null;
			for (int i = 0; i < Boss54_Spawner.Inst.boss54List.Count; i++)
			{
				Boss54 boss2 = Boss54_Spawner.Inst.boss54List[i];
				if (boss2 != this && !boss2.splitWait)
				{
					boss = boss2;
					break;
				}
			}
			if (boss == null)
			{
				splitWait = false;
			}
			else
			{
				if (boss.state != MonsterState.RandomMove)
				{
					return;
				}
				attackCDTimer = boss.attackCDTimer;
				splitWait = false;
			}
		}
		if (!(Boss54_Spawner.Inst.actTime <= 0f))
		{
			attackCDTimer += Time.deltaTime;
			if (attackCDTimer > attackCD.result)
			{
				attackCDTimer = 0f;
				attackCD.RandomResult();
				state = (isTestingSingleSkill ? testSingleSkill : Boss54_Spawner.Inst.skill);
			}
		}
	}

	public void SetAttackCDTimer()
	{
		attackCDTimer = 0f;
	}

	public void LaserFinish()
	{
		if (!myPpt.AlreadyDead && state == MonsterState.Laser)
		{
			attackCDTimer += laserAfterAttackCDRecover;
			state = MonsterState.LaserAfter;
		}
	}

	private void DirectionalAttack()
	{
		bulletParticle.Play();
		float num = 360f / (float)directionalBulletPolygonSideCount;
		for (int i = 0; i < directionalBulletLayerCount; i++)
		{
			for (int j = 0; j < directionalBulletCount; j++)
			{
				float num2 = ((float)j + (float)i * 0.5f) / (float)directionalBulletCount * (float)directionalBulletPolygonSideCount;
				int num3 = Mathf.FloorToInt(num2);
				float t = num2 - (float)num3;
				Vector3 dir = Tool2D.GetDir(num * (float)num3);
				Vector3 dir2 = Tool2D.GetDir(num * (float)(num3 + 1));
				float num4 = directionalBulletSpeed - directionalBulletSpeedDecrease * (float)i;
				Vector3 direction = Vector3.Lerp(dir, dir2, t) * num4;
				ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss54_Bullet", base.transform.position).GetComponent<Boss54Bullet>().Initialize(direction, direction.magnitude, myPpt.myEntity, bossSize);
			}
		}
	}

	private void StrafeBulletAttack(float startAngle, float reverseOffset)
	{
		SEMgr.Inst.boss54Straight.PlaySE();
		bulletParticle.Play();
		float num = 360f / (float)strifeBulletDirectionCount;
		for (int i = 0; i < strifeBulletDirectionCount; i++)
		{
			float num2 = startAngle + num * (float)i;
			ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss54_Bullet", base.transform.position).GetComponent<Boss54Bullet>().Initialize(Tool2D.GetDir(num2), strifeBulletSpeed, myPpt.myEntity, bossSize);
			if (strifeBulletDouble)
			{
				ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss54_Bullet", base.transform.position).GetComponent<Boss54Bullet>().Initialize(Tool2D.GetDir(0f - num2 + reverseOffset), strifeBulletSpeed, myPpt.myEntity, bossSize);
			}
		}
	}

	private void CreateLaser()
	{
		lasers.Clear();
		Vector3 vector = Tool2D.IgnoreZV2ToV1(PlayerMgr.Inst.PlayerPointIgnoreZ + PlayerMgr.Inst.PlayerCtrller.CurrentMotion * laserPredictTime, base.transform.position);
		float num = Mathf.Atan2(laserOffsetRange / 2f, vector.magnitude) * 57.29578f * 2f;
		int num2 = (isRotateLaser ? laserRotateCount : laserCount);
		float num3 = num / (float)num2;
		float startRotateAngle = 0f;
		float aimAngleSign = 0f;
		float num4 = (isRotateLaser ? Random.Range(0f, 360f) : 0f);
		for (int i = 0; i < num2; i++)
		{
			Boss54_Line component = ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss54_Line", base.transform.position).GetComponent<Boss54_Line>();
			if (isRotateLaser)
			{
				if (i == 0)
				{
					component.startRotateAngle.RandomResult();
					startRotateAngle = component.startRotateAngle.result;
					aimAngleSign = Boss54_Spawner.Inst.laserAllDirectionRotateSign;
				}
				Vector3 dir = Tool2D.GetDir(num4 + 360f / (float)num2 * (float)i);
				component.Initialize(this, dir, bossSize, startRotateAngle, aimAngleSign);
			}
			else
			{
				Vector3 dir2 = Tool2D.GetDir(vector.normalized, num3 * ((float)(-num2) / 2f + (float)i + Random.value * 2f - 1f));
				component.Initialize(this, dir2, bossSize);
			}
			lasers.Add(component);
		}
		if (!isRotateLaser)
		{
			for (int j = 0; j < laserDecorationCount; j++)
			{
				Boss54_Line component2 = ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss54_Line", base.transform.position).GetComponent<Boss54_Line>();
				float num5 = 360f - num;
				Vector3 dir3 = Tool2D.GetDir(vector.normalized, num / 2f + num5 / (float)laserDecorationCount * ((float)j + Random.value));
				component2.Initialize(this, dir3, bossSize);
				lasers.Add(component2);
			}
		}
	}

	protected override void BossDeadStay()
	{
		Boss54_Spawner.Inst.Boss54Die(this);
		base.deadStayed = true;
		state = MonsterState.Dead;
		base.Rigid.isKinematic = true;
		SyncDotsRigidKindmatic();
		base.CC_Self.enabled = false;
		SetDotsCCEnable(isOpen: false);
		UnitProperty_Dots componentData = GetComponentData<UnitProperty_Dots>();
		componentData.BossDeadStay();
		SetComponentData(componentData);
		GetComponent<BossDeadCreateEffect>().CreateEffect();
	}

	public override void BeforeTakeDamage_Dots(ref TakeDamageInfo_Dots info)
	{
	}

	public override void AfterTakeDamage_Dots(ref TakeDamageInfo_Dots info)
	{
		if (!forceDead && !info.immuneDamage)
		{
			Boss54_Spawner.Inst.TakeBoss54Damage(info.realDamage);
		}
	}

	public override void BeforeAnnouncedDeath_Dots(ref TakeDamageInfo_Dots info)
	{
		if (!forceDead && !Boss54_Spawner.Inst.myPpt.AlreadyDead)
		{
			info.stopAnnouncedDeath = true;
			UnitProperty_Dots componentData = GetComponentData<UnitProperty_Dots>();
			componentData.unitCfg.currentHP = componentData.unitCfg.maxHP;
			SetComponentData(componentData);
			Boss54_Spawner.Inst.TakeBoss54Damage(info.realDamage);
		}
		else
		{
			base.BeforeAnnouncedDeath_Dots(ref info);
		}
	}

	public void ForceDead()
	{
		forceDead = true;
		UnitProperty_Dots componentData = GetComponentData<UnitProperty_Dots>();
		componentData.InvincibleUnregister();
		SetComponentData(componentData);
		TakeDamageInfo_Dots info = TakeDamageInfo_Dots.NewInfo(myPpt.myEntity);
		info.damage = GameConst.DmgLimited;
		info.ignoreFloatText = true;
		UnitDotsSyncSystem.AddTakeDamageRequest(myPpt.myEntity, info);
	}

	public override void AnimaAction(string animaName)
	{
		if (base.deadStayed)
		{
			return;
		}
		switch (animaName)
		{
		case "Attack":
			break;
		case "ContinualChargeFinish":
			if (state == MonsterState.StrafeBulletBefore)
			{
				state = MonsterState.StrafeBullet;
			}
			break;
		case "BornEffect":
			bulletParticle.Play();
			break;
		case "BornFinish":
		{
			base.CC_Self.enabled = true;
			SetDotsCCEnable(isOpen: true);
			UnitProperty_Dots componentData = GetComponentData<UnitProperty_Dots>();
			componentData.CanTouch = true;
			componentData.CanBeTarget = true;
			componentData.InvincibleUnregister();
			SetComponentData(componentData);
			state = MonsterState.RandomMove;
			break;
		}
		case "SplitFinish":
		{
			base.CC_Self.enabled = true;
			SetDotsCCEnable(isOpen: true);
			UnitProperty_Dots componentData = GetComponentData<UnitProperty_Dots>();
			componentData.CanTouch = true;
			componentData.CanBeTarget = true;
			componentData.InvincibleUnregister();
			SetComponentData(componentData);
			state = MonsterState.RandomMove;
			break;
		}
		case "AttackFinish":
			state = MonsterState.RandomMove;
			break;
		case "Directional":
			DirectionalAttack();
			break;
		case "DirectionalSE":
			SEMgr.Inst.boss54Directional.PlaySE();
			break;
		case "CreateLaser":
			CreateLaser();
			break;
		case "LaserChargeFinish":
			state = MonsterState.Laser;
			break;
		case "LaserFinish":
			LaserFinish();
			break;
		case "ShootTrackBullet":
			varMgr.RegBool(0) = true;
			break;
		case "StrafeBulletBeforeFinish":
			state = MonsterState.StrafeBullet;
			break;
		case "Teleport":
		{
			SEMgr.Inst.monster51_Teleport.PlaySE();
			GetNearestTargetPlayerFirst();
			Vector3 startPoint = roomCenterPoint + new Vector3((Random.value - 0.5f) * roomWidth, (Random.value - 0.5f) * roomHeight, 0f);
			if (base.HaveTarget)
			{
				startPoint = Tool2D.GetNavMeshPointIngoreZ(base.TargetPoint, teleportKeepDistance, ToTargetDir(), teleportAngleRange);
			}
			startPoint = Tool2D.GetNavMeshPointIngoreZ(startPoint);
			for (int i = 0; i < 2; i++)
			{
				ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss54_Teleport", (i == 0) ? base.transform.position : startPoint, 3f);
			}
			base.transform.position = startPoint;
			SyncDotsPosition();
			break;
		}
		case "TeleportFinish":
			attackCDTimer = attackCD.result;
			state = MonsterState.RandomMove;
			break;
		}
	}
}
You are not using the latest version of the tool, please update.
Latest version is '11.3.0.10298' (yours is '9.0.0.7889')

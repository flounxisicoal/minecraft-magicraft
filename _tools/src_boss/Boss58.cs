using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

public class Boss58 : UnitBase
{
	public enum MonsterState
	{
		BornIdle,
		Idle,
		SelectSkill,
		Dead,
		MeteorFanBarrageTest,
		AfterMeteorFanBarrageTest,
		PreOrbitMeteorEllipses,
		OrbitMeteorEllipses,
		AfterOrbitMeteorEllipses,
		PreCrossLaserDash,
		CrossLaserDash,
		AfterCrossLaserDash
	}

	public enum SkillType
	{
		None,
		MeteorFanBarrageTest,
		OrbitMeteorEllipses,
		CrossLaserDash
	}

	public enum MoveState
	{
		Disabled,
		KeepDistance
	}

	[Serializable]
	public class SkillItem
	{
		public SkillType skill;

		[Tooltip("勾选后，该技能只会在 Boss 进入二阶段后参与技能池。")]
		public bool secondStageOnly;

		[FormerlySerializedAs("weight")]
		[Tooltip("每轮技能中使用该技能的次数；0 表示不参与技能池。")]
		[Min(0f)]
		public int usesPerRound = 1;
	}

	private struct PendingCrossLaser
	{
		public Boss58_DiamondCrossLaser laser;

		public float chargeAtTime;
	}

	public static Boss58 Inst;

	[Header("状态")]
	public MonsterState _state;

	public StateVariableMgr varMgr = new StateVariableMgr();

	private bool stateQuit;

	private bool changedState;

	private float stateExistTime;

	[Header("基础行为")]
	public VariableFloat idleTime = new VariableFloat(VariableType.Fixed, 1f, 1f);

	[Header("移动状态")]
	public MoveState _moveState;

	public VariableFloat keepDistanceRange = new VariableFloat(VariableType.Random, 7f, 10f);

	public VariableFloat keepDistanceAngleRange = new VariableFloat(VariableType.Random, 20f, 30f);

	public VariableFloat keepDistanceTime = new VariableFloat(VariableType.Random, 0f, 0.5f);

	private bool moveStateQuit;

	private bool changedMoveState;

	private float movePointTimer;

	[Header("技能调度")]
	public VariableFloat skillInterval = new VariableFloat(VariableType.Fixed, 1f, 1f);

	public SkillItem[] skillPoolItems = Array.Empty<SkillItem>();

	public bool isTestingSkill;

	public SkillType testingSkill;

	private int lastSkillIndex = -1;

	private int[] remainingSkillUses;

	private SkillType nextSkill;

	private bool hasNextSkill;

	private float selectSkillWaitTime;

	[Range(0f, 1f)]
	[Header("二阶段")]
	public float secondStageHpRatio = 0.5f;

	public bool secondStageOverride;

	[SerializeField]
	private bool inSecondStage;

	[Header("陨石扇形弹幕测试")]
	public string meteorFanMeteorPrefabName = "EF_Boss58_Meteorite";

	[Tooltip("每波只创建一次；目前默认借用 Boss6 的陨石开火特效，制作 Boss58 特效后在此替换资源名。")]
	public string meteorFanFireEffectPrefabName = "EF_Boss6_MeteorShoot";

	[Min(0.01f)]
	public float meteorFanFireEffectRecycleTime = 2f;

	[Min(1f)]
	public int meteorFanWaveCount = 4;

	[Min(1f)]
	public int meteorFanMeteorCount = 7;

	[Range(0f, 360f)]
	public float meteorFanSpreadAngle = 60f;

	[Min(0f)]
	public float meteorFanFirstWaveDelay = 0.4f;

	[Min(0.01f)]
	public float meteorFanWaveInterval = 0.8f;

	[Min(0f)]
	public float meteorFanAfterTime = 0.7f;

	private int meteorFanFiredWaves;

	private float meteorFanWaveTimer;

	[Header("环绕陨石 - 数量与轨道")]
	public string orbitMeteorPrefabName = "EF_Boss58_OrbitMeteorite";

	[Min(1f)]
	public int orbitEllipseCount = 2;

	[Min(1f)]
	public int orbitMeteorsPerEllipse = 6;

	[Min(0.01f)]
	public float orbitMajorRadius = 4f;

	[Min(0.01f)]
	public float orbitMajorExpandTime = 1.2f;

	[Min(0f)]
	public float orbitMinorRadiusMax = 2f;

	[Min(0.01f)]
	public float orbitMinorHalfCycleTime = 1.2f;

	[Header("环绕陨石 - 运动与释放")]
	[Range(0f, 1f)]
	public float orbitAdvanceSpeedRatio = 0.3f;

	public float orbitMeteorRevolutionSpeed = 180f;

	public float orbitAxisRotationSpeed = 35f;

	[Min(0f)]
	public float orbitDuration = 5f;

	[Min(0.01f)]
	public float orbitDecelerationTime = 1.2f;

	[Min(0f)]
	public float orbitReleaseSpeed = 10f;

	[Min(0f)]
	public float orbitReleaseWaveInterval = 0.35f;

	[Min(0f)]
	public float orbitMeteorAfterTime = 0.7f;

	private readonly List<Boss58_OrbitMeteor> orbitMeteors = new List<Boss58_OrbitMeteor>();

	private int activeOrbitEllipseCount;

	private int activeOrbitMeteorsPerEllipse;

	private float orbitPhaseDegrees;

	private float orbitAxisDegrees;

	private float orbitMinorElapsedTime;

	private float orbitRotationDirection;

	private Vector3 orbitAdvanceDirection;

	private int orbitReleasedEllipseCount;

	[Header("十字激光冲撞 - 移动")]
	[Min(0f)]
	public float crossLaserDashPreTime = 0.4f;

	[Min(0.01f)]
	public float crossLaserDashTime = 0.9f;

	[Min(0.01f)]
	public float crossLaserDashAccelerationTime = 0.35f;

	[Min(0f)]
	public float crossLaserDashMaxSpeedRatio = 2f;

	[Min(0f)]
	public float crossLaserDashAfterTime = 0.6f;

	[Header("十字激光冲撞 - 沿途释放")]
	public string crossLaserPrefabName = "EF_Boss58_DiamondCrossLaser";

	[Min(0.01f)]
	public float crossLaserDropSpacing = 1.5f;

	[Min(0f)]
	public float crossLaserChargeDelay = 0.5f;

	[Tooltip("十字激光主轴相对冲撞方向的偏角，默认 45°。")]
	public float crossLaserAxisAngle = 45f;

	private readonly List<PendingCrossLaser> pendingCrossLasers = new List<PendingCrossLaser>();

	private Vector3 crossLaserDashDirection;

	private Vector3 crossLaserLastPosition;

	private float crossLaserDistanceSinceDrop;

	private int crossLaserDropSlotIndex;

	public MonsterState state
	{
		get
		{
			return _state;
		}
		private set
		{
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
		private set
		{
			moveStateQuit = true;
			_moveState = value;
		}
	}

	public bool InSecondStage => inSecondStage;

	private void ShootStraightMeteor(Vector3 shootPosition, Vector3 direction)
	{
		ObjPoolMgr.Inst.GetGO("Prefabs/EF/" + meteorFanMeteorPrefabName, shootPosition).GetComponent<Boss58_StraightMeteor>().Initialize(shootPosition, direction, myPpt.myEntity);
	}

	private void ShootMeteorFanWave()
	{
		Vector3 vector = Tool2D.IgnoreZPoint(base.transform.position);
		Vector3 vector2 = ToTargetDir();
		if (vector2.sqrMagnitude <= 0.0001f)
		{
			vector2 = Vector3.right;
		}
		ObjPoolMgr.Inst.GetGO("Prefabs/EF/" + meteorFanFireEffectPrefabName, vector, meteorFanFireEffectRecycleTime);
		int num = Mathf.Max(1, meteorFanMeteorCount);
		float num2 = meteorFanSpreadAngle * 0.5f;
		for (int i = 0; i < num; i++)
		{
			Vector3 direction = Quaternion.AngleAxis((num == 1) ? 0f : Mathf.Lerp(0f - num2, num2, (float)i / ((float)num - 1f)), Vector3.forward) * vector2;
			ShootStraightMeteor(vector, direction);
		}
	}

	private Boss58_OrbitMeteor CreateOrbitMeteor(Vector3 position)
	{
		Boss58_OrbitMeteor component = ObjPoolMgr.Inst.GetGO("Prefabs/EF/" + orbitMeteorPrefabName, position).GetComponent<Boss58_OrbitMeteor>();
		component.InitializeOrbit(position, myPpt.myEntity);
		return component;
	}

	private void UpdateOrbitMeteorPositions(float majorRadius, float minorRadius, float staggerProgress)
	{
		Vector3 vector = Tool2D.IgnoreZPoint(base.transform.position);
		float num = 180f / (float)activeOrbitEllipseCount;
		float num2 = 360f / (float)activeOrbitMeteorsPerEllipse;
		for (int i = 0; i < orbitMeteors.Count; i++)
		{
			int num3 = i / activeOrbitMeteorsPerEllipse;
			int num4 = i % activeOrbitMeteorsPerEllipse;
			float num5 = (float)num3 * num2 / (float)activeOrbitEllipseCount;
			float num6 = (float)num3 * num;
			float num7 = Mathf.Repeat(num5 - num6 + num2 * 0.5f, num2) - num2 * 0.5f;
			float f = (orbitPhaseDegrees + ((float)num4 + 1f / 3f) * num2 + num7 * staggerProgress) * (MathF.PI / 180f);
			Vector3 vector2 = new Vector3(Mathf.Cos(f) * majorRadius, Mathf.Sin(f) * minorRadius, 0f);
			Quaternion quaternion = Quaternion.AngleAxis(orbitAxisDegrees + (float)num3 * num, Vector3.forward);
			orbitMeteors[i].SetOrbitPosition(vector + quaternion * vector2);
		}
	}

	private void RecycleControlledOrbitMeteors()
	{
		for (int i = 0; i < orbitMeteors.Count; i++)
		{
			orbitMeteors[i].Recycle();
		}
		orbitMeteors.Clear();
	}

	private Boss58_DiamondCrossLaser CreateCrossLaser(Vector3 position)
	{
		Boss58_DiamondCrossLaser component = ObjPoolMgr.Inst.GetGO("Prefabs/EF/" + crossLaserPrefabName, position).GetComponent<Boss58_DiamondCrossLaser>();
		Vector3 crossAxisDirection = Quaternion.AngleAxis(crossLaserAxisAngle, Vector3.forward) * crossLaserDashDirection;
		component.Initialize(position, position, crossAxisDirection, myPpt.myEntity);
		return component;
	}

	private void StartDueCrossLasers()
	{
		for (int num = pendingCrossLasers.Count - 1; num >= 0; num--)
		{
			PendingCrossLaser pendingCrossLaser = pendingCrossLasers[num];
			if (!pendingCrossLaser.laser.gameObject.activeInHierarchy)
			{
				pendingCrossLasers.RemoveAt(num);
			}
			else if (!(Time.time < pendingCrossLaser.chargeAtTime) && pendingCrossLaser.laser.HasArrived)
			{
				pendingCrossLaser.laser.BeginCharge();
				pendingCrossLasers.RemoveAt(num);
			}
		}
	}

	private void RecyclePendingCrossLasers()
	{
		for (int i = 0; i < pendingCrossLasers.Count; i++)
		{
			pendingCrossLasers[i].laser.Recycle();
		}
		pendingCrossLasers.Clear();
	}

	private void EnterNextSkill()
	{
		if (!inSecondStage && (secondStageOverride || base.CurrentHPRatio <= secondStageHpRatio))
		{
			EnterSecondStage();
		}
		state = MonsterState.SelectSkill;
	}

	private void EnterSecondStage()
	{
		inSecondStage = true;
		lastSkillIndex = -1;
		remainingSkillUses = null;
		hasNextSkill = false;
		selectSkillWaitTime = 0f;
	}

	private void PrepareNextSkill()
	{
		hasNextSkill = false;
		selectSkillWaitTime = Mathf.Max(0f, skillInterval.RandomResult());
		if (isTestingSkill && testingSkill != 0)
		{
			nextSkill = testingSkill;
			hasNextSkill = true;
		}
		else
		{
			if (skillPoolItems == null || skillPoolItems.Length == 0)
			{
				return;
			}
			if (remainingSkillUses == null || remainingSkillUses.Length != skillPoolItems.Length || !HasSelectableSkillExcept(-1))
			{
				if (remainingSkillUses == null || remainingSkillUses.Length != skillPoolItems.Length)
				{
					remainingSkillUses = new int[skillPoolItems.Length];
				}
				for (int i = 0; i < skillPoolItems.Length; i++)
				{
					remainingSkillUses[i] = ((skillPoolItems[i] != null) ? Mathf.Max(0, skillPoolItems[i].usesPerRound) : 0);
				}
			}
			if (!HasSelectableSkillExcept(-1))
			{
				return;
			}
			bool flag = HasSelectableSkillExcept(lastSkillIndex);
			int num = 0;
			for (int j = 0; j < skillPoolItems.Length; j++)
			{
				if (IsSelectableSkill(j) && (!flag || j != lastSkillIndex))
				{
					num += remainingSkillUses[j];
				}
			}
			int num2 = UnityEngine.Random.Range(0, num);
			for (int k = 0; k < skillPoolItems.Length; k++)
			{
				if (IsSelectableSkill(k) && (!flag || k != lastSkillIndex))
				{
					num2 -= remainingSkillUses[k];
					if (num2 < 0)
					{
						nextSkill = skillPoolItems[k].skill;
						lastSkillIndex = k;
						remainingSkillUses[k]--;
						hasNextSkill = true;
						break;
					}
				}
			}
		}
	}

	private bool HasSelectableSkillExcept(int excludedIndex)
	{
		if (skillPoolItems == null || remainingSkillUses == null)
		{
			return false;
		}
		for (int i = 0; i < skillPoolItems.Length; i++)
		{
			if (i != excludedIndex && IsSelectableSkill(i))
			{
				return true;
			}
		}
		return false;
	}

	private bool IsSelectableSkill(int skillIndex)
	{
		if (skillPoolItems != null && remainingSkillUses != null && skillIndex >= 0 && skillIndex < skillPoolItems.Length && skillIndex < remainingSkillUses.Length && skillPoolItems[skillIndex] != null && skillPoolItems[skillIndex].skill != 0 && (!skillPoolItems[skillIndex].secondStageOnly || inSecondStage))
		{
			return remainingSkillUses[skillIndex] > 0;
		}
		return false;
	}

	private void EnterSkill(SkillType skill)
	{
		switch (skill)
		{
		case SkillType.MeteorFanBarrageTest:
			state = MonsterState.MeteorFanBarrageTest;
			break;
		case SkillType.OrbitMeteorEllipses:
			state = MonsterState.PreOrbitMeteorEllipses;
			break;
		case SkillType.CrossLaserDash:
			state = MonsterState.PreCrossLaserDash;
			break;
		default:
			Debug.LogError($"{base.name} 尚未实现技能：{skill}");
			break;
		}
	}

	private void SetMoveState(MoveState nextState)
	{
		if (nextState == MoveState.Disabled)
		{
			base.CurrentMotion = Vector3.zero;
		}
		if (moveState != nextState)
		{
			moveState = nextState;
			movePointTimer = 0f;
		}
	}

	private void SelectKeepDistanceMovePoint()
	{
		Vector3 from = -ToTargetDir();
		if (from.sqrMagnitude <= 0.0001f)
		{
			from = Vector3.right;
		}
		keepDistanceTime.RandomResult();
		movePointTimer = 0f;
		Vector3 navMeshPoint = Tool2D.GetNavMeshPoint(base.TargetPoint, keepDistanceRange, from, Mathf.Abs(keepDistanceAngleRange.RandomResult()));
		GetNavInfo(navMeshPoint);
	}

	public override void EveryInitialCallback()
	{
		RecycleControlledOrbitMeteors();
		RecyclePendingCrossLasers();
		Inst = this;
		base.CurrentMotion = Vector3.zero;
		_moveState = MoveState.Disabled;
		moveStateQuit = false;
		changedMoveState = false;
		movePointTimer = 0f;
		lastSkillIndex = -1;
		remainingSkillUses = null;
		nextSkill = SkillType.None;
		hasNextSkill = false;
		selectSkillWaitTime = 0f;
		inSecondStage = false;
		orbitPhaseDegrees = 0f;
		orbitAxisDegrees = 0f;
		orbitMinorElapsedTime = 0f;
		orbitRotationDirection = 1f;
		orbitAdvanceDirection = Vector3.zero;
		orbitReleasedEllipseCount = 0;
		state = MonsterState.BornIdle;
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
		if (!base.HaveTarget)
		{
			GetNearestTargetPlayerFirst();
		}
		switch (state)
		{
		case MonsterState.BornIdle:
			if (changedState)
			{
				SetMoveState(MoveState.Disabled);
			}
			SetMove(Vector3.zero, isFlip: false);
			bornIdleTimer += Time.deltaTime;
			if (bornIdleTimer >= 1.5f)
			{
				state = MonsterState.Idle;
			}
			break;
		case MonsterState.Idle:
			if (changedState)
			{
				idleTime.RandomResult();
				SetMoveState(MoveState.Disabled);
			}
			SetMove(Vector3.zero, isFlip: false);
			if (stateExistTime >= idleTime.result)
			{
				EnterNextSkill();
			}
			break;
		case MonsterState.SelectSkill:
			if (changedState)
			{
				PrepareNextSkill();
				SetMoveState(MoveState.KeepDistance);
			}
			if (!inSecondStage && (secondStageOverride || base.CurrentHPRatio <= secondStageHpRatio))
			{
				EnterSecondStage();
				PrepareNextSkill();
			}
			if (hasNextSkill && !(stateExistTime < selectSkillWaitTime))
			{
				hasNextSkill = false;
				EnterSkill(nextSkill);
			}
			break;
		case MonsterState.MeteorFanBarrageTest:
			if (changedState)
			{
				meteorFanFiredWaves = 0;
				meteorFanWaveTimer = 0f - meteorFanFirstWaveDelay;
				SetMoveState(MoveState.KeepDistance);
			}
			if (!base.HaveTarget)
			{
				EnterNextSkill();
				break;
			}
			meteorFanWaveTimer += Time.deltaTime;
			while (meteorFanWaveTimer >= 0f && meteorFanFiredWaves < Mathf.Max(1, meteorFanWaveCount))
			{
				ShootMeteorFanWave();
				meteorFanFiredWaves++;
				meteorFanWaveTimer -= meteorFanWaveInterval;
			}
			if (meteorFanFiredWaves >= Mathf.Max(1, meteorFanWaveCount))
			{
				state = MonsterState.AfterMeteorFanBarrageTest;
			}
			break;
		case MonsterState.AfterMeteorFanBarrageTest:
			if (stateExistTime >= meteorFanAfterTime)
			{
				EnterNextSkill();
			}
			break;
		case MonsterState.PreOrbitMeteorEllipses:
			if (changedState)
			{
				base.Anima.Play("Boss58OrbitMeteorEllipses");
			}
			SetMove(Vector3.zero, isFlip: false);
			break;
		case MonsterState.OrbitMeteorEllipses:
		{
			if (changedState)
			{
				SetMoveState(MoveState.Disabled);
				orbitAdvanceDirection = (base.HaveTarget ? ToTargetDir() : Vector3.zero);
				activeOrbitEllipseCount = Mathf.Max(1, orbitEllipseCount);
				activeOrbitMeteorsPerEllipse = Mathf.Max(1, orbitMeteorsPerEllipse);
				orbitPhaseDegrees = 0f;
				orbitAxisDegrees = 0f;
				orbitMinorElapsedTime = 0f;
				orbitRotationDirection = ((UnityEngine.Random.value < 0.5f) ? (-1f) : 1f);
				RecycleControlledOrbitMeteors();
				orbitReleasedEllipseCount = 0;
				Vector3 position = Tool2D.IgnoreZPoint(base.transform.position);
				for (int i = 0; i < activeOrbitEllipseCount * activeOrbitMeteorsPerEllipse; i++)
				{
					orbitMeteors.Add(CreateOrbitMeteor(position));
				}
			}
			SetMove(orbitAdvanceDirection * (base.MoveSpeed * orbitAdvanceSpeedRatio), isFlip: false);
			float t = Mathf.Clamp01((stateExistTime - orbitDuration) / Mathf.Max(0.01f, orbitDecelerationTime));
			float num = ((stateExistTime < orbitDuration) ? 1f : (1f - Mathf.SmoothStep(0f, 1f, t)));
			float num2 = Time.deltaTime * num;
			orbitPhaseDegrees += Mathf.Abs(orbitMeteorRevolutionSpeed) * orbitRotationDirection * num2;
			orbitAxisDegrees += Mathf.Abs(orbitAxisRotationSpeed) * orbitRotationDirection * num2;
			orbitMinorElapsedTime += num2;
			float num3 = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(Mathf.Min(stateExistTime, orbitDuration) / Mathf.Max(0.01f, orbitMajorExpandTime)));
			float num4 = orbitMajorRadius * num3;
			float num5 = Mathf.Min(orbitMinorRadiusMax * Mathf.PingPong(orbitMinorElapsedTime / Mathf.Max(0.01f, orbitMinorHalfCycleTime), 1f), num4);
			float majorRadius = Mathf.Lerp(num4, num5, Mathf.SmoothStep(0f, 1f, t));
			if (orbitReleasedEllipseCount == 0)
			{
				UpdateOrbitMeteorPositions(majorRadius, num5, Mathf.SmoothStep(0f, 1f, t));
			}
			float num6 = orbitDuration + orbitDecelerationTime;
			while (orbitReleasedEllipseCount < activeOrbitEllipseCount && stateExistTime >= num6 + (float)orbitReleasedEllipseCount * orbitReleaseWaveInterval)
			{
				Vector3 vector = Tool2D.IgnoreZPoint(base.transform.position);
				for (int j = 0; j < activeOrbitMeteorsPerEllipse; j++)
				{
					Vector3 outwardDirection = Tool2D.IgnoreZPoint(orbitMeteors[j].transform.position - vector);
					if (outwardDirection.sqrMagnitude <= 0.0001f)
					{
						outwardDirection = Quaternion.AngleAxis(360f * ((float)j + (float)orbitReleasedEllipseCount / (float)activeOrbitEllipseCount) / (float)activeOrbitMeteorsPerEllipse, Vector3.forward) * Vector3.right;
					}
					orbitMeteors[j].Release(outwardDirection, orbitReleaseSpeed);
				}
				orbitMeteors.RemoveRange(0, activeOrbitMeteorsPerEllipse);
				orbitReleasedEllipseCount++;
			}
			if (orbitReleasedEllipseCount >= activeOrbitEllipseCount)
			{
				state = MonsterState.AfterOrbitMeteorEllipses;
			}
			break;
		}
		case MonsterState.AfterOrbitMeteorEllipses:
			if (changedState)
			{
				SetMoveState(MoveState.KeepDistance);
			}
			if (stateExistTime >= orbitMeteorAfterTime)
			{
				EnterNextSkill();
			}
			break;
		case MonsterState.PreCrossLaserDash:
			if (changedState)
			{
				SetMoveState(MoveState.Disabled);
			}
			SetMove(Vector3.zero, isFlip: false);
			if (!base.HaveTarget)
			{
				EnterNextSkill();
			}
			else if (stateExistTime >= crossLaserDashPreTime)
			{
				state = MonsterState.CrossLaserDash;
			}
			break;
		case MonsterState.CrossLaserDash:
		{
			if (changedState)
			{
				if (!base.HaveTarget)
				{
					state = MonsterState.AfterCrossLaserDash;
					break;
				}
				SetMoveState(MoveState.Disabled);
				crossLaserDashDirection = ToTargetDir();
				crossLaserLastPosition = Tool2D.IgnoreZPoint(base.transform.position);
				crossLaserDistanceSinceDrop = 0f;
				crossLaserDropSlotIndex = 0;
				SetFlip(crossLaserDashDirection.x);
			}
			Vector3 vector2 = Tool2D.IgnoreZPoint(base.transform.position);
			Vector3 vector3 = vector2 - crossLaserLastPosition;
			float magnitude = vector3.magnitude;
			float num7 = Mathf.Max(0.01f, crossLaserDropSpacing);
			while (crossLaserDistanceSinceDrop + magnitude >= num7)
			{
				float num8 = num7 - crossLaserDistanceSinceDrop;
				Vector3 position2 = crossLaserLastPosition + vector3 * (num8 / magnitude);
				crossLaserDropSlotIndex++;
				if (crossLaserDropSlotIndex % 4 != 0)
				{
					Boss58_DiamondCrossLaser laser = CreateCrossLaser(position2);
					pendingCrossLasers.Add(new PendingCrossLaser
					{
						laser = laser,
						chargeAtTime = Time.time + crossLaserChargeDelay
					});
				}
				crossLaserLastPosition = position2;
				vector3 = vector2 - crossLaserLastPosition;
				magnitude = vector3.magnitude;
				crossLaserDistanceSinceDrop = 0f;
			}
			crossLaserDistanceSinceDrop += magnitude;
			crossLaserLastPosition = vector2;
			StartDueCrossLasers();
			float num9 = Mathf.Clamp01(stateExistTime / Mathf.Max(0.01f, crossLaserDashAccelerationTime));
			SetMove(crossLaserDashDirection * (base.MoveSpeed * crossLaserDashMaxSpeedRatio * num9), isFlip: false);
			if (stateExistTime >= crossLaserDashTime)
			{
				SetMove(Vector3.zero, isFlip: false);
				state = MonsterState.AfterCrossLaserDash;
			}
			break;
		}
		case MonsterState.AfterCrossLaserDash:
			if (changedState)
			{
				SetMoveState(MoveState.KeepDistance);
			}
			StartDueCrossLasers();
			if (pendingCrossLasers.Count == 0 && stateExistTime >= crossLaserDashAfterTime)
			{
				EnterNextSkill();
			}
			break;
		case MonsterState.Dead:
			SetMoveState(MoveState.Disabled);
			SetMove(Vector3.zero, isFlip: false);
			break;
		default:
			Debug.LogError(state);
			break;
		}
		if (moveStateQuit)
		{
			moveStateQuit = false;
			changedMoveState = true;
		}
		else
		{
			changedMoveState = false;
		}
		switch (moveState)
		{
		case MoveState.KeepDistance:
		{
			if (!base.HaveTarget)
			{
				GetNearestTargetPlayerFirst();
			}
			if (!base.HaveTarget)
			{
				SetMove(Vector3.zero, isFlip: false);
				break;
			}
			if (changedMoveState)
			{
				SelectKeepDistanceMovePoint();
			}
			movePointTimer += Time.deltaTime;
			CheckNavInfo();
			bool flag = ToTargetDistance() > keepDistanceRange.value1 && ToTargetDistance() < keepDistanceRange.value2;
			if (navInfo.allCornerArrived || (!flag && movePointTimer >= keepDistanceTime.result))
			{
				SelectKeepDistanceMovePoint();
			}
			if (navInfo.allCornerArrived)
			{
				SetMove(Vector3.zero, isFlip: false);
			}
			else
			{
				SetMove(ToPointDir(navInfo.ToGoPoint) * base.MoveSpeed, isFlip: false);
			}
			SetFlip(ToTargetDir().x);
			break;
		}
		default:
			Debug.LogError(moveState);
			break;
		case MoveState.Disabled:
			break;
		}
	}

	protected override void BossDeadStay()
	{
		RecycleControlledOrbitMeteors();
		RecyclePendingCrossLasers();
		SetMoveState(MoveState.Disabled);
		hasNextSkill = false;
		state = MonsterState.Dead;
		base.BossDeadStay();
	}

	public override void AnimaAction(string animaName)
	{
		if (!(animaName == "OrbitMeteorEllipses"))
		{
			if (animaName == "Idle")
			{
				base.Anima.Play("Boss58Idle");
			}
		}
		else
		{
			state = MonsterState.OrbitMeteorEllipses;
		}
	}
}
You are not using the latest version of the tool, please update.
Latest version is '11.3.0.10298' (yours is '9.0.0.7889')

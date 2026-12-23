using System.Collections.Generic;
using Unity.Entities;
using Unity.Physics;
using UnityEngine;

public class Boss14 : UnitBase, IDamageDelayReciever
{
	public enum MonsterState
	{
		BornIdle,
		Move,
		Cannon,
		RollBall,
		DashPrepare,
		Dash,
		DashAfter,
		Dead,
		Barrier
	}

	public struct WalkSampleData
	{
		public Vector3 position;

		public bool canWalk;

		public Vector2Int arrayPosition;
	}

	public struct WalkCheckData
	{
		public Vector3 position;

		public bool canWalk;

		public Vector2Int arrayPosition;

		public WalkCheckData GetNextWalkData(FourDir dir)
		{
			Vector2Int vector2Int = arrayPosition;
			switch (dir)
			{
			case FourDir.Up:
				vector2Int.y++;
				break;
			case FourDir.Right:
				vector2Int.x++;
				break;
			case FourDir.Down:
				vector2Int.y--;
				break;
			case FourDir.Left:
				vector2Int.x--;
				break;
			}
			if (vector2Int.x < 0 || vector2Int.x >= currentWalkCheckGridWidth || vector2Int.y < 0 || vector2Int.y >= currentWalkCheckGridHeight)
			{
				return this;
			}
			WalkCheckData result = walkCheckData[vector2Int.x, vector2Int.y];
			if (!result.canWalk)
			{
				return this;
			}
			return result;
		}
	}

	private static readonly int StartPercent = Shader.PropertyToID("_StartPercent");

	private static readonly int EndPercent = Shader.PropertyToID("_EndPercent");

	private static readonly int BodyType = Shader.PropertyToID("_BodyType");

	private static readonly int TransitStartPercent = Shader.PropertyToID("_TransitStartPercent");

	private static readonly int TransitEndPercent = Shader.PropertyToID("_TransitEndPercent");

	private static readonly int TransitType = Shader.PropertyToID("_TransitType");

	private static readonly int TransitRotateType = Shader.PropertyToID("_TransitRotateType");

	public StateVariableMgr varMgr = new StateVariableMgr();

	public MonsterState _state;

	private bool stateQuit;

	private bool changedState;

	private float stateExistTime;

	[Header("表现")]
	public List<GameObject> antennas = new List<GameObject>();

	public Transform tsf_AntennaRoot;

	public Transform tsf_Motion;

	public Transform tsf_ShowMotion;

	public SpriteRenderer sr_Main;

	private Vector3 showMotionDefaultLocalPosition;

	private bool hasShowMotionDefaultLocalPosition;

	public static Boss14 Inst;

	private Transform tsf_Antenna;

	[Header("伤害处理")]
	public List<Entity> hitList = new List<Entity>();

	public List<float> hitTime = new List<float>();

	public List<Entity> instantHitList = new List<Entity>();

	public List<float> instantHitCount = new List<float>();

	public List<TakeDamageInfo_Dots> takeDamageInfoBuffer = new List<TakeDamageInfo_Dots>();

	private Boss14_Body.BodyMoveState wormMoveState;

	[Header("移动和身体")]
	public int bodyCount;

	public int bodyID;

	public List<Boss14_Body> bodies = new List<Boss14_Body>();

	public float lineBodyFakeHeight;

	public float lineBodyHeight;

	public float bodyInterval;

	public float moveDuration;

	public float moveInterval;

	public float bodyMoveStartDelay;

	public float stopMoveSpeedRatio;

	public WalkCheckData targetWalkCheckData;

	public float dashMoveLoopTickRatio;

	private float scaledMoveSpeed;

	private float moveLoopTickRatio;

	private FourDir _moveDir;

	private bool headTurning;

	private WalkCheckData headTurnData;

	private FourDir headTurnBeforeDir;

	private FourDir headTurnAfterDir;

	public float headTurnDistance;

	private EightDir lastAntennaDir;

	public Queue<WalkCheckData> passedWalkCheckData = new Queue<WalkCheckData>();

	public List<Vector2Int> cornerWalkCheckPositions = new List<Vector2Int>();

	public List<Vector3> cornerCorrectPoints = new List<Vector3>();

	private float wormMoveStateTimer;

	private bool firstBodyMoveSignalWaiting;

	private float firstBodyMoveSignalDelayTimer;

	private Vector3 lastHeadPosition;

	private Vector3 lastHeadMoveAxis;

	public LineRenderer lr_Body;

	public LineRenderer lr_Shadow;

	public int lineSegmentsPerBody;

	public float bodyLineTransitLength;

	[Header("行动")]
	public VariableFloat attackCD;

	public VariableFloat secondStageAttackCD;

	private float attackCDTimer;

	public float randomWalkDuration;

	private float randomWalkTimer;

	private List<int> walkTurnTypes = new List<int>();

	public float chaseChance;

	[Header("技能")]
	public float rollBallChance;

	public float dashChance;

	public float cannonChance;

	public float barrierChance;

	[Header("冲刺")]
	public LineRenderer lr_Warning;

	public float dashWarningDistance;

	public VariableFloat straightAttackCD;

	private float straightAttackCDTimer;

	private bool canStraightAttack;

	public float dashSpeedRatio;

	public float dashAfterSpeedRatio;

	public float dashDuration;

	public float dashMinDistance;

	public float dashGlueDistanceInterval;

	public float dashGlueSize;

	private int dashRotateCount;

	[Header("吐炮弹")]
	public VariableInt cannonAttackCount;

	public VariableFloat cannonAttackOffset;

	public float cannonFlyTime;

	public float cannonSpeedRatio;

	[Header("滚动球")]
	public float rollBallSpeedRatio;

	public float rollBallSpawnDistance;

	[Header("两侧尖刺")]
	[Header("路障")]
	public int barrierHeal;

	public float barrierExtraWidthTime;

	public float barrierExtraWidth;

	public float barrierWidthInfluenceRange;

	private bool hasBarrierExtraWidth;

	private float barrierExtraWidthTimer;

	public float maxBarrierCount;

	public List<Boss14_Barrier> barriers = new List<Boss14_Barrier>();

	[Header("二阶段")]
	public float secondStageHpRatio;

	public bool secondStageOverride;

	private bool inSecondStage;

	public static WalkCheckData[,] walkCheckData;

	public static int currentWalkCheckGridWidth;

	public static int currentWalkCheckGridHeight;

	private Vector3 walkGridBasePoint;

	private int walkGridRoomWidth;

	private int walkGridRoomHeight;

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

	private FourDir moveDir
	{
		get
		{
			return _moveDir;
		}
		set
		{
			_moveDir = value;
			UpdateSprite();
		}
	}

	public void CheckInSecondStage()
	{
		if (!inSecondStage)
		{
			UnitProperty_Dots componentData = GetComponentData<UnitProperty_Dots>();
			if (secondStageOverride || componentData.unitCfg.currentHP / componentData.unitCfg.maxHP < secondStageHpRatio)
			{
				inSecondStage = true;
			}
		}
	}

	public WalkCheckData GetNearestWalkData(Vector3 point)
	{
		WalkCheckData result = walkCheckData[0, 0];
		float num = (point - result.position).sqrMagnitude;
		for (int i = 0; i < currentWalkCheckGridWidth; i++)
		{
			for (int j = 0; j < currentWalkCheckGridHeight; j++)
			{
				float sqrMagnitude = (point - walkCheckData[i, j].position).sqrMagnitude;
				if (sqrMagnitude < num && walkCheckData[i, j].canWalk)
				{
					num = sqrMagnitude;
					result = walkCheckData[i, j];
				}
			}
		}
		return result;
	}

	public List<TakeDamageInfo_Dots> GetDamageList()
	{
		return takeDamageInfoBuffer;
	}

	private void WormMove(float speed, float tickRatio = 1f)
	{
		scaledMoveSpeed = speed;
		moveLoopTickRatio = tickRatio;
		if (scaledMoveSpeed == 0f)
		{
			SetWormMoveState(Boss14_Body.BodyMoveState.Standby);
			base.CurrentMotion = Vector3.zero;
			base.Rigid.linearVelocity = Vector3.zero;
			SyncDotsVelocity();
			return;
		}
		if (wormMoveState == Boss14_Body.BodyMoveState.Standby)
		{
			SetWormMoveState(Boss14_Body.BodyMoveState.Move);
			if (scaledMoveSpeed >= base.MoveSpeed)
			{
				SEMgr.Inst.boss14_Move.PlaySE();
			}
		}
		CheckBarriersValid();
		for (int num = barriers.Count - 1; num >= 0; num--)
		{
			if (Tool2D.IgnoreZDistanceSqr(barriers[num].transform.position, base.transform.position) < base.CC_Self.radius * base.CC_Self.radius)
			{
				barriers[num].DotsAnnouncedDeath();
				barriers.RemoveAt(num);
			}
		}
		switch (wormMoveState)
		{
		case Boss14_Body.BodyMoveState.Move:
			wormMoveStateTimer += Time.deltaTime * moveLoopTickRatio;
			if (wormMoveStateTimer >= moveDuration)
			{
				SetWormMoveState(Boss14_Body.BodyMoveState.Rest);
			}
			break;
		case Boss14_Body.BodyMoveState.Rest:
			wormMoveStateTimer += Time.deltaTime * moveLoopTickRatio;
			if (wormMoveStateTimer >= moveInterval)
			{
				SetWormMoveState(Boss14_Body.BodyMoveState.Move);
				if (scaledMoveSpeed >= base.MoveSpeed)
				{
					SEMgr.Inst.boss14_Move.PlaySE();
				}
			}
			break;
		}
		Vector3 vector = ToPointDir(targetWalkCheckData.position);
		lastHeadMoveAxis = Tool2D.GetDirByFourDir(moveDir);
		float num2 = ((wormMoveState == Boss14_Body.BodyMoveState.Rest) ? stopMoveSpeedRatio : 1f);
		SetMove(vector * scaledMoveSpeed * num2);
		if (Vector3.Dot(Tool2D.GetDirByFourDir(moveDir), vector) <= 0f)
		{
			GetNextTargetWalkCheckData();
		}
	}

	private void SetWormMoveState(Boss14_Body.BodyMoveState state)
	{
		if (wormMoveState != state)
		{
			wormMoveState = state;
			wormMoveStateTimer = 0f;
			if (wormMoveState == Boss14_Body.BodyMoveState.Move && !bodies[0].canStartMove && !firstBodyMoveSignalWaiting)
			{
				firstBodyMoveSignalWaiting = true;
				firstBodyMoveSignalDelayTimer = 0f;
			}
		}
	}

	private void CreateBodies()
	{
		bodies.Clear();
		UnitProperty_Dots componentData = GetComponentData<UnitProperty_Dots>();
		componentData.bodyMaster = myPpt.myEntity;
		SetComponentData(componentData);
		for (int i = 0; i < bodyCount; i++)
		{
			Vector3 vector = base.transform.position + Vector3.left * bodyInterval * (i + 1);
			Boss14_Body component = ObjPoolMgr.Inst.GetGO("Prefabs/Units/" + bodyID, vector).GetComponent<Boss14_Body>();
			bodies.Add(component);
			component.Initialize(this, i, i == bodyCount - 1);
			component.SetPositionAndDir(vector, Vector3.right);
			Vector3 localPosition = component.tsf_Model.localPosition;
			localPosition.z = 0.0001f * (float)(i + 1);
			component.tsf_Model.localPosition = localPosition;
			UnitProperty_Dots componentData2 = GetComponentData<UnitProperty_Dots>(component.myPpt.myEntity);
			componentData2.bodyMaster = myPpt.myEntity;
			SetComponentData(componentData2, component.myPpt.myEntity);
		}
	}

	private void UpdateBodyMoveSignals()
	{
		if (firstBodyMoveSignalWaiting)
		{
			firstBodyMoveSignalDelayTimer += Time.deltaTime * moveLoopTickRatio;
			if (firstBodyMoveSignalDelayTimer >= bodyMoveStartDelay)
			{
				firstBodyMoveSignalWaiting = false;
				GrantBodyMoveSignal(0);
			}
		}
		for (int i = 0; i < bodies.Count; i++)
		{
			Boss14_Body boss14_Body = bodies[i];
			if (boss14_Body.bodyMoveSignalWaiting)
			{
				boss14_Body.bodyMoveSignalDelayTimer += Time.deltaTime * boss14_Body.moveLoopTickRatio;
				if (boss14_Body.bodyMoveSignalDelayTimer >= bodyMoveStartDelay)
				{
					boss14_Body.bodyMoveSignalWaiting = false;
					GrantBodyMoveSignal(i);
				}
			}
		}
	}

	private void GrantBodyMoveSignal(int bodyIndex)
	{
		Boss14_Body boss14_Body = bodies[bodyIndex];
		if (boss14_Body.bodyMoveState == Boss14_Body.BodyMoveState.Rest)
		{
			StartBodyMove(bodyIndex);
		}
		else
		{
			boss14_Body.canStartMove = true;
		}
	}

	private void StartBodyMove(int bodyIndex)
	{
		Boss14_Body boss14_Body = bodies[bodyIndex];
		boss14_Body.canStartMove = false;
		boss14_Body.bodyMoveState = Boss14_Body.BodyMoveState.Move;
		boss14_Body.scaledMoveSpeed = ((bodyIndex == 0) ? scaledMoveSpeed : bodies[bodyIndex - 1].scaledMoveSpeed);
		boss14_Body.moveLoopTickRatio = ((bodyIndex == 0) ? moveLoopTickRatio : bodies[bodyIndex - 1].moveLoopTickRatio);
		boss14_Body.bodyMoveStateTimer = 0f;
		int num = bodyIndex + 1;
		if (num < bodies.Count)
		{
			Boss14_Body boss14_Body2 = bodies[num];
			if (!boss14_Body2.canStartMove && !boss14_Body2.bodyMoveSignalWaiting)
			{
				boss14_Body2.bodyMoveSignalWaiting = true;
				boss14_Body2.bodyMoveSignalDelayTimer = 0f;
			}
		}
	}

	private void UpdateBodyPositions()
	{
		float num = Mathf.Abs(Vector3.Dot(base.transform.position - lastHeadPosition, lastHeadMoveAxis));
		if (num > 0f)
		{
			for (int i = 0; i < bodies.Count; i++)
			{
				bodies[i].distanceFromHead += num;
			}
		}
		lastHeadPosition = base.transform.position;
		UpdateBodyMoveSignals();
		for (int j = 0; j < bodies.Count; j++)
		{
			Boss14_Body boss14_Body = bodies[j];
			switch (boss14_Body.bodyMoveState)
			{
			case Boss14_Body.BodyMoveState.Standby:
				boss14_Body.scaledMoveSpeed = ((j == 0) ? scaledMoveSpeed : bodies[j - 1].scaledMoveSpeed);
				boss14_Body.moveLoopTickRatio = ((j == 0) ? moveLoopTickRatio : bodies[j - 1].moveLoopTickRatio);
				if (boss14_Body.canStartMove)
				{
					StartBodyMove(j);
					MoveBodyToTargetDistance(j, boss14_Body.scaledMoveSpeed);
				}
				else
				{
					MoveBodyToTargetDistance(j, boss14_Body.scaledMoveSpeed * stopMoveSpeedRatio * 1.2f);
				}
				break;
			case Boss14_Body.BodyMoveState.Move:
				boss14_Body.bodyMoveStateTimer += Time.deltaTime * boss14_Body.moveLoopTickRatio;
				MoveBodyToTargetDistance(j, boss14_Body.scaledMoveSpeed * 1.2f);
				if (boss14_Body.bodyMoveStateTimer >= moveDuration)
				{
					boss14_Body.bodyMoveState = Boss14_Body.BodyMoveState.Rest;
					boss14_Body.bodyMoveStateTimer = 0f;
				}
				break;
			case Boss14_Body.BodyMoveState.Rest:
				boss14_Body.bodyMoveStateTimer += Time.deltaTime * boss14_Body.moveLoopTickRatio;
				MoveBodyToTargetDistance(j, boss14_Body.scaledMoveSpeed * stopMoveSpeedRatio * 1.2f);
				if (boss14_Body.bodyMoveStateTimer >= moveInterval)
				{
					boss14_Body.bodyMoveState = Boss14_Body.BodyMoveState.Standby;
					boss14_Body.bodyMoveStateTimer = 0f;
				}
				break;
			}
		}
		PrunePassedWalkPath();
		UpdateBodyLineRenderer();
	}

	private void ForceUpdateBodyPositionsByDistance()
	{
		for (int i = 0; i < bodies.Count; i++)
		{
			Boss14_Body boss14_Body = bodies[i];
			if (TryGetBodyPathPosition(boss14_Body.distanceFromHead, out var targetPosition, out var targetDir))
			{
				boss14_Body.SetPositionAndDir(targetPosition, targetDir);
				CorrectBodyShowMotionPosition(boss14_Body);
			}
		}
		UpdateBodyLineRenderer();
	}

	private void MoveBodyToTargetDistance(int bodyIndex, float speed)
	{
		Boss14_Body boss14_Body = bodies[bodyIndex];
		float num = ((bodyIndex == 0) ? 0f : bodies[bodyIndex - 1].distanceFromHead) + bodyInterval;
		if (boss14_Body.distanceFromHead > num)
		{
			boss14_Body.distanceFromHead = Mathf.Max(boss14_Body.distanceFromHead - speed * Time.deltaTime, num);
		}
		if (TryGetBodyPathPosition(boss14_Body.distanceFromHead, out var targetPosition, out var targetDir))
		{
			boss14_Body.SetPositionAndDir(targetPosition, targetDir);
			CorrectBodyShowMotionPosition(boss14_Body);
		}
	}

	private void UpdateBodyLineRenderer()
	{
		int num = bodies.Count + 1;
		int num2 = num * lineSegmentsPerBody;
		lr_Body.positionCount = num2;
		lr_Shadow.positionCount = num2;
		Vector3[] array = new Vector3[num2];
		Vector3[] array2 = new Vector3[num2];
		float[] array3 = new float[num2];
		Vector3[] array4 = new Vector3[num];
		float[] array5 = new float[num];
		float[] array6 = new float[num];
		array4[0] = base.transform.position;
		array5[0] = 0f;
		array6[0] = tsf_Motion.localScale.x;
		for (int i = 0; i < bodies.Count; i++)
		{
			array4[i + 1] = bodies[i].transform.position;
			array5[i + 1] = bodies[i].distanceFromHead;
			array6[i + 1] = bodies[i].tsf_Motion.localScale.x;
		}
		int num3 = lineSegmentsPerBody / 2;
		for (int j = 0; j < num; j++)
		{
			int num4 = j * lineSegmentsPerBody + num3;
			array[num4] = array4[j];
			array3[num4] = array6[j];
			array[num4] = array[num4];
		}
		for (int k = 0; k < num - 1; k++)
		{
			int num5 = k * lineSegmentsPerBody + num3;
			int num6 = (k + 1) * lineSegmentsPerBody + num3 - num5;
			for (int l = 1; l < num6; l++)
			{
				float t = (float)l / (float)num6;
				float targetDistance = Mathf.Lerp(array5[k], array5[k + 1], t);
				array3[num5 + l] = Mathf.Lerp(array6[k], array6[k + 1], t);
				if (TryGetBodyPathPosition(targetDistance, out var targetPosition, out var _))
				{
					array[num5 + l] = targetPosition;
				}
				else
				{
					array[num5 + l] = Vector3.Lerp(array4[k], array4[k + 1], t);
				}
			}
		}
		if (num > 1)
		{
			int num7 = num3;
			Vector3 targetDir = array4[0] - array4[1];
			Vector3 normalized = targetDir.normalized;
			float num8 = bodyInterval * 0.8f / (float)num7;
			for (int m = 0; m < num7; m++)
			{
				array[m] = CorrectBodyLinePathPoint(array4[0]) + normalized * num8 * (num7 - m);
				array3[m] = array6[0];
			}
			int num9 = (num - 1) * lineSegmentsPerBody + num3;
			float num10 = bodyInterval * 0.8f / (float)(num2 - num9 - 1);
			float num11 = array5[num - 1];
			for (int n = num9 + 1; n < num2; n++)
			{
				float targetDistance2 = num11 + num10 * (float)(n - num9);
				if (TryGetBodyPathPosition(targetDistance2, out var targetPosition2, out targetDir))
				{
					array[n] = targetPosition2;
				}
				else
				{
					array[n] = array4[num - 1];
				}
				array3[n] = array6[num - 1];
			}
		}
		else
		{
			for (int num12 = 0; num12 < num2; num12++)
			{
				array[num12] = array4[0];
				array3[num12] = array6[0];
			}
		}
		for (int num13 = num3; num13 < num2; num13++)
		{
			array[num13] = CorrectBodyLinePathPoint(array[num13]);
		}
		if (hasBarrierExtraWidth)
		{
			float[] array7 = new float[num2];
			for (int num14 = 1; num14 < num2; num14++)
			{
				array7[num14] = array7[num14 - 1] + Vector3.Distance(array[num14 - 1], array[num14]);
			}
			float num15 = array7[^1] * (barrierExtraWidthTimer / barrierExtraWidthTime);
			for (int num16 = 0; num16 < array3.Length; num16++)
			{
				float num17 = Mathf.Abs(array7[num16] - num15);
				if (num17 <= barrierWidthInfluenceRange)
				{
					array3[num16] += barrierExtraWidth * (1f - num17 / barrierWidthInfluenceRange);
				}
			}
		}
		Vector3 localPosition = myPpt.Tsf_BeHit.localPosition;
		if (state == MonsterState.Dead)
		{
			localPosition += tsf_Motion.localPosition;
		}
		for (int num18 = 0; num18 < array.Length; num18++)
		{
			array2[num18] = array[num18];
			array[num18] += localPosition;
			array[num18] = Tool2D.GetLayerPoint(array[num18] + Vector3.back * lineBodyHeight + Vector3.back * 0.01f * lineBodyFakeHeight);
		}
		for (int num19 = 0; num19 < array.Length - 1; num19++)
		{
			Debug.DrawLine(Tool2D.IgnoreZPoint(array[num19]), Tool2D.IgnoreZPoint(array[num19 + 1]), Color.cyan);
		}
		UpdateBodyLineMaterial(array);
		UpdateBodyLineWidth(array3);
		lr_Body.SetPositions(array);
		for (int num20 = 0; num20 < array2.Length; num20++)
		{
			array2[num20] = Tool2D.GetLayerPoint(Tool2D.IgnoreZPoint(array2[num20]), LayerCorrectType.Shadow);
		}
		lr_Shadow.SetPositions(array2);
	}

	private Vector3 CorrectBodyLinePathPoint(Vector3 pathPoint)
	{
		for (int i = 0; i < cornerWalkCheckPositions.Count; i++)
		{
			WalkCheckData walkCheckData = Boss14.walkCheckData[cornerWalkCheckPositions[i].x, cornerWalkCheckPositions[i].y];
			if (Mathf.Abs(pathPoint.x - walkCheckData.position.x) <= 1f && Mathf.Abs(pathPoint.y - walkCheckData.position.y) <= 1f)
			{
				Vector3 vector = pathPoint - cornerCorrectPoints[i];
				if (vector.sqrMagnitude < 0.001f)
				{
					return pathPoint;
				}
				return cornerCorrectPoints[i] + vector.normalized;
			}
		}
		return pathPoint;
	}

	private void CorrectBodyShowMotionPosition(Boss14_Body body)
	{
		Vector3 vector = body.showMotionDefaultLocalPosition;
		for (int i = 0; i < cornerWalkCheckPositions.Count; i++)
		{
			WalkCheckData walkCheckData = Boss14.walkCheckData[cornerWalkCheckPositions[i].x, cornerWalkCheckPositions[i].y];
			if (Mathf.Abs(body.transform.position.x - walkCheckData.position.x) <= 1f && Mathf.Abs(body.transform.position.y - walkCheckData.position.y) <= 1f)
			{
				Vector3 vector2 = body.transform.position - cornerCorrectPoints[i];
				if (!(vector2.sqrMagnitude < 0.001f))
				{
					Vector3 position = cornerCorrectPoints[i] + vector2.normalized;
					vector = body.tsf_ShowMotion.parent.InverseTransformPoint(position);
				}
				break;
			}
		}
		vector.z = body.tsf_ShowMotion.localPosition.z;
		Vector3 localPosition = myPpt.Tsf_BeHit.localPosition;
		if (state == MonsterState.Dead)
		{
			localPosition += tsf_Motion.localPosition;
		}
		body.tsf_ShowMotion.localPosition = vector + localPosition;
	}

	private void UpdateBodyLineWidth(float[] lineWidths)
	{
		Keyframe[] array = new Keyframe[lineWidths.Length];
		for (int i = 0; i < lineWidths.Length; i++)
		{
			float time = (float)i / (float)(lineWidths.Length - 1);
			array[i] = new Keyframe(time, lineWidths[i]);
		}
		for (int j = 0; j < array.Length; j++)
		{
			if (j > 0)
			{
				array[j].inTangent = GetLineWidthTangent(array[j - 1], array[j]);
			}
			if (j < array.Length - 1)
			{
				array[j].outTangent = GetLineWidthTangent(array[j], array[j + 1]);
			}
		}
		AnimationCurve widthCurve = new AnimationCurve(array);
		lr_Body.widthCurve = widthCurve;
		lr_Shadow.widthCurve = widthCurve;
	}

	private float GetLineWidthTangent(Keyframe from, Keyframe to)
	{
		return (to.value - from.value) / (to.time - from.time);
	}

	private void UpdateBodyLineMaterial(Vector3[] linePoints)
	{
		int num = linePoints.Length - 1;
		int[] array = new int[num];
		for (int i = 0; i < num; i++)
		{
			array[i] = GetBodyLineDirectionType(linePoints[i] - linePoints[i + 1]);
		}
		int num2 = Mathf.Max(1, lineSegmentsPerBody / 2);
		int num3 = 0;
		while (num3 < num)
		{
			int num4 = array[num3];
			int j;
			for (j = num3 + 1; j < num && array[j] == num4; j++)
			{
			}
			if (num3 > 0 && j < num)
			{
				int num5 = array[num3 - 1];
				int num6 = array[j];
				if (num5 == num6 && num5 != num4 && j - num3 <= num2)
				{
					for (int k = num3; k < j; k++)
					{
						array[k] = num5;
					}
				}
			}
			num3 = j;
		}
		num3 = 0;
		while (num3 < num)
		{
			int num7 = array[num3];
			int l;
			for (l = num3 + 1; l < num && array[l] == num7; l++)
			{
			}
			if (num3 > 0 && l < num && l - num3 <= num2)
			{
				int num8 = array[num3 - 1];
				for (int m = num3; m < l; m++)
				{
					array[m] = num8;
				}
			}
			num3 = l;
		}
		int num9 = array[0];
		Vector4 startPercent = new Vector4(1f, 1f, 1f, 1f);
		Vector4 endPercent = new Vector4(1f, 1f, 1f, 1f);
		Vector4 bodyType = new Vector4(num9, num9, num9, num9);
		Vector4 transitStartPercent = new Vector4(1f, 1f, 1f, 1f);
		Vector4 transitEndPercent = new Vector4(1f, 1f, 1f, 1f);
		Vector4 transitType = Vector4.zero;
		Vector4 transitRotateType = Vector4.zero;
		int num10 = 0;
		int startIndex = 0;
		int directionType = num9;
		int num11 = 0;
		for (int n = 1; n < num; n++)
		{
			int num12 = array[n];
			if (num12 != num9)
			{
				if (num11 < 4 && SetBodyLineTransitSection(ref transitStartPercent, ref transitEndPercent, ref transitType, ref transitRotateType, num11, n, num, num9, num12))
				{
					num11++;
				}
				if (num10 >= 3)
				{
					num9 = num12;
					continue;
				}
				SetBodyLineMaterialSection(ref startPercent, ref endPercent, ref bodyType, num10, startIndex, n, num, directionType);
				num10++;
				startIndex = n;
				directionType = num12;
				num9 = num12;
			}
		}
		SetBodyLineMaterialSection(ref startPercent, ref endPercent, ref bodyType, num10, startIndex, num, num, directionType);
		lr_Body.material.SetVector(StartPercent, startPercent);
		lr_Body.material.SetVector(EndPercent, endPercent);
		lr_Body.material.SetVector(BodyType, bodyType);
		lr_Body.material.SetVector(TransitStartPercent, transitStartPercent);
		lr_Body.material.SetVector(TransitEndPercent, transitEndPercent);
		lr_Body.material.SetVector(TransitType, transitType);
		lr_Body.material.SetVector(TransitRotateType, transitRotateType);
		lr_Shadow.material.SetVector(StartPercent, startPercent);
		lr_Shadow.material.SetVector(EndPercent, endPercent);
		lr_Shadow.material.SetVector(BodyType, bodyType);
		lr_Shadow.material.SetVector(TransitStartPercent, transitStartPercent);
		lr_Shadow.material.SetVector(TransitEndPercent, transitEndPercent);
		lr_Shadow.material.SetVector(TransitType, transitType);
		lr_Shadow.material.SetVector(TransitRotateType, transitRotateType);
	}

	private int GetBodyLineDirectionType(Vector3 dir)
	{
		if (dir.sqrMagnitude < 0.001f)
		{
			return GetBodyLineDirectionType(moveDir);
		}
		if (Mathf.Abs(dir.x) >= Mathf.Abs(dir.y))
		{
			if (!(dir.x > 0f))
			{
				return 3;
			}
			return 1;
		}
		if (!(dir.y > 0f))
		{
			return 0;
		}
		return 2;
	}

	private int GetBodyLineDirectionType(FourDir dir)
	{
		return dir switch
		{
			FourDir.Down => 0, 
			FourDir.Right => 1, 
			FourDir.Up => 2, 
			FourDir.Left => 3, 
			_ => 0, 
		};
	}

	private void SetBodyLineMaterialSection(ref Vector4 startPercent, ref Vector4 endPercent, ref Vector4 bodyType, int sectionIndex, int startIndex, int endIndex, int lineSegmentCount, int directionType)
	{
		float num = (float)startIndex / (float)lineSegmentCount;
		float num2 = (float)endIndex / (float)lineSegmentCount;
		switch (sectionIndex)
		{
		case 0:
			startPercent.x = num;
			endPercent.x = num2;
			bodyType.x = directionType;
			break;
		case 1:
			startPercent.y = num;
			endPercent.y = num2;
			bodyType.y = directionType;
			break;
		case 2:
			startPercent.z = num;
			endPercent.z = num2;
			bodyType.z = directionType;
			break;
		case 3:
			startPercent.w = num;
			endPercent.w = num2;
			bodyType.w = directionType;
			break;
		}
	}

	private bool SetBodyLineTransitSection(ref Vector4 transitStartPercent, ref Vector4 transitEndPercent, ref Vector4 transitType, ref Vector4 transitRotateType, int transitIndex, int turnIndex, int lineSegmentCount, int beforeType, int afterType)
	{
		int num;
		if (beforeType == 0 || beforeType == 2)
		{
			num = beforeType;
		}
		else
		{
			if (afterType != 0 && afterType != 2)
			{
				return false;
			}
			num = afterType;
		}
		if ((beforeType == 0 || beforeType == 2) == (afterType == 0 || afterType == 2))
		{
			return false;
		}
		float num2 = (float)turnIndex / (float)lineSegmentCount;
		float value;
		float value2;
		if (beforeType == num)
		{
			value = num2 - bodyLineTransitLength;
			value2 = num2;
		}
		else
		{
			value = num2;
			value2 = num2 + bodyLineTransitLength;
		}
		SetBodyLineTransitVectorValue(ref transitStartPercent, transitIndex, value);
		SetBodyLineTransitVectorValue(ref transitEndPercent, transitIndex, value2);
		SetBodyLineTransitVectorValue(ref transitType, transitIndex, num);
		SetBodyLineTransitVectorValue(ref transitRotateType, transitIndex, GetBodyLineTransitRotateType(beforeType, afterType));
		return true;
	}

	private int GetBodyLineTransitRotateType(int beforeType, int afterType)
	{
		switch (beforeType)
		{
		case 0:
		case 2:
			if (afterType != 1)
			{
				return 1;
			}
			return 0;
		case 1:
			return 2;
		default:
			return 3;
		}
	}

	private void SetBodyLineTransitVectorValue(ref Vector4 vector, int index, float value)
	{
		switch (index)
		{
		case 0:
			vector.x = value;
			break;
		case 1:
			vector.y = value;
			break;
		case 2:
			vector.z = value;
			break;
		case 3:
			vector.w = value;
			break;
		}
	}

	private bool TryGetBodyPathPosition(float targetDistance, out Vector3 targetPosition, out Vector3 targetDir)
	{
		WalkCheckData[] array = passedWalkCheckData.ToArray();
		Vector3[] array2 = new Vector3[array.Length + 1];
		for (int i = 0; i < array.Length; i++)
		{
			array2[i] = array[i].position;
		}
		array2[^1] = base.transform.position;
		if (array2.Length < 2)
		{
			targetPosition = Vector3.zero;
			targetDir = Vector3.down;
			return false;
		}
		float num = 0f;
		for (int num2 = array2.Length - 2; num2 >= 0; num2--)
		{
			Vector3 vector = array2[num2];
			Vector3 vector2 = array2[num2 + 1];
			float num3 = Vector3.Distance(vector2, vector);
			if (!(num3 < 0.001f))
			{
				if (num + num3 >= targetDistance)
				{
					float maxDistanceDelta = targetDistance - num;
					targetPosition = Vector3.MoveTowards(vector2, vector, maxDistanceDelta);
					targetDir = vector2 - vector;
					return true;
				}
				num += num3;
			}
		}
		targetPosition = Vector3.zero;
		targetDir = Vector3.down;
		return false;
	}

	private void PrunePassedWalkPath()
	{
		WalkCheckData[] array = passedWalkCheckData.ToArray();
		float num = bodyInterval + 1f;
		for (int i = 0; i < bodies.Count; i++)
		{
			if (bodies[i].distanceFromHead > num)
			{
				num = bodies[i].distanceFromHead;
			}
		}
		num += bodyInterval;
		float num2 = 0f;
		Vector3 position = base.transform.position;
		int num3 = array.Length - 1;
		for (int num4 = array.Length - 1; num4 >= 0; num4--)
		{
			num2 += Vector3.Distance(position, array[num4].position);
			position = array[num4].position;
			num3 = num4;
			if (num2 >= num)
			{
				break;
			}
		}
		if (num3 > 0)
		{
			passedWalkCheckData.Clear();
			for (int j = num3; j < array.Length; j++)
			{
				passedWalkCheckData.Enqueue(array[j]);
			}
			PruneBodyLineCorners(array);
		}
	}

	private void PruneBodyLineCorners(WalkCheckData[] pathPoints)
	{
		for (int num = cornerWalkCheckPositions.Count - 1; num >= 0; num--)
		{
			bool flag = false;
			for (int i = 0; i < pathPoints.Length; i++)
			{
				if (cornerWalkCheckPositions[num] == pathPoints[i].arrayPosition)
				{
					flag = true;
					break;
				}
			}
			if (!flag)
			{
				cornerWalkCheckPositions.RemoveAt(num);
				cornerCorrectPoints.RemoveAt(num);
			}
		}
	}

	public void TakeBodyDamage(ref TakeDamageInfo_Dots info, Boss14_Body body)
	{
		info.targetEntity = myPpt.myEntity;
		takeDamageInfoBuffer.Add(info);
		info.immuneDamage = true;
	}

	public void TakeBodyBeHit(TakeDamageInfo_Dots info)
	{
		Vector3 vector = new Vector3(info.beHitShakeDir.x, info.beHitShakeDir.y, info.beHitShakeDir.z);
		if (vector.sqrMagnitude < 0.001f)
		{
			vector = Tool2D.GetDir();
		}
		myPpt.TakeBeHit(vector);
		for (int i = 0; i < bodies.Count; i++)
		{
			bodies[i].TakeSharedBeHit(vector);
		}
	}

	public void SyncBodyColor()
	{
		for (int i = 0; i < bodies.Count; i++)
		{
			bodies[i].SetColor(myPpt.BaseColor);
			lr_Body.material.SetColor(GameConstManaged.shaderColorIndex, myPpt.BaseColor);
		}
	}

	private void UpdateSprite(bool isForceRefresh = false)
	{
		EightDir eightDir;
		if (!headTurning)
		{
			eightDir = moveDir switch
			{
				FourDir.Down => EightDir.Down, 
				FourDir.Right => EightDir.Right, 
				FourDir.Up => EightDir.Up, 
				_ => EightDir.Left, 
			};
		}
		else if (Tool2D.IgnoreZDistanceSqr(base.transform.position, headTurnData.position) <= headTurnDistance * headTurnDistance)
		{
			Vector3 dirByFourDir = Tool2D.GetDirByFourDir(headTurnAfterDir);
			Vector3 vector = Tool2D.GetDirByFourDir(headTurnBeforeDir) + dirByFourDir;
			eightDir = ((!(vector.x > 0f)) ? ((vector.y > 0f) ? EightDir.LeftUp : EightDir.DownLeft) : ((vector.y > 0f) ? EightDir.UpRight : EightDir.RightDown));
		}
		else
		{
			if (Tool2D.IgnoreZDistanceSqr(base.transform.position, headTurnData.position) >= 4f)
			{
				headTurning = false;
			}
			eightDir = moveDir switch
			{
				FourDir.Down => EightDir.Down, 
				FourDir.Right => EightDir.Right, 
				FourDir.Up => EightDir.Up, 
				_ => EightDir.Left, 
			};
		}
		if (isForceRefresh || lastAntennaDir != eightDir)
		{
			for (int i = 0; i < antennas.Count; i++)
			{
				antennas[i].SetActive(value: false);
			}
			switch (eightDir)
			{
			case EightDir.Up:
				tsf_Antenna = antennas[0].transform;
				antennas[0].SetActive(value: true);
				tsf_AntennaRoot.localScale = new Vector3(1f, 1f, 1f);
				break;
			case EightDir.UpRight:
				tsf_Antenna = antennas[1].transform;
				antennas[1].SetActive(value: true);
				tsf_AntennaRoot.localScale = new Vector3(1f, 1f, 1f);
				break;
			case EightDir.Right:
				tsf_Antenna = antennas[2].transform;
				antennas[2].SetActive(value: true);
				tsf_AntennaRoot.localScale = new Vector3(1f, 1f, 1f);
				break;
			case EightDir.RightDown:
				tsf_Antenna = antennas[3].transform;
				antennas[3].SetActive(value: true);
				tsf_AntennaRoot.localScale = new Vector3(1f, 1f, 1f);
				break;
			case EightDir.Down:
				tsf_Antenna = antennas[4].transform;
				antennas[4].SetActive(value: true);
				tsf_AntennaRoot.localScale = new Vector3(1f, 1f, 1f);
				break;
			case EightDir.DownLeft:
				tsf_Antenna = antennas[3].transform;
				antennas[3].SetActive(value: true);
				tsf_AntennaRoot.localScale = new Vector3(-1f, 1f, 1f);
				break;
			case EightDir.Left:
				tsf_Antenna = antennas[2].transform;
				antennas[2].SetActive(value: true);
				tsf_AntennaRoot.localScale = new Vector3(-1f, 1f, 1f);
				break;
			case EightDir.LeftUp:
				tsf_Antenna = antennas[1].transform;
				antennas[1].SetActive(value: true);
				tsf_AntennaRoot.localScale = new Vector3(-1f, 1f, 1f);
				break;
			}
			lastAntennaDir = eightDir;
		}
		Vector3 localScale = tsf_Motion.localScale;
		if (moveDir == FourDir.Left || moveDir == FourDir.Right)
		{
			tsf_Antenna.localScale = new Vector3(localScale.y, localScale.x, localScale.z);
		}
		else
		{
			tsf_Antenna.localScale = localScale;
		}
		SyncShowMotionScale();
	}

	private void SyncShowMotionScale()
	{
		Vector3 localPosition = myPpt.Tsf_BeHit.localPosition;
		if (state == MonsterState.Dead)
		{
			localPosition += tsf_Motion.localPosition;
		}
		tsf_ShowMotion.localPosition = showMotionDefaultLocalPosition + localPosition;
	}

	public WalkCheckData GetNextTargetWalkCheckData()
	{
		if (state == MonsterState.Dash || state == MonsterState.RollBall)
		{
			WalkCheckData walkCheckData = targetWalkCheckData.GetNextWalkData(moveDir);
			if (walkCheckData.arrayPosition == targetWalkCheckData.arrayPosition || !walkCheckData.canWalk)
			{
				if (state == MonsterState.Dash && dashRotateCount >= 1)
				{
					state = MonsterState.DashAfter;
					return targetWalkCheckData;
				}
				FourDir[] array = new FourDir[4]
				{
					FourDir.Up,
					FourDir.Right,
					FourDir.Down,
					FourDir.Left
				};
				WalkCheckData[] array2 = new WalkCheckData[2];
				FourDir[] array3 = new FourDir[2];
				int num = 0;
				for (int i = 0; i < array.Length; i++)
				{
					if (array[i] != moveDir && array[i] != GetReverseDir(moveDir))
					{
						WalkCheckData nextWalkData = targetWalkCheckData.GetNextWalkData(array[i]);
						if (!(nextWalkData.arrayPosition == targetWalkCheckData.arrayPosition) && nextWalkData.canWalk)
						{
							array2[num] = nextWalkData;
							array3[num] = array[i];
							num++;
						}
					}
				}
				int num2 = Random.Range(0, num);
				walkCheckData = array2[num2];
				FourDir afterDir = array3[num2];
				RecordBodyLineCorner(targetWalkCheckData, moveDir, afterDir);
				RecordHeadTurn(targetWalkCheckData, moveDir, afterDir);
				if (state == MonsterState.Dash)
				{
					dashRotateCount++;
				}
				moveDir = afterDir;
				base.CurrentMotion = Tool2D.GetDirByFourDir(moveDir) * base.CurrentMotion.magnitude;
			}
			passedWalkCheckData.Enqueue(targetWalkCheckData);
			targetWalkCheckData = walkCheckData;
			return targetWalkCheckData;
		}
		FourDir[] array4 = new FourDir[4]
		{
			FourDir.Up,
			FourDir.Right,
			FourDir.Down,
			FourDir.Left
		};
		WalkCheckData[] array5 = new WalkCheckData[4];
		FourDir[] array6 = new FourDir[4];
		int num3 = 0;
		FourDir reverseDir = GetReverseDir(moveDir);
		for (int j = 0; j < array4.Length; j++)
		{
			if (array4[j] != reverseDir)
			{
				WalkCheckData nextWalkData2 = targetWalkCheckData.GetNextWalkData(array4[j]);
				if (!(nextWalkData2.arrayPosition == targetWalkCheckData.arrayPosition) && nextWalkData2.canWalk)
				{
					array5[num3] = nextWalkData2;
					array6[num3] = array4[j];
					num3++;
				}
			}
		}
		if (num3 == 0)
		{
			return targetWalkCheckData;
		}
		int num4 = Random.Range(0, num3);
		if (randomWalkTimer <= 0f && GeneralTool.ChanceResult(chaseChance))
		{
			GetNearestTargetPlayerFirst();
			if (base.HaveTarget)
			{
				Vector3 vector = ToTargetDir();
				FourDir fourDir;
				FourDir fourDir2;
				if (Mathf.Abs(vector.x) >= Mathf.Abs(vector.y))
				{
					fourDir = ((vector.x > 0f) ? FourDir.Right : FourDir.Left);
					fourDir2 = ((vector.y > 0f) ? FourDir.Up : FourDir.Down);
				}
				else
				{
					fourDir = ((vector.y > 0f) ? FourDir.Up : FourDir.Down);
					fourDir2 = ((vector.x > 0f) ? FourDir.Right : FourDir.Left);
				}
				for (int k = 0; k < num3; k++)
				{
					if (array6[k] == fourDir)
					{
						num4 = k;
						break;
					}
				}
				if (array6[num4] != fourDir)
				{
					for (int l = 0; l < num3; l++)
					{
						if (array6[l] == fourDir2)
						{
							num4 = l;
							break;
						}
					}
				}
			}
		}
		if (array6[num4] != moveDir)
		{
			RecordBodyLineCorner(targetWalkCheckData, moveDir, array6[num4]);
			RecordHeadTurn(targetWalkCheckData, moveDir, array6[num4]);
		}
		if (randomWalkTimer <= 0f)
		{
			Vector3 dirByFourDir = Tool2D.GetDirByFourDir(moveDir);
			Vector3 dirByFourDir2 = Tool2D.GetDirByFourDir(array6[num4]);
			int num5 = 0;
			float num6 = dirByFourDir.x * dirByFourDir2.y - dirByFourDir.y * dirByFourDir2.x;
			if (num6 > 0f)
			{
				num5 = -1;
			}
			else if (num6 < 0f)
			{
				num5 = 1;
			}
			walkTurnTypes.Add(num5);
			if (walkTurnTypes.Count > 6)
			{
				walkTurnTypes.RemoveAt(0);
			}
			if (walkTurnTypes.Count == 6 && num5 != 0)
			{
				bool flag = true;
				for (int m = 0; m < walkTurnTypes.Count; m++)
				{
					if (walkTurnTypes[m] != num5)
					{
						flag = false;
						break;
					}
				}
				if (flag)
				{
					randomWalkTimer = randomWalkDuration;
					walkTurnTypes.Clear();
				}
			}
		}
		base.Rigid.linearVelocity = Vector3.zero;
		SyncDotsVelocity();
		base.transform.position = targetWalkCheckData.position;
		SyncDotsPosition();
		passedWalkCheckData.Enqueue(targetWalkCheckData);
		targetWalkCheckData = array5[num4];
		moveDir = array6[num4];
		base.CurrentMotion = Tool2D.GetDirByFourDir(moveDir) * base.CurrentMotion.magnitude;
		return targetWalkCheckData;
	}

	private void SetWarningLine(Vector3 startPoint, Vector3 endPoint)
	{
		lr_Warning.positionCount = 10;
		for (int i = 0; i < lr_Warning.positionCount; i++)
		{
			Vector3 rootPoint = Vector3.Lerp(startPoint, endPoint, (float)i / (float)(lr_Warning.positionCount - 1));
			lr_Warning.SetPosition(i, Tool2D.GetLayerPoint(rootPoint, LayerCorrectType.GroundEffect));
		}
	}

	private void RecordBodyLineCorner(WalkCheckData cornerData, FourDir beforeDir, FourDir afterDir)
	{
		cornerWalkCheckPositions.Add(cornerData.arrayPosition);
		cornerCorrectPoints.Add(cornerData.position + Tool2D.GetDirByFourDir(afterDir) - Tool2D.GetDirByFourDir(beforeDir));
	}

	private void RecordHeadTurn(WalkCheckData cornerData, FourDir beforeDir, FourDir afterDir)
	{
		headTurning = true;
		headTurnData = cornerData;
		headTurnBeforeDir = beforeDir;
		headTurnAfterDir = afterDir;
	}

	private FourDir GetReverseDir(FourDir dir)
	{
		return (FourDir)(0 - dir);
	}

	private bool CanEnterStraightAttack()
	{
		if (!base.HaveTarget)
		{
			return false;
		}
		WalkCheckData nearestWalkData = GetNearestWalkData(base.transform.position);
		WalkCheckData walkCheckData = nearestWalkData;
		while (true)
		{
			WalkCheckData nextWalkData = walkCheckData.GetNextWalkData(moveDir);
			if (nextWalkData.arrayPosition == walkCheckData.arrayPosition)
			{
				break;
			}
			walkCheckData = nextWalkData;
		}
		if ((walkCheckData.position - base.transform.position).sqrMagnitude < dashMinDistance * dashMinDistance)
		{
			return false;
		}
		WalkCheckData nearestWalkData2 = GetNearestWalkData(base.TargetPoint);
		if (nearestWalkData.arrayPosition.x == nearestWalkData2.arrayPosition.x)
		{
			FourDir fourDir = ((nearestWalkData2.arrayPosition.y > nearestWalkData.arrayPosition.y) ? FourDir.Up : FourDir.Down);
			return moveDir == fourDir;
		}
		if (nearestWalkData.arrayPosition.y == nearestWalkData2.arrayPosition.y)
		{
			FourDir fourDir2 = ((nearestWalkData2.arrayPosition.x > nearestWalkData.arrayPosition.x) ? FourDir.Right : FourDir.Left);
			return moveDir == fourDir2;
		}
		return false;
	}

	public void GenerateGridData()
	{
		walkGridRoomWidth = (int)LevelMgr.Inst.CurrentRoomCtrller.RoomScale.x;
		walkGridRoomHeight = (int)LevelMgr.Inst.CurrentRoomCtrller.RoomScale.y;
		walkGridBasePoint = LevelMgr.Inst.CurrentRoomCtrller.CenterPoint - new Vector3((float)walkGridRoomWidth / 2f, (float)walkGridRoomHeight / 2f, 0f);
		WalkSampleData[,] array = new WalkSampleData[walkGridRoomWidth, walkGridRoomHeight];
		CollisionFilter collisionFilter = default(CollisionFilter);
		collisionFilter.GroupIndex = 0;
		collisionFilter.BelongsTo = 1074003968u;
		collisionFilter.CollidesWith = 1280u;
		CollisionFilter filter = collisionFilter;
		for (int i = 0; i < walkGridRoomWidth; i++)
		{
			for (int j = 0; j < walkGridRoomHeight; j++)
			{
				Vector3 vector = walkGridBasePoint + new Vector3((float)i + 0.5f, (float)j + 0.5f, 0f);
				UnitDotsSyncSystem.RayCastHitResult result;
				bool flag = UnitDotsSyncSystem.SphereCast(vector + new Vector3(0f, 0f, -10f), Vector3.forward, 0.2f, 20f, filter, out result);
				array[i, j] = new WalkSampleData
				{
					position = vector,
					canWalk = !flag,
					arrayPosition = new Vector2Int(i, j)
				};
			}
		}
		int num = walkGridRoomWidth / 2;
		int num2 = walkGridRoomHeight / 2;
		walkCheckData = new WalkCheckData[num, num2];
		currentWalkCheckGridWidth = num;
		currentWalkCheckGridHeight = num2;
		for (int k = 0; k < num; k++)
		{
			for (int l = 0; l < num2; l++)
			{
				WalkSampleData walkSampleData = array[k * 2, l * 2];
				WalkSampleData walkSampleData2 = array[k * 2, l * 2 + 1];
				WalkSampleData walkSampleData3 = array[k * 2 + 1, l * 2];
				WalkSampleData walkSampleData4 = array[k * 2 + 1, l * 2 + 1];
				walkCheckData[k, l] = new WalkCheckData
				{
					position = (walkSampleData.position + walkSampleData2.position + walkSampleData3.position + walkSampleData4.position) / 4f,
					canWalk = (walkSampleData.canWalk && walkSampleData2.canWalk && walkSampleData3.canWalk && walkSampleData4.canWalk),
					arrayPosition = new Vector2Int(k, l)
				};
			}
		}
	}

	private void DrawWalkGridData()
	{
		for (int i = 0; i < walkGridRoomWidth / 2; i++)
		{
			for (int j = 0; j < walkGridRoomHeight / 2; j++)
			{
				Color color = (walkCheckData[i, j].canWalk ? Color.green : Color.magenta);
				Vector3 position = walkCheckData[i, j].position;
				Debug.DrawLine(position + new Vector3(-0.4f, 0f, 0f), position + new Vector3(0.4f, 0f, 0f), color);
				Debug.DrawLine(position + new Vector3(0f, -0.4f, 0f), position + new Vector3(0f, 0.4f, 0f), color);
			}
		}
	}

	public override void SingleInitialCallback()
	{
		lr_Warning.positionCount = 10;
		lr_Warning.enabled = false;
	}

	public override void EveryInitialCallback()
	{
		Inst = this;
		if (!hasShowMotionDefaultLocalPosition)
		{
			showMotionDefaultLocalPosition = tsf_ShowMotion.localPosition;
			hasShowMotionDefaultLocalPosition = true;
		}
		tsf_ShowMotion.localPosition = showMotionDefaultLocalPosition;
		state = MonsterState.BornIdle;
		attackCD.RandomResult();
		GenerateGridData();
		targetWalkCheckData = GetNearestWalkData(base.transform.position);
		headTurning = false;
		_moveDir = FourDir.Right;
		UpdateSprite(isForceRefresh: true);
		passedWalkCheckData.Clear();
		cornerWalkCheckPositions.Clear();
		cornerCorrectPoints.Clear();
		WalkCheckData nextWalkData = targetWalkCheckData.GetNextWalkData(FourDir.Left);
		while (nextWalkData.GetNextWalkData(FourDir.Left).arrayPosition != nextWalkData.arrayPosition)
		{
			nextWalkData = nextWalkData.GetNextWalkData(FourDir.Left);
		}
		while (nextWalkData.GetNextWalkData(FourDir.Left).arrayPosition != targetWalkCheckData.arrayPosition)
		{
			passedWalkCheckData.Enqueue(nextWalkData);
			nextWalkData = nextWalkData.GetNextWalkData(FourDir.Right);
		}
		CreateBodies();
		lr_Body.useWorldSpace = true;
		ForceUpdateBodyPositionsByDistance();
		takeDamageInfoBuffer.Clear();
		hitList.Clear();
		hitTime.Clear();
		instantHitList.Clear();
		instantHitCount.Clear();
		walkTurnTypes.Clear();
		randomWalkTimer = 0f;
		canStraightAttack = false;
		straightAttackCDTimer = 0f;
		scaledMoveSpeed = base.MoveSpeed;
		moveLoopTickRatio = 1f;
		wormMoveState = Boss14_Body.BodyMoveState.Standby;
		wormMoveStateTimer = 0f;
		firstBodyMoveSignalWaiting = false;
		firstBodyMoveSignalDelayTimer = 0f;
		lastHeadPosition = base.transform.position;
		lastHeadMoveAxis = Tool2D.GetDirByFourDir(moveDir);
		straightAttackCD.RandomResult();
		attackCD.RandomResult();
		secondStageAttackCD.RandomResult();
		hasBarrierExtraWidth = false;
		barrierExtraWidthTimer = 0f;
		lr_Warning.enabled = false;
		barriers.Clear();
	}

	public override void Update()
	{
		base.Update();
		UpdateSprite();
		SyncBodyColor();
		if (state != MonsterState.Dead)
		{
			UpdateBodyPositions();
			DrawWalkGridData();
		}
		else
		{
			ForceUpdateBodyPositionsByDistance();
		}
		Boss6_Stage2.UpdateDamageDelayLists(hitList, hitTime, instantHitList, instantHitCount);
		Boss6_Stage2.UpdateDamageDelayTimers(hitList, hitTime);
		if (base.IsLocked)
		{
			return;
		}
		if (!base.deadStayed && hasBarrierExtraWidth)
		{
			barrierExtraWidthTimer += Time.deltaTime;
			if (barrierExtraWidthTimer >= barrierExtraWidthTime)
			{
				hasBarrierExtraWidth = false;
				ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss14_Pop", Tool2D.IgnoreZPoint(bodies[bodies.Count - 1].transform.position) + Vector3.back * 0.05f);
				CreateBarrier(bodies[bodies.Count - 1].transform.position);
				SEMgr.Inst.boss14_Barrier.PlaySE();
			}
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
		if (randomWalkTimer > 0f)
		{
			randomWalkTimer -= Time.deltaTime;
		}
		switch (state)
		{
		case MonsterState.BornIdle:
			if (changedState)
			{
				base.Anima.Play("Idle");
			}
			if (stateExistTime > 0.5f)
			{
				state = MonsterState.Move;
				GenerateGridData();
			}
			break;
		case MonsterState.Move:
		{
			if (changedState)
			{
				base.Anima.Play("Move");
			}
			if (!base.HaveTarget)
			{
				GetNearestTarget(checkWall: true);
			}
			if (!canStraightAttack && !hasBarrierExtraWidth)
			{
				straightAttackCDTimer += Time.deltaTime;
				if (straightAttackCDTimer > straightAttackCD.result)
				{
					straightAttackCD.RandomResult();
					straightAttackCDTimer = 0f;
					canStraightAttack = true;
				}
			}
			if (canStraightAttack && CanEnterStraightAttack())
			{
				CheckInSecondStage();
				attackCDTimer -= 1f;
				canStraightAttack = false;
				straightAttackCDTimer = 0f;
				int weightRandom = GeneralTool.GetWeightRandom(rollBallChance, dashChance);
				state = ((weightRandom == 0) ? MonsterState.RollBall : MonsterState.DashPrepare);
				break;
			}
			ref VariableFloat reference = ref inSecondStage ? ref secondStageAttackCD : ref attackCD;
			attackCDTimer += Time.deltaTime;
			if (attackCDTimer > attackCD.result)
			{
				straightAttackCDTimer -= 1f;
				attackCDTimer = 0f;
				reference.RandomResult();
				CheckInSecondStage();
				int weightRandom2 = GeneralTool.GetWeightRandom(barrierChance, cannonChance);
				state = ((weightRandom2 == 0) ? MonsterState.Barrier : MonsterState.Cannon);
			}
			else
			{
				WormMove(base.MoveSpeed);
			}
			break;
		}
		case MonsterState.RollBall:
		{
			if (changedState)
			{
				base.Anima.Play("RollBall");
				SEMgr.Inst.boss14_RollBallPrepare.PlaySE();
				lr_Warning.enabled = true;
			}
			WalkCheckData walkCheckData = GetNearestWalkData(base.transform.position);
			while (true)
			{
				WalkCheckData nextWalkData = walkCheckData.GetNextWalkData(moveDir);
				if (nextWalkData.arrayPosition == walkCheckData.arrayPosition)
				{
					break;
				}
				walkCheckData = nextWalkData;
			}
			SetWarningLine(base.transform.position, walkCheckData.position);
			WormMove(base.MoveSpeed * rollBallSpeedRatio);
			break;
		}
		case MonsterState.DashPrepare:
			if (changedState)
			{
				base.Anima.Play("DashPrepare");
				SEMgr.Inst.boss14_DashPrepare.PlaySE();
				lr_Warning.enabled = true;
			}
			SetWarningLine(base.transform.position, base.transform.position + Tool2D.GetDirByFourDir(moveDir) * dashWarningDistance);
			WormMove(0f);
			break;
		case MonsterState.Dash:
		{
			ref float reference2 = ref varMgr.RegFloat(0);
			if (changedState)
			{
				base.Anima.Play("Dash");
				lr_Warning.enabled = false;
				dashRotateCount = 0;
				reference2 = dashGlueDistanceInterval;
			}
			WormMove(myPpt.unitCfg.moveSpeed * dashSpeedRatio, dashMoveLoopTickRatio);
			if (stateExistTime > dashDuration)
			{
				state = MonsterState.DashAfter;
			}
			break;
		}
		case MonsterState.DashAfter:
			if (changedState)
			{
				base.Anima.Play("DashAfter");
			}
			WormMove(base.MoveSpeed * dashAfterSpeedRatio);
			break;
		case MonsterState.Cannon:
			if (changedState)
			{
				if (inSecondStage)
				{
					base.Anima.Play("Cannon 1");
				}
				else
				{
					base.Anima.Play("Cannon");
				}
			}
			WormMove(base.MoveSpeed * cannonSpeedRatio);
			break;
		case MonsterState.Barrier:
			if (changedState)
			{
				base.Anima.Play("Barrier");
			}
			WormMove(base.MoveSpeed * cannonSpeedRatio);
			break;
		case MonsterState.Dead:
			if (changedState)
			{
				SEMgr.Inst.boss14_Dead.PlaySE();
				base.Anima.Play("Dead");
				lr_Warning.enabled = false;
			}
			WormMove(0f);
			break;
		}
	}

	protected override void BossDeadStay()
	{
		state = MonsterState.Dead;
		lr_Warning.enabled = false;
		base.BossDeadStayKeepPresents();
		for (int i = 0; i < bodies.Count; i++)
		{
			bodies[i].SetDead();
		}
	}

	public override void AfterDead(ref TakeDamageInfo_Dots info)
	{
		base.AfterDead(ref info);
		for (int i = 0; i < bodies.Count; i++)
		{
			bodies[i].DotsAnnouncedDeath();
		}
		CheckBarriersValid();
		for (int num = barriers.Count - 1; num >= 0; num--)
		{
			barriers[num].DotsAnnouncedDeath();
			barriers.RemoveAt(num);
		}
	}

	public override void BeforeTakeDamage_Dots(ref TakeDamageInfo_Dots info)
	{
		Boss6_Stage2.ProcessDamageDelayImmunity(ref info, hitList, hitTime, instantHitList, instantHitCount);
		if (!info.immuneDamage)
		{
			TakeBodyBeHit(info);
		}
	}

	public void CheckBarriersValid()
	{
		for (int num = barriers.Count - 1; num >= 0; num--)
		{
			if (!barriers[num].gameObject.activeSelf)
			{
				barriers.RemoveAt(num);
			}
		}
	}

	public void CreateBarrier(Vector3 position)
	{
		CheckBarriersValid();
		for (int num = barriers.Count - 1; num >= 0; num--)
		{
			if (Tool2D.IgnoreZDistanceSqr(barriers[num].transform.position, position) < 1f)
			{
				barriers[num].DotsAnnouncedDeath();
				barriers.RemoveAt(num);
			}
		}
		Boss14_Barrier component = ObjPoolMgr.Inst.GetGO("Prefabs/Units/501451", position).GetComponent<Boss14_Barrier>();
		barriers.Add(component);
	}

	public void ShootCannon()
	{
		SEMgr.Inst.boss14_Cannon.PlaySE();
		GetNearestTargetPlayerFirst();
		Vector3 startPoint = (base.HaveTarget ? (base.TargetPointIgnoreZ + Tool2D.GetDir() * cannonAttackOffset.RandomResult()) : (base.transform.position + Tool2D.GetDir() * walkGridRoomWidth / 2f));
		startPoint = Tool2D.GetNavMeshPointIngoreZ(startPoint);
		startPoint = GetNearestWalkData(startPoint).position;
		ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss14_Cannon", base.transform.position + Vector3.back * lineBodyHeight).GetComponent<Boss14_Cannon>().InitializeCannon(base.transform.position + Vector3.back * lineBodyHeight, startPoint, cannonFlyTime, myPpt.myEntity);
	}

	public void ShootRollBall()
	{
		SEMgr.Inst.boss14_RollBall.PlaySE();
		lr_Warning.enabled = false;
		Vector3 dirByFourDir = Tool2D.GetDirByFourDir(moveDir);
		Vector3 point = base.transform.position + dirByFourDir * rollBallSpawnDistance;
		ObjPoolMgr.Inst.GetGO("Prefabs/EF/EF_Boss14_RollBall", point).GetComponent<Boss14_RollBall>().Initialize(dirByFourDir, myPpt.myEntity);
	}

	public override void AnimaAction(string animaName)
	{
		if (!base.deadStayed)
		{
			switch (animaName)
			{
			case "AttackFinish":
				state = MonsterState.Move;
				break;
			case "RollBall":
				ShootRollBall();
				break;
			case "RollBallFinish":
				state = MonsterState.Move;
				break;
			case "DashPrepareFinish":
				state = MonsterState.Dash;
				break;
			case "DashAfterFinish":
				state = MonsterState.Move;
				break;
			case "Cannon":
				ShootCannon();
				break;
			case "CreateBarrier":
				hasBarrierExtraWidth = true;
				barrierExtraWidthTimer = 0f;
				SEMgr.Inst.boss14_BarrierPrepare.PlaySE();
				break;
			}
		}
	}
}
You are not using the latest version of the tool, please update.
Latest version is '11.3.0.10298' (yours is '9.0.0.7889')

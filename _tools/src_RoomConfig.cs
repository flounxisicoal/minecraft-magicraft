using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

public struct RoomConfig
{
	public class Initializer : DataMgr.ConfigInitializer<RoomConfig>
	{
		private string[] _jsonList;

		public override void ReadJson()
		{
			_jsonList = DataMgr.GetSplitConfigText<RoomConfig>(4);
		}

		public override void Parse()
		{
			List<Task> list = new List<Task>();
			List<RoomConfig>[] lists = new List<RoomConfig>[4];
			for (int i = 0; i < _jsonList.Length; i++)
			{
				int index = i;
				Task task = new Task(delegate
				{
					lists[index] = DataMgr.ParseJsonList<RoomConfig>(_jsonList[index]);
				});
				list.Add(task);
				task.Start();
			}
			Task.WaitAll(list.ToArray());
			_jsonList = null;
			List<RoomConfig> list2 = new List<RoomConfig>();
			List<RoomConfig>[] array = lists;
			foreach (List<RoomConfig> collection in array)
			{
				list2.AddRange(collection);
			}
			rawData = list2;
			ApplyResult(list2);
			base.IsDone = true;
		}

		public override void ApplyResult(List<RoomConfig> result)
		{
			list = result;
			dic = new Dictionary<int, RoomConfig>();
			for (int i = 0; i < list.Count; i++)
			{
				if (GameMgr.IsMobile_Static && (list[i].themeType == RoomThemeType.Theme6_Chapter3 || list[i].themeType == RoomThemeType.Theme22_Chapter3_Shortcut1) && list[i].theme6Height > 11)
				{
					RoomConfig value = list[i];
					value.theme6Height = 11;
					list[i] = value;
				}
				dic.Add(list[i].id, list[i]);
			}
			if (GameMgr.IsHarmony_Static && dic.ContainsKey(11003))
			{
				RoomConfig value2 = dic[11003];
				value2.belongStage = 999999;
				dic[11003] = value2;
			}
		}
	}

	public static Dictionary<int, RoomConfig> dic;

	public static Dictionary<int, List<List<Vector2Data>>> originAllTileList = new Dictionary<int, List<List<Vector2Data>>>();

	public static List<RoomConfig> list;

	public int id;

	public string name;

	public RoomType type;

	public RoomThemeType themeType;

	public int theme6Width;

	public int theme6Height;

	public int theme8Width;

	public int theme8Height;

	public float theme8CornerRadius;

	public int themeEmptyWidth;

	public int themeEmptyHeight;

	public int belongStage;

	public int leastCountToBorn;

	public float monsterBornInterval;

	public float camExtraLimitX;

	public float camExtraLimitYUp;

	public float camExtraLimitYDown;

	public string overrideThemeMusic;

	public Vector4Data overrideThemeColor;

	public bool isShortcut;

	public List<List<RoomObjData>> allObjList;

	public List<List<Vector2Data>> allTileList;

	public List<Vector2Data> boundarys;

	public List<Vector2Data> boundary2s;

	public Vector2Data accessUp;

	public Vector2Data accessRight;

	public Vector2Data accessDown;

	public Vector2Data accessLeft;

	public bool haveRO;

	public Vector2Data extraDoor;

	public int localMinX;

	public int localMaxX;

	public int localMinY;

	public int localMaxY;

	public int width;

	public int height;

	public bool isFinalRoom;

	public bool generateRO;

	public bool isFlipped;

	internal bool HasSharpEndlessCorners { get; private set; }

	internal int EndlessWallCorner { get; private set; }

	public EndlessTerrain.Plan? EndlessContour { get; private set; }

	internal readonly bool HasSharpHorizontalEnds
	{
		get
		{
			if (HasSharpEndlessCorners)
			{
				return width >= height;
			}
			return false;
		}
	}

	internal readonly bool HasSharpVerticalEnds
	{
		get
		{
			if (HasSharpEndlessCorners)
			{
				return height >= width;
			}
			return false;
		}
	}

	public static RoomConfig GetConfig(int id)
	{
		if (!dic.ContainsKey(id))
		{
			Debug.LogError("No ID:" + id);
			return dic[111].Copy();
		}
		return dic[id].Copy();
	}

	public static int GetBossCount(int stage)
	{
		int num = 0;
		foreach (RoomConfig item in list)
		{
			if (item.belongStage == stage && item.type == RoomType.Boss)
			{
				num++;
			}
		}
		return num;
	}

	public RoomConfig Copy()
	{
		RoomConfig result = this;
		result.allObjList = new List<List<RoomObjData>>();
		for (int i = 0; i < allObjList.Count; i++)
		{
			result.allObjList.Add(new List<RoomObjData>());
			for (int j = 0; j < allObjList[i].Count; j++)
			{
				result.allObjList[i].Add(allObjList[i][j].Copy());
			}
		}
		result.allTileList = new List<List<Vector2Data>>();
		for (int k = 0; k < allTileList.Count; k++)
		{
			result.allTileList.Add(new List<Vector2Data>());
			for (int l = 0; l < allTileList[k].Count; l++)
			{
				result.allTileList[k].Add(allTileList[k][l]);
			}
		}
		result.boundarys = new List<Vector2Data>();
		for (int m = 0; m < boundarys.Count; m++)
		{
			result.boundarys.Add(boundarys[m]);
		}
		result.boundary2s = new List<Vector2Data>();
		for (int n = 0; n < boundary2s.Count; n++)
		{
			result.boundary2s.Add(boundary2s[n]);
		}
		return result;
	}

	public int GetExtraDistance(FourDir dir)
	{
		switch (dir)
		{
		case FourDir.Up:
			if (accessUp == Vector2Data.Up1000)
			{
				Debug.LogError("RoomID:" + id + " not have accessUp");
				return 0;
			}
			if ((float)localMaxY > accessUp.y)
			{
				return (int)accessUp.y - localMaxY;
			}
			return 0;
		case FourDir.Right:
			if (accessRight == Vector2Data.Up1000)
			{
				Debug.LogError("RoomID:" + id + " not have accessRight");
				return 0;
			}
			if ((float)localMaxX > accessRight.x)
			{
				return (int)accessRight.x - localMaxX;
			}
			return 0;
		case FourDir.Down:
			if (accessDown == Vector2Data.Up1000)
			{
				Debug.LogError("RoomID:" + id + " not have accessDown");
				return 0;
			}
			if ((float)localMinY > accessDown.y)
			{
				return localMinY - (int)accessDown.y;
			}
			return 0;
		case FourDir.Left:
			if (accessLeft == Vector2Data.Up1000)
			{
				Debug.LogError("RoomID:" + id + " not have accessLeft");
				return 0;
			}
			if ((float)localMinX > accessLeft.x)
			{
				return localMinX - (int)accessLeft.x;
			}
			return 0;
		default:
			Debug.LogError(dir);
			return 0;
		}
	}

	public void ReverseX()
	{
		if (isFlipped)
		{
			Debug.LogError("房间已经被翻转过！本次操作将翻转过来");
			isFlipped = false;
		}
		else
		{
			isFlipped = true;
		}
		for (int i = 0; i < allObjList.Count; i++)
		{
			for (int j = 0; j < allObjList[i].Count; j++)
			{
				allObjList[i][j].point.x = 0f - allObjList[i][j].point.x;
				allObjList[i][j].offset.x = 0f - allObjList[i][j].offset.x;
			}
		}
		for (int k = 0; k < allTileList.Count; k++)
		{
			for (int l = 0; l < allTileList[k].Count; l++)
			{
				allTileList[k][l] = new Vector2Data(0f - allTileList[k][l].x, allTileList[k][l].y);
			}
		}
		for (int m = 0; m < boundarys.Count; m++)
		{
			boundarys[m] = new Vector2Data(0f - boundarys[m].x, boundarys[m].y);
		}
		for (int n = 0; n < boundary2s.Count; n++)
		{
			boundary2s[n] = new Vector2Data(0f - boundary2s[n].x, boundary2s[n].y);
		}
		Vector2Data vector2Data = new Vector2Data(0f - accessLeft.x, accessLeft.y);
		Vector2Data vector2Data2 = new Vector2Data(0f - accessRight.x, accessRight.y);
		accessRight = vector2Data;
		accessLeft = vector2Data2;
		Vector2Data vector2Data3 = new Vector2Data(0f - accessUp.x, accessUp.y);
		Vector2Data vector2Data4 = new Vector2Data(0f - accessDown.x, accessDown.y);
		Vector2Data vector2Data5 = new Vector2Data(0f - extraDoor.x, extraDoor.y);
		vector2Data3.x -= 1f;
		vector2Data4.x -= 1f;
		vector2Data5.x -= 1f;
		accessUp = vector2Data3;
		accessDown = vector2Data4;
		extraDoor = vector2Data5;
		int num = localMinX;
		localMinX = -localMaxX;
		localMaxX = -num;
	}

	public void LoadArchiveClear()
	{
		for (int i = 0; i < allObjList.Count; i++)
		{
			if (i == 0)
			{
				for (int num = allObjList[i].Count - 1; num >= 0; num--)
				{
					if (allObjList[i][num].objType == RoomObjType.Unit)
					{
						if (!UnitConfig.map[allObjList[i][num].id].loadArchiveCreate)
						{
							allObjList[i].RemoveAt(num);
						}
					}
					else if (allObjList[i][num].objType == RoomObjType.SpecialObj)
					{
						if (allObjList[i][num].id == 30101)
						{
							allObjList[i][num].extraData1 = 1f;
						}
						if (!SpecialObjConfig.dic[allObjList[i][num].id].loadArchiveCreate)
						{
							allObjList[i].RemoveAt(num);
						}
					}
					else
					{
						allObjList[i].RemoveAt(num);
					}
				}
			}
			else
			{
				allObjList[i].Clear();
			}
		}
	}

	public static (int width, int height, float corner) GetEndlessRoomDimensions(RoomThemeType themeType, int sizeX, int sizeY, EndlessRoomShape shape, bool compensateArea = true)
	{
		if (shape == EndlessRoomShape.Rectangle)
		{
			return (width: sizeX, height: sizeY, corner: 0f);
		}
		bool flag = shape == EndlessRoomShape.FullCorner;
		float num = sizeX * sizeY;
		if (themeType.IsEndlessWalled())
		{
			if (flag && compensateArea)
			{
				bool num2 = sizeY <= sizeX;
				int num3 = (num2 ? 1 : 0);
				float num4 = 2f * (float)Mathf.Max(sizeX, sizeY) / (float)Mathf.Min(sizeX, sizeY) - 1f;
				int num5 = Mathf.RoundToInt(((num2 ? ((Mathf.Sqrt(1f + num4 * (2f * num + 1f)) - 1f) / num4) : Mathf.Sqrt(2f * num / num4)) - (float)num3) * 0.5f);
				int num6 = 2 * num5 + num3;
				int a = Mathf.RoundToInt((num + 2f * (float)num5 * (float)num5) / (float)num6);
				(int, int, int) tuple = (num2 ? (Mathf.Max(a, 2 * num5), num6, num5) : (num6, Mathf.Max(a, 2 * num5 + 1), num5));
				return (width: tuple.Item1, height: tuple.Item2, corner: tuple.Item3);
			}
			if (flag && sizeX < sizeY - 1)
			{
				sizeX += sizeX % 2;
			}
			int num7 = Mathf.Min(sizeX, sizeY - 1) / 2;
			int num8 = (flag ? num7 : Mathf.Min(3, num7));
			if (compensateArea)
			{
				sizeX = Mathf.RoundToInt((num + 2f * (float)num8 * (float)num8) / (float)sizeY);
			}
			return (width: sizeX, height: sizeY, corner: num8);
		}
		float num9 = 0.85840726f;
		if (flag && compensateArea)
		{
			float num10 = (float)sizeY * 0.5f;
			float num11 = Mathf.Sqrt(num / (num - num9 * num10 * num10));
			sizeY = Mathf.RoundToInt((float)sizeY * num11);
		}
		int num12 = (compensateArea ? sizeY : Mathf.Min(sizeX, sizeY));
		float num13 = (flag ? ((float)num12 * 0.5f) : 3f);
		if (compensateArea)
		{
			sizeX = Mathf.RoundToInt((num + num9 * num13 * num13) / (float)sizeY);
		}
		return (width: sizeX, height: sizeY, corner: num13);
	}

	public void ApplyEndlessTerrain(EndlessTerrain.Plan plan)
	{
		if (plan.shape < EndlessRoomShape.TwinWings)
		{
			ApplyEndlessWaveSize(plan.input.x, plan.input.y, plan.shape);
			return;
		}
		EndlessContour = plan;
		HasSharpEndlessCorners = false;
		EndlessWallCorner = 0;
		if (themeType.IsEndlessIsland())
		{
			theme8Width = plan.size.x;
			theme8Height = plan.size.y;
			theme8CornerRadius = 0f;
		}
		else
		{
			allTileList[0].Clear();
			for (int i = 0; i < plan.size.x; i++)
			{
				for (int j = 0; j < plan.size.y; j++)
				{
					Rect zone = new Rect((float)i - (float)plan.size.x * 0.5f, (float)j - (float)plan.size.y * 0.5f, 1f, 1f);
					if (plan.Fits(zone))
					{
						allTileList[0].Add(new Vector2Data(i - plan.size.x / 2, j - plan.size.y / 2));
					}
				}
			}
		}
		ReviseData();
	}

	public void ApplyEndlessWaveSize(int sizeX, int sizeY, EndlessRoomShape shape, bool compensateArea = true)
	{
		EndlessContour = null;
		(int width, int height, float corner) endlessRoomDimensions = GetEndlessRoomDimensions(themeType, sizeX, sizeY, shape, compensateArea);
		sizeX = endlessRoomDimensions.width;
		sizeY = endlessRoomDimensions.height;
		float item = endlessRoomDimensions.corner;
		HasSharpEndlessCorners = themeType.IsEndlessWalled() && item > 0f && 2f * item == (float)Mathf.Min(sizeX, sizeY);
		if (themeType.IsEndlessIsland())
		{
			theme8Width = sizeX;
			theme8Height = sizeY;
			theme8CornerRadius = item;
		}
		else if (themeType.IsEndlessWalled())
		{
			int num = -sizeX / 2;
			int num2 = -sizeY / 2;
			int num4 = (EndlessWallCorner = (int)item);
			allTileList[0].Clear();
			for (int i = 0; i < sizeX; i++)
			{
				for (int j = 0; j < sizeY; j++)
				{
					int num5 = Mathf.Min(i, sizeX - 1 - i);
					int num6 = Mathf.Min(j, sizeY - 1 - j);
					if (num5 + num6 >= num4)
					{
						allTileList[0].Add(new Vector2Data(num + i, num2 + j));
					}
				}
			}
		}
		ReviseData();
		if (HasSharpEndlessCorners)
		{
			width = sizeX;
			height = sizeY;
			localMinX = -width / 2;
			localMaxX = localMinX + width - 1;
			localMinY = -height / 2;
			localMaxY = localMinY + height - 1;
		}
	}

	public void ReviseData()
	{
		localMinX = 0;
		localMaxX = 0;
		localMinY = 0;
		localMaxY = 0;
		HashSet<(float, float)> occupied;
		List<Vector2Data> outer;
		if (themeType == RoomThemeType.Theme6_Chapter3 || themeType == RoomThemeType.Theme22_Chapter3_Shortcut1)
		{
			localMinX = -theme6Width / 2;
			localMaxX = theme6Width / 2;
			localMinY = -theme6Height / 2;
			localMaxY = theme6Height / 2;
		}
		else if (themeType == RoomThemeType.Theme7_Chapter4_Store || themeType == RoomThemeType.Theme8_Chapter4 || themeType == RoomThemeType.Theme9_Chapter4_2 || themeType == RoomThemeType.Theme12_Chapter5_2 || themeType == RoomThemeType.Theme15_Chapter5_Boss || themeType == RoomThemeType.Theme21_Chapter5_Store || themeType.IsEndlessIsland())
		{
			localMinX = -theme8Width / 2;
			localMaxX = theme8Width / 2;
			localMinY = -theme8Height / 2;
			localMaxY = theme8Height / 2;
		}
		else if (themeType == RoomThemeType.Theme14_CustomRectangleEmptyScene || themeType == RoomThemeType.Theme17_CustomRectangleEmptySceneActiveCam || themeType == RoomThemeType.Theme26_Chapter1_Dave || themeType == RoomThemeType.Theme27_Store_Dave || themeType == RoomThemeType.Theme28_Chapter4Boss_Dave || themeType == RoomThemeType.Theme29_Chapter5Boss_Dave)
		{
			localMinX = -themeEmptyWidth / 2;
			localMaxX = themeEmptyWidth / 2;
			localMinY = -themeEmptyHeight / 2;
			localMaxY = themeEmptyHeight / 2;
		}
		else
		{
			for (int i = 0; i < allTileList[0].Count; i++)
			{
				if (allTileList[0][i].x < (float)localMinX)
				{
					localMinX = (int)allTileList[0][i].x;
				}
				else if (allTileList[0][i].x > (float)localMaxX)
				{
					localMaxX = (int)allTileList[0][i].x;
				}
				if (allTileList[0][i].y < (float)localMinY)
				{
					localMinY = (int)allTileList[0][i].y;
				}
				else if (allTileList[0][i].y > (float)localMaxY)
				{
					localMaxY = (int)allTileList[0][i].y;
				}
			}
			width = localMaxX - localMinX + 1;
			height = localMaxY - localMinY + 1;
			occupied = new HashSet<(float, float)>();
			foreach (Vector2Data item in allTileList[0])
			{
				occupied.Add((item.x, item.y));
			}
			boundarys.Clear();
			for (int j = localMinX - 1; j <= localMaxX + 1; j++)
			{
				for (int k = localMinY - 1; k <= localMaxY + 1; k++)
				{
					if (!occupied.Contains((j, k)) && (occupied.Contains((j, k + 1)) || occupied.Contains((j + 1, k + 1)) || occupied.Contains((j + 1, k)) || occupied.Contains((j + 1, k - 1)) || occupied.Contains((j, k - 1)) || occupied.Contains((j - 1, k - 1)) || occupied.Contains((j - 1, k)) || occupied.Contains((j - 1, k + 1))))
					{
						boundarys.Add(new Vector2Data(j, k));
					}
				}
			}
			foreach (Vector2Data boundary in boundarys)
			{
				occupied.Add((boundary.x, boundary.y));
			}
			outer = boundary2s;
			outer.Clear();
			foreach (Vector2Data boundary2 in boundarys)
			{
				AddOuter(boundary2.x, boundary2.y + 1f);
				AddOuter(boundary2.x + 1f, boundary2.y + 1f);
				AddOuter(boundary2.x + 1f, boundary2.y);
				AddOuter(boundary2.x + 1f, boundary2.y - 1f);
				AddOuter(boundary2.x, boundary2.y - 1f);
				AddOuter(boundary2.x - 1f, boundary2.y - 1f);
				AddOuter(boundary2.x - 1f, boundary2.y + 1f);
			}
		}
		accessUp = Vector2Data.Up1000;
		accessRight = Vector2Data.Up1000;
		accessDown = Vector2Data.Up1000;
		accessLeft = Vector2Data.Up1000;
		haveRO = false;
		extraDoor = Vector2Data.Up1000;
		for (int l = 0; l < allObjList[0].Count; l++)
		{
			if (allObjList[0][l].objType == RoomObjType.SpecialObj)
			{
				switch (allObjList[0][l].id)
				{
				case 11:
					accessUp = allObjList[0][l].point + allObjList[0][l].offset;
					break;
				case 12:
					accessRight = allObjList[0][l].point + allObjList[0][l].offset;
					break;
				case 13:
					accessDown = allObjList[0][l].point + allObjList[0][l].offset;
					break;
				case 14:
					accessLeft = allObjList[0][l].point + allObjList[0][l].offset;
					break;
				case 21:
					haveRO = true;
					break;
				case 31:
					extraDoor = allObjList[0][l].point;
					break;
				}
			}
		}
		void AddOuter(float x, float y)
		{
			if (occupied.Add((x, y)))
			{
				outer.Add(new Vector2Data(x, y));
			}
		}
	}

	public bool CheckDoorIsCorrect(Vector2Data accessPoint, FourDir dir)
	{
		switch (dir)
		{
		case FourDir.Up:
			if (allTileList[0].Contains(accessPoint + new Vector2Data(-2f, 0f)) && allTileList[0].Contains(accessPoint + new Vector2Data(-1f, 0f)) && allTileList[0].Contains(accessPoint + new Vector2Data(0f, 0f)) && allTileList[0].Contains(accessPoint + new Vector2Data(1f, 0f)) && allTileList[0].Contains(accessPoint + new Vector2Data(2f, 0f)) && allTileList[0].Contains(accessPoint + new Vector2Data(3f, 0f)) && !allTileList[0].Contains(accessPoint + new Vector2Data(-2f, 1f)) && !allTileList[0].Contains(accessPoint + new Vector2Data(-1f, 1f)) && !allTileList[0].Contains(accessPoint + new Vector2Data(0f, 1f)) && !allTileList[0].Contains(accessPoint + new Vector2Data(1f, 1f)) && !allTileList[0].Contains(accessPoint + new Vector2Data(2f, 1f)) && !allTileList[0].Contains(accessPoint + new Vector2Data(3f, 1f)))
			{
				return true;
			}
			return false;
		case FourDir.Right:
			if (allTileList[0].Contains(accessPoint + new Vector2Data(0f, 0f)) && allTileList[0].Contains(accessPoint + new Vector2Data(0f, 1f)) && !allTileList[0].Contains(accessPoint + new Vector2Data(1f, 0f)) && !allTileList[0].Contains(accessPoint + new Vector2Data(1f, 1f)))
			{
				return true;
			}
			return false;
		case FourDir.Down:
			if (allTileList[0].Contains(accessPoint + new Vector2Data(0f, 0f)) && allTileList[0].Contains(accessPoint + new Vector2Data(1f, 0f)) && !allTileList[0].Contains(accessPoint + new Vector2Data(0f, -1f)) && !allTileList[0].Contains(accessPoint + new Vector2Data(1f, -1f)))
			{
				return true;
			}
			return false;
		case FourDir.Left:
			if (allTileList[0].Contains(accessPoint + new Vector2Data(0f, 0f)) && allTileList[0].Contains(accessPoint + new Vector2Data(0f, 1f)) && !allTileList[0].Contains(accessPoint + new Vector2Data(-1f, 0f)) && !allTileList[0].Contains(accessPoint + new Vector2Data(-1f, 1f)))
			{
				return true;
			}
			return false;
		default:
			Debug.LogError(dir);
			return false;
		}
	}

	public bool CheckExtraDoorIsCorrect(Vector2Data extraDoorPoint)
	{
		if (allTileList[0].Contains(extraDoorPoint + new Vector2Data(-1f, 0f)) && allTileList[0].Contains(extraDoorPoint + new Vector2Data(0f, 0f)) && allTileList[0].Contains(extraDoorPoint + new Vector2Data(1f, 0f)) && allTileList[0].Contains(extraDoorPoint + new Vector2Data(2f, 0f)) && !allTileList[0].Contains(extraDoorPoint + new Vector2Data(-1f, 1f)) && !allTileList[0].Contains(extraDoorPoint + new Vector2Data(0f, 1f)) && !allTileList[0].Contains(extraDoorPoint + new Vector2Data(1f, 1f)) && !allTileList[0].Contains(extraDoorPoint + new Vector2Data(2f, 1f)))
		{
			return true;
		}
		return false;
	}
}
You are not using the latest version of the tool, please update.
Latest version is '11.3.0.10298' (yours is '9.0.0.7889')

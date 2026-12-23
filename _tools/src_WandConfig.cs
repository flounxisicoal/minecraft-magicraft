using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Newtonsoft.Json;
using UnityEngine;

[Serializable]
public class WandConfig
{
	public class Initializer : DataMgr.ConfigInitializer<WandConfig>
	{
		public override void ApplyResult(List<WandConfig> result)
		{
			list = result;
			dic = new Dictionary<int, WandConfig>();
			foreach (WandConfig item in list)
			{
				dic.Add(item.id, item);
			}
		}
	}

	public static Dictionary<int, WandConfig> dic;

	public static List<WandConfig> list;

	public int id;

	public int priceCoin;

	public int priceHP;

	public string icon;

	public string iconH;

	public int dropStage;

	public float shootInterval;

	public float coolDown;

	public float angle;

	public int maxMP;

	public int mpRecovery;

	public int shootCount;

	public int costCorrection;

	public float criticalChance;

	public float damageCorrection;

	public bool[] normalSlotIsLock;

	public bool[] postSlotIsLock;

	public SlotData[] normalSlots;

	public SlotData[] postSlots;

	public WandAbility specialAbility;

	[JsonIgnore]
	internal bool HoverOrbManaWaitingForFull;

	[JsonIgnore]
	internal bool HoverOrbSpikesWaitingForFull;

	public float PostslotMoveChargeRatio;

	public float PostslotKillEnemyChargeRatio;

	public float PostslotSpellHitChargeRatio;

	public float PostslotStandChargeRatio;

	public float PostslotCastSpellChargeRatio;

	public float PostslotHighDamageChargeRatio;

	public float PostslotCriticalHitChargeRatio;

	public float PostslotTakeDamageChargeRatio;

	public float PostslotTimeChargeRatio;

	public bool[] transIntoPostslotLockData = Array.Empty<bool>();

	[JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
	public int? postSlotCountBeforeSolidification;

	public int int1;

	public int int2;

	public int int3;

	public float float1;

	public float float2;

	public float float3;

	public WandPostSlotTriggerType postSlotTriggerType { get; set; }

	public float PostSlotTriggerChargeRatio { get; set; }

	public SlotData[] transIntoPostslotData { get; set; } = Array.Empty<SlotData>();

	internal int NormalSlotCountBeforeConversions => normalSlots.Length + transIntoPostslotData.Length - postSlotCountBeforeSolidification.GetValueOrDefault();

	public List<SlotData> AllfieldSharedSpellList { get; set; } = new List<SlotData>();

	public static WandConfig GetConfig(int id)
	{
		if (!dic.ContainsKey(id))
		{
			Debug.LogError("No ID:" + id);
		}
		WandConfig wandConfig = dic[id].Copy();
		wandConfig.ApplyCurrentModeSpellReplacements();
		return wandConfig;
	}

	public void ApplyCurrentModeSpellReplacements()
	{
		if (GameMgr.InEndlessMode)
		{
			SlotData[] array = normalSlots;
			for (int i = 0; i < array.Length; i++)
			{
				array[i]?.ApplyCurrentModeReplacement();
			}
			array = postSlots;
			for (int i = 0; i < array.Length; i++)
			{
				array[i]?.ApplyCurrentModeReplacement();
			}
		}
	}

	public WandConfig Copy()
	{
		WandConfig obj = new WandConfig
		{
			id = id,
			priceCoin = priceCoin,
			priceHP = priceHP,
			icon = icon,
			iconH = iconH,
			dropStage = dropStage,
			shootInterval = shootInterval,
			coolDown = coolDown,
			angle = angle,
			maxMP = maxMP,
			mpRecovery = mpRecovery,
			shootCount = shootCount,
			costCorrection = costCorrection,
			criticalChance = criticalChance,
			damageCorrection = damageCorrection,
			specialAbility = specialAbility,
			PostslotMoveChargeRatio = PostslotMoveChargeRatio,
			PostslotKillEnemyChargeRatio = PostslotKillEnemyChargeRatio,
			PostslotSpellHitChargeRatio = PostslotSpellHitChargeRatio,
			PostslotStandChargeRatio = PostslotStandChargeRatio,
			PostslotCastSpellChargeRatio = PostslotCastSpellChargeRatio,
			PostslotHighDamageChargeRatio = PostslotHighDamageChargeRatio,
			PostslotCriticalHitChargeRatio = PostslotCriticalHitChargeRatio,
			PostslotTakeDamageChargeRatio = PostslotTakeDamageChargeRatio,
			PostslotTimeChargeRatio = PostslotTimeChargeRatio,
			normalSlotIsLock = normalSlotIsLock.Copy(),
			postSlotIsLock = postSlotIsLock.Copy(),
			normalSlots = normalSlots.Bag_DeepCopy(),
			postSlots = postSlots.Bag_DeepCopy()
		};
		int count = transIntoPostslotData.Length;
		obj.transIntoPostslotData = obj.postSlots.Take(count).ToArray();
		obj.transIntoPostslotLockData = obj.postSlotIsLock.Take(count).ToArray();
		obj.postSlotCountBeforeSolidification = postSlotCountBeforeSolidification;
		obj.postSlotTriggerType = postSlotTriggerType;
		obj.PostSlotTriggerChargeRatio = PostSlotTriggerChargeRatio;
		obj.int1 = int1;
		obj.int2 = int2;
		obj.int3 = int3;
		obj.float1 = float1;
		obj.float2 = float2;
		obj.float3 = float3;
		return obj;
	}

	public int GetShootDirectionCount()
	{
		return specialAbility switch
		{
			WandAbility.FourDirShoot => 4, 
			WandAbility.ThreeDirShoot => 3, 
			_ => 1, 
		};
	}

	public float GetShootDirectionAngle(int index, bool wandSpirit = false)
	{
		if (specialAbility == WandAbility.FourDirShoot)
		{
			return 90f * (float)index + (wandSpirit ? 0f : 135f);
		}
		return 360f * (float)index / (float)GetShootDirectionCount();
	}

	internal static int GetPostSlotBoundary(SlotData[] slots, int normalCount)
	{
		for (int i = 0; i < normalCount; i++)
		{
			SlotData slotData = slots[i];
			if (slotData != null && !slotData.isSealSlot && slotData.GetFinalConfig().IsPostSlotBreaker)
			{
				return i;
			}
		}
		return normalCount;
	}

	internal (int Normal, int Post) GetSlotCapacityModifiers()
	{
		return GetSlotCapacityModifiers(normalSlots, postSlots, postSlotCountBeforeSolidification);
	}

	internal static (int Normal, int Post) GetSlotCapacityModifiers(SlotData[] normal, SlotData[] post, int? solidifiedPostCount)
	{
		int num = normal.Length - solidifiedPostCount.GetValueOrDefault();
		int extraNormal = 0;
		int extraPost = 0;
		for (int i = 0; i < normal.Length; i++)
		{
			SlotData slotData = normal[i];
			if (slotData != null && !slotData.isSealSlot)
			{
				Add(slotData.GetFinalConfig(), i >= num);
			}
		}
		foreach (SlotData slotData2 in post)
		{
			if (slotData2 != null && !slotData2.isSealSlot)
			{
				Add(slotData2.GetFinalConfig(), fromPost: true);
			}
		}
		return (Normal: extraNormal, Post: extraPost);
		void Add(SpellConfig spell, bool fromPost)
		{
			if (fromPost && spell.abilityType != SpellAbilityType.PostSlotSolidifier)
			{
				extraPost += spell.slotNumModifyValue;
			}
			else
			{
				extraNormal += spell.slotNumModifyValue;
			}
		}
	}

	public (int Count, long Mana) GetPostSlotSolidification()
	{
		if (!postSlotCountBeforeSolidification.HasValue)
		{
			return default((int, long));
		}
		int num = normalSlots.Length - GetPostSlotBoundary(normalSlots, NormalSlotCountBeforeConversions);
		if (num == 0)
		{
			return default((int, long));
		}
		long num2 = 0L;
		SlotData[] array = normalSlots;
		foreach (SlotData slotData in array)
		{
			if (slotData != null && !slotData.isSealSlot)
			{
				SpellConfig finalConfig = slotData.GetFinalConfig();
				if (finalConfig.abilityType == SpellAbilityType.PostSlotSolidifier)
				{
					num2 += finalConfig.int1;
				}
			}
		}
		return (Count: num, Mana: num * num2);
	}

	public void OnLoadedAfter()
	{
		ProcessSlotCost(normalSlots);
		ProcessSlotCost(postSlots);
		static void ProcessSlotCost(SlotData[] slots)
		{
			for (int i = 0; i < slots.Length; i++)
			{
				if (slots[i] != null)
				{
					int slotCost = slots[i].GetFinalConfig().slotCost;
					if (slotCost > 1)
					{
						for (int j = 0; j < slotCost - 1; j++)
						{
							slots[i + j + 1] = new SlotData
							{
								sealSlotOwner = slots[i]
							};
						}
						i += slotCost - 1;
					}
				}
			}
		}
	}

	public int GetPrice()
	{
		int num = priceCoin;
		for (int i = 0; i < normalSlots.Length; i++)
		{
			if (normalSlots[i] != null && !normalSlots[i].isSealSlot)
			{
				num = ((!normalSlotIsLock[i]) ? (num + SpellConfig.dic[normalSlots[i].id].priceCoin) : (num + Mathf.FloorToInt((float)SpellConfig.dic[normalSlots[i].id].priceCoin / 2f)));
			}
		}
		for (int j = 0; j < postSlots.Length; j++)
		{
			if (postSlots[j] != null && !postSlots[j].isSealSlot)
			{
				num = ((!postSlotIsLock[j]) ? (num + SpellConfig.dic[postSlots[j].id].priceCoin) : (num + Mathf.FloorToInt((float)SpellConfig.dic[postSlots[j].id].priceCoin / 2f)));
			}
		}
		return num;
	}

	public float GetWandScatter()
	{
		float num = angle;
		if (PlayerMgr.Inst.ItemCtrller.curseCfg_ScatterAdd != null)
		{
			num += (float)PlayerMgr.Inst.ItemCtrller.curseCfg_ScatterAdd.int1.result;
		}
		return num;
	}

	public int GetPriceHP()
	{
		return priceHP;
	}

	public string GetName()
	{
		return (id + 5000000).GetText();
	}

	public List<SlotData> GetSharedSpellFromTargetList(SlotData[] sourseData)
	{
		List<SlotData> list = new List<SlotData>();
		foreach (SlotData slotData in sourseData)
		{
			if (slotData == null || !slotData.isAllFieldSharedSpell)
			{
				break;
			}
			list.Add(slotData);
		}
		return list;
	}

	public List<SlotData> GetSharedSpellList()
	{
		List<SlotData> obj = new List<SlotData>();
		obj.AddRange(GetSharedSpellFromTargetList(normalSlots));
		obj.AddRange(GetSharedSpellFromTargetList(postSlots));
		return obj;
	}

	public bool IsAllfieldSharedSpellSame(List<SlotData> data)
	{
		AllfieldSharedSpellList = GetSharedSpellList();
		if (data.Count != AllfieldSharedSpellList.Count)
		{
			return false;
		}
		for (int i = 0; i < AllfieldSharedSpellList.Count; i++)
		{
			if (data[i].id != AllfieldSharedSpellList[i].id)
			{
				return false;
			}
			if (data[i].GetConfigIgnoreMimic().abilityType != SpellAbilityType.Mimic && data[i].mimicSpellID != AllfieldSharedSpellList[i].mimicSpellID)
			{
				return false;
			}
		}
		return true;
	}

	public float GetPostSlotFinalChargeRatio()
	{
		return PlayerMgr.Inst.GetPostSlotChargeEfficiency(this);
	}

	public string GetPostSlotDesc()
	{
		StringBuilder stringBuilder = new StringBuilder();
		DataTextColorType type = DataTextColorType.Default;
		if (GetPostSlotFinalChargeRatio() > 1f)
		{
			type = DataTextColorType.Green;
		}
		if (GetPostSlotFinalChargeRatio() < 1f)
		{
			type = DataTextColorType.Red;
		}
		if (PostslotKillEnemyChargeRatio > 0f)
		{
			string source = GeneralTool.FormatWandValue(PostslotKillEnemyChargeRatio * GetPostSlotFinalChargeRatio(), 1);
			stringBuilder.StartField().Append(TextMgr.str_DescPrefixSquareSpace + 1001001.GetText());
			stringBuilder = stringBuilder.Replace("PostSlotTriggerChargeRatio", TextProcesser.GetColorText(source, type));
		}
		if (PostslotMoveChargeRatio > 0f)
		{
			string source2 = GeneralTool.FormatWandValue(PostslotMoveChargeRatio * GetPostSlotFinalChargeRatio(), 1);
			stringBuilder.StartField().Append(TextMgr.str_DescPrefixSquareSpace + 1001002.GetText());
			stringBuilder = stringBuilder.Replace("PostSlotTriggerChargeRatio", TextProcesser.GetColorText(source2, type));
		}
		if (PostslotStandChargeRatio > 0f)
		{
			string source3 = GeneralTool.FormatWandValue(PostslotStandChargeRatio * GetPostSlotFinalChargeRatio(), 1);
			stringBuilder.StartField().Append(TextMgr.str_DescPrefixSquareSpace + 1001004.GetText());
			stringBuilder = stringBuilder.Replace("PostSlotTriggerChargeRatio", TextProcesser.GetColorText(source3, type));
		}
		if (PostslotHighDamageChargeRatio > 0f)
		{
			string source4 = GeneralTool.FormatWandValue(PostslotHighDamageChargeRatio * GetPostSlotFinalChargeRatio(), 1);
			stringBuilder.StartField().Append(TextMgr.str_DescPrefixSquareSpace + 1001006.GetText());
			stringBuilder = stringBuilder.Replace("DamageThreshold", 45.ToString());
			stringBuilder = stringBuilder.Replace("PostSlotTriggerChargeRatio", TextProcesser.GetColorText(source4, type));
		}
		if (PostslotTakeDamageChargeRatio > 0f)
		{
			string source5 = GeneralTool.FormatWandValue(PostslotTakeDamageChargeRatio * GetPostSlotFinalChargeRatio(), 1);
			stringBuilder.StartField().Append(TextMgr.str_DescPrefixSquareSpace + 1001008.GetText());
			stringBuilder = stringBuilder.Replace("PostSlotTriggerChargeRatio", TextProcesser.GetColorText(source5, type));
		}
		if (PostslotSpellHitChargeRatio > 0f)
		{
			string source6 = GeneralTool.FormatWandValue(PostslotSpellHitChargeRatio * GetPostSlotFinalChargeRatio(), 1);
			stringBuilder.StartField().Append(TextMgr.str_DescPrefixSquareSpace + 1001003.GetText());
			stringBuilder = stringBuilder.Replace("PostSlotTriggerChargeRatio", TextProcesser.GetColorText(source6, type));
		}
		if (PostslotCriticalHitChargeRatio > 0f)
		{
			string source7 = GeneralTool.FormatWandValue(PostslotCriticalHitChargeRatio * GetPostSlotFinalChargeRatio(), 1);
			stringBuilder.StartField().Append(TextMgr.str_DescPrefixSquareSpace + 1001007.GetText());
			stringBuilder = stringBuilder.Replace("PostSlotTriggerChargeRatio", TextProcesser.GetColorText(source7, type));
		}
		if (PostslotCastSpellChargeRatio > 0f)
		{
			string source8 = GeneralTool.FormatWandValue(PostslotCastSpellChargeRatio * GetPostSlotFinalChargeRatio(), 1);
			stringBuilder.StartField().Append(TextMgr.str_DescPrefixSquareSpace + 1001005.GetText());
			stringBuilder = stringBuilder.Replace("PostSlotTriggerChargeRatio", TextProcesser.GetColorText(source8, type));
		}
		if (PostslotTimeChargeRatio > 0f)
		{
			string source9 = GeneralTool.FormatWandValue(PostslotTimeChargeRatio * GetPostSlotFinalChargeRatio(), 1);
			stringBuilder.StartField().Append(TextMgr.str_DescPrefixSquareSpace + 1001009.GetText());
			stringBuilder = stringBuilder.Replace("PostSlotTriggerChargeRatio", TextProcesser.GetColorText(source9, type));
		}
		return stringBuilder.ToString();
	}

	public void ResetPostSlot()
	{
		PostslotMoveChargeRatio = 0f;
		PostslotKillEnemyChargeRatio = 0f;
		PostslotSpellHitChargeRatio = 0f;
		PostslotStandChargeRatio = 0f;
		PostslotCastSpellChargeRatio = 0f;
		PostslotHighDamageChargeRatio = 0f;
		PostslotCriticalHitChargeRatio = 0f;
		PostslotTakeDamageChargeRatio = 0f;
		PostslotTimeChargeRatio = 0f;
		if (postSlotCountBeforeSolidification.HasValue)
		{
			postSlotTriggerType = (WandPostSlotTriggerType)0;
			return;
		}
		WandConfig wandConfig = dic[id];
		switch (wandConfig.postSlotTriggerType)
		{
		case WandPostSlotTriggerType.KillEnemy:
			postSlotTriggerType = WandPostSlotTriggerType.KillEnemy;
			PostslotKillEnemyChargeRatio = wandConfig.PostSlotTriggerChargeRatio;
			break;
		case WandPostSlotTriggerType.MoveDistance:
			postSlotTriggerType = WandPostSlotTriggerType.MoveDistance;
			PostslotMoveChargeRatio = wandConfig.PostSlotTriggerChargeRatio;
			break;
		case WandPostSlotTriggerType.SpellHit:
			postSlotTriggerType = WandPostSlotTriggerType.SpellHit;
			PostslotSpellHitChargeRatio = wandConfig.PostSlotTriggerChargeRatio;
			break;
		case WandPostSlotTriggerType.Stand:
			postSlotTriggerType = WandPostSlotTriggerType.Stand;
			PostslotStandChargeRatio = wandConfig.PostSlotTriggerChargeRatio;
			break;
		case WandPostSlotTriggerType.CastSpell:
			postSlotTriggerType = WandPostSlotTriggerType.CastSpell;
			PostslotCastSpellChargeRatio = wandConfig.PostSlotTriggerChargeRatio;
			break;
		case WandPostSlotTriggerType.HighDamage:
			postSlotTriggerType = WandPostSlotTriggerType.HighDamage;
			PostslotHighDamageChargeRatio = wandConfig.PostSlotTriggerChargeRatio;
			break;
		case WandPostSlotTriggerType.CriticalHit:
			postSlotTriggerType = WandPostSlotTriggerType.CriticalHit;
			PostslotCriticalHitChargeRatio = wandConfig.PostSlotTriggerChargeRatio;
			break;
		case WandPostSlotTriggerType.TakeDamage:
			postSlotTriggerType = WandPostSlotTriggerType.TakeDamage;
			PostslotTakeDamageChargeRatio = wandConfig.PostSlotTriggerChargeRatio;
			break;
		case WandPostSlotTriggerType.Time:
			postSlotTriggerType = WandPostSlotTriggerType.Time;
			PostslotTimeChargeRatio = wandConfig.PostSlotTriggerChargeRatio;
			break;
		}
	}

	public void UpdatePostSlotType()
	{
		if (postSlots.Length != 0)
		{
			int num = 0;
			if (PostslotKillEnemyChargeRatio > 0f)
			{
				num++;
				postSlotTriggerType = WandPostSlotTriggerType.KillEnemy;
			}
			if (PostslotMoveChargeRatio > 0f)
			{
				num++;
				postSlotTriggerType = WandPostSlotTriggerType.MoveDistance;
			}
			if (PostslotStandChargeRatio > 0f)
			{
				num++;
				postSlotTriggerType = WandPostSlotTriggerType.Stand;
			}
			if (PostslotHighDamageChargeRatio > 0f)
			{
				num++;
				postSlotTriggerType = WandPostSlotTriggerType.HighDamage;
			}
			if (PostslotTakeDamageChargeRatio > 0f)
			{
				num++;
				postSlotTriggerType = WandPostSlotTriggerType.TakeDamage;
			}
			if (PostslotCriticalHitChargeRatio > 0f)
			{
				num++;
				postSlotTriggerType = WandPostSlotTriggerType.CriticalHit;
			}
			if (PostslotSpellHitChargeRatio > 0f)
			{
				num++;
				postSlotTriggerType = WandPostSlotTriggerType.SpellHit;
			}
			if (PostslotCastSpellChargeRatio > 0f)
			{
				num++;
				postSlotTriggerType = WandPostSlotTriggerType.CastSpell;
			}
			if (PostslotTimeChargeRatio > 0f)
			{
				num++;
				postSlotTriggerType = WandPostSlotTriggerType.Time;
			}
			if (num > 1)
			{
				postSlotTriggerType = WandPostSlotTriggerType.Mix;
			}
		}
	}

	public Sprite GetPostSlotIcon()
	{
		UpdatePostSlotType();
		switch (postSlotTriggerType)
		{
		case WandPostSlotTriggerType.KillEnemy:
			if (GameMgr.IsHarmony_Static)
			{
				return ABResources.LoadAsset<Sprite>("Textures/WandPostSlotIcons/DeathChargeH");
			}
			return ABResources.LoadAsset<Sprite>("Textures/WandPostSlotIcons/DeathCharge");
		case WandPostSlotTriggerType.MoveDistance:
			return ABResources.LoadAsset<Sprite>("Textures/WandPostSlotIcons/MoveCharge");
		case WandPostSlotTriggerType.SpellHit:
			return ABResources.LoadAsset<Sprite>("Textures/WandPostSlotIcons/SpellHitCharge");
		case WandPostSlotTriggerType.Stand:
			return ABResources.LoadAsset<Sprite>("Textures/WandPostSlotIcons/StandCharge");
		case WandPostSlotTriggerType.CastSpell:
			return ABResources.LoadAsset<Sprite>("Textures/WandPostSlotIcons/CastSpellCharge");
		case WandPostSlotTriggerType.HighDamage:
			return ABResources.LoadAsset<Sprite>("Textures/WandPostSlotIcons/HighDamage");
		case WandPostSlotTriggerType.CriticalHit:
			return ABResources.LoadAsset<Sprite>("Textures/WandPostSlotIcons/CriticalHit");
		case WandPostSlotTriggerType.TakeDamage:
			return ABResources.LoadAsset<Sprite>("Textures/WandPostSlotIcons/TakeDamage");
		case WandPostSlotTriggerType.Time:
			return ABResources.LoadAsset<Sprite>("Textures/WandPostSlotIcons/TimeCharge");
		case WandPostSlotTriggerType.Mix:
			return ABResources.LoadAsset<Sprite>("Textures/WandPostSlotIcons/MixCharge");
		default:
			return ABResources.LoadAsset<Sprite>("Textures/WandPostSlotIcons/MixCharge");
		}
	}

	public bool IsSlotLock(WandSlotType type, int index)
	{
		bool[] slotsLockState = GetSlotsLockState(type);
		if (index >= slotsLockState.Length)
		{
			return false;
		}
		return slotsLockState[index];
	}

	public SlotData[] GetValidSlotsData(bool normal, bool post)
	{
		List<SlotData> list = new List<SlotData>();
		if (normal)
		{
			list.AddRange(normalSlots.Where((SlotData e) => e != null && !e.isSealSlot));
		}
		if (post)
		{
			list.AddRange(postSlots.Where((SlotData e) => e != null && !e.isSealSlot));
		}
		return list.ToArray();
	}

	public SlotData[] GetSlotsData(WandSlotType type)
	{
		switch (type)
		{
		case WandSlotType.Normal:
			return normalSlots;
		case WandSlotType.Post:
			return postSlots;
		default:
			Debug.LogError("不应该返回前中后格子以外的类型来着 如果到这里就有错了 检查一下吧");
			return normalSlots;
		}
	}

	public bool[] GetSlotsLockState(WandSlotType type)
	{
		switch (type)
		{
		case WandSlotType.Normal:
			return normalSlotIsLock;
		case WandSlotType.Post:
			return postSlotIsLock;
		default:
			Debug.LogError("不应该返回前中后格子以外的类型来着 如果到这里就有错了 检查一下吧");
			return normalSlotIsLock;
		}
	}

	public void SetSlotsData(WandSlotType type, SlotData[] data)
	{
		switch (type)
		{
		case WandSlotType.Normal:
			normalSlots = data;
			break;
		case WandSlotType.Post:
			postSlots = data;
			break;
		}
	}

	public void SetSlotsLockState(WandSlotType type, bool[] data)
	{
		switch (type)
		{
		case WandSlotType.Normal:
			normalSlotIsLock = data;
			break;
		case WandSlotType.Post:
			postSlotIsLock = data;
			break;
		}
	}

	public float GetExtraMaxMP()
	{
		float num = GetPostSlotSolidification().Mana;
		for (int i = 0; i < normalSlots.Length; i++)
		{
			if (normalSlots[i] != null && !normalSlots[i].isSealSlot && SpellConfig.dic[normalSlots[i].id].abilityType == SpellAbilityType.EmptyContainer)
			{
				num += SpellConfig.dic[normalSlots[i].id].float1;
			}
		}
		for (int j = 0; j < postSlots.Length; j++)
		{
			if (postSlots[j] != null && !postSlots[j].isSealSlot && SpellConfig.dic[postSlots[j].id].abilityType == SpellAbilityType.EmptyContainer)
			{
				num += SpellConfig.dic[postSlots[j].id].float1;
			}
		}
		return num;
	}

	public float GetExtraMPRecovery()
	{
		float num = 0f;
		for (int i = 0; i < normalSlots.Length; i++)
		{
			if (normalSlots[i] != null && !normalSlots[i].isSealSlot && SpellConfig.dic[normalSlots[i].id].abilityType == SpellAbilityType.ManaEssence)
			{
				num += SpellConfig.dic[normalSlots[i].id].float1;
			}
		}
		for (int j = 0; j < postSlots.Length; j++)
		{
			if (postSlots[j] != null && !postSlots[j].isSealSlot && SpellConfig.dic[postSlots[j].id].abilityType == SpellAbilityType.ManaEssence)
			{
				num += SpellConfig.dic[postSlots[j].id].float1;
			}
		}
		return num;
	}

	public float GetExtraShootInterval()
	{
		float num = 0f;
		for (int i = 0; i < normalSlots.Length; i++)
		{
			if (normalSlots[i] != null && !normalSlots[i].isSealSlot)
			{
				num += SpellConfig.dic[normalSlots[i].id].shootIntervalAddSubRevise;
			}
		}
		for (int j = 0; j < postSlots.Length; j++)
		{
			if (postSlots[j] != null && !postSlots[j].isSealSlot)
			{
				num += SpellConfig.dic[postSlots[j].id].shootIntervalAddSubRevise;
			}
		}
		return num;
	}

	public float GetExtraCoolDown()
	{
		float num = 0f;
		for (int i = 0; i < normalSlots.Length; i++)
		{
			if (normalSlots[i] != null && !normalSlots[i].isSealSlot)
			{
				num += SpellConfig.dic[normalSlots[i].id].coolDownAddSubRevise;
			}
		}
		for (int j = 0; j < postSlots.Length; j++)
		{
			if (postSlots[j] != null && !postSlots[j].isSealSlot)
			{
				num += SpellConfig.dic[postSlots[j].id].coolDownAddSubRevise;
			}
		}
		return num;
	}

	public float GetCoolDownRatio()
	{
		float num = 1f;
		for (int i = 0; i < normalSlots.Length; i++)
		{
			if (normalSlots[i] != null && !normalSlots[i].isSealSlot)
			{
				num *= SpellConfig.dic[normalSlots[i].id].coolDownRatio;
			}
		}
		for (int j = 0; j < postSlots.Length; j++)
		{
			if (postSlots[j] != null && !postSlots[j].isSealSlot)
			{
				num *= SpellConfig.dic[postSlots[j].id].coolDownRatio;
			}
		}
		return num;
	}

	public string GetInfo()
	{
		StringBuilder stringBuilder = new StringBuilder();
		if (GetWandScatter() > 0f)
		{
			stringBuilder.Append(TextMgr.str_DescPrefixSquareSpace + 14000206.GetText(forceApplyAlogia: true) + ": +" + GetWandScatter() + "°");
		}
		else if (GetWandScatter() < 0f)
		{
			stringBuilder.Append(TextMgr.str_DescPrefixSquareSpace + 14000206.GetText(forceApplyAlogia: true) + ": " + GetWandScatter() + "°");
		}
		if (shootCount > 1)
		{
			if (stringBuilder.Length != 0)
			{
				stringBuilder.Append("\n");
			}
			stringBuilder.Append(TextMgr.str_DescPrefixSquareSpace + 14000207.GetText(forceApplyAlogia: true) + ": " + shootCount);
		}
		if (costCorrection != 100)
		{
			if (stringBuilder.Length != 0)
			{
				stringBuilder.Append("\n");
			}
			stringBuilder.Append(TextMgr.str_DescPrefixSquareSpace + 14000305.GetText(forceApplyAlogia: true) + ": ×" + GeneralTool.FormatMultiplier((double)costCorrection / 100.0));
		}
		if (criticalChance != 0f)
		{
			if (stringBuilder.Length != 0)
			{
				stringBuilder.Append("\n");
			}
			if (criticalChance > 0f)
			{
				stringBuilder.Append(TextMgr.str_DescPrefixSquareSpace + 14000307.GetText(forceApplyAlogia: true) + ": +" + criticalChance + "%");
			}
			else if (criticalChance < 0f)
			{
				stringBuilder.Append(TextMgr.str_DescPrefixSquareSpace + 14000307.GetText(forceApplyAlogia: true) + ": " + criticalChance + "%");
			}
		}
		if (damageCorrection != 100f)
		{
			if (stringBuilder.Length != 0)
			{
				stringBuilder.Append("\n");
			}
			stringBuilder.Append(TextMgr.str_DescPrefixSquareSpace + 14000308.GetText(forceApplyAlogia: true) + ": ×" + GeneralTool.FormatFinalDamageMultiplier((double)damageCorrection / 100.0));
		}
		string text = (id + 5100000).GetText();
		if (text != "")
		{
			if (stringBuilder.Length != 0)
			{
				stringBuilder.Append("\n");
			}
			stringBuilder.Append(TextMgr.str_DescPrefixSquareSpace + text);
		}
		float num = float2;
		if (specialAbility == WandAbility.HealNearByTeammate)
		{
			num *= 1f + PlayerMgr.Inst.ExtraRadiusOfInfluence(isSpell: false);
		}
		if (text != null && text.Contains("&Multiplier", StringComparison.Ordinal))
		{
			double num2 = ((specialAbility == WandAbility.BorrowOtherWandsMana) ? ((double)float1) : ((double)float1 / 100.0));
			stringBuilder.Replace("float1&Multiplier", GeneralTool.FormatMultiplier(num2));
			stringBuilder.Replace("float2&Multiplier", GeneralTool.FormatMultiplier((double)num / 100.0));
		}
		stringBuilder = stringBuilder.Replace("\\", "\n" + TextMgr.str_DescPrefixSquareSpace);
		stringBuilder = stringBuilder.Replace("int1", int1.ToString());
		stringBuilder = stringBuilder.Replace("int2", int2.ToString());
		stringBuilder = stringBuilder.Replace("int3", int2.ToString());
		stringBuilder = stringBuilder.Replace("float1", float1.ToString());
		stringBuilder = stringBuilder.Replace("float2", num.ToString());
		stringBuilder = stringBuilder.Replace("float3", float3.ToString());
		if (postSlots.Length != 0)
		{
			if (stringBuilder.Length != 0)
			{
				stringBuilder.Append("\n");
			}
			CheckPostSlotChargeData();
			stringBuilder.Append(GetPostSlotDesc());
		}
		return stringBuilder.ToString();
	}

	public void CheckPostSlotChargeData()
	{
		if (postSlots.Length != 0 && PostslotKillEnemyChargeRatio <= 0f && PostslotStandChargeRatio <= 0f && PostslotMoveChargeRatio <= 0f && PostslotSpellHitChargeRatio <= 0f && PostslotCriticalHitChargeRatio <= 0f && PostslotTakeDamageChargeRatio <= 0f && PostslotTimeChargeRatio <= 0f && PostslotCastSpellChargeRatio <= 0f)
		{
			ResetPostSlot();
		}
	}

	public string GetIconPath()
	{
		if (GameMgr.IsHarmony_Static && iconH != null && iconH != "")
		{
			return "Textures/WandIcons/" + iconH;
		}
		return "Textures/WandIcons/" + icon;
	}

	public static List<int> GetCanDropWandIDs()
	{
		List<int> list = new List<int>();
		for (int i = 0; i < WandConfig.list.Count; i++)
		{
			if (0 < WandConfig.list[i].dropStage && WandConfig.list[i].dropStage < 10)
			{
				list.Add(WandConfig.list[i].id);
			}
		}
		return list;
	}
}
You are not using the latest version of the tool, please update.
Latest version is '11.3.0.10298' (yours is '9.0.0.7889')

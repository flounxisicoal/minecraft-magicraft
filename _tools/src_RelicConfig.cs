using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using Newtonsoft.Json;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.UI;

public class RelicConfig
{
	public class Initializer : DataMgr.ConfigInitializer<RelicConfig>
	{
		public override void ApplyResult(List<RelicConfig> result)
		{
			_list = new List<RelicConfig>();
			_list2 = new List<RelicConfig>();
			_dic = new Dictionary<int, RelicConfig>();
			_endlessRelicDic = new Dictionary<int, RelicConfig>();
			Dictionary<int, RelicConfig> dictionary = new Dictionary<int, RelicConfig>();
			if (!JIHCHGBJDKK.JHELNNPFGNC && !GameMgr.IsMobile_Static)
			{
				_list = new List<RelicConfig>();
				int num = (result.Count + 1) / 2;
				for (int i = 0; i < result.Count; i++)
				{
					if (i < num || IDMgr.IsFallbackRelic(result[i].id))
					{
						_list.Add(result[i]);
					}
				}
			}
			else
			{
				foreach (RelicConfig item in result)
				{
					int id;
					if (!JIHCHGBJDKK.FECPFDGFIIG && GameMgr.IsMobile_Static)
					{
						id = item.id;
						if (id == 938 || id == 961 || id == 962 || id == 963 || id == 964 || id == 965 || id == 966 || id == 967)
						{
							item.dropType = ItemDropType.None;
						}
					}
					if (item.id < 1000)
					{
						if (item.EndlessReplaceID == -1)
						{
							item.galleryShowType = GalleryShowType.BanedInEndless;
						}
						_list.Add(item);
						_list2.Add(item);
						continue;
					}
					id = item.id;
					if (id >= 1000 && id <= 9999)
					{
						item.galleryShowType = GalleryShowType.OnlyInEndless;
						_list.Add(item);
						_list2.Add(item);
					}
					else
					{
						RelicConfig relicConfig = item.Copy();
						relicConfig.id -= 10000;
						relicConfig.galleryShowType = GalleryShowType.ChangedInEndless;
						dictionary.Add(relicConfig.id, relicConfig);
					}
				}
			}
			for (int j = 0; j < _list2.Count; j++)
			{
				RelicConfig relicConfig2 = _list2[j];
				RelicConfig value;
				RelicConfig relicConfig3 = (dictionary.TryGetValue(relicConfig2.id, out value) ? value : ((RelicConfig)relicConfig2.MemberwiseClone()));
				relicConfig3.EndlessReplaceID = relicConfig2.EndlessReplaceID;
				relicConfig3.maxCount = relicConfig3.EndlessMaxCount;
				_list2[j] = relicConfig3;
			}
			HashSet<int> hashSet = new HashSet<int>();
			if (GameMgr.IsHarmony_Static)
			{
				hashSet.Add(6);
				hashSet.Add(7);
				hashSet.Add(8);
				hashSet.Add(10);
				hashSet.Add(37);
				hashSet.Add(48);
				hashSet.Add(60);
				hashSet.Add(937);
			}
			foreach (RelicConfig item2 in _list)
			{
				if (GameMgr.IsMobile_Static && item2.id == 11)
				{
					item2.dropType = ItemDropType.Common;
				}
				if (hashSet.Contains(item2.id))
				{
					item2.skinName = "";
				}
				_dic.Add(item2.id, item2);
			}
			foreach (RelicConfig item3 in _list2)
			{
				if (GameMgr.IsMobile_Static && item3.id == 11)
				{
					item3.dropType = ItemDropType.Common;
				}
				if (hashSet.Contains(item3.id))
				{
					item3.skinName = "";
				}
				_endlessRelicDic.Add(item3.id, item3);
			}
		}
	}

	public enum GalleryShowType
	{
		Normal,
		OnlyInEndless,
		BanedInEndless,
		ChangedInEndless
	}

	public GalleryShowType galleryShowType;

	public int descID;

	public int nameID;

	public static Dictionary<int, RelicConfig> _dic;

	public static Dictionary<int, RelicConfig> _endlessRelicDic;

	public static List<RelicConfig> _list;

	public static List<RelicConfig> _list2;

	public int id;

	public string iconH;

	public int priceCoin;

	public int priceHP;

	public int maxCount;

	public int EndlessMaxCount;

	public ItemDropType dropType;

	public RelicAbilityType abilityType;

	public string skinName;

	public bool needActivate;

	public string skinNameTvMan;

	public string skinNameTomato;

	public string skinNameFrog;

	public string skinNameHalloween;

	public string skinNameDave;

	public string skinNameChristmas;

	public string skinNameSpring;

	public string skinNameLC2;

	public ItemAbilityInt int1;

	public ItemAbilityInt int2;

	public ItemAbilityInt int3;

	public ItemAbilityFloat float1;

	public ItemAbilityFloat float2;

	public ItemAbilityFloat float3;

	public int redRune;

	public int greenRune;

	public int blueRune;

	public int EndlessReplaceID;

	public int level = 1;

	public int intTimer;

	public float floatTimer;

	public static Dictionary<int, RelicConfig> dic
	{
		get
		{
			if (GameMgr.InEndlessMode)
			{
				return _endlessRelicDic;
			}
			return _dic;
		}
		private set
		{
			_dic = value;
		}
	}

	public static List<RelicConfig> list
	{
		get
		{
			if (GameMgr.InEndlessMode)
			{
				return _list2;
			}
			return _list;
		}
		private set
		{
			_list = value;
		}
	}

	[JsonIgnore]
	public ItemDropType Rarity => id switch
	{
		997 => ItemDropType.Common, 
		998 => ItemDropType.Rare, 
		999 => ItemDropType.Epic, 
		1006 => ItemDropType.Special, 
		_ => dropType, 
	};

	internal bool IsEndlessGalleryExclusive => galleryShowType == GalleryShowType.OnlyInEndless;

	public static bool HasItemCtrl
	{
		get
		{
			if (PlayerMgr.Inst != null)
			{
				return PlayerMgr.Inst.ItemCtrller != null;
			}
			return false;
		}
	}

	public static bool CanUseRelicIOU
	{
		get
		{
			if (HasItemCtrl && PlayerMgr.Inst.ItemCtrller.relicCfg_IOU != null && (!GameMgr.InEndlessMode || (GameMgr.InEndlessMode && PlayerMgr.Inst.ItemCtrller.relicCfg_IOU.intTimer > 0)))
			{
				return true;
			}
			return false;
		}
	}

	[JsonIgnore]
	public float ReciprocalDecayRatio => GetReciprocalDecayRatio(level, float3.result);

	private bool HasEndlessStackLimitHint => descID == 4110080;

	public static RelicConfig GetConfig(int id)
	{
		if (!dic.ContainsKey(id))
		{
			Debug.LogError("No ID:" + id);
		}
		return dic[id].Copy();
	}

	public RelicConfig Copy()
	{
		return new RelicConfig
		{
			id = id,
			nameID = nameID,
			descID = descID,
			iconH = iconH,
			priceCoin = priceCoin,
			priceHP = priceHP,
			maxCount = maxCount,
			EndlessMaxCount = EndlessMaxCount,
			dropType = dropType,
			abilityType = abilityType,
			skinName = skinName,
			needActivate = needActivate,
			skinNameTvMan = skinNameTvMan,
			skinNameTomato = skinNameTomato,
			skinNameFrog = skinNameFrog,
			skinNameHalloween = skinNameHalloween,
			skinNameDave = skinNameDave,
			skinNameChristmas = skinNameChristmas,
			skinNameSpring = skinNameSpring,
			skinNameLC2 = skinNameLC2,
			int1 = int1,
			int2 = int2,
			int3 = int3,
			float1 = float1,
			float2 = float2,
			float3 = float3,
			redRune = redRune,
			greenRune = greenRune,
			blueRune = blueRune,
			level = level,
			intTimer = intTimer,
			floatTimer = floatTimer
		};
	}

	internal bool IsAvailableForSet(WorldData world)
	{
		switch (abilityType)
		{
		case RelicAbilityType.AutomaticHarpoon:
			return JIHCHGBJDKK.FECPFDGFIIG && world != null && world.selectedSetID == 11;
		case RelicAbilityType.AutomaticSwordReturn:
			return world != null && world.selectedSetID == 7;
		case RelicAbilityType.ExtraSkillUsage:
		case RelicAbilityType.ReduceSkillCD:
			return CanUseSkillUpgradeRelics(world);
		default:
			return true;
		}
	}

	internal static bool CanUseSkillUpgradeRelics(WorldData world)
	{
		bool flag;
		switch (world?.selectedSetID)
		{
		case 7:
		case 9:
			flag = true;
			break;
		default:
			flag = false;
			break;
		}
		if (!flag)
		{
			if (world != null && world.selectedSetID == 6)
			{
				return JIHCHGBJDKK.JHELNNPFGNC;
			}
			return false;
		}
		return true;
	}

	public bool CanAcquireNormally(bool reserveEndlessStock = false)
	{
		if ((galleryShowType != GalleryShowType.OnlyInEndless || reserveEndlessStock || GameMgr.InEndlessMode) && (abilityType != RelicAbilityType.SuperSupply || DataMgr.selectedWorldData.endless_LevelOfSupplyBox > 0) && (abilityType != RelicAbilityType.EndlessFreeRerollCard || DataMgr.selectedWorldData.endless_LevelOfFreeReroll > 0))
		{
			return IsAvailableForSet(DataMgr.selectedWorldData);
		}
		return false;
	}

	internal int GetMaxCount(bool inEndlessMode, WorldData world)
	{
		if (inEndlessMode)
		{
			RelicAbilityType relicAbilityType = abilityType;
			if (relicAbilityType == RelicAbilityType.PickMoreRelic || relicAbilityType == RelicAbilityType.PickMoreSpell)
			{
				ScriptableObjMgr inst = ScriptableObjMgr.Inst;
				int num = ((inst != null) ? (inst.EndlessTalentUpgrade?.GetLevel(world, EndlessTalentType.SuperSpell) ?? 0) : 0);
				return 3 + num;
			}
		}
		return maxCount;
	}

	public void EnsureRandomSeed(BattleData savedData = null)
	{
		if (floatTimer == 0f)
		{
			if (savedData == null)
			{
				floatTimer = UnityEngine.Random.Range(1, 16777216);
			}
			else
			{
				floatTimer = math.hash(new uint3((uint)id, (uint)savedData.currentStage, (uint)savedData.currentLevel)) % 16777215 + 1;
			}
		}
	}

	public int RollEndlessBottlePotion(BattleData battleData)
	{
		EnsureRandomSeed(battleData);
		uint seed = math.hash(new uint2((uint)floatTimer, (uint)intTimer)) | 1;
		Unity.Mathematics.Random random = new Unity.Mathematics.Random(seed);
		intTimer++;
		if (!(random.NextFloat() < (float)int1.result / 100f))
		{
			return 0;
		}
		return battleData.GetPotionFromPool(ref random);
	}

	internal static BigDouble GetDamageLevelMultiplier(BigDouble multiplier, int level)
	{
		return BigDouble.Pow(multiplier, level - 1);
	}

	internal static float GetReciprocalDecayRatio(int valueLevel, float decay)
	{
		return (float)valueLevel / ((float)valueLevel + decay);
	}

	private string GetDamageStr(int originalDMG)
	{
		BigDouble bigDouble = BigDouble.Ceiling(PlayerMgr.Inst.ApplyDamageBonuses(originalDMG));
		if (originalDMG == bigDouble)
		{
			return ((BigDouble)originalDMG).FormatCombatNumber("F0");
		}
		if (originalDMG > bigDouble)
		{
			return "<color=#FF0000>" + bigDouble.FormatCombatNumber("F0") + "</color>";
		}
		return "<color=#00FF00>" + bigDouble.FormatCombatNumber("F0") + "</color>";
	}

	private string GetDamageStr(BigDouble originalDMG)
	{
		return FormatDamageChange(originalDMG, PlayerMgr.Inst.ApplyDamageBonuses(originalDMG));
	}

	private static string FormatDamageChange(BigDouble originalDMG, BigDouble _afterDMG)
	{
		string result = originalDMG.FormatCombatNumber();
		string text = _afterDMG.FormatCombatNumber();
		if (BigDouble.Abs(originalDMG - _afterDMG) <= BigDouble.Max(BigDouble.Abs(originalDMG), BigDouble.Abs(_afterDMG)) * 1E-06)
		{
			return result;
		}
		if (originalDMG > _afterDMG)
		{
			return "<color=#FF0000>" + text + "</color>";
		}
		return "<color=#00FF00>" + text + "</color>";
	}

	private string GetRangeStr(float originalRange)
	{
		float num = originalRange * (1f + PlayerMgr.Inst.ExtraRadiusOfInfluence(isSpell: false));
		if (originalRange == num)
		{
			return originalRange.ToString();
		}
		if (originalRange > num)
		{
			return "<color=#FF0000>" + num + "</color>";
		}
		return "<color=#00FF00>" + num + "</color>";
	}

	private string GetCDStr(float originalCD)
	{
		float num = originalCD;
		if (PlayerMgr.Inst.ItemCtrller.relicCfg_ReduceSkillCD != null)
		{
			num *= 1f - (float)PlayerMgr.Inst.ItemCtrller.relicCfg_ReduceSkillCD.int1.result / 100f;
		}
		if (originalCD == num)
		{
			return originalCD.ToString();
		}
		if (originalCD > num)
		{
			return "<color=#00FF00>" + num + "</color>";
		}
		return "<color=#FF0000>" + num + "</color>";
	}

	public void CalculateAbility(int? calculateLevel = null)
	{
		int valueOrDefault = calculateLevel.GetValueOrDefault();
		if (!calculateLevel.HasValue)
		{
			valueOrDefault = level;
			calculateLevel = valueOrDefault;
		}
		int1.RandomResult(calculateLevel.Value);
		int2.RandomResult(calculateLevel.Value);
		int3.RandomResult(calculateLevel.Value);
		float1.RandomResult(calculateLevel.Value);
		float2.RandomResult(calculateLevel.Value);
		float3.RandomResult(calculateLevel.Value);
		if (abilityType == RelicAbilityType.Heavyweights)
		{
			float1.result = Mathf.Max(-100f, float1.result);
		}
		if (abilityType == RelicAbilityType.EndlessExtraHP)
		{
			WorldData selectedWorldData = DataMgr.selectedWorldData;
			EndlessTalentUpgrade endlessTalentUpgrade = ScriptableObjMgr.Inst.EndlessTalentUpgrade;
			int1.result = endlessTalentUpgrade.GetBonus(selectedWorldData, EndlessTalentType.MaxHP);
			int2.result = endlessTalentUpgrade.GetBonus(selectedWorldData, EndlessTalentType.MaxMP);
			int3.result = 0;
		}
	}

	public Color GetColorRarity()
	{
		return Rarity switch
		{
			ItemDropType.None => Color.black, 
			ItemDropType.Common => GameConst.color_RarityCommon, 
			ItemDropType.Rare => GameConst.color_RarityRare, 
			ItemDropType.Epic => GameConst.color_RarityEpic, 
			ItemDropType.Special => GameConst.color_RaritySpecial, 
			_ => Color.black, 
		};
	}

	public string GetStrRarity()
	{
		switch (Rarity)
		{
		case ItemDropType.None:
		case ItemDropType.Common:
			return 1001601.GetText();
		case ItemDropType.Rare:
			return 1001602.GetText();
		case ItemDropType.Epic:
			return 1001603.GetText();
		case ItemDropType.Special:
			return 1001604.GetText();
		default:
			Debug.LogError(dropType);
			return "";
		}
	}

	public string GetLevelText()
	{
		if (level <= 1)
		{
			return "";
		}
		return level.ToString();
	}

	public string GetName(bool haveLevel = true, bool? isEndless = null)
	{
		string text = nameID.GetText();
		if ((isEndless ?? GameMgr.InEndlessMode) && _endlessRelicDic[id].galleryShowType == GalleryShowType.ChangedInEndless)
		{
			text = TextMgr.GetEndlessNamePrefix(1007601) + text;
		}
		string levelText = GetLevelText();
		if (haveLevel && levelText.Length > 0)
		{
			text = ((!GameMgr.IsHarmony_Static) ? (text + " " + 1006401.GetText() + levelText) : (text + levelText + "级"));
		}
		return text;
	}

	public string GetAdditionInfo()
	{
		if (IDMgr.IsFallbackRelic(id))
		{
			return "";
		}
		return (id + 4300000).GetText();
	}

	public string GetInfo(bool includeExtraInfo, bool upgrade, int? previousLevel = null, bool separateExtraInfo = false)
	{
		int oldLevel = previousLevel ?? (level - 1);
		bool compareUpgrade = upgrade && oldLevel > 0 && oldLevel < level;
		CalculateAbility(null);
		BigDouble percentDamageMultiplier = EndlessPercentDamageDisplay.CurrentMultiplier;
		bool reduceIntPercent = percentDamageMultiplier != 1.0 && abilityType == RelicAbilityType.Hunag;
		int num;
		if (percentDamageMultiplier != 1.0)
		{
			RelicAbilityType relicAbilityType = abilityType;
			num = ((relicAbilityType == RelicAbilityType.InjuredAttackAll || relicAbilityType == RelicAbilityType.FlameHarpoonHead) ? 1 : 0);
		}
		else
		{
			num = 0;
		}
		bool reduceFloatPercent = (byte)num != 0;
		string text = abilityType switch
		{
			RelicAbilityType.EndlessExtraHP => "", 
			RelicAbilityType.T9000RemoteControl => 7240017.GetText(), 
			_ => descID.GetText(), 
		};
		if (abilityType == RelicAbilityType.EndlessExtraHP)
		{
			EndlessTalentUpgrade endlessTalentUpgrade = ScriptableObjMgr.Inst.EndlessTalentUpgrade;
			WorldData selectedWorldData = DataMgr.selectedWorldData;
			List<string> list = new List<string>();
			if (int1.result != 0)
			{
				list.Add(1000505.GetText() + " +int1");
			}
			if (int2.result != 0)
			{
				list.Add(1000510.GetText() + " +int2");
			}
			int bonus = endlessTalentUpgrade.GetBonus(selectedWorldData, EndlessTalentType.MPRecovery);
			int bonus2 = endlessTalentUpgrade.GetBonus(selectedWorldData, EndlessTalentType.CriticalChance);
			int bonus3 = endlessTalentUpgrade.GetBonus(selectedWorldData, EndlessTalentType.Damage);
			if (bonus != 0)
			{
				list.Add($"{1001902.GetText()} +{bonus}");
			}
			if (bonus2 != 0)
			{
				list.Add($"{1002068.GetText()} +{bonus2}%");
			}
			if (bonus3 != 0)
			{
				list.Add(14000308.GetText() + " ×" + GeneralTool.FormatFinalDamageMultiplier((double)(100L + (long)bonus3) / 100.0));
			}
			if (list.Count == 0)
			{
				return "";
			}
			text = string.Join("\\", list);
		}
		if (abilityType == RelicAbilityType.EndlessShortcutReward && text.Contains("int1&ShortcutMultiplier"))
		{
			string text2 = MultiplierText(level);
			text = text.Replace("int1&ShortcutMultiplier", compareUpgrade ? UpgradeValue(MultiplierText(oldLevel), text2) : text2);
		}
		text = Regex.Replace(text, "(?<![A-Za-z0-9_])(?:(int[1-3]|float[1-3])\\*(Pow)?(int[1-3]|float[1-3])(&DMG)?|(?<rdf>RDFfloat3)|(?<multiplier>int[1-3]|float[1-3])&(?<multiplierType>Multiplier|FinalDamageMultiplier))(?![A-Za-z0-9_&])", delegate
		{
			string text3 = GetExpressionText(level);
			if (compareUpgrade)
			{
				CalculateAbility(oldLevel);
				string oldValue = GetExpressionText(oldLevel);
				CalculateAbility(null);
				return UpgradeValue(oldValue, text3);
			}
			return text3;
		}, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
		StringBuilder stringBuilder = new StringBuilder(text);
		stringBuilder = stringBuilder.Replace("\\", "\n" + TextMgr.str_DescPrefixSquareSpace);
		bool flag = text.Contains("float3&DMG");
		if (compareUpgrade)
		{
			CalculateAbility(oldLevel);
			int result = int1.result;
			int result2 = int2.result;
			int result3 = int3.result;
			float result4 = float1.result;
			float result5 = float2.result;
			float result6 = float3.result;
			CalculateAbility(null);
			stringBuilder = (text.Contains("int1&DMG") ? stringBuilder.Replace("int1&DMG", UpgradeValue(GetDamageStr(result), GetDamageStr(int1.result))) : stringBuilder.Replace("int1", UpgradeValue(IntPercentText(result), IntPercentText(int1.result))));
			stringBuilder = (text.Contains("int2&DMG") ? stringBuilder.Replace("int2&DMG", UpgradeValue(GetDamageStr(result2), GetDamageStr(int2.result))) : stringBuilder.Replace("int2", UpgradeValue(IntPercentText(result2), IntPercentText(int2.result))));
			stringBuilder = (text.Contains("int3&DMG") ? stringBuilder.Replace("int3&DMG", UpgradeValue(GetDamageStr(result3), GetDamageStr(int3.result))) : stringBuilder.Replace("int3", UpgradeValue(result3.ToString(), int3.result.ToString())));
			stringBuilder = (text.Contains("float1&range") ? stringBuilder.Replace("float1&range", UpgradeValue(GetRangeStr(result4), GetRangeStr(float1.result))) : ((!text.Contains("float1&CD")) ? stringBuilder.Replace("float1", UpgradeValue(FloatPercentText(result4), FloatPercentText(float1.result))) : stringBuilder.Replace("float1&CD", UpgradeValue(GetCDStr(result4), GetCDStr(float1.result)))));
			stringBuilder = (text.Contains("float2&range") ? stringBuilder.Replace("float2&range", UpgradeValue(GetRangeStr(result5), GetRangeStr(float2.result))) : ((!text.Contains("float2&CD")) ? stringBuilder.Replace("float2", UpgradeValue(FloatPercentText(result5), FloatPercentText(float2.result))) : stringBuilder.Replace("float2&CD", UpgradeValue(GetCDStr(result5), GetCDStr(float2.result)))));
			stringBuilder = (flag ? stringBuilder.Replace("float3&DMG", UpgradeValue(GetDamageStr(result6), GetDamageStr(float3.result))) : (text.Contains("float3&range") ? stringBuilder.Replace("float3&range", UpgradeValue(GetRangeStr(result6), GetRangeStr(float3.result))) : ((!text.Contains("float3&CD")) ? stringBuilder.Replace("float3", UpgradeValue(result6.ToString(), float3.result.ToString())) : stringBuilder.Replace("float3&CD", UpgradeValue(GetCDStr(result6), GetCDStr(float3.result))))));
			stringBuilder.Replace("SquareInt1", UpgradeValue(Mathf.Pow(result, 2f).ToString(), Mathf.Pow(int1.result, 2f).ToString()));
		}
		else
		{
			stringBuilder = (text.Contains("int1&DMG") ? stringBuilder.Replace("int1&DMG", GetDamageStr((BigDouble)int1.result)) : stringBuilder.Replace("int1", IntPercentText(int1.result)));
			stringBuilder = (text.Contains("int2&DMG") ? stringBuilder.Replace("int2&DMG", GetDamageStr((BigDouble)int2.result)) : stringBuilder.Replace("int2", IntPercentText(int2.result)));
			stringBuilder = (text.Contains("int3&DMG") ? stringBuilder.Replace("int3&DMG", GetDamageStr((BigDouble)int3.result)) : stringBuilder.Replace("int3", int3.result.ToString()));
			stringBuilder = (text.Contains("float1&range") ? stringBuilder.Replace("float1&range", GetRangeStr(float1.result)) : ((!text.Contains("float1&CD")) ? stringBuilder.Replace("float1", FloatPercentText(float1.result)) : stringBuilder.Replace("float1&CD", GetCDStr(float1.result))));
			stringBuilder = (text.Contains("float2&range") ? stringBuilder.Replace("float2&range", GetRangeStr(float2.result)) : ((!text.Contains("float2&CD")) ? stringBuilder.Replace("float2", FloatPercentText(float2.result)) : stringBuilder.Replace("float2&CD", GetCDStr(float2.result))));
			stringBuilder = (flag ? stringBuilder.Replace("float3&DMG", GetDamageStr(float3.result)) : (text.Contains("float3&range") ? stringBuilder.Replace("float3&range", GetRangeStr(float3.result)) : ((!text.Contains("float3&CD")) ? stringBuilder.Replace("float3", float3.result.ToString()) : stringBuilder.Replace("float3&CD", GetCDStr(float3.result)))));
			stringBuilder.Replace("SquareInt1", int1.result.ToString());
		}
		if (abilityType == RelicAbilityType.LightArmor)
		{
			string text4 = "";
			text4 = (GameMgr.IsMobile_Static ? 1002027.GetText() : ((UIMgr.Inst.InputType != 0) ? 1002026.GetText() : 1002025.GetFormatText()));
			stringBuilder = stringBuilder.Insert(0, text4 + " ");
			if (level > 1)
			{
				string text5 = 1002022.GetText();
				text5 = text5.Replace("int2", int2.result.ToString());
				stringBuilder = stringBuilder.Append(text5);
			}
		}
		else if (abilityType == RelicAbilityType.WarmSnow)
		{
			string text6 = "";
			text6 = (GameMgr.IsMobile_Static ? 1002030.GetText() : ((UIMgr.Inst.InputType != 0) ? 1002029.GetText() : 1002028.GetFormatText()));
			stringBuilder = stringBuilder.Insert(0, text6);
		}
		else if (abilityType == RelicAbilityType.Hunag)
		{
			string text7 = "";
			text7 = (GameMgr.IsMobile_Static ? 1002033.GetText() : ((UIMgr.Inst.InputType != 0) ? 1002032.GetText() : 1002031.GetFormatText()));
			stringBuilder = stringBuilder.Insert(0, text7);
		}
		else if (abilityType == RelicAbilityType.DivingSuit)
		{
			string text8 = "";
			text8 = (GameMgr.IsMobile_Static ? (1002053.GetText() + "\n" + TextMgr.str_DescPrefixSquareSpace) : ((UIMgr.Inst.InputType != 0) ? (1002052.GetText() + "\n" + TextMgr.str_DescPrefixSquareSpace) : (1002051.GetFormatText() + "\n" + TextMgr.str_DescPrefixSquareSpace)));
			stringBuilder = stringBuilder.Insert(0, text8);
			if (level >= 2)
			{
				stringBuilder.Append(1002049.GetText());
			}
		}
		if (abilityType == RelicAbilityType.T9000RemoteControl && level >= 2)
		{
			stringBuilder.StartField().Append(TextMgr.str_DescPrefixSquareSpace).Append(4100941.GetText());
		}
		stringBuilder = stringBuilder.Insert(0, TextMgr.str_DescPrefixSquareSpace);
		if (includeExtraInfo)
		{
			if (abilityType == RelicAbilityType.T9000RemoteControl || HasEndlessStackLimitHint)
			{
				stringBuilder.StartField();
			}
			stringBuilder.Append(GetExtraInfo());
		}
		else if (!separateExtraInfo && HasEndlessStackLimitHint)
		{
			stringBuilder.Append(' ').Append(GameConst.htmlColor_InfoGrey).Append(4120080.GetText())
				.Append("</color>");
		}
		if (!GameMgr.IsMobile_Static)
		{
			return $"<b>{stringBuilder}</b>";
		}
		return $"{stringBuilder}";
		string FloatPercentText(float value)
		{
			if (!reduceFloatPercent)
			{
				return value.ToString();
			}
			return EndlessPercentDamageDisplay.Format(value, percentDamageMultiplier);
		}
		string GetExpressionText(int valueLevel)
		{
			if (P_1.match.Groups["multiplier"].Success)
			{
				BigDouble multiplier = GetValue(P_1.match.Groups["multiplier"].Value, baseValue: false) / 100.0;
				if (!P_1.match.Groups["multiplierType"].Value.Equals("FinalDamageMultiplier", StringComparison.OrdinalIgnoreCase))
				{
					return GeneralTool.FormatMultiplier(multiplier);
				}
				return GeneralTool.FormatFinalDamageMultiplier(multiplier);
			}
			if (P_1.match.Groups["rdf"].Success)
			{
				float reciprocalDecayRatio = GetReciprocalDecayRatio(valueLevel, float3.result);
				if (abilityType != RelicAbilityType.ReduceDamage)
				{
					return ((double)reciprocalDecayRatio * 100.0).FormatCombatNumber("0");
				}
				return EndlessPercentDamageDisplay.FormatComplementPercent(1.0 - (double)reciprocalDecayRatio);
			}
			bool success = P_1.match.Groups[2].Success;
			BigDouble bigDouble = GetValue(P_1.match.Groups[1].Value, success);
			BigDouble bigDouble2 = GetValue(P_1.match.Groups[3].Value, success);
			BigDouble bigDouble3 = bigDouble * (success ? GetDamageLevelMultiplier(bigDouble2, valueLevel) : bigDouble2);
			if (!P_1.match.Groups[4].Success)
			{
				return bigDouble3.FormatCombatNumber("0.##");
			}
			return GetDamageStr(bigDouble3);
		}
		BigDouble GetValue(string field, bool baseValue)
		{
			return field.ToLowerInvariant() switch
			{
				"int1" => baseValue ? int1.value : int1.result, 
				"int2" => baseValue ? int2.value : int2.result, 
				"int3" => baseValue ? int3.value : int3.result, 
				"float1" => baseValue ? float1.value : float1.result, 
				"float2" => baseValue ? float2.value : float2.result, 
				"float3" => baseValue ? float3.value : float3.result, 
				_ => throw new ArgumentException(field), 
			};
		}
		string IntPercentText(int value)
		{
			if (!reduceIntPercent)
			{
				return value.ToString();
			}
			return EndlessPercentDamageDisplay.Format(value, percentDamageMultiplier);
		}
		string MultiplierText(int medalLevel)
		{
			return GeneralTool.FormatMultiplier((double)GameConstManaged.GetEndlessShortcutRewardMultiplier(medalLevel, this));
		}
	}

	public string GetExtraInfo(bool isPreview = false, FinishGameBuild build = null)
	{
		StringBuilder stringBuilder = new StringBuilder();
		switch (abilityType)
		{
		case RelicAbilityType.PickMoreRelic:
			if (HasEndlessStackLimitHint)
			{
				stringBuilder.Append(GameConst.htmlColor_InfoGrey).Append(TextMgr.str_DescPrefixSquareSpace).Append(4120080.GetText())
					.Append("</color>");
			}
			break;
		case RelicAbilityType.GreedSeed:
			stringBuilder = stringBuilder.Append(GameConst.htmlColor_InfoGrey + TextMgr.str_DescPrefixSquareSpace + 1002005.GetText() + ": " + intTimer + "/" + int1.result + "</color>");
			break;
		case RelicAbilityType.CurseWarrior:
		case RelicAbilityType.MoneyIsPower:
		case RelicAbilityType.KeyIsPower:
		{
			PlayerDamageBonuses.Context context = default(PlayerDamageBonuses.Context);
			context.coinCount = build?.coinCount ?? PlayerMgr.Inst.BaData.coinCount;
			context.keyCount = build?.keyCount ?? PlayerMgr.Inst.BaData.keyCount;
			context.curseLevels = ((build != null) ? build.curseLevels : PlayerMgr.Inst.BaData.curseLevels);
			PlayerDamageBonuses.Context context2 = context;
			BigDouble number2 = PlayerDamageBonuses.AddRelic(null, this, context2) * 100.0;
			stringBuilder = stringBuilder.Append(GameConst.htmlColor_InfoGrey + TextMgr.str_DescPrefixSquareSpace + 1002006.GetText() + ": " + GeneralTool.FormatDamageBonus(number2) + "%</color>");
			break;
		}
		case RelicAbilityType.MadEye:
		{
			if (PlayerMgr.Inst.TryGetPlayerPpt(out var playerPpt2))
			{
				BigDouble number = BigDouble.Max(0.0, (playerPpt2.unitCfg.maxHP - playerPpt2.unitCfg.currentHP) * float1.result / int1.result);
				stringBuilder = stringBuilder.Append(GameConst.htmlColor_InfoGrey + TextMgr.str_DescPrefixSquareSpace + 1002006.GetText() + ": " + GeneralTool.FormatDamageBonus(number) + "%</color>");
			}
			break;
		}
		case RelicAbilityType.MadWarrior:
		{
			if (PlayerMgr.Inst.TryGetPlayerPpt(out var playerPpt))
			{
				stringBuilder = stringBuilder.Append(GameConst.htmlColor_InfoGrey + TextMgr.str_DescPrefixSquareSpace + 1002006.GetText() + ": " + ((playerPpt.unitCfg.currentHP / playerPpt.unitCfg.maxHP <= 0.5) ? "50" : "0") + "%</color>");
			}
			break;
		}
		case RelicAbilityType.EnterDoorRemoveCurse:
			stringBuilder = stringBuilder.Append(GameConst.htmlColor_InfoGrey + TextMgr.str_DescPrefixSquareSpace + 1002007.GetText() + ": " + intTimer + "</color>");
			break;
		case RelicAbilityType.MedicineKit:
			if (int2.result > 1 && BattleMgr.Inst != null)
			{
				string text = 1002044.GetText().Replace("int1", (int2.result - intTimer).ToString());
				stringBuilder.Append(GameConst.htmlColor_InfoGrey + TextMgr.str_DescPrefixSquareSpace + text + "</color>\n");
			}
			break;
		case RelicAbilityType.RestartKey:
			if (maxCount == 1)
			{
				stringBuilder = stringBuilder.Append(GameConst.htmlColor_InfoGrey + TextMgr.str_DescPrefixSquareSpace + 1002050.GetText() + "</color>");
			}
			break;
		case RelicAbilityType.IOU:
			if (GameMgr.InEndlessMode)
			{
				int num = (isPreview ? int1.result : intTimer);
				stringBuilder.Append(GameConst.htmlColor_InfoGrey).Append(TextMgr.str_DescPrefixSquareSpace).AppendFormat(4120077.GetText(), num)
					.Append("</color>");
			}
			break;
		}
		if (dropType == ItemDropType.Special)
		{
			stringBuilder = stringBuilder.Append(GameConst.htmlColor_InfoGrey + TextMgr.str_DescPrefixSquareSpace + 1002706.GetText() + "\n" + TextMgr.str_DescPrefixSquareSpace + 1002020.GetText() + "</color>");
		}
		if (abilityType == RelicAbilityType.T9000RemoteControl)
		{
			var (value, value2) = ((!isPreview && build == null) ? GetHoverOrbProgress() : null)?.KillProgress ?? (0, 25);
			stringBuilder.StartField().Append(GameConst.htmlColor_InfoGrey).Append(TextMgr.str_DescPrefixSquareSpace)
				.Append(1002013.GetText(forceApplyAlogia: true))
				.Append(": ")
				.Append(value)
				.Append('/')
				.Append(value2)
				.Append("</color>");
		}
		return stringBuilder.ToString();
	}

	internal HoverOrbProgress GetHoverOrbProgress()
	{
		BattleData battleData = DataMgr.selectedWorldData?.battleData11;
		if (abilityType != RelicAbilityType.T9000RemoteControl || battleData == null || !battleData.relicCfgs.Contains(this))
		{
			return null;
		}
		return battleData.hoverOrbProgress;
	}

	public string GetIconPath()
	{
		if (GameMgr.IsHarmony_Static && !string.IsNullOrEmpty(iconH))
		{
			return "Textures/RelicIcons/" + iconH;
		}
		string text = "Textures/RelicIcons/" + id;
		if (abilityType == RelicAbilityType.AutomaticSwordReturn && !ABResources.Exists(text))
		{
			return "Textures/RelicIcons/" + 933;
		}
		return text;
	}

	private static string UpgradeValue(string oldValue, string newValue)
	{
		return TextMgr.FormatUpgradeValue(oldValue, newValue, !GameMgr.IsMobile_Static);
	}

	public void SetInGalleryText(Text text, Text additionalText)
	{
		string info = GetInfo(includeExtraInfo: false, upgrade: false, null);
		GeneralTool.FormatTextIfPublishTest(text, info);
		string textInfo = GetAdditionInfo().Trim();
		additionalText.text = GeneralTool.FormatTextIfPublishTest(additionalText, textInfo);
	}
}
You are not using the latest version of the tool, please update.
Latest version is '11.3.0.10298' (yours is '9.0.0.7889')

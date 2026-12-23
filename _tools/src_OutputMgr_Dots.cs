using System.Collections.Generic;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

public class OutputMgr_Dots
{
	public static int GetCrystalID()
	{
		switch (DataMgr.selectedWorldData.selectedDifficulty)
		{
		case DifficultyType.Easy:
			return 101;
		case DifficultyType.Normal:
			if (UnityEngine.Random.value <= 0.4f)
			{
				return 102;
			}
			return 101;
		case DifficultyType.Hard:
			if (UnityEngine.Random.value <= 0.8f)
			{
				return 102;
			}
			return 101;
		case DifficultyType.Nightmare1:
			if (UnityEngine.Random.value <= 0.2f)
			{
				return 103;
			}
			return 102;
		case DifficultyType.Nightmare2:
			if (UnityEngine.Random.value <= 0.6f)
			{
				return 103;
			}
			return 102;
		case DifficultyType.Nightmare3:
			return 103;
		default:
			Debug.LogError(DataMgr.selectedWorldData.selectedDifficulty);
			return 101;
		}
	}

	public static int GetBloodID()
	{
		switch (DataMgr.selectedWorldData.selectedDifficulty)
		{
		case DifficultyType.Easy:
			return 111;
		case DifficultyType.Normal:
			if (UnityEngine.Random.value <= 0.4f)
			{
				return 112;
			}
			return 111;
		case DifficultyType.Hard:
			if (UnityEngine.Random.value <= 0.8f)
			{
				return 112;
			}
			return 111;
		case DifficultyType.Nightmare1:
			if (UnityEngine.Random.value <= 0.2f)
			{
				return 113;
			}
			return 112;
		case DifficultyType.Nightmare2:
			if (UnityEngine.Random.value <= 0.6f)
			{
				return 113;
			}
			return 112;
		case DifficultyType.Nightmare3:
			return 113;
		default:
			Debug.LogError(DataMgr.selectedWorldData.selectedDifficulty);
			return 111;
		}
	}

	public static int GetCoreID()
	{
		return 121;
	}

	public static ItemInfo GetRewardD1_T3(ref Unity.Mathematics.Random random)
	{
		if (DTool.RandomValue(ref random) <= 1f)
		{
			if (BattleMgr.Inst != null && BattleMgr.Inst.CurrentStage >= 9)
			{
				return new ItemInfo(ItemType.Resource, 12);
			}
			return new ItemInfo(ItemType.Resource, 11);
		}
		return new ItemInfo(ItemType.Resource, 0);
	}

	public static ItemInfo GetRewardD4_T3(ref Unity.Mathematics.Random random)
	{
		float num = (float)DataMgr.selectedWorldData.GetResearchValueConsiderActive(ResearchAbilityType.WildBerry) / 100f;
		if (num != 0f && DTool.RandomValue(ref random) <= num)
		{
			return new ItemInfo(ItemType.Resource, 31);
		}
		return new ItemInfo(ItemType.Resource, 0);
	}

	public static BlobAssetReference<BlobArray<ItemInfo>> GetSO4Chest(ChestType chestType)
	{
		List<ItemInfo> list = new List<ItemInfo>();
		if ((uint)chestType <= 3u)
		{
			int weightRandom = GeneralTool.GetWeightRandom(75f, 20f, 5f);
			switch (weightRandom)
			{
			case 0:
			{
				for (int j = 0; j < 2; j++)
				{
					weightRandom = UnityEngine.Random.Range(0, 11);
					switch (weightRandom)
					{
					case 0:
					case 1:
					{
						int num2 = UnityEngine.Random.Range(5, 12);
						for (int k = 0; k < num2; k++)
						{
							list.Add(new ItemInfo(ItemType.Resource, 11));
						}
						break;
					}
					case 2:
					case 3:
						list.Add(new ItemInfo(ItemType.Resource, 32));
						break;
					case 4:
					case 5:
						list.Add(new ItemInfo(ItemType.Resource, 42));
						break;
					case 6:
					case 7:
						list.Add(new ItemInfo(ItemType.Potion, PlayerMgr.Inst.BaData.GetPotionFromPool()));
						break;
					case 8:
					case 9:
						list.Add(new ItemInfo(ItemType.Resource, 21));
						break;
					case 10:
						if (UnityEngine.Random.value <= 0.12f)
						{
							list.Add(new ItemInfo(ItemType.Spell, PlayerMgr.Inst.BaData.GetSpellFromPool(1, ItemDropType.Rare)));
						}
						else
						{
							list.Add(new ItemInfo(ItemType.Spell, PlayerMgr.Inst.BaData.GetSpellFromPool(1, ItemDropType.Common)));
						}
						break;
					default:
						Debug.LogError(weightRandom);
						break;
					}
				}
				break;
			}
			case 1:
			{
				ItemDropType dropType = ((!(UnityEngine.Random.value <= 0.12f)) ? ItemDropType.Common : ItemDropType.Rare);
				list.Add(GameMgr.InEndlessMode ? OutputMgr.GetEndlessRelicDrop(dropType) : new ItemInfo(ItemType.Relic, PlayerMgr.Inst.BaData.GetRelicFromPool(dropType)));
				break;
			}
			case 2:
			{
				int num = UnityEngine.Random.Range(8, 16);
				for (int i = 0; i < num; i++)
				{
					list.Add(new ItemInfo(ItemType.Resource, GetCrystalID()));
				}
				break;
			}
			default:
				Debug.LogError(weightRandom);
				break;
			}
			AddChestHarpoonDrops(list);
		}
		else
		{
			Debug.LogError(chestType);
		}
		return DTool.ListToBlobArray(list);
	}

	public static void AddChestHarpoonDrops(List<ItemInfo> items)
	{
		RelicConfig relic_DivingSuit = PlayerMgr.Inst.ItemCtrller.relic_DivingSuit;
		if (relic_DivingSuit != null)
		{
			items.Add(OutputMgr.GetHarpoonHeadDrop());
			if (relic_DivingSuit.level == 2 && UnityEngine.Random.value <= 0.5f)
			{
				items.Add(OutputMgr.GetHarpoonHeadDrop());
			}
		}
	}

	public static List<ItemInfo> GetLevelReward(LevelRewardType type)
	{
		List<ItemInfo> list = new List<ItemInfo>();
		switch (type)
		{
		case LevelRewardType.Spell:
		{
			if (DataMgr.selectedWorldData.enterBattleTime == 1 && BattleMgr.Inst.CurrentStage == 1 && BattleMgr.Inst.CurrentLevel == 2)
			{
				list.Add(new ItemInfo(ItemType.Spell, 30131));
				list.Add(new ItemInfo(ItemType.Spell, 30071));
				break;
			}
			int spellOptionCount = GetSpellOptionCount();
			float num2 = 0.01f;
			if (DataMgr.selectedWorldData.enterBattleTime <= 1)
			{
				num2 = 0f;
			}
			if (DataMgr.selectedWorldData.selectedDifficulty == DifficultyType.Nightmare1)
			{
				num2 *= 1.5f;
			}
			else if (DataMgr.selectedWorldData.selectedDifficulty == DifficultyType.Nightmare2)
			{
				num2 *= 1.5f;
			}
			else if (DataMgr.selectedWorldData.selectedDifficulty == DifficultyType.Nightmare3)
			{
				num2 *= 2f;
			}
			float num3 = 0.12f;
			num3 *= (float)DataMgr.selectedWorldData.GetTalentSpellRoomValue() / 100f;
			for (int m = 0; m < spellOptionCount; m++)
			{
				float num4 = UnityEngine.Random.value;
				if (DataMgr.selectedWorldData.ActivateGirlHave4Pick2())
				{
					num4 /= 0.5f;
				}
				else if (DataMgr.selectedWorldData.ActivateGirlHave3Pick2())
				{
					num4 /= 0.666667f;
				}
				int num5 = 0;
				num5 = ((!(num4 < num2)) ? ((!(num4 <= num2 + num3)) ? PlayerMgr.Inst.BaData.GetSpellFromPool(1, ItemDropType.Common) : PlayerMgr.Inst.BaData.GetSpellFromPool(1, ItemDropType.Rare)) : PlayerMgr.Inst.BaData.GetSpellFromPool(1, ItemDropType.Epic));
				list.Add(new ItemInfo(ItemType.Spell, num5));
			}
			break;
		}
		case LevelRewardType.LC2Spell3Pick1:
		{
			for (int num9 = 0; num9 < 3; num9++)
			{
				list.Add(new ItemInfo(ItemType.Spell, GameConstManaged.LostCastleRuneID[num9]));
			}
			break;
		}
		case LevelRewardType.Relic:
		{
			int num13 = Mathf.Max(1, GetRelicOptionCount());
			float num14 = 0f;
			if (DataMgr.selectedWorldData.selectedDifficulty == DifficultyType.Nightmare2)
			{
				num14 = 0.01f;
			}
			else if (DataMgr.selectedWorldData.selectedDifficulty == DifficultyType.Nightmare3)
			{
				num14 = 0.016f;
			}
			float num15 = 0.06f;
			num15 *= (float)DataMgr.selectedWorldData.GetTalentRelicRoomValue() / 100f;
			int num16 = 0;
			while (list.Count < num13)
			{
				num16++;
				if (num16 >= 100)
				{
					Debug.LogError("生成遗物奖励超过最大尝试次数，使用普通档保底补齐选项");
					int fallbackRelic = BattleData.GetFallbackRelic(ItemDropType.Common);
					while (list.Count < num13)
					{
						list.Add(new ItemInfo(ItemType.Relic, fallbackRelic));
					}
					break;
				}
				float value = UnityEngine.Random.value;
				int num17 = 0;
				num17 = ((value < num14) ? PlayerMgr.Inst.BaData.GetRelicFromPool(ItemDropType.Epic) : ((!(value <= num14 + num15)) ? PlayerMgr.Inst.BaData.GetRelicFromPool(ItemDropType.Common) : PlayerMgr.Inst.BaData.GetRelicFromPool(ItemDropType.Rare)));
				if (IDMgr.IsFallbackRelic(num17))
				{
					list.Add(new ItemInfo(ItemType.Relic, num17));
					continue;
				}
				bool flag = false;
				for (int num18 = 0; num18 < list.Count; num18++)
				{
					if (list[num18].id == num17)
					{
						flag = true;
						PlayerMgr.Inst.BaData.BackRelicToPool(num17, 1);
						break;
					}
				}
				if (!flag)
				{
					list.Add(new ItemInfo(ItemType.Relic, num17));
				}
			}
			break;
		}
		case LevelRewardType.Coin:
		{
			int num10 = 10;
			num10 += DataMgr.selectedWorldData.GetTalentCoinRoomValue() / 10;
			num10 = GetCoinCountWithRelicBonus(num10);
			for (int num11 = 0; num11 < num10; num11++)
			{
				int num12 = GeneralTool.GetWeightRandom(9f, 1f);
				switch (num12)
				{
				case 0:
					num12 = 11;
					break;
				case 1:
					num12 = 12;
					break;
				default:
					Debug.LogError(num12);
					break;
				}
				list.Add(new ItemInfo(ItemType.Resource, num12));
			}
			break;
		}
		case LevelRewardType.Elite:
		{
			int num = 2;
			if (DataMgr.selectedWorldData.ActivateGirlHave4Pick2())
			{
				num = 4;
			}
			else if (DataMgr.selectedWorldData.ActivateGirlHave3Pick2())
			{
				num = 3;
			}
			if (PlayerMgr.Inst.ItemCtrller.relicCfg_AddSpellOption != null)
			{
				num += PlayerMgr.Inst.ItemCtrller.relicCfg_AddSpellOption.int1.result;
			}
			switch (BattleMgr.Inst.CurrentStage)
			{
			case 1:
				list.Add(new ItemInfo(ItemType.Wand, PlayerMgr.Inst.BaData.GetWandFromPool(1)));
				list.Add(new ItemInfo(ItemType.Wand, PlayerMgr.Inst.BaData.GetWandFromPool(1)));
				break;
			case 3:
			{
				list.Add(new ItemInfo(ItemType.Spell, PlayerMgr.Inst.BaData.GetSpellFromPool(2, ItemDropType.Common)));
				for (int num7 = 1; num7 < num; num7++)
				{
					list.Add(new ItemInfo(ItemType.Spell, PlayerMgr.Inst.BaData.GetSpellFromPool(1, ItemDropType.Rare)));
				}
				break;
			}
			case 5:
			{
				list.Add(new ItemInfo(ItemType.Spell, PlayerMgr.Inst.BaData.GetSpellFromPool(2, ItemDropType.Rare)));
				for (int num8 = 1; num8 < num; num8++)
				{
					list.Add(new ItemInfo(ItemType.Spell, PlayerMgr.Inst.BaData.GetSpellFromPool(2, ItemDropType.Common)));
				}
				break;
			}
			case 7:
			{
				for (int num6 = 0; num6 < num; num6++)
				{
					list.Add(new ItemInfo(ItemType.Spell, PlayerMgr.Inst.BaData.GetSpellFromPool(2, ItemDropType.Rare)));
				}
				break;
			}
			case 9:
			case 10:
			{
				for (int n = 0; n < num; n++)
				{
					list.Add(new ItemInfo(ItemType.Spell, PlayerMgr.Inst.BaData.GetSpellFromPool(2, ItemDropType.Rare)));
				}
				break;
			}
			default:
				list.Add(new ItemInfo(ItemType.Spell, PlayerMgr.Inst.BaData.GetSpellFromPool(1, ItemDropType.Common)));
				list.Add(new ItemInfo(ItemType.Spell, PlayerMgr.Inst.BaData.GetSpellFromPool(1, ItemDropType.Common)));
				Debug.LogError(BattleMgr.Inst.CurrentStage);
				break;
			}
			break;
		}
		case LevelRewardType.Boss:
			switch (BattleMgr.Inst.CurrentStage)
			{
			case 2:
				list.Add(new ItemInfo(ItemType.Wand, PlayerMgr.Inst.BaData.GetWandFromPool(2)));
				list.Add(new ItemInfo(ItemType.Wand, PlayerMgr.Inst.BaData.GetWandFromPool(2)));
				break;
			case 4:
				list.Add(new ItemInfo(ItemType.Wand, PlayerMgr.Inst.BaData.GetWandFromPool(4)));
				list.Add(new ItemInfo(ItemType.Wand, PlayerMgr.Inst.BaData.GetWandFromPool(4)));
				break;
			case 6:
				list.Add(new ItemInfo(ItemType.Wand, PlayerMgr.Inst.BaData.GetWandFromPool(6)));
				list.Add(new ItemInfo(ItemType.Wand, PlayerMgr.Inst.BaData.GetWandFromPool(6)));
				break;
			case 8:
				list.Add(new ItemInfo(ItemType.Wand, PlayerMgr.Inst.BaData.GetWandFromPool(8)));
				list.Add(new ItemInfo(ItemType.Wand, PlayerMgr.Inst.BaData.GetWandFromPool(8)));
				break;
			case 10:
				list.Add(new ItemInfo(ItemType.Wand, PlayerMgr.Inst.BaData.GetWandFromPool(10)));
				list.Add(new ItemInfo(ItemType.Wand, PlayerMgr.Inst.BaData.GetWandFromPool(10)));
				break;
			default:
				list.Add(new ItemInfo(ItemType.Wand, PlayerMgr.Inst.BaData.GetWandFromPool(10)));
				list.Add(new ItemInfo(ItemType.Wand, PlayerMgr.Inst.BaData.GetWandFromPool(10)));
				Debug.LogError(BattleMgr.Inst.CurrentStage);
				break;
			}
			break;
		case LevelRewardType.EndlessWand:
		{
			int num19 = 1;
			num19 = Mathf.Clamp(BattleMgr.Inst.CurrentLevel / 5, 0, 4) * 2;
			if (num19 == 0)
			{
				num19 = 1;
			}
			list.Add(new ItemInfo(ItemType.Wand, PlayerMgr.Inst.BaData.GetWandFromPool(num19)));
			list.Add(new ItemInfo(ItemType.Wand, PlayerMgr.Inst.BaData.GetWandFromPool(num19)));
			break;
		}
		case LevelRewardType.EndlessSpell:
		{
			int num = 2;
			if (DataMgr.selectedWorldData.ActivateGirlHave4Pick2())
			{
				num = 4;
			}
			else if (DataMgr.selectedWorldData.ActivateGirlHave3Pick2())
			{
				num = 3;
			}
			if (PlayerMgr.Inst.ItemCtrller.relicCfg_AddSpellOption != null)
			{
				num += PlayerMgr.Inst.ItemCtrller.relicCfg_AddSpellOption.int1.result;
			}
			switch ((BattleMgr.Inst.CurrentLevel + 1 - 1) / 5)
			{
			case 0:
				list.Add(new ItemInfo(ItemType.Wand, PlayerMgr.Inst.BaData.GetWandFromPool(1)));
				list.Add(new ItemInfo(ItemType.Wand, PlayerMgr.Inst.BaData.GetWandFromPool(1)));
				break;
			case 1:
			{
				list.Add(new ItemInfo(ItemType.Spell, PlayerMgr.Inst.BaData.GetSpellFromPool(2, ItemDropType.Common)));
				for (int k = 1; k < num; k++)
				{
					list.Add(new ItemInfo(ItemType.Spell, PlayerMgr.Inst.BaData.GetSpellFromPool(1, ItemDropType.Rare)));
				}
				break;
			}
			case 2:
			{
				list.Add(new ItemInfo(ItemType.Spell, PlayerMgr.Inst.BaData.GetSpellFromPool(2, ItemDropType.Rare)));
				for (int l = 1; l < num; l++)
				{
					list.Add(new ItemInfo(ItemType.Spell, PlayerMgr.Inst.BaData.GetSpellFromPool(2, ItemDropType.Common)));
				}
				break;
			}
			case 3:
			case 4:
			{
				for (int j = 0; j < num; j++)
				{
					list.Add(new ItemInfo(ItemType.Spell, PlayerMgr.Inst.BaData.GetSpellFromPool(2, ItemDropType.Rare)));
				}
				break;
			}
			default:
			{
				for (int i = 0; i < num; i++)
				{
					list.Add(new ItemInfo(ItemType.Spell, PlayerMgr.Inst.BaData.GetSpellFromPool(2, ItemDropType.Rare)));
				}
				break;
			}
			}
			break;
		}
		default:
			Debug.LogError(type);
			break;
		case LevelRewardType.Wand:
		case LevelRewardType.MaxHP:
		case LevelRewardType.Store:
		case LevelRewardType.Process:
		case LevelRewardType.Spring:
		case LevelRewardType.None:
			break;
		}
		if (ScriptableObjMgr.Inst.testCtrller.Battle100PercentEpicItem && list.Count > 0)
		{
			switch (type)
			{
			case LevelRewardType.Spell:
				list[UnityEngine.Random.Range(0, list.Count)] = new ItemInfo(ItemType.Spell, PlayerMgr.Inst.BaData.GetSpellFromPool(1, ItemDropType.Epic));
				break;
			case LevelRewardType.Relic:
				list[UnityEngine.Random.Range(0, list.Count)] = new ItemInfo(ItemType.Relic, PlayerMgr.Inst.BaData.GetRelicFromPool(ItemDropType.Epic));
				break;
			}
		}
		return list;
	}

	public static BlobAssetReference<BlobArray<ItemInfo>> GetEliteOrBossItemInfos()
	{
		List<ItemInfo> list = new List<ItemInfo>();
		for (int i = 0; i < DataMgr.selectedWorldData.levelOfEnterDoorRecovery; i++)
		{
			if (BattleMgr.Inst.CurrentStage == 9 || BattleMgr.Inst.CurrentStage == 10)
			{
				if (LevelMgr.Inst.CurrentRewardType == LevelRewardType.Elite)
				{
					list.Add(new ItemInfo(ItemType.Resource, 32));
				}
				else
				{
					list.Add(new ItemInfo(ItemType.Resource, 33));
				}
			}
			else
			{
				list.Add(new ItemInfo(ItemType.Resource, 33));
			}
		}
		int num = UnityEngine.Random.Range(10, 21);
		int num2 = 0;
		int num3 = 0;
		switch (BattleMgr.Inst.CurrentStage)
		{
		case 1:
			num2 = 1;
			break;
		case 2:
			num2 = 2;
			num += 10;
			break;
		case 3:
			num += 5;
			break;
		case 4:
			num2 = 5;
			num += 15;
			break;
		case 5:
			num += 10;
			break;
		case 6:
			num2 = 7;
			num += 20;
			if (DataMgr.selectedWorldData.storyKillChapter3BossPickup)
			{
				num3 = 1;
			}
			break;
		case 7:
			num += 15;
			break;
		case 8:
			num2 = 9;
			num += 25;
			if (DataMgr.selectedWorldData.storyHardBossDropPickup)
			{
				num3 = 2;
			}
			break;
		case 9:
			num += 20;
			num /= 3;
			break;
		case 10:
			if (LevelMgr.Inst.CurrentRewardType == LevelRewardType.Elite)
			{
				num += 30;
				num /= 3;
				break;
			}
			num += 30;
			num2 = 11;
			if (DataMgr.selectedWorldData.storyFinishHardDropPickup)
			{
				num3 = 4;
			}
			break;
		case 300:
			num = 0;
			num2 = 0;
			num3 = 0;
			if (SpecialObj301EndlessMonsterSpawner.isBossFight)
			{
				long num4 = 10 + ((long)BattleMgr.Inst.EndlessCurrentStage - 1L) * 5;
				int @int = ResourceConfig.dic[145].int1;
				int int2 = ResourceConfig.dic[144].int1;
				for (int j = 0; j < num4 / @int; j++)
				{
					list.Add(new ItemInfo(ItemType.Resource, 145));
				}
				num4 %= @int;
				for (int k = 0; k < num4 / int2; k++)
				{
					list.Add(new ItemInfo(ItemType.Resource, 144));
				}
				num4 %= int2;
				for (int l = 0; l < num4; l++)
				{
					list.Add(new ItemInfo(ItemType.Resource, 131));
				}
			}
			break;
		default:
			Debug.LogError(BattleMgr.Inst.CurrentStage);
			break;
		}
		for (int m = 0; m < num; m++)
		{
			list.Add(new ItemInfo(ItemType.Resource, GetCrystalID()));
		}
		for (int n = 0; n < num2; n++)
		{
			list.Add(new ItemInfo(ItemType.Resource, GetBloodID()));
		}
		for (int num5 = 0; num5 < num3; num5++)
		{
			list.Add(new ItemInfo(ItemType.Resource, GetCoreID()));
		}
		return DTool.ListToBlobArray(list);
	}

	public static List<ItemInfo> GetExtraDrop(LevelRewardType type)
	{
		List<ItemInfo> list = new List<ItemInfo>();
		switch (type)
		{
		case LevelRewardType.Spell:
		case LevelRewardType.Relic:
		case LevelRewardType.MaxHP:
		case LevelRewardType.Coin:
		case LevelRewardType.Shortcut:
		{
			if (UnityEngine.Random.value <= 0.3333f)
			{
				list.Add(new ItemInfo(ItemType.Resource, GetCrystalID()));
			}
			int num = UnityEngine.Random.Range(0, 3);
			for (int i = 0; i < num; i++)
			{
				list.Add(new ItemInfo(ItemType.Resource, 11));
			}
			int weightRandom = GeneralTool.GetWeightRandom(55f, 7f, 13f, 16f, 9f);
			switch (weightRandom)
			{
			case 1:
				list.Add(new ItemInfo(ItemType.Resource, 12));
				break;
			case 2:
				list.Add(new ItemInfo(ItemType.Resource, 21));
				break;
			case 3:
				list.Add(new ItemInfo(ItemType.Potion, PlayerMgr.Inst.BaData.GetPotionFromPool()));
				break;
			case 4:
				list.Add(new ItemInfo(ItemType.Resource, 32));
				break;
			default:
				Debug.LogError(weightRandom);
				break;
			case 0:
				break;
			}
			break;
		}
		default:
			Debug.LogError(type);
			break;
		case LevelRewardType.Wand:
		case LevelRewardType.Store:
		case LevelRewardType.Process:
		case LevelRewardType.Spring:
		case LevelRewardType.Elite:
		case LevelRewardType.Boss:
		case LevelRewardType.Chapter:
		case LevelRewardType.None:
		case LevelRewardType.Ruined:
		case LevelRewardType.EndlessChapter:
			break;
		}
		return list;
	}

	public static int GetCoinCountWithRelicBonus(int coinCount)
	{
		if (PlayerMgr.Inst.ItemCtrller.relicCfg_MoreCoinOutput != null)
		{
			coinCount += Mathf.CeilToInt((float)(coinCount * PlayerMgr.Inst.ItemCtrller.relicCfg_MoreCoinOutput.int1.result) / 100f);
		}
		return coinCount;
	}

	public static int GetSpellOptionCount()
	{
		int num = 2;
		if (DataMgr.selectedWorldData.ActivateGirlHave4Pick2())
		{
			num = 4;
		}
		else if (DataMgr.selectedWorldData.ActivateGirlHave3Pick2())
		{
			num = 3;
		}
		if (PlayerMgr.Inst.ItemCtrller.relicCfg_AddSpellOption != null)
		{
			num += PlayerMgr.Inst.ItemCtrller.relicCfg_AddSpellOption.int1.result;
		}
		if (PlayerMgr.Inst.ItemCtrller.curseCfg_LostSpellOption != null)
		{
			num -= PlayerMgr.Inst.ItemCtrller.curseCfg_LostSpellOption.int1.result;
		}
		return num;
	}

	public static int GetRelicOptionCount()
	{
		int num = 3;
		if (PlayerMgr.Inst.ItemCtrller.curseCfg_RelicReduce != null)
		{
			num -= PlayerMgr.Inst.ItemCtrller.curseCfg_RelicReduce.int1.result;
			if (num < 1)
			{
				Debug.LogError("为什么遗物数量小于1!");
				num = 1;
			}
		}
		if (PlayerMgr.Inst.ItemCtrller.relicCfg_AddRelicOption != null)
		{
			num += PlayerMgr.Inst.ItemCtrller.relicCfg_AddRelicOption.int1.result;
		}
		return num;
	}
}
You are not using the latest version of the tool, please update.
Latest version is '11.3.0.10298' (yours is '9.0.0.7889')

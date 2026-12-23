using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class UIGallerySlot : MonoBehaviour, IPointerEnterHandler, IEventSystemHandler, IPointerClickHandler
{
	public Image image_BG;

	public Image image_Icon;

	public Image image_SpellStar1;

	public Image image_SpellStar2;

	public GameObject SpellBaned;

	public Sprite sprite_Hover;

	public Sprite sprite_Unhover;

	private Action<UIGallerySlot> enterSlot;

	private bool isF8;

	private bool isEndlessGallery;

	public GalleryCategory Category { get; private set; }

	public int Level1ID { get; private set; }

	public SpellConfig SpellCfg { get; private set; }

	public bool IsLocked { get; private set; }

	public void Initialize(UIGallery uiGallery, GalleryCategory category, int level1ID)
	{
		Initialize(uiGallery.SlotEnter, category, level1ID, level1ID, endless: false, uiGallery.IsF8);
	}

	public void Initialize(Action<UIGallerySlot> enterSlot, GalleryCategory category, int level1ID, int unlockID, bool endless, bool isF8 = false)
	{
		this.enterSlot = enterSlot;
		this.isF8 = isF8;
		isEndlessGallery = endless;
		Category = category;
		Level1ID = level1ID;
		switch (category)
		{
		case GalleryCategory.Monster:
			image_Icon.sprite = ABResources.LoadAsset<Sprite>(UnitConfig.map[level1ID].GetIconPath());
			IsLocked = !DataMgr.selectedWorldData.galleryUnlockedMonsters.Contains(level1ID);
			break;
		case GalleryCategory.Boss:
			image_Icon.sprite = ABResources.LoadAsset<Sprite>(UnitConfig.map[level1ID].GetIconPath());
			IsLocked = !DataMgr.selectedWorldData.galleryUnlockedBosses.Contains(level1ID);
			break;
		case GalleryCategory.Spell:
			SpellUpdate(1);
			break;
		case GalleryCategory.Wand:
			image_Icon.sprite = ABResources.LoadAsset<Sprite>(WandConfig.dic[level1ID].GetIconPath());
			IsLocked = !DataMgr.selectedWorldData.galleryUnlockedWands.Contains(level1ID);
			break;
		case GalleryCategory.Relic:
		{
			RelicConfig relicConfig = (endless ? RelicConfig._endlessRelicDic[level1ID] : RelicConfig.dic[level1ID]);
			image_Icon.sprite = ABResources.LoadAsset<Sprite>(relicConfig.GetIconPath());
			IsLocked = !DataMgr.selectedWorldData.galleryUnlockedRelics.Contains(unlockID);
			break;
		}
		case GalleryCategory.Potion:
		{
			PotionConfig potionConfig = (endless ? PotionConfig._endlessPotionDic[level1ID] : PotionConfig._dic[level1ID]);
			image_Icon.sprite = ABResources.LoadAsset<Sprite>(potionConfig.GetIconPath());
			IsLocked = !DataMgr.selectedWorldData.galleryUnlockedPotions.Contains(unlockID);
			break;
		}
		case GalleryCategory.Curse:
		{
			CurseConfig curseConfig = (endless ? CurseConfig._endlessCurseDic[level1ID] : CurseConfig._dic[level1ID]);
			image_Icon.sprite = ABResources.LoadAsset<Sprite>(curseConfig.GetIconPath());
			IsLocked = !DataMgr.selectedWorldData.galleryUnlockedCurses.Contains(unlockID);
			break;
		}
		default:
			Debug.LogError(category);
			break;
		}
		if (isF8 || EndlessSpellLevels.GalleryUnlockOverride)
		{
			IsLocked = false;
		}
		if (IsLocked)
		{
			image_Icon.color = Color.black;
		}
		else
		{
			image_Icon.color = Color.white;
		}
	}

	public void SpellUpdate(int level)
	{
		bool flag = isF8 || EndlessSpellLevels.GalleryUnlockOverride;
		if (flag)
		{
			SpellCfg = EndlessSpellLevels.GetTestingConfig(Level1ID, level, isEndlessGallery);
		}
		else
		{
			SpellConfig spellConfig = SpellConfig.dic[Level1ID];
			int max = ((spellConfig.dropType == ItemDropType.Special) ? 1 : EndlessSpellLevels.UnlockedMax(spellConfig, isEndlessGallery));
			int num = SpellId.WithLevel(Level1ID, Mathf.Clamp(level, 1, max));
			if (isEndlessGallery)
			{
				num = SpellConfig.ResolveEndlessID(num);
			}
			SpellCfg = SpellConfig.dic[num];
		}
		image_Icon.sprite = ABResources.LoadAsset<Sprite>(SpellCfg.GetIconPath());
		IsLocked = !flag && !DataMgr.selectedWorldData.IsSpellGalleryUnlocked(SpellCfg.id);
		SpellLevelMarkers.Set(image_SpellStar1.gameObject, image_SpellStar2.gameObject, (!IsLocked) ? SpellCfg.level : 0, isInventorySlot: false, 0.85f, null, null, isEndlessGallery);
		image_Icon.color = (IsLocked ? Color.black : Color.white);
	}

	public void Hover()
	{
		image_BG.sprite = sprite_Hover;
	}

	public void Unhover()
	{
		image_BG.sprite = sprite_Unhover;
	}

	public static void PlayF8ClickFeedback(Transform slotTransform)
	{
		slotTransform.DOComplete();
		Vector3 localScale = slotTransform.localScale;
		DOTween.Sequence().Append(slotTransform.DOScale(localScale * 0.85f, 0.05f)).Append(slotTransform.DOScale(localScale, 0.12f).SetEase(Ease.OutBack))
			.SetTarget(slotTransform)
			.SetUpdate(isIndependentUpdate: true)
			.SetLink(slotTransform.gameObject);
	}

	public void OnPointerEnter(PointerEventData eventData)
	{
		if (GameMgr.IsMobile_Static)
		{
			if (eventData != null)
			{
				return;
			}
			OnPointerClick(null);
		}
		enterSlot(this);
		if (eventData != null)
		{
			SEMgr.Inst.uiButtonSwitch.PlaySE();
		}
	}

	public void OnPointerClick(PointerEventData eventData)
	{
		if (isF8 && eventData != null && eventData.button == PointerEventData.InputButton.Left)
		{
			enterSlot(this);
			PlayF8ClickFeedback(base.transform);
			CommandLineMgr.Inst.RunGalleryCommand(Category, (Category == GalleryCategory.Spell) ? SpellCfg.id : Level1ID, base.transform.position);
		}
		else if (GameMgr.IsMobile_Static)
		{
			enterSlot(this);
			if (eventData != null)
			{
				SEMgr.Inst.uiButtonSwitch.PlaySE();
			}
		}
	}
}
You are not using the latest version of the tool, please update.
Latest version is '11.3.0.10298' (yours is '9.0.0.7889')

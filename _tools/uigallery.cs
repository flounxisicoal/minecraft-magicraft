using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[GameUISingletonPrefab("UIGallery")]
public class UIGallery : GameUI
{
	public enum galleryType
	{
		Menu,
		GalleryTable
	}

	public galleryType type = galleryType.GalleryTable;

	public GameObject rootObj;

	public CanvasGroup CanvasGroup;

	public GameObject SetActive;

	public List<GameObject> goToggleSelected;

	public List<GameObject> goToggleSpellSelected;

	public GameObject pfb_UIGallerySlot;

	public List<GalleryContains> galleryContains;

	public Text text_StatisticsMonster;

	public Text text_StatisticsBoss;

	public Text text_StatisticsWand;

	public Text text_StatisticsSpell;

	public Text text_StatisticsRelic;

	public Text text_StatisticsPotion;

	public Text text_StatisticsCurse;

	public Animator anima;

	[Header("Monster")]
	public Image image_MonsterIcon;

	public Text text_MonsterName;

	public Text text_MonsterDesc;

	[Header("Boss")]
	public Image image_BossIcon;

	public Text text_BossName;

	public Text text_BossDesc;

	[Header("Wand")]
	public Image image_WandIcon;

	public Text text_WandName;

	public Text text_MaxMp;

	public Text text_ShootInterval;

	public Text text_mpRecovery;

	public Text text_CD;

	public Text text_info;

	public GameObject gameobject_Line1;

	public GameObject gameobject_Line2;

	public GameObject gameobject_normalSlotContent;

	public GameObject gameobject_postSlotContent;

	public GameObject content;

	public UISlotWandExternal ui_gamepadcontrolshow;

	[Header("Spell")]
	public Text text_SwitchTextLevel;

	public Image image_SpellIcon;

	public Text text_SpellName;

	public Text text_SpellUseType;

	public Text text_SpellRarity;

	public Text text_SpellInfo;

	public Image image_SpellCost;

	public Text text_SpellCost;

	public Text text_SpellAdditionInfo;

	public Text text_SpellAssistDesc;

	public Toggle toggle_SpellLevel1;

	public Toggle toggle_SpellLevel2;

	public Toggle toggle_SpellLevel3;

	public Toggle toggle_SpellLevel4;

	public GameObject spellLine1;

	[Header("Relic")]
	public Image image_RelicIcon;

	public Text text_RelicName;

	public Text text_RelicUseType;

	public Text text_RelicRarity;

	public Text text_RelicInfo;

	public GameObject image_RelicAdditionInfoDelimiter;

	public Text text_RelicAdditionInfo;

	[Header("Potion")]
	public Image image_PotionIcon;

	public Text text_PotionName;

	public Text text_PotionInfo;

	[Header("Curse")]
	public Image image_CurseIcon;

	public Text text_CurseName;

	public Text text_CurseUseType;

	public Text text_CurseRarity;

	public Text text_CurseInfo;

	[Header("LanguageChange")]
	public Text text_MonsterHP;

	public Text text_MonsterKilled;

	public Text text_BossHP;

	public Text text_BossKilled;

	public Text text_RelicMaxLevel;

	public Text text_CurseMaxLevel;

	public Text text_RelicGetTime;

	public Text text_PotionUseTime;

	public Text text_CurseGetTime;

	[Header("Gamepad")]
	public int widthCount;

	public int heightCount;

	public Toggle[] toggles;

	public Transform[] tsf_Contents;

	public Custom_ScrollRect[] scrollRects;

	public UpdatButtonShow[] updatebuttonshows;

	public GameObject gamepadcontrolshow;

	public GameObject KeySwitchControlShow;

	private List<UIGallerySlot> monsterSlots = new List<UIGallerySlot>();

	private List<UIGallerySlot> bossSlots = new List<UIGallerySlot>();

	private readonly List<(UIGallerySlot slot, int id)> spellSlots = new List<(UIGallerySlot, int)>();

	private readonly List<(UIGallerySlot slot, int id)> wandSlots = new List<(UIGallerySlot, int)>();

	private readonly List<(UIGallerySlot slot, int id)> relicSlots = new List<(UIGallerySlot, int)>();

	private List<UIGallerySlot> potionSlots = new List<UIGallerySlot>();

	private List<UIGallerySlot> curseSlots = new List<UIGallerySlot>();

	private UIGallerySlot _monsterSlot;

	private UIGallerySlot _bossSlot;

	private UIGallerySlot _spellSlot;

	private UIGallerySlot _wandSlot;

	private UIGallerySlot _relicSlot;

	private UIGallerySlot _potionSlot;

	private UIGallerySlot _curseSlot;

	private List<UnitConfig> _unityListSorted;

	private int _onToggleIndex;

	private bool scrolldown;

	private int[] gamepadSelectedSlotIndexs = new int[7];

	private int[] gamepadSelectedcategoryIndexs = new int[7];

	private UIGallerySlot[] hoveredSlots;

	private bool[] slotLoaded;

	private bool showMechanicalCityItems;

	private bool hasGalleryUnlockOverride;

	private static readonly GalleryCategory[] MechanicalCityCategories = new GalleryCategory[3]
	{
		GalleryCategory.Spell,
		GalleryCategory.Wand,
		GalleryCategory.Relic
	};

	public bool IsF8 { get; private set; }

	public SpellLevelSelector SpellLevels { get; private set; }

	public bool[] slotInited { get; set; }

	protected override void RegistarWhenInit()
	{
		EventMgr.LanguageChange = (Action)Delegate.Combine(EventMgr.LanguageChange, new Action(LanguageChange));
		EventMgr.InputChange = (Action)Delegate.Combine(EventMgr.InputChange, new Action(InputChange));
		EventMgr.GalleryUnlocked = (Action<GalleryCategory, int>)Delegate.Combine(EventMgr.GalleryUnlocked, new Action<GalleryCategory, int>(OnGalleryUnlocked));
	}

	protected override void RegistarOnlyWhenOpen()
	{
		EventMgr.GamepadDpadRepeat = (Action<Vector2>)Delegate.Combine(EventMgr.GamepadDpadRepeat, new Action<Vector2>(OnGamepadDpadRepeat));
		base.inputActions.Player.LeftStick.performed += GamepadDirectPerformed_Stick;
		base.inputActions.Player.Drink.performed += GamepaDrinkPerformed;
		if (type == galleryType.GalleryTable)
		{
			base.inputActions.Player.GamepadLB.performed += GamepadLBPerformed;
			base.inputActions.Player.GamepadRB.performed += GamepadRBPerformed;
			base.inputActions.Player.WASD.performed += WASDPerformed;
		}
		else
		{
			base.inputActions.Player.GamepadLT.performed += GamepadLBPerformed;
			base.inputActions.Player.GamepadRT.performed += GamepadRBPerformed;
			base.inputActions.Player.KeyboardQ.performed += QPerformed;
			base.inputActions.Player.KeyboardE.performed += EPerformed;
		}
	}

	protected override void UnRegistarOnlyWhenHide()
	{
		if (type == galleryType.GalleryTable)
		{
			base.inputActions.Player.GamepadLB.performed -= GamepadLBPerformed;
			base.inputActions.Player.GamepadRB.performed -= GamepadRBPerformed;
			base.inputActions.Player.WASD.performed -= WASDPerformed;
		}
		else
		{
			base.inputActions.Player.GamepadLT.performed -= GamepadLBPerformed;
			base.inputActions.Player.GamepadRT.performed -= GamepadRBPerformed;
			base.inputActions.Player.KeyboardQ.performed -= QPerformed;
			base.inputActions.Player.KeyboardE.performed -= EPerformed;
		}
		EventMgr.GamepadDpadRepeat = (Action<Vector2>)Delegate.Remove(EventMgr.GamepadDpadRepeat, new Action<Vector2>(OnGamepadDpadRepeat));
		base.inputActions.Player.LeftStick.performed -= GamepadDirectPerformed_Stick;
		base.inputActions.Player.Drink.performed -= GamepaDrinkPerformed;
	}

	protected override void UnRegistarWhenDestroy()
	{
		EventMgr.LanguageChange = (Action)Delegate.Remove(EventMgr.LanguageChange, new Action(LanguageChange));
		EventMgr.InputChange = (Action)Delegate.Remove(EventMgr.InputChange, new Action(InputChange));
		EventMgr.GalleryUnlocked = (Action<GalleryCategory, int>)Delegate.Remove(EventMgr.GalleryUnlocked, new Action<GalleryCategory, int>(OnGalleryUnlocked));
	}

	private void OnGalleryUnlocked(GalleryCategory category, int id)
	{
		slotInited[(int)category] = false;
		if (category == GalleryCategory.Boss && id == 509901)
		{
			slotLoaded[0] = (slotLoaded[1] = false);
			slotInited[0] = false;
			_monsterSlot = (_bossSlot = null);
		}
	}

	private void GamepaDrinkPerformed(InputAction.CallbackContext context)
	{
		if (UIMgr.Inst.InputType == PlayerInputType.Gamepad && base.IsOpen && GetListPanel(GalleryCategory.Spell).gameObject.activeSelf)
		{
			SEMgr.Inst.uiSwitch.PlaySE();
			SpellLevels.Cycle();
		}
	}

	private void GamepadLBPerformed(InputAction.CallbackContext context)
	{
		if (UIMgr.Inst.InputType == PlayerInputType.Gamepad && base.IsOpen)
		{
			SwitchLeft();
		}
	}

	private void GamepadRBPerformed(InputAction.CallbackContext context)
	{
		if (UIMgr.Inst.InputType == PlayerInputType.Gamepad && base.IsOpen)
		{
			SwitchRight();
		}
	}

	private void EPerformed(InputAction.CallbackContext obj)
	{
		if (base.IsOpen)
		{
			SwitchRight();
		}
	}

	private void QPerformed(InputAction.CallbackContext obj)
	{
		if (base.IsOpen)
		{
			SwitchLeft();
		}
	}

	private void OnGamepadDpadRepeat(Vector2 direction)
	{
		if (UIMgr.Inst.InputType != PlayerInputType.Gamepad || !base.IsOpen)
		{
			return;
		}
		for (int i = 0; i < toggles.Length; i++)
		{
			if (toggles[i].isOn)
			{
				_onToggleIndex = i;
				break;
			}
		}
		Directioninput(direction);
	}

	private void GamepadDirectPerformed_Stick(InputAction.CallbackContext context)
	{
		if (UIMgr.Inst.InputType != PlayerInputType.Gamepad || !base.IsOpen)
		{
			return;
		}
		for (int i = 0; i < toggles.Length; i++)
		{
			if (toggles[i].isOn)
			{
				_onToggleIndex = i;
				break;
			}
		}
		Vector2 vector = context.ReadValue<Vector2>();
		vector = ControlMgr.Inst.RampVector2(vector, ControlMgr.rampType.FourDirectionNotPrecise);
		Directioninput(vector);
	}

	private void Directioninput(Vector2 _direct)
	{
		if (!TryGetGamepadSelectedSlot(_onToggleIndex, out var _))
		{
			return;
		}
		int num = gamepadSelectedSlotIndexs[_onToggleIndex];
		int num2 = gamepadSelectedcategoryIndexs[_onToggleIndex];
		List<LayoutGroup> gridLayoutGroups = galleryContains[_onToggleIndex].GridLayoutGroups;
		List<LayoutGroup> list = gridLayoutGroups.Where((LayoutGroup group) => group.gameObject.activeSelf && group.transform.childCount > 0).ToList();
		int currentParentID = list.IndexOf(gridLayoutGroups[gamepadSelectedcategoryIndexs[_onToggleIndex]]);
		CustomNavTool.Nav(_direct, ref gamepadSelectedSlotIndexs[_onToggleIndex], ref currentParentID, list, widthCount);
		gamepadSelectedcategoryIndexs[_onToggleIndex] = gridLayoutGroups.IndexOf(list[currentParentID]);
		if (TryGetGamepadSelectedSlot(_onToggleIndex, out var selectedSlot2))
		{
			GeneralTool.ScrollToPadSelected(galleryContains[_onToggleIndex].PanelLists.GetComponentInChildren<ScrollRect>(), galleryContains[_onToggleIndex].ContentRoot.GetComponent<RectTransform>(), selectedSlot2.GetComponent<RectTransform>());
			if (num != gamepadSelectedSlotIndexs[_onToggleIndex] || num2 != gamepadSelectedcategoryIndexs[_onToggleIndex])
			{
				SlotEnter(selectedSlot2);
			}
		}
	}

	private bool TryGetGamepadSelectedSlot(int toggleIndex, out UIGallerySlot selectedSlot)
	{
		selectedSlot = null;
		if (toggleIndex < 0 || toggleIndex >= galleryContains.Count || toggleIndex >= gamepadSelectedSlotIndexs.Length || toggleIndex >= gamepadSelectedcategoryIndexs.Length)
		{
			return false;
		}
		List<LayoutGroup> gridLayoutGroups = galleryContains[toggleIndex].GridLayoutGroups;
		if (gridLayoutGroups == null || gridLayoutGroups.Count == 0)
		{
			return false;
		}
		int num = Mathf.Clamp(gamepadSelectedcategoryIndexs[toggleIndex], 0, gridLayoutGroups.Count - 1);
		if (!IsVisibleItemGroup(gridLayoutGroups[num]))
		{
			num = gridLayoutGroups.FindIndex(IsVisibleItemGroup);
			if (num < 0)
			{
				return false;
			}
		}
		Transform transform = gridLayoutGroups[num].transform;
		int num2 = Mathf.Clamp(gamepadSelectedSlotIndexs[toggleIndex], 0, transform.childCount - 1);
		gamepadSelectedcategoryIndexs[toggleIndex] = num;
		gamepadSelectedSlotIndexs[toggleIndex] = num2;
		selectedSlot = transform.GetChild(num2).GetComponent<UIGallerySlot>();
		return selectedSlot != null;
	}

	private void WASDPerformed(InputAction.CallbackContext context)
	{
		if (base.IsOpen)
		{
			Vector2 vector = context.ReadValue<Vector2>();
			if (vector == Vector2.left)
			{
				SwitchLeft();
			}
			else if (vector == Vector2.right)
			{
				SwitchRight();
			}
		}
	}

	private void SwitchLeft()
	{
		for (int num = toggles.Length - 1; num >= 0; num--)
		{
			if (toggles[num].isOn)
			{
				if (num == 0)
				{
					toggles[toggles.Length - 1].isOn = true;
				}
				else
				{
					toggles[num - 1].isOn = true;
				}
				break;
			}
		}
	}

	private void SwitchRight()
	{
		for (int i = 0; i < toggles.Length; i++)
		{
			if (toggles[i].isOn)
			{
				if (i == toggles.Length - 1)
				{
					toggles[0].isOn = true;
				}
				else
				{
					toggles[i + 1].isOn = true;
				}
				break;
			}
		}
	}

	private void SwitchSpellSort()
	{
		GalleryContains obj = galleryContains.First((GalleryContains x) => x.galleryType == GalleryCategory.Spell);
		obj.groupType = ((obj.groupType == GalleryContains.GalleryGroupType.SpellType) ? GalleryContains.GalleryGroupType.Rare : GalleryContains.GalleryGroupType.SpellType);
	}

	private void LanguageChange()
	{
		text_SwitchTextLevel.text = 1000413.GetText() + ": ";
		if (base.init && (bool)tsf_Contents[_onToggleIndex] && tsf_Contents[_onToggleIndex].childCount >= gamepadSelectedSlotIndexs[_onToggleIndex] + 1)
		{
			Transform child = tsf_Contents[_onToggleIndex].GetChild(gamepadSelectedSlotIndexs[_onToggleIndex]);
			if ((bool)child && (bool)child.GetComponent<Text>())
			{
				child.GetComponent<Text>().text = 1000413.GetText();
			}
		}
		if (_monsterSlot != null)
		{
			_monsterSlot.OnPointerEnter(null);
		}
		if (_bossSlot != null)
		{
			_bossSlot.OnPointerEnter(null);
		}
		if (_spellSlot != null)
		{
			_spellSlot.OnPointerEnter(null);
		}
		if (_wandSlot != null)
		{
			_wandSlot.OnPointerEnter(null);
		}
		if (_relicSlot != null)
		{
			_relicSlot.OnPointerEnter(null);
		}
		if (_potionSlot != null)
		{
			_potionSlot.OnPointerEnter(null);
		}
		if (_curseSlot != null)
		{
			_curseSlot.OnPointerEnter(null);
		}
		galleryContains.ForEach(delegate(GalleryContains x)
		{
			x.UpdateLanguate(IsF8 || EndlessSpellLevels.GalleryUnlockOverride);
		});
	}

	private void InputChange()
	{
		UpdatButtonShow[] array = updatebuttonshows;
		for (int i = 0; i < array.Length; i++)
		{
			array[i].UpdateButton();
		}
		switch (UIMgr.Inst.InputType)
		{
		case PlayerInputType.Keyboard:
			gamepadcontrolshow.SetActive(value: false);
			break;
		case PlayerInputType.Gamepad:
		{
			gamepadcontrolshow.SetActive(value: true);
			if (hoveredSlots == null)
			{
				break;
			}
			for (int j = 0; j < hoveredSlots.Length; j++)
			{
				if (hoveredSlots[j] != null)
				{
					gamepadSelectedSlotIndexs[j] = hoveredSlots[j].transform.GetSiblingIndex();
				}
			}
			break;
		}
		default:
			Debug.LogError(UIMgr.Inst.InputType);
			break;
		}
	}

	protected override IEnumerator OnInit()
	{
		EnsureSpellLevelSelector();
		_unityListSorted = UnitConfig.ShallowCopyListSorted();
		InitializeGalleryGroups();
		LanguageChange();
		CreateUIIE();
		yield return null;
	}

	private void InitializeGalleryGroups()
	{
		hasGalleryUnlockOverride = EndlessSpellLevels.GalleryUnlockOverride;
		showMechanicalCityItems = JIHCHGBJDKK.BKMNBHHLFLP || hasGalleryUnlockOverride;
		foreach (GalleryContains galleryContain in galleryContains)
		{
			bool num = Array.IndexOf(MechanicalCityCategories, galleryContain.galleryType) >= 0;
			if (num)
			{
				EnsureMechanicalCityGroup(galleryContain);
			}
			galleryContain.Init();
			if (num)
			{
				SetMechanicalCityGroupVisible(galleryContain, visible: false);
			}
		}
	}

	private static void EnsureMechanicalCityGroup(GalleryContains category)
	{
		Transform transform = category.ContentRoot.transform;
		GridLayoutGroup[] componentsInChildren = transform.GetComponentsInChildren<GridLayoutGroup>(includeInactive: true);
		int num = ((category.galleryType == GalleryCategory.Wand) ? 5 : 4);
		if (componentsInChildren.Length <= num)
		{
			Transform transform2 = componentsInChildren[0].transform;
			Transform transform3 = UnityEngine.Object.Instantiate(transform.GetChild(transform2.GetSiblingIndex() - 1), transform, worldPositionStays: false);
			Transform obj = UnityEngine.Object.Instantiate(transform2, transform, worldPositionStays: false);
			transform3.name = "Title_MechanicalCity";
			obj.name = "Content_MechanicalCity";
			transform3.SetSiblingIndex(0);
			obj.SetSiblingIndex(1);
		}
	}

	internal static void SetMechanicalCityGroupVisible(GalleryContains category, bool visible)
	{
		category.Titles[0].transform.parent.gameObject.SetActive(visible);
		category.GridLayoutGroups[0].gameObject.SetActive(visible);
	}

	private static bool IsVisibleItemGroup(LayoutGroup group)
	{
		if (group != null && group.gameObject.activeSelf)
		{
			return group.transform.childCount > 0;
		}
		return false;
	}

	private void RefreshItemAvailability(bool haveEndlessDlc)
	{
		bool unlockOverride = EndlessSpellLevels.GalleryUnlockOverride;
		if (hasGalleryUnlockOverride != unlockOverride)
		{
			hasGalleryUnlockOverride = unlockOverride;
			Array.Clear(slotInited, 0, slotInited.Length);
			slotLoaded[0] = false;
			slotLoaded[1] = false;
			_monsterSlot = (_bossSlot = null);
			galleryContains.ForEach(delegate(GalleryContains x)
			{
				x.UpdateLanguate(IsF8 || unlockOverride);
			});
		}
		bool flag = haveEndlessDlc || unlockOverride;
		if (showMechanicalCityItems != flag)
		{
			showMechanicalCityItems = flag;
			GalleryCategory[] mechanicalCityCategories = MechanicalCityCategories;
			for (int i = 0; i < mechanicalCityCategories.Length; i++)
			{
				int num = (int)mechanicalCityCategories[i];
				slotLoaded[num] = false;
				slotInited[num] = false;
				hoveredSlots[num] = null;
				gamepadSelectedcategoryIndexs[num] = 0;
				gamepadSelectedSlotIndexs[num] = 0;
			}
			_spellSlot = (_wandSlot = (_relicSlot = null));
		}
	}

	private bool ShouldHideSecretBoss(int id)
	{
		if (id == 509901 && !IsF8 && !hasGalleryUnlockOverride)
		{
			return !DataMgr.selectedWorldData.galleryUnlockedBosses.Contains(id);
		}
		return false;
	}

	private static bool IsMonsterGalleryType(UnitType type)
	{
		if (type != UnitType.Monster && type != UnitType.WillAttack && type != UnitType.NotAttack)
		{
			return type == UnitType.Brittleness;
		}
		return true;
	}

	private void SetF8Mode(bool isF8)
	{
		if (IsF8 != isF8)
		{
			IsF8 = isF8;
			if (base.init)
			{
				Array.Clear(slotInited, 0, slotInited.Length);
				slotLoaded[0] = false;
				slotLoaded[1] = false;
				slotLoaded[2] = false;
				LanguageChange();
			}
		}
	}

	public void ShowInitFromMenu()
	{
		SetF8Mode(isF8: false);
		UIMgr.Inst.UIMenu.GalleryDot.enabled = false;
		DataMgr.selectedWorldData.MenuGalleryDot = false;
		ShowInit();
	}

	public void ShowInitFromIneract(bool isF8 = false)
	{
		SetF8Mode(isF8);
		ShowInit();
	}

	private void CreateUIIE()
	{
		rootObj.SetActive(value: true);
		anima.enabled = false;
		CanvasGroup.alpha = 0f;
		hoveredSlots = new UIGallerySlot[toggles.Length];
		gamepadSelectedSlotIndexs = new int[toggles.Length];
		slotLoaded = new bool[toggles.Length];
		slotInited = new bool[toggles.Length];
		CanvasGroup.alpha = 1f;
		Toggle[] array = toggles;
		foreach (Toggle toggle in array)
		{
			if (toggle.isOn)
			{
				toggle.onValueChanged.Invoke(arg0: true);
			}
		}
		InputChange();
		anima.enabled = true;
	}

	private void loadMonsterBossSlots()
	{
		slotLoaded[0] = true;
		slotLoaded[1] = true;
		monsterSlots.Clear();
		bossSlots.Clear();
		GetGridlayoutGroups(GalleryCategory.Monster).ForEach(delegate(LayoutGroup x)
		{
			x.transform.DestroyAllChildImmediate();
		});
		GetGridlayoutGroups(GalleryCategory.Boss).ForEach(delegate(LayoutGroup x)
		{
			x.transform.DestroyAllChildImmediate();
		});
		foreach (UnitConfig item in _unityListSorted)
		{
			int index = Mathf.Clamp((int)(item.appearChapter / 10f) - 1, 0, 4);
			if (item.inGallery && item.appearChapter < 500f)
			{
				if (IsMonsterGalleryType(item.unitType))
				{
					UIGallerySlot component = UnityEngine.Object.Instantiate(pfb_UIGallerySlot, GetGridlayoutGroups(GalleryCategory.Monster)[index].transform).GetComponent<UIGallerySlot>();
					monsterSlots.Add(component);
				}
				else if (item.unitType == UnitType.Elite)
				{
					UIGallerySlot component2 = UnityEngine.Object.Instantiate(pfb_UIGallerySlot, GetGridlayoutGroups(GalleryCategory.Boss)[index].transform).GetComponent<UIGallerySlot>();
					bossSlots.Add(component2);
					component2.Initialize(this, GalleryCategory.Boss, item.id);
				}
			}
		}
		foreach (UnitConfig item2 in _unityListSorted)
		{
			int index2 = Mathf.Clamp((int)(item2.appearChapter / 10f) - 1, 0, 4);
			if (item2.inGallery && item2.appearChapter < 500f && item2.unitType == UnitType.Boss && !ShouldHideSecretBoss(item2.id))
			{
				UIGallerySlot component3 = UnityEngine.Object.Instantiate(pfb_UIGallerySlot, GetGridlayoutGroups(GalleryCategory.Boss)[index2].transform).GetComponent<UIGallerySlot>();
				bossSlots.Add(component3);
			}
		}
	}

	private void loadSpellSlots()
	{
		slotLoaded[2] = true;
		slotInited[2] = false;
		hoveredSlots[2] = (_spellSlot = null);
		gamepadSelectedcategoryIndexs[2] = (gamepadSelectedSlotIndexs[2] = 0);
		spellSlots.Clear();
		GalleryContains galleryContains = this.galleryContains.First((GalleryContains x) => x.galleryType == GalleryCategory.Spell);
		List<LayoutGroup> gridLayoutGroups = galleryContains.GridLayoutGroups;
		gridLayoutGroups.ForEach(delegate(LayoutGroup x)
		{
			x.transform.DestroyAllChildImmediate();
		});
		foreach (SpellConfig item in SpellConfig.list)
		{
			if (item.IsVisibleInGallery(IsF8))
			{
				bool isEndlessGalleryExclusive = item.IsEndlessGalleryExclusive;
				if (!isEndlessGalleryExclusive || showMechanicalCityItems || (IsF8 && SpellWorkbenchUnlocks.IsDisplayedSpell(item)))
				{
					int index = (int)((!isEndlessGalleryExclusive) ? (item.useType + 1) : SpellType.Missile);
					UIGallerySlot component = UnityEngine.Object.Instantiate(pfb_UIGallerySlot, gridLayoutGroups[index].transform).GetComponent<UIGallerySlot>();
					spellSlots.Add((component, item.id));
				}
			}
		}
		SetMechanicalCityGroupVisible(galleryContains, gridLayoutGroups[0].transform.childCount > 0);
	}

	private void loadWandSlots()
	{
		slotLoaded[3] = true;
		wandSlots.Clear();
		GalleryContains galleryContains = this.galleryContains.First((GalleryContains x) => x.galleryType == GalleryCategory.Wand);
		List<LayoutGroup> gridLayoutGroups = galleryContains.GridLayoutGroups;
		gridLayoutGroups.ForEach(delegate(LayoutGroup x)
		{
			x.transform.DestroyAllChildImmediate();
		});
		foreach (WandConfig item in WandConfig.list)
		{
			if (item.dropStage >= 1 && item.dropStage <= 10)
			{
				bool flag = item.dropStage == 10;
				if (!flag || showMechanicalCityItems)
				{
					int index = ((!flag) ? (item.dropStage / 2 + 1) : 0);
					UIGallerySlot component = UnityEngine.Object.Instantiate(pfb_UIGallerySlot, gridLayoutGroups[index].transform).GetComponent<UIGallerySlot>();
					wandSlots.Add((component, item.id));
				}
			}
		}
		SetMechanicalCityGroupVisible(galleryContains, gridLayoutGroups[0].transform.childCount > 0);
	}

	private void loadRelicSlots()
	{
		slotLoaded[4] = true;
		relicSlots.Clear();
		GalleryContains galleryContains = this.galleryContains.First((GalleryContains x) => x.galleryType == GalleryCategory.Relic);
		List<LayoutGroup> gridLayoutGroups = galleryContains.GridLayoutGroups;
		gridLayoutGroups.ForEach(delegate(LayoutGroup x)
		{
			x.transform.DestroyAllChildImmediate();
		});
		foreach (RelicConfig item in RelicConfig._list)
		{
			if (item.dropType != 0 && item.abilityType != RelicAbilityType.EndlessExtraHP)
			{
				bool isEndlessGalleryExclusive = item.IsEndlessGalleryExclusive;
				if (!isEndlessGalleryExclusive || showMechanicalCityItems)
				{
					int index = (int)((!isEndlessGalleryExclusive) ? item.dropType : ItemDropType.None);
					UIGallerySlot component = UnityEngine.Object.Instantiate(pfb_UIGallerySlot, gridLayoutGroups[index].transform).GetComponent<UIGallerySlot>();
					relicSlots.Add((component, item.id));
				}
			}
		}
		SetMechanicalCityGroupVisible(galleryContains, gridLayoutGroups[0].transform.childCount > 0);
	}

	private void loadPotionSlots()
	{
		slotLoaded[5] = true;
		potionSlots.Clear();
		GetGridlayoutGroups(GalleryCategory.Potion).ForEach(delegate(LayoutGroup x)
		{
			x.transform.DestroyAllChildImmediate();
		});
		for (int num = PotionConfig._list.Count - 1; num >= 0; num--)
		{
			UIGallerySlot component = UnityEngine.Object.Instantiate(pfb_UIGallerySlot, GetGridlayoutGroups(GalleryCategory.Potion)[0].transform).GetComponent<UIGallerySlot>();
			potionSlots.Add(component);
		}
	}

	private void loadCurseSlots()
	{
		slotLoaded[6] = true;
		curseSlots.Clear();
		GetGridlayoutGroups(GalleryCategory.Curse).ForEach(delegate(LayoutGroup x)
		{
			x.transform.DestroyAllChildImmediate();
		});
		foreach (CurseConfig item in CurseConfig._list)
		{
			if (item.dropType != 0)
			{
				UIGallerySlot component = UnityEngine.Object.Instantiate(pfb_UIGallerySlot, GetGridlayoutGroups(GalleryCategory.Curse)[(int)(item.dropType - 1)].transform).GetComponent<UIGallerySlot>();
				curseSlots.Add(component);
			}
		}
	}

	private void UpdateSpellSlotBan(UIGallerySlot _slots, int spellId)
	{
		if (type != 0)
		{
			return;
		}
		if ((bool)BattleMgr.Inst)
		{
			if (DataMgr.selectedWorldData.battleData11.spellDisableCurrentBattle.Contains(spellId))
			{
				_slots.SpellBaned.gameObject.SetActive(value: true);
			}
			else
			{
				_slots.SpellBaned.gameObject.SetActive(value: false);
			}
		}
		else
		{
			_slots.SpellBaned.gameObject.SetActive(value: false);
		}
	}

	private void UpdateMonsterBossEliteSlots()
	{
		slotInited[0] = true;
		slotInited[1] = true;
		int num = 0;
		int num2 = 0;
		int num3 = 0;
		int num4 = 0;
		for (int i = 0; i < _unityListSorted.Count; i++)
		{
			UnitConfig unitConfig = _unityListSorted[i];
			if (!unitConfig.inGallery || !(unitConfig.appearChapter < 500f))
			{
				continue;
			}
			if (IsMonsterGalleryType(unitConfig.unitType))
			{
				UIGallerySlot uIGallerySlot = monsterSlots[num++];
				uIGallerySlot.Initialize(this, GalleryCategory.Monster, unitConfig.id);
				if (!uIGallerySlot.IsLocked)
				{
					num3++;
				}
			}
			else if (unitConfig.unitType == UnitType.Elite)
			{
				UIGallerySlot uIGallerySlot2 = bossSlots[num2++];
				uIGallerySlot2.Initialize(this, GalleryCategory.Boss, unitConfig.id);
				if (!uIGallerySlot2.IsLocked)
				{
					num4++;
				}
			}
		}
		for (int j = 0; j < _unityListSorted.Count; j++)
		{
			UnitConfig unitConfig2 = _unityListSorted[j];
			if (unitConfig2.inGallery && unitConfig2.appearChapter < 500f && unitConfig2.unitType == UnitType.Boss && !ShouldHideSecretBoss(unitConfig2.id))
			{
				UIGallerySlot uIGallerySlot3 = bossSlots[num2++];
				uIGallerySlot3.Initialize(this, GalleryCategory.Boss, unitConfig2.id);
				if (!uIGallerySlot3.IsLocked)
				{
					num4++;
				}
			}
		}
		monsterSlots[0].OnPointerEnter(null);
		bossSlots[0].OnPointerEnter(null);
		text_StatisticsMonster.text = num3 + "/" + num;
		text_StatisticsBoss.text = num4 + "/" + num2;
	}

	private void UpdateWandSlots()
	{
		slotInited[3] = true;
		int num = 0;
		foreach (var (uIGallerySlot, level1ID) in wandSlots)
		{
			uIGallerySlot.Initialize(this, GalleryCategory.Wand, level1ID);
			if (!uIGallerySlot.IsLocked)
			{
				num++;
			}
		}
		SelectFirstItemSlot(GalleryCategory.Wand);
		text_StatisticsWand.text = num + "/" + wandSlots.Count;
	}

	private void UpdateRelicSlots()
	{
		slotInited[4] = true;
		int num = 0;
		foreach (var (uIGallerySlot, level1ID) in relicSlots)
		{
			uIGallerySlot.Initialize(this, GalleryCategory.Relic, level1ID);
			if (!uIGallerySlot.IsLocked)
			{
				num++;
			}
		}
		SelectFirstItemSlot(GalleryCategory.Relic);
		text_StatisticsRelic.text = num + "/" + relicSlots.Count;
	}

	private void UpdatePotionSlots()
	{
		slotInited[5] = true;
		int num = 0;
		int num2 = 0;
		for (int i = 0; i < PotionConfig._list.Count; i++)
		{
			UIGallerySlot uIGallerySlot = potionSlots[num++];
			uIGallerySlot.Initialize(this, GalleryCategory.Potion, PotionConfig._list[i].id);
			if (!uIGallerySlot.IsLocked)
			{
				num2++;
			}
		}
		potionSlots[0].OnPointerEnter(null);
		text_StatisticsPotion.text = num2 + "/" + num;
	}

	private void UpdateCurseSlots()
	{
		slotInited[6] = true;
		int num = 0;
		int num2 = 0;
		for (int i = 0; i < CurseConfig._list.Count; i++)
		{
			if (CurseConfig._list[i].dropType != 0)
			{
				UIGallerySlot uIGallerySlot = curseSlots[num++];
				uIGallerySlot.Initialize(this, GalleryCategory.Curse, CurseConfig._list[i].id);
				if (!uIGallerySlot.IsLocked)
				{
					num2++;
				}
			}
		}
		curseSlots[0].OnPointerEnter(null);
		text_StatisticsCurse.text = num2 + "/" + num;
	}

	private void UpdateSpellSlots()
	{
		slotInited[2] = true;
		foreach (var (uIGallerySlot, num) in spellSlots)
		{
			uIGallerySlot.Initialize(this, GalleryCategory.Spell, num);
			UpdateSpellSlotBan(uIGallerySlot, num);
		}
		SelectFirstItemSlot(GalleryCategory.Spell);
	}

	private void SelectFirstItemSlot(GalleryCategory category)
	{
		LayoutGroup layoutGroup = GetGridlayoutGroups(category).Find(IsVisibleItemGroup);
		if (layoutGroup != null)
		{
			layoutGroup.transform.GetChild(0).GetComponent<UIGallerySlot>().OnPointerEnter(null);
		}
	}

	private void UpdateLayOut(GalleryCategory category)
	{
		galleryContains.ForEach(delegate(GalleryContains x)
		{
			x.PanelLists.SetActive(value: false);
		});
		galleryContains.ForEach(delegate(GalleryContains x)
		{
			x.PanelInfos.SetActive(value: false);
		});
		GetListPanel(category).SetActive(value: true);
		GetInfoPanel(category).SetActive(value: true);
		GetConstSizeFiltersGroup(category).ForEach(delegate(ContentSizeFitter x)
		{
			x.enabled = true;
			LayoutRebuilder.MarkLayoutForRebuild(x.transform as RectTransform);
		});
		GetGridlayoutGroups(category).ForEach(delegate(LayoutGroup x)
		{
			x.enabled = true;
			LayoutRebuilder.MarkLayoutForRebuild(x.transform as RectTransform);
		});
		LayoutRebuilder.MarkLayoutForRebuild(GetContentRoot(category).transform as RectTransform);
		LayoutRebuilder.ForceRebuildLayoutImmediate(GetContentRoot(category).transform as RectTransform);
	}

	protected override void OnShow(object obj = null)
	{
		SEMgr.Inst.uiChangeLabel.PlaySE();
		UIPlayerDataMgr.Inst.UISlotBagExitall();
		InputChange();
		RefreshExtraSpellLevelToggles();
		UpdateCurrentInfoLayout();
		anima.SetTrigger("Appear");
		UIMgr.TryAdditionalMobileShow(base.transform);
		if (type == galleryType.GalleryTable)
		{
			rootObj.transform.Find("Image_BG").gameObject.SetActive(!IsF8);
			rootObj.transform.Find("Image_BGBook").gameObject.SetActive(IsF8);
			rootObj.transform.Find("BlackBG").gameObject.SetActive(!IsF8);
			PlayerMgr.Inst.PlayerCtrller.StopMotion();
			PlayerMgr.Inst.PlayerCtrller.StopFace(PlayerMgr.Inst.PlayerDir.x < 0f);
		}
	}

	protected override void OnHide()
	{
		StopAllCoroutines();
		anima.SetTrigger("Disappear");
		UIMgr.TryAdditionalMobileHide(base.transform);
		if (type == galleryType.GalleryTable)
		{
			PlayerMgr.Inst.PlayerCtrller.StartMotion();
		}
		SEMgr.Inst.uiChangeLabelClose.PlaySE();
	}

	public void UpdateCurrentInfoLayout()
	{
		RefreshItemAvailability(JIHCHGBJDKK.BKMNBHHLFLP);
		for (int i = 0; i < goToggleSelected.Count; i++)
		{
			if (!goToggleSelected[i].gameObject.activeSelf)
			{
				continue;
			}
			switch (i)
			{
			case 0:
				if (!slotLoaded[0])
				{
					loadMonsterBossSlots();
				}
				if (!slotInited[0])
				{
					UpdateMonsterBossEliteSlots();
				}
				UpdateLayOut(GalleryCategory.Monster);
				if (_monsterSlot != null)
				{
					_monsterSlot.OnPointerEnter(null);
				}
				break;
			case 1:
				if (!slotLoaded[1])
				{
					loadMonsterBossSlots();
				}
				if (!slotInited[1])
				{
					UpdateMonsterBossEliteSlots();
				}
				UpdateLayOut(GalleryCategory.Boss);
				if (_bossSlot != null)
				{
					_bossSlot.OnPointerEnter(null);
				}
				break;
			case 2:
				if (!slotLoaded[2])
				{
					loadSpellSlots();
				}
				if (!slotInited[2])
				{
					UpdateSpellSlots();
				}
				UpdateLayOut(GalleryCategory.Spell);
				_SpellToggleValueChangeFromStart();
				if (_spellSlot != null)
				{
					_spellSlot.OnPointerEnter(null);
				}
				break;
			case 3:
				if (!slotLoaded[3])
				{
					loadWandSlots();
				}
				if (!slotInited[3])
				{
					UpdateWandSlots();
				}
				UpdateLayOut(GalleryCategory.Wand);
				if (_wandSlot != null)
				{
					_wandSlot.OnPointerEnter(null);
				}
				break;
			case 4:
				if (!slotLoaded[4])
				{
					loadRelicSlots();
				}
				if (!slotInited[4])
				{
					UpdateRelicSlots();
				}
				UpdateLayOut(GalleryCategory.Relic);
				if (_relicSlot != null)
				{
					_relicSlot.OnPointerEnter(null);
				}
				break;
			case 5:
				if (!slotLoaded[5])
				{
					loadPotionSlots();
				}
				if (!slotInited[5])
				{
					UpdatePotionSlots();
				}
				UpdateLayOut(GalleryCategory.Potion);
				if (_potionSlot != null)
				{
					_potionSlot.OnPointerEnter(null);
				}
				break;
			case 6:
				if (!slotLoaded[6])
				{
					loadCurseSlots();
				}
				if (!slotInited[6])
				{
					UpdateCurseSlots();
				}
				UpdateLayOut(GalleryCategory.Curse);
				if (_curseSlot != null)
				{
					_curseSlot.OnPointerEnter(null);
				}
				break;
			}
		}
	}

	public void SlotEnter(UIGallerySlot slot)
	{
		if (!(slot == null))
		{
			int category = (int)slot.Category;
			int num = GetGridlayoutGroups(slot.Category).FindIndex((LayoutGroup group) => group.transform == slot.transform.parent);
			if (num >= 0)
			{
				gamepadSelectedcategoryIndexs[category] = num;
				gamepadSelectedSlotIndexs[category] = slot.transform.GetSiblingIndex();
			}
			if (hoveredSlots[category] != null)
			{
				hoveredSlots[category].Unhover();
			}
			hoveredSlots[category] = slot;
			slot.Hover();
			UpdateItemInfo(slot);
		}
	}

	public void UpdateItemInfo(UIGallerySlot slot)
	{
		switch (slot.Category)
		{
		case GalleryCategory.Monster:
			if (GameMgr.IsMobile_Static || UIMgr.Inst.InputType == PlayerInputType.Gamepad)
			{
				gamepadSelectedSlotIndexs[_onToggleIndex] = slot.transform.GetSiblingIndex();
			}
			image_MonsterIcon.sprite = ABResources.LoadAsset<Sprite>(UnitConfig.map[slot.Level1ID].GetModelPath());
			_monsterSlot = slot;
			if (slot.IsLocked)
			{
				image_MonsterIcon.color = Color.black;
				text_MonsterName.text = "???";
				text_MonsterKilled.gameObject.SetActive(value: false);
				text_MonsterHP.text = "";
				text_MonsterKilled.gameObject.SetActive(value: false);
				text_MonsterDesc.text = "";
				break;
			}
			image_MonsterIcon.color = Color.white;
			text_MonsterName.text = UnitConfig.map[slot.Level1ID].GetName();
			if (ScriptableObjMgr.Inst.testCtrller.ShowItemID)
			{
				text_MonsterName.text += $"({slot.Level1ID})";
			}
			text_MonsterKilled.gameObject.SetActive(value: true);
			text_MonsterKilled.text = 1000409.GetText() + ": ";
			text_MonsterHP.text = 1000407.GetText() + ": ";
			if (UnitConfig.map[slot.Level1ID].maxHP == 99999999.0)
			{
				text_MonsterHP.text += "???";
			}
			else
			{
				text_MonsterHP.text += UnitConfig.map[slot.Level1ID].maxHP.FormatCombatNumber("F0");
			}
			if (DataMgr.selectedWorldData.galleryKilledMonsterCounts.ContainsKey(slot.Level1ID))
			{
				text_MonsterKilled.text += DataMgr.selectedWorldData.galleryKilledMonsterCounts[slot.Level1ID];
			}
			else
			{
				text_MonsterKilled.text += "0";
			}
			text_MonsterDesc.text = UnitConfig.map[slot.Level1ID].GetDesc();
			text_MonsterDesc.text = GeneralTool.FormatTextIfPublishTest(text_MonsterDesc, text_MonsterDesc.text);
			break;
		case GalleryCategory.Boss:
			if (GameMgr.IsMobile_Static || UIMgr.Inst.InputType == PlayerInputType.Gamepad)
			{
				gamepadSelectedSlotIndexs[_onToggleIndex] = slot.transform.GetSiblingIndex();
			}
			image_BossIcon.sprite = ABResources.LoadAsset<Sprite>(UnitConfig.map[slot.Level1ID].GetModelPath());
			_bossSlot = slot;
			if (slot.IsLocked)
			{
				image_BossIcon.color = Color.black;
				text_BossName.text = "???";
				text_BossKilled.text = "";
				text_BossDesc.text = "";
				text_BossHP.text = "";
			}
			else
			{
				image_BossIcon.color = Color.white;
				text_BossName.text = UnitConfig.map[slot.Level1ID].GetName();
				if (ScriptableObjMgr.Inst.testCtrller.ShowItemID)
				{
					text_BossName.text += $"({slot.Level1ID})";
				}
				text_BossHP.text = 1000407.GetText() + ": ";
				text_BossKilled.text = 1000409.GetText() + ": ";
				text_BossHP.text += UnitConfig.map[slot.Level1ID].maxHP.FormatCombatNumber("F0");
				if (DataMgr.selectedWorldData.galleryKilledBossCounts.ContainsKey(slot.Level1ID))
				{
					text_BossKilled.text += DataMgr.selectedWorldData.galleryKilledBossCounts[slot.Level1ID];
				}
				else
				{
					text_BossKilled.text += "0";
				}
				text_BossDesc.text = UnitConfig.map[slot.Level1ID].GetDesc();
			}
			text_BossDesc.text = GeneralTool.FormatTextIfPublishTest(text_BossDesc, text_BossDesc.text);
			break;
		case GalleryCategory.Spell:
		{
			if (GameMgr.IsMobile_Static || UIMgr.Inst.InputType == PlayerInputType.Gamepad)
			{
				gamepadSelectedSlotIndexs[_onToggleIndex] = slot.transform.GetSiblingIndex();
			}
			image_SpellIcon.sprite = ABResources.LoadAsset<Sprite>(SpellConfig.dic[slot.Level1ID].GetIconPath());
			_spellSlot = slot;
			if (slot.IsLocked)
			{
				image_SpellIcon.color = Color.black;
				text_SpellUseType.text = "";
				text_SpellUseType.color = Color.black;
				text_SpellRarity.text = "";
				text_SpellRarity.color = Color.black;
				text_SpellName.text = "???";
				spellLine1.gameObject.SetActive(value: false);
				image_SpellCost.gameObject.SetActive(value: false);
				text_SpellCost.text = "";
				text_SpellAdditionInfo.text = "";
				text_SpellAssistDesc.text = "";
				text_SpellName.text = "";
				text_SpellInfo.text = "";
				break;
			}
			image_SpellIcon.color = Color.white;
			SpellConfig spellCfg = slot.SpellCfg;
			switch (spellCfg.useType)
			{
			case SpellType.Missile:
				text_SpellUseType.text = 1002205.GetText();
				text_SpellUseType.color = GameConst.color_SpellUseTypeMissle;
				image_SpellCost.gameObject.SetActive(value: true);
				text_SpellCost.gameObject.SetActive(value: true);
				text_SpellCost.text = GeneralTool.FormatSpellValue(spellCfg.mpCost);
				break;
			case SpellType.Summon:
				text_SpellUseType.text = 1002206.GetText();
				text_SpellUseType.color = GameConst.color_SpellUseTypeMissle;
				image_SpellCost.gameObject.SetActive(value: true);
				text_SpellCost.gameObject.SetActive(value: true);
				text_SpellCost.text = GeneralTool.FormatSpellValue(spellCfg.mpCost);
				break;
			case SpellType.Enhance:
				text_SpellUseType.text = 1002207.GetText();
				text_SpellUseType.color = GameConst.color_SpellUseTypeEnhance;
				image_SpellCost.gameObject.SetActive(value: false);
				text_SpellCost.gameObject.SetActive(value: false);
				break;
			case SpellType.Passive:
				text_SpellUseType.text = 1002208.GetText();
				text_SpellUseType.color = GameConst.color_SpellUseTypePassive;
				image_SpellCost.gameObject.SetActive(value: false);
				text_SpellCost.gameObject.SetActive(value: false);
				break;
			default:
				Debug.LogError(spellCfg.useType);
				break;
			}
			switch (spellCfg.dropType)
			{
			case ItemDropType.None:
				text_SpellRarity.text = "???";
				text_SpellRarity.color = Color.black;
				break;
			case ItemDropType.Common:
				text_SpellRarity.text = 1001601.GetText();
				text_SpellRarity.color = GameConst.color_RarityCommon;
				break;
			case ItemDropType.Rare:
				text_SpellRarity.text = 1001602.GetText();
				text_SpellRarity.color = GameConst.color_RarityRare;
				break;
			case ItemDropType.Epic:
				text_SpellRarity.text = 1001603.GetText();
				text_SpellRarity.color = GameConst.color_RarityEpic;
				break;
			case ItemDropType.Special:
				text_SpellRarity.text = 1001604.GetText();
				text_SpellRarity.color = GameConst.color_RaritySpecial;
				break;
			default:
				Debug.LogError(spellCfg.dropType);
				break;
			}
			text_SpellName.text = spellCfg.GetName();
			text_SpellInfo.text = spellCfg.GetInfo(1.0, TextMgr.str_DescPrefixSquareSpace);
			string des = spellCfg.GetDes(1.0, TextMgr.str_DescPrefixSquareSpace, "", TextMgr.str_DescPrefixSquareSpace);
			text_SpellInfo.text = GeneralTool.FormatTextIfPublishTest(text_SpellInfo, text_SpellInfo.text);
			text_SpellAdditionInfo.text = des;
			text_SpellAdditionInfo.text = GeneralTool.FormatTextIfPublishTest(text_SpellAdditionInfo, text_SpellAdditionInfo.text);
			text_SpellAssistDesc.text = spellCfg.GetAssistDesc(inGallery: true);
			text_SpellAssistDesc.text = GeneralTool.FormatTextIfPublishTest(text_SpellAssistDesc, text_SpellAssistDesc.text);
			if (string.IsNullOrEmpty(text_SpellInfo.text))
			{
				text_SpellInfo.gameObject.SetActive(value: false);
			}
			else
			{
				text_SpellInfo.gameObject.SetActive(value: true);
			}
			if (string.IsNullOrEmpty(text_SpellAdditionInfo.text))
			{
				text_SpellAdditionInfo.gameObject.SetActive(value: false);
			}
			else
			{
				text_SpellAdditionInfo.gameObject.SetActive(value: true);
			}
			if (!string.IsNullOrEmpty(text_SpellInfo.text) && !string.IsNullOrEmpty(text_SpellAdditionInfo.text))
			{
				spellLine1.SetActive(value: true);
			}
			else
			{
				spellLine1.SetActive(value: false);
			}
			LayoutRebuilder.ForceRebuildLayoutImmediate(text_SpellInfo.transform.parent.GetComponent<RectTransform>());
			break;
		}
		case GalleryCategory.Wand:
			if (GameMgr.IsMobile_Static || UIMgr.Inst.InputType == PlayerInputType.Gamepad)
			{
				gamepadSelectedSlotIndexs[_onToggleIndex] = slot.transform.GetSiblingIndex();
			}
			StartCoroutine(WandInfoUpdate(slot));
			break;
		case GalleryCategory.Relic:
		{
			image_RelicIcon.sprite = ABResources.LoadAsset<Sprite>(RelicConfig.dic[slot.Level1ID].GetIconPath());
			_relicSlot = slot;
			if (GameMgr.IsMobile_Static || UIMgr.Inst.InputType == PlayerInputType.Gamepad)
			{
				gamepadSelectedSlotIndexs[_onToggleIndex] = slot.transform.GetSiblingIndex();
			}
			if (slot.IsLocked)
			{
				image_RelicIcon.color = Color.black;
				text_RelicRarity.text = "";
				text_RelicRarity.color = Color.black;
				text_RelicName.text = "???";
				text_RelicInfo.text = "";
				text_RelicMaxLevel.text = "";
				text_RelicGetTime.text = "";
				text_RelicUseType.text = "";
				text_RelicAdditionInfo.text = "";
				image_RelicAdditionInfoDelimiter.SetActive(value: false);
				text_RelicMaxLevel.gameObject.SetActive(value: false);
				text_RelicGetTime.gameObject.SetActive(value: false);
				break;
			}
			image_RelicIcon.color = Color.white;
			RelicConfig relicConfig = RelicConfig._dic[slot.Level1ID];
			text_RelicRarity.text = relicConfig.GetStrRarity();
			text_RelicRarity.color = relicConfig.GetColorRarity();
			text_RelicName.text = relicConfig.GetName(haveLevel: false, false);
			text_RelicUseType.text = 1002202.GetText();
			relicConfig.SetInGalleryText(text_RelicInfo, text_RelicAdditionInfo);
			image_RelicAdditionInfoDelimiter.SetActive(text_RelicAdditionInfo.text.Length > 0);
			text_RelicMaxLevel.text = 1000415.GetText() + ": ";
			text_RelicGetTime.text = 1000410.GetText() + ": ";
			if (relicConfig.id == 40)
			{
				text_RelicMaxLevel.text = 1000416.GetText() + ": ";
			}
			else
			{
				text_RelicMaxLevel.text = 1000415.GetText() + ": ";
			}
			text_RelicMaxLevel.gameObject.SetActive(value: true);
			text_RelicMaxLevel.text += relicConfig.maxCount;
			if (DataMgr.selectedWorldData.galleryRelicGetTimes.ContainsKey(slot.Level1ID))
			{
				text_RelicGetTime.text += DataMgr.selectedWorldData.galleryRelicGetTimes[slot.Level1ID];
			}
			else
			{
				text_RelicGetTime.text += "0";
			}
			break;
		}
		case GalleryCategory.Potion:
			_potionSlot = slot;
			if (GameMgr.IsMobile_Static || UIMgr.Inst.InputType == PlayerInputType.Gamepad)
			{
				gamepadSelectedSlotIndexs[_onToggleIndex] = slot.transform.GetSiblingIndex();
			}
			image_PotionIcon.sprite = ABResources.LoadAsset<Sprite>(PotionConfig._dic[slot.Level1ID].GetIconPath());
			if (slot.IsLocked)
			{
				image_PotionIcon.color = Color.black;
				text_PotionName.text = "???";
				text_PotionInfo.text = "";
				text_PotionUseTime.text = "";
				break;
			}
			image_PotionIcon.color = Color.white;
			text_PotionName.text = PotionConfig._dic[slot.Level1ID].GetName(false);
			if (ScriptableObjMgr.Inst.testCtrller.ShowItemID)
			{
				text_PotionName.text += $"({slot.Level1ID})";
			}
			text_PotionInfo.text = PotionConfig._dic[slot.Level1ID].GetInfo();
			text_PotionUseTime.text = 1000412.GetText() + ": ";
			if (DataMgr.selectedWorldData.galleryPotionUseTimes.ContainsKey(slot.Level1ID))
			{
				text_PotionUseTime.text += DataMgr.selectedWorldData.galleryPotionUseTimes[slot.Level1ID];
			}
			else
			{
				text_PotionUseTime.text += "0";
			}
			break;
		case GalleryCategory.Curse:
		{
			_curseSlot = slot;
			if (GameMgr.IsMobile_Static || UIMgr.Inst.InputType == PlayerInputType.Gamepad)
			{
				gamepadSelectedSlotIndexs[_onToggleIndex] = slot.transform.GetSiblingIndex();
			}
			image_CurseIcon.sprite = ABResources.LoadAsset<Sprite>(CurseConfig._dic[slot.Level1ID].GetIconPath());
			if (slot.IsLocked)
			{
				image_CurseIcon.color = Color.black;
				text_CurseRarity.text = "";
				text_CurseRarity.color = Color.black;
				text_CurseName.text = "???";
				text_CurseInfo.text = "";
				text_CurseGetTime.text = "";
				text_CurseUseType.text = "";
				text_CurseMaxLevel.text = "";
				text_CurseMaxLevel.gameObject.SetActive(value: false);
				break;
			}
			image_CurseIcon.color = Color.white;
			switch (CurseConfig._dic[slot.Level1ID].dropType)
			{
			case ItemDropType.None:
				text_CurseRarity.text = "???";
				text_CurseRarity.color = Color.black;
				break;
			case ItemDropType.Common:
				text_CurseRarity.text = 1001601.GetText();
				text_CurseRarity.color = GameConst.color_RarityCommon;
				break;
			case ItemDropType.Rare:
				text_CurseRarity.text = 1001602.GetText();
				text_CurseRarity.color = GameConst.color_RarityRare;
				break;
			case ItemDropType.Epic:
				text_CurseRarity.text = 1001603.GetText();
				text_CurseRarity.color = GameConst.color_RarityEpic;
				break;
			case ItemDropType.Special:
				text_SpellRarity.text = 1001604.GetText();
				text_SpellRarity.color = GameConst.color_RaritySpecial;
				break;
			default:
				Debug.LogError(CurseConfig._dic[slot.Level1ID].dropType);
				break;
			}
			CurseConfig curseConfig = CurseConfig._dic[slot.Level1ID];
			text_CurseName.text = curseConfig.GetName(false);
			if (ScriptableObjMgr.Inst.testCtrller.ShowItemID)
			{
				text_CurseName.text += $"({slot.Level1ID})";
			}
			text_CurseUseType.text = 1002210.GetText();
			text_CurseInfo.text = curseConfig.GetInfo(includeExtraInfo: false, false, null);
			text_CurseGetTime.text = 1000410.GetText() + ": ";
			if (DataMgr.selectedWorldData.galleryCurseGetTimes.TryGetValue(slot.Level1ID, out var value))
			{
				text_CurseGetTime.text += value;
			}
			else
			{
				text_CurseGetTime.text += "0";
			}
			text_CurseMaxLevel.text = 1000415.GetText() + ": ";
			text_CurseMaxLevel.gameObject.SetActive(value: true);
			text_CurseMaxLevel.text += curseConfig.count;
			break;
		}
		default:
			Debug.LogError(slot.Category);
			break;
		}
	}

	private IEnumerator WandInfoUpdate(UIGallerySlot slot)
	{
		image_WandIcon.sprite = ABResources.LoadAsset<Sprite>(WandConfig.dic[slot.Level1ID].GetIconPath());
		WandConfig wandConfig = WandConfig.dic[slot.Level1ID];
		_wandSlot = slot;
		if (slot.IsLocked)
		{
			image_WandIcon.color = Color.black;
			text_WandName.text = "???";
			text_MaxMp.text = "";
			text_mpRecovery.text = "";
			text_ShootInterval.text = "";
			text_CD.text = "";
			text_info.text = "";
			gameobject_Line1.SetActive(value: false);
			gameobject_Line2.SetActive(value: false);
			text_info.enabled = true;
			LayoutRebuilder.ForceRebuildLayoutImmediate(text_info.gameObject.GetComponent<RectTransform>());
			gameobject_normalSlotContent.transform.DestroyAllChild();
			gameobject_postSlotContent.transform.DestroyAllChild();
			yield return null;
			LayoutRebuilder.ForceRebuildLayoutImmediate(gameobject_normalSlotContent.gameObject.GetComponent<RectTransform>());
			LayoutRebuilder.ForceRebuildLayoutImmediate(gameobject_postSlotContent.gameObject.GetComponent<RectTransform>());
			LayoutRebuilder.ForceRebuildLayoutImmediate(gameobject_postSlotContent.transform.parent.GetComponent<RectTransform>());
			LayoutRebuilder.ForceRebuildLayoutImmediate(content.GetComponent<RectTransform>());
			yield break;
		}
		gameobject_Line2.SetActive(value: true);
		image_WandIcon.color = Color.white;
		text_WandName.text = WandConfig.dic[slot.Level1ID].GetName();
		if (ScriptableObjMgr.Inst.testCtrller.ShowItemID)
		{
			text_WandName.text += $"({slot.Level1ID})";
		}
		string text = GeneralTool.FormatWandValue((float)wandConfig.maxMP + wandConfig.GetExtraMaxMP());
		text_MaxMp.text = 14000202.GetText(forceApplyAlogia: true);
		Text text2 = text_MaxMp;
		text2.text = text2.text + ": " + text;
		string text3 = GeneralTool.FormatWandValue((float)wandConfig.mpRecovery + wandConfig.GetExtraMPRecovery(), 1);
		text_mpRecovery.text = 14000203.GetText(forceApplyAlogia: true);
		Text text4 = text_mpRecovery;
		text4.text = text4.text + ": " + text3;
		string text5 = GeneralTool.FloatToRetainDecimals(wandConfig.shootInterval + wandConfig.GetExtraShootInterval(), 2);
		text_ShootInterval.text = 14000204.GetText(forceApplyAlogia: true);
		Text text6 = text_ShootInterval;
		text6.text = text6.text + ": " + text5;
		string text7 = GeneralTool.FloatToRetainDecimals(wandConfig.coolDown + wandConfig.GetExtraCoolDown(), 2);
		text_CD.text = 14000205.GetText(forceApplyAlogia: true);
		Text text8 = text_CD;
		text8.text = text8.text + ": " + text7;
		text_info.text = GeneralTool.FormatTextIfPublishTest(text_info, wandConfig.GetInfo());
		if (text_info.text.Length != 0)
		{
			LayoutRebuilder.ForceRebuildLayoutImmediate(text_info.gameObject.GetComponent<RectTransform>());
			gameobject_Line1.SetActive(value: true);
			text_info.gameObject.SetActive(value: true);
		}
		else
		{
			gameobject_Line1.SetActive(value: false);
			text_info.gameObject.SetActive(value: false);
		}
		gameobject_normalSlotContent.transform.DestroyAllChild();
		gameobject_postSlotContent.transform.DestroyAllChild();
		for (int i = 0; i < wandConfig.normalSlots.Length; i++)
		{
			UnityEngine.Object.Instantiate(ui_gamepadcontrolshow, gameobject_normalSlotContent.GetComponent<RectTransform>()).Initialize(wandConfig, i, WandSlotType.Normal);
		}
		for (int j = 0; j < wandConfig.postSlots.Length; j++)
		{
			UnityEngine.Object.Instantiate(ui_gamepadcontrolshow, (GameMgr.IsMobile_Static ? gameobject_normalSlotContent : gameobject_postSlotContent).GetComponent<RectTransform>()).Initialize(wandConfig, j, WandSlotType.Post);
		}
		yield return null;
		LayoutRebuilder.ForceRebuildLayoutImmediate(gameobject_normalSlotContent.gameObject.GetComponent<RectTransform>());
		LayoutRebuilder.ForceRebuildLayoutImmediate(gameobject_postSlotContent.gameObject.GetComponent<RectTransform>());
		LayoutRebuilder.ForceRebuildLayoutImmediate(gameobject_postSlotContent.transform.parent.GetComponent<RectTransform>());
		LayoutRebuilder.ForceRebuildLayoutImmediate(content.GetComponent<RectTransform>());
	}

	public override void _Close()
	{
		SEMgr.Inst.uiButtonHover_Button.PlaySE();
		Hide();
	}

	public void _ToggleValueChange()
	{
		foreach (GameObject item in goToggleSelected)
		{
			item.SetActive(value: false);
		}
		if (GameMgr.IsMobile_Static || UIMgr.Inst.InputType == PlayerInputType.Gamepad)
		{
			for (int i = 0; i < toggles.Length; i++)
			{
				if (toggles[i].isOn)
				{
					_onToggleIndex = i;
					break;
				}
			}
		}
		if (base.IsOpen)
		{
			SEMgr.Inst.uiRewardRelicHover.PlaySE();
		}
	}

	public void _SwitchSpellSound()
	{
		SEMgr.Inst.uiSwitch.PlaySE();
	}

	public void _SpellToggleValueChange()
	{
		_SpellToggleValueChangeFromStart();
	}

	public void _SpellToggleValueChangeFromStart()
	{
		RefreshExtraSpellLevelToggles();
		int selectedLevel = SpellLevels.SelectedLevel;
		int num = 0;
		foreach (var spellSlot in spellSlots)
		{
			UIGallerySlot item = spellSlot.slot;
			item.SpellUpdate(selectedLevel);
			if (!item.IsLocked)
			{
				num++;
			}
		}
		text_StatisticsSpell.text = num + "/" + spellSlots.Count;
		if (UIMgr.Inst.InputType == PlayerInputType.Gamepad && TryGetGamepadSelectedSlot(_onToggleIndex, out var selectedSlot))
		{
			SlotEnter(selectedSlot);
		}
		else if (_spellSlot != null)
		{
			SlotEnter(_spellSlot);
		}
	}

	public void EnsureSpellLevelSelector()
	{
		if (SpellLevels == null)
		{
			SpellLevels = new SpellLevelSelector(new Toggle[4] { toggle_SpellLevel1, toggle_SpellLevel2, toggle_SpellLevel3, toggle_SpellLevel4 }, delegate
			{
				_SpellToggleValueChange();
				_SwitchSpellSound();
			});
		}
	}

	private void RefreshExtraSpellLevelToggles()
	{
		EnsureSpellLevelSelector();
		SpellLevels.SetMax(3, endlessOrTraining: false);
	}

	public GameObject GetContentRoot(GalleryCategory category)
	{
		return galleryContains.FirstOrDefault((GalleryContains x) => x.galleryType == category)?.ContentRoot;
	}

	public GameObject GetListPanel(GalleryCategory category)
	{
		return galleryContains.FirstOrDefault((GalleryContains x) => x.galleryType == category)?.PanelLists;
	}

	public GameObject GetInfoPanel(GalleryCategory category)
	{
		return galleryContains.FirstOrDefault((GalleryContains x) => x.galleryType == category)?.PanelInfos;
	}

	public List<LayoutGroup> GetGridlayoutGroups(GalleryCategory category)
	{
		return galleryContains.FirstOrDefault((GalleryContains x) => x.galleryType == category)?.GridLayoutGroups;
	}

	public List<ContentSizeFitter> GetConstSizeFiltersGroup(GalleryCategory category)
	{
		return galleryContains.FirstOrDefault((GalleryContains x) => x.galleryType == category)?.ContentSizeFitters;
	}
}
You are not using the latest version of the tool, please update.
Latest version is '11.3.0.10298' (yours is '9.0.0.7889')

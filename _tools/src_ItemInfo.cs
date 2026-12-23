using System;
using System.Runtime.Serialization;

public struct ItemInfo
{
	public ItemType type;

	public int id;

	public int specialInt;

	public int relicCount;

	public ItemInfo(ItemType type, int id, int relicCount = 1)
	{
		this.type = type;
		this.id = id;
		specialInt = 0;
		this.relicCount = Math.Max(1, relicCount);
	}

	[OnDeserialized]
	private void OnDeserialized(StreamingContext context)
	{
		if (type == ItemType.Relic)
		{
			id = IDMgr.NormalizeFallbackRelicId(id);
		}
	}

	public ItemInfo(SlotData slotData)
	{
		type = ItemType.Spell;
		id = slotData.id;
		specialInt = slotData.specialInt;
		relicCount = 1;
	}
}
You are not using the latest version of the tool, please update.
Latest version is '11.3.0.10298' (yours is '9.0.0.7889')

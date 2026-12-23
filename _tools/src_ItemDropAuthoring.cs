using Unity.Entities;
using UnityEngine;

public class ItemDropAuthoring : MonoBehaviour
{
	private class Baker : Baker<ItemDropAuthoring>
	{
		public override void Bake(ItemDropAuthoring authoring)
		{
			Entity entity = GetEntity(TransformUsageFlags.Dynamic);
			AddComponent<ItemDrop>(entity, default(ItemDrop));
		}
	}
}
You are not using the latest version of the tool, please update.
Latest version is '11.3.0.10298' (yours is '9.0.0.7889')

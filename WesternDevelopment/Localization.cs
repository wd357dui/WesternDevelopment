using System.Collections.Generic;
using Colossal;
using Game.Modding;

namespace WesternDevelopment
{
	public class WesternDevelopmentLocaleEN : IDictionarySource
	{
		public IEnumerable<KeyValuePair<string, string>> ReadEntries(IList<IDictionaryEntryError> errors, Dictionary<string, int> indexCounts)
		{
			return new Dictionary<string, string>
			{
				{ "Assets.UPGRADE_NAME[IncinerationPlant01 Advanced Dioxin Treatment]", "Advanced Dioxin Treatment" },
				{ "Assets.UPGRADE_DESCRIPTION[IncinerationPlant01 Advanced Dioxin Treatment]", "Upgrades the dioxin treatment process, reducing the plant's ground and air pollution." },
				{ "WesternDevelopment.UI.POLLUTION_REDUCED_HINT", "Emissions reduced by 50%." },
			};
		}

		public void Unload()
		{
		}
	}

	public class WesternDevelopmentLocaleZH : IDictionarySource
	{
		public IEnumerable<KeyValuePair<string, string>> ReadEntries(IList<IDictionaryEntryError> errors, Dictionary<string, int> indexCounts)
		{
			return new Dictionary<string, string>
			{
				{ "Assets.UPGRADE_NAME[IncinerationPlant01 Advanced Dioxin Treatment]", "高级二噁英处理" },
				{ "Assets.UPGRADE_DESCRIPTION[IncinerationPlant01 Advanced Dioxin Treatment]", "升级高级二噁英处理流程，降低该焚烧厂的土地污染与空气污染。" },
				{ "WesternDevelopment.UI.POLLUTION_REDUCED_HINT", "排污已降低 50%。" },
			};
		}

		public void Unload()
		{
		}
	}
}

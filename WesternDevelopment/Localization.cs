using Colossal;
using Game.SceneFlow;
using System.Collections.Generic;

namespace WesternDevelopment
{
	/// <summary>
	/// All localization for the mod lives here:
	/// the dioxin upgrade, income-tax rename, ultra-high-voltage line,
	/// XPCC city-name pool and mod settings labels.
	/// </summary>
	public static class ModLocalization
	{
		/// <summary>Locales officially supported by the game (see Game.Prefabs.LocaleMeshStates).</summary>
		public static readonly string[] Locales =
		{
			"de-DE", "en-US", "es-ES", "fr-FR", "it-IT", "ja-JP",
			"ko-KR", "pl-PL", "pt-BR", "ru-RU", "zh-HANS", "zh-HANT",
		};

		public const string UpgradePrefabName = "IncinerationPlant01 Advanced Dioxin Treatment";
		public const string UpgradeNameKey = "Assets.UPGRADE_NAME[" + UpgradePrefabName + "]";
		public const string UpgradeDescriptionKey = "Assets.UPGRADE_DESCRIPTION[" + UpgradePrefabName + "]";

		public const string IncomeTaxTaxationTitleKey = "EconomyPanel.TAXATION_RESIDENTIAL_TITLE";
		public const string IncomeTaxAreaTitleKey = "EconomyPanel.TAX_AREA_TITLE[Residential]";
		public const string IncomeTaxBudgetItemKey = "EconomyPanel.BUDGET_SUB_ITEM[TaxResidential]";
		public const string IncomeTaxAreaDescriptionKey = "EconomyPanel.TAX_AREA_DESCRIPTION[Residential]";
		public const string IncomeTaxBudgetDescriptionKey = "EconomyPanel.BUDGET_ITEM_DESCRIPTION[Taxes]";
		public const string IncomeTaxStatisticKey = "Statistics.STATISTIC[IncomeTaxResidential]";
		public const string IncomeTaxStatisticTitleKey = "StatisticsPanel.STAT_TITLE[IncomeTaxResidential]";
		public const string IncomeTaxCombinedStatisticTitleKey = "StatisticsPanel.STAT_TITLE[TaxIncomeTaxResidential]";
		public const string IncomeTaxTooltipDescriptionKey = "Budget.TOOLTIP_DESCRIPTION[Residential]";
		public const string IncomeTaxTooltipTitleKey = "Budget.TOOLTIP_TITLE_TAX[Residential]";
		public const string IncomeTaxRateDescriptionKey = "Budget.TOOLTIP_DESCRIPTION_TAX[Residential]";

		public const string HighVoltageLinePrefabName = "Ultra High Voltage Line";
		public const string HighVoltageNodePrefabName = "UltraHighVoltageLineNode";
		public const string HighVoltageLineNameKey = "Assets.NAME[" + HighVoltageLinePrefabName + "]";
		public const string HighVoltageLineDescriptionKey = "Assets.DESCRIPTION[" + HighVoltageLinePrefabName + "]";
		public const string HighVoltageNodeNameKey = "Progression.NODE_NAME[" + HighVoltageNodePrefabName + "]";
		public const string HighVoltageNodeDescriptionKey = "Progression.NODE_DESCRIPTION[" + HighVoltageNodePrefabName + "]";

		/// <summary>
		/// Localized UI text for the currently active language. Templates use {NAME}
		/// placeholders filled from <paramref name="args"/>. Falls back to en-US, then to the
		/// key itself, so a missing translation never shows a blank label.
		/// </summary>
		public static string T(string key, params (string Name, object Value)[] args)
		{
			var manager = GameManager.instance?.localizationManager;
			string text = null;
			if (manager != null)
				manager.activeDictionary.TryGetValue(key, out text);
			if (string.IsNullOrEmpty(text))
			{
				var table = LocalizationText.For(manager?.activeLocaleId);
				text = LocalizationText.Get(table, LocalizationText.Suffix(key));
			}
			if (string.IsNullOrEmpty(text))
				return key;
			if (args == null)
				return text;
			foreach (var arg in args)
				text = text.Replace("{" + arg.Name + "}", arg.Value?.ToString() ?? string.Empty);
			return text;
		}

	}

	/// <summary>Renames the wage-based residential tax in the native economy UI.</summary>
	public class IncomeTaxLocale : IDictionarySource
	{
		private readonly Dictionary<string, string> m_Text;

		public IncomeTaxLocale(string localeId)
		{
			m_Text = LocalizationText.For(localeId);
		}

		public IEnumerable<KeyValuePair<string, string>> ReadEntries(
			IList<IDictionaryEntryError> errors, Dictionary<string, int> indexCounts)
		{
			var name = LocalizationText.Get(m_Text, "IncomeTax.Name");
			return new Dictionary<string, string>
			{
				{ ModLocalization.IncomeTaxTaxationTitleKey, name },
				{ ModLocalization.IncomeTaxAreaTitleKey, name },
				{ ModLocalization.IncomeTaxBudgetItemKey, name },
				{ ModLocalization.IncomeTaxAreaDescriptionKey, LocalizationText.Get(m_Text, "IncomeTax.AreaDescription") },
				{ ModLocalization.IncomeTaxBudgetDescriptionKey, LocalizationText.Get(m_Text, "IncomeTax.BudgetDescription") },
				{ ModLocalization.IncomeTaxStatisticKey, LocalizationText.Get(m_Text, "IncomeTax.Revenue") },
				{ ModLocalization.IncomeTaxStatisticTitleKey, name },
				{ ModLocalization.IncomeTaxCombinedStatisticTitleKey, name },
				{ ModLocalization.IncomeTaxTooltipDescriptionKey, LocalizationText.Get(m_Text, "IncomeTax.TooltipDescription") },
				{ ModLocalization.IncomeTaxTooltipTitleKey, name },
				{ ModLocalization.IncomeTaxRateDescriptionKey, LocalizationText.Get(m_Text, "IncomeTax.RateDescription") },
			};
		}

		public void Unload()
		{
		}
	}

	/// <summary>Localization source for the dioxin upgrade, one instance per locale.</summary>
	public class UpgradeLocale : IDictionarySource
	{
		private readonly Dictionary<string, string> m_Text;

		public UpgradeLocale(string localeId)
		{
			m_Text = LocalizationText.For(localeId);
		}

		public IEnumerable<KeyValuePair<string, string>> ReadEntries(
			IList<IDictionaryEntryError> errors, Dictionary<string, int> indexCounts)
		{
			return new Dictionary<string, string>
			{
				{ ModLocalization.UpgradeNameKey, LocalizationText.Get(m_Text, "Upgrade.Name") },
				{ ModLocalization.UpgradeDescriptionKey, LocalizationText.Get(m_Text, "Upgrade.Description") },
			};
		}

		public void Unload()
		{
		}
	}

	/// <summary>Localization source for the ultra-high-voltage line and its dev-tree node.</summary>
	public class UltraHighVoltageLocale : IDictionarySource
	{
		private readonly Dictionary<string, string> m_Text;

		public UltraHighVoltageLocale(string localeId)
		{
			m_Text = LocalizationText.For(localeId);
		}

		public IEnumerable<KeyValuePair<string, string>> ReadEntries(
			IList<IDictionaryEntryError> errors, Dictionary<string, int> indexCounts)
		{
			var name = LocalizationText.Get(m_Text, "HighVoltage.Name");
			return new Dictionary<string, string>
			{
				{ ModLocalization.HighVoltageLineNameKey, name },
				{ ModLocalization.HighVoltageLineDescriptionKey, LocalizationText.Get(m_Text, "HighVoltage.Description") },
				{ ModLocalization.HighVoltageNodeNameKey, name },
				{ ModLocalization.HighVoltageNodeDescriptionKey, LocalizationText.Get(m_Text, "HighVoltage.Description") },
			};
		}

		public void Unload()
		{
		}
	}

	/// <summary>
	/// Names for the generated state-owned building variants. The original name is read from the
	/// active dictionary so it stays correct in every locale; the suffix marks the state-owned copy.
	/// </summary>
	public class StateOwnedLocale : IDictionarySource
	{
		private readonly Colossal.Localization.LocalizationManager m_Manager;
		private readonly string m_Suffix;
		private readonly string m_LocaleId;

		public StateOwnedLocale(Colossal.Localization.LocalizationManager manager, string localeId)
		{
			m_Manager = manager;
			m_LocaleId = localeId;
			m_Suffix = LocalizationText.Get(LocalizationText.For(localeId), "StateOwned.NameSuffix");
		}

		public IEnumerable<KeyValuePair<string, string>> ReadEntries(
			IList<IDictionaryEntryError> errors, Dictionary<string, int> indexCounts)
		{
			var entries = new Dictionary<string, string>();
			AddBudgetEntries(entries);
			AddEntries(entries, StateOwnedBuildingSystem.ClonedNames);
			AddEntries(entries, StateOwnedAreaSystem.ClonedNames);
			return entries;
		}

		private void AddBudgetEntries(Dictionary<string, string> entries)
		{
			var text = LocalizationText.For(m_LocaleId);
			var name = LocalizationText.Get(text, "Budget.Name");
			var description = LocalizationText.Get(text, "Budget.Description");
			var id = BudgetUIShared.ItemId;
			entries["EconomyPanel.BUDGET_ITEM[" + id + "]"] = name;
			entries["EconomyPanel.BUDGET_ITEM_DESCRIPTION[" + id + "]"] = description;
			entries["EconomyPanel.BUDGET_SUB_ITEM[" + id + "]"] = name;
			// City-statistics panel: the synthetic dividend tree item and chart legend.
			entries["Statistics.STATISTIC[" + id + "]"] = name;
			entries["StatisticsPanel.STAT_TITLE[" + id + "]"] = name;

			// Title / confirm-action copy for the native one-way conversion dialog. The
			// message body is built in C# (ConvertToStateOwnedSection.FormatMoney) so it can
			// bake in the game's current currency symbol; the dialog renders it as plain text.
			entries["WesternDevelopment.CONVERT_CONFIRM[TITLE]"] = LocalizationText.Get(text, "Convert.DialogTitle");
			entries["WesternDevelopment.CONVERT_CONFIRM[Confirm]"] = LocalizationText.Get(text, "Convert.DialogConfirm");
		}
		private static bool s_EntriesLogged;

		private void AddEntries(Dictionary<string, string> entries, IReadOnlyDictionary<string, string> clones)
		{
			// During OnLoad the source is read before the prefabs exist (and while the active
			// dictionary may still be building), so treat a missing lookup as "use the prefab
			// name" instead of failing; LocalizationRefreshSystem reloads once clones are ready.
			var dictionary = m_Manager?.activeDictionary;
			var resolved = 0;

			foreach (var pair in clones)
			{
				var originalKey = "Assets.NAME[" + pair.Value + "]";
				var name = pair.Value;
				if (dictionary != null && dictionary.TryGetValue(originalKey, out var original)
					&& !string.IsNullOrEmpty(original))
				{
					name = original;
					resolved++;
				}
				entries["Assets.NAME[" + pair.Key + "]"] = name + m_Suffix;

				// The state-owned variant should show the original building's description as-is
				// (no suffix) - copy the source prefab's DESCRIPTION entry under the clone's key.
				var originalDescriptionKey = "Assets.DESCRIPTION[" + pair.Value + "]";
				if (dictionary != null && dictionary.TryGetValue(originalDescriptionKey, out var description)
					&& !string.IsNullOrEmpty(description))
					entries["Assets.DESCRIPTION[" + pair.Key + "]"] = description;
			}

			if (!s_EntriesLogged && clones.Count > 0)
			{
				s_EntriesLogged = true;
				Mod.log.Info($"State-owned names for '{m_LocaleId}': {clones.Count} entries, {resolved} resolved from the active dictionary");
			}
		}

		public void Unload()
		{
		}
	}

	/// <summary>
	/// Replaces the game's random city-name pool (Assets.CITY_NAME:index) with the
	/// Xinjiang Production and Construction Corps divisions and their cities.
	/// Chinese names are used for the Chinese locales; every other locale gets the
	/// English names.
	/// </summary>
	public class XpccCityNameSource : IDictionarySource
	{
		private const string CityNameKey = "Assets.CITY_NAME";

		private readonly Setting m_Setting;
		private readonly string[] m_Names;

		public XpccCityNameSource(Setting setting, string localeId)
		{
			m_Setting = setting;
			m_Names = localeId switch
			{
				"zh-HANS" => BuildChinese(traditional: false),
				"zh-HANT" => BuildChinese(traditional: true),
				_ => BuildEnglish(),
			};
		}

		public IEnumerable<KeyValuePair<string, string>> ReadEntries(
			IList<IDictionaryEntryError> errors, Dictionary<string, int> indexCounts)
		{
			if (m_Setting == null || !m_Setting.UseXpccCityNames)
				yield break;

			// The generator only uses indices below this count, so setting it to the
			// list length replaces the whole pool instead of extending it.
			indexCounts[CityNameKey] = m_Names.Length;

			for (int i = 0; i < m_Names.Length; i++)
				yield return new KeyValuePair<string, string>($"{CityNameKey}:{i}", m_Names[i]);
		}

		public void Unload()
		{
		}

		private static string[] BuildChinese(bool traditional)
		{
			string[] cities = traditional
				? new[]
				{
					"阿拉爾市", "鐵門關市", "圖木舒克市", "可克達拉市", "雙河市", "五家渠市",
					"胡楊河市", "石河子市", "白楊市", "北屯市", null, null, "新星市", "昆玉市",
				}
				: new[]
				{
					"阿拉尔市", "铁门关市", "图木舒克市", "可克达拉市", "双河市", "五家渠市",
					"胡杨河市", "石河子市", "白杨市", "北屯市", null, null, "新星市", "昆玉市",
				};
			string[] numerals =
			{
				"一", "二", "三", "四", "五", "六", "七", "八", "九", "十",
				"十一", "十二", "十三", "十四",
			};
			string corps = traditional ? "新疆生產建設兵團" : "新疆生产建设兵团";
			string division = traditional ? "師" : "师";

			var names = new List<string>(38);
			for (int i = 0; i < numerals.Length; i++)
			{
				string prefix = "第" + numerals[i] + division;
				names.Add(corps + prefix);

				string city = cities[i];
				if (!string.IsNullOrEmpty(city))
				{
					names.Add(prefix + city);
					names.Add(city);
				}
			}
			return names.ToArray();
		}

		private static string[] BuildEnglish()
		{
			string[] cities =
			{
				"Aral", "Tiemenguan", "Tumxuk", "Kokdala", "Shuanghe", "Wujiaqu",
				"Huyanghe", "Shihezi", "Baiyang", "Beitun", null, null, "Xinxing", "Kunyu",
			};
			string[] ordinals =
			{
				"1st", "2nd", "3rd", "4th", "5th", "6th", "7th",
				"8th", "9th", "10th", "11th", "12th", "13th", "14th",
			};

			var names = new List<string>(38);
			for (int i = 0; i < ordinals.Length; i++)
			{
				string division = ordinals[i] + " Division";
				names.Add("Xinjiang Production and Construction Corps " + division);

				string city = cities[i];
				if (!string.IsNullOrEmpty(city))
				{
					names.Add(division + ", " + city + " City");
					names.Add(city + " City");
				}
			}
			return names.ToArray();
		}
	}

	/// <summary>Mod settings labels, one instance per locale.</summary>
	public class SettingLocale : IDictionarySource
	{
		private readonly Setting m_Setting;
		private readonly Dictionary<string, string> m_Text;

		public SettingLocale(Setting setting, string localeId)
		{
			m_Setting = setting;
			m_Text = LocalizationText.For(localeId);
		}

		private string T(string key) => LocalizationText.Get(m_Text, key);

		public IEnumerable<KeyValuePair<string, string>> ReadEntries(
			IList<IDictionaryEntryError> errors, Dictionary<string, int> indexCounts)
		{
			return new Dictionary<string, string>
			{
				{ m_Setting.GetSettingsLocaleID(), T("Setting.Title") },
				{ m_Setting.GetOptionTabLocaleID(Setting.kSection), T("Setting.Tab") },

				{ m_Setting.GetOptionGroupLocaleID(Setting.kToggleGroup), T("Setting.GroupToggle") },
				{ m_Setting.GetOptionGroupLocaleID(Setting.kSliderGroup), T("Setting.GroupSlider") },
				{ m_Setting.GetOptionGroupLocaleID(Setting.kDropdownGroup), T("Setting.GroupDropdown") },

				{ m_Setting.GetOptionLabelLocaleID(nameof(Setting.UseXpccCityNames)), T("Setting.Xpcc.Label") },
				{ m_Setting.GetOptionDescLocaleID(nameof(Setting.UseXpccCityNames)), T("Setting.Xpcc.Desc") },

				{ m_Setting.GetOptionLabelLocaleID(nameof(Setting.LogLevel)), T("Setting.LogLevel.Label") },
				{ m_Setting.GetOptionDescLocaleID(nameof(Setting.LogLevel)), T("Setting.LogLevel.Desc") },
				{ m_Setting.GetEnumValueLocaleID(ModLogLevel.None), T("Setting.LogLevel.None") },
				{ m_Setting.GetEnumValueLocaleID(ModLogLevel.Summary), T("Setting.LogLevel.Summary") },
				{ m_Setting.GetEnumValueLocaleID(ModLogLevel.Verbose), T("Setting.LogLevel.Verbose") },

				{ m_Setting.GetOptionLabelLocaleID(nameof(Setting.SignatureDividendRate)), T("Setting.SignatureRate.Label") },
				{ m_Setting.GetOptionDescLocaleID(nameof(Setting.SignatureDividendRate)), T("Setting.SignatureRate.Desc") },
				{ m_Setting.GetOptionLabelLocaleID(nameof(Setting.IndustryDividendRate)), T("Setting.IndustryRate.Label") },
				{ m_Setting.GetOptionDescLocaleID(nameof(Setting.IndustryDividendRate)), T("Setting.IndustryRate.Desc") },
			};
		}

		public void Unload()
		{
		}
	}

	/// <summary>
	/// Per-language string tables. Every supported locale has one
	/// <c>Localization.&lt;locale&gt;.cs</c> file exposing a flat dictionary; unknown locales
	/// fall back to en-US.
	/// </summary>
	internal static class LocalizationText
	{
		private static readonly Dictionary<string, Dictionary<string, string>> s_Tables = new()
		{
			["de-DE"] = LocalizationDeDe.Entries,
			["en-US"] = LocalizationEnUs.Entries,
			["es-ES"] = LocalizationEsEs.Entries,
			["fr-FR"] = LocalizationFrFr.Entries,
			["it-IT"] = LocalizationItIt.Entries,
			["ja-JP"] = LocalizationJaJp.Entries,
			["ko-KR"] = LocalizationKoKr.Entries,
			["pl-PL"] = LocalizationPlPl.Entries,
			["pt-BR"] = LocalizationPtBr.Entries,
			["ru-RU"] = LocalizationRuRu.Entries,
			["zh-HANS"] = LocalizationZhHans.Entries,
			["zh-HANT"] = LocalizationZhHant.Entries,
		};

		/// <summary>Table for <paramref name="localeId"/>, or en-US when it is not translated.</summary>
		public static Dictionary<string, string> For(string localeId)
		{
			if (localeId != null && s_Tables.TryGetValue(localeId, out var table))
				return table;
			return LocalizationEnUs.Entries;
		}

		/// <summary>
		/// Value for <paramref name="key"/>; falls back to en-US and then to the key itself,
		/// so an incomplete translation degrades to readable English instead of a blank.
		/// </summary>
		public static string Get(Dictionary<string, string> table, string key)
		{
			if (key == null)
				return null;
			if (table != null && table.TryGetValue(key, out var value) && !string.IsNullOrEmpty(value))
				return value;
			if (LocalizationEnUs.Entries.TryGetValue(key, out var fallback) && !string.IsNullOrEmpty(fallback))
				return fallback;
			return key;
		}

		/// <summary>Maps a game dictionary key back to a table key (UI.X / Price.X).</summary>
		public static string Suffix(string key)
		{
			const string prefix = "WesternDevelopment.";
			if (key == null || !key.StartsWith(prefix))
				return null;
			var body = key.Substring(prefix.Length);
			var open = body.IndexOf('[');
			if (open <= 0 || !body.EndsWith("]"))
				return null;
			var group = body.Substring(0, open);
			var name = body.Substring(open + 1, body.Length - open - 2);
			return group == "UI" ? "UI." + name : group == "PRICE" ? "Price." + name : null;
		}
	}

	/// <summary>
	/// Publishes the mod UI strings (panel, selected-info section, pricing breakdown) into the
	/// game dictionary so the React UI can translate them with useLocalization().
	/// </summary>
	public class UiLocale : IDictionarySource
	{
		private readonly Dictionary<string, string> m_Text;

		public UiLocale(string localeId)
		{
			m_Text = LocalizationText.For(localeId);
		}

		public IEnumerable<KeyValuePair<string, string>> ReadEntries(
			IList<IDictionaryEntryError> errors, Dictionary<string, int> indexCounts)
		{
			var entries = new Dictionary<string, string>();
			foreach (var pair in m_Text)
			{
				if (pair.Key.StartsWith("UI."))
					entries["WesternDevelopment.UI[" + pair.Key.Substring(3) + "]"] = pair.Value;
				else if (pair.Key.StartsWith("Price."))
					entries["WesternDevelopment.PRICE[" + pair.Key.Substring(6) + "]"] = pair.Value;
			}
			return entries;
		}

		public void Unload()
		{
		}
	}
}

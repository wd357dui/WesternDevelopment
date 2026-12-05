using Colossal;
using System.Collections.Generic;

namespace WesternDevelopment
{
	/// <summary>
	/// All localization for the mod lives here:
	/// the dioxin upgrade strings, the XPCC city-name pool and the mod settings labels.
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

		public const string HighVoltageLinePrefabName = "Ultra High Voltage Line";
		public const string HighVoltageNodePrefabName = "UltraHighVoltageLineNode";
		public const string HighVoltageLineNameKey = "Assets.NAME[" + HighVoltageLinePrefabName + "]";
		public const string HighVoltageLineDescriptionKey = "Assets.DESCRIPTION[" + HighVoltageLinePrefabName + "]";
		public const string HighVoltageNodeNameKey = "Progression.NODE_NAME[" + HighVoltageNodePrefabName + "]";
		public const string HighVoltageNodeDescriptionKey = "Progression.NODE_DESCRIPTION[" + HighVoltageNodePrefabName + "]";

		/// <summary>Shared display text for the line and its dev-tree node.</summary>
		internal static readonly Dictionary<string, string[]> HighVoltageText = new Dictionary<string, string[]>
		{
			["de-DE"] = new[] { "Höchstspannungsleitung", "Schwere Kabel, die Strom mit Höchstspannung zwischen Kraftwerken und Umspannwerken übertragen." },
			["en-US"] = new[] { "Ultra-high-voltage Power Line", "Heavy cables for transferring ultra-high-voltage currents between power plants and transformer stations." },
			["es-ES"] = new[] { "Línea de ultraalta tensión", "Cables pesados que transmiten corrientes de ultraalta tensión entre centrales eléctricas y estaciones transformadoras." },
			["fr-FR"] = new[] { "Ligne à très haute tension", "Câbles lourds pour le transfert de courants à très haute tension entre les centrales électriques et les transformateurs." },
			["it-IT"] = new[] { "Linea ad altissima tensione", "Cavi pesanti per il trasferimento di correnti ad altissima tensione tra centrali elettriche e stazioni di trasformazione." },
			["ja-JP"] = new[] { "超高圧送電線", "発電所と変電所を繋ぐ大きなケーブルで超高圧の送電を行える。" },
			["ko-KR"] = new[] { "초고압 송전선", "발전소와 변전소 사이에서 초고압 전류를 전송하는 무거운 전선입니다." },
			["pl-PL"] = new[] { "Linia ultrawysokiego napięcia", "Solidne przewody służące do przesyłania prądu elektrycznego o ultrawysokim napięciu pomiędzy elektrowniami a stacjami transformatorowymi." },
			["pt-BR"] = new[] { "Linha de altíssima tensão", "Cabos pesados para transferir correntes de altíssima tensão entre usinas de energia e estações de transformadores." },
			["ru-RU"] = new[] { "Линия сверхвысокого напряжения", "Толстые кабели для передачи электроэнергии сверхвысокого напряжения между электростанциями и трансформаторными станциями." },
			["zh-HANS"] = new[] { "特高压输电线", "用于在发电站和变电站之间传输特高压电流的重型电缆。" },
			["zh-HANT"] = new[] { "特高壓輸電線", "在發電廠和變電站之間傳輸特高壓電的重型電纜。" },
		};

		/// <summary>Name and description per locale. The description uses the game's own
		/// translated incineration-plant name to avoid introducing a synonym.</summary>
		internal static readonly Dictionary<string, string[]> UpgradeText = new Dictionary<string, string[]>
		{
			["de-DE"] = new[]
			{
				"Fortschrittliche Dioxinbehandlung",
				"Verbessert den Dioxinbehandlungsprozess und reduziert die Luftverschmutzung dieser Verbrennungsanlage.",
			},
			["en-US"] = new[]
			{
				"Advanced Dioxin Treatment",
				"Upgrades the dioxin treatment process, reducing air pollution of this incineration plant.",
			},
			["es-ES"] = new[]
			{
				"Tratamiento avanzado de dioxinas",
				"Mejora el proceso de tratamiento de dioxinas y reduce la contaminación atmosférica de esta planta de incineración.",
			},
			["fr-FR"] = new[]
			{
				"Traitement avancé des dioxines",
				"Améliore le processus de traitement des dioxines et réduit la pollution atmosphérique de cette usine d'incinération.",
			},
			["it-IT"] = new[]
			{
				"Trattamento avanzato delle diossine",
				"Migliora il processo di trattamento delle diossine e riduce l'inquinamento atmosferico di questo inceneritore.",
			},
			["ja-JP"] = new[]
			{
				"高度なダイオキシン処理",
				"ダイオキシン処理プロセスを改良し、このゴミ焼却場の大気汚染を軽減します。",
			},
			["ko-KR"] = new[]
			{
				"고급 다이옥신 처리",
				"다이옥신 처리 공정을 개선하여 이 소각장의 대기 오염을 줄입니다.",
			},
			["pl-PL"] = new[]
			{
				"Zaawansowana obróbka dioksyn",
				"Ulepsza proces obróbki dioksyn, dzięki czemu ta spalarnia odpadów emituje mniej zanieczyszczeń powietrza.",
			},
			["pt-BR"] = new[]
			{
				"Tratamento avançado de dioxinas",
				"Melhora o processo de tratamento de dioxinas e reduz a poluição do ar desta usina de incineração.",
			},
			["ru-RU"] = new[]
			{
				"Улучшенная обработка диоксинов",
				"Улучшает процесс обработки диоксинов и снижает загрязнение воздуха от этого мусоросжигательного завода.",
			},
			["zh-HANS"] = new[]
			{
				"高级二噁英处理",
				"升级二噁英处理流程，降低该焚烧厂的空气污染。",
			},
			["zh-HANT"] = new[]
			{
				"進階二噁英處理",
				"升級二噁英處理流程，降低該焚燒廠的空氣污染。",
			},
		};
	}

	/// <summary>Localization source for the dioxin upgrade, one instance per locale.</summary>
	public class UpgradeLocale : IDictionarySource
	{
		private readonly string m_Name;
		private readonly string m_Description;

		public UpgradeLocale(string localeId)
		{
			if (!ModLocalization.UpgradeText.TryGetValue(localeId, out var text))
				text = ModLocalization.UpgradeText["en-US"];
			m_Name = text[0];
			m_Description = text[1];
		}

		public IEnumerable<KeyValuePair<string, string>> ReadEntries(
			IList<IDictionaryEntryError> errors, Dictionary<string, int> indexCounts)
		{
			return new Dictionary<string, string>
			{
				{ ModLocalization.UpgradeNameKey, m_Name },
				{ ModLocalization.UpgradeDescriptionKey, m_Description },
			};
		}

		public void Unload()
		{
		}
	}

	/// <summary>Localization source for the ultra-high-voltage line and its dev-tree node.</summary>
	public class UltraHighVoltageLocale : IDictionarySource
	{
		private readonly string m_Name;
		private readonly string m_Description;

		public UltraHighVoltageLocale(string localeId)
		{
			if (!ModLocalization.HighVoltageText.TryGetValue(localeId, out var text))
				text = ModLocalization.HighVoltageText["en-US"];
			m_Name = text[0];
			m_Description = text[1];
		}

		public IEnumerable<KeyValuePair<string, string>> ReadEntries(
			IList<IDictionaryEntryError> errors, Dictionary<string, int> indexCounts)
		{
			return new Dictionary<string, string>
			{
				{ ModLocalization.HighVoltageLineNameKey, m_Name },
				{ ModLocalization.HighVoltageLineDescriptionKey, m_Description },
				{ ModLocalization.HighVoltageNodeNameKey, m_Name },
				{ ModLocalization.HighVoltageNodeDescriptionKey, m_Description },
			};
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
			switch (localeId)
			{
				case "zh-HANS":
					m_Names = BuildChinese(traditional: false);
					break;
				case "zh-HANT":
					m_Names = BuildChinese(traditional: true);
					break;
				default:
					m_Names = BuildEnglish();
					break;
			}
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

	/// <summary>Mod settings labels. Other locales fall back to en-US.</summary>
	public class SettingLocaleEN : IDictionarySource
	{
		private readonly Setting m_Setting;

		public SettingLocaleEN(Setting setting)
		{
			m_Setting = setting;
		}

		public IEnumerable<KeyValuePair<string, string>> ReadEntries(
			IList<IDictionaryEntryError> errors, Dictionary<string, int> indexCounts)
		{
			return new Dictionary<string, string>
			{
				{ m_Setting.GetSettingsLocaleID(), "Western Development" },
				{ m_Setting.GetOptionTabLocaleID(Setting.kSection), "Main" },

				{ m_Setting.GetOptionGroupLocaleID(Setting.kButtonGroup), "Buttons" },
				{ m_Setting.GetOptionGroupLocaleID(Setting.kToggleGroup), "Toggle" },
				{ m_Setting.GetOptionGroupLocaleID(Setting.kSliderGroup), "Sliders" },
				{ m_Setting.GetOptionGroupLocaleID(Setting.kDropdownGroup), "Dropdowns" },

				{ m_Setting.GetOptionLabelLocaleID(nameof(Setting.Button)), "Button" },
				{ m_Setting.GetOptionDescLocaleID(nameof(Setting.Button)), $"Simple single button. It should be bool property with only setter or use [{nameof(Game.Settings.SettingsUIButtonAttribute)}] to make button from bool property with setter and getter" },

				{ m_Setting.GetOptionLabelLocaleID(nameof(Setting.ButtonWithConfirmation)), "Button with confirmation" },
				{ m_Setting.GetOptionDescLocaleID(nameof(Setting.ButtonWithConfirmation)), $"Button can show confirmation message. Use [{nameof(Game.Settings.SettingsUIConfirmationAttribute)}]" },
				{ m_Setting.GetOptionWarningLocaleID(nameof(Setting.ButtonWithConfirmation)), "is it confirmation text which you want to show here?" },

				{ m_Setting.GetOptionLabelLocaleID(nameof(Setting.Toggle)), "Toggle" },
				{ m_Setting.GetOptionDescLocaleID(nameof(Setting.Toggle)), "Use bool property with setter and getter to get toggable option" },

				{ m_Setting.GetOptionLabelLocaleID(nameof(Setting.UseXpccCityNames)), "Use XPCC city names" },
				{ m_Setting.GetOptionDescLocaleID(nameof(Setting.UseXpccCityNames)), "Replace the random city-name pool with Xinjiang Production and Construction Corps divisions and cities." },

				{ m_Setting.GetOptionLabelLocaleID(nameof(Setting.IntSlider)), "Int slider" },
				{ m_Setting.GetOptionDescLocaleID(nameof(Setting.IntSlider)), $"Use int property with getter and setter and [{nameof(Game.Settings.SettingsUISliderAttribute)}] to get int slider" },

				{ m_Setting.GetOptionLabelLocaleID(nameof(Setting.IntDropdown)), "Int dropdown" },
				{ m_Setting.GetOptionDescLocaleID(nameof(Setting.IntDropdown)), $"Use int property with getter and setter and [{nameof(Game.Settings.SettingsUIDropdownAttribute)}(typeof(SomeType), nameof(SomeMethod))] to get int dropdown: Method must be static or instance of your setting class with 0 parameters and returns {typeof(Game.UI.Widgets.DropdownItem<int>).Name}" },

				{ m_Setting.GetOptionLabelLocaleID(nameof(Setting.EnumDropdown)), "Simple enum dropdown" },
				{ m_Setting.GetOptionDescLocaleID(nameof(Setting.EnumDropdown)), "Use any enum property with getter and setter to get enum dropdown" },

				{ m_Setting.GetEnumValueLocaleID(Setting.SomeEnum.Value1), "Value 1" },
				{ m_Setting.GetEnumValueLocaleID(Setting.SomeEnum.Value2), "Value 2" },
				{ m_Setting.GetEnumValueLocaleID(Setting.SomeEnum.Value3), "Value 3" },
			};
		}

		public void Unload()
		{
		}
	}

	public class SettingLocaleZH : IDictionarySource
	{
		private readonly Setting m_Setting;

		public SettingLocaleZH(Setting setting)
		{
			m_Setting = setting;
		}

		public IEnumerable<KeyValuePair<string, string>> ReadEntries(
			IList<IDictionaryEntryError> errors, Dictionary<string, int> indexCounts)
		{
			return new Dictionary<string, string>
			{
				{ m_Setting.GetSettingsLocaleID(), "西部大开发" },
				{ m_Setting.GetOptionTabLocaleID(Setting.kSection), "主要" },
				{ m_Setting.GetOptionGroupLocaleID(Setting.kToggleGroup), "开关" },
				{ m_Setting.GetOptionLabelLocaleID(nameof(Setting.UseXpccCityNames)), "使用兵团城市名" },
				{ m_Setting.GetOptionDescLocaleID(nameof(Setting.UseXpccCityNames)), "将随机城市名池替换为新疆生产建设兵团的师与市名称（影响新建城市时的随机名）。" },
			};
		}

		public void Unload()
		{
		}
	}

	public class SettingLocaleZHT : IDictionarySource
	{
		private readonly Setting m_Setting;

		public SettingLocaleZHT(Setting setting)
		{
			m_Setting = setting;
		}

		public IEnumerable<KeyValuePair<string, string>> ReadEntries(
			IList<IDictionaryEntryError> errors, Dictionary<string, int> indexCounts)
		{
			return new Dictionary<string, string>
			{
				{ m_Setting.GetSettingsLocaleID(), "西部大開發" },
				{ m_Setting.GetOptionTabLocaleID(Setting.kSection), "主要" },
				{ m_Setting.GetOptionGroupLocaleID(Setting.kToggleGroup), "開關" },
				{ m_Setting.GetOptionLabelLocaleID(nameof(Setting.UseXpccCityNames)), "使用兵團城市名" },
				{ m_Setting.GetOptionDescLocaleID(nameof(Setting.UseXpccCityNames)), "將隨機城市名池替換為新疆生產建設兵團的師與市名稱（影響新建城市時的隨機名）。" },
			};
		}

		public void Unload()
		{
		}
	}
}

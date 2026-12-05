using Colossal.IO.AssetDatabase;
using Colossal.Logging;
using Game;
using Game.Modding;
using Game.Prefabs;
using Game.SceneFlow;
using System.IO;

namespace WesternDevelopment
{
	public class Mod : IMod
	{
		public static ILog log = LogManager.GetLogger($"{nameof(WesternDevelopment)}.{nameof(Mod)}").SetShowsErrorsInUI(false);

		/// <summary>Folder the mod was loaded from. Assembly.Location is empty in-game.</summary>
		public static string ModDirectory { get; private set; }

		private Setting m_Setting;

		public void OnLoad(UpdateSystem updateSystem)
		{
			log.Info(nameof(OnLoad));

			if (GameManager.instance.modManager.TryGetExecutableAsset(this, out var asset))
			{
				log.Info($"Current mod asset at {asset.path}");
				ModDirectory = Path.GetDirectoryName(asset.path);
			}

			m_Setting = new Setting(this);
			m_Setting.RegisterInOptionsUI();

			var localizationManager = GameManager.instance.localizationManager;
			localizationManager.AddSource("en-US", new SettingLocaleEN(m_Setting));
			localizationManager.AddSource("zh-HANS", new SettingLocaleZH(m_Setting));
			localizationManager.AddSource("zh-HANT", new SettingLocaleZHT(m_Setting));

			// Feature strings and the optional city-name pool are provided for every
			// supported locale; the pool itself is only emitted while the setting is on.
			foreach (var localeId in ModLocalization.Locales)
			{
				localizationManager.AddSource(localeId, new UpgradeLocale(localeId));
				localizationManager.AddSource(localeId, new IncomeTaxLocale(localeId));
				localizationManager.AddSource(localeId, new UltraHighVoltageLocale(localeId));
				localizationManager.AddSource(localeId, new XpccCityNameSource(m_Setting, localeId));
			}

			// Prefabs created during a normal frame lose their "Created" tag at the end of that
			// frame (CleanUpSystem), before the next PrefabUpdate can initialize them. Running
			// after the Cleanup phase keeps the tag alive until the next frame's PrefabUpdate.
			updateSystem.UpdateAfter<AdvancedDioxinUpgradeSystem>(SystemUpdatePhase.Cleanup);
			updateSystem.UpdateAfter<UltraHighVoltageLineSystem>(SystemUpdatePhase.Cleanup);
			updateSystem.UpdateAfter<UltraHighVoltageCostSystem, NetCompositionSystem>(SystemUpdatePhase.Modification4);

			AssetDatabase.global.LoadSettings(nameof(WesternDevelopment), m_Setting, new Setting(this));

			// Sources added before the settings loaded may have been read with the default
			// (disabled) value; rebuild the active locale now that the toggle state is known.
			if (m_Setting.UseXpccCityNames)
				localizationManager.ReloadActiveLocale();
		}

		public void OnDispose()
		{
			log.Info(nameof(OnDispose));
			m_Setting?.UnregisterInOptionsUI();
			m_Setting = null;
		}
	}
}

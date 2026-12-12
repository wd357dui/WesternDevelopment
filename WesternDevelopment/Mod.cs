using Colossal.IO.AssetDatabase;
using Colossal.Logging;
using Game;
using Game.Modding;
using Game.Prefabs;
using Game.SceneFlow;
using Game.Simulation;
using HarmonyLib;
using System;
using System.IO;

namespace WesternDevelopment
{
	public class Mod : IMod
	{
		public static ILog log = LogManager.GetLogger($"{nameof(WesternDevelopment)}.{nameof(Mod)}").SetShowsErrorsInUI(false);

		/// <summary>Folder the mod was loaded from. Assembly.Location is empty in-game.</summary>
		public static string ModDirectory { get; private set; }

		/// <summary>Active settings instance, shared with systems for runtime toggles.</summary>
		public static Setting Settings { get; private set; }

		/// <summary>Current mod-wide diagnostic log level.</summary>
		public static ModLogLevel LogLevel => Settings?.LogLevel ?? ModLogLevel.Summary;

		/// <summary>Log a one-shot event or the recurring per-day summary (Summary level and above).</summary>
		public static void LogSummary(string message)
		{
			if (LogLevel >= ModLogLevel.Summary)
				log.Info(message);
		}

		/// <summary>Log a recurring per-trigger detail (Verbose level only).</summary>
		public static void LogVerbose(string message)
		{
			if (LogLevel >= ModLogLevel.Verbose)
				log.Info(message);
		}

		private Setting m_Setting;

		public void OnLoad(UpdateSystem updateSystem)
		{
			LogSummary(nameof(OnLoad));

			try
			{
				new Harmony(nameof(WesternDevelopment)).PatchAll(typeof(Mod).Assembly);
				LogSummary("Harmony patches applied");
			}
			catch (Exception exception)
			{
				log.Error(exception, "Failed to apply Harmony patches");
			}

			if (GameManager.instance.modManager.TryGetExecutableAsset(this, out var asset))
			{
				LogSummary($"Current mod asset at {asset.path}");
				ModDirectory = Path.GetDirectoryName(asset.path);
			}

			m_Setting = new Setting(this);
			Settings = m_Setting;
			m_Setting.RegisterInOptionsUI();

			var localizationManager = GameManager.instance.localizationManager;

			// Every supported locale gets the full set: mod UI strings, settings labels,
			// feature strings and the optional city-name pool (emitted only while enabled).
			foreach (var localeId in ModLocalization.Locales)
			{
				localizationManager.AddSource(localeId, new SettingLocale(m_Setting, localeId));
				localizationManager.AddSource(localeId, new UiLocale(localeId));
				localizationManager.AddSource(localeId, new UpgradeLocale(localeId));
				localizationManager.AddSource(localeId, new IncomeTaxLocale(localeId));
				localizationManager.AddSource(localeId, new UltraHighVoltageLocale(localeId));
				localizationManager.AddSource(localeId, new StateOwnedLocale(localizationManager, localeId));
				localizationManager.AddSource(localeId, new XpccCityNameSource(m_Setting, localeId));
			}

			// Prefabs created during a normal frame lose their "Created" tag at the end of that
			// frame (CleanUpSystem), before the next PrefabUpdate can initialize them. Running
			// after the Cleanup phase keeps the tag alive until the next frame's PrefabUpdate.
			updateSystem.UpdateAfter<AdvancedDioxinUpgradeSystem>(SystemUpdatePhase.Cleanup);
			updateSystem.UpdateAfter<UltraHighVoltageLineSystem>(SystemUpdatePhase.Cleanup);
			updateSystem.UpdateAfter<StateOwnedBuildingSystem>(SystemUpdatePhase.Cleanup);
			try
			{
				// Must be registered after the building variants: it re-uses their clones and
				// additionally creates the state-owned area / extractor-building chains.
				updateSystem.UpdateAfter<StateOwnedAreaSystem>(SystemUpdatePhase.Cleanup);
				// Same phase as the game's own Game.Net.CostSystem: fills Temp.m_Cost before apply.
				updateSystem.UpdateAt<StateOwnedAreaCostSystem>(SystemUpdatePhase.Modification5);
				LogSummary("StateOwnedAreaSystem registered");
			}
			catch (Exception exception)
			{
				log.Error(exception, "Failed to register state-owned area systems");
			}
			try
			{
				// Share the company statistic system's update interval and offset, and settle
				// immediately after it so each profit update is collected exactly once.
				updateSystem.UpdateAfter<StateOwnedDividendSystem, CompanyEconomyStatisticSystem>(SystemUpdatePhase.GameSimulation);
				LogSummary("StateOwnedDividendSystem registered");
			}
			catch (Exception exception)
			{
				log.Error(exception, "Failed to register StateOwnedDividendSystem");
			}
			try
			{
				// Month-to-date accumulation for the company panel. Same interval/offset as
				// the native company statistics system.
				updateSystem.UpdateAfter<CompanyMonthlyProfitSystem, CompanyEconomyStatisticSystem>(SystemUpdatePhase.GameSimulation);
				LogSummary("CompanyMonthlyProfitSystem registered");
			}
			catch (Exception exception)
			{
				log.Error(exception, "Failed to register CompanyMonthlyProfitSystem");
			}
			try
			{
				// UI bindings are read by the React module in WesternDevelopment.mjs.
				updateSystem.UpdateAt<StateOwnedUISystem>(SystemUpdatePhase.UIUpdate);
				LogSummary("StateOwnedUISystem registered");
			}
			catch (Exception exception)
			{
				log.Error(exception, "Failed to register StateOwnedUISystem");
			}
			updateSystem.UpdateAfter<UltraHighVoltageCostSystem, NetCompositionSystem>(SystemUpdatePhase.Modification4);

			// The clone names only exist after the building/area systems ran their OnCreate, so
			// the locale has to be rebuilt once more for Assets.NAME / DESCRIPTION to resolve.
			try
			{
				updateSystem.UpdateAt<LocalizationRefreshSystem>(SystemUpdatePhase.ModificationEnd);
				LogSummary("LocalizationRefreshSystem registered");
			}
			catch (Exception exception)
			{
				log.Error(exception, "Failed to register LocalizationRefreshSystem");
			}

			AssetDatabase.global.LoadSettings(nameof(WesternDevelopment), m_Setting, new Setting(this));

			// Sources added before the settings loaded may have been read with the default
			// (disabled) value; rebuild the active locale now that the toggle state is known.
			if (m_Setting.UseXpccCityNames)
				localizationManager.ReloadActiveLocale();
			// Seed Setting.Apply's baseline so later edits only reload when this toggle
			// actually changes (dragging a rate slider must not rebuild every locale).
			m_Setting.SyncLocaleToggleBaseline();
		}

		public void OnDispose()
		{
			LogSummary(nameof(OnDispose));
			m_Setting?.UnregisterInOptionsUI();
			m_Setting = null;
			Settings = null;
		}
	}
}

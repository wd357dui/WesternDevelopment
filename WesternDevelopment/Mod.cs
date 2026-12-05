using Colossal.IO.AssetDatabase;
using Colossal.Logging;
using Game;
using Game.Modding;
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
			GameManager.instance.localizationManager.AddSource("en-US", new LocaleEN(m_Setting));
			GameManager.instance.localizationManager.AddSource("en-US", new WesternDevelopmentLocaleEN());
			GameManager.instance.localizationManager.AddSource("zh-HANS", new WesternDevelopmentLocaleZH());

			// Prefabs created during a normal frame lose their "Created" tag at the end of that
			// frame (CleanUpSystem), before the next PrefabUpdate can initialize them. Running
			// after the Cleanup phase keeps the tag alive until the next frame's PrefabUpdate.
			updateSystem.UpdateAfter<AdvancedDioxinUpgradeSystem>(SystemUpdatePhase.Cleanup);

			AssetDatabase.global.LoadSettings(nameof(WesternDevelopment), m_Setting, new Setting(this));
		}

		public void OnDispose()
		{
			log.Info(nameof(OnDispose));
			if (m_Setting != null)
			{
				m_Setting.UnregisterInOptionsUI();
				m_Setting = null;
			}
		}
	}
}

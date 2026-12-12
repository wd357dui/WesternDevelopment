using Colossal.Localization;
using Game;
using Game.SceneFlow;

namespace WesternDevelopment
{
	/// <summary>
	/// Re-reads the mod dictionary sources when the state-owned prefabs start to exist, and again
	/// whenever the player switches language.
	/// <para>
	/// Sources are registered in <see cref="Mod.OnLoad"/>, before the building and area systems
	/// clone their prefabs, so on the first pass <see cref="StateOwnedLocale"/> finds an empty
	/// clone table and emits no name entries: the build menu then shows raw
	/// <c>Assets.NAME[...]</c> keys and blank descriptions until something rebuilds the locale.
	/// A locale that was built while the clones were missing keeps that gap, so a reload is
	/// scheduled on every language change as well.
	/// </para>
	/// <para>
	/// Two reloads happen after startup: the first creates the clone entries, the second lets the
	/// source resolve the original prefab names from the dictionary the first reload produced
	/// (otherwise the localised name degrades to the internal prefab name).
	/// </para>
	/// </summary>
	public partial class LocalizationRefreshSystem : GameSystemBase
	{
		private const int k_WarmupFrames = 5;
		private const int k_StartupReloads = 2;

		private int m_Frames;
		private int m_PendingReloads;
		private bool m_Warmed;
		private string m_LocaleId;

		protected override void OnUpdate()
		{
			LocalizationManager manager = GameManager.instance?.localizationManager;
			if (manager == null)
				return;

			// Cloning happens in the systems' OnCreate while the world is created; a handful of
			// frames is enough before the clone tables can be enumerated.
			if (!m_Warmed)
			{
				if (++m_Frames < k_WarmupFrames)
					return;

				m_Warmed = true;
				m_Frames = 0;
				m_LocaleId = manager.activeLocaleId;
				m_PendingReloads = k_StartupReloads;
			}

			// Each language is cached separately; one built before the clones existed has to be
			// rebuilt when it becomes active again.
			if (manager.activeLocaleId != m_LocaleId)
			{
				m_LocaleId = manager.activeLocaleId;
				m_PendingReloads = 1;
				m_Frames = 0;
			}

			if (m_PendingReloads <= 0)
				return;

			if (++m_Frames < k_WarmupFrames)
				return;

			m_Frames = 0;
			m_PendingReloads--;
			manager.ReloadActiveLocale();

			if (m_PendingReloads == 0 && m_LocaleId != null)
			{
				Mod.log.Info($"Localization refreshed for '{m_LocaleId}': "
					+ $"{StateOwnedBuildingSystem.ClonedNames.Count} building, "
					+ $"{StateOwnedAreaSystem.ClonedNames.Count} area name entries");
			}
		}
	}
}

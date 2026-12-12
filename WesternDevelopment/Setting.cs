using Colossal.IO.AssetDatabase;
using Game.Modding;
using Game.SceneFlow;
using Game.Settings;
using Game.UI;

namespace WesternDevelopment
{
	[FileLocation(nameof(WesternDevelopment))]
	[SettingsUIGroupOrder(kToggleGroup, kSliderGroup, kDropdownGroup)]
	[SettingsUIShowGroupName(kToggleGroup, kSliderGroup, kDropdownGroup)]
	public class Setting : ModSetting
	{
		public const string kSection = "Main";

		public const string kToggleGroup = "Toggle";
		public const string kSliderGroup = "Slider";
		public const string kDropdownGroup = "Dropdown";

		// Locale sources only depend on UseXpccCityNames. ReloadActiveLocale() rebuilds
		// every source for every language, so it must not run on unrelated changes —
		// dragging a rate slider calls Apply() on each tick and would otherwise stall.
		// Mod.OnLoad seeds this baseline after its own startup reload.
		private bool m_LocaleToggleBaseline;

		public void SyncLocaleToggleBaseline()
		{
			m_LocaleToggleBaseline = UseXpccCityNames;
		}

		public Setting(IMod mod) : base(mod)
		{

		}

		[SettingsUISection(kSection, kToggleGroup)]
		public bool UseXpccCityNames { get; set; }

		[SettingsUISection(kSection, kDropdownGroup)]
		public ModLogLevel LogLevel { get; set; } = ModLogLevel.Summary;

		[SettingsUISlider(min = 0, max = 50, step = 1, scalarMultiplier = 1, unit = Unit.kPercentage)]
		[SettingsUISection(kSection, kSliderGroup)]
		public int SignatureDividendRate { get; set; } = 50;

		[SettingsUISlider(min = 0, max = 30, step = 1, scalarMultiplier = 1, unit = Unit.kPercentage)]
		[SettingsUISection(kSection, kSliderGroup)]
		public int IndustryDividendRate { get; set; } = 30;

		public override void SetDefaults()
		{
			UseXpccCityNames = true;
			LogLevel = ModLogLevel.Summary;
			SignatureDividendRate = 50;
			IndustryDividendRate = 30;
		}

		public override void Apply()
		{
			base.Apply();

			// Rebuild the active locale only when the city-name toggle actually changed.
			// Apply() runs on every settings edit (including each drag tick of the rate
			// sliders), while ReloadActiveLocale() rebuilds all sources for every locale
			// and is far too expensive to run on unrelated changes. Startup is handled in
			// Mod.OnLoad, which also seeds m_LocaleToggleBaseline afterwards.
			if (m_LocaleToggleBaseline != UseXpccCityNames)
			{
				m_LocaleToggleBaseline = UseXpccCityNames;
				GameManager.instance?.localizationManager?.ReloadActiveLocale();
			}
		}

	}

	/// <summary>Mod-wide diagnostic log level. Errors/warnings are always logged regardless.</summary>
	public enum ModLogLevel
	{
		/// <summary>No diagnostic logging (errors/warnings still logged).</summary>
		None,
		/// <summary>One-shot events and the recurring per-day dividend summary.</summary>
		Summary,
		/// <summary>Additionally log every recurring trigger (per-payment lines, snapshots).</summary>
		Verbose,
	}

}

using System;
using System.Globalization;
using Colossal.UI.Binding;
using Game;
using Game.City;
using Game.Prefabs;
using Game.SceneFlow;
using Game.Simulation;
using Game.UI;
using Game.UI.InGame;
using Game.UI.Localization;
using Unity.Entities;
using UnityEngine.Scripting;

namespace WesternDevelopment
{
	/// <summary>
	/// Info-panel section offering to convert a placed signature / specialised-industry
	/// building into a state-owned one. The building keeps its entity and prefab; conversion
	/// adds the <see cref="StateOwnedBuildingData"/> marker and creates the payout state at the
	/// category default rate. The player pays a fixed fee from the city treasury. Conversion is
	/// one-way: there is no reverse action.
	///
	/// Rendered by the UI mod's React component registered under this type's full name.
	/// </summary>
	public partial class ConvertToStateOwnedSection : InfoSectionBase
	{
		private CitySystem m_CitySystem;

		protected override string group => "ConvertToStateOwnedSection";

		[Preserve]
		protected override void OnCreate()
		{
			base.OnCreate();
			m_CitySystem = World.GetOrCreateSystemManaged<CitySystem>();
			AddBinding(new TriggerBinding("ConvertToStateOwnedSection", "convertSelectedToStateOwned", ConvertSelected));
			Mod.LogSummary("ConvertToStateOwnedSection created");
		}

		protected override void OnUpdate()
		{
			// Visible only while the building is convertible. Once it is state-owned the
			// section disappears (state-owned buildings get the dividend section instead).
			visible = CanConvert();
		}

		protected override void Reset()
		{
		}

		protected override void OnProcess()
		{
		}

		private bool CanConvert()
		{
			return StateOwnedDividendSystem.CanConvertToStateOwned(
				EntityManager, m_PrefabSystem, selectedEntity);
		}

		/// <summary>Fee charged for the one-way conversion, in city money.</summary>
		public static int ConversionCost => (int)StateOwnedBuildingSystem.ConstructionCost;

		public override void OnWriteProperties(IJsonWriter writer)
		{
			writer.PropertyName("cost");
			writer.Write(ConversionCost);
		}

		/// <summary>
		/// Formats the fee exactly like the game's own money values, including the locale's
		/// currency symbol. The native confirmation dialog renders its message as plain text
		/// (it does not run LocalizedNumber argument interpolation), so the symbol has to be
		/// baked into the string here. The symbol comes from the game's Common.VALUE_MONEY
		/// locale entry, e.g. "{SIGN}¢{VALUE}" -> "¢", matching what the HUD shows.
		/// </summary>
		private static string FormatMoney(int amount)
		{
			var symbol = "\u00A2"; // game default currency sign, used as a fallback
			if (GameManager.instance != null &&
			    GameManager.instance.localizationManager.activeDictionary.TryGetValue("Common.VALUE_MONEY", out var format) &&
			    !string.IsNullOrEmpty(format))
			{
				var signIndex = format.IndexOf("{SIGN}", StringComparison.Ordinal);
				var valueIndex = format.IndexOf("{VALUE}", StringComparison.Ordinal);
				if (signIndex >= 0 && valueIndex > signIndex + "{SIGN}".Length)
					symbol = format.Substring(signIndex + "{SIGN}".Length, valueIndex - signIndex - "{SIGN}".Length);
			}
			return symbol + amount.ToString("N0", CultureInfo.InvariantCulture);
		}

		private void ConvertSelected()
		{
			var entity = selectedEntity;
			if (!CanConvert())
				return;

			// Native confirmation dialog (the same one the bulldozer uses), so the prompt is
			// centred and styled by the game. Callback fires on the main thread; re-validate
			// the captured entity and funds in case the selection or treasury changed meanwhile.
			// Build the message as a plain value with the currency symbol already baked in.
			var costText = FormatMoney(ConversionCost);
			var localeId = GameManager.instance.localizationManager.activeLocaleId;
			var message = localeId switch
			{
				"zh-HANS" => $"支付 {costText} 把这座建筑转为国有？此后公司利润按分红率上缴城市。转换是单向的，无法转回。",
				"zh-HANT" => $"支付 {costText} 把這座建築轉為國有？此後公司利潤按分紅率上繳城市。轉換是單向的，無法轉回。",
				_ => $"Pay {costText} to convert this building to state-owned? Company profits will then be paid to the city at the dividend rate. This is one-way and cannot be undone.",
			};
			var dialog = new ConfirmationDialog(
				LocalizedString.Id("WesternDevelopment.CONVERT_CONFIRM[TITLE]"),
				LocalizedString.Value(message),
				LocalizedString.Id("WesternDevelopment.CONVERT_CONFIRM[Confirm]"),
				LocalizedString.Id("Common.DIALOG_ACTION[No]"));
			GameManager.instance.userInterface.appBindings.ShowConfirmationDialog(dialog, msg =>
			{
				if (msg == 0)
					PerformConversion(entity);
			});
		}

		private void PerformConversion(Entity entity)
		{
			if (!StateOwnedDividendSystem.CanConvertToStateOwned(EntityManager, m_PrefabSystem, entity))
				return;

			var city = m_CitySystem.City;
			if (city == Entity.Null || !EntityManager.HasComponent<PlayerMoney>(city))
				return;

			var playerMoney = EntityManager.GetComponentData<PlayerMoney>(city);
			if (playerMoney.money < ConversionCost)
				return;
			playerMoney.Subtract(ConversionCost);
			EntityManager.SetComponentData(city, playerMoney);

			EntityManager.AddComponentData(entity, new StateOwnedBuildingData());
			StateOwnedDividendSystem.EnsureBuildingState(EntityManager, entity, -1);

			// Force the selected-info panel to re-render so this section disappears and the
			// state-owned dividend section takes its place immediately.
			m_InfoUISystem.SetDirty();

			Mod.LogSummary($"Building {entity.Index} converted to state-owned for {ConversionCost}");
		}

		[Preserve]
		public ConvertToStateOwnedSection()
		{
		}
	}
}

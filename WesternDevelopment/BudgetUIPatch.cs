using System;
using System.Collections.Generic;
using System.Reflection;
using Colossal.UI.Binding;
using Game.City;
using Game.Simulation;
using Game.UI;
using Game.UI.InGame;
using HarmonyLib;
using UnityEngine;

namespace WesternDevelopment
{
	/// <summary>
	/// Shared data for the display-only budget income row.
	/// </summary>
	internal static class BudgetUIShared
	{
		public const string ItemId = "StateOwnedDividend";
		public const int SourceIndex = 15;
		public static readonly Color Color = new Color(0.086f, 0.396f, 0.204f);

		public static readonly FieldInfo BudgetField =
			AccessTools.Field(typeof(BudgetUISystem), "m_CityServiceBudgetSystem");
		public static readonly FieldInfo ActivationsField =
			AccessTools.Field(typeof(BudgetUISystem), "m_BudgetsActivations");
		public static readonly MethodInfo GetConfig =
			AccessTools.Method(typeof(BudgetUISystem), "GetConfig");
	}

	/// <summary>
	/// Adds one display-only income item to the native budget payload.
	/// The dividend is already paid by StateOwnedDividendSystem, so this must never touch
	/// the native m_Income array (BudgetApplySystem would pay it a second time).
	/// </summary>
	[HarmonyPatch(typeof(BudgetUISystem), "BindIncomeItems")]
	internal static class BudgetIncomeItemsPatch
	{
		[HarmonyPrefix]
		private static bool Prefix(BudgetUISystem __instance, IJsonWriter writer)
		{
			var config = (UIEconomyConfigurationPrefab)BudgetUIShared.GetConfig.Invoke(__instance, null);
			var activations = (Dictionary<string, Func<bool>>)BudgetUIShared.ActivationsField.GetValue(__instance);

			writer.ArrayBegin((uint)(config.m_IncomeItems.Length + 1));
			foreach (var item in config.m_IncomeItems)
			{
				writer.TypeBegin("Game.UI.InGame.BudgetItem");
				writer.PropertyName("id");
				writer.Write(item.m_ID);
				writer.PropertyName("color");
				writer.Write(item.m_Color);
				writer.PropertyName("icon");
				writer.Write(item.m_Icon);
				writer.PropertyName("active");
				writer.Write(!activations.ContainsKey(item.m_ID) || activations[item.m_ID]());
				writer.PropertyName("sources");
				writer.ArrayBegin((uint)item.m_Sources.Length);
				foreach (var source in item.m_Sources)
				{
					writer.TypeBegin("Game.UI.InGame.BudgetSource");
					writer.PropertyName("id");
					writer.Write(Enum.GetName(typeof(IncomeSource), source));
					writer.PropertyName("index");
					writer.Write((int)source);
					writer.PropertyName("hideWhenZero");
					writer.Write(source == IncomeSource.FeeLeisure);
					writer.TypeEnd();
				}
				writer.ArrayEnd();
				writer.TypeEnd();
			}

			writer.TypeBegin("Game.UI.InGame.BudgetItem");
			writer.PropertyName("id");
			writer.Write(BudgetUIShared.ItemId);
			writer.PropertyName("color");
			writer.Write(BudgetUIShared.Color);
			writer.PropertyName("icon");
			writer.Write("Media/Game/Icons/Money.svg");
			writer.PropertyName("active");
			writer.Write(true);
			writer.PropertyName("sources");
			writer.ArrayBegin(1u);
			writer.TypeBegin("Game.UI.InGame.BudgetSource");
			writer.PropertyName("id");
			writer.Write(BudgetUIShared.ItemId);
			writer.PropertyName("index");
			writer.Write(BudgetUIShared.SourceIndex);
			writer.PropertyName("hideWhenZero");
			writer.Write(false);
			writer.TypeEnd();
			writer.ArrayEnd();
			writer.TypeEnd();

			writer.ArrayEnd();
			return false;
		}
	}

	/// <summary>Adds the expected monthly dividend as the 16th income value.</summary>
	[HarmonyPatch(typeof(BudgetUISystem), "BindIncomeValues")]
	internal static class BudgetIncomeValuesPatch
	{
		[HarmonyPrefix]
		private static bool Prefix(BudgetUISystem __instance, IJsonWriter writer)
		{
			var budget = (ICityServiceBudgetSystem)BudgetUIShared.BudgetField.GetValue(__instance);
			writer.ArrayBegin(16u);
			for (var i = 0; i < BudgetUIShared.SourceIndex; i++)
				writer.Write(budget.GetIncome((IncomeSource)i));
			writer.Write(StateOwnedDividendSystem.ExpectedMonthlyDividend);
			writer.ArrayEnd();
			return false;
		}
	}

	/// <summary>
	/// Only BudgetUISystem calls the instance GetTotalIncome(); BudgetApplySystem uses the
	/// native arrays directly. Including the display-only row here keeps the panel total and
	/// monthly balance internally consistent.
	/// </summary>
	[HarmonyPatch(typeof(CityServiceBudgetSystem), "GetTotalIncome", new Type[0])]
	internal static class BudgetTotalIncomePatch
	{
		[HarmonyPostfix]
		private static void Postfix(ref int __result)
		{
			__result += StateOwnedDividendSystem.ExpectedMonthlyDividend;
		}
	}
}

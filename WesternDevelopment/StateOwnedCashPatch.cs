using Colossal.Entities;
using Game.Economy;
using Game.UI.InGame;
using HarmonyLib;
using Unity.Collections;
using Unity.Entities;

namespace WesternDevelopment
{
	/// <summary>
	/// The native company info panel labels a row "账户余额" (BankBalance) but fills it with
	/// <c>CompanyStatisticData.m_Worth</c> (net worth: cash + inventory valuation + ...), which hides
	/// the company's actual cash position. This patch replaces that value with the real cash
	/// (<c>Resources.Money</c>) so the number the player sees matches what the dividend system and
	/// company bankruptcy actually operate on.
	/// <para>
	/// Deliberate deviation from vanilla, in the same spirit as the residential-tax → income-tax
	/// rename: the native display contradicts the simulation it presents. CompanySection is a managed
	/// UI system (not Burst-compiled), so a Harmony postfix is safe. The mod post processor is skipped
	/// (see csproj) because its Burst/Cecil passes cannot process 0Harmony and are unnecessary for this
	/// pure managed mod.
	/// </para>
	/// </summary>
	[HarmonyPatch(typeof(CompanySection), "QueryCompanyData")]
	internal static class CompanySectionCashPatch
	{
		// Index of ResultType.BankBalance in CompanySection.m_Results.
		private const int kBankBalanceIndex = 1;

		private static readonly AccessTools.FieldRef<CompanySection, NativeArray<int>> s_Results =
			AccessTools.FieldRefAccess<CompanySection, NativeArray<int>>("m_Results");

		private static void Postfix(CompanySection __instance, Entity entity)
		{
			if (entity == Entity.Null)
				return;

			var entityManager = Traverse.Create(__instance).Property("EntityManager").GetValue<EntityManager>();
			if (!entityManager.TryGetBuffer(entity, true, out DynamicBuffer<Resources> resources))
				return;

			ref var results = ref s_Results(__instance);
			if (!results.IsCreated || results.Length <= kBankBalanceIndex)
				return;

			results[kBankBalanceIndex] = EconomyUtils.GetResources(Resource.Money, resources);
		}
	}
}

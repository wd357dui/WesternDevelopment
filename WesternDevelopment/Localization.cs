using Colossal;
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

		/// <summary>Shared display text for the line and its dev-tree node.</summary>
		internal static readonly Dictionary<string, string[]> HighVoltageText = new()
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
		internal static readonly Dictionary<string, string[]> UpgradeText = new()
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

		/// <summary>Rename the wage-based residential tax to income tax. Entries are:
		/// name, revenue, tooltip description, rate description, area description, budget description.</summary>
		internal static readonly Dictionary<string, string[]> IncomeTaxText = new()
		{
			["de-DE"] = new[]
			{
				"Einkommensteuer",
				"Einnahmen aus der Einkommensteuer",
				"Einnahmen aus der Einkommensteuer.",
				"Einkommensteuersatz.",
				"Die Einkommensteuer wird von den monatlichen Löhnen der Bürger abgezogen.\r\n\r\nDie Steuerraten können individuell nach Bildungsabschluss der Bürger festgelegt werden.\r\n\r\nEine geringe Steuer bewegt Bürger dazu, in die Stadt zu ziehen. Niedrige Steuern sorgen außerdem dafür, dass Wohngebäude schneller einen Stufenaufstieg erlangen, da nach der Entrichtung von Unterhaltungskosten mehr Geld übrigbleibt.\r\n\r\nHöhere Steuern bringen mehr Geld in die Stadtkasse, können jedoch Bürger vertreiben, die nicht bereit sind, so viel zu bezahlen. Eine höhere Besteuerung verlangsamt den Stufenaufstieg der Wohngebäude, da nach Entrichtung der erforderlichen Ausgaben nur wenig Geld für Verbesserungen übrigbleibt.",
				"Steuern werden von Haushalten und Unternehmen entrichtet.\r\n\r\nDie Einkommensteuer basiert auf monatlichen Löhnen. Gewerbesteuern auf monatlichen Gewinnen.\r\n\r\nGeringe Steuern ermutigen neue Bürger dazu, in die Stadt zu ziehen, und erhöhen die Erfolgswahrscheinlichkeit von Unternehmen. Geringe Steuern verhelfen Gebäuden zudem schneller zum Stufenaufstieg, da nach Entrichtung der Unterhaltungskosten mehr Geld übrigbleibt.\r\n\r\nHohe Steuern verschaffen der Stadtkasse mehr Geld, können jedoch Bürger vertreiben und Gewinne von Unternehmen stark beschneiden. Hohe Steuern sorgen für einen langsameren Stufenaufstieg von Gebäuden, da nach Entrichtung der Unterhaltungskosten weniger Geld übrigbleibt.",
			},
			["en-US"] = new[]
			{
				"Income Tax",
				"Income Tax Revenue",
				"Revenue from income tax.",
				"Income tax rate.",
				"Income tax is collected from citizens' monthly wages.\r\n\r\nTax rates can be set individually based on each citizen education level.\r\n\r\nLow taxes encourage citizens to move into the city. Lower taxes also help residential buildings level up faster, since more money is left over after upkeep expenses are paid.\r\n\r\nHigher taxes bring more money into the city's treasury, but can drive away the citizens not willing to pay as much. Higher taxes also slow down residential building level ups, as there is less money left for improvement after expenses are paid.",
				"Taxes are collected from households and companies.\r\n\r\nIncome tax is based on monthly wages. Company taxes are based on monthly profits.\r\n\r\nLow taxes encourage new citizens to move into the city, and increase companies' chances of becoming successful. Low taxes also help buildings level up faster, as more money is left over after the building upkeep expenses are paid.\r\n\r\nHigh taxes bring in more money for the city, but can drive away citizens, and they cut into companies' profits. High taxes also make building leveling up slower, since there is less cash left after paying for upkeep expenses.",
			},
			["es-ES"] = new[]
			{
				"Impuesto sobre la renta",
				"Ingresos del impuesto sobre la renta",
				"Ingresos del impuesto sobre la renta.",
				"Tasa del impuesto sobre la renta.",
				"El impuesto sobre la renta se recauda de los salarios mensuales de los ciudadanos.\r\n\r\nLas tasas de impuestos se pueden establecer individualmente según el nivel educativo de cada ciudadano.\r\n\r\nEl pago de menos impuestos incentiva a los ciudadanos a mudarse a la ciudad. También contribuye a que los edificios residenciales suban de nivel más rápido, ya que conservan más dinero tras el reembolso de los gastos de mantenimiento.\r\n\r\nEl pago de más impuestos aporta más dinero a las arcas de la ciudad, pero puede desalentar a los ciudadanos que no estén dispuestos a pagar tanto. También ralentiza la subida de nivel de los edificios residenciales, ya que conservan menos dinero para sus mejoras una vez reembolsados sus gastos.",
				"Los impuestos se recaudan de las viviendas y las empresas.\r\n\r\nMientras que el impuesto sobre la renta se basa en el salario mensual, los impuestos empresariales lo hacen en las ganancias mensuales.\r\n\r\nEl pago de menos impuestos incentiva que se muden nuevos vecinos a la ciudad y aumenta la probabilidad de que las empresas prosperen. También contribuye a que los edificios suban de nivel más rápido, ya que conservan más dinero tras pagar sus gastos de mantenimiento.\r\n\r\nEl pago de más impuestos aporta más dinero a la ciudad, pero puede desalentar a los ciudadanos y que las empresas recorten sus beneficios. También ralentiza la subida de nivel de los edificios, pues conservan menos dinero una vez pagados sus gastos de mantenimiento.",
			},
			["fr-FR"] = new[]
			{
				"Impôt sur le revenu",
				"Revenus provenant de l'impôt sur le revenu",
				"Revenus provenant de l'impôt sur le revenu.",
				"Taux de l'impôt sur le revenu.",
				"L'impôt sur le revenu est prélevé sur les salaires mensuels des citoyens.\r\n\r\nLes taux d'imposition peuvent être fixés individuellement en fonction du niveau d'éducation de chaque citoyen.\r\n\r\nDes impôts peu élevés encouragent les citoyens à s'installer dans la ville. Ils permettent également aux bâtiments résidentiels de s'élever plus rapidement, puisqu'il reste plus d'argent après le paiement des frais d'entretien.\r\n\r\nDes impôts plus élevés apportent plus d'argent à la trésorerie de la ville, mais peuvent faire fuir les citoyens qui ne sont pas prêts à payer autant. Les impôts plus élevés ralentissent également la construction résidentielle, car il reste moins d'argent pour l'amélioration une fois les dépenses payées.",
				"Les impôts sont perçus auprès des ménages et des entreprises.\r\n\r\nL'impôt sur le revenu est basé sur les salaires mensuels. L'impôt sur les sociétés est basé sur les bénéfices mensuels.\r\n\r\nDes impôts peu élevés encouragent les nouveaux citoyens à s'installer dans la ville et augmentent les chances de succès des entreprises. Des impôts peu élevés permettent également aux bâtiments de s'élever plus rapidement, car il reste plus d'argent une fois que les dépenses d'entretien des bâtiments ont été payées.\r\n\r\nDes impôts élevés rapportent plus d'argent à la ville, mais peuvent faire fuir les citoyens et réduisent les bénéfices des entreprises. Les impôts élevés ralentissent également la montée en niveau des bâtiments, car il reste moins d'argent après avoir payé les dépenses d'entretien.",
			},
			["it-IT"] = new[]
			{
				"Imposta sul reddito",
				"Entrate derivanti dall'imposta sul reddito",
				"Entrate derivanti dall'imposta sul reddito.",
				"Aliquota dell'imposta sul reddito.",
				"L'imposta sul reddito è detratta dagli stipendi mensili dei cittadini.\r\n\r\nLe aliquote fiscali possono essere stabilite singolarmente in base al livello di istruzione di ciascun cittadino.\r\n\r\nImposte basse incoraggiano i cittadini a trasferirsi in città. Imposte più basse aiutano anche gli edifici residenziali ad aumentare di livello più velocemente, poiché resta più denaro una volta pagate le spese di mantenimento.\r\n\r\nImposte più alte portano più denaro nelle casse cittadine, ma possono allontanare i cittadini non disposti a pagare così tanto. Le imposte più alte rallentano anche l'aumentare del livello degli edifici residenziali, poiché, una volta pagate le spese, è disponibile meno denaro per i miglioramenti.",
				"Le imposte sono riscosse dalle unità abitative e dalle aziende.\r\n\r\nL'imposta sul reddito si basa sui salari mensili. Le imposte aziendali si basano sui profitti mensili.\r\n\r\nImposte basse incoraggiano i nuovi cittadini a trasferirsi in città e aumentano le possibilità di successo delle aziende. Imposte basse aiutano anche gli edifici ad aumentare di livello più velocemente, poiché resta più denaro una volta pagate le spese di mantenimento.\r\n\r\nImposte alte portano più denaro nelle casse cittadine, ma possono allontanare i cittadini e ridurre i profitti delle aziende. Imposte alte rallentano anche l'aumento di livello degli edifici, poiché, una volta pagate le spese, è disponibile meno denaro per la manutenzione.",
			},
			["ja-JP"] = new[]
			{
				"所得税",
				"所得税収入",
				"所得税による収入。",
				"所得税の税率。",
				"所得税は市民の月収から徴収されます。 税率は、各市民の教育レベルに応じて個別に設定できます。 税金が低いと、市民は都市に流入します。 また、維持費を差し引いた残額が多くなるため、住宅施設のレベルアップが速くなります。 税金が高いと、都市の財政に多くのお金が流れ込みますが、高い税金を払いたくない市民が離れていく可能性があります。 また、出費を差し引いた後に残る、生活向上のための資金が少なくなるため、住宅施設のレベルアップが遅くなります。",
				"税金は世帯および企業から徴収されます。 所得税は月給を基準にします。法人税は月間利益を基準にします。 税金が低いと、市民は都市に流入し、 企業が金銭的に成功する確率が高くなります。 また、建物の維持費を差し引いた残額が多くなるため、建物のレベルアップが速くなります。 税金が高いと、都市の財政に多くのお金が流れ込みますが、市民が離れていく可能性があり、 また、企業の利益も下がります。 税金が高いと、維持費を差し引いた後に残る資金が少なくなるため、建物のレベルアップが遅くなります。",
			},
			["ko-KR"] = new[]
			{
				"소득세",
				"소득세 수입",
				"소득세로 얻는 수입입니다.",
				"소득세 세율입니다.",
				"소득세는 시민이 벌어들인 월급에서 징수합니다.\r\n\r\n세율은 시민 교육 수준에 따라 개별 설정할 수 있습니다.\r\n\r\n소득세가 낮으면 시민이 도시로 이주할 수 있게 장려하며, 유지비를 지불한 뒤에도 소득이 많이 남으므로 주거 건물 레벨을 빠르게 올릴 수 있습니다.\r\n\r\n소득세가 높으면 도시 자금을 많이 확보할 수 있지만, 유지비를 지불한 뒤에 남는 소득이 줄어들기 때문에 주거 건물 레벨이 오르는 속도가 감소합니다.",
				"세금은 각 가구와 회사로부터 징수합니다.\r\n\r\n소득세는 월급을 기준으로 징수하며, 법인세는 월 매출에서 징수합니다.\r\n\r\n세금이 낮으면 도시로 새 시민이 이주할 수 있도록 장려하며, 회사의 사업 성공 확률도 올라갑니다. 또한 유지비를 지불한 뒤에도 소득이 많이 남으므로 건물 레벨을 빠르게 올릴 수 있습니다.\r\n\r\n세금이 높으면 도시 자금을 많이 확보할 수 있지만 시민이 도시 바깥으로 이주하게 되며, 회사 재정 확보가 어려워집니다. 또한 유지비를 지불한 뒤에 남는 소득이 줄어들기 때문에 건물 레벨이 오르는 속도가 감소합니다.",
			},
			["pl-PL"] = new[]
			{
				"Podatek dochodowy",
				"Dochody z podatku dochodowego",
				"Dochody z podatku dochodowego.",
				"Stawka podatku dochodowego.",
				"Podatki dochodowe są pobierane z miesięcznych dochodów obywateli.\r\n\r\nMożesz ustalić odmienne podatki dla obywateli o różnym stopniu wykształcenia.\r\n\r\nNiskie podatki zachęcają nowych obywateli do osiedlania się w mieście, wspierają też szybszy rozwój budynków mieszkalnych, gdyż obywatele zachowują więcej pieniędzy po opłaceniu wszystkich kosztów.\r\n\r\nWysokie podatki zwiększają dochód miasta, lecz mogą odstraszyć obywateli, którzy nie chcą ponosić tak dużych opłat. Spowalniają również rozwój budynków mieszkalnych, gdyż obywatelom pozostaje mniej środków po opłaceniu wszystkich kosztów.",
				"Podatki są pobierane od gospodarstw domowych i firm.\r\n\r\nPodatki dochodowe zależą od miesięcznych wynagrodzeń. Podatki dla firm zależą od ich miesięcznych przychodów.\r\n\r\nNiskie podatki zachęcają nowych obywateli do osiedlania się w mieście i zwiększają szanse firm na sukces. Przyspieszają też rozwój budynków, ponieważ po opłaceniu wszystkich kosztów zostaje dla nich więcej pieniędzy.\r\n\r\nWysokie podatki oznaczają większy budżet miasta, lecz mogą zniechęcać obywateli i zmniejszać zyski firm. Spowalniają też rozwój budynków, ponieważ po opłaceniu wszystkich kosztów zostaje dla nich mniej pieniędzy.",
			},
			["pt-BR"] = new[]
			{
				"Imposto de renda",
				"Receita do imposto de renda",
				"Receita do imposto de renda.",
				"Taxa do imposto de renda.",
				"O imposto de renda é coletado dos salários mensais dos cidadãos.\r\n\r\nAs taxas de impostos podem ser definidas individualmente com base em cada nível de educação dos cidadãos.\r\n\r\nImpostos baixos encorajam novos cidadãos a morarem na cidade. Impostos mais baixos também ajudam as estruturas residenciais a subir de nível mais rápido, porque sobra mais dinheiro depois do pagamento das despesas de manutenção.\r\n\r\nImpostos mais altos geram mais dinheiro para o tesouro da cidade, mas podem afugentar os cidadãos que não quiserem pagar tão caro. Impostos mais altos também desaceleram a subida de nível de estruturas residenciais, porque há menos dinheiro de sobra para aprimoramentos depois do pagamento das despesas.",
				"Impostos são coletados das residências e empresas.\r\n\r\nO imposto de renda é baseado nos salários mensais. Os impostos das empresas são baseados nos lucros mensais.\r\n\r\nImpostos baixos encorajam novos cidadãos a morarem na cidade e aumentam as chances de sucesso das empresas. Também ajudam as estruturas a subir de nível mais rápido, porque sobra mais dinheiro depois de pagar as despesas.\r\n\r\nImpostos altos geram mais dinheiro para a prefeitura, mas podem afugentar os cidadãos que não quiserem pagar tão caro e reduzem os lucros das empresas. Também desaceleram a subida de nível de estruturas, porque há menos dinheiro de sobra para aprimoramentos depois do pagamento das despesas.",
			},
			["ru-RU"] = new[]
			{
				"Подоходный налог",
				"Доходы от подоходного налога",
				"Доходы от подоходного налога.",
				"Ставка подоходного налога.",
				"Подоходный налог взимается с ежемесячной заработной платы горожан.\r\n\r\nНалоговые ставки могут устанавливаться индивидуально в зависимости от уровня образования каждого горожанина.\r\n\r\nНизкие налоги побуждают горожан переезжать в город, а также помогают жилым зданиям быстрее повышать уровень, поскольку после расходов на содержание остается больше денег.\r\n\r\nБолее высокие налоги приносят больше денег в казну города, но могут оттолкнуть горожан, не желающих столько платить, а также замедляют повышение уровня жилых зданий, поскольку после расходов остается меньше денег на улучшение.",
				"Налоги собираются с домохозяйств и компаний.\r\n\r\nПодоходный налог зависит от ежемесячной заработной платы. Налоги с компаний зависят от ежемесячной прибыли. Низкие налоги побуждают новых горожан переезжать в город и повышают шансы компаний на успех.\r\n\r\nНизкие налоги также помогают зданиям развиваться быстрее, так как после расходов на содержание у здания остается больше денег. Высокие налоги приносят городу больше денег, но могут оттолкнуть горожан и сокращают прибыль компаний.\r\n\r\nВысокие налоги также замедляют повышение уровня зданий, поскольку после расходов на содержание у здания остается меньше денег.",
			},
			["zh-HANS"] = new[]
			{
				"所得税",
				"所得税收入",
				"来自所得税的收入。",
				"所得税税率。",
				"所得税从市民的每月薪资中扣除。\r\n\r\n税率可根据每位市民的教育水平单独设定。\r\n\r\n低税收会鼓励市民搬入城中。此外，低税收还能有助于住宅建筑更快升级，因为在支付完维护费用后会剩下更多的钱。\r\n\r\n高税收可为城市带来更多的钱，但同时也会将那些不愿意支付高昂税费的市民拒之门外。此外，高税收还会减缓住宅建筑的升级，因为在支付完费用后，可用于改善的资金已所剩无几。",
				"税收是向家庭和公司征收所得。\r\n\r\n所得税取决于每月薪资。公司税取决于每月利润。\r\n\r\n低税收会鼓励新的市民搬入城中，并提升公司取得成功的几率。此外，低税收还能有助于建筑更快升级，因为在支付完维护费用后会剩下更多的钱。\r\n\r\n高税收可为城市带来更多的钱，但可能赶走市民，并削减公司的利润。此外，高税收还会减缓建筑的升级速度，因为在支付完费用后，可用的资金已所剩无几。",
			},
			["zh-HANT"] = new[]
			{
				"所得稅",
				"所得稅收入",
				"來自所得稅的收入。",
				"所得稅稅率。",
				"所得稅會從市民的月薪徵收。\r\n\r\n稅率可以依照市民的教育水準分別設定。\r\n\r\n低稅率會吸引市民搬入城市，而由於支付必要開支後剩下的金錢較多，也會加速住宅升級。\r\n\r\n高稅率可增加城市的收入，但會促使不願支付的市民遷出，而由於支付完必要開支後剩下的金錢較少，住宅升級速度也會跟著減緩。",
				"稅收徵收自家庭與公司。\r\n\r\n所得稅會根據月薪徵收，公司稅則是根據每月淨利。\r\n\r\n低稅率會吸引市民搬入城市，並提升公司經營成功的機率。而由於支付必要開支後剩下的金錢較多，也會加速建築升級。\r\n\r\n高稅率可增加城市的收入，但會促使市民遷出，也會減少公司毛利率。而由於支付完必要開支後剩下的金錢較少，建築升級速度也會跟著減緩。",
			},
		};
	}

	/// <summary>Renames the wage-based residential tax in the native economy UI.</summary>
	public class IncomeTaxLocale : IDictionarySource
	{
		private readonly string[] m_Text;

		public IncomeTaxLocale(string localeId)
		{
			if (!ModLocalization.IncomeTaxText.TryGetValue(localeId, out var text))
				text = ModLocalization.IncomeTaxText["en-US"];
			m_Text = text;
		}

		public IEnumerable<KeyValuePair<string, string>> ReadEntries(
			IList<IDictionaryEntryError> errors, Dictionary<string, int> indexCounts)
		{
			return new Dictionary<string, string>
			{
				{ ModLocalization.IncomeTaxTaxationTitleKey, m_Text[0] },
				{ ModLocalization.IncomeTaxAreaTitleKey, m_Text[0] },
				{ ModLocalization.IncomeTaxBudgetItemKey, m_Text[0] },
				{ ModLocalization.IncomeTaxAreaDescriptionKey, m_Text[4] },
				{ ModLocalization.IncomeTaxBudgetDescriptionKey, m_Text[5] },
				{ ModLocalization.IncomeTaxStatisticKey, m_Text[1] },
				{ ModLocalization.IncomeTaxStatisticTitleKey, m_Text[0] },
				{ ModLocalization.IncomeTaxCombinedStatisticTitleKey, m_Text[0] },
				{ ModLocalization.IncomeTaxTooltipDescriptionKey, m_Text[2] },
				{ ModLocalization.IncomeTaxTooltipTitleKey, m_Text[0] },
				{ ModLocalization.IncomeTaxRateDescriptionKey, m_Text[3] },
			};
		}

		public void Unload()
		{
		}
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
			m_Suffix = localeId switch
			{
				"zh-HANS" => "（国有）",
				"zh-HANT" => "（國有）",
				_ => " (State-owned)",
			};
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
			var (name, description) = m_LocaleId switch
			{
				"zh-HANS" => ("国有分红", "国有建筑按分红率上缴城市财政的收入。"),
				"zh-HANT" => ("國有分紅", "國有建築按分紅率上繳城市財政的收入。"),
				_ => ("State-Owned Dividend", "Income paid to the city by state-owned buildings."),
			};
			var id = BudgetUIShared.ItemId;
			entries["EconomyPanel.BUDGET_ITEM[" + id + "]"] = name;
			entries["EconomyPanel.BUDGET_ITEM_DESCRIPTION[" + id + "]"] = description;
			entries["EconomyPanel.BUDGET_SUB_ITEM[" + id + "]"] = name;
			// City-statistics panel: the synthetic "国有分红" tree item and chart legend.
			entries["Statistics.STATISTIC[" + id + "]"] = name;
			entries["StatisticsPanel.STAT_TITLE[" + id + "]"] = name;

			// Title / confirm-action copy for the native one-way conversion dialog. The
			// message body is built in C# (ConvertToStateOwnedSection.FormatMoney) so it can
			// bake in the game's current currency symbol; the dialog renders it as plain text.
			var (title, confirm) = m_LocaleId switch
			{
				"zh-HANS" => ("转为国有", "确认转为国有"),
				"zh-HANT" => ("轉為國有", "確認轉為國有"),
				_ => ("Convert to State-Owned", "Confirm Conversion"),
			};
			entries["WesternDevelopment.CONVERT_CONFIRM[TITLE]"] = title;
			entries["WesternDevelopment.CONVERT_CONFIRM[Confirm]"] = confirm;
		}
		private void AddEntries(Dictionary<string, string> entries, IReadOnlyDictionary<string, string> clones)
		{
			foreach (var pair in clones)
			{
				var originalKey = "Assets.NAME[" + pair.Value + "]";
				var name = m_Manager.activeDictionary.TryGetValue(originalKey, out var original)
					? original
					: pair.Value;
				entries["Assets.NAME[" + pair.Key + "]"] = name + m_Suffix;

				// The state-owned variant should show the original building's description as-is
				// (no suffix) - copy the source prefab's DESCRIPTION entry under the clone's key.
				var originalDescriptionKey = "Assets.DESCRIPTION[" + pair.Value + "]";
				if (m_Manager.activeDictionary.TryGetValue(originalDescriptionKey, out var description))
					entries["Assets.DESCRIPTION[" + pair.Key + "]"] = description;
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

				{ m_Setting.GetOptionLabelLocaleID(nameof(Setting.LogLevel)), "Log level" },
				{ m_Setting.GetOptionDescLocaleID(nameof(Setting.LogLevel)), "Diagnostic logging detail. Errors only = errors/warnings; Errors + Briefings = one-shot events + per-month dividend summary; Errors + Details = also every recurring dividend settlement." },
				{ m_Setting.GetEnumValueLocaleID(ModLogLevel.None), "Errors only" },
				{ m_Setting.GetEnumValueLocaleID(ModLogLevel.Summary), "Errors + Briefings" },
				{ m_Setting.GetEnumValueLocaleID(ModLogLevel.Verbose), "Errors + Details" },

				{ m_Setting.GetOptionLabelLocaleID(nameof(Setting.SignatureDividendRate)), "Signature building default dividend" },
				{ m_Setting.GetOptionDescLocaleID(nameof(Setting.SignatureDividendRate)), "Default share of monthly profit paid by newly built state-owned signature buildings. Existing buildings keep their own rate." },
				{ m_Setting.GetOptionLabelLocaleID(nameof(Setting.IndustryDividendRate)), "Industry building default dividend" },
				{ m_Setting.GetOptionDescLocaleID(nameof(Setting.IndustryDividendRate)), "Default share of monthly profit paid by newly built state-owned specialised-industry buildings. Existing buildings keep their own rate." },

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
				{ m_Setting.GetOptionLabelLocaleID(nameof(Setting.LogLevel)), "日志级别" },
				{ m_Setting.GetOptionDescLocaleID(nameof(Setting.LogLevel)), "诊断日志详细程度。仅错误=错误/警告；错误+简报=一次性事件+分红每月总结；错误+详情=额外记录分红每次结算。" },
				{ m_Setting.GetEnumValueLocaleID(ModLogLevel.None), "仅错误" },
				{ m_Setting.GetEnumValueLocaleID(ModLogLevel.Summary), "错误 + 简报" },
				{ m_Setting.GetEnumValueLocaleID(ModLogLevel.Verbose), "错误 + 详情" },

				{ m_Setting.GetOptionLabelLocaleID(nameof(Setting.SignatureDividendRate)), "地标建筑默认分红率" },
				{ m_Setting.GetOptionDescLocaleID(nameof(Setting.SignatureDividendRate)), "新建国有地标建筑每月利润上缴的默认比例。已有建筑保留各自的分红率。" },
				{ m_Setting.GetOptionLabelLocaleID(nameof(Setting.IndustryDividendRate)), "产业建筑默认分红率" },
				{ m_Setting.GetOptionDescLocaleID(nameof(Setting.IndustryDividendRate)), "新建国有专业化产业建筑每月利润上缴的默认比例。已有建筑保留各自的分红率。" },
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
				{ m_Setting.GetOptionLabelLocaleID(nameof(Setting.LogLevel)), "日誌級別" },
				{ m_Setting.GetOptionDescLocaleID(nameof(Setting.LogLevel)), "診斷日誌詳細程度。僅錯誤=錯誤/警告；錯誤+簡報=一次性事件+分紅每月總結；錯誤+詳情=額外記錄分紅每次結算。" },
				{ m_Setting.GetEnumValueLocaleID(ModLogLevel.None), "僅錯誤" },
				{ m_Setting.GetEnumValueLocaleID(ModLogLevel.Summary), "錯誤 + 簡報" },
				{ m_Setting.GetEnumValueLocaleID(ModLogLevel.Verbose), "錯誤 + 詳情" },

				{ m_Setting.GetOptionLabelLocaleID(nameof(Setting.SignatureDividendRate)), "地標建築預設分紅率" },
				{ m_Setting.GetOptionDescLocaleID(nameof(Setting.SignatureDividendRate)), "新建國有地標建築每月利潤上繳的預設比例。已有建築保留各自的分紅率。" },
				{ m_Setting.GetOptionLabelLocaleID(nameof(Setting.IndustryDividendRate)), "產業建築預設分紅率" },
				{ m_Setting.GetOptionDescLocaleID(nameof(Setting.IndustryDividendRate)), "新建國有專業化產業建築每月利潤上繳的預設比例。已有建築保留各自的分紅率。" },
			};
		}

		public void Unload()
		{
		}
	}
}

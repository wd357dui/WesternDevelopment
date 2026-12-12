import { bindTrigger, bindTriggerWithArgs, bindValue, useValue } from "cs2/api";
import { ModuleRegistry } from "cs2/modding";
import {
    Children,
    cloneElement,
    ComponentType,
    isValidElement,
    ReactElement,
    ReactNode,
    useCallback,
    useEffect,
    useRef,
    useState,
} from "react";
import { Icon } from "cs2/ui";
import { LocalizedNumber, signStyle } from "mods/native-ui";
import { Translate, useT } from "mods/l10n";
import styles from "mods/state-owned-panel.module.scss";

// Native green money icon used elsewhere in the economy UI (pre-colored, no tint needed).
const kMoneyIcon = "Media/Game/Icons/Money.svg";

const kSelectedInfoSectionsPath =
    "game-ui/game/components/selected-info-panel/selected-info-sections/selected-info-sections.tsx";
const kInfoSectionFoldoutPath =
    "game-ui/game/components/selected-info-panel/shared-components/info-section/info-section-foldout.tsx";
const kInfoRowPath =
    "game-ui/game/components/selected-info-panel/shared-components/info-row/info-row.tsx";
const kSliderPath = "game-ui/common/input/slider/slider.tsx";

// The info panel dispatches sections by __Type, which InfoSectionBase writes as
// GetType().FullName. Registering this key makes our C# StateOwnedInfoSection render.
const kStateOwnedSectionType = "WesternDevelopment.StateOwnedInfoSection";
const kConvertSectionType = "WesternDevelopment.ConvertToStateOwnedSection";

// Native company section: it renders CompanySection.BankBalance without a sign class,
// so wrap the native element tree and color only that row when it is negative.
const kCompanySectionType = "Game.UI.InGame.CompanySection";
// Fallback only; the game's negative class resolves to --highlightWarningLightRed
// (#df5f7f in the default theme) and --negativeColor in the legacy interface.
const kNegativeMoneyColor = "var(--highlightWarningLightRed)";

const selectedRate$ = bindValue<number>("StateOwned", "selectedRate", -1);
const selectedMaxRate$ = bindValue<number>("StateOwned", "selectedMaxRate", 100);
const selectedCompanyThisMonthProfit$ = bindValue<number>("StateOwned", "selectedCompanyThisMonthProfit", 0);
const selectedCompanyLastMonthProfit$ = bindValue<number>("StateOwned", "selectedCompanyLastMonthProfit", 0);
const selectedIsStateOwned$ = bindValue<boolean>("StateOwned", "selectedIsStateOwned", false);
const selectedCompanyTopUp$ = bindValue<number>("StateOwned", "selectedCompanyTopUp", 0);
const setSelectedRate = bindTriggerWithArgs<[number]>("StateOwned", "setSelectedRate");
const injectCapital = bindTriggerWithArgs<[number]>("StateOwned", "injectCapital");
const convertSelectedToStateOwned = bindTrigger("ConvertToStateOwnedSection", "convertSelectedToStateOwned");

const NativeMoneyValue = ({
    value,
    unit,
    signed,
}: {
    value: number;
    unit: string;
    signed?: boolean;
}) => {
    const NumberComponent = LocalizedNumber;
    if (!NumberComponent)
        return <span>{value}</span>;
    const className = signStyle ? signStyle(value) : undefined;
    return (
        <span className={className}>
            <NumberComponent value={value} unit={unit} signed={signed === true && value !== 0} />
        </span>
    );
};

/**
 * Manual capital injection foldout: the player pays from the city treasury to keep a
 * state-owned tenant solvent so dividends can resume. Free-form amount plus step buttons
 * whose magnitude scales with Ctrl / Shift modifiers. Injected below the native
 * "账户余额" row, inside the company section.
 */
const CapitalInjectionPanel = ({
    InfoSectionFoldout,
    InfoRow,
}: {
    InfoSectionFoldout: ComponentType<any>;
    InfoRow: ComponentType<any>;
}) => {
    const t = useT();
    const topUp = useValue(selectedCompanyTopUp$);
    const [amount, setAmount] = useState("100");

    const step = (event: { ctrlKey: boolean; shiftKey: boolean }) =>
        event.ctrlKey && event.shiftKey ? 100000 :
        event.shiftKey ? 10000 :
        event.ctrlKey ? 1000 : 100;

    const nudge = (direction: number, event: { ctrlKey: boolean; shiftKey: boolean }) => {
        const current = Number(amount) || 0;
        const next = Math.max(0, current + direction * step(event));
        setAmount(String(next));
    };

    const doInject = () => {
        const value = Math.floor(Number(amount));
        if (Number.isFinite(value) && value > 0)
            injectCapital(value);
    };

    const tooltip = t("UI[InjectTooltip]");

    return (
        <InfoSectionFoldout
            initialExpanded={false}
            tooltip={tooltip}
            header={
                <InfoRow
                    uppercase
                    icon={kMoneyIcon}
                    left={t("UI[InjectTitle]")}
                    right={t("UI[InjectSubtitle]")}
                />
            }
        >
            <div className={styles.injectRow}>
                <button type="button" className={styles.toolButton}
                    title={t("UI[InjectMinus]")}
                    onClick={(e) => nudge(-1, e)}>−</button>
                <input type="number" min={0} step={1} value={amount}
                    className={styles.injectInput}
                    onChange={(e) => setAmount(e.target.value)} />
                <button type="button" className={styles.toolButton}
                    title={t("UI[InjectPlus]")}
                    onClick={(e) => nudge(1, e)}>+</button>
                <button type="button" className={styles.toolButton}
                    title={t("UI[InjectTopUpTip]", { TOPUP: topUp })}
                    onClick={() => setAmount(String(topUp))}>{t("UI[InjectTopUp]")}</button>
                <button type="button" className={styles.toolButton}
                    title={t("UI[InjectApplyTip]")}
                    disabled={!(Number(amount) > 0)}
                    onClick={doInject}>{t("UI[InjectApply]")}</button>
            </div>
        </InfoSectionFoldout>
    );
};

const containsMoneyValue = (node: ReactNode, value: number, unit: string): boolean => {
    if (Array.isArray(node))
        return node.some((child) => containsMoneyValue(child, value, unit));
    if (!isValidElement(node))
        return false;
    const props: any = node.props;
    if (props?.value === value && props?.unit === unit)
        return true;
    if (props?.children != null && typeof props.children !== "function")
        return Children.toArray(props.children)
            .some((child) => containsMoneyValue(child, value, unit));
    return false;
};

const transformCompanySection = (
    node: ReactNode,
    sectionProps: any,
    thisMonthProfit: number,
    lastMonthProfit: number,
    InfoRow: ComponentType<any>,
    InfoSectionFoldout: ComponentType<any>,
    showInjection: boolean,
    t: Translate,
): ReactNode => {
    if (Array.isArray(node))
        return node.map((child) =>
            transformCompanySection(child, sectionProps, thisMonthProfit, lastMonthProfit, InfoRow, InfoSectionFoldout, showInjection, t));
    if (!isValidElement(node))
        return node;

    const props: any = node.props;
    const balance = sectionProps?.BankBalance;
    const profit = sectionProps?.Profit;

    // Native "Profit" row: it is the current monthly projection, not realized profit.
    if (props?.uppercase && !props.subRow && typeof profit === "number" &&
        isValidElement(props.right) && containsMoneyValue(props.right, profit, "moneyPerMonth")) {
        const profitRow = cloneElement(node as ReactElement<any>, {
            left: t("UI[NativeProfit]"),
            tooltip: t("UI[NativeProfitTip]"),
        });
        return (
            <>
                {profitRow}
                <InfoRow
                    key="wd-this-month-profit"
                    subRow
                    disableFocus
                    left={t("UI[CashFlowThisMonth]")}
                    right={<NativeMoneyValue value={thisMonthProfit} unit="money" signed />}
                    tooltip={t("UI[CashFlowThisMonthTip]")}
                />
                <InfoRow
                    key="wd-last-month-profit"
                    subRow
                    disableFocus
                    left={t("UI[CashFlowLastMonth]")}
                    right={<NativeMoneyValue value={lastMonthProfit} unit="money" signed />}
                    tooltip={t("UI[CashFlowLastMonthTip]")}
                />
            </>
        );
    }

    // BankBalance row: native leaves it white even when negative.
    if (props?.subRow && !props.subRowDimmed && typeof balance === "number" &&
        isValidElement(props.right) && containsMoneyValue(props.right, balance, "money")) {
        const negativeClass = balance < 0 && signStyle ? signStyle(balance) : undefined;
        const negativeStyle = balance < 0 && !negativeClass
            ? { color: kNegativeMoneyColor }
            : undefined;
        const balanceRow = cloneElement(node as ReactElement<any>, {
            right: (
                <span className={negativeClass} style={negativeStyle}>
                    {props.right}
                </span>
            ),
        });
        if (!showInjection || InfoSectionFoldout == null)
            return balanceRow;
        return (
            <>
                {balanceRow}
                <CapitalInjectionPanel
                    InfoSectionFoldout={InfoSectionFoldout}
                    InfoRow={InfoRow}
                />
            </>
        );
    }

    if (props?.children != null && typeof props.children !== "function") {
        return cloneElement(
            node as ReactElement<any>,
            undefined,
            Children.map(props.children, (child) =>
                transformCompanySection(child, sectionProps, thisMonthProfit, lastMonthProfit, InfoRow, InfoSectionFoldout, showInjection, t)),
        );
    }

    return node;
};

type SectionProps = {
    rate?: number;
    profit?: number;
    paidThisMonth?: number;
    lastMonthPaid?: number;
};

/**
 * Renders inside the vanilla selected-info panel. The vanilla panel looks up the
 * component map by section type at render time, so mutating the exported map is enough.
 *
 * Everything here uses the game's own selected-info widgets (InfoSectionFoldout,
 * InfoRow, Slider) instead of the editor slider, so the section inherits native
 * spacing, separators, focus handling and theme.
 */
export const registerStateOwnedSection = (registry: ModuleRegistry) => {
    const components = registry.get(kSelectedInfoSectionsPath, "selectedInfoSectionComponents");
    const InfoSectionFoldout: ComponentType<any> = registry.get(kInfoSectionFoldoutPath, "InfoSectionFoldout");
    const InfoRow: ComponentType<any> = registry.get(kInfoRowPath, "InfoRow");
    const Slider: ComponentType<any> = registry.get(kSliderPath, "Slider");
    const intTransformer: (value: number, start: number, end: number) => number =
        registry.get(kSliderPath, "intTransformer");

    // A game update can rename one of these modules/paths. The section type must still be
    // registered regardless (an unregistered C# __Type renders a red "Unknown element type").
    // Do NOT test `typeof === "function"`: native components such as Slider are forwardRef
    // objects (typeof "object"), and intTransformer is a function — so only check presence.
    const widgetsReady =
        InfoSectionFoldout != null &&
        InfoRow != null &&
        Slider != null &&
        intTransformer != null;
    if (!widgetsReady)
        console.error("[WesternDevelopmentUI] native selected-info widgets unavailable; section renders empty");

    const StateOwnedSection = (props: SectionProps) => {
        const t = useT();
        const rate = useValue(selectedRate$);
        const maxRate = useValue(selectedMaxRate$);

        // Keep a local value while dragging so the thumb follows the pointer without
        // waiting for the C# round trip; commit only when the integer value changes.
        const [localRate, setLocalRate] = useState(rate);
        const committedRate = useRef(rate);
        const dragging = useRef(false);

        useEffect(() => {
            // Do not let a lagging C# round trip pull the thumb back while dragging.
            if (dragging.current)
                return;
            setLocalRate(rate);
            committedRate.current = rate;
        }, [rate]);

        const handleChange = useCallback((value: number) => {
            const next = Math.round(value);
            setLocalRate(next);
            if (next !== committedRate.current) {
                committedRate.current = next;
                setSelectedRate(next);
            }
        }, []);

        if (!widgetsReady || rate < 0)
            return null;

        const ceiling = maxRate > 0 ? maxRate : 100;
        const profit = props.profit ?? 0;
        const expectedMonthlyDividend = rate > 0 && profit > 0
            ? Math.round(profit * rate / 100)
            : 0;

        return (
            <InfoSectionFoldout
                initialExpanded={true}
                tooltip={t("UI[SectionTooltip]")}
                header={
                    <InfoRow
                        uppercase
                        icon={kMoneyIcon}
                        left={t("UI[SectionTitle]")}
                        right={t("UI[SectionHeader]", { RATE: rate, LIMIT: ceiling })}
                    />
                }
            >
                <div style={{ padding: "5rem 10rem 16rem 10rem" }}>
                    <Slider
                        value={localRate}
                        start={0}
                        end={ceiling}
                        gamepadStep={1}
                        valueTransformer={intTransformer}
                        onChange={handleChange}
                        onDragStart={() => { dragging.current = true; }}
                        onDragEnd={() => { dragging.current = false; }}
                    />
                </div>
                <InfoRow
                    left={t("UI[Expected]")}
                    right={<NativeMoneyValue value={expectedMonthlyDividend} unit="moneyPerMonth" />}
                    tooltip={t("UI[SectionExpectedTip]")}
                />
                <InfoRow
                    left={t("UI[PaidThisMonth]")}
                    right={<NativeMoneyValue value={props.paidThisMonth ?? 0} unit="money" signed />}
                    tooltip={t("UI[SectionPaidTip]")}
                />
                <InfoRow
                    left={t("UI[LastMonthPaid]")}
                    right={<NativeMoneyValue value={props.lastMonthPaid ?? 0} unit="money" signed />}
                    tooltip={t("UI[SectionPaidLastTip]")}
                />
            </InfoSectionFoldout>
        );
    };

    // Offered only for placed signature / specialised-industry buildings that are not yet
    // state-owned. The button only carries the label; the cash icon and fee sit to its right.
    // The confirmation prompt is the game's native dialog, raised from C# on trigger.
    const ConvertSection = (props: { cost?: number; breakdown?: string }) => {
        const t = useT();
        if (!widgetsReady)
            return null;
        const cost = props.cost ?? 0;
        const breakdown = props.breakdown ?? "";
        return (
            <div className={styles.convertBlock}>
                <div className={styles.injectRow}>
                    <button type="button" className={styles.toolButton}
                        title={t("UI[ConvertTip]")}
                        onClick={() => convertSelectedToStateOwned()}>{t("UI[Convert]")}</button>
                    <Icon src={kMoneyIcon} className={styles.buttonIcon} />
                    <NativeMoneyValue value={cost} unit="money" />
                </div>
                {/* Price derivation from C# (footprint × unit price, capacity, original cost). */}
                {breakdown ? (
                    <div className={styles.convertNote}>{t("UI[PriceNote]", { BREAKDOWN: breakdown })}</div>
                ) : null}
            </div>
        );
    };

    if (components == null) {
        console.error("[WesternDevelopmentUI] selected info section map not found");
        return;
    }

    // Color the native company panel's account balance red when negative, without
    // reimplementing the whole company section.
    const nativeCompanySection = components[kCompanySectionType];
    const marker = "__westernDevelopmentBankBalanceColor";
    if (typeof nativeCompanySection === "function" && !(nativeCompanySection as any)[marker]) {
        let reportedMismatch = false;
        const ColoredCompanySection = (props: any) => {
            const t = useT();
            const thisMonthProfit = useValue(selectedCompanyThisMonthProfit$);
            const lastMonthProfit = useValue(selectedCompanyLastMonthProfit$);
            const showInjection = useValue(selectedIsStateOwned$);
            let tree: ReactNode;
            try {
                tree = nativeCompanySection(props);
            } catch (error) {
                // Native section threw (game update?). Render nothing instead of
                // taking down the whole selected-info panel.
                if (!reportedMismatch) {
                    reportedMismatch = true;
                    console.error("[WesternDevelopmentUI] native CompanySection failed", error);
                }
                return null;
            }
            const transformed = transformCompanySection(
                tree,
                props,
                thisMonthProfit,
                lastMonthProfit,
                InfoRow,
                InfoSectionFoldout,
                showInjection,
                t,
            );
            // If neither injection point matched, the native tree changed shape. Warn once
            // so the incompatibility is visible rather than silently losing the rows/color.
            if (!reportedMismatch && transformed === tree) {
                reportedMismatch = true;
                console.warn(
                    "[WesternDevelopmentUI] CompanySection structure changed; profit/balance injection skipped",
                );
            }
            return transformed;
        };
        (ColoredCompanySection as any)[marker] = true;
        components[kCompanySectionType] = ColoredCompanySection;
    }

    components[kStateOwnedSectionType] = StateOwnedSection;
    components[kConvertSectionType] = ConvertSection;
    console.log("[WesternDevelopmentUI] registered state-owned / convert info sections");
};

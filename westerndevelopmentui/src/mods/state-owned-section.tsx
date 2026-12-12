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

    const tooltip =
        "从城市财政注资给该公司，补足现金后立即恢复分红能力。金额自由输入；加减按钮按住 Ctrl ×1000 / Shift ×10000 / Ctrl+Shift ×100000。「补足至可分红」自动填入准备金加 1000 的缓冲额，可再修改。";

    return (
        <InfoSectionFoldout
            initialExpanded={false}
            tooltip={tooltip}
            header={
                <InfoRow
                    uppercase
                    icon={kMoneyIcon}
                    left="注资"
                    right="从城市财政补充公司现金"
                />
            }
        >
            <div className={styles.injectRow}>
                <button type="button" className={styles.toolButton}
                    title="减少 100（Ctrl ×1000 / Shift ×10000 / Ctrl+Shift ×100000）"
                    onClick={(e) => nudge(-1, e)}>−</button>
                <input type="number" min={0} step={1} value={amount}
                    className={styles.injectInput}
                    onChange={(e) => setAmount(e.target.value)} />
                <button type="button" className={styles.toolButton}
                    title="增加 100（Ctrl ×1000 / Shift ×10000 / Ctrl+Shift ×100000）"
                    onClick={(e) => nudge(1, e)}>+</button>
                <button type="button" className={styles.toolButton}
                    title={`补足到准备金 + 1000（建议 ${topUp}）`}
                    onClick={() => setAmount(String(topUp))}>补足至可分红</button>
                <button type="button" className={styles.toolButton}
                    title="确认注资"
                    disabled={!(Number(amount) > 0)}
                    onClick={doInject}>注资</button>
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
): ReactNode => {
    if (Array.isArray(node))
        return node.map((child) =>
            transformCompanySection(child, sectionProps, thisMonthProfit, lastMonthProfit, InfoRow, InfoSectionFoldout, showInjection));
    if (!isValidElement(node))
        return node;

    const props: any = node.props;
    const balance = sectionProps?.BankBalance;
    const profit = sectionProps?.Profit;

    // Native "Profit" row: it is the current monthly projection, not realized profit.
    if (props?.uppercase && !props.subRow && typeof profit === "number" &&
        isValidElement(props.right) && containsMoneyValue(props.right, profit, "moneyPerMonth")) {
        const profitRow = cloneElement(node as ReactElement<any>, {
            left: "预计盈利",
            tooltip: "按当前产能、效率和市场价格估算的每月利润",
        });
        return (
            <>
                {profitRow}
                <InfoRow
                    key="wd-this-month-profit"
                    subRow
                    disableFocus
                    left="本月现金流水"
                    right={<NativeMoneyValue value={thisMonthProfit} unit="money" signed />}
                    tooltip="本月至今的经营性现金流水（已加回国有分红、剔除玩家注资；不含库存按市价重估）。公司入驻前不计入。"
                />
                <InfoRow
                    key="wd-last-month-profit"
                    subRow
                    disableFocus
                    left="上月现金流水"
                    right={<NativeMoneyValue value={lastMonthProfit} unit="money" signed />}
                    tooltip="上月公司的经营性现金流水（已加回国有分红、剔除玩家注资）。入驻首月无上月数据。"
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
                transformCompanySection(child, sectionProps, thisMonthProfit, lastMonthProfit, InfoRow, InfoSectionFoldout, showInjection)),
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
                tooltip="国有建筑每月按分红率将公司利润上缴城市。"
                header={
                    <InfoRow
                        uppercase
                        icon={kMoneyIcon}
                        left="国有分红"
                        right={`${rate}% / 上限 ${ceiling}%`}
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
                    left="预计分红"
                    right={<NativeMoneyValue value={expectedMonthlyDividend} unit="moneyPerMonth" />}
                    tooltip="该建筑本月预计上缴的分红。金额会随公司经营状况变化。"
                />
                <InfoRow
                    left="本月实际分红"
                    right={<NativeMoneyValue value={props.paidThisMonth ?? 0} unit="money" signed />}
                    tooltip="本月从该建筑实际收到的分红。"
                />
                <InfoRow
                    left="上月实际分红"
                    right={<NativeMoneyValue value={props.lastMonthPaid ?? 0} unit="money" signed />}
                    tooltip="上月从该建筑实际收到的分红。"
                />
            </InfoSectionFoldout>
        );
    };

    // Offered only for placed signature / specialised-industry buildings that are not yet
    // state-owned. The button only carries the label; the cash icon and fee sit to its right.
    // The confirmation prompt is the game's native dialog, raised from C# on trigger.
    const ConvertSection = (props: { cost?: number; breakdown?: string }) => {
        if (!widgetsReady)
            return null;
        const cost = props.cost ?? 0;
        const breakdown = props.breakdown ?? "";
        return (
            <div className={styles.convertBlock}>
                <div className={styles.injectRow}>
                    <button type="button" className={styles.toolButton}
                        title="把这座建筑转为国有，公司利润按分红率上缴城市（单向，不可转回）"
                        onClick={() => convertSelectedToStateOwned()}>转为国有</button>
                    <Icon src={kMoneyIcon} className={styles.buttonIcon} />
                    <NativeMoneyValue value={cost} unit="money" />
                </div>
                {/* Price derivation from C# (footprint × unit price, capacity, original cost). */}
                {breakdown ? <div className={styles.convertNote}>定价：{breakdown}</div> : null}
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

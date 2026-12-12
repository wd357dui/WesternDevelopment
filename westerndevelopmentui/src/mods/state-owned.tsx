import { bindTriggerWithArgs, bindValue, useValue, useValueOnChange } from "cs2/api";
import { camera, game, selectedInfo } from "cs2/bindings";
import { Button, FloatingButton, Panel, PanelSection, PanelSectionRow, Portal, Scrollable, Tooltip } from "cs2/ui";
import { useCallback, useEffect, useMemo, useRef, useState } from "react";
import styles from "mods/state-owned-panel.module.scss";
import {
    DescriptionTooltip,
    LocalizedNumber,
    Slider,
    intTransformer,
    signStyle,
} from "mods/native-ui";
import { useT } from "mods/l10n";

// Values are exposed by StateOwnedUISystem (C#) under the "StateOwned" group.
const cash$ = bindValue<number>("StateOwned", "cash", 0);
const paidThisMonth$ = bindValue<number>("StateOwned", "paidThisMonth", 0);
const lastMonthPaid$ = bindValue<number>("StateOwned", "lastMonthPaid", 0);
const totalPaid$ = bindValue<number>("StateOwned", "totalPaid", 0);
const expectedDividend$ = bindValue<number>("StateOwned", "expectedDividend", 0);
const buildings$ = bindValue<number>("StateOwned", "buildings", 0);

/** One row of the management list, written by StateOwnedUISystem. */
type BuildingRow = {
    entityIndex: number;
    entityVersion: number;
    name: string;
    rate: number;
    ceiling: number;
    expected: number;
    paidThisMonth: number;
    lastMonthPaid: number;
    signature: number;
    companyProfit: number;
    companyCash: number;
    companyCount: number;
};

const buildingRows$ = bindValue<BuildingRow[]>("StateOwned", "buildingRows", []);
const setBuildingRate = bindTriggerWithArgs<[number, number, number]>("StateOwned", "setBuildingRate");
const setAllBuildingRates = bindTriggerWithArgs<[number]>("StateOwned", "setAllBuildingRates");

// Mod-authored glyph, deployed next to the assembly and served by the "western-dev" host.
const kEntryIcon = "coui://western-dev/images/west-dev.svg";

// Shared theme for compact panel buttons (sort, batch, row actions).
const kToolButtonTheme = { button: styles.toolButton };

const formatMoney = (value: number) =>
    String(value).replace(/\B(?=(\d{3})+(?!\d))/g, ",");

/**
 * Native money formatting: `Fc` adds the currency icon and signed value; `signStyle`
 * adds the same green/red classes used by the economy panel. Zero stays neutral.
 */
const MoneyValue = ({
    value,
    unit = "money",
    signed,
}: {
    value: number;
    unit?: string;
    signed?: boolean;
}) => {
    const NumberComponent = LocalizedNumber;
    if (!NumberComponent)
        return <span>{formatMoney(value)}</span>;

    const className = signStyle ? signStyle(value) : undefined;
    return (
        <span className={className}>
            <NumberComponent value={value} unit={unit} signed={signed ?? value !== 0} />
        </span>
    );
};

const rowKey = (row: BuildingRow) => `${row.entityIndex}:${row.entityVersion}`;

/**
 * Bank balance formatting: the localisation supplies the currency icon, but unlike
 * `MoneyValue` the value is signed only when negative (matching the company panel).
 */
const BalanceValue = ({ value }: { value: number }) => {
    const NumberComponent = LocalizedNumber;
    if (!NumberComponent)
        return <span>{formatMoney(value)}</span>;

    const className = value < 0 && signStyle ? signStyle(value) : undefined;
    return (
        <span className={className}>
            <NumberComponent value={value} unit="money" signed={false} />
        </span>
    );
};

const compareName = (a: string, b: string) => (a < b ? -1 : a > b ? 1 : 0);

type SortKey = "expected" | "name";

const sortRows = (rows: BuildingRow[], key: SortKey) => {
    const copy = [...rows];
    copy.sort((a, b) =>
        key === "name"
            ? compareName(a.name, b.name)
            : (b.expected - a.expected) || compareName(a.name, b.name));
    return copy;
};

/**
 * Rate slider for one building. Keeps a local value while dragging so the thumb follows
 * the pointer without waiting for the C# round trip; commits when the integer changes.
 */
const BuildingRateControl = ({ row }: { row: BuildingRow }) => {
    const t = useT();
    const ceiling = Math.max(0, Math.min(100, row.ceiling));
    const rate = Math.max(0, Math.min(row.rate, ceiling));

    const [localRate, setLocalRate] = useState(rate);
    const committedRate = useRef(rate);
    const dragging = useRef(false);

    useEffect(() => {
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
            setBuildingRate(row.entityIndex, row.entityVersion, next);
        }
    }, [row.entityIndex, row.entityVersion]);

    const SliderComponent = Slider;
    if (!SliderComponent || !intTransformer)
        return null;
    if (ceiling <= 0)
        return <div className={styles.detailNote}>{t("UI[RateCeilingZero]")}</div>;

    return (
        <div className={styles.sliderWrap}>
            <div className={styles.sliderLabel}>{t("UI[RateCeiling]", { LIMIT: ceiling })}</div>
            <SliderComponent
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
    );
};

const BuildingRowView = ({
    row,
    expanded,
    onToggle,
    onLocate,
    onSetRate,
}: {
    row: BuildingRow;
    expanded: boolean;
    onToggle: () => void;
    onLocate: () => void;
    onSetRate: (rate: number) => void;
}) => {
    const t = useT();
    const active = row.rate > 0;
    const ceiling = Math.max(0, Math.min(100, row.ceiling));

    return (
        <div className={styles.rowWrap}>
            <Button
                as="div"
                theme={{ button: styles.rowButton }}
                className={styles.rowButton}
                onSelect={onToggle}
            >
                <div className={styles.rowTop}>
                    <span className={styles.rowName}>{row.name}</span>
                    <span className={active ? styles.rateActive : styles.ratePaused}>
                        {active ? `${row.rate}%` : t("UI[Stopped]")}
                    </span>
                </div>
                <div className={styles.rowBottom}>
                    <span className={styles.metric}>
                        {t("UI[ShortExpected]")} <MoneyValue value={row.expected} unit="moneyPerMonth" signed={false} />
                    </span>
                    <span className={styles.metric}>
                        {t("UI[ShortThisMonth]")} <MoneyValue value={row.paidThisMonth} unit="money" />
                    </span>
                    <span className={styles.metric}>
                        {t("UI[ShortLastMonth]")} <MoneyValue value={row.lastMonthPaid} unit="money" />
                    </span>
                </div>
            </Button>
            {expanded && (
                <div className={styles.detail}>
                    <BuildingRateControl row={row} />
                    {row.companyCount > 0 ? (
                        <>
                            <div className={styles.detailRow}>
                                <span className={styles.detailLabel}>{t("UI[Profit]")}</span>
                                <MoneyValue value={row.companyProfit} unit="moneyPerMonth" />
                            </div>
                            <div className={styles.detailRow}>
                                <span className={styles.detailLabel}>{t("UI[CashBalance]")}</span>
                                <BalanceValue value={row.companyCash} />
                            </div>
                        </>
                    ) : (
                        <div className={styles.detailNote}>{t("UI[NoTenant]")}</div>
                    )}
                    <div className={styles.detailRow}>
                        <span className={styles.detailLabel}>{t("UI[PaidThisMonth]")}</span>
                        <MoneyValue value={row.paidThisMonth} unit="money" />
                    </div>
                    <div className={styles.detailRow}>
                        <span className={styles.detailLabel}>{t("UI[LastMonthPaid]")}</span>
                        <MoneyValue value={row.lastMonthPaid} unit="money" />
                    </div>
                    <div className={styles.detailActions}>
                        <Button theme={kToolButtonTheme} onSelect={onLocate}>{t("UI[Locate]")}</Button>
                        <Button
                            theme={kToolButtonTheme}
                            onSelect={() => onSetRate(active ? 0 : ceiling)}
                        >
                            {active ? t("UI[Stop]") : t("UI[Resume]")}
                        </Button>
                    </div>
                </div>
            )}
        </div>
    );
};

/**
 * The building list is mounted only while the panel is open, so its C# binding is only
 * subscribed (and its rows only collected) when the player is actually looking at it.
 */
const StateOwnedBuildingList = () => {
    const t = useT();
    const rows = useValue(buildingRows$);
    const [sortKey, setSortKey] = useState<SortKey>("name");
    // Several rows can stay expanded at once; fold state is per building key.
    const [expandedKeys, setExpandedKeys] = useState<Set<string>>(() => new Set());

    const toggleExpanded = useCallback((key: string) => {
        setExpandedKeys((previous) => {
            const next = new Set(previous);
            if (next.has(key))
                next.delete(key);
            else
                next.add(key);
            return next;
        });
    }, []);
    // null so the first render always builds the initial order with the current sort key.
    const sortKeyRef = useRef<SortKey | null>(null);
    const orderRef = useRef<string[]>([]);

    // Keep row order stable while values update (e.g. during a rate drag); only re-sort
    // when the player changes the sort key. New buildings are appended.
    const orderedRows = useMemo(() => {
        const byKey = new Map<string, BuildingRow>();
        for (const row of rows)
            byKey.set(rowKey(row), row);

        if (sortKeyRef.current !== sortKey) {
            sortKeyRef.current = sortKey;
            orderRef.current = sortRows(rows, sortKey).map(rowKey);
        }
        const order = orderRef.current.filter((key) => byKey.has(key));
        if (order.length !== byKey.size) {
            const known = new Set(order);
            for (const row of rows) {
                const key = rowKey(row);
                if (!known.has(key)) {
                    order.push(key);
                    known.add(key);
                }
            }
        }
        orderRef.current = order;
        return order.map((key) => byKey.get(key)!).filter(Boolean);
    }, [rows, sortKey]);

    const locate = useCallback((row: BuildingRow) => {
        const entity = { index: row.entityIndex, version: row.entityVersion };
        camera.focusEntity(entity);
        selectedInfo.selectEntity(entity);
    }, []);

    return (
        <>
            <div className={styles.toolbar}>
                <div className={styles.toolGroup}>
                    <Button
                        theme={kToolButtonTheme}
                        selected={sortKey === "name"}
                        onSelect={() => setSortKey("name")}
                    >
                        {t("UI[SortName]")}
                    </Button>
                    <Button
                        theme={kToolButtonTheme}
                        selected={sortKey === "expected"}
                        onSelect={() => setSortKey("expected")}
                    >
                        {t("UI[SortExpected]")}
                    </Button>
                </div>
                <div className={styles.toolGroup}>
                    <Button theme={kToolButtonTheme} onSelect={() => setAllBuildingRates(1)}>{t("UI[BatchMax]")}</Button>
                    <Button theme={kToolButtonTheme} onSelect={() => setAllBuildingRates(0)}>{t("UI[BatchStop]")}</Button>
                </div>
            </div>
            <Scrollable vertical className={styles.listScroll}>
                {orderedRows.length === 0 ? (
                    <div className={styles.empty}>
                        {t("UI[EmptyList]")}
                    </div>
                ) : orderedRows.map((row) => {
                    const key = rowKey(row);
                    const expanded = expandedKeys.has(key);
                    return (
                        <BuildingRowView
                            key={key}
                            row={row}
                            expanded={expanded}
                            onToggle={() => toggleExpanded(key)}
                            onLocate={() => locate(row)}
                            onSetRate={(rate) => setBuildingRate(row.entityIndex, row.entityVersion, rate)}
                        />
                    );
                })}
            </Scrollable>
        </>
    );
};

/**
 * Top-left entry point. A native floating icon button toggles a fixed panel that uses the
 * same position and enter/exit scale-fade as the vanilla info panel.
 */
export const StateOwnedPanel = () => {
    const t = useT();
    const [open, setOpen] = useState(false);
    const [closing, setClosing] = useState(false);
    // The native building panel stops just above the always-present bottom-left
    // HUD stack (advisor / colored need bars / speed controls). Measure that
    // stack's top edge and use it as our panel's bottom so we never cover it;
    // null falls back to the SCSS bottom until the first measurement.
    const [hudBottom, setHudBottom] = useState<string | null>(null);
    const closeTimer = useRef<ReturnType<typeof setTimeout> | null>(null);

    const cash = useValue(cash$);
    const paidThisMonth = useValue(paidThisMonth$);
    const lastMonthPaid = useValue(lastMonthPaid$);
    const totalPaid = useValue(totalPaid$);
    const expectedDividend = useValue(expectedDividend$);
    const buildings = useValue(buildings$);

    const clearCloseTimer = useCallback(() => {
        if (closeTimer.current != null) {
            clearTimeout(closeTimer.current);
            closeTimer.current = null;
        }
    }, []);

    const closePanel = useCallback(() => {
        if (!open || closing)
            return;
        setClosing(true);
        clearCloseTimer();
        closeTimer.current = setTimeout(() => {
            setOpen(false);
            setClosing(false);
            closeTimer.current = null;
        }, 150);
    }, [open, closing, clearCloseTimer]);

    useEffect(() => clearCloseTimer, [clearCloseTimer]);

    // The native building panel stops 12rem above the always-present console
    // toolbar (`.toolbar_QYu`, the bottom HUD with the colored need bars and
    // speed controls). That toolbar is the real, stable boundary: the native
    // info-layout's inline bottom is derived from it but gets reset to null when
    // opening our panel clears the selection, and bottom-left-layout's top
    // over-reserves by the empty advisor panel height. Measure the toolbar's top
    // edge directly so our panel bottom lands exactly where the native one does.
    useEffect(() => {
        if (!open || typeof document === "undefined")
            return;
        const toolbar = document.querySelector<HTMLElement>('[class*="toolbar_QYu"]');
        if (!toolbar)
            return;
        const sync = () => {
            const top = toolbar.getBoundingClientRect().top;
            // Native sets info-layout.bottom = toolbar height + 12, i.e. the
            // panel stops 12rem above the toolbar top (room for the hint icons).
            const bottom = window.innerHeight - top + 12;
            setHudBottom(bottom > 0 ? `${bottom}px` : null);
        };
        sync();
        const observer = new ResizeObserver(sync);
        observer.observe(toolbar);
        window.addEventListener("resize", sync);
        return () => {
            observer.disconnect();
            window.removeEventListener("resize", sync);
        };
    }, [open]);

    // Native left-side panels are mutually exclusive through `activeGamePanel$`.
    // Opening ours closes the current one; opening any native one closes ours.
    const openRef = useRef(open);
    openRef.current = open;
    const closePanelRef = useRef(closePanel);
    closePanelRef.current = closePanel;
    useValueOnChange(game.activeGamePanel$, (panel) => {
        if (panel != null && openRef.current)
            closePanelRef.current();
    });
    // The selected-info panel is not a GamePanel; selecting anything opens it and
    // must close this one, mirroring the native info view's exclusivity.
    useValueOnChange(selectedInfo.activeSelection$, (active) => {
        if (active && openRef.current)
            closePanelRef.current();
    });

    const togglePanel = () => {
        if (!open) {
            game.closeActiveGamePanel();
            selectedInfo.clearSelection();
            clearCloseTimer();
            setClosing(false);
            setOpen(true);
        } else if (!closing) {
            closePanel();
        }
    };

    const entryButton = (
        <span style={{ display: "inline-flex" }}>
            <FloatingButton
                src={kEntryIcon}
                selected={open}
                focusKey="WesternDevelopment.TopLeft"
                onSelect={togglePanel}
            />
        </span>
    );
    const RichTooltip = DescriptionTooltip;

    return (
        <>
            {RichTooltip ? (
                <RichTooltip
                    title={t("UI[PanelTitle]")}
                    description={t("UI[PanelTooltip]")}
                >
                    {entryButton}
                </RichTooltip>
            ) : (
                <Tooltip tooltip={t("UI[PanelTitle]")} direction="down" alignment="start">
                    {entryButton}
                </Tooltip>
            )}
            {open && (
                <Portal>
                    <div
                        className={`${styles.panelFrame} ${closing ? styles.panelOut : styles.panelIn}`}
                        style={hudBottom ? { bottom: hudBottom } : undefined}
                    >
                        <Panel
                            focusKey="WesternDevelopment.MainPanel"
                            header={t("UI[PanelTitle]")}
                            onClose={closePanel}
                            className={styles.panel}
                            contentClassName={styles.panelContent}
                        >
                            <PanelSection>
                                <PanelSectionRow left={t("UI[Cash]")} right={formatMoney(cash)} />
                                <PanelSectionRow
                                    left={t("UI[Expected]")}
                                    right={<MoneyValue value={expectedDividend} unit="moneyPerMonth" signed={false} />}
                                    tooltip={t("UI[ExpectedTip]")}
                                />
                                <PanelSectionRow
                                    left={t("UI[PaidThisMonth]")}
                                    right={<MoneyValue value={paidThisMonth} />}
                                    tooltip={t("UI[PaidThisMonthTip]")}
                                />
                                <PanelSectionRow
                                    left={t("UI[LastMonthPaid]")}
                                    right={<MoneyValue value={lastMonthPaid} />}
                                    tooltip={t("UI[LastMonthPaidTip]")}
                                />
                                <PanelSectionRow
                                    left={t("UI[Buildings]")}
                                    right={String(buildings)}
                                    tooltip={t("UI[BuildingsTip]")}
                                />
                            </PanelSection>
                            <StateOwnedBuildingList />
                        </Panel>
                    </div>
                </Portal>
            )}
        </>
    );
};

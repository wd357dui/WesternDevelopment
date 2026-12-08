import { bindValue, useValue, useValueOnChange } from "cs2/api";
import { game, selectedInfo } from "cs2/bindings";
import { FloatingButton, Panel, PanelSection, PanelSectionRow, Portal, Tooltip } from "cs2/ui";
import { CSSProperties, useCallback, useEffect, useRef, useState } from "react";
import styles from "mods/state-owned-panel.module.scss";
import { DescriptionTooltip, LocalizedNumber, signStyle } from "mods/native-ui";

// Values are exposed by StateOwnedUISystem (C#) under the "StateOwned" group.
const cash$ = bindValue<number>("StateOwned", "cash", 0);
const paidThisMonth$ = bindValue<number>("StateOwned", "paidThisMonth", 0);
const lastMonthPaid$ = bindValue<number>("StateOwned", "lastMonthPaid", 0);
const totalPaid$ = bindValue<number>("StateOwned", "totalPaid", 0);
const expectedDividend$ = bindValue<number>("StateOwned", "expectedDividend", 0);
const buildings$ = bindValue<number>("StateOwned", "buildings", 0);

// Same glyph/button as the native Info View entry for reference.
const kEntryIcon = "Media/Glyphs/Info.svg";

// Native info-layout position: below the top-left toggle row, same left/width basis.
const kPanelFrameStyle = {
    position: "absolute",
    left: "var(--screenPadding)",
    top: "calc(var(--screenPadding) * 2 + var(--floatingToggleSize))",
    width: "calc(400rem * (1 + (var(--fontScale) - 1) / 2))",
    pointerEvents: "auto",
} as CSSProperties;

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

/**
 * Top-left entry point. A native floating icon button toggles a fixed panel that uses the
 * same position and enter/exit scale-fade as the vanilla info panel.
 */
export const StateOwnedPanel = () => {
    const [open, setOpen] = useState(false);
    const [closing, setClosing] = useState(false);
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
                    title="西部大开发"
                    description="查看国有建筑的分红率、实际分红与本月预计分红。"
                >
                    {entryButton}
                </RichTooltip>
            ) : (
                <Tooltip tooltip="西部大开发" direction="down" alignment="start">
                    {entryButton}
                </Tooltip>
            )}
            {open && (
                <Portal>
                    <div
                        className={closing ? styles.panelOut : styles.panelIn}
                        style={kPanelFrameStyle}
                    >
                        <Panel
                            focusKey="WesternDevelopment.MainPanel"
                            header="西部大开发"
                            onClose={closePanel}
                        >
                            <PanelSection>
                                <PanelSectionRow left="城市现金" right={formatMoney(cash)} />
                                <PanelSectionRow
                                    left="预计分红"
                                    right={<MoneyValue value={expectedDividend} unit="moneyPerMonth" signed={false} />}
                                    tooltip="国有建筑本月预计上缴城市的分红。金额会随公司经营状况变化。"
                                />
                                <PanelSectionRow
                                    left="本月实际分红"
                                    right={<MoneyValue value={paidThisMonth} />}
                                    tooltip="本月国有建筑实际缴纳的分红。"
                                />
                                <PanelSectionRow
                                    left="上月实际分红"
                                    right={<MoneyValue value={lastMonthPaid} />}
                                    tooltip="上月国有建筑实际缴纳的分红。"
                                />
                                <PanelSectionRow
                                    left="国有建筑"
                                    right={String(buildings)}
                                    tooltip="当前纳入国有化分红的建筑数量。"
                                />
                            </PanelSection>
                        </Panel>
                    </div>
                </Portal>
            )}
        </>
    );
};

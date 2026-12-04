import { bindValue, ValueBinding } from "cs2/api";
import { useLocalization } from "cs2/l10n";
import { getModule, ModuleRegistry } from "cs2/modding";
import { ComponentType, ReactNode, useEffect, useState } from "react";
import styles from "./pollution-reduced.module.scss";

const SECTION_PATH =
    "game-ui/game/components/selected-info-panel/selected-info-sections/building-sections/pollution-section/pollution-section.tsx";
const SCSS_PATH =
    "game-ui/game/components/selected-info-panel/selected-info-sections/building-sections/pollution-section/pollution-section.module.scss";
const SECTIONS_PATH =
    "game-ui/game/components/selected-info-panel/selected-info-sections/selected-info-sections.tsx";
const POLLUTION_SECTION_TYPE = "Game.UI.InGame.PollutionSection";

// The "cs2/ui" namespace does not expose these two components, so pull them from the game's
// own modules (same components the vanilla sections use).
const INFO_SECTION_PATH =
    "game-ui/game/components/selected-info-panel/shared-components/info-section/info-section.tsx";
const INFO_ROW_PATH =
    "game-ui/game/components/selected-info-panel/shared-components/info-row/info-row.tsx";
const FORMATTED_PARAGRAPHS_PATH = "game-ui/common/text/formatted-paragraphs.tsx";
const LOCALIZED_STRING_PATH = "game-ui/common/localization/localized-string.tsx";

const BINDING_GROUP = "WesternDevelopment";
const REDUCED_HINT_LOC_KEY = "WesternDevelopment.UI.POLLUTION_REDUCED_HINT";

const GROUND_ICON = "Media/Game/Icons/GroundPollution.svg";
const AIR_ICON = "Media/Game/Icons/AirPollution.svg";
const NOISE_ICON = "Media/Game/Icons/NoisePollution.svg";

const groundPreLevelBinding = bindValue<number>(BINDING_GROUP, "groundPreLevel", 0);
const airPreLevelBinding = bindValue<number>(BINDING_GROUP, "airPreLevel", 0);
const activeBinding = bindValue<number>(BINDING_GROUP, "active", 0);

interface Classes {
    indicator: string;
    label: string;
    icon: string;
    disabled: string;
}

let cachedClasses: Classes | null = null;

// The game's own class names are pulled from its SCSS module so the section keeps the exact
// vanilla look. Resolved lazily because the module registry is fully populated after startup.
function getPollutionClasses(): Classes | null {
    if (cachedClasses) {
        return cachedClasses;
    }

    try {
        const classes = getModule(SCSS_PATH, "classes") as Classes;
        if (classes && classes.icon) {
            cachedClasses = classes;
            return classes;
        }
    } catch {
        // Vanilla layout, fall through.
    }

    return null;
}

interface InfoComponents {
    InfoSection: ComponentType<any>;
    InfoRow: ComponentType<any>;
}

let cachedInfoComponents: InfoComponents | null = null;

function getInfoComponents(): InfoComponents | null {
    if (cachedInfoComponents) {
        return cachedInfoComponents;
    }

    try {
        const InfoSection = getModule(INFO_SECTION_PATH, "InfoSection") as ComponentType<any>;
        const InfoRow = getModule(INFO_ROW_PATH, "InfoRow") as ComponentType<any>;
        if (InfoSection && InfoRow) {
            cachedInfoComponents = { InfoSection, InfoRow };
            return cachedInfoComponents;
        }
    } catch {
        // Fall back to the vanilla section.
    }

    return null;
}

interface FormattedParagraphsProps {
    text?: string;
    children?: ReactNode;
}

let cachedFormattedParagraphs: ComponentType<FormattedParagraphsProps> | null | undefined;

// Game component used by every vanilla tooltip: resolves localized strings and renders their
// inline markup (**bold**) paragraph by paragraph.
function getFormattedParagraphs(): ComponentType<FormattedParagraphsProps> | null {
    if (cachedFormattedParagraphs !== undefined) {
        return cachedFormattedParagraphs;
    }

    try {
        cachedFormattedParagraphs = getModule(FORMATTED_PARAGRAPHS_PATH, "FormattedParagraphs") ?? null;
    } catch {
        cachedFormattedParagraphs = null;
    }

    return cachedFormattedParagraphs ?? null;
}

interface LocalizedStringProps {
    id?: string | null;
    fallback?: string | null;
}

let cachedLocalizedString: ComponentType<LocalizedStringProps> | null | undefined;

// Game's localized-string component; renders the raw localized text (markup preserved) so the
// paragraph renderer can turn **...** into bold, exactly like the vanilla tooltips.
function getLocalizedString(): ComponentType<LocalizedStringProps> | null {
    if (cachedLocalizedString !== undefined) {
        return cachedLocalizedString;
    }

    try {
        cachedLocalizedString = getModule(LOCALIZED_STRING_PATH, "LocalizedString") ?? null;
    } catch {
        cachedLocalizedString = null;
    }

    return cachedLocalizedString ?? null;
}

function useBindingValue(binding: ValueBinding<number>): number {
    const [value, setValue] = useState(0);

    useEffect(() => {
        try {
            const subscription = binding.subscribe(setValue);
            if (subscription.value !== undefined) {
                setValue(subscription.value);
            }
            return () => subscription.dispose();
        } catch {
            // The C# side may not be loaded; keep the fallback value.
            return;
        }
    }, [binding]);

    return value;
}

const locText = (localization: { translate(id: string): string | null }, id: string): string =>
    localization.translate(id) ?? "";

interface LevelRowProps {
    classes: Classes;
    level: number;
    preLevel: number;
    reduced: boolean;
    icon: string;
}

// Renders the three-level pollution indicator. A trailing asterisk marks pollution lowered by
// the upgrade; tiers actually removed are drawn dimmed (as usual) and crossed out in green.
const LevelRow = ({ classes, level, preLevel, reduced, icon }: LevelRowProps) => {
    const localization = useLocalization();

    return (
        <div className={classes.indicator}>
            <div className={`${classes.label} ${styles.labelCell}`}>
                {locText(localization, `SelectedInfoPanel.POLLUTION_LEVELS:${level}`)}
                {reduced && <span className={styles.asterisk}>*</span>}
            </div>
            {[0, 1, 2].map((index) => {
                const dimmed = index >= level;
                const crossed = reduced && index >= level && index < preLevel;
                const imageClass = dimmed ? `${classes.icon} ${classes.disabled}` : classes.icon;
                const image = <img key={index} src={icon} className={imageClass} />;

                if (!crossed) {
                    return image;
                }

                return (
                    <span key={index} className={styles.iconWrap}>
                        {image}
                        <span className={styles.strike} />
                    </span>
                );
            })}
        </div>
    );
};

interface RowProps {
    classes: Classes;
    labelKey: string;
    tooltipKey: string;
    level: number;
    preLevel: number;
    reduced: boolean;
    icon: string;
}

const Row = ({ classes, labelKey, tooltipKey, level, preLevel, reduced, icon }: RowProps) => {
    const localization = useLocalization();
    const InfoRow = getInfoComponents()?.InfoRow;
    if (!InfoRow) {
        return null;
    }

    const FormattedParagraphs = getFormattedParagraphs();
    const LocalizedString = getLocalizedString();
    const tooltipText = locText(localization, tooltipKey);
    const hintText = reduced ? locText(localization, REDUCED_HINT_LOC_KEY) : "";

    return (
        <InfoRow
            uppercase
            tooltip={
                FormattedParagraphs && LocalizedString ? (
                    <FormattedParagraphs>
                        <LocalizedString id={tooltipKey} />
                        {hintText !== "" ? `\n*${hintText}` : null}
                    </FormattedParagraphs>
                ) : (
                    <>
                        <span>{tooltipText}</span>
                        {hintText !== "" && <span>{`*${hintText}`}</span>}
                    </>
                )
            }
            left={<span>{locText(localization, labelKey)}</span>}
            right={
                <LevelRow
                    classes={classes}
                    level={level}
                    preLevel={preLevel}
                    reduced={reduced}
                    icon={icon}
                />
            }
        />
    );
};

interface PollutionSectionProps {
    groundPollutionKey?: number;
    airPollutionKey?: number;
    noisePollutionKey?: number;
    [key: string]: unknown;
}

function createOverride(Original: ComponentType<PollutionSectionProps>) {
    const PollutionSectionOverride = (props: PollutionSectionProps) => {
        const groundPreLevel = useBindingValue(groundPreLevelBinding);
        const airPreLevel = useBindingValue(airPreLevelBinding);
        const active = useBindingValue(activeBinding) !== 0;

        const groundLevel = Number(props.groundPollutionKey ?? 0);
        const airLevel = Number(props.airPollutionKey ?? 0);
        const noiseLevel = Number(props.noisePollutionKey ?? 0);

        // The upgrade always reduces both ground and air pollution, even when the resulting
        // value stays in the same level band (the raw values halve, but the tier only changes
        // if a threshold is crossed). So the "reduced" marker follows the upgrade, not the tier.
        const groundReduced = active && groundLevel !== 0;
        const airReduced = active && airLevel !== 0;
        const classes = getPollutionClasses();
        const InfoSection = getInfoComponents()?.InfoSection;

        // No upgrade, or the game UI changed: keep the unmodified vanilla section.
        if (!classes || !active || !InfoSection) {
            return <Original {...props} />;
        }

        return (
            <InfoSection disableFocus>
                {groundLevel !== 0 && (
                    <Row
                        classes={classes}
                        labelKey="SelectedInfoPanel.POLLUTION_LEVELS_GROUND"
                        tooltipKey="SelectedInfoPanel.TOOLTIP[PollutionSectionGround]"
                        level={groundLevel}
                        preLevel={groundReduced ? Math.max(groundPreLevel, groundLevel) : groundLevel}
                        reduced={groundReduced}
                        icon={GROUND_ICON}
                    />
                )}
                {airLevel !== 0 && (
                    <Row
                        classes={classes}
                        labelKey="SelectedInfoPanel.POLLUTION_LEVELS_AIR"
                        tooltipKey="SelectedInfoPanel.TOOLTIP[PollutionSectionAir]"
                        level={airLevel}
                        preLevel={airReduced ? Math.max(airPreLevel, airLevel) : airLevel}
                        reduced={airReduced}
                        icon={AIR_ICON}
                    />
                )}
                {noiseLevel !== 0 && (
                    <Row
                        classes={classes}
                        labelKey="SelectedInfoPanel.POLLUTION_LEVELS_NOISE"
                        tooltipKey="SelectedInfoPanel.TOOLTIP[PollutionSectionNoise]"
                        level={noiseLevel}
                        preLevel={noiseLevel}
                        reduced={false}
                        icon={NOISE_ICON}
                    />
                )}
            </InfoSection>
        );
    };

    return PollutionSectionOverride;
}

export function registerPollutionSectionExtension(registry: ModuleRegistry) {
    try {
        registry.extend(SECTION_PATH, "PollutionSection", (Original: ComponentType<PollutionSectionProps>) =>
            createOverride(Original)
        );
    } catch (e) {
        // Game update changed the module layout; the vanilla section stays in place.
        console.warn("[WesternDevelopment] Could not extend the pollution section", e);
    }

    // The selected info panel resolves sections from a component map that captured the vanilla
    // component when the game bundle loaded, so replace that entry as well.
    try {
        const components = getModule(SECTIONS_PATH, "selectedInfoSectionComponents") as
            | Record<string, ComponentType<PollutionSectionProps>>
            | undefined;
        const original = components?.[POLLUTION_SECTION_TYPE];
        if (components && original) {
            components[POLLUTION_SECTION_TYPE] = createOverride(original);
        }
    } catch (e) {
        console.warn("[WesternDevelopment] Could not replace the pollution section component", e);
    }
}

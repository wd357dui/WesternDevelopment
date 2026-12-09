import { ComponentType } from "react";
import { ModuleRegistry } from "cs2/modding";

/**
 * Native components/functions that are not exported by `cs2/ui` but are needed by
 * components that do not receive a ModuleRegistry (e.g. the GameTopLeft hook).
 * `index.tsx` populates these once before the UI renders.
 */
export let LocalizedNumber: ComponentType<any> | null = null;
export let signStyle: ((value: number) => string | undefined) | null = null;
export let DescriptionTooltip: ComponentType<any> | null = null;
export let Slider: ComponentType<any> | null = null;
export let intTransformer: ((value: number, start: number, end: number) => number) | null = null;

export const captureNativeUi = (registry: ModuleRegistry) => {
    LocalizedNumber = registry.get(
        "game-ui/common/localization/localized-number.tsx",
        "LocalizedNumber",
    );
    signStyle = registry.get(
        "game-ui/common/utils/class-name.tsx",
        "signStyle",
    );
    DescriptionTooltip = registry.get(
        "game-ui/common/tooltip/description-tooltip/description-tooltip.tsx",
        "DescriptionTooltip",
    );
    Slider = registry.get(
        "game-ui/common/input/slider/slider.tsx",
        "Slider",
    );
    intTransformer = registry.get(
        "game-ui/common/input/slider/slider.tsx",
        "intTransformer",
    );
};

import { useLocalization } from "cs2/l10n";

/**
 * Mod strings are published by C# under this prefix (see UiLocale / SettingLocale), so the
 * React side looks them up through the game dictionary instead of hardcoding text.
 * Keys are passed without the prefix, e.g. t("UI[PanelTitle]").
 */
const kPrefix = "WesternDevelopment.";

export type LocArgs = Record<string, string | number>;

export type Translate = (key: string, args?: LocArgs) => string;

/** Fills {NAME} placeholders the same way ModLocalization.T does in C#. */
export const fill = (text: string, args?: LocArgs): string => {
    if (!args)
        return text;
    let result = text;
    for (const name of Object.keys(args))
        result = result.split(`{${name}}`).join(String(args[name]));
    return result;
};

/**
 * Returns a translate function bound to the active language. Call it at the top of a
 * component; it re-reads the dictionary on every render, so a language change is picked up
 * the next time the UI renders.
 */
export const useT = (): Translate => {
    const localization = useLocalization();
    return (key: string, args?: LocArgs): string => {
        const id = kPrefix + key;
        const text = localization?.translate(id, null) ?? id;
        return fill(text, args);
    };
};

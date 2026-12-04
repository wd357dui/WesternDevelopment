/*!
 * Cities: Skylines II UI Module
 *
 * Id: WesternDevelopment
 * Author: WesternDevelopment
 * Version: 1.0.0
 * Dependencies:
 */
/******/ var __webpack_modules__ = ({

/***/ 20:
/***/ ((__unused_webpack_module, exports, __webpack_require__) => {

/**
 * @license React
 * react-jsx-runtime.production.min.js
 *
 * Copyright (c) Facebook, Inc. and its affiliates.
 *
 * This source code is licensed under the MIT license found in the
 * LICENSE file in the root directory of this source tree.
 */
var f=__webpack_require__(609),k=Symbol.for("react.element"),l=Symbol.for("react.fragment"),m=Object.prototype.hasOwnProperty,n=f.__SECRET_INTERNALS_DO_NOT_USE_OR_YOU_WILL_BE_FIRED.ReactCurrentOwner,p={key:!0,ref:!0,__self:!0,__source:!0};
function q(c,a,g){var b,d={},e=null,h=null;void 0!==g&&(e=""+g);void 0!==a.key&&(e=""+a.key);void 0!==a.ref&&(h=a.ref);for(b in a)m.call(a,b)&&!p.hasOwnProperty(b)&&(d[b]=a[b]);if(c&&c.defaultProps)for(b in a=c.defaultProps,a)void 0===d[b]&&(d[b]=a[b]);return{$$typeof:k,type:c,key:e,ref:h,props:d,_owner:n.current}}exports.Fragment=l;exports.jsx=q;exports.jsxs=q;


/***/ }),

/***/ 848:
/***/ ((module, __unused_webpack_exports, __webpack_require__) => {



if (true) {
  module.exports = __webpack_require__(20);
} else {}


/***/ }),

/***/ 609:
/***/ ((module) => {

module.exports = window["React"];

/***/ })

/******/ });
/************************************************************************/
/******/ // The module cache
/******/ var __webpack_module_cache__ = {};
/******/ 
/******/ // The require function
/******/ function __webpack_require__(moduleId) {
/******/ 	// Check if module is in cache
/******/ 	var cachedModule = __webpack_module_cache__[moduleId];
/******/ 	if (cachedModule !== undefined) {
/******/ 		return cachedModule.exports;
/******/ 	}
/******/ 	// Create a new module (and put it into the cache)
/******/ 	var module = __webpack_module_cache__[moduleId] = {
/******/ 		// no module.id needed
/******/ 		// no module.loaded needed
/******/ 		exports: {}
/******/ 	};
/******/ 
/******/ 	// Execute the module function
/******/ 	__webpack_modules__[moduleId](module, module.exports, __webpack_require__);
/******/ 
/******/ 	// Return the exports of the module
/******/ 	return module.exports;
/******/ }
/******/ 
/************************************************************************/
/******/ /* webpack/runtime/define property getters */
/******/ (() => {
/******/ 	// define getter functions for harmony exports
/******/ 	__webpack_require__.d = (exports, definition) => {
/******/ 		for(var key in definition) {
/******/ 			if(__webpack_require__.o(definition, key) && !__webpack_require__.o(exports, key)) {
/******/ 				Object.defineProperty(exports, key, { enumerable: true, get: definition[key] });
/******/ 			}
/******/ 		}
/******/ 	};
/******/ })();
/******/ 
/******/ /* webpack/runtime/hasOwnProperty shorthand */
/******/ (() => {
/******/ 	__webpack_require__.o = (obj, prop) => (Object.prototype.hasOwnProperty.call(obj, prop))
/******/ })();
/******/ 
/************************************************************************/
var __webpack_exports__ = {};

// EXPORTS
__webpack_require__.d(__webpack_exports__, {
  A: () => (/* binding */ src)
});

// EXTERNAL MODULE: ./node_modules/react/jsx-runtime.js
var jsx_runtime = __webpack_require__(848);
;// external "cs2/api"
const api_namespaceObject = window["cs2/api"];
;// external "cs2/l10n"
const l10n_namespaceObject = window["cs2/l10n"];
;// external "cs2/modding"
const modding_namespaceObject = window["cs2/modding"];
// EXTERNAL MODULE: external "React"
var external_React_ = __webpack_require__(609);
;// ./src/mods/pollution-reduced.module.scss
// extracted by mini-css-extract-plugin
/* harmony default export */ const pollution_reduced_module = ({"iconWrap":"iconWrap_rsn","strike":"strike_haF","positive":"positive_iSv","labelCell":"labelCell_K50","asterisk":"asterisk_ptj"});
;// ./src/mods/pollution-reduced.tsx






const SECTION_PATH = "game-ui/game/components/selected-info-panel/selected-info-sections/building-sections/pollution-section/pollution-section.tsx";
const SCSS_PATH = "game-ui/game/components/selected-info-panel/selected-info-sections/building-sections/pollution-section/pollution-section.module.scss";
const SECTIONS_PATH = "game-ui/game/components/selected-info-panel/selected-info-sections/selected-info-sections.tsx";
const POLLUTION_SECTION_TYPE = "Game.UI.InGame.PollutionSection";
// The "cs2/ui" namespace does not expose these two components, so pull them from the game's
// own modules (same components the vanilla sections use).
const INFO_SECTION_PATH = "game-ui/game/components/selected-info-panel/shared-components/info-section/info-section.tsx";
const INFO_ROW_PATH = "game-ui/game/components/selected-info-panel/shared-components/info-row/info-row.tsx";
const FORMATTED_PARAGRAPHS_PATH = "game-ui/common/text/formatted-paragraphs.tsx";
const LOCALIZED_STRING_PATH = "game-ui/common/localization/localized-string.tsx";
const BINDING_GROUP = "WesternDevelopment";
const REDUCED_HINT_LOC_KEY = "WesternDevelopment.UI.POLLUTION_REDUCED_HINT";
const GROUND_ICON = "Media/Game/Icons/GroundPollution.svg";
const AIR_ICON = "Media/Game/Icons/AirPollution.svg";
const NOISE_ICON = "Media/Game/Icons/NoisePollution.svg";
const groundPreLevelBinding = (0,api_namespaceObject.bindValue)(BINDING_GROUP, "groundPreLevel", 0);
const airPreLevelBinding = (0,api_namespaceObject.bindValue)(BINDING_GROUP, "airPreLevel", 0);
const activeBinding = (0,api_namespaceObject.bindValue)(BINDING_GROUP, "active", 0);
let cachedClasses = null;
// The game's own class names are pulled from its SCSS module so the section keeps the exact
// vanilla look. Resolved lazily because the module registry is fully populated after startup.
function getPollutionClasses() {
    if (cachedClasses) {
        return cachedClasses;
    }
    try {
        const classes = (0,modding_namespaceObject.getModule)(SCSS_PATH, "classes");
        if (classes && classes.icon) {
            cachedClasses = classes;
            return classes;
        }
    }
    catch {
        // Vanilla layout, fall through.
    }
    return null;
}
let cachedInfoComponents = null;
function getInfoComponents() {
    if (cachedInfoComponents) {
        return cachedInfoComponents;
    }
    try {
        const InfoSection = (0,modding_namespaceObject.getModule)(INFO_SECTION_PATH, "InfoSection");
        const InfoRow = (0,modding_namespaceObject.getModule)(INFO_ROW_PATH, "InfoRow");
        if (InfoSection && InfoRow) {
            cachedInfoComponents = { InfoSection, InfoRow };
            return cachedInfoComponents;
        }
    }
    catch {
        // Fall back to the vanilla section.
    }
    return null;
}
let cachedFormattedParagraphs;
// Game component used by every vanilla tooltip: resolves localized strings and renders their
// inline markup (**bold**) paragraph by paragraph.
function getFormattedParagraphs() {
    if (cachedFormattedParagraphs !== undefined) {
        return cachedFormattedParagraphs;
    }
    try {
        cachedFormattedParagraphs = (0,modding_namespaceObject.getModule)(FORMATTED_PARAGRAPHS_PATH, "FormattedParagraphs") ?? null;
    }
    catch {
        cachedFormattedParagraphs = null;
    }
    return cachedFormattedParagraphs ?? null;
}
let cachedLocalizedString;
// Game's localized-string component; renders the raw localized text (markup preserved) so the
// paragraph renderer can turn **...** into bold, exactly like the vanilla tooltips.
function getLocalizedString() {
    if (cachedLocalizedString !== undefined) {
        return cachedLocalizedString;
    }
    try {
        cachedLocalizedString = (0,modding_namespaceObject.getModule)(LOCALIZED_STRING_PATH, "LocalizedString") ?? null;
    }
    catch {
        cachedLocalizedString = null;
    }
    return cachedLocalizedString ?? null;
}
function useBindingValue(binding) {
    const [value, setValue] = (0,external_React_.useState)(0);
    (0,external_React_.useEffect)(() => {
        try {
            const subscription = binding.subscribe(setValue);
            if (subscription.value !== undefined) {
                setValue(subscription.value);
            }
            return () => subscription.dispose();
        }
        catch {
            // The C# side may not be loaded; keep the fallback value.
            return;
        }
    }, [binding]);
    return value;
}
const locText = (localization, id) => localization.translate(id) ?? "";
// Renders the three-level pollution indicator. A trailing asterisk marks pollution lowered by
// the upgrade; tiers actually removed are drawn dimmed (as usual) and crossed out in green.
const LevelRow = ({ classes, level, preLevel, reduced, icon }) => {
    const localization = (0,l10n_namespaceObject.useLocalization)();
    return ((0,jsx_runtime.jsxs)("div", { className: classes.indicator, children: [(0,jsx_runtime.jsxs)("div", { className: `${classes.label} ${pollution_reduced_module.labelCell}`, children: [locText(localization, `SelectedInfoPanel.POLLUTION_LEVELS:${level}`), reduced && (0,jsx_runtime.jsx)("span", { className: pollution_reduced_module.asterisk, children: "*" })] }), [0, 1, 2].map((index) => {
                const dimmed = index >= level;
                const crossed = reduced && index >= level && index < preLevel;
                const imageClass = dimmed ? `${classes.icon} ${classes.disabled}` : classes.icon;
                const image = (0,jsx_runtime.jsx)("img", { src: icon, className: imageClass }, index);
                if (!crossed) {
                    return image;
                }
                return ((0,jsx_runtime.jsxs)("span", { className: pollution_reduced_module.iconWrap, children: [image, (0,jsx_runtime.jsx)("span", { className: pollution_reduced_module.strike })] }, index));
            })] }));
};
const Row = ({ classes, labelKey, tooltipKey, level, preLevel, reduced, icon }) => {
    const localization = (0,l10n_namespaceObject.useLocalization)();
    const InfoRow = getInfoComponents()?.InfoRow;
    if (!InfoRow) {
        return null;
    }
    const FormattedParagraphs = getFormattedParagraphs();
    const LocalizedString = getLocalizedString();
    const tooltipText = locText(localization, tooltipKey);
    const hintText = reduced ? locText(localization, REDUCED_HINT_LOC_KEY) : "";
    return ((0,jsx_runtime.jsx)(InfoRow, { uppercase: true, tooltip: FormattedParagraphs && LocalizedString ? ((0,jsx_runtime.jsxs)(FormattedParagraphs, { children: [(0,jsx_runtime.jsx)(LocalizedString, { id: tooltipKey }), hintText !== "" ? `\n*${hintText}` : null] })) : ((0,jsx_runtime.jsxs)(jsx_runtime.Fragment, { children: [(0,jsx_runtime.jsx)("span", { children: tooltipText }), hintText !== "" && (0,jsx_runtime.jsx)("span", { children: `*${hintText}` })] })), left: (0,jsx_runtime.jsx)("span", { children: locText(localization, labelKey) }), right: (0,jsx_runtime.jsx)(LevelRow, { classes: classes, level: level, preLevel: preLevel, reduced: reduced, icon: icon }) }));
};
function createOverride(Original) {
    const PollutionSectionOverride = (props) => {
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
            return (0,jsx_runtime.jsx)(Original, { ...props });
        }
        return ((0,jsx_runtime.jsxs)(InfoSection, { disableFocus: true, children: [groundLevel !== 0 && ((0,jsx_runtime.jsx)(Row, { classes: classes, labelKey: "SelectedInfoPanel.POLLUTION_LEVELS_GROUND", tooltipKey: "SelectedInfoPanel.TOOLTIP[PollutionSectionGround]", level: groundLevel, preLevel: groundReduced ? Math.max(groundPreLevel, groundLevel) : groundLevel, reduced: groundReduced, icon: GROUND_ICON })), airLevel !== 0 && ((0,jsx_runtime.jsx)(Row, { classes: classes, labelKey: "SelectedInfoPanel.POLLUTION_LEVELS_AIR", tooltipKey: "SelectedInfoPanel.TOOLTIP[PollutionSectionAir]", level: airLevel, preLevel: airReduced ? Math.max(airPreLevel, airLevel) : airLevel, reduced: airReduced, icon: AIR_ICON })), noiseLevel !== 0 && ((0,jsx_runtime.jsx)(Row, { classes: classes, labelKey: "SelectedInfoPanel.POLLUTION_LEVELS_NOISE", tooltipKey: "SelectedInfoPanel.TOOLTIP[PollutionSectionNoise]", level: noiseLevel, preLevel: noiseLevel, reduced: false, icon: NOISE_ICON }))] }));
    };
    return PollutionSectionOverride;
}
function registerPollutionSectionExtension(registry) {
    try {
        registry.extend(SECTION_PATH, "PollutionSection", (Original) => createOverride(Original));
    }
    catch (e) {
        // Game update changed the module layout; the vanilla section stays in place.
        console.warn("[WesternDevelopment] Could not extend the pollution section", e);
    }
    // The selected info panel resolves sections from a component map that captured the vanilla
    // component when the game bundle loaded, so replace that entry as well.
    try {
        const components = (0,modding_namespaceObject.getModule)(SECTIONS_PATH, "selectedInfoSectionComponents");
        const original = components?.[POLLUTION_SECTION_TYPE];
        if (components && original) {
            components[POLLUTION_SECTION_TYPE] = createOverride(original);
        }
    }
    catch (e) {
        console.warn("[WesternDevelopment] Could not replace the pollution section component", e);
    }
}

;// ./src/index.tsx

const register = (moduleRegistry) => {
    registerPollutionSectionExtension(moduleRegistry);
};
/* harmony default export */ const src = (register);

var __webpack_exports__default = __webpack_exports__.A;
const hasCSS = true; export { hasCSS,  __webpack_exports__default as default };

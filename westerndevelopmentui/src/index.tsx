import { ModRegistrar } from "cs2/modding";
import { StateOwnedPanel } from "mods/state-owned";
import { registerStateOwnedSection } from "mods/state-owned-section";
import { captureNativeUi } from "mods/native-ui";

const register: ModRegistrar = (moduleRegistry) => {
    // Resolve native components needed by modules that do not receive the registry.
    captureNativeUi(moduleRegistry);
    // Append the state-owned economy panel to the top-left UI hook.
    moduleRegistry.append('GameTopLeft', StateOwnedPanel);
    // Render our C# info section inside the vanilla selected-info panel.
    registerStateOwnedSection(moduleRegistry);
}

export default register;

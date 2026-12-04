import { ModRegistrar } from "cs2/modding";
import { registerPollutionSectionExtension } from "mods/pollution-reduced";

const register: ModRegistrar = (moduleRegistry) => {
    registerPollutionSectionExtension(moduleRegistry);
};

export default register;

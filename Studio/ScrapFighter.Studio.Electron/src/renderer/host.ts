import type { ResultOf, StateOf } from "@mindattic/electron-bridge/contract";
import { createHostHooks } from "@mindattic/electron-react";
import contract from "../../contract";

/** The contract's typed hooks: host.useHostState, host.useHostCall, host.useHostEvent. */
export const host = createHostHooks(contract);

type Contract = typeof contract;
export type RobotState = StateOf<Contract, "studio.robot">;
export type Catalog = StateOf<Contract, "studio.catalog">;
export type Library = StateOf<Contract, "studio.library">;
export type SlotInfo = Catalog["slots"][number];
export type SlotState = RobotState["slots"][number];
export type TraitInfo = Catalog["traits"][number];
export type Readout = RobotState["readout"];
export type PlacedPart = RobotState["parts"][number];
export type PartMesh = ResultOf<Contract, "studio.fighter.meshes">["meshes"][number];

import { confirm, toast } from "@mindattic/electron-react";
import { useCallback, useRef } from "react";
import { host } from "./host";

interface Said {
  readonly ok: boolean;
  readonly message: string;
}

const NO_ANSWER = "The Studio's backend didn't answer. Try again in a moment.";

/** Shows what went wrong, or what was done when `tell` is set; answers whether it worked. */
function report(said: Said | undefined, tell = false): boolean {
  if (!said?.ok) toast({ id: "studio-problem", kind: "error", message: said?.message ?? NO_ANSWER, duration: 8000 });
  else if (tell && said.message !== "") toast({ id: "studio-done", kind: "success", message: said.message, duration: 2500 });
  return said?.ok === true;
}

/** Everything the window asks the backend to do, with failures shown as they happen. */
export function useStudio() {
  const { call: create } = host.useHostCall("studio.robot.new");
  const { call: open } = host.useHostCall("studio.robot.open");
  const { call: rename } = host.useHostCall("studio.robot.rename");
  const { call: save } = host.useHostCall("studio.robot.save");
  const { call: duplicate } = host.useHostCall("studio.robot.duplicate");
  const { call: remove } = host.useHostCall("studio.robot.delete");
  const { call: fight } = host.useHostCall("studio.robot.fight");
  const { call: setPart } = host.useHostCall("studio.part.set");
  const { call: resetPart } = host.useHostCall("studio.part.reset");
  const { call: setTrait } = host.useHostCall("studio.trait.set");
  const { call: resetTraits } = host.useHostCall("studio.trait.reset");
  const { call: reassemble } = host.useHostCall("studio.robot.reassemble");
  const { call: strip } = host.useHostCall("studio.robot.strip");
  const { call: randomise } = host.useHostCall("studio.robot.randomise");
  const { call: undo } = host.useHostCall("studio.history.undo");
  const { call: redo } = host.useHostCall("studio.history.redo");
  /** The name field, while it holds a name that was typed but not sent. */
  const typing = useRef<(() => Promise<boolean>) | undefined>(undefined);

  const saveRobot = useCallback(async (): Promise<boolean> => {
    if (typing.current && !(await typing.current())) return false;
    let result = await save({ overwrite: false });
    if (result?.outcome === "exists") {
      const replace = await confirm({
        title: "Replace the saved robot?",
        message: `${result.message} Saving this one replaces it.`,
        confirmLabel: "Replace it",
      });
      if (!replace) return false;
      result = await save({ overwrite: true });
    }
    return report(result && { ok: result.outcome === "saved", message: result.message }, true);
  }, [save]);

  return {
    typing,
    save: saveRobot,
    create: async (base: string) => report(await create({ base })),
    open: async (file: string) => report(await open({ file })),
    rename: async (name: string) => report(await rename({ name })),
    duplicate: async (file: string) => report(await duplicate({ file }), true),
    remove: async (file: string) => report(await remove({ file }), true),
    fight: async () => report(await fight({}), true),
    setPart: async (slot: string, from: string, bothSides: boolean) => report(await setPart({ slot, from, bothSides })),
    resetPart: async (slot: string, bothSides: boolean) => report(await resetPart({ slot, bothSides })),
    setTrait: async (trait: string, choice: string) => report(await setTrait({ trait, choice })),
    resetTraits: async () => report(await resetTraits({})),
    reassemble: async () => report(await reassemble({})),
    strip: async () => report(await strip({})),
    randomise: async () => report(await randomise({})),
    undo: async () => report(await undo({})),
    redo: async () => report(await redo({})),
  };
}

export type Studio = ReturnType<typeof useStudio>;

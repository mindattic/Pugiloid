import { Dialog, useCloseGuard } from "@mindattic/electron-react";
import { useState, type ReactNode } from "react";
import type { RobotState } from "./host";
import type { Studio } from "./useStudio";

type Answer = "save" | "discard" | "stay";

/**
 * Asks about unsaved changes before the robot on the bench is replaced or the window closes. `leave` answers whether to
 * go on; `question` is the dialog to render.
 */
export function useLeave(robot: RobotState | undefined, studio: Studio): { leave: () => Promise<boolean>; question: ReactNode } {
  const [asking, setAsking] = useState<{ readonly answer: (answer: Answer) => void }>();
  const { typing, save } = studio;

  const leave = async (): Promise<boolean> => {
    const typed = typing.current !== undefined;
    if (!robot?.dirty && !typed) return true;
    const answer = await new Promise<Answer>((resolve) => { setAsking({ answer: resolve }); });
    setAsking(undefined);
    return answer === "discard" || (answer === "save" && (await save()));
  };

  useCloseGuard(async (request) => {
    // Logging off waits for nobody.
    if (request.reason === "sessionEnd") return "close";
    request.hold();
    return (await leave()) ? "close" : "stay";
  });

  const question = asking && (
    <Dialog
      open
      title={`Save ${robot?.name ?? "this robot"} first?`}
      actions={[
        { label: "Cancel", value: "stay" },
        { label: "Discard changes", value: "discard" },
        { label: "Save", value: "save", primary: true },
      ]}
      onResult={(value) => { asking.answer((value ?? "stay") as Answer); }}
    >
      <p>It has changes that aren&apos;t saved.</p>
    </Dialog>
  );
  return { leave, question };
}

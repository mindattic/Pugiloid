import { Button } from "@mindattic/electron-react";
import type { RobotState } from "../host";
import type { Studio } from "../useStudio";

/** What can be done to every part at once. Each is one undo step. */
export function WholeRobot({ robot, studio }: { robot: RobotState; studio: Studio }) {
  return (
    <section className="whole" aria-label="Whole robot">
      <h2 className="heading">Whole robot</h2>
      <Button id="randomise" icon={"\uE8B1"} onClick={() => void studio.randomise()}>
        Randomise
      </Button>
      <Button
        id="reassemble"
        icon={"\uE72C"}
        disabled={robot.slots.every((slot) => slot.from === slot.original)}
        onClick={() => void studio.reassemble()}
      >
        Reassemble to original
      </Button>
      <Button id="strip" icon={"\uE74D"} disabled={robot.parts.length === 0} onClick={() => void studio.strip()}>
        Strip all parts
      </Button>
    </section>
  );
}

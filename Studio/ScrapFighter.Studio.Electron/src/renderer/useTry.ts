import { useEffect, useState } from "react";
import { host, type Readout, type RobotState } from "./host";

/** One thing the robot could have instead: a slot or a way of fighting, and what would go in it. */
export interface Candidate {
  readonly field: string;
  readonly choice: string;
  readonly bothSides: boolean;
}

/** What the robot would come to with the candidate on, worked out by the game's own code. Undefined until it's known. */
export function useTry(robot: RobotState | undefined, candidate: Candidate | undefined): Readout | undefined {
  const { call } = host.useHostCall("studio.try");
  const [tried, setTried] = useState<{ robot: RobotState; candidate: Candidate; readout: Readout }>();
  useEffect(() => {
    if (!robot || !candidate) return;
    let current = true;
    void call({ ...candidate }).then((result) => {
      if (current && result?.readout) setTried({ robot, candidate, readout: result.readout });
    });
    return () => {
      current = false;
    };
  }, [call, robot, candidate]);
  return tried && tried.robot === robot && tried.candidate === candidate ? tried.readout : undefined;
}

import { Badge, Button, IconButton, Textbox } from "@mindattic/electron-react";
import { useEffect, useRef, useState } from "react";
import { host, type RobotState } from "../host";
import { likeness } from "../words";
import type { Studio } from "../useStudio";

export interface RobotBarProps {
  readonly robot: RobotState;
  readonly studio: Studio;
  readonly onFight: () => void;
}

/** The robot's name, undo and redo, save, and the way into the ring. */
export function RobotBar({ robot, studio, onFight }: RobotBarProps) {
  const game = host.useHostState("studio.game");
  const catalog = host.useHostState("studio.catalog");
  const [typed, setTyped] = useState<string>();
  const { typing, rename } = studio;
  const cancelled = useRef(false);
  const unsaved = robot.dirty || robot.file === null;

  const send = async (): Promise<boolean> => {
    if (typed === undefined) return true;
    const ok = typed.trim() === "" || typed.trim().toUpperCase() === robot.name ? true : await rename(typed);
    setTyped(undefined);
    return ok;
  };
  useEffect(() => {
    typing.current = typed === undefined ? undefined : send;
  });

  return (
    <header className="bar">
      <Textbox
        id="robot-name"
        aria-label="Robot name"
        className="bar__name"
        fieldClassName="bar__name-field"
        spellCheck={false}
        maxLength={catalog?.longestName}
        value={typed ?? robot.name}
        onValueChange={setTyped}
        onBlur={() => {
          if (cancelled.current) setTyped(undefined);
          else void typing.current?.();
          cancelled.current = false;
        }}
        onKeyDown={(event) => {
          if (event.key !== "Enter" && event.key !== "Escape") return;
          cancelled.current = event.key === "Escape";
          event.currentTarget.blur();
        }}
      />
      <span className="bar__about">Built on {robot.base}. Difficulty {robot.readout.grade}, {likeness(robot.readout.about)}</span>
      <Badge kind={unsaved ? "warn" : "neutral"}>{robot.file === null ? "Not saved yet" : robot.dirty ? "Unsaved changes" : "Saved"}</Badge>
      <span className="bar__gap" />
      <IconButton
        id="undo"
        icon={"\uE7A7"}
        label={robot.undo ? `Undo ${robot.undo} (Ctrl+Z)` : "Nothing to undo"}
        disabled={robot.undo === null}
        onClick={() => void studio.undo()}
      />
      <IconButton
        id="redo"
        icon={"\uE7A6"}
        label={robot.redo ? `Redo ${robot.redo} (Ctrl+Y)` : "Nothing to redo"}
        disabled={robot.redo === null}
        onClick={() => void studio.redo()}
      />
      <Button id="save" size="lg" icon={"\uE74E"} disabled={!unsaved && typed === undefined} onClick={() => void studio.save()}>
        Save
      </Button>
      <Button id="fight" size="lg" variant="primary" icon={"\uE7FC"} disabled={!game?.ready} title={game?.message} onClick={onFight}>
        Fight this robot
      </Button>
      {game && !game.ready && (
        <p id="game-problem" className="bar__problem" role="status">
          {game.message}
        </p>
      )}
    </header>
  );
}

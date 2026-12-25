import { Button } from "@mindattic/electron-react";
import type { RobotState, TraitInfo } from "../host";
import type { Studio } from "../useStudio";
import type { Candidate } from "../useTry";
import { sentence } from "../words";

export interface TraitPickerProps {
  readonly trait: TraitInfo;
  readonly robot: RobotState;
  readonly studio: Studio;
  readonly onTry: (candidate: Candidate | undefined) => void;
}

/** What one way of fighting can be: each fighter's, with what it does and what answers it, or a temper's steps. */
export function TraitPicker({ trait, robot, studio, onTry }: TraitPickerProps) {
  const now = robot.traits.find((t) => t.trait === trait.id);
  const point = (choice: string) => () => { onTry({ field: trait.id, choice, bothSides: false }); };
  const away = () => { onTry(undefined); };
  return (
    <section className="picker" aria-label={sentence(trait.label)}>
      <header className="picker__head">
        <h2 className="picker__title">{sentence(trait.label)}</h2>
        <p className="picker__now">{trait.job}</p>
      </header>
      <div className="choices">
        {trait.choices.map(({ choice, name, line, answer }) => (
          <Button
            key={choice}
            id={`choose-${choice}`}
            variant="tile"
            className="choice"
            selected={now?.choice === choice}
            aria-current={now?.choice === choice ? "true" : undefined}
            onClick={() => void studio.setTrait(trait.id, choice)}
            onPointerEnter={point(choice)}
            onPointerLeave={away}
            onFocus={point(choice)}
            onBlur={away}
          >
            <span className="choice__head">
              <span className="choice__name">{trait.temper ? sentence(name) : name}</span>
              <span className="choice__whose">
                {choice === now?.original && !trait.temper ? "Its own" : name === choice || trait.temper ? "" : choice}
              </span>
            </span>
            {line !== "" && <span className="choice__line">{line}</span>}
            {answer !== "" && <span className="choice__line">Answer: {answer}</span>}
          </Button>
        ))}
      </div>
    </section>
  );
}

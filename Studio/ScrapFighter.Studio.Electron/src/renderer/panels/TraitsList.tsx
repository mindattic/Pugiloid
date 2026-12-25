import { Button } from "@mindattic/electron-react";
import type { Catalog, RobotState } from "../host";
import type { Studio } from "../useStudio";
import { sentence } from "../words";

export interface TraitsListProps {
  readonly catalog: Catalog;
  readonly robot: RobotState;
  readonly studio: Studio;
  readonly selected: string | undefined;
  readonly onSelect: (trait: string) => void;
}

/** How the robot fights: whose moves, special and quirk it has, and its temper. */
export function TraitsList({ catalog, robot, studio, selected, onSelect }: TraitsListProps) {
  const now = new Map(robot.traits.map((trait) => [trait.trait, trait]));
  return (
    <div className="parts">
      {[false, true].map((temper) => (
        <section key={String(temper)} aria-label={temper ? "Temper" : "Style"}>
          <h2 className="heading">{temper ? "Temper" : "Style"}</h2>
          {catalog.traits
            .filter((trait) => trait.temper === temper)
            .map(({ id, label, choices }) => {
              const { choice = "", original = "" } = now.get(id) ?? {};
              const name = choices.find((c) => c.choice === choice)?.name ?? choice;
              return (
                <Button
                  key={id}
                  id={`trait-${id}`}
                  variant="tool"
                  size="sm"
                  className="parts__row"
                  aria-current={id === selected ? "true" : undefined}
                  onClick={() => { onSelect(id); }}
                >
                  <span className="parts__label">{sentence(label)}</span>
                  <span className={`parts__from${choice === original ? "" : " parts__from--swapped"}`}>{temper ? sentence(name) : name}</span>
                </Button>
              );
            })}
        </section>
      ))}
      <div className="parts__foot">
        <Button
          id="reset-traits"
          icon={"\uE72C"}
          disabled={robot.traits.every((trait) => trait.choice === trait.original)}
          onClick={() => void studio.resetTraits()}
        >
          Fight like {robot.base} again
        </Button>
      </div>
    </div>
  );
}

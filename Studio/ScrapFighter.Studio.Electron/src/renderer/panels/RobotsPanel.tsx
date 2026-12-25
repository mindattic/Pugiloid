import { Button, IconButton } from "@mindattic/electron-react";
import type { Catalog, Library, RobotState } from "../host";
import type { Shop } from "../useShop";
import { likeness } from "../words";
import { Picture } from "./Picture";

export interface RobotsPanelProps {
  readonly catalog: Catalog;
  readonly library: Library | undefined;
  readonly robot: RobotState;
  readonly shop: Shop;
  readonly onNew: (fighter: string) => void;
  readonly onOpen: (file: string) => void;
  readonly onDuplicate: (file: string) => void;
  readonly onDelete: (file: string, name: string) => void;
}

function saved(at: string): string {
  return new Date(at).toLocaleString(undefined, { day: "numeric", month: "short", hour: "2-digit", minute: "2-digit" });
}

/** The saved robots, and the fighters a new one can start from. */
export function RobotsPanel({ catalog, library, robot, shop, onNew, onOpen, onDuplicate, onDelete }: RobotsPanelProps) {
  const robots = library?.robots ?? [];
  return (
    <div className="robots">
      <section aria-label="Saved robots">
        <h2 className="heading">Saved robots</h2>
        {library?.problem && <p className="note">{library.problem}</p>}
        {robots.length === 0 && !library?.problem && <p className="note">None yet. Build one, name it and save it.</p>}
        {robots.map(({ file, name, base, changed, fights, savedAt, problem }) => (
          <div key={file} className={`saved${file === robot.file ? " saved--open" : ""}`}>
            <Button
              variant="tool"
              className="saved__open"
              disabled={problem !== null}
              title={problem ?? `Open ${name}`}
              onClick={() => { onOpen(file); }}
            >
              <Picture
                name={`${file} ${savedAt}`}
                className="saved__picture"
                draw={() => (problem === null ? shop.pictures.robot(`${file} ${savedAt}`, () => shop.preview({ file })) : undefined)}
              />
              <span className="saved__text">
                <span className="saved__name">{name}</span>
                <span className="saved__about">
                  {problem ?? `${base}, ${changed === 0 ? "all original" : changed === 1 ? "1 part changed" : `${String(changed)} parts changed`}`}
                </span>
                {fights !== "" && <span className="saved__about">{likeness(fights)}</span>}
                <span className="saved__about">{saved(savedAt)}</span>
              </span>
            </Button>
            <IconButton icon={"\uE8C8"} size="sm" label={`Duplicate ${name}`} disabled={problem !== null} onClick={() => { onDuplicate(file); }} />
            <IconButton icon={"\uE74D"} size="sm" label={`Delete ${name}`} onClick={() => { onDelete(file, name); }} />
          </div>
        ))}
      </section>
      <section aria-label="Start from a fighter">
        <h2 className="heading">Start from a fighter</h2>
        <div className="fighters">
          <Button id="new-random" className="fighters__random" icon={"\uE8B1"} onClick={() => { onNew(""); }}>
            A random robot
          </Button>
          {catalog.fighters.map(({ name, tagline, parts, grade }) => (
            <Button key={name} id={`new-${name}`} variant="tile" className="tile" title={`${tagline}. ${parts}. ${grade}`} onClick={() => { onNew(name); }}>
              <Picture
                name={name}
                className="tile__picture tile__picture--tall"
                draw={() => shop.pictures.robot(name, () => shop.preview({ fighter: name }))}
              />
              <span className="tile__name">{name}</span>
            </Button>
          ))}
        </div>
      </section>
    </div>
  );
}

import { Button, Checkbox } from "@mindattic/electron-react";
import type { RobotState, SlotInfo } from "../host";
import type { Shop } from "../useShop";
import type { Studio } from "../useStudio";
import type { Candidate } from "../useTry";
import { Picture } from "./Picture";

export interface PartPickerProps {
  readonly slot: SlotInfo;
  readonly robot: RobotState;
  readonly shop: Shop;
  readonly studio: Studio;
  readonly bothSides: boolean;
  readonly onBothSides: (both: boolean) => void;
  readonly onTry: (candidate: Candidate | undefined) => void;
}

/** What can go in the selected slot: that part off every fighter that has one, nothing, or the original. */
export function PartPicker({ slot, robot, shop, studio, bothSides, onBothSides, onTry }: PartPickerProps) {
  const both = bothSides && slot.twin !== null;
  const slots = robot.slots.filter((s) => s.slot === slot.id || (both && s.slot === slot.twin));
  const on = robot.slots.find((s) => s.slot === slot.id);
  if (!on) return null;
  const bare = slots.every((s) => s.from === "");
  const original = slots.every((s) => s.from === s.original);
  const trying = (choice: string) => {
    const point = () => { onTry({ field: slot.id, choice, bothSides: both }); };
    const away = () => { onTry(undefined); };
    return { onPointerEnter: point, onPointerLeave: away, onFocus: point, onBlur: away };
  };
  return (
    <section className="picker" aria-label={slot.label}>
      <header className="picker__head">
        <h2 className="picker__title">{slot.label}</h2>
        <p className="picker__now">
          {on.from !== "" ? `From ${on.from}` : on.original === "" ? "Nothing fitted" : "Removed"}
          {on.from !== on.original && on.original !== "" && `, was ${on.original}`}
        </p>
        <p className="picker__now">{slot.job}</p>
      </header>
      {slot.twin !== null && (
        <Checkbox id="both-sides" checked={bothSides} onCheckedChange={onBothSides}>
          Apply to both sides
        </Checkbox>
      )}
      <div className="picker__tiles">
        {slot.from.map((fighter) => (
          <Button
            key={fighter}
            id={`fit-${fighter}`}
            variant="tile"
            className="tile"
            selected={on.from === fighter}
            aria-current={on.from === fighter ? "true" : undefined}
            onClick={() => void studio.setPart(slot.id, fighter, both)}
            {...trying(fighter)}
          >
            <Picture
              name={`${fighter}/${slot.id}`}
              className="tile__picture"
              draw={() => shop.pictures.part(fighter, slot.id)}
            />
            <span className="tile__name">{fighter}</span>
            {fighter === on.original && <span className="tile__note">Original</span>}
          </Button>
        ))}
      </div>
      <div className="buttons">
        <Button id="remove-part" icon={"\uE738"} disabled={bare} onClick={() => void studio.setPart(slot.id, "", both)} {...trying("")}>
          Remove part
        </Button>
        <Button id="original-part" icon={"\uE7A7"} disabled={original} onClick={() => void studio.resetPart(slot.id, both)}>
          Put back original
        </Button>
      </div>
    </section>
  );
}

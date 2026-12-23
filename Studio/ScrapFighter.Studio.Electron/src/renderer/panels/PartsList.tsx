import { Button } from "@mindattic/electron-react";
import { useEffect, useRef } from "react";
import type { Catalog, RobotState } from "../host";

export interface PartsListProps {
  readonly catalog: Catalog;
  readonly robot: RobotState;
  readonly selected: string | undefined;
  readonly also: string | undefined;
  readonly hovered: string | undefined;
  readonly onSelect: (slot: string) => void;
  readonly onHover: (slot: string | undefined) => void;
}

/** Every slot from head to foot and the fighter its part comes off. */
export function PartsList({ catalog, robot, selected, also, hovered, onSelect, onHover }: PartsListProps) {
  const list = useRef<HTMLDivElement>(null);
  const bySlot = new Map(robot.slots.map((slot) => [slot.slot, slot]));

  useEffect(() => {
    if (selected !== undefined) list.current?.querySelector(`#slot-${selected}`)?.scrollIntoView({ block: "nearest" });
  }, [selected]);

  return (
    <div className="parts" ref={list} onPointerLeave={() => { onHover(undefined); }}>
      {catalog.groups.map((group) => (
        <section key={group} aria-label={group}>
          <h2 className="heading">{group}</h2>
          {catalog.slots
            .filter((slot) => slot.group === group)
            .map(({ id, label }) => {
              const { from = "", original = "" } = bySlot.get(id) ?? {};
              const state = from === original ? "" : from === "" ? " parts__from--off" : " parts__from--swapped";
              return (
                <Button
                  key={id}
                  id={`slot-${id}`}
                  variant="tool"
                  size="sm"
                  className={`parts__row${id === also ? " parts__row--also" : ""}${id === hovered ? " parts__row--hovered" : ""}`}
                  aria-current={id === selected ? "true" : undefined}
                  onClick={() => { onSelect(id); }}
                  onPointerEnter={() => { onHover(id); }}
                >
                  <span className="parts__label">{label}</span>
                  <span className={`parts__from${state}`}>{from !== "" ? from : original === "" ? "None" : "Removed"}</span>
                </Button>
              );
            })}
        </section>
      ))}
    </div>
  );
}

import { Button, Range, usePersistedState } from "@mindattic/electron-react";
import { Viewport3D, type Viewport3DHandle, type ViewportLabel, type ViewportPoint } from "@mindattic/electron-react/viewport3d";
import { useEffect, useLayoutEffect, useMemo, useRef, useState } from "react";
import type { Box3 } from "three";
import type { RobotState, SlotInfo } from "./host";
import { follow, Stage } from "./scene/Stage";
import type { PartStore } from "./scene/partMeshes";

export interface StageViewProps {
  readonly store: PartStore;
  readonly robot: RobotState;
  readonly slots: readonly SlotInfo[];
  /** Goes up each time another robot comes onto the bench. */
  readonly arrival: number;
  readonly picked: ReadonlySet<string>;
  readonly hovered: string | undefined;
  readonly onSelect: (slot: string | undefined) => void;
  readonly onHover: (slot: string | undefined) => void;
}

const FRONT = { x: -0.42, y: 0.1, z: 1 };
/** Room round the robot, and the share of its height kept clear under it for the controls. */
const MARGIN = 1.08;
const BELOW = 0.14;
const MOVE_MS = 350;

function clear(box: Box3): Box3 {
  if (!box.isEmpty()) box.min.y -= (box.max.y - box.min.y) * BELOW;
  return box;
}

/** The robot in 3D, and the controls for how it is shown. */
export function StageView({ store, robot, slots, arrival, picked, hovered, onSelect, onHover }: StageViewProps) {
  const view = useRef<Viewport3DHandle>(null);
  const stage = useMemo(() => new Stage(store), [store]);
  const [guard, setGuard] = usePersistedState("studio.guard", true);
  const [names, setNames] = usePersistedState("studio.names", false);
  const [spread, setSpread] = useState(0);
  const [assembling, setAssembling] = useState(false);
  const [pointer, setPointer] = useState<ViewportPoint>();
  const arrived = useRef<number>(undefined);

  const frame = (ms: number) => {
    const box = clear(stage.bounds());
    if (!box.isEmpty()) view.current?.frame(box, { direction: FRONT, margin: MARGIN, ms });
  };

  useEffect(() => {
    stage.draw = () => view.current?.requestRender();
    stage.onAssembling = setAssembling;
    stage.onSpread = (before, after) => {
      const now = view.current?.view();
      const camera = view.current?.camera;
      if (now && camera) view.current?.setView(follow(now, clear(before), clear(after), camera.fov, camera.aspect));
    };
    return () => {
      stage.dispose();
    };
  }, [stage]);

  useLayoutEffect(() => {
    const fresh = arrived.current !== arrival;
    const first = arrived.current === undefined;
    arrived.current = arrival;
    stage.setParts(robot.parts, fresh);
    if (fresh) frame(first ? 0 : MOVE_MS);
    // eslint-disable-next-line react-hooks/exhaustive-deps -- `frame` only reads refs and the stage.
  }, [stage, robot.parts, arrival]);
  useEffect(() => { stage.setGuard(guard); }, [stage, guard]);
  useEffect(() => { stage.setSpread(spread / 100); }, [stage, spread]);
  useEffect(() => { stage.setPicked(picked, hovered); }, [stage, picked, hovered, robot.parts]);

  const labelOf = (slot: string) => slots.find((s) => s.id === slot)?.label ?? slot;
  const labels = useMemo(
    (): ViewportLabel[] =>
      names
        ? robot.parts.flatMap(({ slot }) => {
            const position = stage.labelAt(slot);
            return position ? [{ id: slot, position, content: slots.find((s) => s.id === slot)?.label ?? slot }] : [];
          })
        : [],
    // The stage hands out live positions, so the labels follow; they are listed again when the parts change.
    [names, robot.parts, slots, stage],
  );

  const under = hovered !== undefined && pointer ? robot.parts.find((part) => part.slot === hovered) : undefined;
  return (
    <div className="stage">
      <Viewport3D
        handle={view}
        id="stage"
        className="stage__view"
        label="The robot"
        objects={stage.objects}
        labels={labels}
        fov={34}
        background="radial-gradient(ellipse 75% 70% at 50% 46%, var(--stage-glow), var(--stage-edge))"
        keyboard
        onTap={(at) => { onSelect(stage.slotOf(at.pick()[0]?.object)); }}
        onDoubleTap={(at) => {
          const slot = stage.slotOf(at.pick()[0]?.object);
          if (slot !== undefined) view.current?.frame(stage.bounds(slot), { direction: FRONT, margin: 2, ms: MOVE_MS });
        }}
        onHover={(at) => {
          setPointer(at && { x: at.x, y: at.y });
          onHover(at && stage.slotOf(at.pick()[0]?.object));
        }}
        onKeyDown={(event) => {
          // The kit's Home frames every object from its own angle; this one is the Studio's.
          if (event.key !== "Home") return;
          event.preventDefault();
          frame(MOVE_MS);
        }}
      />
      {under && pointer && (
        <div className="stage__tip" style={{ transform: `translate(${String(pointer.x + 16)}px, ${String(pointer.y + 14)}px)` }}>
          <strong>{labelOf(under.slot)}</strong>
          <span>{under.from}</span>
        </div>
      )}
      {robot.parts.length === 0 && (
        <p className="stage__empty">Every part is off. Pick a slot on the left to fit one, or reassemble the robot.</p>
      )}
      <div className="controls" role="toolbar" aria-label="View">
        <Button id="assemble" icon={"\uE768"} disabled={assembling || robot.parts.length === 0} onClick={() => { setSpread(0); stage.assemble(); }}>
          Assemble
        </Button>
        <span className="controls__spread">
          <span>Assembled</span>
          <Range id="spread" aria-label="Exploded view" value={spread} formatValue={(v) => `${String(v)}% apart`} onValueChange={setSpread} />
          <span>Exploded</span>
        </span>
        <span className="controls__pair" role="group" aria-label="Pose">
          <Button id="pose-guard" preset="MaPillToggle" pressed={guard} onPressedChange={() => { setGuard(true); }}>
            On guard
          </Button>
          <Button id="pose-down" preset="MaPillToggle" pressed={!guard} onPressedChange={() => { setGuard(false); }}>
            Hands down
          </Button>
        </span>
        <Button id="names" preset="MaPillToggle" pressed={names} onPressedChange={setNames}>
          Names
        </Button>
        <Button id="reset-view" variant="tool" onClick={() => { frame(MOVE_MS); }} title="Show the whole robot from the front (Home)">
          Reset view
        </Button>
      </div>
    </div>
  );
}

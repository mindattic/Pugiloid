import { confirm, Spinner, TabStrip, usePersistedState, useShortcut } from "@mindattic/electron-react";
import { ConnectionBanner } from "@mindattic/electron-shell";
import { useMemo, useState } from "react";
import { host } from "./host";
import { PartPicker } from "./panels/PartPicker";
import { PartsList } from "./panels/PartsList";
import { RobotBar } from "./panels/RobotBar";
import { RobotsPanel } from "./panels/RobotsPanel";
import { StatsPanel } from "./panels/StatsPanel";
import { TraitPicker } from "./panels/TraitPicker";
import { TraitsList } from "./panels/TraitsList";
import { WholeRobot } from "./panels/WholeRobot";
import { StageView } from "./StageView";
import { useLeave } from "./useLeave";
import { useShop } from "./useShop";
import { useStudio } from "./useStudio";
import { useTry, type Candidate } from "./useTry";

/** The window: the robot's bar, its parts or the saved robots, the robot itself, and what can go in the slot picked. */
export function StudioFrame() {
  const catalog = host.useHostState("studio.catalog");
  const robot = host.useHostState("studio.robot");
  const library = host.useHostState("studio.library");
  const shop = useShop();
  const studio = useStudio();
  const { leave, question } = useLeave(robot, studio);
  const [tab, setTab] = useState("parts");
  const [selected, setSelected] = useState<string>();
  const [hovered, setHovered] = useState<string>();
  const [bothSides, setBothSides] = usePersistedState("studio.bothSides", true);
  const [candidate, setCandidate] = useState<Candidate>();
  const next = useTry(robot, candidate);
  const [arrival, setArrival] = useState(0);

  const slot = catalog?.slots.find((s) => s.id === selected);
  const trait = catalog?.traits.find((t) => t.id === selected);
  const twin = bothSides ? (slot?.twin ?? undefined) : undefined;
  const picked = useMemo(() => new Set([slot?.id, twin].filter((id) => id !== undefined)), [slot, twin]);
  const select = (id: string | undefined) => {
    setSelected(id);
    setCandidate(undefined);
  };

  /** Puts another robot on the bench, once the one there is safe. */
  const replace = async (load: () => Promise<boolean>) => {
    if (!(await leave())) return;
    if (!(await load())) return;
    setArrival((n) => n + 1);
    select(undefined);
  };
  const remove = async (file: string, name: string) => {
    const sure = await confirm({ title: `Delete ${name}?`, message: "Its file is deleted and can't be brought back.", confirmLabel: "Delete it" });
    if (sure) await studio.remove(file);
  };
  const fight = async () => {
    if ((robot?.dirty || robot?.file === null || studio.typing.current) && !(await studio.save())) return;
    await studio.fight();
  };

  useShortcut("Mod+Z", () => void studio.undo(), { enabled: robot?.undo != null });
  useShortcut(["Mod+Y", "Mod+Shift+Z"], () => void studio.redo(), { enabled: robot?.redo != null });
  useShortcut("Mod+S", () => void studio.save(), { allowInInputs: true });
  useShortcut("Delete", () => { if (slot) void studio.setPart(slot.id, "", bothSides); }, { enabled: slot !== undefined });
  useShortcut("Escape", () => { select(undefined); }, { enabled: selected !== undefined && question === undefined });

  return (
    <div className="ma-shell studio">
      <ConnectionBanner />
      {catalog && robot && shop ? (
        <>
          <RobotBar robot={robot} studio={studio} onFight={() => void fight()} />
          <main className="bench">
            <aside className="side side--left">
              <TabStrip
                label="Bench"
                selectedKey={tab}
                onSelectedKeyChange={setTab}
                items={[
                  { key: "parts", id: "tab-parts", label: "Parts" },
                  { key: "fighting", id: "tab-fighting", label: "Fighting" },
                  { key: "robots", id: "tab-robots", label: "Robots" },
                ]}
              />
              <div className="side__scroll">
                {tab === "parts" ? (
                  <PartsList
                    catalog={catalog}
                    robot={robot}
                    selected={selected}
                    also={twin}
                    hovered={hovered}
                    onSelect={select}
                    onHover={setHovered}
                  />
                ) : tab === "fighting" ? (
                  <TraitsList catalog={catalog} robot={robot} studio={studio} selected={selected} onSelect={select} />
                ) : (
                  <RobotsPanel
                    catalog={catalog}
                    library={library}
                    robot={robot}
                    shop={shop}
                    onNew={(fighter) => void replace(() => studio.create(fighter))}
                    onOpen={(file) => void replace(() => studio.open(file))}
                    onDuplicate={(file) => void studio.duplicate(file)}
                    onDelete={(file, name) => void remove(file, name)}
                  />
                )}
              </div>
            </aside>
            <StageView
              store={shop.store}
              robot={robot}
              slots={catalog.slots}
              arrival={arrival}
              picked={picked}
              hovered={hovered}
              onSelect={(id) => {
                select(id);
                if (id !== undefined) setTab("parts");
              }}
              onHover={setHovered}
            />
            <aside className="side side--right">
              <div className="side__scroll">
                {slot ? (
                  <PartPicker slot={slot} robot={robot} shop={shop} studio={studio} bothSides={bothSides} onBothSides={setBothSides} onTry={setCandidate} />
                ) : trait ? (
                  <TraitPicker trait={trait} robot={robot} studio={studio} onTry={setCandidate} />
                ) : (
                  <section className="picker">
                    <h2 className="picker__title">Pick a part</h2>
                    <p className="note">Click one on the robot or in the list to swap it for another fighter&apos;s, or take it off. The Fighting tab says how it fights.</p>
                  </section>
                )}
              </div>
              <StatsPanel catalog={catalog} robot={robot} next={next} />
              <WholeRobot robot={robot} studio={studio} />
            </aside>
          </main>
        </>
      ) : (
        <div className="loading">
          <Spinner label="Building the parts" />
        </div>
      )}
      {question}
    </div>
  );
}

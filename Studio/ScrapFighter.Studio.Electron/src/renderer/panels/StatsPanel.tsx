import type { Catalog, Readout, RobotState } from "../host";
import { likeness, sentence } from "../words";

const LOW = 70;
const HIGH = 135;
const at = (value: number) => Math.min(100, Math.max(0, ((value - LOW) / (HIGH - LOW)) * 100));

function change(by: number): string {
  if (Math.abs(by) < 0.05) return "";
  return `${by > 0 ? "+" : "\u2212"}${Math.abs(by).toFixed(1)}`;
}

/** The same numbers the game's workshop shows: five stats, marked at 100, and how hard it is. `next` is with what's pointed at fitted. */
export function StatsPanel({ catalog, robot, next }: { catalog: Catalog; robot: RobotState; next: Readout | undefined }) {
  const now = robot.readout;
  const then = next ?? now;
  return (
    <section className="stats" aria-label="Stats">
      <h2 className="heading">Stats</h2>
      {catalog.stats.map((name, i) => {
        const before = now.stats[i] ?? 100;
        const after = then.stats[i] ?? 100;
        const by = after - before;
        return (
          <div key={name} className="stat">
            <span className="stat__name">{sentence(name)}</span>
            <span className="stat__bar">
              <span className="stat__fill" style={{ width: `${String(at(Math.min(before, after)))}%` }} />
              <span
                className={`stat__change${by < 0 ? " stat__change--less" : ""}`}
                style={{ left: `${String(at(Math.min(before, after)))}%`, width: `${String(Math.abs(at(after) - at(before)))}%` }}
              />
              <span className="stat__even" style={{ left: `${String(at(100))}%` }} />
            </span>
            <span className="stat__value">{Math.round(after)}</span>
            <span className={`stat__by${by < 0 ? " stat__by--less" : ""}`}>{change(by)}</span>
          </div>
        );
      })}
      <p id="difficulty" className="stats__hard">
        <span>
          Difficulty <strong>{then.grade}</strong>, {likeness(then.about)}
        </span>
        <span className={`stat__by${then.difficulty < now.difficulty ? " stat__by--less" : ""}`}>{change(then.difficulty - now.difficulty)}</span>
      </p>
    </section>
  );
}

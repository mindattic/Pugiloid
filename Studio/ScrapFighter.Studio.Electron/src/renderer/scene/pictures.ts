import { renderToPng } from "@mindattic/electron-react/viewport3d";
import { Vector3, type Vector3Like } from "three";
import type { PlacedPart } from "../host";
import { stemOf } from "./layout";
import { outlineMaterial } from "./metal";
import { partMesh, type PartStore } from "./partMeshes";

/** The side each part is best seen from; the rest are seen from the front, a little to one side. */
const FROM: Readonly<Record<string, Vector3Like>> = {
  Fist: { x: 0.75, y: 0.5, z: -1 },
  Tricep: { x: 0.6, y: 0.2, z: -1 },
  Foot: { x: 0.9, y: 0.6, z: 1 },
};
const FRONT: Vector3Like = { x: -0.5, y: 0.22, z: 1 };

const partOutline = outlineMaterial(2.2);
const robotOutline = outlineMaterial(1.1);

async function picture(meshes: ReturnType<typeof partMesh>[], width: number, height: number, direction: Vector3Like, margin: number) {
  try {
    const png = await renderToPng(meshes, { width, height, direction, margin, fov: 34 });
    return URL.createObjectURL(png);
  } finally {
    for (const mesh of meshes) mesh.material.dispose();
  }
}

/** Pictures of single parts and of whole robots, each drawn once. */
export class Pictures {
  private readonly parts = new Map<string, Promise<string>>();
  private readonly robots = new Map<string, Promise<string>>();

  constructor(private readonly store: PartStore) {}

  part(from: string, slot: string): Promise<string> | undefined {
    const key = `${from}/${slot}`;
    const known = this.parts.get(key);
    if (known) return known;
    const geometry = this.store.get(from, slot);
    if (!geometry) return undefined;
    const drawn = picture([partMesh(geometry, partOutline)], 288, 216, FROM[stemOf(slot)] ?? FRONT, 1);
    this.parts.set(key, drawn);
    return drawn;
  }

  /** `key` names the robot as it is now, so a changed one is drawn again. */
  robot(key: string, load: () => Promise<readonly PlacedPart[]>): Promise<string> {
    const known = this.robots.get(key);
    if (known) return known;
    const drawn = load().then((parts) => {
      const meshes = parts.flatMap((part) => {
        const geometry = this.store.get(part.from, part.slot);
        if (!geometry) return [];
        const mesh = partMesh(geometry, robotOutline);
        const [px = 0, py = 0, pz = 0, qx = 0, qy = 0, qz = 0, qw = 1, sx = 1, sy = 1, sz = 1] = part.guard;
        mesh.position.set(px, py, pz);
        mesh.quaternion.set(qx, qy, qz, qw);
        mesh.scale.set(sx, sy, sz);
        return [mesh];
      });
      if (meshes.length === 0) return "";
      return picture(meshes, 240, 300, new Vector3(-0.35, 0.08, 1), 0.98);
    });
    this.robots.set(key, drawn);
    return drawn;
  }
}

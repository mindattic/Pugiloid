import { markDecor } from "@mindattic/electron-react/viewport3d";
import { BufferAttribute, BufferGeometry, Mesh, type Material } from "three";
import type { PartMesh } from "../host";
import { metalMaterial, type MetalMaterial } from "./metal";

function bytes(base64: string): Uint8Array<ArrayBuffer> {
  return Uint8Array.from(atob(base64), (c) => c.charCodeAt(0));
}

const floats = (base64: string) => new Float32Array(bytes(base64).buffer);

/** A value per triangle, repeated for its three corners. */
function perCorner<A extends Float32Array | Uint8Array>(values: A, into: A): A {
  for (let corner = 0; corner < into.length / 3; corner++) {
    const from = Math.floor(corner / 3) * 3;
    for (let k = 0; k < 3; k++) into[corner * 3 + k] = values[from + k] ?? 0;
  }
  return into;
}

export function partGeometry(mesh: PartMesh): BufferGeometry {
  const corners = mesh.triangles * 9;
  return new BufferGeometry()
    .setAttribute("position", new BufferAttribute(floats(mesh.positions), 3))
    .setAttribute("outline", new BufferAttribute(floats(mesh.outline), 3))
    .setAttribute("normal", new BufferAttribute(perCorner(floats(mesh.normals), new Float32Array(corners)), 3))
    .setAttribute("metal", new BufferAttribute(perCorner(bytes(mesh.materials), new Uint8Array(corners)), 3, true));
}

export type PartMesh3D = Mesh<BufferGeometry, MetalMaterial>;

/** A part to put in a scene: the metal with its outline inside it, which is drawn but never picked. */
export function partMesh(geometry: BufferGeometry, outline: Material): PartMesh3D {
  const mesh = new Mesh(geometry, metalMaterial());
  mesh.add(markDecor(new Mesh(geometry, outline)));
  return mesh;
}

/** Every fighter's part geometry, by the fighter it comes off and its slot. Loaded once and kept. */
export class PartStore {
  private readonly geometries = new Map<string, BufferGeometry>();

  add(fighter: string, meshes: readonly PartMesh[]): void {
    for (const mesh of meshes) this.geometries.set(`${fighter}/${mesh.slot}`, partGeometry(mesh));
  }

  get(fighter: string, slot: string): BufferGeometry | undefined {
    return this.geometries.get(`${fighter}/${slot}`);
  }
}

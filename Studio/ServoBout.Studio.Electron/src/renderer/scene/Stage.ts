import { frameBox, markDecor, type CameraView } from "@mindattic/electron-react/viewport3d";
import { Box3, Euler, Group, Matrix4, Quaternion, Vector3, type BufferGeometry, type Object3D } from "three";
import type { PlacedPart } from "../host";
import { floor } from "./floor";
import { apart, approach, stemOf } from "./layout";
import { outlineMaterial } from "./metal";
import { partMesh, type PartMesh3D, type PartStore } from "./partMeshes";

interface Placement {
  readonly position: Vector3;
  readonly rotation: Quaternion;
  readonly scale: Vector3;
}

interface Piece {
  readonly slot: string;
  readonly mesh: PartMesh3D;
  readonly label: Vector3;
  part: PlacedPart;
  guard: Placement;
  down: Placement;
  /** Seconds until it sets off in an assembly; undefined when it isn't in one. */
  flight: number | undefined;
}

/** How fast things settle: the share left after a second is e to the minus this. */
const SETTLE = 13;
const FLASH_FADE = 5;
/** Assembling: seconds between one part and the next (both sides go together), and in the air. */
const NEXT_PART = 0.14;
const FLIGHT = 0.42;
const FLIGHT_FROM = 1.5;
const SPIN = new Quaternion().setFromEuler(new Euler(0.7, 1.1, 0.4));

function placement(ten: readonly number[]): Placement {
  const at = (i: number) => ten[i] ?? 0;
  return {
    position: new Vector3(at(0), at(1), at(2)),
    rotation: new Quaternion(at(3), at(4), at(5), at(6)),
    scale: new Vector3(at(7), at(8), at(9)),
  };
}

/** Moves a number toward another, landing on it. */
function settle(from: number, to: number, share: number): number {
  const next = from + (to - from) * share;
  return Math.abs(to - next) < 0.0005 ? to : next;
}

/**
 * The robot on the turntable. It is told what to show (parts, pose, how far apart, what is picked) and moves there,
 * drawing only while something is still moving.
 */
export class Stage {
  /** What a Viewport3D shows. */
  readonly objects: readonly Object3D[];
  /** Draws a frame. */
  draw: () => void = () => undefined;
  /** The space the robot fills changed while it came apart. */
  onSpread: (before: Box3, after: Box3) => void = () => undefined;
  onAssembling: (assembling: boolean) => void = () => undefined;

  private readonly robot = new Group();
  private readonly outline = outlineMaterial();
  private readonly pieces = new Map<string, Piece>();
  private poseShown = 1;
  private poseWanted = 1;
  private spreadShown = 0;
  private spreadWanted = 0;
  private selected: ReadonlySet<string> = new Set();
  private hovered: string | undefined;
  private clock = 0;
  private assembling = false;
  private frame = 0;
  private last = 0;

  constructor(private readonly store: PartStore) {
    this.objects = [markDecor(floor()), this.robot];
  }

  dispose(): void {
    cancelAnimationFrame(this.frame);
    for (const piece of this.pieces.values()) piece.mesh.material.dispose();
    this.outline.dispose();
  }

  /** Shows these parts. One that is new on the robot seats itself from a little way out; `fresh` is another robot altogether. */
  setParts(parts: readonly PlacedPart[], fresh: boolean): void {
    this.endAssembly();
    const wanted = new Set(parts.map((part) => part.slot));
    for (const [slot, piece] of this.pieces) if (!wanted.has(slot)) this.remove(piece);
    for (const part of parts) {
      const geometry = this.store.get(part.from, part.slot);
      if (!geometry) continue;
      const before = this.pieces.get(part.slot);
      if (before?.part.from === part.from) {
        before.part = part;
        before.guard = placement(part.guard);
        before.down = placement(part.down);
      } else {
        if (before) this.remove(before);
        this.add(part, geometry, fresh);
      }
    }
    this.paint();
    this.wake();
  }

  setGuard(guard: boolean): void {
    this.poseWanted = guard ? 1 : 0;
    this.wake();
  }

  /** 0 is assembled, 1 fully apart. */
  setSpread(spread: number): void {
    this.spreadWanted = spread;
    this.wake();
  }

  setPicked(selected: ReadonlySet<string>, hovered: string | undefined): void {
    this.selected = selected;
    this.hovered = hovered;
    this.paint();
    this.draw();
  }

  /** Plays the robot being put together, in the game's order: lower parts first, both sides at once. */
  assemble(): void {
    const steps = new Map<string, Piece[]>();
    const inOrder = [...this.pieces.values()].sort((a, b) => a.part.order - b.part.order);
    for (const piece of inOrder) {
      const key = `${String(piece.part.order)} ${stemOf(piece.slot)}`;
      steps.set(key, [...(steps.get(key) ?? []), piece]);
    }
    if (steps.size === 0) return;
    this.clock = 0;
    [...steps.values()].forEach((step, i) => {
      for (const piece of step) piece.flight = i * NEXT_PART;
    });
    this.assembling = true;
    this.onAssembling(true);
    this.wake();
  }

  /** The slot whose part this object is. */
  slotOf(object: Object3D | undefined): string | undefined {
    for (const piece of this.pieces.values()) if (piece.mesh === object) return piece.slot;
    return undefined;
  }

  /** Where a slot's name goes, under its part; kept up to date as the part moves. */
  labelAt(slot: string): Vector3 | undefined {
    return this.pieces.get(slot)?.label;
  }

  /** The space the robot takes up once everything has settled. */
  bounds(slot?: string): Box3 {
    const pieces = slot === undefined ? [...this.pieces.values()] : [this.pieces.get(slot)].filter((p) => p !== undefined);
    return this.boundsAt(this.spreadWanted, pieces);
  }

  private add(part: PlacedPart, geometry: BufferGeometry, fresh: boolean): void {
    const mesh = partMesh(geometry, this.outline);
    geometry.computeBoundingBox();
    const piece: Piece = {
      slot: part.slot,
      mesh,
      label: new Vector3(),
      part,
      guard: placement(part.guard),
      down: placement(part.down),
      flight: undefined,
    };
    const target = this.target(piece, this.poseShown, this.spreadShown);
    mesh.position.copy(target.position);
    mesh.quaternion.copy(target.rotation);
    mesh.scale.copy(target.scale);
    if (!fresh) {
      mesh.position.addScaledVector(approach(part.slot), 0.35);
      mesh.material.uniforms.flash.value = 1;
    }
    this.pieces.set(part.slot, piece);
    this.robot.add(mesh);
  }

  private remove(piece: Piece): void {
    this.robot.remove(piece.mesh);
    piece.mesh.material.dispose();
    this.pieces.delete(piece.slot);
  }

  private target(piece: Piece, pose: number, spread: number): Placement {
    const { guard, down } = piece;
    return {
      position: down.position.clone().lerp(guard.position, pose).addScaledVector(apart(piece.slot), spread),
      rotation: down.rotation.clone().slerp(guard.rotation, pose),
      scale: down.scale.clone().lerp(guard.scale, pose),
    };
  }

  private boundsAt(spread: number, pieces: readonly Piece[] = [...this.pieces.values()]): Box3 {
    const box = new Box3();
    for (const piece of pieces) {
      const { position, rotation, scale } = this.target(piece, this.poseWanted, spread);
      const { geometry } = piece.mesh;
      if (geometry.boundingBox)
        box.union(geometry.boundingBox.clone().applyMatrix4(new Matrix4().compose(position, rotation, scale)));
    }
    return box;
  }

  private paint(): void {
    for (const piece of this.pieces.values()) {
      const { picked } = piece.mesh.material.uniforms;
      picked.value = this.selected.has(piece.slot) ? 1 : piece.slot === this.hovered ? 0.45 : 0;
    }
  }

  private endAssembly(): void {
    if (!this.assembling) return;
    for (const piece of this.pieces.values()) {
      piece.flight = undefined;
      piece.mesh.visible = true;
    }
    this.assembling = false;
    this.onAssembling(false);
  }

  private wake(): void {
    if (this.frame !== 0) return;
    this.last = performance.now();
    this.frame = requestAnimationFrame(this.tick);
  }

  private readonly tick = (now: number): void => {
    const seconds = Math.min((now - this.last) / 1000, 0.05);
    this.last = now;
    const moving = this.step(seconds);
    this.draw();
    this.frame = moving ? requestAnimationFrame(this.tick) : 0;
  };

  /** Moves everything on; false once nothing moves. */
  private step(seconds: number): boolean {
    const share = 1 - Math.exp(-SETTLE * seconds);
    this.poseShown = settle(this.poseShown, this.poseWanted, share);
    this.stepSpread(share);
    this.clock += seconds;
    let moving = this.poseShown !== this.poseWanted || this.spreadShown !== this.spreadWanted;
    for (const piece of this.pieces.values()) {
      if (this.stepPiece(piece, seconds, share)) moving = true;
      this.stepLabel(piece);
    }
    if (this.assembling && [...this.pieces.values()].every((piece) => piece.flight === undefined)) this.endAssembly();
    return moving;
  }

  private stepSpread(share: number): void {
    const next = settle(this.spreadShown, this.spreadWanted, share);
    if (next === this.spreadShown) return;
    const before = this.boundsAt(this.spreadShown);
    const after = this.boundsAt(next);
    this.spreadShown = next;
    if (!before.isEmpty() && !after.isEmpty()) this.onSpread(before, after);
  }

  private stepLabel({ mesh, label }: Piece): void {
    mesh.updateMatrix();
    const box = mesh.geometry.boundingBox?.clone().applyMatrix4(mesh.matrix);
    if (box) box.getCenter(label).setY(box.min.y);
  }

  private stepPiece(piece: Piece, seconds: number, share: number): boolean {
    const { mesh } = piece;
    const { flash } = mesh.material.uniforms;
    const target = this.target(piece, this.poseShown, this.spreadShown);
    if (piece.flight !== undefined) {
      const t = (this.clock - piece.flight) / FLIGHT;
      mesh.visible = t > 0;
      // It picks up speed all the way in, so it lands with a snap.
      const left = 1 - Math.min(Math.max(t, 0), 1) ** 2;
      mesh.position.copy(target.position).addScaledVector(approach(piece.slot), FLIGHT_FROM * left);
      mesh.quaternion.copy(target.rotation).slerp(target.rotation.clone().multiply(SPIN), left);
      mesh.scale.copy(target.scale);
      if (t < 1) return true;
      piece.flight = undefined;
      flash.value = 1;
      return true;
    }
    const near = mesh.position.distanceToSquared(target.position) < 1e-8 && mesh.quaternion.angleTo(target.rotation) < 1e-3;
    if (near) {
      mesh.position.copy(target.position);
      mesh.quaternion.copy(target.rotation);
      mesh.scale.copy(target.scale);
    } else {
      mesh.position.lerp(target.position, share);
      mesh.quaternion.slerp(target.rotation, share);
      mesh.scale.lerp(target.scale, share);
    }
    flash.value = flash.value < 0.01 ? 0 : flash.value * Math.exp(-FLASH_FADE * seconds);
    return !near || flash.value > 0;
  }
}

/** The view that shows `after` as `view` showed `before`: from the same side, just as close and just as far off centre. */
export function follow(view: CameraView, before: Box3, after: Box3, fov: number, aspect: number): CameraView {
  const back = view.position.clone().sub(view.target);
  const distance = (box: Box3) => frameBox(box, fov, aspect, { direction: back })?.position.distanceTo(box.getCenter(new Vector3())) ?? 1;
  const ratio = distance(after) / distance(before);
  const off = view.target.clone().sub(before.getCenter(new Vector3())).multiplyScalar(ratio);
  const target = after.getCenter(new Vector3()).add(off);
  return { target, position: back.multiplyScalar(ratio).add(target) };
}

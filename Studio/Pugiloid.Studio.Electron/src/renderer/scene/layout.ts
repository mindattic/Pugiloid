import { Vector3 } from "three";

/** How far each part moves when the robot is pulled apart, in metres; x is out to the part's own side (the face plate has none and goes left). Nothing goes down: the floor is there. */
const APART: Readonly<Record<string, readonly [x: number, y: number, z: number]>> = {
  Head: [0, 1.04, 0],
  Plate: [0.46, 1.04, 0.3],
  Neck: [0, 0.86, 0],
  Torso: [0, 0.64, 0],
  Waist: [0, 0.4, 0],
  Pelvis: [0, 0.24, 0],
  Shoulder: [0.38, 0.68, 0],
  Bicep: [0.6, 0.42, 0],
  Tricep: [0.98, 0.42, 0],
  Fore: [0.7, 0, 0],
  Fist: [1.2, -0.2, 0],
  Thigh: [0.28, 0.32, 0],
  Knee: [0.66, 0.16, 0],
  Shin: [0.28, 0.18, 0],
  Ankle: [0.66, 0.06, 0],
  Foot: [0.3, 0, 0],
};

/** A slot's part without its side: Bicep0 is Bicep. */
export const stemOf = (slot: string): string => slot.replace(/[01]$/, "");

export function apart(slot: string): Vector3 {
  const [x, y, z] = APART[stemOf(slot)] ?? [0, 0, 0.6];
  return new Vector3(slot.endsWith("0") ? -x : x, y, z);
}

/** Which way a part flies in from: outward and a little toward the viewer, so none crosses the body. */
export function approach(slot: string): Vector3 {
  const from = apart(slot);
  const side = slot.endsWith("0") ? -1 : slot.endsWith("1") ? 1 : 0;
  from.x += side * 0.5;
  from.z += side === 0 ? 0.9 : 0.35;
  return from.normalize();
}

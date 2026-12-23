import { CircleGeometry, Mesh, ShaderMaterial, type Object3D } from "three";

const vertex = /* glsl */ `
  varying vec2 vAt;
  void main() {
    vAt = position.xy;
    gl_Position = projectionMatrix * modelViewMatrix * vec4(position, 1.0);
  }
`;

// A dark turntable: a lit rim, a fainter ring inside, marks every ten degrees, and the robot's shadow in the middle.
const fragment = /* glsl */ `
  varying vec2 vAt;
  float line(float distance, float width) {
    float soft = fwidth(distance) + 0.0005;
    return 1.0 - smoothstep(width - soft, width + soft, abs(distance));
  }
  void main() {
    float r = length(vAt);
    float turn = atan(vAt.y, vAt.x) / 6.2831853;
    float inside = 1.0 - smoothstep(1.15, 1.17, r);
    float glow = (0.05 + 0.12 * smoothstep(0.2, 1.15, r)) * inside;
    float rim = line(r - 1.15, 0.006) * 0.75 + line(r - 0.78, 0.003) * 0.28;
    float mark = fract(turn * 36.0 + 0.5) - 0.5;
    float marks = line(mark / 36.0 * 6.2831853 * r, 0.004) * step(1.05, r) * step(r, 1.13) * 0.55;
    float shadow = 1.0 - 0.85 * exp(-dot(vAt * vec2(1.9, 2.3), vAt * vec2(1.9, 2.3)));
    float light = max(glow * shadow, max(rim, marks));
    float outside = 0.10 * (1.0 - smoothstep(1.15, 1.9, r)) * (1.0 - inside);
    float alpha = max(inside * 0.85, max(rim, outside));
    gl_FragColor = vec4(light + outside, 0.0, 0.0, alpha);
  }
`;

export function floor(): Object3D {
  const material = new ShaderMaterial({ vertexShader: vertex, fragmentShader: fragment, transparent: true, depthWrite: false });
  const mesh = new Mesh(new CircleGeometry(1.9, 96), material);
  mesh.rotation.x = -Math.PI / 2;
  mesh.renderOrder = -1;
  return mesh;
}

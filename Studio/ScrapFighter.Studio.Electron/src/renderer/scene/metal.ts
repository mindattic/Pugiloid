import { BackSide, Color, FrontSide, ShaderMaterial } from "three";

// The game's ScrapFighter/Metal shader for three.js: the same key, fill, highlight and rim in view space, in the same steps
// of red, and the same black hull behind. `picked` turns the metal from red to white-hot; `flash` is a part seating.

const metalVertex = /* glsl */ `
  attribute vec3 metal;
  varying vec3 vMetal;
  varying vec3 vNormal;
  varying vec3 vPosition;
  void main() {
    vec4 view = modelViewMatrix * vec4(position, 1.0);
    vMetal = metal;
    vNormal = normalMatrix * normal;
    vPosition = view.xyz;
    gl_Position = projectionMatrix * view;
  }
`;

const metalFragment = /* glsl */ `
  uniform float picked;
  uniform float flash;
  uniform vec3 hot;
  varying vec3 vMetal;
  varying vec3 vNormal;
  varying vec3 vPosition;
  const float STEPS = 11.0;
  void main() {
    vec3 n = normalize(vNormal);
    vec3 v = normalize(-vPosition);
    vec3 key = normalize(vec3(-0.45, 0.75, 0.5));
    vec3 back = normalize(vec3(0.85, 0.25, -0.35));
    float paint = vMetal.r, glow = vMetal.g, gloss = vMetal.b;
    float light = paint * (0.2 + 0.72 * max(dot(n, key), 0.0) + 0.34 * max(n.z, 0.0));
    light += gloss * 0.75 * pow(max(dot(n, normalize(key + v)), 0.0), 22.0);
    float rim = max(dot(n, back), 0.0);
    light += gloss * 0.5 * rim * rim;
    if (glow > 0.5) light = 1.0;
    light += flash * 0.55;
    light = floor(clamp(light, 0.09, 1.0) * STEPS + 0.5) / STEPS;
    gl_FragColor = vec4(light * mix(vec3(1.0, 0.0, 0.0), hot, picked), 1.0);
  }
`;

const outlineVertex = /* glsl */ `
  attribute vec3 outline;
  uniform float width;
  void main() {
    vec4 view = modelViewMatrix * vec4(position, 1.0);
    // The same width on screen near or far.
    view.xyz += normalize(normalMatrix * outline) * width * max(-view.z, 0.3);
    gl_Position = projectionMatrix * view;
  }
`;

const outlineFragment = /* glsl */ `
  void main() { gl_FragColor = vec4(0.0, 0.0, 0.0, 1.0); }
`;

/** The game's outline: this much of the distance to the camera. */
const OUTLINE = 0.0021;

export interface MetalMaterial extends ShaderMaterial {
  uniforms: { picked: { value: number }; flash: { value: number }; hot: { value: Color } };
}

export function metalMaterial(): MetalMaterial {
  return new ShaderMaterial({
    vertexShader: metalVertex,
    fragmentShader: metalFragment,
    side: FrontSide,
    uniforms: { picked: { value: 0 }, flash: { value: 0 }, hot: { value: new Color().setRGB(1, 0.86, 0.8) } },
  }) as unknown as MetalMaterial;
}

/** The black hull: back faces pushed out along the smoothed normals. `scale` widens it for a small picture. */
export function outlineMaterial(scale = 1): ShaderMaterial {
  return new ShaderMaterial({
    vertexShader: outlineVertex,
    fragmentShader: outlineFragment,
    side: BackSide,
    uniforms: { width: { value: OUTLINE * scale } },
  });
}

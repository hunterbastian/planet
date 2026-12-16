import * as THREE from 'three'
import { terrainSegments, terrainSize } from './land.ts'

export function createWater(depthMap: THREE.DataTexture) {
  const material = new THREE.ShaderMaterial({
    uniforms: {
      heights: { value: depthMap },
      time: { value: 0 },
      terrainSize: { value: terrainSize },
      samples: { value: terrainSegments + 1 },
      abyss: { value: new THREE.Color('#105d85') },
      ocean: { value: new THREE.Color('#187e9a') },
      shallows: { value: new THREE.Color('#4bcdbc') },
      foam: { value: new THREE.Color('#ecfff2') },
    },
    vertexShader: `
      varying vec2 surface;
      void main() {
        vec4 p = modelMatrix * vec4(position, 1.0);
        surface = p.xz;
        gl_Position = projectionMatrix * viewMatrix * p;
      }
    `,
    fragmentShader: `
      uniform float time, terrainSize, samples;
      uniform sampler2D heights;
      uniform vec3 abyss, ocean, shallows, foam;
      varying vec2 surface;

      float hash(vec2 p) {
        vec3 q = fract(vec3(p.xyx) * 0.1031);
        q += dot(q, q.yzx + 33.33);
        return fract((q.x + q.y) * q.z);
      }

      float noise(vec2 p) {
        vec2 id = floor(p), t = fract(p);
        t = t * t * (3.0 - 2.0 * t);
        return mix(mix(hash(id), hash(id + vec2(1.0, 0.0)), t.x),
                   mix(hash(id + vec2(0.0, 1.0)), hash(id + 1.0), t.x), t.y);
      }

      void main() {
        vec2 p = surface;
        vec2 uv = vec2(p.x, -p.y) / terrainSize + 0.5;
        float h = texture2D(heights, (uv * (samples - 1.0) + 0.5) / samples).r * 8.4 - 4.2;
        float d = max(0.0, -h);
        float current = noise(p * 0.25 + vec2(time * 0.06, 0.0));
        float ripple = sin(p.x * 0.8 + p.y * 3.85 + current * 5.5 - time * 1.25);
        float crosswave = sin(p.x * -0.92 + p.y * 1.8 + current * 3.1 + time * 0.78);
        vec3 col = mix(shallows, ocean, smoothstep(0.12, 3.75, d));
        col = mix(col, abyss, smoothstep(19.0, 39.0, length(p * vec2(0.94, 1.0))));
        col *= 0.96 + 0.08 * current + 0.012 * (ripple + crosswave);
        float wave = 0.5 + 0.5 * sin(d * 16.0 + time * 1.8 + ripple * 0.56 + crosswave * 0.4);
        float shore = (1.0 - smoothstep(0.04, 0.23, d)) * 0.70;
        float rings = smoothstep(0.82, 0.97, wave) * (1.0 - smoothstep(0.25, 1.32, d));
        rings *= 0.44 + 0.56 * smoothstep(-0.68, 0.7, crosswave);
        float shimmer = noise(p * vec2(0.63, 1.27) + vec2(2.7, time * 0.19));
        float glint = smoothstep(0.78, 0.99, ripple) * smoothstep(0.57, 0.88, shimmer);
        col = mix(col, foam, min(0.9, shore + rings * 0.62 + glint * 0.25));
        gl_FragColor = vec4(col, 1.0);
        #include <tonemapping_fragment>
        #include <colorspace_fragment>
      }
    `,
  })
  const geometry = new THREE.PlaneGeometry(180, 180)
  geometry.rotateX(-Math.PI / 2)
  const mesh = new THREE.Mesh(geometry, material)
  return { mesh, update: (time: number) => { material.uniforms.time.value = time } }
}

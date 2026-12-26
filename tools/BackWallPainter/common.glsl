// Shared by the three pictures. A picture is 48 wide and 5 tall (tank units), and its left edge
// meets its right edge: anything random is looked up on a cylinder (Wrap), so it repeats exactly.
const float PI = 3.14159265;
const float WIDE = 48.0;
uniform float uSeed;
float Hash1(float n) { return fract(sin(n * 127.1 + 311.7) * 43758.5453); }
float Hash2(vec2 p) { p = fract(p * vec2(0.1031, 0.1030)); p += dot(p, p.yx + 33.33); return fract((p.x + p.y) * p.x * 7.13 + p.y * 3.7); }
float Hash3(vec3 p) { p = fract(p * 0.1031); p += dot(p, p.zyx + 31.32); return fract((p.x + p.y) * p.z); }
float Noise(vec3 x) {
  vec3 i = floor(x), f = fract(x); f = f * f * f * (f * (f * 6.0 - 15.0) + 10.0);
  return mix(mix(mix(Hash3(i), Hash3(i + vec3(1,0,0)), f.x), mix(Hash3(i + vec3(0,1,0)), Hash3(i + vec3(1,1,0)), f.x), f.y),
             mix(mix(Hash3(i + vec3(0,0,1)), Hash3(i + vec3(1,0,1)), f.x), mix(Hash3(i + vec3(0,1,1)), Hash3(i + vec3(1,1,1)), f.x), f.y), f.z);
}
const mat3 TURN = mat3(0.00, 0.80, 0.60, -0.80, 0.36, -0.48, -0.60, -0.48, 0.64);
float Fbm(vec3 p, int n) { float s = 0.0, a = 0.5, t = 0.0; for (int i = 0; i < n; i++) { s += a * Noise(p + 17.0 * float(i)); t += a; a *= 0.5; p = TURN * p * 2.03; } return s / t; }
vec3 Wrap(float x, float y) { float a = x / WIDE * 2.0 * PI, r = WIDE / (2.0 * PI); return vec3(r * cos(a) + 50.0, r * sin(a) + 50.0, y + 50.0); }
float Near(float x, float c) { float d = x - c; return d - WIDE * floor(d / WIDE + 0.5); } // the shortest way round

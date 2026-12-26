// Outer space: the Milky Way, a ringed giant and a blue world, over the surface of a moon.
const vec3 SUN = normalize(vec3(-0.82, 0.34, -0.38));

vec3 Stars(vec2 p, float crowd) {
  vec3 c = vec3(0.0);
  for (int l = 0; l < 5; l++) {
    float n = 120.0 * pow(1.9, float(l)); // cells round the picture: a whole number, so it repeats
    n = floor(n); float s = WIDE / n;
    vec2 g = p / s, id = floor(g);
    for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++) {
      vec2 k = id + vec2(i, j); k.x = mod(k.x, n);
      float h = Hash2(k + 91.0 * float(l) + 7.0);
      if (h > (l < 2 ? 0.45 : 0.4 + 0.5 * crowd)) continue;
      vec2 at = (id + vec2(i, j) + vec2(Hash2(k + 13.1 + float(l)), Hash2(k + 47.7 + float(l)))) * s;
      float r = length(p - at), m = pow(Hash2(k + 71.3), 7.0) * pow(0.62, float(l)) * 2.6 + 0.05;
      float w = 0.0042 + 0.006 * m;
      float tone = Hash2(k + 5.5);
      vec3 col = mix(vec3(1.0, 0.78, 0.55), vec3(0.65, 0.8, 1.0), smoothstep(0.1, 0.8, tone));
      c += col * m * (exp(-r * r / (w * w)) * 1.6 + 0.035 * m / (1.0 + pow(r / 0.012, 2.4)));
    }
  }
  return c;
}

float Craters(vec2 q, float n) { // q in moon metres, n cells round
  float s = WIDE / n, h = 0.0; vec2 g = q / s, id = floor(g);
  for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++) {
    vec2 k = id + vec2(i, j); vec2 kw = vec2(mod(k.x, n), k.y);
    float pick = Hash2(kw + n); if (pick > 0.62) continue;
    vec2 at = (k + 0.25 + 0.5 * vec2(Hash2(kw + 3.3 + n), Hash2(kw + 8.8 + n))) * s;
    float r = length(q - at) / (s * (0.16 + 0.3 * Hash2(kw + 2.2)));
    float bowl = r < 1.0 ? (r * r - 1.0) * 0.75 + 0.22 : 0.22 * exp(-(r - 1.0) * 3.2);
    h += bowl * s * 0.17 * smoothstep(2.6, 1.5, r);
  }
  return h;
}
float Ground(vec2 q) {
  vec3 w = Wrap(q.x, 0.0) + vec3(0.0, 0.0, q.y);
  float far = smoothstep(9.0, 26.0, q.y);
  float h = 0.5 * (Fbm(w * 0.35, 3) - 0.5) * (1.0 + 0.6 * far);
  float m = Fbm(w * vec3(0.55, 0.55, 0.2) + 9.0, 4);
  h += far * 1.25 * smoothstep(0.40, 0.85, m); // mountains on the skyline
  h += Craters(q, 18.0) * 0.9 + Craters(q + vec2(0.0, 3.7), 46.0) + Craters(q, 122.0) * 0.9 + Craters(q, 302.0) * 0.8;
  h += 0.035 * (Fbm(w * 7.0, 4) - 0.5);
  return h;
}
const float TILT = 0.044;
bool Moon(vec2 p, out vec3 col, out float dep) {
  bool hit = false; float base = 0.30;
  float near = min(0.0, (p.y - base - 0.6) / TILT), z = near, last = near;
  if (p.y > 3.3) return false;
  for (int i = 0; i < 150; i++) {
    float y = p.y - base - z * TILT;
    if (Ground(vec2(p.x, z)) > y) { hit = true; break; }
    last = z; z += 0.03 + (z - near) * 0.045; if (z > 32.0) break;
  }
  if (!hit) return false;
  for (int i = 0; i < 9; i++) { float m = 0.5 * (last + z); if (Ground(vec2(p.x, m)) > p.y - base - m * TILT) z = m; else last = m; }
  vec2 q = vec2(p.x, z); float e = 0.006 + z * 0.0012, h = Ground(q);
  vec3 n = normalize(vec3(h - Ground(q + vec2(e, 0)), e, h - Ground(q + vec2(0, e))));
  vec3 sun = normalize(vec3(-0.80, 0.30, -0.42));
  float sh = 1.0, t = 0.03;
  for (int i = 0; i < 26; i++) { vec3 s = vec3(q.x, h + 0.01, q.y) + sun * t; float d = s.y - Ground(s.xz); sh = min(sh, 14.0 * d / t + 0.4); if (sh < 0.0 || t > 6.0) break; t *= 1.24; }
  sh = clamp(sh, 0.0, 1.0);
  float a = 0.15 + 0.10 * (Fbm(Wrap(q.x, q.y) * 0.8, 4) - 0.5) + 0.06 * (Fbm(Wrap(q.x, q.y) * 14.0, 3) - 0.5);
  col = a * vec3(1.0, 0.96, 0.9) * (max(dot(n, sun), 0.0) * sh * 2.6 + 0.035 + 0.02 * n.y);
  dep = 0.95 - 0.55 * smoothstep(0.0, 26.0, z);
  return true;
}

// A lit ball. Gives its normal; the caller paints it.
bool Ball(vec2 d, float r, out vec3 n) { float q = dot(d, d) / (r * r); if (q > 1.0) return false; n = vec3(d / r, -sqrt(1.0 - q)); return true; }

float RingBand(float r) { // how solid the rings are at r planet radii
  if (r < 1.28 || r > 2.28) return 0.0;
  float a = 0.75 + 0.25 * sin(r * 40.0) * sin(r * 97.0 + 1.0) + 0.35 * (Noise(vec3(r * 46.0, 1.0, 1.0)) - 0.5);
  a *= smoothstep(1.28, 1.42, r) * (0.45 + 0.55 * smoothstep(1.48, 1.56, r)) * smoothstep(2.28, 2.24, r);
  a *= 1.0 - 0.94 * smoothstep(1.94, 1.955, r) * smoothstep(2.03, 2.015, r);
  return clamp(a, 0.0, 1.0);
}
vec3 Giant(vec2 d, float R, inout float cover, out float dep) {
  const float roll = 0.36, open = 0.27; vec3 col = vec3(0.0); cover = 0.0; dep = 0.3;
  d = mat2(cos(roll), -sin(roll), sin(roll), cos(roll)) * d;
  vec3 sun = vec3(mat2(cos(roll), -sin(roll), sin(roll), cos(roll)) * SUN.xy, SUN.z);
  vec3 axis = vec3(0.0, sqrt(1.0 - open * open), -open), n; // the pole leans a little towards us
  bool on = Ball(d * vec2(1.0, 1.06), R, n);
  if (on) {
    float lat = dot(n, axis); vec3 e1 = vec3(1, 0, 0), e2 = cross(axis, e1); float lon = atan(dot(n, e2), dot(n, e1));
    vec3 q = vec3(cos(lon), sin(lon), 0.0) * 1.6;
    float w = lat + 0.018 * (Fbm(vec3(q.xy * 3.0, lat * 9.0) + 4.0, 5) - 0.5) + 0.006 * (Fbm(vec3(q.xy * 12.0, lat * 40.0), 4) - 0.5);
    float b = Fbm(vec3(3.0, 5.0, w * 7.0), 3) * 0.6 + 0.4 * Fbm(vec3(9.0, 2.0, w * 26.0), 3);
    vec3 c = mix(vec3(0.60, 0.43, 0.27), vec3(0.93, 0.82, 0.62), smoothstep(0.3, 0.68, b));
    c = mix(c, vec3(0.55, 0.56, 0.52), 0.55 * smoothstep(0.7, 0.97, abs(lat)));
    float l = max(dot(n, sun), 0.0);
    // The rings' shadow across the cloud tops.
    float t = -dot(n, axis) / dot(sun, axis); vec3 s = n + sun * t;
    float shade = t > 0.0 ? 1.0 - 0.82 * RingBand(length(s)) : 1.0;
    col = c * (pow(l, 0.85) * shade * 1.35 * mix(0.55, 1.0, pow(-n.z, 0.5)) + 0.006); cover = smoothstep(1.0, 0.985, length(d * vec2(1.0, 1.06)) / R); dep = 0.3 + 0.35 * -n.z;
  }
  vec2 rp = vec2(d.x, d.y / open) / R; float rr = length(rp), a = RingBand(rr);
  bool front = d.y < 0.0;
  if (a > 0.0 && (front || !on)) {
    vec3 P = vec3(rp.x, 0.0, 0.0) + rp.y * vec3(0.0, open, sqrt(1.0 - open * open)); P *= 1.0;
    float along = dot(P, sun), miss = length(P - sun * along);
    float lit = along < 0.0 ? smoothstep(0.97, 1.03, miss) : 1.0;
    vec3 c = mix(vec3(0.62, 0.53, 0.42), vec3(0.95, 0.87, 0.74), Noise(vec3(rr * 17.0, 4.0, 2.0))) * (0.03 + 0.85 * lit);
    col = mix(col, c, a); cover = max(cover, a); if (front) dep = 0.7;
  }
  return col;
}
vec3 World(vec2 d, float R, inout float cover, out float dep) {
  vec3 n; float r = length(d) / R; cover = 0.0; dep = 0.3; vec3 col = vec3(0.0);
  vec3 sun = SUN;
  if (Ball(d, R, n)) {
    vec3 q = mat3(0.9, 0.3, -0.3, -0.38, 0.87, -0.3, 0.17, 0.39, 0.9) * n;
    vec3 warp = vec3(Fbm(q * 2.0 + 3.0, 4), Fbm(q * 2.0 + 8.0, 4), Fbm(q * 2.0 + 14.0, 4)) - 0.5;
    float land = Fbm(q * 1.5 + 21.0 + warp * 0.6, 7);
    vec3 sea = mix(vec3(0.012, 0.05, 0.16), vec3(0.03, 0.17, 0.27), smoothstep(0.42, 0.53, land));
    vec3 soil = mix(vec3(0.07, 0.13, 0.045), vec3(0.36, 0.27, 0.16), smoothstep(0.35, 0.62, Fbm(q * 4.0, 5)));
    vec3 c = mix(sea, soil, smoothstep(0.53, 0.542, land));
    float cloud = Fbm(q * vec3(2.2, 4.2, 2.2) + warp * 2.6 + 31.0, 7);
    float cl = smoothstep(0.46, 0.74, cloud); c = mix(c, vec3(0.93), cl);
    c = mix(c, vec3(0.9), smoothstep(0.86, 0.93, abs(q.y) + 0.12 * (land - 0.5)));
    float l = dot(n, sun), day = smoothstep(-0.06, 0.3, l) * max(l + 0.05, 0.0);
    vec3 hv = normalize(sun + vec3(0, 0, -1)); float spec = pow(max(dot(n, hv), 0.0), 60.0) * (1.0 - cl) * (land < 0.53 ? 1.0 : 0.0);
    float rim = pow(1.0 + n.z, 2.6);
    col = c * day * 1.7 + vec3(0.9, 0.8, 0.6) * spec * 0.5 * day + vec3(0.18, 0.42, 0.95) * rim * smoothstep(-0.2, 0.5, l) * 0.9;
    cover = 1.0; dep = 0.3 + 0.35 * -n.z;
  } else {
    float g = exp(-(r - 1.0) * 26.0) * smoothstep(-0.3, 0.6, dot(normalize(d), normalize(sun.xy)));
    col = vec3(0.16, 0.4, 0.95) * g * 0.75;
  }
  return col;
}

vec4 Paint(vec2 p) {
  vec3 c; float dep;
  if (Moon(p, c, dep)) return vec4(c, dep);
  vec3 q = Wrap(p.x, p.y);
  // The Milky Way: a leaning band of haze and star clouds, split by dust.
  float mid = 2.95 + 0.95 * sin(p.x / WIDE * 4.0 * PI + 0.7);
  vec3 warp = vec3(Fbm(q * 0.6, 4), Fbm(q * 0.6 + 7.0, 4), Fbm(q * 0.6 + 15.0, 4)) - 0.5;
  float off = (p.y - mid) + warp.x * 1.1;
  float band = exp(-off * off / 0.75), core = exp(-off * off / 0.16);
  float clouds = Fbm(q * 0.9 + warp * 1.7, 7);
  float dust = smoothstep(0.44, 0.70, Fbm(q * 1.1 + warp * 2.4 + 30.0, 7)) * exp(-off * off / 0.35);
  float hazeAmt = band * (0.35 + 1.3 * smoothstep(0.3, 0.75, clouds));
  vec3 haze = hazeAmt * mix(vec3(0.045, 0.06, 0.105), vec3(0.20, 0.155, 0.125), core * clouds * 1.5);
  haze += vec3(0.16, 0.025, 0.045) * smoothstep(0.62, 0.85, Fbm(q * 1.9 + 60.0 + warp, 5)) * band; // glowing hydrogen
  haze *= 1.0 - 0.88 * dust * vec3(0.82, 0.93, 1.0);
  c = vec3(0.0022, 0.003, 0.0065) + haze;
  c += Stars(p, band) * (1.0 - 0.75 * dust) * (0.55 + 0.8 * band);
  dep = 0.03 + 0.12 * hazeAmt;
  float cover, d2; vec3 o;
  vec3 g = Giant(vec2(Near(p.x, 19.4), p.y - 3.62), 0.86, cover, d2);
  c = mix(c, g, cover); if (cover > 0.3) dep = d2;
  o = World(vec2(Near(p.x, 28.4), p.y - 3.45), 0.62, cover, d2);
  c = mix(c, vec3(0.0), cover) + o; if (cover > 0.3) dep = d2;
  // Two small grey moons.
  for (int i = 0; i < 2; i++) {
    vec3 n; float R = i == 0 ? 0.17 : 0.09; vec2 d = i == 0 ? vec2(Near(p.x, 23.4), p.y - 4.2) : vec2(Near(p.x, 33.4), p.y - 2.75);
    if (Ball(d, R, n)) {
      float a = 0.24 + 0.22 * (Fbm(n * 3.0 + 5.0 * float(i), 6) - 0.5);
      float b = Fbm(n * 9.0 + 5.0, 4); vec3 m = normalize(n + 0.5 * vec3(b - Fbm(n * 9.0 + 5.0 + vec3(0.1, 0, 0), 4), b - Fbm(n * 9.0 + 5.0 + vec3(0, 0.1, 0), 4), 0.0));
      c = vec3(a) * vec3(1.0, 0.95, 0.88) * max(dot(m, SUN), 0.0) * 2.4; dep = 0.35;
    }
  }
  return vec4(c, dep);
}

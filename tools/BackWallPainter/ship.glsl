// A wooden ship on the sea bed: a real solid model, marched ray by ray through blue-green water.
const vec3 LOOK = normalize(vec3(0.0, -0.13, 1.0));
const vec3 DOWNLIGHT = normalize(vec3(-0.38, 0.86, -0.36));
const float HALF = 5.9; // half the ship's length

float Cap(vec3 p, vec3 a, vec3 b, float r, float r2) { vec3 pa = p - a, ba = b - a; float h = clamp(dot(pa, ba) / dot(ba, ba), 0.0, 1.0); return length(pa - ba * h) - mix(r, r2, h); }
float Box(vec3 p, vec3 b) { vec3 q = abs(p) - b; return length(max(q, 0.0)) + min(max(q.x, max(q.y, q.z)), 0.0); }
float Join(float a, float b, float k) { float h = clamp(0.5 + 0.5 * (b - a) / k, 0.0, 1.0); return mix(b, a, h) - k * h * (1.0 - h); }
mat2 Rot(float a) { return mat2(cos(a), -sin(a), sin(a), cos(a)); }

vec3 ToShip(vec3 p) {
  vec3 q = vec3(Near(p.x, 22.8), p.y - 0.62, p.z - 3.4);
  q.xz = Rot(-0.30) * q.xz; q.xy = Rot(0.075) * q.xy; q.yz = Rot(-0.24) * q.yz;
  return q;
}
float Sheer(float s) { // height of the rail along the ship: high at the stern, rising again at the bow
  float t = 1.42 + 0.42 * s * s + 0.42 * smoothstep(0.35, 0.95, s);
  t += 0.50 * smoothstep(-0.44, -0.47, s) + 0.40 * smoothstep(-0.70, -0.73, s) + 0.24 * smoothstep(0.60, 0.63, s);
  return t;
}
float Keel(float s) { return 1.5 * pow(clamp((s - 0.62) / 0.42, 0.0, 1.2), 2.3) - 0.1; }
float Beam(float s, float v) {
  float b = 1.30 * (1.0 - 0.30 * smoothstep(-0.2, -1.0, s)) * sqrt(max(0.0, 1.0 - pow(clamp((s + 0.05) / 1.05, 0.0, 1.0), 2.7)));
  float full = mix(0.34, 0.75, max(smoothstep(0.35, 1.0, s), smoothstep(-0.5, -1.0, s)));
  return b * pow(clamp(v, 0.0001, 1.1), full) * (1.0 - 0.16 * smoothstep(0.72, 1.1, v));
}
// x: distance. y: what it is (1 planks, 2 bare timber, 3 rope, 4 sand, 5 rock, 6 iron). z: how far along the planking.
vec3 Ship(vec3 p) {
  float bound = Box(p - vec3(0.4, 1.9, 0.0), vec3(7.6, 2.7, 2.2)); if (bound > 0.5) return vec3(bound, 1.0, 0.0);
  float s = p.x / HALF, top = Sheer(s), keel = Keel(s), v = (p.y - keel) / (top - keel);
  float w = Beam(s, v), side = abs(p.z) - w; // inside the hull is negative
  float row = v * 15.0, line = fract(row), seam = smoothstep(0.10, 0.0, min(line, 1.0 - line));
  float strake = floor(row), butt = fract(p.x * 0.55 + Hash1(strake + 3.0)); float cut = smoothstep(0.012, 0.004, min(butt, 1.0 - butt));
  // Missing planks: whole strakes gone in places, one great hole amidships, a rotten rail.
  float rot = Fbm(vec3(p.x * 0.8, strake * 0.42, sign(p.z) * 9.0 + 4.0), 3) + 0.10 * (Hash1(strake * 1.7 + floor(p.x * 0.55 + Hash1(strake + 3.0))) - 0.5);
  vec2 gash = vec2((p.x - 1.25) / 1.25, (v - 0.52) / 0.30); float g = length(gash) + 0.55 * (Fbm(vec3(p.x * 2.2, strake * 0.8, 3.0), 3) - 0.5);
  vec2 gash2 = vec2((p.x + 2.9) / 0.55, (v - 0.36) / 0.16); g = min(g, length(gash2) + 0.6 * (Fbm(vec3(p.x * 3.0, strake, 8.0), 3) - 0.5));
  float hole = max(smoothstep(0.585, 0.61, rot) * step(0.12, v), smoothstep(1.0, 0.95, g) * step(p.z, 0.0));
  float ragged = top - 0.42 * smoothstep(0.52, 0.72, Fbm(vec3(p.x * 1.1, 2.0, sign(p.z) * 5.0), 4)) - 0.05 * Hash1(floor(p.x * 7.0));
  // Gun ports along the side.
  float px = p.x + 0.35; float cell = floor(px / 0.92); vec2 port = vec2(px - (cell + 0.5) * 0.92, p.y - (keel + (top - keel) * 0.0 + 1.02 + 0.10 * s * s));
  float inPort = max(abs(port.x), abs(port.y)) - 0.115; bool ports = s < 0.62 && s > -0.86;
  float skin = abs(side + 0.045) - 0.04 + 0.018 * seam + 0.014 * cut;
  if (ports) { skin = max(skin, -inPort); float frame = max(abs(side + 0.02) - 0.055, abs(inPort - 0.02) - 0.022); skin = min(skin, frame); }
  // Wales: thick rubbing strakes that run the length of her.
  float wale = min(abs(v - 0.60), min(abs(v - 0.80), abs(v - 0.965))) * (top - keel) - 0.035; skin = min(skin, max(abs(side) - 0.055, wale));
  float ends = max(abs(p.x) - HALF, max(p.y - ragged, keel - p.y));
  float hull = max(max(skin, ends), hole * 0.075 - 0.002 + (hole > 0.5 ? 0.0 : -1.0));
  vec3 o = vec3(hull * 0.55, 1.0, row);
  // Ribs, standing a little proud of the broken rail.
  float rx = p.x / 0.40, rid = floor(rx); float rib = max(abs(fract(rx) - 0.5) * 0.40 - 0.055, max(abs(side + 0.15) - 0.065, max(abs(p.x) - HALF + 0.1, max(p.y - top - 0.24 * (Hash1(rid) - 0.45), keel - p.y))));
  rib *= 0.6; if (rib < o.x) o = vec3(rib, 2.0, 0.0);
  // Decks inside, half fallen in.
  float dk = top - 0.34, dn = Fbm(vec3(p.x * 1.1, floor(p.z * 5.0) * 0.6, 7.0), 3);
  float deck = max(max(abs(p.y - dk) - 0.035, side + 0.06), max(abs(p.x) - HALF, 0.09 * smoothstep(0.52, 0.56, dn) - 0.045)) * 0.55; if (deck < o.x) o = vec3(deck, 1.0, p.z * 7.0);
  float low = max(max(abs(p.y - 0.72 - 0.1 * s * s) - 0.035, side + 0.08), abs(p.x) - HALF) * 0.55; if (low < o.x) o = vec3(low, 2.0, 0.0);
  // The stern: a flat wall with two rows of cabin windows.
  float tr = max(abs(p.x + HALF) - 0.05, max(side, max(p.y - ragged, keel - p.y))); vec2 wn = vec2(fract(p.z / 0.34) - 0.5, p.y - 1.75);
  float pane = max(abs(wn.x) * 0.34 - 0.10, min(abs(wn.y), abs(wn.y - 0.5)) - 0.13); tr = max(tr, -pane) * 0.6; if (tr < o.x) o = vec3(tr, 1.0, row);
  // Stem, bowsprit and keel.
  float stem = Cap(p, vec3(4.6, 0.05, 0.0), vec3(6.05, 1.75, 0.0), 0.09, 0.09); stem = min(stem, Cap(p, vec3(6.05, 1.75, 0.0), vec3(6.3, 2.5, 0.0), 0.09, 0.07));
  float spar = min(stem, Cap(p, vec3(5.1, 2.25, 0.0), vec3(7.35, 3.15, 0.0), 0.085, 0.045));
  // Masts: fore still standing, main snapped off with its top hanging, mizzen short.
  spar = min(spar, Cap(p, vec3(3.35, 0.4, 0.0), vec3(3.2, 4.05, 0.05), 0.12, 0.065));
  spar = min(spar, Cap(p, vec3(2.35, 3.05, -0.75), vec3(4.1, 3.12, 0.85), 0.045, 0.035));
  spar = min(spar, Cap(p, vec3(0.15, 0.4, 0.0), vec3(0.02, 2.75, 0.0), 0.14, 0.10));
  spar = min(spar, Cap(p, vec3(-0.02, 2.62, -0.12), vec3(-2.15, 1.75, -1.25), 0.085, 0.05));
  spar = min(spar, Cap(p, vec3(-3.45, 0.6, 0.0), vec3(-3.62, 3.78, 0.0), 0.095, 0.05));
  spar = min(spar, Cap(p, vec3(-4.75, 2.65, -0.35), vec3(-2.7, 3.62, 0.3), 0.04, 0.03));
  vec3 nest = p - vec3(3.23, 3.42, 0.03); float nr = length(nest.xz); spar = min(spar, max(abs(nest.y) - 0.13, abs(nr - 0.24 - 0.2 * nest.y) - 0.022)); spar = min(spar, max(abs(nest.y + 0.12) - 0.02, nr - 0.24));
  spar -= 0.018 * (Noise(p * 9.0) - 0.4); if (spar * 0.85 < o.x) o = vec3(spar * 0.85, 2.0, 0.0);
  // What is left of the rigging.
  float rope = 1e3;
  for (int i = 0; i < 4; i++) { float k = float(i);
    rope = min(rope, Cap(p, vec3(3.22, 3.35, 0.0), vec3(2.55 + 0.32 * k, 1.75, -1.02 + 0.03 * k), 0.011, 0.011));
    if (i != 2) rope = min(rope, Cap(p, vec3(-3.58, 3.1, 0.0), vec3(-4.3 + 0.34 * k, 2.2, -0.92), 0.011, 0.011)); }
  for (int i = 0; i < 6; i++) { float t = (float(i) + 0.7) / 7.0; vec3 a = mix(vec3(2.55, 1.75, -1.02), vec3(3.22, 3.35, 0.0), t), b = mix(vec3(3.51, 1.75, -0.93), vec3(3.22, 3.35, 0.0), t); if (i != 3) rope = min(rope, Cap(p, a, b, 0.008, 0.008)); }
  vec3 sag = p; sag.y += 0.32 * (1.0 - pow((p.x - 5.2) / 2.1, 2.0)); rope = min(rope, Cap(sag, vec3(3.2, 3.95, 0.05), vec3(7.3, 3.12, 0.0), 0.011, 0.011));
  if (rope < o.x) o = vec3(rope, 3.0, 0.0);
  return o;
}
float Bed(vec3 p) {
  vec3 w = Wrap(p.x, 0.0) + vec3(0.0, 0.0, p.z);
  float h = 0.62 + 0.34 * (Fbm(w * 0.32, 4) - 0.5) + 0.05 * (Fbm(w * 1.7, 3) - 0.5);
  float ship = exp(-pow(Near(p.x, 22.8) / 6.0, 4.0)) * exp(-pow((p.z - 2.6) / 1.5, 2.0)); // sand drifted up against her
  return h + 0.16 * ship;
}
float Rocks(vec3 p) {
  float s = WIDE / 48.0, k = floor(p.x / s), d = 1e3;
  for (int i = -2; i <= 2; i++) {
    float id = mod(k + float(i), 48.0), at = (k + float(i) + 0.5 + 0.7 * (Hash1(id + 1.1) - 0.5)) * s;
    float open = smoothstep(4.5, 7.5, abs(Near(at, 22.8))); // small stones by the ship, a reef on the far side
    float pick = Hash1(id + 5.5), r = mix(0.16, 0.86, open) * (0.28 + 0.95 * pick * pick);
    if (pick < mix(0.55, 0.12, open)) continue;
    vec3 q = p - vec3(at, 0.62, mix(0.6, 1.2 + 4.2 * Hash1(id + 9.0), open)); q.y /= 0.75 + 0.9 * Hash1(id + 3.0) * open; q.x /= 0.9 + 0.5 * Hash1(id + 13.0);
    d = Join(d, length(q) - r, 0.18);
  }
  if (d > 0.7) return d - 0.35;
  vec3 w = Wrap(p.x, p.y) + vec3(p.z * 0.7, p.z * 0.4, 0.0);
  return (d - 0.85 * (Fbm(w * 1.5, 6) - 0.5) - 0.10 * (0.5 - abs(Noise(w * 6.0) - 0.5) * 2.0)) * 0.5;
}
vec3 Map(vec3 p) {
  vec3 o = vec3((p.y - Bed(p)) * 0.7, 4.0, 0.0), s = Ship(ToShip(p)); if (s.x < o.x) o = s;
  float r = Rocks(p); if (r < o.x) o = vec3(r, 5.0, 0.0);
  // A cannon and an anchor's shank, half sunk in the sand.
  vec3 q = p - vec3(0.0, 0.0, 1.0); q.x = Near(p.x, 27.7); float gun = Cap(q, vec3(-0.42, 0.72, 0.0), vec3(0.42, 0.90, 0.22), 0.115, 0.075); gun = min(gun, Cap(q, vec3(0.36, 0.89, 0.21), vec3(0.42, 0.90, 0.22), 0.095, 0.095));
  gun -= 0.02 * (Noise(p * 14.0) - 0.5); if (gun < o.x) o = vec3(gun, 6.0, 0.0);
  return o;
}
vec3 Water(vec2 p) {
  float h = clamp(p.y / 5.0, 0.0, 1.0), sun = 0.5 + 0.5 * cos(Near(p.x, 20.1) / WIDE * 2.0 * PI);
  vec3 c = mix(vec3(0.008, 0.044, 0.062), vec3(0.018, 0.150, 0.205), smoothstep(0.1, 1.0, h));
  c += vec3(0.03, 0.20, 0.22) * pow(h, 2.6) * (0.25 + 1.1 * sun * sun);
  return c;
}
float Shafts(vec2 p) {
  float x = p.x + (5.0 - p.y) * 0.42; vec3 q = Wrap(x, 0.0);
  float a = Fbm(q * 1.5 + vec3(0.0, 0.0, p.y * 0.06), 3), b = Fbm(q * 5.0 + vec3(0.0, 0.0, p.y * 0.10) + 20.0, 3);
  return smoothstep(0.46, 0.80, a * 0.62 + b * 0.38) * smoothstep(0.4, 4.6, p.y);
}
float Caustic(vec3 p) {
  vec2 u = p.xz + p.y * vec2(0.45, 0.40); vec3 w = Wrap(u.x, 0.0) + vec3(0.0, 0.0, u.y); w += 0.35 * (vec3(Noise(w * 1.9), Noise(w * 1.9 + 7.0), Noise(w * 1.9 + 13.0)) - 0.5);
  float a = abs(Noise(w * 2.6) - 0.5), b = abs(Noise(w * 3.7 + 20.0) - 0.5);
  float near = exp(-max(0.0, p.z) * 0.22); return mix(0.85, 0.62 + 1.0 * pow(1.0 - 2.0 * min(a, b), 7.0), near);
}
float Fish(vec2 d, float l, float bend) { // one fish, pointing right: its body, tail and fin
  d /= l; d.y += bend * d.x * d.x; float body = d.x > -0.5 && d.x < 0.5 ? 0.17 * sqrt(max(0.0, 1.0 - 4.0 * d.x * d.x)) * (1.0 + 0.5 * d.x) - abs(d.y) : -1.0;
  float t = -d.x - 0.40; float tail = t > 0.0 && t < 0.28 ? 0.03 + 0.62 * t - abs(d.y) - 0.55 * max(0.0, t - 0.17) * (1.0 - smoothstep(0.0, 0.1, abs(d.y))) * 3.0 : -1.0;
  float fin = d.x > -0.15 && d.x < 0.12 ? 0.17 + 0.09 * (0.12 - d.x) / 0.27 - d.y : -1.0; if (d.y < 0.0) fin = -1.0;
  return max(body, max(tail, fin));
}

vec4 Paint(vec2 p) {
  vec3 water = Water(p); float shafts = Shafts(p);
  // Cliffs and more reef, far off in the haze.
  vec3 far = water;
  for (int i = 0; i < 3; i++) {
    float k = float(i), h = 0.95 - 0.12 * k + (1.55 - 0.35 * k) * smoothstep(0.38, 0.80, Fbm(Wrap(p.x + 0.25 * Fbm(Wrap(p.x, p.y) * 2.5, 3), 0.0) * (0.42 + 0.25 * k) + 13.0 * k + 5.0, 5));
    float a = smoothstep(0.03 - 0.008 * k, -0.02, p.y - h) * (0.20 + 0.13 * k);
    float t = Fbm(Wrap(p.x, p.y) * vec3(3.0, 3.0, 1.4) + 9.0 * k, 5); far = mix(far, water * 0.34 * (0.6 + 0.8 * t), a);
  }
  vec3 c = far; float dep = 0.06, clear = 0.0;
  vec3 ro = vec3(p.x, p.y, 0.0) - LOOK * 5.0, q; float t = 0.0; vec3 m; bool hit = false;
  for (int i = 0; i < 170; i++) { q = ro + LOOK * t; m = Map(q); if (m.x < 0.0018) { hit = true; break; } t += m.x * 0.85; if (t > 27.0) break; }
  if (!hit && t < 27.0) hit = m.x < 0.05; // ran out of steps skimming the sand
  if (hit) {
    vec2 e = vec2(0.004, -0.004);
    vec3 n = normalize(e.xyy * Map(q + e.xyy).x + e.yyx * Map(q + e.yyx).x + e.yxy * Map(q + e.yxy).x + e.xxx * Map(q + e.xxx).x);
    float id = m.y; vec3 s = ToShip(q), w = id > 3.5 && id < 5.5 ? Wrap(q.x, q.y) + vec3(q.z * 0.7, q.z * 0.4, 0.0) : s;
    float rough = Fbm(w * 7.0, 5), blot = Fbm(w * 1.7 + 30.0, 5), fine = Fbm(w * 26.0, 3);
    vec3 b = vec3(Fbm(w * 13.0 + vec3(0.06, 0, 0), 4), Fbm(w * 13.0 + vec3(0, 0.06, 0), 4), Fbm(w * 13.0 + vec3(0, 0, 0.06), 4)) - Fbm(w * 13.0, 4);
    n = normalize(n - b * (id < 3.5 ? 2.4 : id < 4.5 ? 0.5 : 3.0));
    vec3 a;
    if (id < 3.5) {
      float grain = Fbm(vec3(w.x * 2.0, w.y * 34.0, w.z * 34.0), 4), row = Hash1(floor(m.z) + 2.0);
      a = mix(vec3(0.085, 0.062, 0.042), vec3(0.26, 0.20, 0.135), grain) * (id < 1.5 ? 0.65 + 0.7 * row : 0.9);
      a = mix(a, vec3(0.085, 0.125, 0.055) * (0.5 + rough), smoothstep(0.42, 0.62, blot + 0.16 * n.y));                    // algae
      a = mix(a, mix(vec3(0.33, 0.29, 0.22), vec3(0.42, 0.40, 0.34), fine), 0.8 * smoothstep(0.55, 0.66, Fbm(w * 4.5 + 7.0, 5))); // barnacles and silt
      a = mix(a, vec3(0.42, 0.13, 0.075), 0.75 * smoothstep(0.64, 0.70, Fbm(w * 2.6 + 50.0, 5)));                              // rust-red sponge
      a = mix(a, vec3(0.34, 0.31, 0.25), 0.55 * smoothstep(0.55, 0.95, n.y));                                              // silt on whatever faces up
      if (id > 2.5) a = vec3(0.075, 0.085, 0.05);
    } else if (id < 4.5) {
      float ripple = sin((q.z * 1.0 + 0.55 * Fbm(Wrap(q.x, 0.0) * 0.9 + vec3(0.0, 0.0, q.z), 3)) * 26.0);
      a = vec3(0.27, 0.235, 0.175) * (0.78 + 0.35 * blot + 0.16 * (fine - 0.5)); n = normalize(n + vec3(0.0, 0.0, 0.16 * ripple));
      a = mix(a, vec3(0.12, 0.13, 0.09), 0.7 * smoothstep(0.60, 0.68, Fbm(w * 3.0 + 80.0, 5)));
    } else if (id < 5.5) {
      a = mix(vec3(0.10, 0.095, 0.08), vec3(0.24, 0.22, 0.17), rough);
      a = mix(a, vec3(0.10, 0.14, 0.055), 0.8 * smoothstep(0.42, 0.62, blot));
      a = mix(a, vec3(0.33, 0.13, 0.10), 0.7 * smoothstep(0.58, 0.66, Fbm(w * 2.3 + 11.0, 5)));
      a = mix(a, vec3(0.34, 0.25, 0.10), 0.6 * smoothstep(0.60, 0.67, Fbm(w * 2.9 + 41.0, 5)));
      a = mix(a, vec3(0.24, 0.17, 0.24), 0.5 * smoothstep(0.62, 0.68, Fbm(w * 2.7 + 71.0, 5)));
    } else a = mix(vec3(0.09, 0.075, 0.06), vec3(0.24, 0.13, 0.07), rough) * (0.6 + blot);
    float sh = 1.0, st = 0.05; for (int i = 0; i < 30; i++) { float d = Map(q + n * 0.012 + DOWNLIGHT * st).x; sh = min(sh, 9.0 * d / st); st += clamp(d, 0.03, 0.4); if (sh < 0.01 || st > 5.0) break; }
    sh = clamp(sh, 0.0, 1.0);
    float ao = 0.0; for (int i = 1; i <= 5; i++) { float r = 0.07 * float(i * i) * 0.45; ao += (r - Map(q + n * r).x / 0.75) / r * 0.2; } ao = clamp(1.0 - ao * 0.95, 0.06, 1.0);
    float l = max(dot(n, DOWNLIGHT), 0.0) * sh * Caustic(q);
    vec3 light = vec3(0.72, 1.25, 1.12) * l * (1.25 + 0.9 * shafts) + vec3(0.10, 0.36, 0.42) * ao * (0.55 + 0.45 * n.y) + vec3(0.10, 0.19, 0.17) * ao * max(-n.z, 0.0);
    c = a * light * 1.5;
    float away = max(0.0, q.z + 0.4); vec3 keep = exp(-away * vec3(0.30, 0.185, 0.175)); // water swallows red first
    c = c * keep + far * (1.0 - keep.y);
    clear = keep.y;
    dep = clamp(0.93 - 0.085 * q.z, 0.12, 0.95);
  }
  c += vec3(0.05, 0.17, 0.17) * shafts * (0.75 - 0.45 * clear);
  // A shoal turning over the ship, a second one by the reef.
  for (int k = 0; k < 2; k++) for (int i = 0; i < 95; i++) {
    float f = float(i) + 200.0 * float(k), u = Hash1(f + 0.3) - 0.5, v = Hash1(f + 9.1) - 0.5; vec2 mid = k == 0 ? vec2(26.6, 3.75) : vec2(34.8, 3.05);
    float turn = u * 2.4; vec2 at = vec2(Near(p.x, mid.x) - u * 4.2, p.y - mid.y - 0.55 * sin(u * 5.0 + float(k)) - v * (0.95 - 1.3 * abs(u)));
    float l = mix(0.10, 0.19, Hash1(f + 4.0)); if (dot(at, at) > l * l) continue;
    float a = 0.5 * cos(u * 5.0 + float(k)) + 0.3 * (Hash1(f + 7.0) - 0.5); at = Rot(a) * at; if (k == 1) at.x = -at.x;
    float in_ = Fish(at, l, 0.5 * (Hash1(f + 2.0) - 0.5)); if (in_ < 0.0) continue;
    float y = at.y / l; vec3 body = mix(vec3(0.20, 0.36, 0.37), vec3(0.018, 0.055, 0.065), smoothstep(-0.08, 0.10, y)); body += vec3(0.25, 0.42, 0.40) * smoothstep(0.05, 0.0, abs(y + 0.02)) * Hash1(f + 5.0);
    c = mix(c, mix(body, water, 0.30 + 0.4 * Hash1(f + 6.0)), 0.92);
  }
  // Specks drifting in the water.
  float s = WIDE / 320.0; vec2 g = floor(p / s); vec2 at = (g + 0.2 + 0.6 * vec2(Hash2(g + 3.0), Hash2(g + 8.0))) * s; float big = Hash2(g + 21.0);
  if (big > 0.6) c += vec3(0.16, 0.30, 0.28) * (big - 0.6) * exp(-dot(p - at, p - at) / (0.00005 + 0.0003 * pow(big, 9.0))) * (0.3 + 0.9 * p.y / 5.0);
  return vec4(c, dep);
}

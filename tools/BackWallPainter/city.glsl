// A city across a river, just after sunset: hazy layers of towers with their windows coming on.
const float SHORE = 1.42; // where the far bank meets the water

vec3 Sky(vec2 p) {
  float h = (p.y - SHORE) / (5.0 - SHORE); // 0 at the skyline, 1 at the top
  float west = 0.5 + 0.5 * cos(Near(p.x, 21.0) / WIDE * 2.0 * PI); // the sun went down over here
  vec3 low = mix(vec3(0.42, 0.24, 0.22), vec3(1.25, 0.56, 0.22), west);
  vec3 mid = mix(vec3(0.20, 0.19, 0.29), vec3(0.62, 0.36, 0.30), west);
  vec3 top = mix(vec3(0.035, 0.060, 0.135), vec3(0.060, 0.095, 0.19), west);
  vec3 c = mix(low, mid, smoothstep(0.0, 0.34, h));
  c = mix(c, vec3(0.15, 0.19, 0.31), smoothstep(0.2, 0.62, h));
  c = mix(c, top, smoothstep(0.45, 1.05, h));
  // Thin high cloud, drawn out sideways and lit from below.
  vec3 q = Wrap(p.x, 0.0) * vec3(0.42, 0.42, 1.0) + vec3(0.0, 0.0, p.y * 1.9 + 0.10 * sin(p.x / WIDE * 8.0 * PI));
  vec3 warp = vec3(Fbm(q * 1.3, 4), Fbm(q * 1.3 + 9.0, 4), Fbm(q * 1.3 + 19.0, 4)) - 0.5;
  float cloud = Fbm(q * vec3(1.6, 1.6, 2.6) + warp * 1.5 + 5.0, 7);
  float streak = Fbm(q * vec3(3.4, 3.4, 11.0) + warp * 4.0 + 40.0, 6);
  float a = smoothstep(0.46, 0.76, cloud * 0.72 + streak * 0.28) * smoothstep(0.04, 0.22, h);
  float lit = clamp(0.5 + 2.4 * (cloud - Fbm(q * vec3(1.6, 1.6, 2.6) + warp * 1.5 + vec3(5.0, 5.0, 5.12), 5)), 0.0, 1.0);
  vec3 under = mix(vec3(0.34, 0.20, 0.23), vec3(1.15, 0.46, 0.25), west) * mix(1.0, 0.55, h);
  vec3 body = mix(vec3(0.15, 0.15, 0.22), vec3(0.24, 0.20, 0.26), west);
  c = mix(c, mix(body, under, lit), a * 0.72);
  return c * mix(vec3(0.34, 0.40, 0.52), vec3(0.50, 0.46, 0.50), west);
}

vec3 Air(float x) { return mix(Sky(vec2(x, SHORE + 0.16)) * vec3(0.75, 0.8, 1.0), vec3(0.085, 0.10, 0.175), 0.62) * 0.80; } // the haze between us and the towers

// One tower seen from far away: two walls show, u runs across the front, and v is the height in floors.
struct Tower { float x, w, h, turn, kind, id; };
Tower Pick(float cell, float n, float layer) {
  float k = mod(cell, n) + layer * 131.0; Tower t; float s = WIDE / n;
  t.id = k; t.x = (cell + 0.5 + 0.5 * (Hash1(k + 0.2) - 0.5)) * s;
  t.w = s * mix(0.42, 0.78, Hash1(k + 1.7)); t.turn = mix(0.12, 0.5, Hash1(k + 2.9)); if (Hash1(k + 3.3) > 0.5) t.turn = 1.0 - t.turn;
  // Tall ones gather in two clusters.
  float down = max(exp(-pow(Near(t.x, 18.6) / 2.7, 2.0)), max(0.86 * exp(-pow(Near(t.x, 29.4) / 2.2, 2.0)), max(0.6 * exp(-pow(Near(t.x, 41.0) / 2.6, 2.0)), 0.7 * exp(-pow(Near(t.x, 6.5) / 2.0, 2.0)))));
  float tall = Hash1(k + 4.1);
  t.h = 0.34 + 0.28 * tall + down * (0.35 + 1.75 * tall * tall); t.kind = floor(Hash1(k + 5.9) * 6.0);
  return t;
}
// How far in from its full width a tower is at height y (setbacks and tapering crowns), and its top.
float Half(Tower t, float y) {
  float r = y / t.h, w = t.w * 0.5;
  if (t.h < 0.95) return r < 1.0 ? w : 0.0;
  if (t.kind < 1.0) return w * (r < 0.62 ? 1.0 : r < 0.84 ? 0.78 : r < 0.95 ? 0.52 : 0.26);
  if (t.kind < 2.0) return w * (1.0 - 0.42 * r * r);
  if (t.kind < 3.0) return r < 0.9 ? w : w * max(0.0, 1.0 - (r - 0.9) * 8.0);
  if (t.kind < 4.0) return w * (r < 0.9 ? 1.0 : 0.72);
  return w;
}

// Colour of the towers of one layer at p; alpha says if there is one.
vec4 Layer(vec2 p, float n, float layer, float scale, float haze) {
  float s = WIDE / n, cell = floor(p.x / s); vec4 best = vec4(0.0); float front = -1.0;
  for (int i = -1; i <= 1; i++) {
    Tower t = Pick(cell + float(i), n, layer); t.h *= scale;
    float y = p.y - SHORE, dx = p.x - t.x, order = Hash1(t.id + 8.8);
    if (y < 0.0 || order < front) continue;
    // The near corner stands tallest: roofs and floors run downhill away from it.
    if (abs(dx) < t.w * 0.5) y *= 1.0 + 0.08 * abs(dx - (t.turn - 0.5) * t.w) / t.w;
    float r = y / t.h;
    // Masts and roof boxes.
    if (r >= 1.0) {
      float mast = t.h > 1.3 * scale && t.kind < 3.0 ? 0.24 * t.h : 0.0;
      float thin = 0.011 * (1.0 - 0.75 * (y - t.h) / max(mast, 0.01));
      bool box = t.kind > 2.5 && y < t.h + 0.045 && abs(dx - 0.1 * t.w) < t.w * 0.22;
      if (!(mast > 0.0 && y < t.h + mast && abs(dx) < thin) && !box) continue;
      vec3 c = vec3(0.022, 0.024, 0.034);
      if (mast > 0.0 && y > t.h + mast - 0.014) c = vec3(3.0, 0.25, 0.12);
      best = vec4(mix(c, Air(p.x), haze * 0.8), 1.0); front = order; continue;
    }
    float half_ = Half(t, y); if (abs(dx) > half_) continue;
    // Which of the two walls, and where on it.
    float edge = (t.turn * 2.0 - 1.0) * half_; bool left = dx < edge;
    float wall = left ? (edge + half_) : (half_ - edge);
    float along = left ? (dx + half_) : (dx - edge);
    bool lit = left != (Near(t.x, 21.0) < 0.0); // the wall turned a little more towards the glow in the west
    // A floor is 0.02 high, so a two-unit tower has a hundred of them.
    float fh = 0.0185 + 0.006 * Hash1(t.id + 6.1), ww = fh * mix(0.55, 1.05, Hash1(t.id + 7.7));
    ww = wall / max(1.0, floor(wall / ww + 0.5));
    vec2 g = vec2(along / ww, y / fh), id = floor(g), f = fract(g);
    float style = Hash1(t.id + 9.4), px = 0.10;
    vec2 pane = style < 0.4 ? vec2(0.05, 0.20) : style < 0.65 ? vec2(0.26, 0.06) : vec2(0.24, 0.22); // glass skins, piers or punched holes
    vec2 in2 = smoothstep(pane - px, pane + px, f) * smoothstep(pane - px, pane + px, 1.0 - f);
    float glass = in2.x * in2.y;
    bool plant = Hash1(floor(id.y / 3.0) + t.id * 3.3) > 0.93 && r > 0.2; // machine floors: louvres, no windows
    if (plant) glass = 0.0;
    float bay = max(2.0, floor(3.0 + 5.0 * Hash1(t.id + 15.0))), pier = smoothstep(0.10, 0.02, abs(fract(g.x / bay) - 0.5) - 0.40 + 0.5 * step(0.65, style));
    vec3 stone = mix(vec3(0.21, 0.185, 0.165), vec3(0.10, 0.115, 0.14), Hash1(t.id + 10.6)) * (0.55 + 0.75 * Hash1(t.id + 11.2));
    float grime = 0.72 + 0.56 * Fbm(vec3(p.x * 11.0, p.y * 2.6, t.id), 5);
    float open = 0.55 + 0.6 * smoothstep(0.0, 1.1, y); // more sky to see higher up
    vec3 c = stone * grime * vec3(0.21, 0.25, 0.38) * (lit ? 1.25 : 0.42) * open;
    if (lit) c += stone * vec3(0.40, 0.20, 0.13) * grime * open * 0.5;
    if (plant) c *= 0.45 + 0.4 * f.y;
    // Glass mirrors the darkening sky behind us, each pane tilted a hair differently.
    float wave = Fbm(vec3(p.x * 5.0 + 3.0 * Hash2(id + t.id), p.y * 2.2, t.id * 1.3), 4);
    vec3 mirror = mix(vec3(0.020, 0.027, 0.048), vec3(0.085, 0.115, 0.205), clamp(r * 0.75 + (wave - 0.5) * 1.5, 0.0, 1.0)) * (lit ? 1.25 : 0.42);
    mirror *= 0.8 + 0.4 * Hash2(id + t.id * 3.1 + (left ? 0.0 : 50.0));
    vec3 win = mirror;
    float side = left ? 0.0 : 77.0, room = Hash2(floor(id * vec2(0.5, 1.0)) * vec2(1.0, 1.7) + t.id * 7.3 + side) * 0.6 + 0.4 * Hash2(id * vec2(1.3, 1.0) + t.id * 5.1 + side);
    float floorOn = Hash2(vec2(id.y, t.id + side)); // whole floors stay lit in offices
    float on = 0.20 + 0.16 * Hash1(t.id + 12.9) + (floorOn > 0.93 ? 0.45 : 0.0) - (floorOn < 0.3 ? 0.1 : 0.0) - 0.08 * smoothstep(0.4, 1.0, r);
    bool lamp_ = room < on;
    if (lamp_) {
      float b = Hash2(id + t.id * 1.9 + side + 3.0); float tone = Hash1(t.id + 14.2) * 0.65 + 0.35 * Hash2(id + 31.0 + t.id);
      vec3 lamp = mix(vec3(1.0, 0.52, 0.19), vec3(0.88, 0.90, 0.86), smoothstep(0.3, 0.9, tone));
      win = lamp * (0.16 + 1.9 * b * b * b) * (0.6 + 0.6 * f.y) + mirror * 0.4;
    }
    c = mix(c, win, glass);
    c *= 1.0 - 0.35 * pier * (1.0 - glass);
    float rim = half_ - abs(dx);
    c *= mix(1.0, 0.75, smoothstep(0.03, 0.0, abs(dx - edge)) * (lit ? 0.0 : 1.0));
    c += Sky(vec2(p.x, SHORE + 0.5)) * 0.22 * smoothstep(0.010, 0.002, rim); // the afterglow slipping round the corner
    if (t.h - y < 0.014) c *= 0.5;
    // Street glow at the foot, then the haze of distance, thickest low down.
    c += vec3(0.70, 0.33, 0.11) * 0.16 * exp(-y * 8.0);
    float thick = clamp(haze * (0.72 + 0.5 * exp(-y * 1.7)), 0.0, 0.94);
    c = mix(c, Air(p.x), thick * (lamp_ ? 1.0 - 0.3 * glass : 1.0));
    best = vec4(c, 1.0); front = order;
  }
  return best;
}

vec3 Bank(vec2 p, out float dep) { // everything above the water line
  vec3 c = Sky(p); dep = 0.05;
  float y = p.y - SHORE;
  // Far hills.
  float hill = 0.16 + 0.30 * Fbm(Wrap(p.x, 0.0) * 0.5 + 2.0, 5);
  vec3 air = Sky(vec2(p.x, SHORE + 0.2));
  if (y < hill) { c = mix(vec3(0.05, 0.055, 0.085), air, 0.62 + 0.2 * (1.0 - y / hill)); dep = 0.1; }
  vec4 t;
  t = Layer(p, 176.0, 1.0, 0.80, 0.70); if (t.a > 0.5) { c = t.rgb; dep = 0.22; }
  t = Layer(p, 132.0, 2.0, 1.00, 0.46); if (t.a > 0.5) { c = t.rgb; dep = 0.36; }
  t = Layer(p, 98.0, 3.0, 1.12, 0.24); if (t.a > 0.5) { c = t.rgb; dep = 0.52; }
  t = Layer(p, 114.0, 4.0, 0.52, 0.10); if (t.a > 0.5) { c = t.rgb; dep = 0.64; }
  // Trees along the embankment, and its lamps.
  float tree = 0.075 + 0.085 * Fbm(Wrap(p.x, 0.0) * 2.4, 3) + 0.05 * Noise(Wrap(p.x, 0.0) * 9.0) + 0.016 * Noise(Wrap(p.x, 0.0) * 40.0);
  if (y < tree) {
    float leaf = Fbm(Wrap(p.x, p.y) * 34.0, 4);
    c = vec3(0.020, 0.024, 0.018) * (0.3 + 1.8 * leaf * leaf) + vec3(0.10, 0.045, 0.014) * smoothstep(0.07, 0.0, y) * leaf; dep = 0.72;
  }
  if (y < 0.034) { c = vec3(0.075, 0.066, 0.062) * (0.6 + 0.5 * Noise(Wrap(p.x, p.y) * vec3(60.0, 60.0, 160.0))); dep = 0.74; }
  float s = WIDE / 300.0, k = floor(p.x / s); vec2 d = vec2(p.x - (k + 0.3 + 0.4 * Hash1(k + 4.0)) * s, y - 0.055 - 0.004 * Hash1(k));
  float r = length(d); c += vec3(1.0, 0.60, 0.26) * (4.0 * smoothstep(0.0065, 0.003, r) + 0.09 * exp(-r * 34.0));
  if (abs(d.x) < 0.0018 && d.y < 0.0 && y > 0.03) c = vec3(0.02);
  return c;
}

vec4 Paint(vec2 p) {
  float dep; if (p.y >= SHORE) { vec3 c = Bank(p, dep); return vec4(c, dep); }
  // The river: the bank upside down, broken up by ripples that grow towards us.
  float down = SHORE - p.y, far = 1.0 / (0.035 + down * 0.55); // distance out over the water
  vec3 sum = vec3(0.0);
  vec3 q = Wrap(p.x, 0.0);
  float grow = smoothstep(0.0, 0.9, down);
  for (int i = 0; i < 7; i++) { // the ripples' slopes smear the picture up and down
    float n = float(i);
    vec3 a = vec3(q.xy * (0.7 + far * 0.16), far * 6.5) ;
    float w1 = Fbm(a * vec3(1.0, 1.0, 1.0) + 3.0, 4) - 0.5, w2 = Fbm(a * vec3(2.7, 2.7, 3.1) + 11.0, 4) - 0.5, w3 = Noise(vec3(q.xy * 14.0, far * 40.0)) - 0.5;
    float tilt = (w1 * 0.9 + w2 * 0.8 + w3 * 0.25) * (0.10 + 0.95 * grow) + (n / 6.0 - 0.5) * (0.05 + 0.42 * grow);
    float side = (Fbm(a * 1.9 + 23.0, 3) - 0.5) * (0.02 + 0.16 * grow) + (Hash1(n + 2.0) - 0.5) * 0.02;
    vec2 m = vec2(p.x + side, SHORE + abs(down * 1.12 + tilt)); m.y = min(m.y, 4.9);
    float dd; sum += min(Bank(m, dd), vec3(3.0));
  }
  vec3 c = sum / 7.0;
  float up = clamp(down / SHORE, 0.0, 1.0);
  c *= mix(vec3(0.80, 0.80, 0.84), vec3(0.42, 0.47, 0.56), up);
  c += vec3(0.004, 0.009, 0.014);
  float crest = Fbm(vec3(q.xy * (1.5 + far * 0.3), far * 14.0) + 70.0, 5);
  c *= 0.78 + 0.5 * smoothstep(0.3, 0.72, crest);
  c = mix(c, Sky(vec2(p.x, SHORE + 0.14)) * 0.5, 0.35 * exp(-down * 14.0));
  return vec4(c, 0.55 + 0.35 * up);
}

// The room around the tank, seen softly out of focus through the glass (graphics part 6).
//
// The room is a big box around the tank. For each pixel of the sky we follow the line of sight
// from the camera until it meets the room's floor, ceiling or a wall, and paint what is there:
// windows, curtains, shelves, a sofa, a shop's tank shelves, people walking past, and the
// season's decorations. Because the line starts from where the camera really is, the room
// shifts as you orbit (near walls move more than far ones), like a real room would.
// Everything is drawn with soft edges, as if out of focus, so it never competes with the tank.
//
// Written so the same text also compiles as GLSL (the preview tool in tools/RoomPreview defines
// float3 as vec3 and so on): every number has a decimal point, no casts, no fmod, no scalar-to-
// vector shortcuts.
//
// Uniforms it needs (declared by the shader that includes it):
//   _Kind (0 home, 1 shop, 2 classroom, 3 lab, 4 museum, 5 cabin, 6 beach house, 7 Frog Fair tent,
//   8 greenhouse, 9 library, 10 ship's cabin, 11 concert hall, 12 diner, 13 space station), _Season (0 winter .. 3 autumn), _Holiday (0 none, 1 winter lights,
//   2 Halloween), _Daylight, _Lamps, _Busy (0..1), _Sky, _Ground, _Trees, _Wall, _Accent
//   (colours), _RoomTime (seconds) and _FrogSimple (1 = skip the falling snow or leaves).

#ifndef ROOM_GLSL
#define fract frac
#endif

// Room size in tank units (the tank is about 20 units wide, so a unit is about 4.5 cm).
#define ROOM_X 60.0
#define ROOM_Z 52.0
#define ROOM_FLOOR -17.0
#define ROOM_CEILING 45.0
#define BLUR 2.4

float RoomSoft(float d, float b) { return clamp(0.5 + d / (2.0 * b), 0.0, 1.0); }

float RoomRect(float2 p, float2 c, float2 h, float b)
{
    float2 q = h - abs(p - c);
    return RoomSoft(q.x, b) * RoomSoft(q.y, b);
}

float RoomDisc(float2 p, float2 c, float r, float b) { return RoomSoft(r - length(p - c), b); }

float RoomHash(float2 p) { return fract(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }

// A triangle with its point at the top: centre of the base c, half width w, height h.
float RoomTriangle(float2 p, float2 c, float w, float h, float b)
{
    float t = clamp((p.y - c.y) / h, 0.0, 1.0);
    float half_ = w * (1.0 - t);
    return RoomSoft(half_ - abs(p.x - c.x), b) * RoomSoft(p.y - c.y, b) * RoomSoft(c.y + h - p.y, b);
}

// A person seen from the side, standing at x on a floor at height f, h tall, walking (step 0..1).
float RoomPerson(float2 p, float x, float f, float h, float step_, float b)
{
    b *= 1.5;
    float swing = sin(step_ * 6.2832) * 0.07 * h;
    float m = RoomDisc(p, float2(x, f + 0.92 * h), 0.065 * h, b);
    m = max(m, RoomRect(p, float2(x, f + 0.64 * h), float2(0.14 * h, 0.2 * h), b));
    m = max(m, RoomRect(p, float2(x + swing, f + 0.22 * h), float2(0.055 * h, 0.23 * h), b));
    m = max(m, RoomRect(p, float2(x - swing, f + 0.22 * h), float2(0.055 * h, 0.23 * h), b));
    return m;
}

// How the room is lit: daylight from the windows plus the warm lamps.
float3 RoomLight()
{
    float3 day = float3(0.95, 0.97, 1.0) * (0.16 + 0.84 * _Daylight);
    float3 lamp = float3(1.0, 0.78, 0.52) * (0.55 * _Lamps);
    return day + lamp;
}

// The view out of a window or shop window: sky, trees, the ground and the season's weather.
float3 RoomOutside(float2 p, float horizon, float b)
{
    float up = clamp((p.y - horizon) / 30.0, 0.0, 1.0);
    float3 c = _Sky.rgb * (1.1 - 0.35 * up);
    // The sun or moon.
    float3 glowColour = _Daylight > 0.5 ? float3(3.0, 2.8, 2.2) : float3(0.9, 0.95, 1.2);
    c += glowColour * RoomDisc(p, float2(-30.0, horizon + 20.0), 2.5, 2.5) * 0.6;
    // Trees along the horizon.
    float treeTop = horizon + 4.0 + 5.0 * abs(sin(p.x * 0.21)) + 3.0 * sin(p.x * 0.53 + 1.0);
    float trees = RoomSoft(treeTop - p.y, b * 1.4);
    c = lerp(c, _Trees.rgb, trees);
    // The ground or snow.
    c = lerp(c, _Ground.rgb, RoomSoft(horizon - p.y, b));
    // A street lamp at night.
    float night = 1.0 - _Daylight;
    c += float3(1.6, 1.1, 0.5) * RoomDisc(p, float2(22.0, horizon + 12.0), 1.2, 2.0) * night;

    if (_FrogSimple < 0.5)
    {
        // Falling snow (winter), blossom (spring), leaves (autumn), or fireflies on summer nights.
        float speed = _Season < 0.5 ? 2.0 : _Season > 2.5 ? 2.6 : 1.2;
        float2 q = float2(p.x + sin(_RoomTime * 0.7 + p.y * 0.2) * 0.8, p.y + _RoomTime * speed);
        if (_Season > 1.5 && _Season < 2.5) q = float2(p.x + sin(_RoomTime * 0.3) * 2.0, p.y + sin(_RoomTime * 0.25) * 2.0);
        float2 cell = floor(q / 3.0);
        float2 inCell = q - cell * 3.0;
        float2 at = float2(RoomHash(cell), RoomHash(cell + 17.0)) * 2.2 + 0.4;
        float keep = step(0.55, RoomHash(cell + 41.0));
        float flake = RoomDisc(inCell, at, 0.35, 0.35) * keep;
        float3 flakeColour = float3(1.0, 1.0, 1.0);
        if (_Season > 0.5 && _Season < 1.5) flakeColour = float3(1.0, 0.75, 0.85);
        if (_Season > 2.5) flakeColour = float3(0.9, 0.45, 0.12) * (0.4 + 0.6 * _Daylight);
        if (_Season > 1.5 && _Season < 2.5) { flakeColour = float3(2.5, 2.4, 0.8); flake *= night * step(0.8, RoomHash(cell + 3.0)); }
        c = lerp(c, flakeColour, flake * 0.85);
    }
    return c;
}

// A window in a wall: frame, glass panes and the view, with the bars between panes.
float3 RoomWindow(float3 wall, float2 p, float2 centre, float2 half_, float horizon, float b)
{
    float frame = RoomRect(p, centre, half_ + 1.2, b);
    float glass = RoomRect(p, centre, half_, b);
    float bars = max(RoomRect(p, centre, float2(0.5, half_.y), b * 0.6), RoomRect(p, centre + float2(0.0, half_.y * 0.25), float2(half_.x, 0.5), b * 0.6));
    float3 c = lerp(wall, float3(0.85, 0.83, 0.8) * RoomLight(), frame);
    c = lerp(c, RoomOutside(p, horizon, b), glass);
    return lerp(c, float3(0.85, 0.83, 0.8) * RoomLight(), bars * glass);
}

// Strings of coloured bulbs along the top of a wall (winter lights or Halloween).
float3 RoomStringLights(float3 c, float2 p)
{
    if (_Holiday < 0.5) return c;
    float span = p.x / 14.0;
    float s = span - floor(span);
    float idx = floor(p.x / 3.5);
    float bx = (idx + 0.5) * 3.5;
    float bs = bx / 14.0 - floor(bx / 14.0);
    float by = 41.0 - 12.0 * bs * (1.0 - bs);
    float wire = RoomSoft(0.15 - abs(p.y - (41.0 - 12.0 * s * (1.0 - s))), 0.3);
    c = lerp(c, float3(0.05, 0.06, 0.05), wire * 0.6);
    float k = idx - 4.0 * floor(idx / 4.0);
    float3 bulb = k < 0.5 ? float3(1.0, 0.15, 0.1) : k < 1.5 ? float3(0.15, 1.0, 0.25) : k < 2.5 ? float3(1.0, 0.75, 0.2) : float3(0.2, 0.4, 1.0);
    if (_Holiday > 1.5) bulb = k < 1.5 ? float3(1.0, 0.45, 0.05) : float3(0.6, 0.15, 1.0);
    float twinkle = 0.55 + 0.45 * sin(_RoomTime * 1.7 + idx * 2.3);
    float glow = RoomDisc(p, float2(bx, by - 0.6), 0.6, 0.9);
    return c + bulb * glow * twinkle * 3.0;
}

// A decorated tree standing on the floor at x (winter lights only).
float3 RoomTree(float3 c, float2 p, float x)
{
    if (_Holiday < 0.5 || _Holiday > 1.5) return c;
    float f = ROOM_FLOOR;
    float tree = max(RoomTriangle(p, float2(x, f + 8.0), 13.0, 20.0, BLUR), RoomTriangle(p, float2(x, f + 20.0), 10.0, 17.0, BLUR));
    tree = max(tree, RoomTriangle(p, float2(x, f + 31.0), 7.0, 14.0, BLUR));
    float pot = RoomRect(p, float2(x, f + 4.0), float2(4.0, 4.0), BLUR);
    c = lerp(c, float3(0.5, 0.12, 0.1) * RoomLight(), pot);
    c = lerp(c, float3(0.06, 0.22, 0.09) * RoomLight(), tree);
    float2 cell = floor(p / 3.0);
    float2 at = cell * 3.0 + 1.5 + (float2(RoomHash(cell), RoomHash(cell + 9.0)) - 0.5) * 1.6;
    float on = step(0.45, RoomHash(cell + 5.0)) * (0.6 + 0.4 * sin(_RoomTime * 2.1 + RoomHash(cell) * 40.0));
    float k = RoomHash(cell + 2.0);
    float3 bulb = k < 0.33 ? float3(1.0, 0.2, 0.1) : k < 0.66 ? float3(1.0, 0.8, 0.3) : float3(0.3, 0.5, 1.0);
    c += bulb * RoomDisc(p, at, 0.5, 0.7) * on * tree * 3.0;
    c += float3(3.0, 2.4, 0.8) * RoomDisc(p, float2(x, f + 45.5), 1.4, 1.2);
    return c;
}

// A glowing pumpkin (Halloween) sitting at (x, y).
float3 RoomPumpkin(float3 c, float2 p, float2 at)
{
    if (_Holiday < 1.5) return c;
    float body = RoomRect(p, at + float2(0.0, 2.2), float2(3.2, 2.2), 1.2);
    c = lerp(c, float3(0.9, 0.4, 0.05) * RoomLight(), body);
    float face = RoomRect(p, at + float2(0.0, 2.2), float2(1.8, 0.9), 0.6);
    return c + float3(2.5, 1.2, 0.2) * face * (0.8 + 0.2 * sin(_RoomTime * 9.0));
}

// One shelf of tanks in the shop: dark frames, each tank glowing in its own colour, frogs inside.
float3 RoomTankShelves(float3 c, float2 p, float seed)
{
    float b = BLUR;
    for (float row = 0.0; row < 4.0; row += 1.0)
    {
        float base = ROOM_FLOOR + 2.0 + row * 12.0;
        c = lerp(c, float3(0.35, 0.3, 0.26) * RoomLight(), RoomRect(p, float2(p.x, base - 0.8), float2(1.0, 0.8), b));
        float col = floor((p.x + 8.0) / 16.0);
        float cx = col * 16.0;
        float h = RoomHash(float2(col + seed, row));
        float3 glow = h < 0.4 ? float3(0.35, 0.9, 0.45) : h < 0.7 ? float3(0.3, 0.75, 0.9) : h < 0.85 ? float3(0.7, 0.9, 0.4) : float3(0.95, 0.6, 0.35);
        float tank = RoomRect(p, float2(cx, base + 4.5), float2(6.5, 4.5), b);
        float inside = RoomRect(p, float2(cx, base + 4.5), float2(5.8, 3.8), b);
        c = lerp(c, float3(0.08, 0.08, 0.09), tank);
        float3 lit = glow * (0.3 + 0.5 * _Lamps) * (0.9 + 0.1 * sin(_RoomTime * 0.8 + h * 30.0));
        lit *= 0.6 + 0.4 * RoomSoft(p.y - base - 2.5, 1.5); // darker soil at the bottom of each tank
        c = lerp(c, lit, inside);
        // A frog or two hopping about.
        float hopX = cx + sin(_RoomTime * 0.4 + h * 20.0) * 4.0;
        float hopY = base + 1.2 + abs(sin(_RoomTime * 1.3 + h * 11.0)) * 1.5;
        c = lerp(c, float3(0.1, 0.25, 0.08), RoomRect(p, float2(hopX, hopY), float2(0.9, 0.6), 0.6) * inside * step(0.3, h));
    }
    return c;
}


// ---- The rooms added with the room upgrades (tables 2 and rooms) ----

// The sea seen through a window: sky, the sea with glinting waves, and the beach in front.
float3 RoomSeaView(float2 p, float horizon, float b)
{
    float up = clamp((p.y - horizon) / 30.0, 0.0, 1.0);
    float3 c = _Sky.rgb * (1.1 - 0.35 * up);
    float3 glowColour = _Daylight > 0.5 ? float3(3.0, 2.8, 2.2) : float3(0.9, 0.95, 1.2);
    c += glowColour * RoomDisc(p, float2(18.0, horizon + 14.0), 2.5, 2.5) * 0.6;
    float3 sea = lerp(float3(0.03, 0.06, 0.12), float3(0.12, 0.42, 0.55), 0.2 + 0.8 * _Daylight);
    float wave = sin(p.x * 0.7 + _RoomTime * 0.9 + p.y * 2.0) * sin(p.x * 0.23 - _RoomTime * 0.4);
    sea += float3(0.5, 0.55, 0.5) * step(0.85, wave) * (0.2 + 0.6 * _Daylight);
    c = lerp(c, sea, RoomSoft(horizon - p.y, 0.6));
    float3 sand = float3(0.85, 0.75, 0.55) * (0.15 + 0.85 * _Daylight);
    float shore = horizon - 6.0 + sin(p.x * 0.2 + _RoomTime * 0.5) * 0.8;
    c = lerp(c, float3(0.9, 0.95, 0.95) * (0.2 + 0.8 * _Daylight), RoomSoft(0.6 - abs(p.y - shore), 0.5) * 0.7);
    return lerp(c, sand, RoomSoft(shore - p.y, b));
}

// A plain lit doorway with its frame, at x on the floor, half width w.
float3 RoomDoor(float3 c, float2 p, float x, float w, float3 frameColour, float3 beyond)
{
    float f = ROOM_FLOOR;
    c = lerp(c, frameColour * RoomLight(), RoomRect(p, float2(x, f + 20.5), float2(w + 1.2, 21.0), BLUR));
    return lerp(c, beyond, RoomRect(p, float2(x, f + 20.0), float2(w, 20.0), BLUR));
}

// A framed picture: frame colour, then a simple two-tone painting.
float3 RoomPicture(float3 c, float2 p, float2 at, float2 h, float3 frameColour, float3 a, float3 bb)
{
    float3 light = RoomLight();
    c = lerp(c, frameColour * light, RoomRect(p, at, h + 1.0, BLUR));
    float3 art = lerp(a, bb, RoomSoft(p.y - at.y - 2.0 * sin(p.x * 0.5), 1.2));
    return lerp(c, art * light, RoomRect(p, at, h, BLUR));
}

// Someone walking slowly to and fro along a wall.
float3 RoomWalker(float3 c, float2 p, float speed, float phase, float range, float3 colour, float busy)
{
    float t = _RoomTime;
    float x = sin(t * speed + phase) * range;
    float step_ = t * speed * 8.0 * abs(cos(t * speed + phase));
    return lerp(c, colour * RoomLight(), RoomPerson(p, x, ROOM_FLOOR, 37.0, step_, BLUR) * busy);
}

float3 RoomClassroom(float face, float2 p, float3 c)
{
    float b = BLUR;
    float f = ROOM_FLOOR;
    float3 light = RoomLight();
    if (face < 0.5)
    {
        // The chalkboard, with a frog drawn on it and lines of writing, and a clock above.
        c = lerp(c, float3(0.45, 0.33, 0.2) * light, RoomRect(p, float2(0.0, 17.0), float2(31.0, 12.0), b));
        float board = RoomRect(p, float2(0.0, 17.0), float2(30.0, 11.0), b);
        float3 chalk = float3(0.9, 0.92, 0.88);
        float3 bc = float3(0.12, 0.25, 0.18);
        float frog = RoomSoft(0.25 - abs(length((p - float2(-12.0, 15.0)) * float2(0.8, 1.2)) - 5.0), 0.3);
        frog = max(frog, RoomSoft(0.25 - abs(length(p - float2(-15.0, 21.0)) - 1.6), 0.3));
        frog = max(frog, RoomSoft(0.25 - abs(length(p - float2(-9.0, 21.0)) - 1.6), 0.3));
        bc = lerp(bc, chalk, frog * 0.8);
        float line_ = step(0.0, sin(p.x * 3.0 + floor(p.y / 3.0) * 1.7)) * RoomSoft(0.25 - abs(p.y - 3.0 * floor(p.y / 3.0) - 1.5), 0.2);
        bc = lerp(bc, chalk, line_ * RoomRect(p, float2(12.0, 17.0), float2(13.0, 8.0), 0.5) * 0.6);
        c = lerp(c, bc * light, board);
        c = lerp(c, float3(0.95, 0.95, 0.92) * light, RoomDisc(p, float2(0.0, 36.0), 3.0, 1.0));
        float hand = RoomRect(p, float2(0.0, 37.0), float2(0.2, 1.2), 0.3);
        c = lerp(c, float3(0.1, 0.1, 0.1), hand);
        c = RoomWalker(c, p, 0.06, 0.5, 30.0, float3(0.35, 0.25, 0.45), step(0.3, _Busy));
    }
    else if (face < 1.5)
    {
        // Tall windows along the left wall.
        c = RoomWindow(c, p, float2(-24.0, 19.0), float2(10.0, 13.0), 10.0, b);
        c = RoomWindow(c, p, float2(14.0, 19.0), float2(10.0, 13.0), 10.0, b);
        c = RoomPumpkin(c, p, float2(-24.0, 4.8));
    }
    else if (face < 2.5)
    {
        // Pictures the children painted, an alphabet strip, and cubbies with bags.
        for (float k = 0.0; k < 5.0; k += 1.0)
        {
            float3 a = float3(RoomHash(float2(k, 1.0)), RoomHash(float2(k, 2.0)), RoomHash(float2(k, 3.0))) * 0.7 + 0.25;
            c = RoomPicture(c, p, float2(-36.0 + k * 18.0, 24.0), float2(6.0, 4.5), float3(0.95, 0.95, 0.95), a, float3(0.95, 0.92, 0.85));
        }
        float slot = floor(p.x / 4.0);
        float3 letter = float3(RoomHash(float2(slot, 5.0)), RoomHash(float2(slot, 6.0)), RoomHash(float2(slot, 7.0))) * 0.6 + 0.35;
        c = lerp(c, letter * light, RoomRect(p, float2(slot * 4.0 + 2.0, 34.0), float2(1.6, 1.6), 0.5));
        c = lerp(c, float3(0.6, 0.45, 0.3) * light, RoomRect(p, float2(0.0, f + 7.0), float2(40.0, 7.0), b));
        float cub = floor(p.x / 8.0);
        float3 bag = float3(RoomHash(float2(cub, 9.0)), 0.3, RoomHash(float2(cub, 4.0))) * 0.8;
        c = lerp(c, bag * light, RoomRect(p, float2(cub * 8.0 + 4.0, f + 7.5), float2(2.5, 3.0), b) * step(0.4, RoomHash(float2(cub, 2.0))) * RoomRect(p, float2(0.0, f + 7.0), float2(39.0, 7.0), 0.5));
        c = RoomTree(c, p, 46.0);
    }
    else
    {
        // The door to the corridor and a notice board.
        c = RoomDoor(c, p, -30.0, 7.0, float3(0.45, 0.33, 0.2), float3(0.85, 0.85, 0.8) * (0.3 + 0.7 * light));
        c = lerp(c, float3(0.6, 0.45, 0.3) * light, RoomRect(p, float2(14.0, 18.0), float2(14.0, 9.0), b));
        float pin = floor(p.x / 5.0) + floor(p.y / 5.0) * 7.0;
        float3 note = float3(1.0, 0.95, 0.6) * (0.8 + 0.2 * RoomHash(float2(pin, 1.0)));
        c = lerp(c, note * light, RoomRect(p, float2(floor(p.x / 5.0) * 5.0 + 2.5, floor(p.y / 5.0) * 5.0 + 2.5), float2(1.8, 1.8), 0.5) * RoomRect(p, float2(14.0, 18.0), float2(13.0, 8.0), 0.5) * step(0.35, RoomHash(float2(pin, 2.0))));
    }
    return c;
}

float3 RoomLab(float face, float2 p, float3 c)
{
    float b = BLUR;
    float f = ROOM_FLOOR;
    float3 light = RoomLight();
    float t = _RoomTime;
    if (face < 0.5)
    {
        // Shelves of bubbling flasks in glowing colours, and a whiteboard with a DNA spiral.
        for (float row = 0.0; row < 3.0; row += 1.0)
        {
            float base = f + 8.0 + row * 9.0;
            c = lerp(c, float3(0.55, 0.57, 0.6) * light, RoomRect(p, float2(-22.0, base - 0.5), float2(16.0, 0.5), b));
            float slot = floor((p.x + 38.0) / 4.0);
            float cx = slot * 4.0 - 36.0;
            float h = RoomHash(float2(slot, row));
            float3 glow = h < 0.33 ? float3(0.2, 1.0, 0.4) : h < 0.66 ? float3(0.3, 0.6, 1.2) : float3(1.2, 0.4, 0.9);
            float flask = max(RoomDisc(p, float2(cx, base + 1.6), 1.5, 0.6), RoomRect(p, float2(cx, base + 3.6), float2(0.45, 1.0), 0.4));
            flask *= RoomRect(p, float2(-22.0, base), float2(15.5, 6.0), 0.5);
            c = lerp(c, glow * (0.4 + 0.6 * _Lamps) * (0.8 + 0.2 * sin(t * 2.0 + h * 20.0)), flask);
            float bubble = RoomDisc(p, float2(cx + sin(t + h * 9.0) * 0.5, base + 1.0 + fract(t * 0.5 + h) * 3.0), 0.3, 0.3);
            c += float3(1.0, 1.0, 1.0) * bubble * flask * 0.5;
        }
        c = lerp(c, float3(0.4, 0.42, 0.45) * light, RoomRect(p, float2(22.0, 20.0), float2(15.0, 10.0), b));
        float3 wb = float3(0.95, 0.96, 0.97) * light;
        float strandA = RoomSoft(0.35 - abs(p.y - 20.0 - 6.0 * sin(p.x * 0.4)), 0.3);
        float strandB = RoomSoft(0.35 - abs(p.y - 20.0 + 6.0 * sin(p.x * 0.4)), 0.3);
        float rungs = RoomSoft(0.3 - abs(fract(p.x / 2.0) - 0.5) * 2.0, 0.2) * RoomSoft(6.0 * abs(sin(p.x * 0.4)) - abs(p.y - 20.0), 0.3);
        wb = lerp(wb, float3(0.2, 0.3, 0.8), strandA);
        wb = lerp(wb, float3(0.8, 0.2, 0.2), strandB);
        wb = lerp(wb, float3(0.3, 0.3, 0.3), rungs * 0.6);
        c = lerp(c, wb, RoomRect(p, float2(22.0, 20.0), float2(14.0, 9.0), b));
        c = RoomWalker(c, p, 0.05, 2.0, 32.0, float3(0.92, 0.92, 0.9), step(0.3, _Busy));
    }
    else if (face < 1.5)
    {
        // A fume cupboard glowing green, and a window.
        c = lerp(c, float3(0.6, 0.62, 0.64) * light, RoomRect(p, float2(-18.0, f + 22.0), float2(14.0, 22.0), b));
        float hood = RoomRect(p, float2(-18.0, f + 22.0), float2(12.0, 8.0), b);
        c = lerp(c, float3(0.25, 0.9, 0.45) * (0.4 + 0.5 * _Lamps) * (0.85 + 0.15 * sin(t * 1.3)), hood);
        c = RoomWindow(c, p, float2(24.0, 19.0), float2(11.0, 12.0), 10.0, b);
    }
    else if (face < 2.5)
    {
        // A big chart of squares (like a periodic table) and jars on a bench.
        float2 cell = floor((p - float2(-30.0, 14.0)) / 3.2);
        float inChart = RoomRect(p, float2(-6.0, 24.0), float2(24.0, 10.0), 0.6);
        float3 sq = float3(RoomHash(cell), RoomHash(cell + 3.0), 0.6) * 0.5 + 0.4;
        float gap = RoomRect(p, cell * 3.2 + float2(-30.0, 14.0) + 1.6, float2(1.3, 1.3), 0.3);
        c = lerp(c, float3(0.95, 0.95, 0.95) * light, inChart);
        c = lerp(c, sq * light, inChart * gap * step(0.15, RoomHash(cell + 11.0)));
        c = lerp(c, float3(0.2, 0.2, 0.22) * light, RoomRect(p, float2(0.0, f + 8.0), float2(42.0, 1.0), b));
        float jar = floor(p.x / 7.0);
        float jx = jar * 7.0 + 3.5;
        c = lerp(c, float3(0.55, 0.75, 0.6) * light, RoomRect(p, float2(jx, f + 12.0), float2(2.0, 3.0), b) * step(0.3, RoomHash(float2(jar, 8.0))));
        c = lerp(c, float3(0.2, 0.45, 0.15) * light, RoomDisc(p, float2(jx, f + 11.5), 1.1, 0.6) * step(0.3, RoomHash(float2(jar, 8.0))));
    }
    else
    {
        c = RoomDoor(c, p, -30.0, 7.0, float3(0.6, 0.62, 0.64), float3(0.8, 0.85, 0.85) * (0.3 + 0.7 * light));
        c = lerp(c, float3(0.15, 0.15, 0.15) * light, RoomDisc(p, float2(-30.0, 22.0), 3.0, 0.8));
        c = lerp(c, float3(0.8, 0.9, 0.95) * light, RoomDisc(p, float2(-30.0, 22.0), 2.3, 0.8));
        c = lerp(c, float3(0.95, 0.85, 0.1) * light, RoomTriangle(p, float2(16.0, 16.0), 6.0, 10.0, 0.8));
        c = lerp(c, float3(0.1, 0.1, 0.1), RoomRect(p, float2(16.0, 20.5), float2(0.6, 2.5), 0.4));
    }
    return c;
}

float3 RoomMuseum(float face, float2 p, float3 c)
{
    float b = BLUR;
    float f = ROOM_FLOOR;
    float3 light = RoomLight();
    float3 gold = float3(0.75, 0.58, 0.25);
    if (face < 0.5)
    {
        // A giant frog skeleton in a glass case under a spotlight, with a plaque.
        c += float3(1.0, 0.9, 0.7) * 0.5 * RoomDisc(p, float2(0.0, 14.0), 16.0, 12.0);
        c = lerp(c, float3(0.3, 0.25, 0.22) * light, RoomRect(p, float2(0.0, f + 4.0), float2(18.0, 4.0), b));
        c = lerp(c, float3(0.6, 0.7, 0.72) * light * 0.8, RoomRect(p, float2(0.0, f + 18.0), float2(17.0, 10.0), b) * 0.35);
        float3 bone = float3(0.92, 0.88, 0.78) * light * 1.2;
        float2 q = p - float2(0.0, f + 16.0);
        float skel = RoomSoft(0.35 - abs(length(q * float2(0.7, 1.4)) - 4.5), 0.3);
        skel = max(skel, RoomSoft(0.35 - abs(length(q - float2(6.0, 2.5)) - 2.0), 0.3));
        skel = max(skel, RoomSoft(0.35 - abs(q.y + 0.5 - 0.6 * abs(fract(q.x / 1.4) - 0.5)), 0.3) * RoomRect(q, float2(0.0, 0.0), float2(5.5, 3.0), 0.3) * step(abs(q.y), 2.0));
        skel = max(skel, RoomRect(q, float2(-7.0, -3.0), float2(3.0, 0.3), 0.3));
        skel = max(skel, RoomRect(q, float2(6.5, -3.5), float2(0.3, 2.5), 0.3));
        skel = max(skel, RoomRect(q, float2(-4.0, -4.0), float2(0.3, 2.0), 0.3));
        c = lerp(c, bone, skel);
        c = lerp(c, gold * light, RoomRect(p, float2(0.0, f + 6.0), float2(4.0, 1.0), 0.6));
        c = RoomWalker(c, p, 0.04, 0.0, 34.0, float3(0.3, 0.35, 0.5), step(0.2, _Busy));
        c = RoomWalker(c, p, 0.03, 3.0, 40.0, float3(0.55, 0.3, 0.25), step(0.6, _Busy));
    }
    else if (face < 2.5)
    {
        // Paintings of famous frogs in gold frames, each with a little light above.
        float side = face < 1.5 ? 0.0 : 5.0;
        for (float k = 0.0; k < 3.0; k += 1.0)
        {
            float x = -30.0 + k * 30.0;
            float3 a = float3(RoomHash(float2(k, side)), RoomHash(float2(k, side + 1.0)), 0.3) * 0.5 + 0.2;
            c = RoomPicture(c, p, float2(x, 18.0), float2(9.0, 7.0), gold, a, float3(0.25, 0.45, 0.2));
            c = lerp(c, float3(0.15, 0.4, 0.12) * light, RoomDisc(p, float2(x, 16.0), 3.0, 1.2));
            c += float3(1.0, 0.9, 0.7) * 0.25 * RoomDisc(p, float2(x, 22.0), 9.0, 8.0);
            c = lerp(c, gold * light, RoomRect(p, float2(x, 30.0), float2(2.0, 0.5), 0.5));
        }
        c = lerp(c, float3(0.6, 0.1, 0.12) * light, RoomRect(p, float2(0.0, f + 4.0), float2(44.0, 0.4), 0.6));
        c = RoomTree(c, p, 50.0);
    }
    else
    {
        // A grand arch into the next hall.
        float arch = max(RoomRect(p, float2(-20.0, f + 14.0), float2(10.0, 14.0), b), RoomDisc(p, float2(-20.0, f + 28.0), 10.0, b));
        c = lerp(c, float3(0.9, 0.87, 0.8) * light, max(RoomRect(p, float2(-20.0, f + 15.0), float2(12.0, 15.0), b), RoomDisc(p, float2(-20.0, f + 28.0), 12.0, b)));
        c = lerp(c, float3(0.95, 0.88, 0.75) * (0.3 + 0.7 * light), arch);
        c = RoomPumpkin(c, p, float2(20.0, f));
    }
    return c;
}

float3 RoomCabin(float face, float2 p, float3 c)
{
    float b = BLUR;
    float f = ROOM_FLOOR;
    float3 light = RoomLight();
    float t = _RoomTime;
    // Log walls: rounded logs one on another.
    float logRow = fract((p.y - f) / 4.0);
    c *= 0.75 + 0.35 * sqrt(max(0.0, 1.0 - (2.0 * logRow - 1.0) * (2.0 * logRow - 1.0)));
    if (face < 0.5)
    {
        // The stone fireplace with a crackling fire and a mirror above it.
        float2 stone = floor(float2(p.x / 4.0 + floor(p.y / 3.0) * 0.5, p.y / 3.0));
        float3 sc = float3(0.55, 0.52, 0.48) * (0.75 + 0.4 * RoomHash(stone)) * light;
        c = lerp(c, sc, RoomRect(p, float2(0.0, f + 18.0), float2(14.0, 18.0), b));
        c = lerp(c, float3(0.05, 0.04, 0.03), RoomRect(p, float2(0.0, f + 7.0), float2(8.0, 6.0), b));
        float flame = RoomTriangle(p, float2(0.0 + sin(t * 7.0) * 0.5, f + 2.0), 5.0, 8.0 + 2.0 * sin(t * 5.3), 1.2);
        flame = max(flame, RoomTriangle(p, float2(-3.0, f + 2.0), 2.5, 5.0 + 1.5 * sin(t * 6.1 + 1.0), 1.0));
        flame = max(flame, RoomTriangle(p, float2(3.0, f + 2.0), 2.5, 5.5 + 1.5 * sin(t * 4.7 + 2.0), 1.0));
        c = lerp(c, float3(2.4, 1.1, 0.25) * (0.9 + 0.1 * sin(t * 11.0)), flame);
        c += float3(1.0, 0.5, 0.15) * 0.35 * RoomDisc(p, float2(0.0, f + 6.0), 10.0, 14.0);
        c = lerp(c, float3(0.4, 0.26, 0.15) * light, RoomRect(p, float2(0.0, f + 14.0), float2(16.0, 0.8), b));
        c = RoomPicture(c, p, float2(0.0, 25.0), float2(7.0, 5.0), float3(0.35, 0.22, 0.12), float3(0.3, 0.5, 0.35), float3(0.6, 0.75, 0.85));
        c = RoomTree(c, p, 36.0);
    }
    else if (face < 1.5)
    {
        // A window onto the woods, and snowshoes on the wall.
        c = RoomWindow(c, p, float2(-10.0, 17.0), float2(12.0, 11.0), 10.0, b);
        for (float s = -1.0; s < 2.0; s += 2.0)
            c = lerp(c, float3(0.45, 0.3, 0.15) * light, RoomSoft(0.4 - abs(length((p - float2(24.0 + s * 3.0, 18.0)) * float2(1.0, 0.45)) - 2.6), 0.4));
    }
    else if (face < 2.5)
    {
        // A bunk with a patchwork quilt, and a lantern on a hook.
        c = lerp(c, float3(0.38, 0.25, 0.14) * light, RoomRect(p, float2(-8.0, f + 6.0), float2(20.0, 6.0), b));
        float2 patch_ = floor(p / 3.0);
        float3 quilt = float3(RoomHash(patch_), RoomHash(patch_ + 2.0) * 0.6, RoomHash(patch_ + 5.0) * 0.5) * 0.6 + 0.2;
        c = lerp(c, quilt * light, RoomRect(p, float2(-8.0, f + 11.0), float2(19.0, 2.0), 0.6));
        c = lerp(c, float3(0.85, 0.83, 0.78) * light, RoomRect(p, float2(-24.0, f + 13.5), float2(3.0, 1.2), 0.8));
        c = lerp(c, float3(0.1, 0.1, 0.1) * light, RoomRect(p, float2(26.0, 24.0), float2(1.6, 2.4), 0.6));
        c += float3(1.6, 1.0, 0.4) * (0.4 + _Lamps) * RoomDisc(p, float2(26.0, 24.0), 1.0, 0.8);
        c += float3(1.0, 0.6, 0.25) * 0.3 * _Lamps * RoomDisc(p, float2(26.0, 24.0), 6.0, 8.0);
    }
    else
    {
        c = RoomDoor(c, p, -28.0, 7.0, float3(0.35, 0.22, 0.12), float3(0.3, 0.22, 0.14) * light);
        c = RoomPumpkin(c, p, float2(-14.0, f));
        c = lerp(c, float3(0.5, 0.35, 0.2) * light, RoomRect(p, float2(18.0, 22.0), float2(0.5, 10.0), 0.6));
        c = lerp(c, float3(0.2, 0.2, 0.22) * light, RoomRect(p, float2(18.0, 32.5), float2(4.0, 0.6), 0.6));
    }
    return c;
}

float3 RoomBeachHouse(float face, float2 p, float3 c)
{
    float b = BLUR;
    float f = ROOM_FLOOR;
    float3 light = RoomLight();
    // White painted boards.
    c *= 0.9 + 0.1 * step(0.08, fract(p.y / 3.0));
    if (face < 0.5)
    {
        // A wide window onto the sea.
        float2 wc = float2(0.0, 18.0);
        float2 wh = float2(30.0, 13.0);
        c = lerp(c, float3(0.95, 0.95, 0.93) * light, RoomRect(p, wc, wh + 1.2, b));
        c = lerp(c, RoomSeaView(p, 14.0, b), RoomRect(p, wc, wh, b));
        c = lerp(c, float3(0.95, 0.95, 0.93) * light, RoomRect(p, wc, float2(0.5, wh.y), b * 0.6) * RoomRect(p, wc, wh, b));
        c = RoomWalker(c, p, 0.05, 1.0, 26.0, float3(0.85, 0.45, 0.3), step(0.2, _Busy));
    }
    else if (face < 1.5)
    {
        // A surfboard leaning on the wall and a shelf of shells.
        float board = RoomSoft(1.0 - length((p - float2(-20.0, f + 16.0)) * float2(0.45, 0.065)), 0.08);
        c = lerp(c, lerp(float3(0.95, 0.55, 0.2), float3(0.2, 0.6, 0.85), step(0.0, sin(p.y * 0.6))) * light, board);
        c = lerp(c, float3(0.7, 0.55, 0.38) * light, RoomRect(p, float2(14.0, 20.0), float2(14.0, 0.6), b));
        for (float k = 0.0; k < 5.0; k += 1.0)
            c = lerp(c, float3(0.95, 0.85, 0.8) * light, RoomDisc(p, float2(3.0 + k * 5.5, 22.0), 1.4 + 0.6 * RoomHash(float2(k, 1.0)), 0.6));
        c = RoomWindow(c, p, float2(14.0, 8.0), float2(8.0, 7.0), 0.0, b);
    }
    else if (face < 2.5)
    {
        // A rattan chair, a big leafy palm and a paddle fan's shadow.
        c = lerp(c, float3(0.75, 0.6, 0.38) * light, max(RoomRect(p, float2(-14.0, f + 7.0), float2(8.0, 4.0), b), RoomDisc(p, float2(-14.0, f + 14.0), 8.0, b) * RoomSoft(p.y - f - 9.0, 1.0)));
        c = lerp(c, float3(0.55, 0.75, 0.85) * light, RoomRect(p, float2(-14.0, f + 11.5), float2(6.5, 1.5), b));
        c = lerp(c, float3(0.6, 0.4, 0.28) * light, RoomRect(p, float2(20.0, f + 4.0), float2(4.0, 4.0), b));
        for (float k = 0.0; k < 7.0; k += 1.0)
        {
            float a = -1.2 + k * 0.4;
            float2 dir = float2(sin(a), cos(a));
            float2 q = p - float2(20.0, f + 10.0);
            float along = dot(q, dir);
            float off = abs(dot(q, float2(dir.y, -dir.x)) + 0.02 * along * along);
            c = lerp(c, float3(0.15, 0.4, 0.15) * light, RoomSoft(1.4 * (1.0 - along / 16.0) - off, 0.6) * step(0.0, along) * step(along, 16.0));
        }
        c = RoomTree(c, p, -42.0);
    }
    else
    {
        // The open door to the deck: sun and sea beyond.
        c = lerp(c, float3(0.95, 0.95, 0.93) * light, RoomRect(p, float2(-24.0, f + 20.5), float2(13.0, 21.0), b));
        c = lerp(c, RoomSeaView(p, 2.0, b), RoomRect(p, float2(-24.0, f + 20.0), float2(12.0, 20.0), b));
        c = RoomPumpkin(c, p, float2(8.0, f));
    }
    return c;
}

float3 RoomFairTent(float face, float2 p, float3 c)
{
    float b = BLUR;
    float f = ROOM_FLOOR;
    float3 light = RoomLight();
    float t = _RoomTime;
    // Red and white striped canvas.
    c = lerp(float3(0.92, 0.9, 0.86), float3(0.78, 0.16, 0.14), step(0.5, fract(p.x / 10.0))) * light * (0.85 + 0.15 * RoomSoft(p.y - f - 6.0, 8.0));
    // Bunting along the top.
    float flag = floor(p.x / 4.0);
    float3 fc = float3(RoomHash(float2(flag, 1.0)), RoomHash(float2(flag, 2.0)), RoomHash(float2(flag, 3.0))) * 0.7 + 0.3;
    float sway = sin(t * 1.5 + flag) * 0.3;
    c = lerp(c, fc * light, RoomTriangle(float2(p.x, -p.y), float2(flag * 4.0 + 2.0 + sway, -38.0), 1.6, 3.0, 0.4));
    if (face < 0.5)
    {
        // The stage with the judges' banner and a big rosette.
        c = lerp(c, float3(0.45, 0.32, 0.2) * light, RoomRect(p, float2(0.0, f + 3.0), float2(30.0, 3.0), b));
        c = lerp(c, float3(0.15, 0.25, 0.6) * light, RoomRect(p, float2(0.0, 28.0), float2(20.0, 3.5), b));
        float letters = step(0.0, sin(p.x * 2.2)) * RoomRect(p, float2(0.0, 28.0), float2(17.0, 1.5), 0.3);
        c = lerp(c, float3(1.0, 0.9, 0.4) * light, letters);
        float rosette = RoomDisc(p, float2(0.0, 18.0), 5.0, 0.8);
        c = lerp(c, float3(0.9, 0.75, 0.2) * light, rosette);
        c = lerp(c, float3(0.85, 0.15, 0.15) * light, RoomDisc(p, float2(0.0, 18.0), 2.5, 0.6));
        c = lerp(c, float3(0.9, 0.75, 0.2) * light, RoomRect(p, float2(-2.0, 10.0), float2(1.2, 4.0), 0.5) + RoomRect(p, float2(2.0, 10.0), float2(1.2, 4.0), 0.5));
        c += float3(1.0, 0.95, 0.8) * 0.4 * RoomDisc(p, float2(0.0, f + 12.0), 14.0, 10.0);
    }
    else if (face < 1.5)
    {
        // Other keepers' tanks on show along a table.
        c = lerp(c, float3(0.9, 0.9, 0.88) * light, RoomRect(p, float2(0.0, f + 6.0), float2(46.0, 6.0), b));
        float col = floor((p.x + 7.0) / 14.0);
        float cx = col * 14.0;
        float h = RoomHash(float2(col, 3.0));
        float3 glow = h < 0.5 ? float3(0.35, 0.85, 0.45) : float3(0.4, 0.7, 0.9);
        c = lerp(c, float3(0.08, 0.08, 0.09), RoomRect(p, float2(cx, f + 17.0), float2(5.5, 4.5), b));
        c = lerp(c, glow * (0.3 + 0.5 * _Lamps), RoomRect(p, float2(cx, f + 17.0), float2(4.8, 3.8), b));
        c = lerp(c, float3(0.9, 0.75, 0.2) * light, RoomDisc(p, float2(cx + 4.0, f + 23.5), 1.2, 0.5) * step(0.6, h));
    }
    else if (face < 2.5)
    {
        // A crowd watching the judging.
        for (float k = 0.0; k < 5.0; k += 1.0)
        {
            float x = -36.0 + k * 18.0 + sin(t * 0.3 + k) * 2.0;
            float3 col = float3(RoomHash(float2(k, 4.0)), RoomHash(float2(k, 5.0)), RoomHash(float2(k, 6.0))) * 0.5 + 0.15;
            c = lerp(c, col * light, RoomPerson(p, x, f, 34.0 + 4.0 * RoomHash(float2(k, 7.0)), 0.25, b) * step(k * 0.18, _Busy + 0.2));
        }
    }
    else
    {
        // The tent's opening onto the showground.
        float open = RoomTriangle(p, float2(-20.0, f), 14.0, 40.0, b);
        c = lerp(c, RoomOutside(p, 2.0, b), open);
        c = RoomPumpkin(c, p, float2(14.0, f));
        c = RoomTree(c, p, 30.0);
    }
    return c;
}

// ---- More rooms (save version 76) ----

// A leafy plant: leaves fanning out from a point, len long.
float RoomLeaves(float2 p, float2 at, float len, float spread, float seed)
{
    // Out of reach of even the longest leaf (most of the wall): nothing to work out.
    if (length(p - at) > len * 1.2 + 1.0) return 0.0;
    float m = 0.0;
    for (float k = 0.0; k < 7.0; k += 1.0)
    {
        float a = (k - 3.0) * spread + (RoomHash(float2(k, seed)) - 0.5) * 0.3;
        float2 dir = float2(sin(a), cos(a));
        float2 q = p - at;
        float along = dot(q, dir);
        float l = len * (0.75 + 0.35 * RoomHash(float2(seed, k)));
        float off = abs(dot(q, float2(dir.y, -dir.x)));
        float wide = 0.16 * l * sin(3.1416 * clamp(along / l, 0.0, 1.0));
        m = max(m, RoomSoft(wide - off, 0.7) * step(0.0, along) * step(along, l));
    }
    return m;
}

float3 RoomGreenhouse(float face, float2 p, float3 c)
{
    float b = BLUR;
    float f = ROOM_FLOOR;
    float3 light = RoomLight();
    float t = _RoomTime;
    // A low brick wall, and glass in a white iron frame from there to the roof.
    float row = floor((p.y - f) / 2.2);
    float2 brick = float2(p.x / 5.0 + 0.5 * (row - 2.0 * floor(row / 2.0)), (p.y - f) / 2.2);
    float mortar = max(step(0.93, fract(brick.x)), step(0.84, fract(brick.y)));
    c = lerp(_Wall.rgb * (0.8 + 0.3 * RoomHash(floor(brick))), float3(0.75, 0.72, 0.66), mortar) * light;
    float glass = RoomSoft(p.y + 6.0, 0.8);
    // Each wall looks out a different way, so the sun shows through only one of them.
    float2 away = float2(face * 200.0, 0.0);
    c = lerp(c, RoomOutside(p + away, 0.0, b) * 0.95 + float3(0.03, 0.05, 0.04) * light, glass);
    float3 iron = float3(0.9, 0.93, 0.9) * light;
    float barX = abs(p.x - 12.0 * floor(p.x / 12.0 + 0.5));
    float barY = abs(p.y - 13.0 * floor(p.y / 13.0 + 0.5) - 1.0);
    c = lerp(c, iron, max(RoomSoft(0.55 - barX, 0.6), RoomSoft(0.35 - barY, 0.5)) * glass);
    c = lerp(c, iron, RoomSoft(1.0 - abs(p.y + 6.0), 0.7));
    if (face > 2.5)
    {
        // The door to the garden, with a coiled hose beside it.
        c = lerp(c, iron, RoomRect(p, float2(-22.0, f + 19.5), float2(10.0, 20.0), 1.0));
        c = lerp(c, RoomOutside(p + away, -4.0, b), RoomRect(p, float2(-22.0, f + 19.0), float2(8.5, 18.0), 1.0));
        c = lerp(c, iron, RoomRect(p, float2(-22.0, f + 16.0), float2(8.5, 0.6), 0.6));
        float coil = length(p - float2(4.0, f + 6.5));
        c = lerp(c, float3(0.15, 0.45, 0.25) * light, RoomSoft(4.0 - abs(coil - 2.2) * 2.2, 1.0) * step(coil, 5.0));
        c = RoomPumpkin(c, p, float2(16.0, f));
        c = RoomTree(c, p, 38.0);
    }
    else
    {
        // A long bench of pots and seed trays, each with its own plant.
        c = lerp(c, float3(0.6, 0.5, 0.38) * light, RoomRect(p, float2(0.0, f + 11.0), float2(46.0, 0.9), 0.8));
        c = lerp(c, float3(0.45, 0.37, 0.28) * light, RoomSoft(0.7 - abs(p.x - 23.0 * floor(p.x / 23.0 + 0.5)), 0.7) * RoomRect(p, float2(0.0, f + 5.5), float2(47.0, 5.5), 0.8));
        float col = floor(p.x / 9.0);
        for (float k = -1.0; k < 2.0; k += 1.0)
        {
            // Leaves can reach over into the next plant's space, so look at the neighbours too.
            float id = col + k;
            float x = id * 9.0 + 4.5;
            float h = RoomHash(float2(id, face + 1.0));
            float on = step(abs(x), 44.0);
            float3 pot = h < 0.6 ? float3(0.7, 0.36, 0.22) : float3(0.3, 0.48, 0.56);
            float3 leaf = lerp(float3(0.13, 0.36, 0.1), float3(0.34, 0.52, 0.16), RoomHash(float2(id, face + 4.0)));
            if (p.y > 16.0)
            {
                // A hanging basket over every other pot.
                float hang = step(0.55, RoomHash(float2(id, face + 11.0))) * on;
                float2 bk = float2(x + sin(t * 0.5 + id * 2.0) * 0.4, 29.0);
                c = lerp(c, float3(0.2, 0.18, 0.15) * light, RoomRect(p, bk + float2(0.0, 8.5), float2(0.12, 8.0), 0.3) * hang * 0.8);
                c = lerp(c, float3(0.42, 0.28, 0.16) * light, RoomRect(p, bk, float2(2.6, 1.3), 0.8) * hang);
                float2 down = float2(p.x, 2.0 * bk.y - p.y);
                c = lerp(c, leaf * 0.9 * light, max(RoomDisc(p, bk + float2(0.0, 1.8), 2.8, 1.0), RoomLeaves(down, bk, 7.0, 0.3, id + 50.0)) * hang);
                continue;
            }
            c = lerp(c, pot * light, RoomRect(p, float2(x, f + 13.6), float2(2.0 + h, 1.9), 0.7) * on);
            float sway = sin(t * 0.7 + id) * 0.25;
            c = lerp(c, leaf * light, RoomLeaves(p, float2(x + sway, f + 15.0), 6.0 + 7.0 * h, 0.36, id + face * 20.0) * on);
            float3 bloom = h < 0.3 ? float3(0.95, 0.35, 0.45) : h < 0.65 ? float3(0.98, 0.8, 0.25) : float3(0.75, 0.5, 0.95);
            c = lerp(c, bloom * light, RoomDisc(p, float2(x + sway, f + 20.0 + 7.0 * h), 1.2, 0.6) * on * step(0.35, RoomHash(float2(id, face + 7.0))));
        }
        if (face < 0.5) c = RoomWalker(c, p, 0.04, 1.0, 34.0, float3(0.3, 0.42, 0.3), step(0.2, _Busy));
    }
    return c;
}

// Shelves of books from the floor up: rows of spines in old cloth and leather colours.
float3 RoomBooks(float3 c, float2 p, float left, float right, float seed)
{
    float f = ROOM_FLOOR;
    float3 light = RoomLight();
    float inCase = RoomSoft(p.x - left, 0.8) * RoomSoft(right - p.x, 0.8) * RoomSoft(38.0 - p.y, 0.8);
    float row = floor((p.y - f - 3.0) / 6.8);
    float y = p.y - f - 3.0 - row * 6.8;
    float slot = floor(p.x / 1.3);
    float h1 = RoomHash(float2(slot, row + seed));
    float h2 = RoomHash(float2(slot + 0.5, row + seed));
    float3 spine = h1 < 0.3 ? float3(0.45, 0.14, 0.1) : h1 < 0.55 ? float3(0.14, 0.27, 0.2) : h1 < 0.75 ? float3(0.16, 0.2, 0.36) : h1 < 0.9 ? float3(0.55, 0.4, 0.2) : float3(0.7, 0.62, 0.46);
    spine *= 0.75 + 0.5 * h2;
    // A gold line on each spine, and a gap here and there.
    spine = lerp(spine, float3(0.8, 0.62, 0.3), RoomSoft(0.25 - abs(y - 3.6), 0.25) * step(0.4, h2));
    float book = RoomSoft(4.6 + 1.1 * h2 - y, 0.35) * RoomSoft(y - 0.3, 0.3) * step(0.06, RoomHash(float2(slot, row + seed + 30.0))) * step(-0.5, row);
    float3 shelf = float3(0.1, 0.06, 0.04);
    float upright = RoomSoft(0.7 - abs(p.x - 15.0 * floor(p.x / 15.0 + 0.5)), 0.5);
    float board = RoomSoft(0.45 - abs(y - 6.5), 0.35);
    float3 cc = lerp(shelf, spine, book);
    cc = lerp(cc, float3(0.36, 0.21, 0.12), max(max(upright, board), step(row, -0.5)));
    return lerp(c, cc * light, inCase);
}

// A brass reading lamp with a green glass shade, standing at the point given.
float3 RoomBankerLamp(float3 c, float2 p, float2 at)
{
    c = lerp(c, float3(0.6, 0.45, 0.2) * RoomLight(), RoomRect(p, at + float2(0.0, 2.0), float2(0.3, 2.2), 0.4));
    c = lerp(c, float3(0.15, 0.95, 0.4) * (0.35 + 0.8 * _Lamps), RoomRect(p, at + float2(0.0, 4.8), float2(2.6, 0.9), 0.6));
    return c + float3(1.0, 0.8, 0.45) * 0.5 * _Lamps * RoomDisc(p, at + float2(0.0, 1.5), 2.5, 4.0);
}

float3 RoomLibrary(float face, float2 p, float3 c)
{
    float b = BLUR;
    float f = ROOM_FLOOR;
    float3 light = RoomLight();
    float3 wood = float3(0.36, 0.21, 0.12);
    if (face < 0.5)
    {
        // Books on both sides of a tall arched window, with a window seat under it.
        c = RoomBooks(c, p, -58.0, -16.0, 0.0);
        c = RoomBooks(c, p, 16.0, 58.0, 5.0);
        float arch = max(RoomRect(p, float2(0.0, 12.0), float2(11.0, 14.0), 1.0), RoomDisc(p, float2(0.0, 26.0), 11.0, 1.0));
        float frame = max(RoomRect(p, float2(0.0, 12.0), float2(13.0, 15.5), 1.0), RoomDisc(p, float2(0.0, 26.0), 13.0, 1.0));
        c = lerp(c, wood * 1.3 * light, frame);
        c = lerp(c, RoomOutside(p, 6.0, b), arch);
        float lead = max(RoomSoft(0.3 - abs(p.x - 5.5 * floor(p.x / 5.5 + 0.5)), 0.4), RoomSoft(0.3 - abs(p.y - 6.0 * floor(p.y / 6.0 + 0.5)), 0.4));
        c = lerp(c, wood * light, lead * arch);
        c = lerp(c, wood * 1.15 * light, RoomRect(p, float2(0.0, f + 6.0), float2(14.0, 6.0), b));
        c = lerp(c, float3(0.5, 0.1, 0.12) * light, RoomRect(p, float2(0.0, f + 13.0), float2(13.0, 1.4), 0.8));
        c = RoomPumpkin(c, p, float2(7.0, f + 14.0));
        c = RoomWalker(c, p, 0.035, 0.7, 40.0, float3(0.3, 0.28, 0.36), step(0.2, _Busy));
    }
    else if (face < 1.5)
    {
        // More books, with a ladder on a brass rail.
        c = RoomBooks(c, p, -48.0, 48.0, 11.0);
        c = lerp(c, float3(0.8, 0.6, 0.28) * light, RoomRect(p, float2(0.0, 31.0), float2(48.0, 0.4), 0.4));
        float2 q = float2(p.x + 10.0 - (p.y - f) * 0.12, p.y);
        float rails = RoomSoft(0.45 - abs(abs(q.x) - 3.4), 0.4);
        float rungs = RoomSoft(0.35 - abs(p.y - 4.0 * floor(p.y / 4.0 + 0.5)), 0.4) * RoomSoft(3.4 - abs(q.x), 0.4);
        c = lerp(c, float3(0.62, 0.42, 0.24) * light, max(rails, rungs) * RoomSoft(32.0 - p.y, 0.6));
    }
    else if (face < 2.5)
    {
        // A reading desk with green lamps, a globe, and a portrait of the founding frog.
        c = lerp(c, wood * 0.75 * light, RoomSoft(0.5 - abs(p.x - 14.0 * floor(p.x / 14.0 + 0.5)), 0.6) * 0.8);
        c = RoomPicture(c, p, float2(0.0, 24.0), float2(8.0, 9.5), float3(0.78, 0.6, 0.28), float3(0.2, 0.14, 0.1), float3(0.32, 0.24, 0.16));
        float frog = max(RoomDisc(p, float2(0.0, 23.5), 4.0, 1.0), RoomRect(p, float2(0.0, 18.0), float2(4.5, 3.0), 1.4));
        frog = max(frog, max(RoomDisc(p, float2(-2.5, 27.0), 1.4, 0.6), RoomDisc(p, float2(2.5, 27.0), 1.4, 0.6)));
        c = lerp(c, float3(0.26, 0.46, 0.18) * light, frog);
        c = lerp(c, float3(0.9, 0.88, 0.8) * light, RoomTriangle(float2(p.x, -p.y), float2(0.0, -20.5), 1.8, 3.0, 0.5));
        c = lerp(c, wood * light, RoomRect(p, float2(0.0, f + 14.0), float2(30.0, 1.0), 0.8));
        c = lerp(c, wood * 0.8 * light, RoomRect(p, float2(-24.0, f + 6.5), float2(4.0, 6.5), 1.0) + RoomRect(p, float2(24.0, f + 6.5), float2(4.0, 6.5), 1.0));
        c = RoomBankerLamp(c, p, float2(-19.0, f + 15.0));
        c = RoomBankerLamp(c, p, float2(19.0, f + 15.0));
        c = lerp(c, float3(0.9, 0.86, 0.72) * light, RoomRect(p, float2(-6.0, f + 15.8), float2(4.0, 0.8), 0.5));
        float2 g = p - float2(41.0, f + 15.0);
        float land = step(0.2, sin(g.x * 0.7 + g.y * 0.35 + _RoomTime * 0.1) * sin(g.y * 0.6 + 1.5 * sin(g.x * 0.5 + 1.0)));
        c = lerp(c, float3(0.6, 0.45, 0.2) * light, max(RoomRect(p, float2(41.0, f + 5.0), float2(0.6, 5.0), 0.6), RoomSoft(0.35 - abs(length(g) - 6.6), 0.4)));
        c = lerp(c, lerp(float3(0.2, 0.42, 0.55), float3(0.66, 0.58, 0.32), land) * light, RoomDisc(p, float2(41.0, f + 15.0), 5.8, 0.7));
        c = RoomTree(c, p, -42.0);
    }
    else
    {
        c = RoomBooks(c, p, -58.0, -26.0, 17.0);
        c = RoomBooks(c, p, 4.0, 58.0, 23.0);
        c = RoomDoor(c, p, -11.0, 8.0, wood * 1.3, float3(1.0, 0.8, 0.55) * (0.25 + 0.7 * _Lamps));
    }
    return c;
}

// The open sea with no beach in front: the water below the horizon is squeezed up towards it.
float3 RoomOpenSea(float2 p, float horizon, float b)
{
    float y = p.y < horizon ? horizon - 2.4 * (1.0 - exp((p.y - horizon) / 4.0)) : p.y;
    return RoomSeaView(float2(p.x, y), horizon, b);
}

float3 RoomShipCabin(float face, float2 p, float3 c)
{
    float b = BLUR;
    float f = ROOM_FLOOR;
    float3 light = RoomLight();
    float t = _RoomTime;
    float3 brass = float3(0.82, 0.62, 0.28);
    // Curved planks, and heavy ribs standing against them.
    c *= 0.82 + 0.18 * step(0.1, fract((p.y + 0.004 * p.x * p.x) / 4.5));
    c = lerp(c, float3(0.3, 0.19, 0.11) * light, RoomSoft(1.4 - abs(p.x - 26.0 * floor(p.x / 26.0) - 13.0), 1.0));
    if (face < 0.5)
    {
        // The stern windows: five leaning panes over a sea that rises and falls.
        float roll = sin(t * 0.45) * 1.6 + p.x * 0.03 * sin(t * 0.32);
        float all = RoomRect(p, float2(0.0, 18.0), float2(42.0, 12.5), 1.0);
        c = lerp(c, float3(0.33, 0.2, 0.11) * light, RoomRect(p, float2(0.0, 18.0), float2(44.5, 15.0), 1.2));
        float3 view = RoomOpenSea(float2(p.x, p.y - roll), 14.0, b);
        c = lerp(c, view, all);
        float post = RoomSoft(1.1 - abs(p.x - 17.0 * floor(p.x / 17.0) - 8.5), 0.7);
        float2 dia = float2(p.x + p.y, p.x - p.y) / 4.2;
        float lattice = max(RoomSoft(0.06 - abs(fract(dia.x) - 0.5), 0.05), RoomSoft(0.06 - abs(fract(dia.y) - 0.5), 0.05));
        c = lerp(c, float3(0.2, 0.17, 0.13) * light, lattice * all * 0.6);
        c = lerp(c, float3(0.36, 0.22, 0.12) * light, post * all);
        c = lerp(c, brass * light, RoomRect(p, float2(0.0, 33.8), float2(44.0, 0.5), 0.5) + RoomRect(p, float2(0.0, 2.2), float2(44.0, 0.5), 0.5));
        // The captain's bench under them, with red cushions.
        c = lerp(c, float3(0.34, 0.21, 0.12) * light, RoomRect(p, float2(0.0, f + 5.5), float2(40.0, 5.5), b));
        float cushion = fract(p.x / 13.0 + 0.5);
        c = lerp(c, float3(0.58, 0.12, 0.1) * light * (0.7 + 0.5 * sin(3.1416 * cushion)), RoomRect(p, float2(0.0, f + 12.2), float2(39.0, 1.6), 0.8));
        c = RoomPumpkin(c, p, float2(-20.0, f + 13.5));
        c = RoomWalker(c, p, 0.045, 2.0, 30.0, float3(0.16, 0.2, 0.36), step(0.2, _Busy));
    }
    else if (face < 1.5)
    {
        // An old chart: land, a dotted course and a red cross, with a compass rose.
        c = lerp(c, float3(0.32, 0.2, 0.11) * light, RoomRect(p, float2(-8.0, 19.0), float2(23.0, 13.0), 1.0));
        float2 q = p - float2(-8.0, 19.0);
        float3 chart = float3(0.86, 0.75, 0.52);
        float land = RoomSoft(sin(q.x * 0.33 + 1.0) * sin(q.y * 0.42) + 0.25 * sin(q.x * 0.9 + q.y * 0.7) - 0.35, 0.1);
        chart = lerp(chart, float3(0.62, 0.56, 0.32), land);
        float course = RoomSoft(0.4 - abs(q.y - 4.0 * sin(q.x * 0.22 + 0.4)), 0.3) * step(0.45, fract(q.x / 1.8)) * step(abs(q.x), 14.0);
        chart = lerp(chart, float3(0.4, 0.2, 0.12), course);
        float2 k = q - float2(15.0, 4.0 * sin(3.7));
        float cross_ = max(RoomSoft(0.45 - abs(k.x - k.y) * 0.7, 0.3), RoomSoft(0.45 - abs(k.x + k.y) * 0.7, 0.3)) * step(length(k), 2.6);
        chart = lerp(chart, float3(0.8, 0.1, 0.08), cross_);
        float2 r = q - float2(-15.0, -6.0);
        float rose = max(RoomSoft(1.0 - abs(r.x) * 1.8 - abs(r.y) * 0.3, 0.3), RoomSoft(1.0 - abs(r.y) * 1.8 - abs(r.x) * 0.3, 0.3));
        chart = lerp(chart, float3(0.25, 0.2, 0.3), rose);
        c = lerp(c, chart * light, RoomRect(p, float2(-8.0, 19.0), float2(21.5, 11.5), 0.8));
        // The ship's wheel.
        float2 w = p - float2(34.0, 16.0);
        float turn = 0.25 * sin(t * 0.3);
        w = float2(w.x * cos(turn) - w.y * sin(turn), w.x * sin(turn) + w.y * cos(turn));
        float rim = RoomSoft(0.9 - abs(length(w) - 7.5), 0.5);
        float spokes = max(max(RoomSoft(0.45 - abs(w.x), 0.35), RoomSoft(0.45 - abs(w.y), 0.35)), max(RoomSoft(0.45 - abs(w.x - w.y) * 0.707, 0.35), RoomSoft(0.45 - abs(w.x + w.y) * 0.707, 0.35))) * step(length(w), 10.5);
        c = lerp(c, float3(0.6, 0.38, 0.2) * light, max(rim, spokes));
        c = lerp(c, brass * light, RoomDisc(w, float2(0.0, 0.0), 1.5, 0.5));
    }
    else if (face < 2.5)
    {
        // A hammock swinging between two ribs, a round porthole, and a sea chest.
        float2 pc = float2(-26.0, 20.0);
        c = lerp(c, brass * light, RoomDisc(p, pc, 8.5, 0.8));
        c = lerp(c, RoomOpenSea(float2(p.x + 40.0, p.y - sin(t * 0.45) * 1.6), 19.0, b), RoomDisc(p, pc, 6.8, 0.6));
        float x = (p.x - 16.0) / 24.0;
        float sway = sin(t * 0.6) * 0.8;
        float sag = 9.0 + sway - 11.0 * (1.0 - x * x);
        float net = RoomSoft(1.6 + 1.6 * (1.0 - x * x) - abs(p.y - sag), 0.8) * step(abs(x), 0.86);
        float rope = RoomSoft(0.35 - abs(p.y - sag), 0.4) * step(abs(x), 1.0);
        c = lerp(c, float3(0.5, 0.42, 0.3) * light, rope);
        c = lerp(c, lerp(float3(0.8, 0.72, 0.55), float3(0.3, 0.4, 0.55), step(0.5, fract(p.x / 5.0))) * light, net);
        c = lerp(c, float3(0.4, 0.24, 0.13) * light, RoomRect(p, float2(-26.0, f + 5.0), float2(9.0, 5.0), 1.0));
        c = lerp(c, brass * light, (RoomRect(p, float2(-26.0, f + 7.0), float2(9.2, 0.4), 0.4) + RoomRect(p, float2(-26.0, f + 6.5), float2(1.1, 1.5), 0.4)));
        c = RoomTree(c, p, -44.0);
    }
    else
    {
        // The cabin door and two brass lanterns that swing as the ship rolls.
        c = RoomDoor(c, p, -16.0, 7.5, float3(0.3, 0.18, 0.1), float3(0.42, 0.27, 0.16) * light);
        c = lerp(c, brass * light, RoomDisc(p, float2(-11.0, f + 19.0), 0.9, 0.4));
        c = lerp(c, RoomOpenSea(float2(p.x + 30.0, p.y - sin(t * 0.45) * 1.6), 14.0, b), RoomDisc(p, float2(-16.0, f + 32.0), 3.2, 0.7));
        for (float k = 0.0; k < 2.0; k += 1.0)
        {
            float2 at = float2(8.0 + k * 26.0 + sin(t * 0.45) * 1.5, 24.0);
            c = lerp(c, brass * 0.7 * light, max(RoomRect(p, at + float2(0.0, 3.2), float2(1.8, 0.6), 0.5), RoomRect(p, at + float2(0.0, -3.0), float2(1.8, 0.6), 0.5)));
            c += float3(1.8, 1.1, 0.4) * (0.35 + _Lamps) * RoomRect(p, at, float2(1.2, 2.2), 0.7) * (0.9 + 0.1 * sin(t * 8.0 + k * 3.0));
            c += float3(1.0, 0.6, 0.25) * 0.3 * _Lamps * RoomDisc(p, at, 6.0, 8.0);
        }
    }
    return c;
}

float3 RoomConcertHall(float face, float2 p, float3 c)
{
    float b = BLUR;
    float f = ROOM_FLOOR;
    float3 light = RoomLight();
    float t = _RoomTime;
    float3 gold = float3(0.85, 0.64, 0.28);
    if (face < 0.5)
    {
        // The stage: a dark back wall with organ pipes, a red curtain drawn to the sides, a pianist in the spotlight.
        c = float3(0.1, 0.06, 0.07) * light;
        float pipe = floor(p.x / 2.6);
        float px = (pipe + 0.5) * 2.6;
        float tall = 22.0 + 9.0 * abs(cos(px * 0.13));
        float shine = 0.55 + 0.45 * cos((p.x - px) * 1.6);
        c = lerp(c, gold * 0.75 * shine * light, RoomRect(p, float2(px, f + 12.0 + tall * 0.5), float2(1.0, tall * 0.5), 0.4) * step(abs(px), 26.0));
        c += float3(1.0, 0.9, 0.7) * 0.32 * RoomTriangle(p, float2(-2.0, f + 6.0), 17.0, 58.0, 4.0);
        // The grand piano with its lid up, and the player at the keys.
        float3 black = float3(0.02, 0.02, 0.025);
        c = lerp(c, black, RoomRect(p, float2(2.0, f + 16.0), float2(10.0, 2.0), 0.7));
        float lid = RoomSoft(0.6 - abs((p.y - f - 18.0) - (12.5 - p.x) * 0.55), 0.6) * step(-7.0, p.x) * step(p.x, 12.5);
        c = lerp(c, black, lid);
        c = lerp(c, black, RoomRect(p, float2(-6.0, f + 11.0), float2(0.6, 4.5), 0.5) + RoomRect(p, float2(10.0, f + 11.0), float2(0.6, 4.5), 0.5));
        c = lerp(c, float3(0.95, 0.93, 0.85) * light, RoomRect(p, float2(-8.0, f + 16.6), float2(1.6, 0.4), 0.4));
        float sway = sin(t * 0.9) * 0.6;
        float player = max(RoomDisc(p, float2(-13.0 + sway, f + 25.0), 2.1, 0.8), RoomRect(p, float2(-13.5 + sway * 0.5, f + 17.5), float2(2.3, 5.0), 1.0));
        player = max(player, RoomRect(p, float2(-10.0, f + 18.0 + 0.5 * sin(t * 5.0)), float2(2.8, 0.6), 0.6));
        player = max(player, RoomRect(p, float2(-13.5, f + 9.5), float2(2.6, 3.0), 0.8));
        c = lerp(c, float3(0.08, 0.08, 0.12) * light, player * step(0.25, _Busy));
        // The front of the stage with footlights, then the curtain and its gold fringe.
        c = lerp(c, float3(0.42, 0.25, 0.13) * light, RoomRect(p, float2(0.0, f + 3.0), float2(60.0, 3.2), 0.8));
        float lamp = 6.0 * floor(p.x / 6.0) + 3.0;
        c += float3(1.5, 1.1, 0.6) * RoomDisc(p, float2(lamp, f + 6.6), 0.6, 0.8) * step(abs(lamp), 28.0);
        float fold = 0.55 + 0.45 * sin(p.x * 1.1 + 0.5 * sin(p.y * 0.12));
        float open = 24.0 + 5.0 * (1.0 + cos(clamp((p.y - 6.0) / 22.0, -1.0, 1.0) * 3.1416));
        float curtain = max(RoomSoft(abs(p.x) - open, 1.0), RoomSoft(p.y - 33.0 - 2.5 * abs(sin(p.x * 0.16)), 0.8)) * RoomSoft(p.y - f - 5.0, 0.6);
        c = lerp(c, float3(0.6, 0.05, 0.07) * fold * light, curtain);
        c = lerp(c, gold * light, RoomSoft(0.6 - abs(p.y - 33.0 - 2.5 * abs(sin(p.x * 0.16))), 0.4) * step(abs(p.x), 34.0));
    }
    else if (face < 2.5)
    {
        // Two tiers of gilded boxes with people in them.
        for (float tier = 0.0; tier < 2.0; tier += 1.0)
        {
            float base = f + 13.0 + tier * 19.0;
            float cell = floor(p.x / 17.0);
            float x = (cell + 0.5) * 17.0;
            float2 at = float2(x, base + 6.0);
            float hole = max(RoomRect(p, at, float2(6.2, 5.0), 0.8), RoomDisc(p, at + float2(0.0, 4.0), 6.2, 0.8));
            c = lerp(c, gold * 0.85 * light, max(RoomRect(p, at, float2(7.2, 5.5), 0.8), RoomDisc(p, at + float2(0.0, 4.0), 7.3, 0.8)));
            c = lerp(c, float3(0.12, 0.03, 0.04) + float3(0.5, 0.3, 0.15) * 0.35 * _Lamps, hole);
            for (float k = -1.0; k < 2.0; k += 2.0)
            {
                float h = RoomHash(float2(cell * 2.0 + k, tier + face * 5.0));
                float2 seat = float2(x + k * 2.8, base + 3.5 + h);
                float who = max(RoomDisc(p, seat + float2(0.0, 2.6), 1.2, 0.6), RoomRect(p, seat, float2(1.8, 1.8), 0.8)) * hole * step(h, _Busy);
                c = lerp(c, float3(0.25 + 0.4 * h, 0.22, 0.45 - 0.3 * h) * light, who);
            }
            c = lerp(c, float3(0.93, 0.88, 0.76) * light, RoomRect(p, float2(p.x, base), float2(1.0, 2.2), 0.7));
            float2 swag = float2(p.x - 5.6667 * floor(p.x / 5.6667) - 2.8333, p.y - base);
            c = lerp(c, gold * light, max(RoomSoft(0.35 - abs(swag.y - 0.9 + 0.35 * (4.0 - swag.x * swag.x) * 0.5), 0.35), RoomSoft(0.3 - abs(swag.y - 1.9), 0.3)));
            // A little gold lamp between each pair of boxes.
            c += float3(1.6, 1.1, 0.5) * (0.4 + _Lamps) * RoomDisc(p, float2(17.0 * floor(p.x / 17.0 + 0.5), base + 9.0), 0.6, 0.9);
        }
        if (face > 1.5) c = RoomTree(c, p, 44.0);
    }
    else
    {
        // Rows of red seats climbing to the back, with heads here and there, and the lit exit doors.
        c = RoomDoor(c, p, 0.0, 9.0, gold * 0.8, float3(1.0, 0.8, 0.5) * (0.3 + 0.8 * _Lamps));
        for (float r = 3.0; r > -1.0; r -= 1.0)
        {
            float y = f + 5.0 + r * 5.5;
            float seat = floor(p.x / 5.0 + 0.5 * r);
            float x = (seat + 0.5 - 0.5 * r) * 5.0;
            float aisle = step(7.0, abs(x));
            float h = RoomHash(float2(seat, r));
            c = lerp(c, float3(0.2 + 0.5 * h, 0.25, 0.5 - 0.3 * h) * light * 0.8, RoomDisc(p, float2(x, y + 5.0), 1.4, 0.7) * step(h, _Busy * 0.7) * aisle);
            c = lerp(c, float3(0.55, 0.07, 0.09) * light * (0.9 - 0.1 * r), max(RoomRect(p, float2(x, y), float2(2.1, 3.0), 0.6), RoomDisc(p, float2(x, y + 2.4), 2.1, 0.6)) * aisle);
        }
        c = RoomPumpkin(c, p, float2(0.0, f));
    }
    return c;
}

// The neon frog: a glowing outline of a face, wide smile and all, with radius about 6.
float3 RoomNeonFrog(float2 p, float2 at)
{
    float2 q = p - at;
    float t = _RoomTime;
    float face = RoomSoft(0.35 - abs(length(q * float2(0.75, 1.1)) - 5.0), 0.45);
    face = max(face, RoomSoft(0.35 - abs(length(q - float2(-3.6, 5.0)) - 2.0), 0.45));
    face = max(face, RoomSoft(0.35 - abs(length(q - float2(3.6, 5.0)) - 2.0), 0.45));
    float smile = RoomSoft(0.35 - abs(length(q - float2(0.0, 1.6)) - 3.6), 0.45) * step(q.y, 0.2);
    float eyes = max(RoomDisc(q, float2(-3.6, 5.0), 0.6, 0.5), RoomDisc(q, float2(3.6, 5.0), 0.6, 0.5));
    float flick = 0.88 + 0.12 * step(0.06, fract(t * 0.23 + 0.05 * sin(t * 9.0)));
    return (float3(0.3, 2.4, 0.7) * face + float3(2.6, 0.5, 1.2) * smile + float3(2.4, 2.0, 0.6) * eyes + float3(0.1, 0.5, 0.2) * RoomDisc(q, float2(0.0, 1.0), 6.0, 7.0) * 0.6) * flick;
}

float3 RoomDiner(float face, float2 p, float3 c)
{
    float b = BLUR;
    float f = ROOM_FLOOR;
    float3 light = RoomLight();
    float t = _RoomTime;
    float3 red = float3(0.75, 0.08, 0.1);
    float3 chrome = float3(0.82, 0.85, 0.88);
    // A checkered strip at the height of a chair back, between chrome lines, and cream panels below.
    c = lerp(c, float3(0.92, 0.89, 0.8) * light, RoomSoft(1.0 - p.y, 0.6));
    float2 sq = floor(p / 1.8);
    float check = sq.x + sq.y - 2.0 * floor((sq.x + sq.y) / 2.0);
    c = lerp(c, lerp(float3(0.06, 0.06, 0.07), float3(0.92, 0.9, 0.85), check) * light, RoomRect(p, float2(p.x, 1.8), float2(1.0, 1.8), 0.4));
    if (face < 0.5)
    {
        // The counter with its row of stools, the kitchen hatch, menu boards and the neon frog above.
        c = lerp(c, chrome * 0.8 * light, RoomRect(p, float2(0.0, 13.0), float2(20.0, 6.5), 0.8));
        c = lerp(c, float3(1.1, 0.9, 0.6) * (0.4 + 0.6 * _Lamps), RoomRect(p, float2(0.0, 13.0), float2(18.8, 5.4), 0.8));
        float cook = RoomPerson(p, 6.0 * sin(t * 0.25), f - 4.0, 36.0, 0.0, b) * RoomRect(p, float2(0.0, 13.0), float2(18.5, 5.2), 0.8);
        c = lerp(c, float3(0.93, 0.93, 0.92) * light, cook * step(0.2, _Busy));
        for (float s = -1.0; s < 2.0; s += 2.0)
        {
            c = lerp(c, chrome * light, RoomRect(p, float2(s * 36.0, 18.0), float2(11.0, 9.0), 0.8));
            float3 board = float3(0.08, 0.1, 0.1);
            float row = floor(p.y / 2.6);
            float words = RoomSoft(0.55 - abs(p.y - row * 2.6 - 1.3), 0.3) * step(0.25, fract(p.x * 0.45 + RoomHash(float2(row, s)) * 3.0));
            board = lerp(board, float3(0.95, 0.85, 0.5), words * RoomRect(p, float2(s * 36.0, 17.0), float2(8.5, 6.0), 0.4));
            c = lerp(c, board * (0.4 + 0.6 * light), RoomRect(p, float2(s * 36.0, 18.0), float2(10.0, 8.0), 0.6));
        }
        c += RoomNeonFrog(p, float2(0.0, 29.0));
        c = lerp(c, red * light, RoomRect(p, float2(0.0, f + 8.0), float2(50.0, 8.0), 0.9));
        c = lerp(c, red * 0.6 * light, RoomSoft(0.35 - abs(p.x - 5.0 * floor(p.x / 5.0 + 0.5)), 0.4) * RoomRect(p, float2(0.0, f + 8.0), float2(49.0, 7.0), 0.6));
        c = lerp(c, chrome * light, RoomRect(p, float2(0.0, f + 16.5), float2(51.0, 0.9), 0.5));
        float stool = 10.0 * floor(p.x / 10.0) + 5.0;
        float on = step(abs(stool), 46.0);
        c = lerp(c, chrome * light, RoomRect(p, float2(stool, f + 4.5), float2(0.6, 4.5), 0.5) * on);
        c = lerp(c, chrome * 0.9 * light, RoomRect(p, float2(stool, f + 0.7), float2(2.4, 0.6), 0.5) * on);
        c = lerp(c, float3(0.92, 0.88, 0.78) * light, RoomRect(p, float2(stool, f + 10.0), float2(3.0, 1.0), 0.6) * on);
        c = RoomPumpkin(c, p, float2(-30.0, f + 17.4));
        c = RoomWalker(c, p, 0.05, 1.5, 36.0, float3(0.9, 0.55, 0.62), step(0.4, _Busy));
    }
    else if (face < 1.5)
    {
        // Booths by the windows: red padded backs, a table between each pair, and a lamp over it.
        c = RoomWindow(c, p, float2(-26.0, 17.0), float2(14.0, 11.0), 6.0, b);
        c = RoomWindow(c, p, float2(14.0, 17.0), float2(14.0, 11.0), 6.0, b);
        float booth = 26.0 * floor(p.x / 26.0) + 13.0;
        float x = p.x - booth;
        c = lerp(c, chrome * 0.9 * light, RoomRect(float2(x, p.y), float2(0.0, f + 5.5), float2(0.7, 5.5), 0.5));
        c = lerp(c, float3(0.94, 0.92, 0.86) * light, RoomRect(float2(x, p.y), float2(0.0, f + 11.5), float2(6.0, 0.7), 0.5));
        float back = RoomRect(float2(abs(x), p.y), float2(11.0, f + 10.0), float2(2.0, 10.0), 0.8);
        float pad = 0.8 + 0.25 * sin(p.y * 1.4);
        c = lerp(c, red * pad * light, max(back, RoomRect(float2(abs(x), p.y), float2(8.0, f + 6.0), float2(4.0, 1.5), 0.8)));
        c = lerp(c, chrome * light, RoomRect(float2(abs(x), p.y), float2(11.0, f + 20.4), float2(2.2, 0.5), 0.4));
        c = lerp(c, red * light, RoomTriangle(float2(x, p.y), float2(0.0, 26.0), 3.4, 4.0, 0.6));
        c += float3(1.8, 1.4, 0.8) * (0.3 + _Lamps) * RoomRect(float2(x, p.y), float2(0.0, 25.6), float2(1.6, 0.5), 0.6);
    }
    else if (face < 2.5)
    {
        // The jukebox, gold records on the wall, and a pie cabinet.
        float2 q = p - float2(-14.0, f + 14.0);
        float shape = max(RoomRect(q, float2(0.0, -4.0), float2(8.5, 10.0), 0.8), RoomDisc(q, float2(0.0, 6.0), 8.5, 0.8));
        c = lerp(c, float3(0.4, 0.2, 0.1) * light, shape);
        float r = q.y > 6.0 ? length(q - float2(0.0, 6.0)) : abs(q.x);
        float3 tube = 0.5 + 0.5 * sin(float3(0.0, 2.1, 4.2) + r * 1.5 - t * 1.2 + q.y * 0.1);
        c = lerp(c, tube * float3(1.8, 1.1, 1.5) * (0.5 + 0.5 * _Lamps), RoomSoft(1.6 - abs(r - 6.3), 0.6) * shape * step(-12.0, q.y));
        c = lerp(c, float3(1.3, 1.0, 0.55) * (0.5 + 0.5 * _Lamps), RoomRect(q, float2(0.0, 5.0), float2(4.0, 3.0), 0.6));
        c = lerp(c, float3(0.05, 0.05, 0.06), RoomDisc(q, float2(0.0, 4.5), 2.4, 0.5));
        c = lerp(c, red, RoomDisc(q, float2(0.0, 4.5), 0.8, 0.4));
        c = lerp(c, chrome * light, RoomSoft(0.3 - abs(fract(q.x / 1.6) - 0.5), 0.2) * RoomRect(q, float2(0.0, -6.0), float2(4.2, 4.5), 0.5));
        c += float3(0.8, 0.4, 0.5) * 0.25 * _Lamps * RoomDisc(p, float2(-14.0, f + 14.0), 14.0, 9.0);
        for (float k = 0.0; k < 3.0; k += 1.0)
        {
            float2 at = float2(8.0 + k * 13.0, 22.0 + 3.0 * sin(k * 2.5));
            c = lerp(c, float3(0.9, 0.68, 0.25) * light * (0.8 + 0.2 * sin(length(p - at) * 5.0)), RoomDisc(p, at, 4.6, 0.6));
            c = lerp(c, k < 0.5 ? red : k < 1.5 ? float3(0.15, 0.4, 0.6) : float3(0.2, 0.55, 0.3), RoomDisc(p, at, 1.6, 0.5));
        }
        c = lerp(c, chrome * light, RoomRect(p, float2(22.0, f + 9.0), float2(13.0, 9.0), 0.8));
        c = lerp(c, float3(1.0, 0.92, 0.75) * (0.4 + 0.5 * _Lamps), RoomRect(p, float2(22.0, f + 9.0), float2(12.0, 8.0), 0.6));
        float shelf = 5.4 * floor((p.y - f - 1.0) / 5.4) + f + 1.0;
        float pie = 6.0 * floor(p.x / 6.0) + 3.0;
        float3 fill = RoomHash(float2(pie, shelf)) < 0.5 ? float3(0.7, 0.2, 0.2) : float3(0.85, 0.6, 0.25);
        c = lerp(c, fill * light, RoomRect(p, float2(pie, shelf + 1.6), float2(2.2, 0.9), 0.5) * RoomRect(p, float2(22.0, f + 9.0), float2(11.5, 7.6), 0.5));
        c = lerp(c, chrome * light, RoomRect(p, float2(22.0, shelf + 0.2), float2(12.0, 0.3), 0.3) * RoomRect(p, float2(22.0, f + 9.0), float2(12.0, 8.0), 0.5));
        c = RoomTree(c, p, 46.0);
    }
    else
    {
        // The glass front door onto the street, and a red neon OPEN sign in the window.
        c = RoomWindow(c, p, float2(20.0, 16.0), float2(24.0, 12.0), 4.0, b);
        c = lerp(c, chrome * light, RoomRect(p, float2(-26.0, f + 20.5), float2(10.0, 21.0), 1.0));
        c = lerp(c, RoomOutside(p, 4.0, b), RoomRect(p, float2(-26.0, f + 20.0), float2(8.4, 18.5), 1.0));
        c = lerp(c, chrome * light, RoomRect(p, float2(-26.0, f + 17.0), float2(8.4, 0.7), 0.5));
        float open = step(0.3, _Busy);
        float2 q = p - float2(20.0, 20.0);
        float ring = RoomSoft(0.4 - abs(length(q * float2(0.5, 1.0)) - 4.2), 0.4);
        float letters = step(0.35, fract(q.x / 2.6)) * RoomRect(q, float2(0.0, 0.0), float2(5.2, 1.3), 0.4);
        c += (float3(0.4, 1.0, 2.2) * ring + float3(2.4, 0.35, 0.3) * letters) * (0.12 + 0.88 * open);
    }
    return c;
}

// Space: stars, and the Earth turning slowly below the window.
float3 RoomSpaceView(float2 p, float2 earth, float r)
{
    float2 cell = floor(p / 2.2);
    float2 at = (cell + 0.2 + 0.6 * float2(RoomHash(cell), RoomHash(cell + 31.0))) * 2.2;
    float star = RoomDisc(p, at, 0.12, 0.3) * step(0.72, RoomHash(cell + 7.0));
    float3 c = float3(0.004, 0.006, 0.015) + float3(1.6, 1.6, 1.8) * star * (0.7 + 0.3 * sin(_RoomTime * 1.5 + RoomHash(cell) * 40.0));
    // A faint band of the Milky Way.
    c += float3(0.05, 0.045, 0.08) * RoomSoft(5.0 - abs(p.y - 24.0 - p.x * 0.35), 6.0);
    float2 q = (p - earth) / r;
    float d = length(q);
    float ball = RoomSoft((1.0 - d) * r, 0.5);
    float bend = sqrt(max(0.0, 1.0 - d * d));
    float2 s = q / (0.35 + 0.65 * bend) * 3.0 + float2(_RoomTime * 0.012, 0.0);
    float land = sin(s.x * 1.7 + 0.6) * sin(s.y * 1.9 + 0.4 * sin(s.x * 2.3)) + 0.4 * sin(s.x * 4.1 + s.y * 3.0);
    float3 ground = lerp(float3(0.03, 0.16, 0.42), lerp(float3(0.12, 0.34, 0.1), float3(0.5, 0.4, 0.2), RoomSoft(land - 0.75, 0.2)), RoomSoft(land - 0.3, 0.06));
    float cloud = sin(s.x * 3.0 + 2.0 * sin(s.y * 2.0) + _RoomTime * 0.01) * sin(s.y * 5.0 + sin(s.x * 1.5));
    ground = lerp(ground, float3(0.95, 0.97, 1.0), RoomSoft(cloud - 0.45, 0.2) * 0.85);
    float sun = clamp(dot(float3(q, bend), float3(0.5, 0.62, 0.6)), 0.0, 1.0);
    c = lerp(c, ground * (0.03 + 1.3 * sun), ball);
    // The thin blue air round its edge.
    return c + float3(0.2, 0.5, 1.1) * exp(-abs(d - 1.0) * r * 0.7) * (0.15 + 0.85 * clamp(dot(q, float2(0.6, 0.75)) + 0.4, 0.0, 1.0));
}

float3 RoomSpaceStation(float face, float2 p, float3 c)
{
    float f = ROOM_FLOOR;
    // The station keeps its own lights on, whatever the hour.
    float3 light = max(RoomLight(), float3(0.62, 0.68, 0.78));
    float t = _RoomTime;
    // White wall panels with dark seams and a blue light strip near the floor.
    float2 pan = float2(p.x / 15.0, (p.y - f) / 15.5);
    float2 e = abs(fract(pan) - 0.5);
    c = _Wall.rgb * light * (0.84 + 0.12 * RoomHash(floor(pan) + face * 3.0));
    c *= 1.0 - 0.55 * max(RoomSoft(e.x - 0.485, 0.012), RoomSoft(e.y - 0.485, 0.012));
    c = lerp(c, float3(0.25, 0.8, 1.7), RoomRect(p, float2(p.x, f + 2.6), float2(1.0, 0.4), 0.4));
    float3 dark = float3(0.07, 0.08, 0.1);
    if (face < 0.5)
    {
        // The great window on the Earth, in a thick bolted frame.
        float2 q = p - float2(0.0, 15.0);
        float outer = RoomSoft(1.0 - pow(abs(q.x) / 44.0, 4.0) - pow(abs(q.y) / 19.0, 4.0), 0.06);
        float inner = RoomSoft(1.0 - pow(abs(q.x) / 41.0, 4.0) - pow(abs(q.y) / 16.0, 4.0), 0.06);
        c = lerp(c, float3(0.42, 0.45, 0.5) * light, outer);
        c = lerp(c, RoomSpaceView(p, float2(16.0, -9.0), 31.0), inner);
        c = lerp(c, float3(0.42, 0.45, 0.5) * light, RoomSoft(0.9 - abs(abs(p.x) - 21.0), 0.6) * inner);
        // Someone drifting past, upside down now and then: there is no floor up here.
        float x = 34.0 * sin(t * 0.05);
        float2 w = p - float2(x, 12.0 + 3.0 * sin(t * 0.21));
        float turn = t * 0.12;
        w = float2(w.x * cos(turn) - w.y * sin(turn), w.x * sin(turn) + w.y * cos(turn));
        float body = max(RoomDisc(w, float2(0.0, 7.0), 2.8, 0.7), RoomRect(w, float2(0.0, 1.0), float2(3.0, 4.2), 1.0));
        body = max(body, max(RoomRect(w, float2(-1.6, -6.0), float2(1.1, 4.0), 0.8), RoomRect(w, float2(1.6, -6.0), float2(1.1, 4.0), 0.8)));
        body = max(body, RoomRect(w, float2(0.0, 2.8), float2(6.5, 1.0), 0.8));
        c = lerp(c, float3(0.88, 0.88, 0.86) * light, body * step(0.2, _Busy));
        c = lerp(c, float3(0.7, 0.45, 0.12), RoomDisc(w, float2(0.4, 7.1), 1.9, 0.6) * step(0.2, _Busy));
    }
    else if (face < 1.5)
    {
        // Mission control: screens with graphs, and rows of blinking lights.
        for (float k = 0.0; k < 3.0; k += 1.0)
        {
            float2 at = float2(-28.0 + k * 28.0, 17.0);
            float2 q = p - at;
            float3 glow = k < 0.5 ? float3(0.2, 1.1, 0.6) : k < 1.5 ? float3(0.3, 0.8, 1.5) : float3(1.3, 0.8, 0.25);
            c = lerp(c, dark, RoomRect(q, float2(0.0, 0.0), float2(12.0, 8.5), 0.7));
            float trace = RoomSoft(0.35 - abs(q.y - (2.0 + k) * sin(q.x * (0.5 + 0.2 * k) - t * 1.3) * cos(q.x * 0.17)), 0.35);
            float grid_ = max(step(0.93, fract(q.x / 3.0)), step(0.93, fract(q.y / 3.0))) * 0.12;
            c = lerp(c, dark + glow * (trace + grid_ + 0.05), RoomRect(q, float2(0.0, 0.0), float2(10.8, 7.3), 0.5));
        }
        c = lerp(c, float3(0.3, 0.33, 0.38) * light, RoomRect(p, float2(0.0, f + 11.0), float2(42.0, 5.5), 0.8));
        float2 cell = floor(p / 2.4);
        float lit = step(0.45, RoomHash(cell + floor(t * 0.7 + RoomHash(cell) * 5.0) * 0.37));
        float hue = RoomHash(cell + 19.0);
        float3 lamp = hue < 0.4 ? float3(0.2, 1.5, 0.5) : hue < 0.7 ? float3(1.6, 0.9, 0.2) : hue < 0.85 ? float3(1.6, 0.25, 0.2) : float3(0.4, 0.8, 1.7);
        c = lerp(c, lamp * (0.12 + 0.88 * lit), RoomDisc(p, (cell + 0.5) * 2.4, 0.55, 0.4) * RoomRect(p, float2(0.0, f + 11.0), float2(40.0, 4.2), 0.3));
    }
    else if (face < 2.5)
    {
        // The garden rack: lettuces and tadpole jars under purple grow lights.
        c = lerp(c, dark, RoomRect(p, float2(-6.0, 9.0), float2(30.0, 21.0), 0.8));
        for (float r = 0.0; r < 3.0; r += 1.0)
        {
            float base = -9.0 + r * 13.0;
            float inRow = RoomRect(p, float2(-6.0, base + 5.0), float2(28.5, 5.6), 0.5);
            c = lerp(c, float3(0.5, 0.18, 0.75) * (0.25 + 0.5 * RoomSoft(p.y - base - 4.0, 6.0)), inRow);
            c = lerp(c, float3(1.6, 0.8, 2.0), RoomRect(p, float2(-6.0, base + 10.2), float2(27.0, 0.35), 0.4));
            float slot = 7.0 * floor(p.x / 7.0) + 3.5;
            float h = RoomHash(float2(slot, r));
            float green = max(RoomDisc(p, float2(slot, base + 2.6), 2.2 + h, 0.8), RoomLeaves(p, float2(slot, base + 1.0), 5.5 + 2.0 * h, 0.42, slot + r));
            float3 plant = lerp(float3(0.2, 0.55, 0.22), float3(0.45, 0.22, 0.5), step(0.75, h));
            float jar = RoomRect(p, float2(slot, base + 3.0), float2(2.2, 3.0), 0.5);
            float2 tad = float2(slot + 1.1 * sin(t * 0.9 + h * 20.0), base + 3.0 + 1.3 * sin(t * 0.6 + h * 9.0));
            float3 water = lerp(float3(0.3, 0.75, 1.0), float3(0.04, 0.05, 0.05), max(RoomDisc(p, tad, 0.7, 0.35), RoomRect(p, tad - float2(1.1, 0.0), float2(0.8, 0.12), 0.25)));
            c = lerp(c, h < 0.3 ? water : plant, (h < 0.3 ? jar : green) * inRow);
        }
        c = RoomTree(c, p, 42.0);
    }
    else
    {
        // The airlock: a round hatch with a wheel, warning stripes, and a light over it.
        float2 q = p - float2(-14.0, 8.0);
        float d = length(q);
        float stripe = step(0.5, fract((p.x + p.y) / 5.0));
        c = lerp(c, lerp(float3(0.08, 0.08, 0.08), float3(0.95, 0.72, 0.1), stripe) * light, RoomSoft(19.0 - d, 0.7));
        c = lerp(c, float3(0.5, 0.53, 0.58) * light * (0.9 + 0.1 * RoomSoft(q.y, 8.0)), RoomSoft(16.5 - d, 0.7));
        c = lerp(c, float3(0.3, 0.32, 0.36) * light, RoomSoft(0.4 - abs(d - 14.0), 0.4));
        c = lerp(c, float3(0.004, 0.006, 0.015), RoomDisc(q, float2(0.0, 8.0), 3.4, 0.6));
        float2 w = q - float2(0.0, -3.0);
        float turn = 0.3 * sin(t * 0.2);
        w = float2(w.x * cos(turn) - w.y * sin(turn), w.x * sin(turn) + w.y * cos(turn));
        float wheel = max(RoomSoft(0.6 - abs(length(w) - 5.0), 0.4), max(RoomSoft(0.5 - abs(w.x), 0.4), RoomSoft(0.5 - abs(w.y), 0.4)) * step(length(w), 5.0));
        c = lerp(c, float3(0.8, 0.2, 0.14) * light, wheel);
        c = lerp(c, float3(0.2, 1.6, 0.5), RoomRect(p, float2(-14.0, 30.5), float2(4.0, 0.9), 0.6));
        // Two space suits hang beside it.
        for (float k = 0.0; k < 2.0; k += 1.0)
        {
            float x = 20.0 + k * 14.0;
            c = lerp(c, float3(0.36, 0.39, 0.44) * light, RoomRect(p, float2(x, f + 19.0), float2(6.0, 18.0), 0.7));
            float suit = max(RoomDisc(p, float2(x, f + 29.0), 3.6, 0.7), RoomRect(p, float2(x, f + 19.0), float2(3.8, 6.0), 1.0));
            suit = max(suit, max(RoomRect(p, float2(x - 2.0, f + 9.0), float2(1.5, 5.0), 0.8), RoomRect(p, float2(x + 2.0, f + 9.0), float2(1.5, 5.0), 0.8)));
            c = lerp(c, float3(0.92, 0.92, 0.9) * light, suit);
            c = lerp(c, float3(0.6, 0.4, 0.12), RoomDisc(p, float2(x, f + 29.2), 2.4, 0.6));
            c = lerp(c, (k < 0.5 ? float3(0.8, 0.2, 0.15) : float3(0.2, 0.6, 0.25)) * light, RoomRect(p, float2(x, f + 21.0), float2(1.8, 1.0), 0.4));
        }
        c = RoomPumpkin(c, p, float2(6.0, f));
    }
    return c;
}

// What is on each wall. u runs left to right as seen from inside the room, v is the height.
float3 RoomWall(float face, float2 p)
{
    float b = BLUR;
    float f = ROOM_FLOOR;
    float3 light = RoomLight();
    // The wall itself, a little darker near the floor and ceiling.
    float3 c = _Wall.rgb * light * (0.8 + 0.2 * RoomSoft(p.y - f - 4.0, 6.0)) * (1.0 - 0.15 * RoomSoft(p.y - 38.0, 6.0));
    // Skirting board: painted white, or dark wood in the panelled rooms (library, ship's cabin, concert hall).
    float3 skirting = _Kind > 8.5 && _Kind < 11.5 ? float3(0.26, 0.15, 0.09) : float3(0.8, 0.78, 0.74);
    c = lerp(c, skirting * light, RoomRect(p, float2(p.x, f + 1.0), float2(1.0, 1.0), 0.6));
    float t = _RoomTime;

    if (_Kind > 1.5)
    {
        if (_Kind < 2.5) c = RoomClassroom(face, p, c);
        else if (_Kind < 3.5) c = RoomLab(face, p, c);
        else if (_Kind < 4.5) c = RoomMuseum(face, p, c);
        else if (_Kind < 5.5) c = RoomCabin(face, p, c);
        else if (_Kind < 6.5) c = RoomBeachHouse(face, p, c);
        else if (_Kind < 7.5) c = RoomFairTent(face, p, c);
        else if (_Kind < 8.5) c = RoomGreenhouse(face, p, c);
        else if (_Kind < 9.5) c = RoomLibrary(face, p, c);
        else if (_Kind < 10.5) c = RoomShipCabin(face, p, c);
        else if (_Kind < 11.5) c = RoomConcertHall(face, p, c);
        else if (_Kind < 12.5) c = RoomDiner(face, p, c);
        else c = RoomSpaceStation(face, p, c);
    }
    else if (_Kind < 0.5)
    {
        // ---- Home ----
        if (face < 0.5)
        {
            // Far wall: the big window with curtains, a radiator below, a cat on the sill.
            float2 wc = float2(0.0, 19.0);
            float2 wh = float2(17.0, 14.0);
            c = lerp(c, float3(0.7, 0.7, 0.68) * light, RoomRect(p, float2(0.0, f + 9.0), float2(13.0, 5.0), b));
            c = RoomWindow(c, p, wc, wh, 12.0, b);
            c = lerp(c, float3(0.9, 0.88, 0.84) * light, RoomRect(p, float2(0.0, 3.6), float2(20.0, 0.8), b));
            for (float s = -1.0; s < 2.0; s += 2.0)
            {
                float fold = 0.82 + 0.18 * sin(p.x * 1.3);
                float curtain = RoomRect(p, float2(s * 22.0, 11.0), float2(5.5, 28.0), b);
                c = lerp(c, _Accent.rgb * 0.8 * light * fold, curtain);
            }
            c = lerp(c, float3(0.2, 0.18, 0.16) * light, RoomRect(p, float2(0.0, 39.5), float2(29.0, 0.4), b));
            // The cat: a body, a head, two ears and a tail that swishes.
            float cat = RoomRect(p, float2(10.0, 6.4), float2(3.5, 2.2), 1.2);
            cat = max(cat, RoomDisc(p, float2(13.2, 9.2), 1.9, 1.0));
            cat = max(cat, RoomTriangle(p, float2(12.4, 10.6), 0.8, 1.8, 0.5));
            cat = max(cat, RoomTriangle(p, float2(14.1, 10.6), 0.8, 1.8, 0.5));
            float sw = sin(t * 1.1) * 1.5;
            cat = max(cat, RoomRect(p, float2(6.0 + sw * 0.3, 5.0 - abs(sw) * 0.2), float2(2.2, 0.45), 0.6));
            c = lerp(c, float3(0.12, 0.1, 0.09) * light, cat);
            // A potted plant on the other side of the sill.
            c = lerp(c, float3(0.55, 0.3, 0.2) * light, RoomRect(p, float2(-10.0, 6.0), float2(2.0, 1.8), b));
            c = lerp(c, float3(0.15, 0.35, 0.14) * light, RoomDisc(p, float2(-10.0, 10.5), 3.5, b));
            c = RoomPumpkin(c, p, float2(-4.0, 4.4));
            c = RoomTree(c, p, -40.0);
            // Someone wanders past now and then.
            float cycle = t / 55.0;
            float walk = cycle - floor(cycle);
            float who = step(RoomHash(float2(floor(cycle), 3.0)), _Busy * 1.6);
            c = lerp(c, float3(0.18, 0.2, 0.28) * light, RoomPerson(p, -110.0 + 220.0 * walk, f, 38.0, walk * 22.0, b) * who);
        }
        else if (face < 1.5)
        {
            // Wall to the left: a bookshelf, a TV on a cabinet, a floor lamp.
            c = lerp(c, float3(0.4, 0.28, 0.18) * light, RoomRect(p, float2(-19.0, f + 21.0), float2(11.0, 21.0), b));
            float slot = floor((p.x + 30.0) / 1.6);
            float shelfRow = floor((p.y - f) / 10.5);
            float3 book = float3(RoomHash(float2(slot, shelfRow)), RoomHash(float2(slot, shelfRow + 7.0)), RoomHash(float2(slot, shelfRow + 3.0))) * 0.6 + 0.15;
            float rowY = f + shelfRow * 10.5 + 4.2;
            float books = RoomRect(p, float2(-19.0, rowY), float2(9.8, 3.6 - RoomHash(float2(slot, 1.0)) * 1.2), 0.8) * step(shelfRow, 3.5);
            c = lerp(c, book * light, books);
            c = lerp(c, float3(0.3, 0.22, 0.16) * light, RoomRect(p, float2(17.0, f + 5.5), float2(13.0, 5.5), b));
            float tv = RoomRect(p, float2(17.0, f + 20.0), float2(11.0, 6.5), b);
            float flicker = 0.6 + 0.25 * sin(t * 3.1) + 0.15 * sin(t * 7.3 + 1.0);
            float3 screen = lerp(float3(0.25, 0.45, 0.9), float3(0.9, 0.7, 0.4), 0.5 + 0.5 * sin(t * 0.37)) * flicker * 0.9;
            c = lerp(c, float3(0.04, 0.04, 0.05), RoomRect(p, float2(17.0, f + 20.0), float2(11.8, 7.2), b));
            c = lerp(c, screen, tv);
            c = lerp(c, float3(0.15, 0.15, 0.15) * light, RoomRect(p, float2(41.0, f + 22.0), float2(0.4, 22.0), b * 0.6));
            c = lerp(c, float3(1.0, 0.9, 0.75) * (0.5 + _Lamps * 2.2), RoomRect(p, float2(41.0, f + 44.0), float2(4.0, 3.0), b));
            c += float3(1.0, 0.75, 0.45) * _Lamps * 0.6 * RoomDisc(p, float2(41.0, f + 40.0), 4.0, 8.0);
        }
        else if (face < 2.5)
        {
            // Wall to the right: the sofa with cushions and a painting above.
            float3 sofa = _Accent.rgb * 0.55 * light;
            c = lerp(c, sofa * 0.85, RoomRect(p, float2(0.0, f + 12.0), float2(24.0, 6.0), b * 1.5));
            c = lerp(c, sofa, RoomRect(p, float2(0.0, f + 5.5), float2(26.0, 4.5), b * 1.5));
            c = lerp(c, sofa * 0.9, RoomRect(p, float2(-25.0, f + 7.5), float2(3.0, 6.5), b * 1.5));
            c = lerp(c, sofa * 0.9, RoomRect(p, float2(25.0, f + 7.5), float2(3.0, 6.5), b * 1.5));
            c = lerp(c, float3(0.85, 0.75, 0.45) * light, RoomRect(p, float2(-12.0, f + 13.0), float2(4.5, 3.5), b));
            c = lerp(c, float3(0.3, 0.45, 0.6) * light, RoomRect(p, float2(12.0, f + 13.0), float2(4.5, 3.5), b));
            c = lerp(c, float3(0.15, 0.12, 0.1) * light, RoomRect(p, float2(0.0, 23.0), float2(11.0, 8.0), b));
            float art = RoomRect(p, float2(0.0, 23.0), float2(10.0, 7.0), b);
            float3 paint = lerp(float3(0.9, 0.6, 0.3), float3(0.2, 0.5, 0.45), RoomSoft(p.y - 21.0 - 3.0 * sin(p.x * 0.4), 1.5));
            c = lerp(c, paint * light, art);
        }
        else
        {
            // Wall behind you (seen when you orbit round): a doorway into a lit hall and a picture.
            float door = RoomRect(p, float2(-30.0, f + 20.0), float2(8.0, 20.0), b);
            c = lerp(c, float3(0.9, 0.88, 0.84) * light, RoomRect(p, float2(-30.0, f + 20.5), float2(9.2, 21.0), b));
            c = lerp(c, float3(1.0, 0.82, 0.6) * (0.25 + 0.9 * _Lamps), door);
            c = lerp(c, float3(0.15, 0.12, 0.1) * light, RoomRect(p, float2(16.0, 20.0), float2(8.0, 10.0), b));
            c = lerp(c, lerp(_Accent.rgb, float3(0.9, 0.9, 0.85), RoomSoft(p.y - 20.0, 3.0)) * light, RoomRect(p, float2(16.0, 20.0), float2(7.0, 9.0), b));
            c = lerp(c, float3(0.55, 0.3, 0.2) * light, RoomRect(p, float2(44.0, f + 4.0), float2(4.0, 4.0), b));
            c = lerp(c, float3(0.12, 0.32, 0.12) * light, RoomDisc(p, float2(44.0, f + 16.0), 8.0, b * 2.0));
        }
    }
    else
    {
        // ---- Shop ----
        if (face < 0.5)
        {
            // Far wall: shelves of tanks for sale, with a glowing sign above.
            c = RoomTankShelves(c, p, 0.0);
            float sign_ = RoomRect(p, float2(0.0, 40.0), float2(16.0, 2.5), b);
            c = lerp(c, float3(0.3, 1.6, 0.5), sign_);
            for (float k = 0.0; k < 2.0; k += 1.0)
            {
                float speed = 0.05 + k * 0.03;
                float x = sin(t * speed + k * 2.0) * 45.0;
                float step_ = t * 0.6 * abs(cos(t * speed + k * 2.0));
                float here = step(k, _Busy * 2.5 - 0.3);
                c = lerp(c, float3(0.25 + k * 0.3, 0.2, 0.3 - k * 0.1) * light, RoomPerson(p, x, f, 38.0, step_, b) * here);
            }
        }
        else if (face < 1.5)
        {
            // Wall to the left: more tanks and a customer browsing.
            c = RoomTankShelves(c, p, 9.0);
            float x = sin(t * 0.04 + 1.0) * 35.0;
            c = lerp(c, float3(0.5, 0.35, 0.2) * light, RoomPerson(p, x, f, 36.0, t * 0.3 * abs(cos(t * 0.04 + 1.0)), b) * step(0.4, _Busy));
            c = RoomTree(c, p, 44.0);
        }
        else if (face < 2.5)
        {
            // Wall to the right: the counter with the till and the shopkeeper, and the door with an OPEN sign.
            c = lerp(c, float3(0.42, 0.3, 0.2) * light, RoomRect(p, float2(-14.0, f + 8.0), float2(18.0, 8.0), b));
            c = lerp(c, float3(0.2, 0.2, 0.22) * light, RoomRect(p, float2(-20.0, f + 19.0), float2(4.0, 3.0), b));
            c = lerp(c, float3(0.2, 0.35, 0.5) * light, RoomPerson(p, -10.0 + sin(t * 0.2) * 2.0, f + 2.0, 36.0, 0.0, b) * RoomSoft(p.y - f - 15.0, 1.0));
            c = RoomPumpkin(c, p, float2(-6.0, f + 16.0));
            float open = step(0.3, _Busy);
            c = RoomWindow(c, p, float2(34.0, f + 20.0), float2(8.0, 19.0), 0.0, b);
            c = lerp(c, float3(1.8, 0.3, 0.35) * (0.15 + 0.85 * open), RoomRect(p, float2(34.0, 34.0), float2(5.0, 2.0), 0.8));
        }
        else
        {
            // Wall behind you: the big shop window onto the street, with people walking by outside.
            float2 wc = float2(-4.0, 14.0);
            float2 wh = float2(40.0, 20.0);
            float3 view = RoomOutside(p, 2.0, b);
            for (float k = 0.0; k < 3.0; k += 1.0)
            {
                float speed = 6.0 + k * 2.5;
                float lane = (t * speed + k * 70.0) / 160.0;
                float x = (lane - floor(lane)) * 160.0 - 80.0;
                if (k > 0.5 && k < 1.5) x = -x;
                float here = step(k * 0.3, _Busy);
                view = lerp(view, float3(0.15, 0.15, 0.2) * (0.3 + 0.7 * _Daylight), RoomPerson(p, x, 2.0, 22.0, t * speed / 9.0, b) * here);
            }
            float frame = RoomRect(p, wc, wh + 1.2, b);
            float glass = RoomRect(p, wc, wh, b);
            c = lerp(c, float3(0.2, 0.22, 0.24) * light, frame);
            c = lerp(c, view, glass);
            c = RoomPumpkin(c, p, float2(-20.0, -6.0));
        }
    }
    return RoomStringLights(c, p);
}

// The floors and ceilings of the rooms from the greenhouse on.
float3 RoomFloorMore(float2 p, float3 light)
{
    float3 c;
    if (_Kind < 8.5)
    {
        // Greenhouse: gravel, with a brick path round the table.
        c = float3(0.55, 0.52, 0.45) * (0.75 + 0.4 * RoomHash(floor(p * 1.4))) * light;
        float2 q = abs(p) - float2(38.0, 30.0);
        float path = RoomSoft(max(q.x, q.y) + 14.0, 0.6) * RoomSoft(-max(q.x, q.y), 0.6);
        float2 brick = float2(p.x / 5.0 + 0.5 * (floor(p.y / 2.5) - 2.0 * floor(p.y / 5.0)), p.y / 2.5);
        float3 bc = float3(0.6, 0.32, 0.22) * (0.75 + 0.4 * RoomHash(floor(brick))) * (1.0 - 0.4 * max(step(0.92, fract(brick.x)), step(0.85, fract(brick.y))));
        c = lerp(c, bc * light, path);
    }
    else if (_Kind < 9.5 || (_Kind > 10.5 && _Kind < 11.5))
    {
        // Library and concert hall: polished parquet laid in squares, each turned from the last.
        float2 tile = floor(p / 8.0);
        float turned = tile.x + tile.y - 2.0 * floor((tile.x + tile.y) / 2.0);
        float along = turned < 0.5 ? p.x : p.y;
        float strip = floor(along / 2.0);
        float3 wood = _Kind < 9.5 ? float3(0.38, 0.23, 0.13) : float3(0.55, 0.34, 0.18);
        c = wood * (0.8 + 0.35 * RoomHash(tile * 7.0 + strip)) * light;
        c *= 1.0 - 0.25 * step(0.93, fract(along / 2.0));
        if (_Kind > 10.5)
        {
            // A red carpet up the middle to the stage.
            c = lerp(c, float3(0.5, 0.05, 0.07) * light, RoomSoft(9.0 - abs(p.x), 0.6));
            c = lerp(c, float3(0.8, 0.6, 0.26) * light, RoomSoft(0.4 - abs(abs(p.x) - 8.0), 0.4));
        }
    }
    else if (_Kind < 10.5)
    {
        // Ship: scrubbed deck planks with dark caulking.
        float board = floor(p.x / 4.0);
        c = float3(0.52, 0.38, 0.24) * (0.8 + 0.3 * RoomHash(float2(board, floor(p.y / 34.0 + RoomHash(float2(board, 1.0)))))) * light;
        c *= 1.0 - 0.6 * step(0.93, fract(p.x / 4.0));
    }
    else if (_Kind < 12.5)
    {
        // Diner: a glossy black and cream checkerboard.
        float2 tile = floor(p / 7.0);
        float check = tile.x + tile.y - 2.0 * floor((tile.x + tile.y) / 2.0);
        c = lerp(float3(0.9, 0.87, 0.78), float3(0.07, 0.07, 0.08), check) * light;
        c += float3(0.35, 0.06, 0.14) * _Lamps * RoomSoft(abs(p.y) - 36.0, 10.0);
    }
    else
    {
        // Space station: dark deck plates with grip dots, and lit strips along the walkway.
        light = max(light, float3(0.62, 0.68, 0.78));
        float2 plate = p / 12.0;
        float2 e = abs(fract(plate) - 0.5);
        c = float3(0.32, 0.35, 0.4) * (0.85 + 0.2 * RoomHash(floor(plate))) * light;
        c *= 1.0 - 0.5 * RoomSoft(max(e.x, e.y) - 0.48, 0.015);
        c *= 1.0 + 0.2 * RoomDisc(fract(p / 2.0) * 2.0, float2(1.0, 1.0), 0.45, 0.3);
        c = lerp(c, float3(0.25, 0.8, 1.7), RoomSoft(0.4 - abs(abs(p.x) - 42.0), 0.4));
    }
    return c;
}

float3 RoomCeilingMore(float2 p, float3 c)
{
    float3 light = RoomLight();
    float r = length(p);
    if (_Kind < 8.5)
    {
        // Greenhouse: a glass roof with white ribs.
        c = _Sky.rgb * 1.15;
        float ribs = max(RoomSoft(0.5 - abs(p.x - 12.0 * floor(p.x / 12.0 + 0.5)), 0.5), RoomSoft(0.8 - abs(p.y - 26.0 * floor(p.y / 26.0 + 0.5)), 0.6));
        return lerp(c, float3(0.9, 0.93, 0.9) * light, ribs);
    }
    if (_Kind < 9.5)
    {
        // Library: dark wooden coffers with a painted panel in each, and a brass lamp in the middle.
        float2 e = abs(fract(p / 15.0) - 0.5);
        c = lerp(float3(0.16, 0.24, 0.2), float3(0.34, 0.2, 0.12), RoomSoft(max(e.x, e.y) - 0.38, 0.03)) * light;
        c = lerp(c, float3(0.75, 0.56, 0.26) * light, RoomSoft(0.012 - abs(max(e.x, e.y) - 0.36), 0.015));
        return c + float3(1.2, 0.85, 0.45) * (0.3 + 1.5 * _Lamps) * RoomDisc(p, float2(0.0, 0.0), 3.5, 3.0);
    }
    if (_Kind < 10.5)
    {
        // Ship: deck beams overhead, and a grating with the sky above it.
        c = float3(0.4, 0.27, 0.16) * light * (0.8 + 0.2 * step(0.1, fract(p.x / 4.0)));
        c *= 1.0 - 0.5 * RoomSoft(1.6 - abs(p.y - 17.0 * floor(p.y / 17.0) - 8.5), 0.6);
        float2 e = abs(fract(p / 3.0) - 0.5);
        float hole = RoomSoft(0.32 - max(e.x, e.y), 0.06) * RoomRect(p, float2(0.0, 0.0), float2(12.0, 6.0), 0.4);
        return lerp(c, _Sky.rgb * 1.2, hole);
    }
    if (_Kind < 11.5)
    {
        // Concert hall: a painted dome with gold ribs, and the chandelier.
        float a = p.x / (r + 0.001);
        c = lerp(float3(0.5, 0.12, 0.14), float3(0.16, 0.24, 0.42), RoomSoft(30.0 - r, 1.0)) * light * 0.8;
        c = lerp(c, float3(0.85, 0.64, 0.28) * light, max(RoomSoft(0.8 - abs(r - 30.0), 0.6), RoomSoft(0.8 - abs(r - 14.0), 0.6)));
        c = lerp(c, float3(0.85, 0.64, 0.28) * light, step(0.93, cos(8.0 * acos(clamp(a, -1.0, 1.0)))) * step(14.0, r) * step(r, 30.0) * 0.8);
        float2 cell = floor(p / 2.0);
        c += float3(1.8, 1.4, 0.8) * (0.4 + _Lamps) * RoomDisc(p, (cell + 0.5) * 2.0, 0.5, 0.5) * step(r, 9.0) * (0.7 + 0.3 * sin(_RoomTime * 3.0 + RoomHash(cell) * 30.0));
        return c + float3(1.0, 0.75, 0.4) * 0.5 * (0.3 + _Lamps) * RoomDisc(p, float2(0.0, 0.0), 8.0, 9.0);
    }
    if (_Kind < 12.5)
    {
        // Diner: cream, with two rings of neon.
        c = float3(0.92, 0.88, 0.8) * light * 0.7;
        c += float3(2.2, 0.35, 0.9) * RoomSoft(0.6 - abs(r - 24.0), 0.9) * (0.3 + 0.7 * _Lamps);
        return c + float3(0.3, 1.2, 1.8) * RoomSoft(0.6 - abs(r - 19.0), 0.9) * (0.3 + 0.7 * _Lamps);
    }
    // Space station: panels, long lights and a run of pipes.
    light = max(light, float3(0.62, 0.68, 0.78));
    float2 e = abs(fract(p / 15.0) - 0.5);
    c = float3(0.7, 0.73, 0.78) * light * 0.7 * (1.0 - 0.5 * RoomSoft(max(e.x, e.y) - 0.48, 0.015));
    c = lerp(c, float3(0.5, 0.52, 0.56) * light * (0.6 + 0.5 * sin(p.x * 2.1)), RoomSoft(4.0 - abs(p.x), 0.5));
    return lerp(c, float3(1.5, 1.7, 2.0), RoomSoft(0.9 - abs(abs(p.x) - 20.0), 0.6) * step(0.12, fract(p.y / 20.0)));
}

float3 RoomFloor(float2 p)
{
    float3 light = RoomLight();
    float3 c;
    if (_Kind > 1.5)
    {
        if (_Kind < 2.5 || (_Kind > 2.5 && _Kind < 3.5))
        {
            // Classroom and lab: speckled tiles.
            float2 tile = floor(p / 6.0);
            float shade = 0.85 + 0.15 * RoomHash(tile) + 0.05 * RoomHash(floor(p * 2.0));
            c = (_Kind < 2.5 ? float3(0.75, 0.68, 0.55) : float3(0.6, 0.62, 0.64)) * shade * light;
        }
        else if (_Kind < 4.5)
        {
            // Museum: polished marble squares with a red runner.
            float2 tile = floor(p / 10.0);
            float check = tile.x + tile.y - 2.0 * floor((tile.x + tile.y) / 2.0);
            c = lerp(float3(0.88, 0.86, 0.82), float3(0.35, 0.33, 0.32), check) * light;
            c = lerp(c, float3(0.5, 0.08, 0.1) * light, RoomRect(p, float2(0.0, 0.0), float2(12.0, 200.0), 1.0) * RoomSoft(abs(p.y) - 20.0, 1.0));
        }
        else if (_Kind < 5.5 || (_Kind > 5.5 && _Kind < 6.5))
        {
            // Cabin (wide dark planks and a braided rug) or beach house (pale boards and sand).
            float board = floor(p.y / 7.0);
            float3 wood = _Kind < 5.5 ? float3(0.38, 0.25, 0.15) : float3(0.78, 0.7, 0.58);
            c = wood * (0.85 + 0.25 * RoomHash(float2(board, floor(p.x / 50.0 + RoomHash(float2(board, 1.0)))))) * light;
            float rug = RoomDisc(p * float2(0.8, 1.0), float2(0.0, 0.0), 32.0, 2.5);
            float braid = 0.5 + 0.5 * sin(length(p * float2(0.8, 1.0)) * 1.6);
            float3 rugColour = _Kind < 5.5 ? lerp(float3(0.62, 0.36, 0.24), float3(0.78, 0.62, 0.42), braid) : float3(0.55, 0.75, 0.8);
            c = lerp(c, rugColour * 0.7 * light, rug);
        }
        else if (_Kind > 7.5)
        {
            c = RoomFloorMore(p, light);
        }
        else
        {
            // The Frog Fair tent stands on grass.
            float blade = 0.6 * RoomHash(floor(p * 3.0)) + 0.4 * RoomHash(floor(p / 9.0));
            c = float3(0.27, 0.46, 0.2) * (0.88 + 0.14 * blade) * light;
        }
    }
    else if (_Kind < 0.5)
    {
        // Wooden floorboards and a rug under the table.
        float board = floor(p.y / 5.0);
        float3 wood = float3(0.45, 0.31, 0.2) * (0.85 + 0.25 * RoomHash(float2(board, floor(p.x / 40.0 + RoomHash(float2(board, 1.0))))));
        c = wood * light;
        float rug = RoomRect(p, float2(0.0, 0.0), float2(36.0, 28.0), 2.5);
        c = lerp(c, _Accent.rgb * 0.6 * light, rug);
    }
    else
    {
        // Shop floor tiles.
        float2 tile = floor(p / 8.0);
        float check = tile.x + tile.y - 2.0 * floor((tile.x + tile.y) / 2.0);
        c = lerp(float3(0.72, 0.72, 0.7), float3(0.45, 0.47, 0.48), check) * light;
    }
    return c;
}

float3 RoomCeiling(float2 p)
{
    float3 c = float3(0.85, 0.84, 0.82) * RoomLight() * 0.7;
    if (_Kind > 4.5 && _Kind < 5.5)
    {
        // Cabin: wooden boards with heavy beams across, and a lantern glow.
        c = float3(0.4, 0.27, 0.16) * RoomLight() * (0.8 + 0.2 * step(0.1, fract(p.x / 4.0)));
        c *= 1.0 - 0.45 * RoomSoft(1.5 - abs(p.y - 20.0 * floor(p.y / 20.0 + 0.5)), 0.6);
        c += float3(1.0, 0.65, 0.3) * (0.3 + _Lamps) * RoomDisc(p, float2(0.0, 0.0), 3.0, 3.0);
    }
    else if (_Kind > 7.5)
    {
        c = RoomCeilingMore(p, c);
    }
    else if (_Kind > 6.5)
    {
        // The tent: canvas stripes running up to the middle, and strings of lights.
        float a = atan(p.y / (abs(p.x) + 0.001));
        c = lerp(float3(0.92, 0.9, 0.86), float3(0.78, 0.16, 0.14), step(0.5, fract(a * 3.0 + step(p.x, 0.0) * 0.5))) * RoomLight() * 0.6;
        float2 cell = floor(p / 6.0);
        c += float3(1.5, 1.2, 0.6) * RoomDisc(p, cell * 6.0 + 3.0, 0.5, 0.6) * step(0.6, RoomHash(cell)) * (0.6 + 0.4 * sin(_RoomTime * 2.0 + RoomHash(cell) * 30.0));
    }
    else if (_Kind > 3.5 && _Kind < 4.5)
    {
        // Museum: a skylight.
        c = lerp(c, _Sky.rgb * 1.2, RoomRect(p, float2(0.0, 0.0), float2(24.0, 18.0), 1.5));
        c = lerp(c, float3(0.3, 0.3, 0.3) * RoomLight(), RoomRect(p, float2(0.0, 0.0), float2(24.0, 0.4), 0.5) + RoomRect(p, float2(0.0, 0.0), float2(0.4, 18.0), 0.5));
    }
    else if (_Kind > 5.5 && _Kind < 6.5)
    {
        // Beach house: a slowly turning fan.
        float a = atan(p.y / (abs(p.x) + 0.001)) * step(0.0, p.x) + (3.1416 - atan(p.y / (abs(p.x) + 0.001))) * step(p.x, 0.0);
        float blade = step(0.7, fract((a + _RoomTime * 0.8) / 1.5708)) * RoomSoft(8.0 - length(p), 0.8);
        c = lerp(c, float3(0.5, 0.38, 0.25) * RoomLight(), blade);
        c = lerp(c, float3(0.3, 0.3, 0.3) * RoomLight(), RoomDisc(p, float2(0.0, 0.0), 1.2, 0.5));
    }
    else if (_Kind < 0.5)
    {
        c += float3(1.0, 0.8, 0.55) * (0.3 + 2.0 * _Lamps) * RoomDisc(p, float2(0.0, 0.0), 4.0, 3.0);
    }
    else
    {
        float2 q = float2(p.x - 30.0 * floor(p.x / 30.0 + 0.5), p.y - 26.0 * floor(p.y / 26.0 + 0.5));
        c += float3(1.0, 1.0, 0.95) * (0.6 + 0.8 * _Lamps) * RoomRect(q, float2(0.0, 0.0), float2(10.0, 1.5), 1.0);
    }
    return c;
}

// The colour of the room in direction d (pointing away from the camera) seen from the camera at o.
float3 RoomColour(float3 o, float3 d)
{
    // Start the line inside the room even if the camera has zoomed out past a wall.
    o = float3(clamp(o.x, -ROOM_X + 4.0, ROOM_X - 4.0), clamp(o.y, ROOM_FLOOR + 2.0, ROOM_CEILING - 2.0), clamp(o.z, -ROOM_Z + 4.0, ROOM_Z - 4.0));
    float dx = abs(d.x) < 1e-4 ? 1e-4 : d.x;
    float dy = abs(d.y) < 1e-4 ? 1e-4 : d.y;
    float dz = abs(d.z) < 1e-4 ? 1e-4 : d.z;
    float tx = ((dx > 0.0 ? ROOM_X : -ROOM_X) - o.x) / dx;
    float ty = ((dy > 0.0 ? ROOM_CEILING : ROOM_FLOOR) - o.y) / dy;
    float tz = ((dz > 0.0 ? ROOM_Z : -ROOM_Z) - o.z) / dz;
    float t = min(tx, min(ty, tz));
    float3 p = o + d * t;
    float3 c;
    if (t == ty)
        c = dy > 0.0 ? RoomCeiling(float2(p.x, p.z)) : RoomFloor(float2(p.x, p.z));
    else if (t == tz)
        c = dz > 0.0 ? RoomWall(0.0, float2(p.x, p.y)) : RoomWall(3.0, float2(-p.x, p.y));
    else
        c = dx > 0.0 ? RoomWall(2.0, float2(-p.z, p.y)) : RoomWall(1.0, float2(p.z, p.y));
    // Distant parts of the room fade a little into the air.
    return c * (1.0 - 0.25 * clamp(t / 150.0, 0.0, 1.0));
}

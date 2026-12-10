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
//   _Kind (0 home, 1 shop), _Season (0 winter .. 3 autumn), _Holiday (0 none, 1 winter lights,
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

// What is on each wall. u runs left to right as seen from inside the room, v is the height.
float3 RoomWall(float face, float2 p)
{
    float b = BLUR;
    float f = ROOM_FLOOR;
    float3 light = RoomLight();
    // The wall itself, a little darker near the floor and ceiling.
    float3 c = _Wall.rgb * light * (0.8 + 0.2 * RoomSoft(p.y - f - 4.0, 6.0)) * (1.0 - 0.15 * RoomSoft(p.y - 38.0, 6.0));
    // Skirting board.
    c = lerp(c, float3(0.8, 0.78, 0.74) * light, RoomRect(p, float2(p.x, f + 1.0), float2(1.0, 1.0), 0.6));
    float t = _RoomTime;

    if (_Kind < 0.5)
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

float3 RoomFloor(float2 p)
{
    float3 light = RoomLight();
    float3 c;
    if (_Kind < 0.5)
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
    if (_Kind < 0.5)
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

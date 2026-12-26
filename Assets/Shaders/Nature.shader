// Natural and made parts (Universal Render Pipeline): rocks, slabs, logs, branches, the cork hide,
// plants, ferns and moss pads (graphics part 3), and the walls, posts, decks, playground pieces,
// devices and crickets (part 4: plastic, brushed metal, wood planks, stone blocks, lights, insect
// shell and wings). The shapes come from Simulation/Looks/NatureShapes.cs; each corner says which
// surface it is (first texture coordinate: x surface, y and z coordinates across it, w sway or moss)
// and carries a colour multiplier (vertex colour rgb, stored at half strength; alpha 1 = take the
// part's colour, 0 = the multiplier is the colour itself). The part's own colour is _BaseColor.
// All other detail is made from maths (no textures), and fades out with distance so it never shimmers:
//   stone: grain, dark specks, hairline cracks and pale lichen on the upper faces,
//   bark: furrows running along the wood, with moss on top of old logs,
//   cut wood: growth rings and a ring of bark,
//   leaves: a pale midrib and side veins, a waxy shine, and light glowing through from behind,
//   fern leaflets: matt, with a midrib,
//   moss: soft cushions of fine fuzz with yellow-green tips,
//   rope: three twisted strands of fine yarn,
//   cane: smooth bamboo with fine fibres and age spots, or a hazel rod with pale flecks in its bark,
//   picture: a realistic picture for the back wall (_Picture, the only texture here), shining a
//   little by itself; its brightest spots, such as lit windows, glow at night.
// Leaves and stalks sway a little, as if a fan or the mister were stirring the air.
// Two materials use it: Nature (solid parts, back faces skipped) and Leaves (both sides drawn).
Shader "FrogTerrarium/Nature"
{
    Properties
    {
        _BaseColor ("Colour", Color) = (0.5, 0.45, 0.4, 1)
        _Sway ("Sway", Range(0, 2)) = 1
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
        _Fade ("Fade", Range(0, 1)) = 1
        _Wear ("Weathering", Range(0, 1)) = 0
        [NoScaleOffset] _Picture ("Back wall picture", 2D) = "white" {}
    }

    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

    CBUFFER_START(UnityPerMaterial)
        half4 _BaseColor;
        half _Sway;
        half _Cull;
        half _Fade;
        half _Wear;
    CBUFFER_END

    TEXTURE2D(_Picture);
    SAMPLER(sampler_Picture);

    // Set to 1 by the game's Simple graphics (GraphicsSafety): skip the fine detail.
    float _FrogSimple;
    // Set to 1 by the game when High detail is off (TankVisuals): the stone grain, moss cushions
    // and weathering use one layer of noise instead of three, which roughly halves the work for
    // each pixel of a rock or wall on slower graphics chips. The look is a little plainer close up.
    float _FrogCheapPieces;
    // How dark the room is (0 day, 1 night), set by the game's NightLights. Lamps glow brighter at night.
    float _FrogNight;

    float NatureHash(float3 p)
    {
        p = frac(p * 0.3183099 + 0.1);
        p *= 17.0;
        return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
    }

    // Smooth value noise, 0..1.
    float NatureNoise(float3 x)
    {
        float3 i = floor(x);
        float3 f = frac(x);
        f = f * f * (3.0 - 2.0 * f);
        return lerp(lerp(lerp(NatureHash(i), NatureHash(i + float3(1, 0, 0)), f.x),
                         lerp(NatureHash(i + float3(0, 1, 0)), NatureHash(i + float3(1, 1, 0)), f.x), f.y),
                    lerp(lerp(NatureHash(i + float3(0, 0, 1)), NatureHash(i + float3(1, 0, 1)), f.x),
                         lerp(NatureHash(i + float3(0, 1, 1)), NatureHash(i + float3(1, 1, 1)), f.x), f.y), f.z);
    }

    float NatureFbm(float3 p)
    {
        // One layer, nudged towards the middle so patches cover about as much as with three.
        if (_FrogCheapPieces > 0.5) return lerp(0.5, NatureNoise(p), 0.75);
        return NatureNoise(p) * 0.5 + NatureNoise(p * 2.03 + 3.1) * 0.3 + NatureNoise(p * 4.1 + 7.7) * 0.2;
    }

    // Fine noise that is only ever used multiplied by (or faded in by) "fade": once a pixel is too
    // big to show it, it is not worked out at all. Same picture, much less work from further away.
    float NatureFine(float3 p, float fade)
    {
        float n = 0.0;
        [branch] if (fade > 0.0) n = NatureNoise(p);
        return n;
    }

    float NatureMod(float x, float n) { return x - n * floor(x / n); }

    // Blocks laid in a pattern (0 running bond, 1 stacked, 2 herringbone, 3 basket weave) on a face
    // with coordinates uv in metres. Gives the block's id and how far the point is from the
    // block's nearest edge, in metres.
    void NatureBlocks(float2 uv, float2 size, float pattern, out float3 id, out float edge)
    {
        if (pattern < 0.5)
        {
            float row = floor(uv.y / size.y);
            float2 q = float2(uv.x / size.x + 0.5 * NatureMod(row, 2.0), uv.y / size.y);
            float2 f = frac(q);
            float2 e = min(f, 1.0 - f) * size;
            id = float3(floor(q), 0.0);
            edge = min(e.x, e.y);
        }
        else if (pattern < 1.5)
        {
            float2 q = uv / size;
            float2 f = frac(q);
            float2 e = min(f, 1.0 - f) * size;
            id = float3(floor(q), 1.0);
            edge = min(e.x, e.y);
        }
        else if (pattern < 2.5)
        {
            // Herringbone with blocks twice as long as wide, in units of the block width.
            float2 p = uv / size.y;
            float2 c = floor(p);
            float2 f = frac(p);
            float m = NatureMod(c.x - c.y, 4.0);
            float ex, ey;
            if (m < 0.5)      { id = float3(c, 2.0);                 ex = f.x;       ey = min(f.y, 1.0 - f.y); }
            else if (m < 1.5) { id = float3(c - float2(1, 0), 2.0);  ex = 1.0 - f.x; ey = min(f.y, 1.0 - f.y); }
            else if (m < 2.5) { id = float3(c - float2(0, 1), 3.0);  ex = min(f.x, 1.0 - f.x); ey = 1.0 - f.y; }
            else              { id = float3(c, 3.0);                 ex = min(f.x, 1.0 - f.x); ey = f.y; }
            edge = min(ex, ey) * size.y;
        }
        else
        {
            // Basket weave: squares of two blocks side by side, turning a quarter each square.
            float side = size.x;
            float2 sq = floor(uv / side);
            float2 f = frac(uv / side);
            bool across = NatureMod(sq.x + sq.y, 2.0) < 0.5;
            float k = across ? floor(f.y * 2.0) : floor(f.x * 2.0);
            float2 g = across ? float2(f.x, frac(f.y * 2.0)) : float2(frac(f.x * 2.0), f.y);
            float2 dims = across ? float2(side, side * 0.5) : float2(side * 0.5, side);
            float2 e = min(g, 1.0 - g) * dims;
            id = float3(sq, 4.0 + k);
            edge = min(e.x, e.y);
        }
    }

    // Fading out (the wall panel behind the tank when the camera swings round behind it): leave
    // out a growing share of the pixels in a fine scattered pattern. 1 = all there.
    // Only materials with the _FROG_FADES keyword (the walls and furniture, see RoomView) can fade:
    // a shader that might leave pixels out stops the graphics chip from skipping hidden surfaces
    // early, so building pieces, plants and crickets must not contain it at all.
    void NatureFadeClip(float4 positionCS)
    {
        #if defined(_FROG_FADES)
        if (_Fade < 0.999)
            clip(_Fade - NatureHash(float3(floor(positionCS.xy), 0.5)) - 0.001);
        #endif
    }

    // How far a corner of a leaf or stalk moves in the breeze, in world space.
    float3 NatureSway(float3 positionWS, float4 extra)
    {
        int surface = (int)(extra.x + 0.5);
        float amount = (surface == 3 || surface == 4 || surface == 6) ? extra.w : 0.0;
        float3 origin = TransformObjectToWorld(float3(0, 0, 0));
        float phase = dot(origin, float3(1.7, 0.0, 2.3)) + extra.y * 0.6;
        float t = _Time.y;
        float3 wave = float3(sin(t * 1.3 + phase), 0.35 * sin(t * 2.1 + phase * 1.7), cos(t * 1.1 + phase * 0.8));
        // A slow drift plus a quicker flutter at the tips.
        wave += 0.35 * float3(sin(t * 4.7 + phase * 3.1), sin(t * 5.3 + phase), cos(t * 4.1 + phase * 2.3)) * extra.z;
        return wave * amount * 0.012 * _Sway;
    }
    ENDHLSL

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        LOD 300
        Cull [_Cull]

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_local_fragment _ _FROG_FADES
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 color : COLOR;
                float4 extra : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 positionOS : TEXCOORD2;
                float4 extra : TEXCOORD3;
                float4 color : COLOR;
                float fogFactor : TEXCOORD4;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                float3 ws = TransformObjectToWorld(v.positionOS.xyz);
                ws += NatureSway(ws, v.extra);
                o.positionWS = ws;
                o.positionCS = TransformWorldToHClip(ws);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.positionOS = v.positionOS.xyz;
                o.extra = v.extra;
                o.color = v.color;
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 Frag(Varyings i, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                NatureFadeClip(i.positionCS);
                float3 nGeo = normalize(i.normalWS);
                // Leaves are drawn from both sides: light the back with the back's own normal.
                nGeo = IS_FRONT_VFACE(face, nGeo, -nGeo);
                float3 p = i.positionOS;
                int surface = (int)(i.extra.x + 0.5);
                float u = i.extra.y, v = i.extra.z, w = i.extra.w;

                // How big one pixel is on the part: fine detail fades out when it would shimmer.
                float footprint = length(fwidth(i.positionWS));
                float fade = saturate(1.5 - footprint * 60.0) * (1.0 - _FrogSimple);

                float3 tint = i.color.rgb * 2.0; // stored halved (see PartView.ToNatureMesh)
                float height = 0, smooth = 0.15, occlusion = 1, glow = 0, metal = 0, emit = 0;
                float paint = i.color.a;
                float3 up = nGeo;
                // Measured out here: inside a branch the graphics chip can't tell how big a pixel is.
                float2 pictureDx = ddx(i.extra.yz), pictureDy = ddy(i.extra.yz);

                if (surface == 0)
                {
                    // Stone.
                    float grain = NatureFbm(p * 14.0);
                    float speck = step(0.9, NatureHash(floor(p * 160.0))) * fade;
                    float crack = smoothstep(0.03, 0.0, abs(NatureFine(p * 6.0, fade) - 0.5)) * step(0.45, NatureFine(p * 2.0 + 4.0, fade)) * fade;
                    tint *= (0.85 + 0.3 * grain) * (1.0 - speck * 0.45) * (1.0 - crack * 0.5);
                    // Lichen: pale grey-green crusts on faces turned to the sky, now and then a rusty one.
                    float lichen = w * smoothstep(0.2, 0.7, up.y);
                    [branch] if (lichen > 0.0) lichen *= smoothstep(0.55, 0.62, NatureFbm(p * 9.0 + 11.0));
                    float3 lichenColour = NatureHash(floor(p * 4.0) + 3.0) > 0.85 ? float3(1.6, 1.05, 0.45) : float3(1.45, 1.5, 1.2);
                    tint = lerp(tint, tint * lichenColour, lichen * 0.8);
                    height = grain * 0.6 - crack * 0.5 + lichen * 0.15;
                    smooth = 0.12 + 0.12 * (1.0 - grain);
                    occlusion = lerp(0.75, 1.0, grain) * (1.0 - crack * 0.4);
                }
                else if (surface == 1)
                {
                    // Bark: furrows running along the wood (v), broken up across it (u).
                    float2 q = float2(u * 38.0, v * 7.0);
                    float ridges = NatureNoise(float3(q.x + NatureNoise(float3(0, v * 3.0, 0)) * 3.0, q.y, 0.5));
                    float furrow = smoothstep(0.25, 0.65, ridges);
                    float fine = NatureFine(float3(u * 160.0, v * 40.0, 1.5), fade) * fade;
                    tint *= lerp(0.45, 1.1, furrow) * (0.9 + 0.2 * fine);
                    // Moss on the upper side of old wood.
                    float mossy = w;
                    [branch] if (w > 0.0) mossy *= smoothstep(0.45, 0.6, NatureFbm(float3(u * 6.0, v * 3.0, 2.0)));
                    float fuzz = lerp(0.5, NatureFine(p * 220.0, fade), fade);
                    float3 mossColour = float3(0.28, 0.42, 0.12) / max(_BaseColor.rgb, 0.05) * (0.75 + 0.5 * fuzz);
                    tint = lerp(tint, mossColour, mossy);
                    height = furrow * 0.8 + fine * 0.2 + mossy * 0.6;
                    smooth = lerp(0.08, 0.05, mossy);
                    occlusion = lerp(0.6, 1.0, furrow);
                }
                else if (surface == 2)
                {
                    // Cut wood: pale growth rings, a darker heart, and the bark around the edge.
                    float wobble = NatureNoise(p * 9.0) * 0.6;
                    float rings = frac(u * 13.0 + wobble);
                    float ring = smoothstep(0.75, 0.95, rings) * fade;
                    float3 wood = float3(1.75, 1.5, 1.2) * (1.0 - ring * 0.3) * lerp(0.75, 1.0, saturate(u * 3.0));
                    float barkRim = smoothstep(0.86, 0.93, u);
                    tint *= lerp(wood, float3(0.5, 0.45, 0.42), barkRim);
                    height = (1.0 - ring) * 0.3 + barkRim * 0.4;
                    smooth = 0.1;
                }
                else if (surface == 3 || surface == 6)
                {
                    // A leaf: u across (-1..1), v along (0 at the stalk, 1 at the tip).
                    float ur = u / 0.07;
                    float midrib = exp(-ur * ur);
                    float veins = 0;
                    if (surface == 3)
                    {
                        // Side veins sweep out from the midrib towards the tip.
                        float s = frac(v * 7.0 - abs(u) * 1.4);
                        veins = smoothstep(0.08, 0.0, abs(s - 0.5) - 0.42) * (1.0 - midrib) * fade;
                    }
                    float edge = smoothstep(0.7, 1.0, abs(u));
                    float blotch = NatureFine(p * 40.0, fade) * fade;
                    tint *= (1.0 + midrib * 0.35 + veins * 0.15) * (1.0 - edge * 0.15) * (0.93 + 0.14 * blotch);
                    tint = lerp(tint, tint * float3(1.1, 1.15, 0.75), midrib * 0.5);
                    height = -midrib * 0.3 - veins * 0.2;
                    smooth = surface == 3 ? 0.55 : 0.3;
                    glow = surface == 3 ? 0.45 : 0.35;
                }
                else if (surface == 4)
                {
                    // A green stalk: fine lines along it and a soft shine.
                    float streak = NatureFine(float3(u * 300.0, v * 8.0, 0.5), fade) * fade;
                    tint *= 0.92 + 0.16 * streak;
                    smooth = 0.4;
                    glow = 0.2;
                }
                else if (surface == 7)
                {
                    // Plastic: smooth and shiny, with the faintest mottling.
                    tint *= 0.97 + 0.06 * NatureFine(p * 30.0, fade) * fade;
                    smooth = 0.78;
                }
                else if (surface == 8)
                {
                    // Brushed metal: fine streaks along the rail, a little tarnish here and there.
                    float streak = NatureFine(float3(u * 400.0, v * 6.0, 0.5), fade) * fade;
                    float tarnish = smoothstep(0.55, 0.8, NatureFbm(p * 9.0));
                    tint *= (0.9 + 0.2 * streak) * (1.0 - tarnish * 0.25);
                    metal = 0.85;
                    smooth = 0.55 + 0.15 * streak - tarnish * 0.2;
                    height = streak * 0.1;
                }
                else if (surface == 9)
                {
                    // Sawn wood: grain along v, knots now and then, and the gaps between boards (w = board width).
                    float board = w > 0.001 ? floor(u / w) : 0.0;
                    float across = w > 0.001 ? frac(u / w) : 0.5;
                    float grain = NatureNoise(float3(u * 60.0 + board * 7.0, v * 2.5, board));
                    float rings = frac(grain * 6.0);
                    float knot = smoothstep(0.08, 0.0, length(frac(float2(u * 4.0 + board * 0.37, v * 1.3)) - 0.5) - 0.03) * step(0.7, NatureHash(float3(floor(u * 4.0 + board * 0.37), floor(v * 1.3), board)));
                    float seam = w > 0.001 ? smoothstep(0.03, 0.0, min(across, 1.0 - across)) : 0.0;
                    tint *= (0.85 + 0.2 * smoothstep(0.2, 0.8, rings)) * (0.9 + 0.2 * NatureHash(float3(board, 3.0, 1.0)));
                    tint *= (1.0 - knot * 0.45) * (1.0 - seam * 0.6);
                    // (up and down again across a ring: a sudden step would draw dashes along the grain)
                    height = abs(rings * 2.0 - 1.0) * 0.2 * fade - seam * 0.8 - knot * 0.2;
                    smooth = 0.18;
                    occlusion = 1.0 - seam * 0.5;
                }
                else if (surface == 10)
                {
                    // Blocks with mortar between. w = pattern (0 running, 1 stacked, 2 herringbone,
                    // 3 basket weave) + a tenth per block size (0 dry stone, 1 brick, 2 cobble, 3 slate).
                    float code = w + 0.01;
                    float pattern = floor(code);
                    float kind = floor((code - pattern) * 10.0 + 0.5);
                    float2 size = kind < 0.5 ? float2(0.2, 0.1) : kind < 1.5 ? float2(0.11, 0.05) : kind < 2.5 ? float2(0.09, 0.075) : float2(0.24, 0.045);
                    float joint = kind > 0.5 && kind < 1.5 ? 0.006 : 0.009;
                    float3 id;
                    float edge;
                    NatureBlocks(float2(u, v), size, pattern, id, edge);
                    float mortar = smoothstep(joint, joint * 0.25, edge);
                    float shade = NatureHash(id + 4.0);
                    float grain = NatureFbm(p * 14.0);
                    // Cobbles bulge in the middle; slates are flat and streaky; bricks vary more in colour.
                    float dome = kind > 1.5 && kind < 2.5 ? saturate(edge / (0.35 * min(size.x, size.y))) : 1.0;
                    float spread = kind > 0.5 && kind < 1.5 ? 0.5 : 0.35;
                    float streak = kind > 2.5 ? NatureNoise(float3(u * 40.0, v * 160.0, shade * 9.0)) : 0.5;
                    tint *= lerp((1.0 - spread * 0.5 + spread * shade) * (0.85 + 0.3 * grain) * (0.8 + 0.4 * streak) * lerp(0.75, 1.0, dome), 0.55, mortar);
                    float lichen = (1.0 - mortar) * (kind > 0.5 ? 0.5 : 1.0);
                    [branch] if (lichen > 0.0) lichen *= smoothstep(0.62, 0.7, NatureFbm(p * 7.0 + 5.0));
                    tint = lerp(tint, tint * float3(1.35, 1.45, 1.1), lichen * 0.6);
                    height = grain * 0.5 + (1.0 - mortar) * 0.8 * lerp(0.5, 1.0, dome);
                    smooth = kind > 2.5 ? 0.3 : 0.12;
                    occlusion = lerp(1.0, 0.5, mortar);
                }
                else if (surface == 11)
                {
                    // A light: glows in its own colour. w from 10 up is a lamp (see MadeShapes.NightGlow):
                    // a faint glow by day, full at night.
                    smooth = 0.7;
                    emit = w >= 10.0 ? 2.6 * (w - 10.0) * lerp(0.12, 1.0, saturate(_FrogNight)) : 2.2 * max(w, 0.2);
                }
                else if (surface == 12)
                {
                    // An insect's shell: glossy, with darker bands across the body.
                    float band = smoothstep(0.35, 0.5, frac(v * 9.0));
                    tint *= (0.8 + 0.25 * band) * (0.92 + 0.16 * NatureNoise(p * 40.0));
                    smooth = 0.62;
                    height = band * 0.3;
                }
                else if (surface == 13)
                {
                    // A wing: thin and see-through looking, with a net of fine dark veins.
                    float veins = max(smoothstep(0.08, 0.0, abs(frac(u * 3.0) - 0.5) - 0.42), smoothstep(0.08, 0.0, abs(frac(v * 8.0 + u * 0.5) - 0.5) - 0.42)) * fade;
                    tint *= 1.0 - veins * 0.45;
                    smooth = 0.8;
                    glow = 0.35;
                }
                else if (surface == 14)
                {
                    // A picture. Light and shade are already in it, so the room's light falls on it almost as if it were flat.
                    float3 picture = SAMPLE_TEXTURE2D_GRAD(_Picture, sampler_Picture, float2(u, v), pictureDx, pictureDy).rgb;
                    tint *= picture * 0.42; // (it shines a little too, and the camera brightens everything: together it comes out as painted)
                    nGeo = normalize(lerp(nGeo, TransformObjectToWorldNormal(float3(0, 0, -1)), 0.8));
                    float bright = smoothstep(0.35, 0.8, max(picture.r, max(picture.g, picture.b)));
                    emit = w * (1.0 + 3.0 * bright * saturate(_FrogNight));
                    smooth = 0.05;
                }
                else if (surface == 15)
                {
                    // Twisted rope: three strands winding round it, each made of fine yarns lying the
                    // other way, with stray fibres and dirt in the grooves. w = the rope's radius.
                    float radius = max(w, 0.001);
                    float turn = u / (6.2832 * radius);
                    float strand = frac(turn * 3.0 + v / (radius * 5.0));
                    float across = strand * 2.0 - 1.0;
                    float bulge = sqrt(saturate(1.0 - across * across * 0.96));
                    float yarn = frac(strand * 4.0 - v / (radius * 1.6));
                    float yarns = (0.5 + 0.5 * cos((yarn - 0.5) * 6.2832)) * fade;
                    float fibre = NatureFine(float3(turn * 60.0 + v * 220.0, v * 900.0, 2.5), fade) * fade;
                    float dirt = NatureFbm(p * 12.0 + 3.0);
                    tint *= lerp(0.38, 1.12, bulge) * (0.82 + 0.25 * yarns) * (0.85 + 0.3 * fibre) * (0.75 + 0.45 * dirt);
                    height = bulge * radius * 90.0 + yarns * radius * 14.0;
                    smooth = 0.06;
                    occlusion = lerp(0.5, 1.0, bulge);
                }
                else if (surface == 16)
                {
                    // Smooth young wood: fibres along it, and cloudy patches of age.
                    float fibre = NatureNoise(float3(u * 420.0, v * 14.0, 0.5)) * fade;
                    float age = NatureFbm(float3(u * 16.0, v * 7.0, 3.5));
                    if (w < 0.5)
                    {
                        // Bamboo: waxy, bleached in patches, with small dark spots of mildew.
                        float spots = smoothstep(0.7, 0.82, NatureNoise(float3(u * 130.0, v * 60.0, 6.5))) * smoothstep(0.45, 0.7, age) * fade;
                        tint *= (0.88 + 0.2 * fibre) * lerp(float3(0.72, 0.7, 0.62), float3(1.14, 1.12, 1.06), smoothstep(0.25, 0.7, age)) * (1.0 - 0.5 * spots);
                        smooth = 0.46 - 0.2 * age;
                        height = fibre * 0.12;
                    }
                    else
                    {
                        // Hazel: thin satiny bark crossed by short pale flecks, worn grey in places.
                        float2 cell = float2(u * 420.0, v * 130.0);
                        float2 f = frac(cell) - 0.5;
                        float fleck = step(0.8, NatureHash(float3(floor(cell), 8.5))) * smoothstep(0.5, 0.15, length(f * float2(1.0, 2.6))) * fade;
                        tint *= (0.72 + 0.5 * fibre) * (0.5 + 0.95 * age);
                        tint = lerp(tint, dot(tint, 0.333) * float3(1.1, 1.25, 1.5), 0.45 * smoothstep(0.5, 0.75, age));
                        tint *= 1.0 + 0.4 * fleck;
                        smooth = 0.27;
                        height = fibre * 0.25;
                    }
                }
                else
                {
                    // Moss: soft cushions of fuzz, darker in the hollows, the strand tips catching the light.
                    float2 xz = float2(u, v);
                    float cushion = NatureFbm(float3(xz * 18.0, 0.5));
                    float fuzz = lerp(0.5, NatureFine(float3(xz * 260.0, 1.5), fade) * 0.6 + NatureFine(float3(xz * 90.0, 2.5), fade) * 0.4, fade);
                    tint *= (0.7 + 0.5 * cushion) * (0.8 + 0.4 * fuzz);
                    tint *= lerp(float3(1, 1, 1), float3(1.2, 1.15, 0.7), saturate((fuzz - 0.55) * 3.0) * cushion);
                    height = cushion * 1.2 + fuzz * 0.5;
                    smooth = 0.1;
                    occlusion = lerp(0.6, 1.0, cushion);
                    glow = 0.1;
                }

                // Painted corners take the part's colour; the rest (metal rails, rubber feet) keep their own.
                half3 albedo = saturate(lerp(float3(1, 1, 1), _BaseColor.rgb, paint) * tint);

                // Weathering (see Ageing): metal rusts in spreading patches; stone, brick and wood
                // darken with grime, grow moss on the faces turned up and near the ground, and get
                // pale lichen crusts on the sides. Glowing lamps, leaves and moss itself are left alone.
                if (_Wear > 0.001 && (surface == 0 || surface == 8 || surface == 9 || surface == 10 || surface >= 15))
                {
                    float wear = _Wear;
                    float blot = NatureFbm(p * 7.0 + 17.0);
                    if (surface == 8)
                    {
                        float rust = smoothstep(1.05 - wear, 1.25 - wear, blot + 0.15 * NatureNoise(p * 40.0));
                        float3 rustColour = float3(0.36, 0.17, 0.07) * (0.7 + 0.6 * NatureNoise(p * 55.0 + 2.0));
                        albedo = lerp(albedo, rustColour, rust * 0.92);
                        metal *= 1.0 - rust * 0.9;
                        smooth = lerp(smooth, 0.12, rust);
                        height += rust * 0.4;
                    }
                    else
                    {
                        albedo *= 1.0 - 0.22 * wear * (0.6 + 0.4 * blot);
                        // Moss likes the tops and the damp bottom of a piece.
                        float low = 1.0 - saturate(p.y * 3.0);
                        // (thin rods and canes would only get a green stripe each)
                        float tops = smoothstep(0.25, 0.85, nGeo.y) * (surface == 16 ? 0.45 : 1.0);
                        float wants = saturate(tops + low * 0.7) * wear * 1.3;
                        float moss = smoothstep(1.0 - wants, 1.18 - wants, NatureFbm(p * 11.0 + 5.0));
                        float fuzz = NatureFine(p * 160.0, fade) * fade;
                        float3 mossColour = float3(0.13, 0.24, 0.06) * (0.8 + 0.5 * fuzz) * (0.85 + 0.3 * blot);
                        albedo = lerp(albedo, mossColour, moss);
                        // Lichen: small pale rosettes on the sides.
                        float crust = smoothstep(0.66, 0.72, NatureFbm(p * 16.0 + 9.0)) * wear * (1.0 - moss) * (1.0 - abs(nGeo.y));
                        albedo = lerp(albedo, float3(0.62, 0.66, 0.5), crust * 0.75);
                        smooth = lerp(smooth, 0.05, moss);
                        height += moss * (0.8 + fuzz) + crust * 0.2;
                        occlusion *= 1.0 - moss * 0.15;
                    }
                }

                // Bump mapping from the slopes of the height across the screen.
                float h = height * 0.004;
                float3 dpdx = ddx(i.positionWS), dpdy = ddy(i.positionWS);
                float dhx = ddx(h), dhy = ddy(h);
                float3 r1 = cross(dpdy, nGeo), r2 = cross(nGeo, dpdx);
                float det = dot(dpdx, r1);
                float3 n = normalize(abs(det) * nGeo - sign(det) * (dhx * r1 + dhy * r2));
                if (any(isnan(n))) n = nGeo;

                InputData input = (InputData)0;
                input.positionWS = i.positionWS;
                input.normalWS = n;
                input.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.positionWS);
                input.shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                input.fogCoord = i.fogFactor;
                input.bakedGI = SampleSH(n);
                input.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                input.shadowMask = half4(1, 1, 1, 1);

                SurfaceData s = (SurfaceData)0;
                s.albedo = albedo;
                s.metallic = metal;
                s.specular = 0;
                s.smoothness = smooth;
                s.emission = albedo * emit;
                s.occlusion = occlusion;
                s.alpha = 1;

                half4 c = UniversalFragmentPBR(input, s);
                // Light shining through thin leaves from behind (the lamp above lights their undersides green).
                if (glow > 0)
                {
                    // (only leaves with the lamp behind them need the shadow looked up again)
                    float through = saturate(dot(-nGeo, GetMainLight().direction));
                    [branch] if (through > 0.0)
                    {
                        Light light = GetMainLight(input.shadowCoord);
                        c.rgb += albedo * light.color * light.shadowAttenuation * through * glow;
                    }
                }
                c.rgb = MixFog(c.rgb, i.fogFactor);
                return c;
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 extra : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            float4 ShadowVert(Attributes v) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(v);
                float3 p = TransformObjectToWorld(v.positionOS.xyz);
                p += NatureSway(p, v.extra);
                float3 n = TransformObjectToWorldNormal(v.normalOS);
                #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
                float3 l = normalize(_LightPosition - p);
                #else
                float3 l = _LightDirection;
                #endif
                float4 cs = TransformWorldToHClip(ApplyShadowBias(p, n, l));
                #if UNITY_REVERSED_Z
                cs.z = min(cs.z, UNITY_NEAR_CLIP_VALUE);
                #else
                cs.z = max(cs.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                return cs;
            }

            half4 ShadowFrag() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            #pragma multi_compile_local_fragment _ _FROG_FADES
            #pragma multi_compile_instancing

            struct Attributes
            {
                float4 positionOS : POSITION;
                float4 extra : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            float4 DepthVert(Attributes v) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(v);
                float3 p = TransformObjectToWorld(v.positionOS.xyz);
                return TransformWorldToHClip(p + NatureSway(p, v.extra));
            }
            half DepthFrag(float4 positionCS : SV_POSITION) : SV_Target { NatureFadeClip(positionCS); return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex NormalsVert
            #pragma fragment NormalsFrag
            #pragma multi_compile_local_fragment _ _FROG_FADES
            #pragma multi_compile_instancing

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 extra : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings NormalsVert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                float3 p = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(p + NatureSway(p, v.extra));
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                return o;
            }

            half4 NormalsFrag(Varyings i, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
            {
                NatureFadeClip(i.positionCS);
                float3 n = NormalizeNormalPerPixel(i.normalWS);
                return half4(IS_FRONT_VFACE(face, n, -n), 0);
            }
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}

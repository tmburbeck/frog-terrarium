// Ground for the tank (Universal Render Pipeline). Colour comes from the mesh's vertex colours
// (painted layer, wetness, or a temperature/humidity map); alpha is wetness. The first texture
// coordinate says which layer each corner is (x moss, y sand, z gravel, the rest soil) and what is
// being drawn (w: 0 ground, 1 a temperature/humidity map, 2 the cut-away side of the tank).
// Each layer gets its own detail, all made from maths (no textures):
//   soil: crumbly clumps with fallen leaves and twigs (leaf litter, like a real bioactive tank),
//   moss: soft cushions of fine fuzz with yellow-green tips,
//   sand: fine grains and faint ripples,
//   gravel: rounded pebbles of different shades with dark gaps between them.
// The tank's sides show the layers a real terrarium has: clay balls for drainage, a mesh, then soil.
// Bumps light and shade properly; fine detail fades out with distance so it never shimmers.
Shader "FrogTerrarium/Terrain"
{
    Properties
    {
        _Glossiness ("Wet smoothness", Range(0, 1)) = 0.6
        _Grain ("Grain", Range(0, 1)) = 0.35
        _Bump ("Bumpiness", Range(0, 2)) = 0.8
    }

    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

    CBUFFER_START(UnityPerMaterial)
        half _Glossiness;
        half _Grain;
        half _Bump;
    CBUFFER_END

    // Set to 1 by the game's Simple graphics (GraphicsSafety): skip the costliest fine detail.
    float _FrogSimple;
    // Set to 1 by the speed test for a few seconds: no detail at all, to measure what the detail costs.
    float _FrogPlainGround;

    float TerrainHash(float2 p)
    {
        p = frac(p * float2(123.34, 456.21));
        p += dot(p, p + 45.32);
        return frac(p.x * p.y);
    }

    float2 TerrainHash2(float2 p)
    {
        return float2(TerrainHash(p), TerrainHash(p + 17.31));
    }

    // Smooth value noise, 0..1.
    float TerrainNoise(float2 p)
    {
        float2 i = floor(p);
        float2 f = frac(p);
        float2 u = f * f * (3.0 - 2.0 * f);
        float a = TerrainHash(i);
        float b = TerrainHash(i + float2(1, 0));
        float c = TerrainHash(i + float2(0, 1));
        float d = TerrainHash(i + float2(1, 1));
        return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
    }

    // Fine noise that is only ever used faded in by "fade": once a pixel is too big to show it, it
    // is not worked out at all. Same picture, less work from further away.
    float TerrainFine(float2 p, float fade)
    {
        float n = 0.0;
        [branch] if (fade > 0.0) n = TerrainNoise(p);
        return n;
    }

    float TerrainFbm(float2 p)
    {
        return TerrainNoise(p) * 0.5 + TerrainNoise(p * 2.03 + 3.1) * 0.3 + TerrainNoise(p * 4.1 + 7.7) * 0.2;
    }

    // Cells: x = distance to the nearest cell centre, y = to the second nearest, zw = the nearest
    // cell's id. Used for pebbles, moss cushions, clay balls and where fallen leaves lie.
    float4 TerrainCells(float2 p, out float2 toCentre)
    {
        float2 i = floor(p), f = frac(p);
        float d1 = 8.0, d2 = 8.0;
        float2 id = 0, best = 0;
        for (int y = -1; y <= 1; y++)
            for (int x = -1; x <= 1; x++)
            {
                float2 g = float2(x, y);
                float2 c = g + 0.15 + 0.7 * TerrainHash2(i + g);
                float2 r = c - f;
                float d = dot(r, r);
                if (d < d1) { d2 = d1; d1 = d; id = i + g; best = r; }
                else if (d < d2) d2 = d;
            }
        toCentre = best;
        return float4(sqrt(d1), sqrt(d2), id);
    }

    // The nearest cell centre only, for things that lie within half a cell of it (fallen leaves).
    // Centres stay 0.15 or more inside their own cell, so any centre closer than 0.65 is in this cell
    // or one of the three beside the corner the point is in: four cells to look in, not nine, for
    // the same picture. The answer is only right when it is closer than 0.65.
    float2 TerrainNearCell(float2 p, out float2 toCentre)
    {
        float2 i = floor(p), f = frac(p);
        float2 side = float2(f.x < 0.5 ? -1.0 : 1.0, f.y < 0.5 ? -1.0 : 1.0);
        float d1 = 8.0;
        float2 id = 0, best = 0;
        for (int k = 0; k < 4; k++)
        {
            float2 g = side * float2(k == 1 || k == 3 ? 1.0 : 0.0, k >= 2 ? 1.0 : 0.0);
            float2 r = g + 0.15 + 0.7 * TerrainHash2(i + g) - f;
            float d = dot(r, r);
            if (d < d1) { d1 = d; id = i + g; best = r; }
        }
        toCentre = best;
        return id;
    }

    // Height of the little bumps: clumps of soil plus fine grit (also used by the old maps).
    float TerrainDetail(float2 p)
    {
        return TerrainNoise(p * 3.1) * 0.55 + TerrainNoise(p * 9.7 + 5.2) * 0.3 + TerrainNoise(p * 31.0 + 1.7) * 0.15;
    }

    // What one layer looks like at a point: colour multiplier (or colour), height, smoothness.
    struct GroundLook { float3 tint; float height; float smooth; float occlusion; };

    // One scattered fallen leaf per cell (in about half of the cells), lying at a random angle.
    // Returns how much leaf is here (0..1) and writes its colour and a midrib line.
    float FallenLeaf(float2 p, float scale, float salt, float fade, out float3 colour, out float vein)
    {
        float2 toC;
        float2 id = TerrainNearCell(p * scale + salt, toC); // (a leaf reaches 0.48 of a cell at most)
        float h = TerrainHash(id + salt);
        colour = 0; vein = 0;
        if (h > 0.55) return 0;
        float a = h * 40.0;
        float2 q = float2(dot(-toC, float2(cos(a), sin(a))), dot(-toC, float2(-sin(a), cos(a))));
        float len = lerp(0.32, 0.48, frac(h * 13.7));
        float x = q.x / len;
        float width = len * 0.42 * (1.0 - x * x) * (1.0 + 0.25 * x);
        float edge = width - abs(q.y);
        float leaf = saturate(edge * 40.0) * step(abs(x), 1.0);
        if (leaf <= 0.0) return 0;
        float k = frac(h * 7.31);
        // Browns, tans and a few faded oranges and yellows.
        colour = k < 0.4 ? float3(0.42, 0.27, 0.13) : k < 0.7 ? float3(0.55, 0.38, 0.2) : k < 0.88 ? float3(0.62, 0.36, 0.12) : float3(0.6, 0.5, 0.26);
        colour *= 0.85 + 0.3 * TerrainNoise(q * 30.0 + h * 9.0);
        float vy = q.y / 0.012;
        vein = exp(-vy * vy) * step(abs(x), 0.95) * fade;
        return leaf;
    }

    GroundLook Soil(float2 xz, float fade)
    {
        GroundLook g;
        float clumps = TerrainFbm(xz * 7.0);
        float crumbs = TerrainFine(xz * 45.0, fade) * fade;
        g.tint = 1.0 + _Grain * ((clumps - 0.5) * 0.9 + (crumbs - 0.5) * 0.5);
        g.height = clumps * 0.6 + crumbs * 0.3;
        g.smooth = 0.06 + 0.1 * crumbs;
        g.occlusion = lerp(0.7, 1.0, clumps);

        // Leaf litter: two layers of fallen leaves, the top one a little bigger.
        float3 leafColour = 0; float vein = 0;
        float leaf = 0;
        if (_FrogSimple < 0.5)
        {
            leaf = FallenLeaf(xz, 9.0, 0.0, fade, leafColour, vein);
            float3 leafColour2; float vein2;
            float leaf2 = FallenLeaf(xz, 6.0, 31.7, fade, leafColour2, vein2);
            if (leaf2 > 0.01) { leaf = max(leaf, leaf2); leafColour = leafColour2; vein = vein2; }
        }
        // Tints are relative to the base soil colour, so give the leaves as a ratio of a typical soil.
        float3 leafTint = leafColour / float3(0.33, 0.24, 0.16) * (1.0 - vein * 0.35);
        // Thin twigs here and there.
        float twig = smoothstep(0.035, 0.0, abs(TerrainFine(xz * 3.0 + 9.0, fade) - 0.5)) * step(0.62, TerrainFine(xz * 1.3 + 2.0, fade)) * fade;
        g.tint = lerp(g.tint, leafTint, leaf * 0.85);
        g.tint = lerp(g.tint, float3(0.75, 0.62, 0.5), twig * (1.0 - leaf) * 0.8);
        g.height += leaf * 0.55 + twig * 0.4 - vein * 0.1;
        g.smooth = lerp(g.smooth, 0.25, leaf);
        g.occlusion = lerp(g.occlusion, 1.0, leaf);
        return g;
    }

    GroundLook Moss(float2 xz, float fade)
    {
        GroundLook g;
        float2 toC;
        float2 id = TerrainNearCell(xz * 5.0, toC);
        // Now and then no centre is that close, and all nine cells have to be searched after all.
        [branch] if (dot(toC, toC) > 0.42) id = TerrainCells(xz * 5.0, toC).zw;
        float cushion = saturate(1.0 - dot(toC, toC) * 1.6);
        float fuzz = TerrainFine(xz * 90.0, fade) * 0.6 + TerrainFine(xz * 37.0 + 4.0, fade) * 0.4;
        fuzz = lerp(0.5, fuzz, fade);
        float shade = TerrainHash(id) - 0.5;
        // Hollows between cushions are darker; the tips of the strands catch the light, yellow-green.
        g.tint = (0.75 + 0.45 * cushion) * (1.0 + shade * 0.25) * (0.8 + 0.4 * fuzz);
        g.tint *= lerp(float3(1, 1, 1), float3(1.25, 1.18, 0.7), saturate((fuzz - 0.55) * 3.0) * cushion);
        g.height = cushion * 1.2 + fuzz * 0.5;
        g.smooth = 0.12;
        g.occlusion = lerp(0.55, 1.0, cushion);
        return g;
    }

    GroundLook Sand(float2 xz, float fade)
    {
        GroundLook g;
        float grain = TerrainHash(floor(xz * 220.0));
        float ripple = sin(dot(xz, float2(0.8, 0.6)) * 28.0 + TerrainNoise(xz * 3.0) * 6.0) * 0.5 + 0.5;
        float speck = step(0.96, grain) * fade;
        float pale = step(grain, 0.04) * fade;
        g.tint = (1.0 + _Grain * ((grain - 0.5) * 0.35 * fade + (ripple - 0.5) * 0.15)) * (1.0 - speck * 0.55) * (1.0 + pale * 0.25);
        g.height = ripple * 0.35 + grain * 0.15 * fade;
        g.smooth = 0.18 + 0.2 * pale;
        g.occlusion = lerp(0.9, 1.0, ripple);
        return g;
    }

    GroundLook Gravel(float2 xz, float fade)
    {
        GroundLook g;
        float2 toC;
        float4 c = TerrainCells(xz * 14.0, toC);
        float gap = c.y - c.x;                 // 0 on the line between two pebbles
        float pebble = smoothstep(0.0, 0.18, gap);
        float dome = sqrt(saturate(1.0 - c.x * c.x * 1.3));
        float h = TerrainHash(c.zw);
        float3 shade = lerp(float3(0.8, 0.8, 0.82), float3(1.2, 1.12, 1.02), h);
        shade *= 0.9 + 0.2 * TerrainFine(xz * 70.0, fade) * fade;
        g.tint = lerp(float3(0.3, 0.28, 0.26), shade, pebble);
        g.height = dome * pebble * 1.4;
        g.smooth = lerp(0.05, 0.32, pebble);
        g.occlusion = lerp(0.35, 1.0, pebble);
        return g;
    }

    // The cut-away side of the tank: drainage balls at the bottom, a dark mesh, then soil with roots.
    GroundLook Side(float2 uv, float fade, out float3 colour)
    {
        GroundLook g;
        g.tint = 1; g.smooth = 0.08; g.occlusion = 1;
        float y = uv.y;
        if (y < 0.3)
        {
            float2 toC;
            float4 c = TerrainCells(uv * 22.0, toC);
            float ball = smoothstep(0.0, 0.12, c.y - c.x);
            float dome = sqrt(saturate(1.0 - c.x * c.x * 1.4));
            colour = lerp(float3(0.12, 0.08, 0.06), float3(0.62, 0.36, 0.22) * (0.85 + 0.3 * TerrainHash(c.zw)), ball);
            g.height = dome * ball;
            g.occlusion = lerp(0.4, 1.0, ball);
            g.smooth = 0.2;
        }
        else if (y < 0.33)
        {
            colour = float3(0.08, 0.08, 0.08) * (0.8 + 0.4 * step(0.5, frac(uv.x * 90.0)));
            g.height = 0.2;
        }
        else
        {
            float clumps = TerrainFbm(uv * 9.0);
            float roots = smoothstep(0.03, 0.0, abs(TerrainFine(float2(uv.x * 6.0, uv.y * 1.5), fade) - 0.5)) * fade;
            colour = float3(0.24, 0.17, 0.11) * (0.8 + 0.4 * clumps);
            colour = lerp(colour, float3(0.62, 0.52, 0.4), roots * 0.6);
            g.height = clumps * 0.6 + roots * 0.3;
        }
        return g;
    }
    ENDHLSL

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        LOD 300

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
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
                float4 layers : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float4 color : COLOR;
                float fogFactor : TEXCOORD2;
                float4 layers : TEXCOORD3;
            };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.color = v.color;
                o.layers = v.layers;
                o.fogFactor = ComputeFogFactor(p.positionCS.z);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 xz = i.positionWS.xz;
                float3 nGeo = normalize(i.normalWS);
                float wet = saturate(i.color.a);
                half3 albedo = i.color.rgb;
                #if !defined(UNITY_COLORSPACE_GAMMA)
                albedo = SRGBToLinear(albedo);
                #endif

                // How big one pixel is on the ground: fine detail fades out when it would shimmer.
                float footprint = length(fwidth(i.positionWS));
                float fade = saturate(1.5 - footprint * 60.0) * (1.0 - _FrogSimple);

                float height, smooth, occlusion;
                float what = i.layers.w;
                if (_FrogPlainGround > 0.5)
                {
                    height = 0; smooth = 0.1; occlusion = 1;
                }
                else if (what > 1.5)
                {
                    // The side of the tank, seen through the glass.
                    float3 colour;
                    float2 uv = float2(i.positionWS.x + i.positionWS.z, i.positionWS.y);
                    GroundLook g = Side(uv, fade, colour);
                    albedo = colour;
                    height = g.height; smooth = g.smooth; occlusion = g.occlusion;
                }
                else if (what > 0.5)
                {
                    // A temperature or humidity map: keep the colours readable, just a little grain.
                    float h0 = TerrainDetail(xz);
                    albedo *= 1.0 + _Grain * 0.4 * (h0 - 0.5);
                    height = h0 * 0.5; smooth = 0.1; occlusion = 1;
                }
                else
                {
                    // Blend the layers by how much of each this corner has.
                    float wMoss = saturate(i.layers.x), wSand = saturate(i.layers.y), wGravel = saturate(i.layers.z);
                    float wSoil = saturate(1.0 - wMoss - wSand - wGravel);
                    // Sharpen the blend with noise, so layers meet in a ragged natural edge.
                    // (where there is only one layer there is no edge, and the noise would change nothing)
                    float4 w = float4(wSoil, wMoss, wSand, wGravel);
                    float edge = 0.0;
                    [branch] if (max(max(w.x, w.y), max(w.z, w.w)) < 0.9999) edge = TerrainNoise(xz * 6.0) - 0.5;
                    w = saturate((w - 0.5) * 2.5 + 0.5 + edge * 0.8 * (1.0 - w * w));
                    w += 1e-4;
                    w /= dot(w, 1.0);
                    GroundLook g = (GroundLook)0;
                    if (w.x > 0.01) { GroundLook l = Soil(xz, fade); g.tint += l.tint * w.x; g.height += l.height * w.x; g.smooth += l.smooth * w.x; g.occlusion += l.occlusion * w.x; }
                    if (w.y > 0.01) { GroundLook l = Moss(xz, fade); g.tint += l.tint * w.y; g.height += l.height * w.y; g.smooth += l.smooth * w.y; g.occlusion += l.occlusion * w.y; }
                    if (w.z > 0.01) { GroundLook l = Sand(xz, fade); g.tint += l.tint * w.z; g.height += l.height * w.z; g.smooth += l.smooth * w.z; g.occlusion += l.occlusion * w.z; }
                    if (w.w > 0.01) { GroundLook l = Gravel(xz, fade); g.tint += l.tint * w.w; g.height += l.height * w.w; g.smooth += l.smooth * w.w; g.occlusion += l.occlusion * w.w; }
                    albedo *= g.tint;
                    height = g.height; smooth = g.smooth; occlusion = g.occlusion;
                }
                albedo = saturate(albedo);
                // Wet ground is darker (the vertex colour already is) and shinier, and its bumps soften.
                smooth = lerp(smooth, _Glossiness, wet * 0.85);

                // Bump mapping from the slopes of the height across the screen (works on walls too).
                float h = height * _Bump * 0.012 * (1.0 - wet * 0.5);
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
                s.metallic = 0;
                s.specular = 0;
                // Wet ground shines; dry soil is matt, shinier on the tops of the grit.
                s.smoothness = smooth;
                s.occlusion = occlusion;
                s.alpha = 1;

                half4 c = UniversalFragmentPBR(input, s);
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
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };

            float4 ShadowVert(Attributes v) : SV_POSITION
            {
                float3 p = TransformObjectToWorld(v.positionOS.xyz);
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

            struct Attributes { float4 positionOS : POSITION; };

            float4 DepthVert(Attributes v) : SV_POSITION { return TransformObjectToHClip(v.positionOS.xyz); }
            half DepthFrag() : SV_Target { return 0; }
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

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; };

            Varyings NormalsVert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                return o;
            }

            half4 NormalsFrag(Varyings i) : SV_Target
            {
                return half4(NormalizeNormalPerPixel(i.normalWS), 0);
            }
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}

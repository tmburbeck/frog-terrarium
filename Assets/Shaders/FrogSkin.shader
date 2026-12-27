// Frog skin (Universal Render Pipeline). Paints every frog from a handful of numbers per frog
// (see SkinLook in Simulation/Looks/FrogSkin.cs), with no textures:
// - a darker back fading to lighter sides and a belly colour underneath,
// - the species' markings: speckles, blotches, coloured flanks with pale bars, a lip stripe,
//   and crossbands on the legs, placed differently on every frog (its "seed"),
// - real frog details: the round eardrum behind the eye, nostrils, the mouth line and the ridge
//   of skin along each side of the back,
// - warts and fine grainy skin as small bumps that catch the light,
// - a wet film on top (a second, sharp highlight) and a little light shining through thin skin.
// Each frog's numbers come in per instance, so hundreds of different frogs still draw in a few batches.
Shader "FrogTerrarium/FrogSkin"
{
    Properties
    {
        _BaseColor ("Colour when nothing is set", Color) = (0.35, 0.66, 0.38, 1)
    }

    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

    CBUFFER_START(UnityPerMaterial)
        half4 _BaseColor;
    CBUFFER_END

    UNITY_INSTANCING_BUFFER_START(SkinProps)
        UNITY_DEFINE_INSTANCED_PROP(float4, _SkinBack)     // rgb back colour (linear), a = pattern seed
        UNITY_DEFINE_INSTANCED_PROP(float4, _SkinMark)     // rgb marking colour, a = part (0 body, 1 leg, 2 eyelid or horn, 3 tadpole)
        UNITY_DEFINE_INSTANCED_PROP(float4, _SkinBelly)    // rgb belly colour, a = warts
        UNITY_DEFINE_INSTANCED_PROP(float4, _SkinPattern)  // spots, blotches, bars, lip
        UNITY_DEFINE_INSTANCED_PROP(float4, _SkinToe)      // rgb toe colour, a = how much of it shows
        UNITY_DEFINE_INSTANCED_PROP(float4, _SkinExtra)    // x gloss, y contrast, z spot size gene, w band width gene
    UNITY_INSTANCING_BUFFER_END(SkinProps)

    // The bones of a leg, from where it joins the body (its own buffer: together they would be too big for one).
    UNITY_INSTANCING_BUFFER_START(LegProps)
        UNITY_DEFINE_INSTANCED_PROP(float4, _LegKnee)      // end of the first bone, a = thickness
        UNITY_DEFINE_INSTANCED_PROP(float4, _LegAnkle)     // end of the second
        UNITY_DEFINE_INSTANCED_PROP(float4, _LegToe)       // end of the foot
        UNITY_DEFINE_INSTANCED_PROP(float4, _LegUp)        // the way the top of the leg faces; the three spare numbers are the top of the foot
    UNITY_INSTANCING_BUFFER_END(LegProps)

    // Where this build of frog has its face (see FrogBuild), the same for every frog in a batch.
    float4 _BodyEar, _BodyNose, _BodyEye;  // xyz middle, a = radius
    float4 _BodyMouth;                     // height at the snout, sag, tip of the snout, corner

    // ==== shared with tools/FrogPreview: from here ====

    // Bends a leg, laid out straight along Z with one unit per bone, along its three bones (see FrogLimbs.Bend).
    void FrogLegBend(inout float3 p, inout float3 n, float4 knee, float4 ankle, float4 toe, float4 up)
    {
        const float w = 0.2;
        bool second = p.z > 1.5;
        float3 a = second ? knee.xyz : float3(0, 0, 0), j = second ? ankle.xyz : knee.xyz, c = second ? toe.xyz : ankle.xyz;
        float at = p.z - (second ? 2.0 : 1.0);
        float t = saturate((at + w) / (2.0 * w));
        float3 d1 = j - a, d2 = c - j;
        float3 middle = j - d1 * (w * (1.0 - t) * (1.0 - t)) + d2 * (w * t * t);
        if (at < -w) middle = j + d1 * at;
        if (at > w) middle = j + d2 * at;
        float3 ahead = normalize(lerp(d1, d2, t));
        float3 top = lerp(up.xyz, float3(ankle.w, toe.w, up.w), smoothstep(1.7, 2.1, p.z));
        float3 side = normalize(cross(top, ahead));
        top = cross(ahead, side);
        p = middle + (side * p.x + top * p.y) * knee.w;
        n = normalize(side * n.x + top * n.y + ahead * n.z);
    }

    float SkinHash(float3 p)
    {
        p = frac(p * 0.3183099 + 0.1);
        p *= 17.0;
        return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
    }

    float SkinSquare(float v) { return v * v; }

    float3 SkinHash3(float3 p)
    {
        p = frac(p * float3(0.1031, 0.1030, 0.0973));
        p += dot(p, p.yxz + 33.33);
        return frac((p.xxy + p.yxx) * p.zyx);
    }

    float SkinNoise(float3 x)
    {
        float3 i = floor(x);
        float3 f = frac(x);
        f = f * f * (3.0 - 2.0 * f);
        return lerp(lerp(lerp(SkinHash(i), SkinHash(i + float3(1, 0, 0)), f.x),
                         lerp(SkinHash(i + float3(0, 1, 0)), SkinHash(i + float3(1, 1, 0)), f.x), f.y),
                    lerp(lerp(SkinHash(i + float3(0, 0, 1)), SkinHash(i + float3(1, 0, 1)), f.x),
                         lerp(SkinHash(i + float3(0, 1, 1)), SkinHash(i + float3(1, 1, 1)), f.x), f.y), f.z);
    }

    float SkinFbm(float3 p)
    {
        float sum = 0.0, amp = 0.5;
        [unroll] for (int k = 0; k < 3; k++)
        {
            sum += amp * SkinNoise(p);
            p = p * 2.03 + 1.7;
            amp *= 0.5;
        }
        return sum / 0.875;
    }

    // Distance to the nearest of a scatter of points (x), to the second nearest (y) and a random number for
    // the nearest (z): the basis of spots, warts and the grain of the skin. Looks at the eight nearest cells.
    float3 SkinCells(float3 p)
    {
        float3 i = floor(p - 0.5);
        float3 f = p - i;
        float best = 8.0, next = 8.0, id = 0.0;
        [unroll] for (int k = 0; k < 8; k++)
        {
            float3 g = float3(k & 1, (k >> 1) & 1, (k >> 2) & 1);
            float3 r = g + 0.15 + 0.7 * SkinHash3(i + g) - f;
            float d = dot(r, r);
            if (d < best) { next = best; best = d; id = SkinHash(i + g + 5.3); }
            else next = min(next, d);
        }
        return float3(sqrt(best), sqrt(next), id);
    }

    struct SkinSurface
    {
        float3 colour;
        float height;      // bumps, in frog units
        float gloss;       // 0 dull to 1 wet
        float open;        // how much light reaches it
        float thin;        // how much light shines through
    };

    // Paints one spot of a frog. p is where it is on the frog, extra what the mesh knows about it (see FrogSculpt and
    // FrogLimbs), pixel how big a screen pixel is there in frog units, so detail too fine to see is left out.
    SkinSurface PaintSkin(float3 p, float3 nOS, float4 extra, float pixel, float4 backIn, float4 markIn, float4 bellyIn, float4 pattern, float4 toeIn, float4 gene,
                          float4 ear, float4 nose, float4 eye, float4 mouthLine)
    {
        SkinSurface s = (SkinSurface)0;
        int part = (int)round(markIn.a);
        float warts = bellyIn.a, contrast = gene.y;
        float3 q = p + float3(1.31, 0.73, 1.97) * backIn.a;
        // Legs are laid out one unit per bone: bring their markings back to size.
        if (part == 1) q = p * float3(1.0, 1.0, 0.43) + float3(1.31, 0.73, 1.97) * (backIn.a + 7.0);

        float cloud = SkinFbm(q * 5.0);
        float3 back = backIn.rgb;
        // Skin is never one flat colour: it drifts a little lighter, darker, warmer and cooler.
        back *= lerp(0.72, 1.28, cloud);
        back *= lerp(float3(1.07, 0.98, 0.86), float3(0.92, 1.02, 1.1), SkinNoise(q * 2.3 + 9.0));

        // Up close, a fine peppering of darker and yellower pigment.
        float pepper = SkinNoise(q * 95.0) * 0.6 + SkinNoise(q * 41.0) * 0.4;
        back *= lerp(float3(1, 1, 1), lerp(float3(0.62, 0.66, 0.6), float3(1.3, 1.24, 1.02), pepper), saturate(1.5 - pixel * 130.0));

        float3 colour = back;
        float belly = 0.0, top = 0.0, soft = 0.0;
        float detail = saturate(1.6 - pixel * 300.0);   // the finest grain fades out before it could flicker
        s.open = extra.x;

        if (part == 0)
        {
            // ---- body ----
            top = saturate(nOS.y * 0.5 + 0.5);
            colour *= lerp(1.12, 0.86, top * top);
            // Coloured flanks with pale upright bars (red-eyed tree frogs), between the arm and the leg.
            float flank = smoothstep(0.35, -0.05, nOS.y) * smoothstep(0.03, 0.0, p.y - 0.07 * sin(p.z * 6.0 + 2.6)) * smoothstep(0.2, 0.08, p.z) * smoothstep(-0.52, -0.4, p.z) * (1.0 - extra.w);
            float bar = smoothstep(0.35 - 0.3 * gene.w, 0.65 - 0.2 * gene.w, sin(p.z * 44.0 + SkinNoise(q * 5.0) * 2.6 + p.y * 5.0));
            colour = lerp(colour, lerp(markIn.rgb, bellyIn.rgb, bar), flank * pattern.z);

            // The belly, meeting the side in an uneven line; under the mouth it starts at the lip.
            float line0 = -0.075 + 0.05 * (cloud - 0.5);
            belly = smoothstep(0.045, -0.045, p.y - line0) * smoothstep(0.45, -0.25, nOS.y);
            belly *= 1.0 - extra.w * smoothstep(-0.98, -0.6, nOS.y);

            // The mouth: a fine dark line round the snout to its corner behind the eye, with a lip above and below.
            float along = saturate((mouthLine.z - p.z) / (mouthLine.z - mouthLine.w));
            float lineY = mouthLine.x - mouthLine.y * along * (1.6 - 0.6 * along * along);
            float reach = smoothstep(mouthLine.w - 0.012, mouthLine.w + 0.03, p.z);
            float away = p.y - lineY;
            float jaw = reach * smoothstep(0.012, -0.004, away) * smoothstep(0.7, 0.0, nOS.y);
            belly = max(belly, jaw * lerp(0.35, 1.0, smoothstep(0.0, -0.05, away)));
            // The pale stripe some frogs have along the lower lip and back under the eardrum.
            float lipEnd = smoothstep(mouthLine.w - 0.16, mouthLine.w - 0.04, p.z);
            float lip = exp(-pow(abs((away + 0.017) / 0.017), 3.0)) * lipEnd;
            colour = lerp(colour, bellyIn.rgb * lerp(0.82, 1.1, cloud), belly);
            colour = lerp(colour, markIn.rgb, saturate(lip * pattern.w * 1.2));
            float width = max(0.0035, pixel * 0.9);
            float gap = exp(-SkinSquare(away / width)) * reach * saturate(0.0035 / width * 1.6);
            colour *= 1.0 - 0.8 * gap;
            s.open *= 1.0 - 0.5 * gap;
            s.height -= 0.006 * exp(-SkinSquare(away / 0.006)) * reach;

            // The eardrum: a smooth, slightly sunken disc behind the eye with a raised rim.
            if (ear.w > 0.0)
            {
                float r = length((float3(abs(p.x), p.yz) - ear.xyz) * float3(0.35, 1.0, 1.0)) / ear.w;
                soft = 1.0 - smoothstep(0.85, 1.0, r);
                colour *= lerp(1.0, 0.8 + 0.12 * smoothstep(0.35, 0.0, r), soft * (1.0 - belly));
                s.height += ear.w * (0.10 * exp(-SkinSquare((r - 1.02) / 0.13)) - 0.06 * soft + 0.04 * smoothstep(0.4, 0.0, r));
                s.open *= 1.0 - 0.25 * exp(-SkinSquare((r - 0.86) / 0.1));
            }
            // Nostrils: a small dark slit with a swelling round it.
            float3 nostril = float3(abs(p.x), p.yz) - nose.xyz;
            float hole = length(nostril * float3(1.0, 1.5, 1.0)) / nose.w;
            float inHole = smoothstep(1.0, 0.6, hole);
            colour *= lerp(1.0, 0.12, inHole);
            s.open *= 1.0 - 0.8 * inHole;
            s.height += nose.w * 0.45 * exp(-SkinSquare((hole - 1.5) / 0.6)) - nose.w * 0.6 * inHole;
            // The rim of the eyelids is smooth, and a little darker where it meets the eye.
            soft = max(soft, extra.y);
            colour *= lerp(1.0, 0.72, extra.y * extra.y);
        }
        else if (part == 1)
        {
            // ---- a whole leg: dark crossbands, a paler underside, then the toe colour on the foot ----
            float round0 = saturate(nOS.y * 0.5 + 0.5);
            top = round0;
            colour *= lerp(1.08, 0.9, round0);
            float band = smoothstep(0.35, 0.62, 0.5 + 0.5 * sin(p.z * 9.5 + backIn.a + (SkinNoise(q * 9.0) - 0.5) * 3.0));
            float banding = saturate(0.12 + pattern.y * 0.55 + pattern.x * 0.3) * smoothstep(0.1, 0.55, round0);
            colour *= 1.0 - 0.42 * band * banding * min(1.0, contrast);
            // The pale underside spreads up where the leg meets the chest or belly, so the two run together.
            float root = smoothstep(0.42, 0.0, p.z + 0.25 * (cloud - 0.5));
            belly = smoothstep(0.42 + 0.3 * root, 0.12 + 0.3 * root, round0) * smoothstep(2.6, 2.1, p.z);
            float3 inner = lerp(bellyIn.rgb, toeIn.rgb, toeIn.a * 0.75);
            colour = lerp(colour, inner * lerp(0.85, 1.08, cloud), belly * lerp(0.85, 1.0, root));
            float foot = smoothstep(1.95, 2.4, p.z + 0.25 * (cloud - 0.5));
            colour = lerp(colour, toeIn.rgb * lerp(0.8, 1.15, cloud), foot * toeIn.a);
            // Toe pads are smooth and pale; webs are thin, with fine veins.
            soft = max(extra.y, extra.z);
            colour = lerp(colour, colour * 1.12 + 0.03, extra.y);
            float vein = 1.0 - smoothstep(0.0, 0.08, abs(SkinNoise(q * 34.0) - 0.5));
            colour *= 1.0 - 0.18 * vein * extra.z;
            s.thin = extra.z;
        }
        else if (part == 2)
        {
            colour *= 0.94; // ---- eyelids and horns ----
            soft = 0.6;
        }
        else
        {
            // ---- tadpole: dark with gold flecks, paler underneath ----
            belly = smoothstep(0.0, -0.3, p.y) * 0.6;
            colour = lerp(colour, bellyIn.rgb, belly);
        }

        // Blotches, with ragged edges and a darker outline (also on the belly, like the black on a fire-belly's red).
        float ragged = SkinFbm(q * 3.5 + 3.1) + 0.05 * (SkinNoise(q * 26.0) - 0.5);
        // Boldly marked species always have some, gathered in broken bands across the back; the boldest (the
        // yellow-banded dart frog) is banded from nose to tail.
        float bold = saturate(pattern.y * 2.5 - 1.5);
        ragged += (0.085 * bold + 0.16 * saturate(pattern.y * 8.0 - 7.0)) * sin(q.z * 15.0 + 2.0 * SkinNoise(q * 3.0));
        float cut = 0.495 - 0.02 * bold;
        float blotch = smoothstep(cut, cut + 0.03, ragged) * pattern.y;
        float halo = smoothstep(cut - 0.045, cut, ragged) * (1.0 - blotch) * pattern.y;
        // Spots: only some cells get one, and more of them for spottier species.
        float3 cells = SkinCells(q * (part == 0 ? 8.5 : 12.0) + 0.35 * (SkinNoise(q * 14.0) - 0.5));
        float radius = lerp(0.12, 0.3, frac(cells.z * 7.13)) * (1.0 + 0.4 * gene.z);
        float spot = (1.0 - smoothstep(radius * 0.8, radius, cells.x)) * step(cells.z, pattern.x * 1.1) * (1.0 - soft);
        colour *= 1.0 - 0.22 * halo * min(1.0, contrast);
        float3 mark = markIn.rgb * lerp(0.8, 1.2, cloud);
        colour = lerp(colour, mark, saturate(blotch * contrast));
        colour = lerp(colour, mark, saturate(spot * contrast * (1.0 - belly * 0.6)));

        // Warts: rounded lumps of all sizes on the back, paler on top.
        float rough = 1.0 - soft;
        if (warts > 0.01)
        {
            float3 lumps = SkinCells(q * 15.0);
            float size = lerp(0.2, 0.55, lumps.z);
            float wart = saturate(1.0 - lumps.x / size);
            wart = wart * wart * (3.0 - 2.0 * wart) * warts * (1.0 - belly * 0.75) * rough;
            colour *= 1.0 + 0.22 * wart;
            s.height += wart * size * 0.026;
            s.open *= 1.0 - 0.22 * warts * rough * smoothstep(0.25, 0.0, lumps.y - lumps.x) * (1.0 - belly);
        }
        // The grain: skin is covered in tiny domes, bigger and flatter on the belly.
        if (detail > 0.01 && rough > 0.01)
        {
            float3 grains = SkinCells(q * 118.0);
            float dome = saturate(1.0 - grains.x * grains.x * 2.6);
            float amount = detail * rough * lerp(0.22 + 0.78 * warts, 0.75, belly);
            s.height += dome * 0.0011 * amount;
            colour *= 1.0 + (dome - 0.5) * 0.2 * amount;
            s.open *= 1.0 - 0.18 * (1.0 - dome) * amount;
        }
        s.gloss = gene.x * lerp(1.0, 0.75, belly) * lerp(0.8, 1.1, cloud);
        s.gloss = lerp(s.gloss, max(s.gloss, 0.7), extra.y * step(float(part), 1.5));
        s.colour = saturate(colour * lerp(0.72, 1.0, s.open));
        return s;
    }

    // Tilts the smooth normal by the bumps, from how the height changes between neighbouring pixels.
    float3 SkinBump(float3 at, float3 n, float h)
    {
        float3 dpdx = ddx(at), dpdy = ddy(at);
        float dhx = ddx(h), dhy = ddy(h);
        float3 r1 = cross(dpdy, n), r2 = cross(n, dpdx);
        float det = dot(dpdx, r1);
        float3 slope = sign(det) * (dhx * r1 + dhy * r2);
        float3 b = abs(det) * n - slope;
        return dot(b, b) > 1e-20 ? normalize(b) : n;
    }
    // ==== shared with tools/FrogPreview: to here ====

    // Legs are bent along their bones; everything else is drawn as it is.
    void SkinPose(inout float3 p, inout float3 n)
    {
        if (abs(UNITY_ACCESS_INSTANCED_PROP(SkinProps, _SkinMark).a - 1.0) < 0.5)
            FrogLegBend(p, n, UNITY_ACCESS_INSTANCED_PROP(LegProps, _LegKnee), UNITY_ACCESS_INSTANCED_PROP(LegProps, _LegAnkle),
                UNITY_ACCESS_INSTANCED_PROP(LegProps, _LegToe), UNITY_ACCESS_INSTANCED_PROP(LegProps, _LegUp));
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
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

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
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 positionOS : TEXCOORD2;
                float fogFactor : TEXCOORD3;
                float scale : TEXCOORD4;
                float4 extra : TEXCOORD5;
                float3 normalOS : TEXCOORD6;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                o.positionOS = v.positionOS.xyz;
                o.normalOS = v.normalOS;
                o.extra = v.extra;
                SkinPose(v.positionOS.xyz, v.normalOS);
                VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.fogFactor = ComputeFogFactor(p.positionCS.z);
                o.scale = length(mul((float3x3)UNITY_MATRIX_M, float3(0, 1, 0)));
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float4 backIn = UNITY_ACCESS_INSTANCED_PROP(SkinProps, _SkinBack);
                float4 markIn = UNITY_ACCESS_INSTANCED_PROP(SkinProps, _SkinMark);
                float4 bellyIn = UNITY_ACCESS_INSTANCED_PROP(SkinProps, _SkinBelly);
                float4 pattern = UNITY_ACCESS_INSTANCED_PROP(SkinProps, _SkinPattern);
                float4 toeIn = UNITY_ACCESS_INSTANCED_PROP(SkinProps, _SkinToe);
                float4 extra = UNITY_ACCESS_INSTANCED_PROP(SkinProps, _SkinExtra);
                // A frog drawn without its numbers (should not happen) still gets a sensible colour.
                if (dot(backIn.rgb, backIn.rgb) < 1e-6) backIn.rgb = _BaseColor.rgb;

                float3 nGeo = normalize(i.normalWS);
                float pixel = length(fwidth(i.positionWS)) / max(i.scale, 1e-4);
                SkinSurface skin = PaintSkin(i.positionOS, normalize(i.normalOS), i.extra, pixel, backIn, markIn, bellyIn, pattern, toeIn, extra, _BodyEar, _BodyNose, _BodyEye, _BodyMouth);
                float gloss = skin.gloss;
                float3 n = SkinBump(i.positionWS, nGeo, skin.height * i.scale);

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
                s.albedo = skin.colour;
                s.metallic = 0;
                s.smoothness = lerp(0.32, 0.8, gloss);
                s.occlusion = skin.open;
                s.alpha = 1;
                half4 c = UniversalFragmentPBR(input, s);

                // The wet film: a second, sharper highlight that mostly follows the smooth shape, not the bumps.
                Light sun = GetMainLight(input.shadowCoord);
                float3 halfway = normalize(sun.direction + input.viewDirectionWS);
                float film = pow(saturate(dot(normalize(lerp(nGeo, n, 0.35)), halfway)), 260.0) * gloss * 1.2;
                c.rgb += sun.color * film * sun.shadowAttenuation * skin.open;

                // Light shining through thin skin (webs, toes, the edges of the body) when lit from behind.
                // Wet skin lets more through (gloss carries how wet the frog is, Phase 8 part 6).
                float through = pow(saturate(dot(input.viewDirectionWS, -sun.direction)), 4.0) * lerp(0.15, 0.6, skin.thin) * (0.7 + 0.6 * gloss);
                c.rgb += s.albedo * sun.color * through * (0.5 + 0.5 * sun.shadowAttenuation);

                // Light soaking into the skin past the edge of the lit side (cheap wrap lighting instead
                // of real subsurface scattering), warm like flesh, stronger in thin toes and webs.
                float ndl = dot(nGeo, sun.direction);
                float soak = saturate((ndl + 0.45) / 1.45) - saturate(ndl);
                c.rgb += s.albedo * float3(1.0, 0.6, 0.45) * sun.color * soak * lerp(0.28, 0.5, skin.thin) * sun.shadowAttenuation;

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

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };

            float4 ShadowVert(Attributes v) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(v);
                SkinPose(v.positionOS.xyz, v.normalOS);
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
            #pragma multi_compile_instancing

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };

            float4 DepthVert(Attributes v) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(v);
                SkinPose(v.positionOS.xyz, v.normalOS);
                return TransformObjectToHClip(v.positionOS.xyz);
            }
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
            #pragma multi_compile_instancing

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; };

            Varyings NormalsVert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                SkinPose(v.positionOS.xyz, v.normalOS);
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

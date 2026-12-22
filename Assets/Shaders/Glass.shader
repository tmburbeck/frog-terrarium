// The tank's glass walls (Universal Render Pipeline). Clear when you look straight through, and
// more and more mirror-like at a slant (Fresnel), with the room and the lamp reflected in it and
// the faint green of real glass. Both sides are drawn, so the far wall shows through the near one.
// Phase 8 part 2: _Fog (0 clear to 1 streaming) fogs the pane with condensation, scatters beads of
// water on it, and above 0.6 runs drips down it. All procedural maths (no textures), cheap enough for
// the Snapdragon laptop, and nothing at all is added when _Fog is 0.
// Phase 8 part 9: the glass has thickness. Its edges (where you see into the pane from the side)
// show the deep green of real glass, and looking through at a slant tints things a little more,
// because the light goes through more glass. With High detail on (_FrogGlassBend, set by the game),
// what is behind the pane's edges is also bent sideways a little, the way a thick pane shifts
// what you see through its rim. Each mesh's second UV channel holds the pane's size in metres.
Shader "FrogTerrarium/Glass"
{
    Properties
    {
        _Tint ("Tint", Color) = (0.86, 0.96, 0.93, 1)
        _Base ("Straight-on opacity", Range(0, 0.5)) = 0.05
        _Reflect ("Reflection strength", Range(0, 1)) = 0.8
        _Fog ("Condensation", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        LOD 300

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                half _Base;
                half _Reflect;
                half _Fog;
            CBUFFER_END

            // Set for every material by the game (TankVisuals): 1 when High detail is on.
            float _FrogGlassBend;

            // How wide the green edge of the pane looks, and how far in the High detail bending reaches (metres).
            #define GLASS_EDGE 0.08
            #define GLASS_BEND_REACH 0.3

            float Hash11(float p) { p = frac(p * 0.1031); p *= p + 33.33; p *= p + p; return frac(p); }
            float2 Hash22(float2 p)
            {
                float3 q = frac(float3(p.xyx) * float3(0.1031, 0.1030, 0.0973));
                q += dot(q, q.yzx + 33.33);
                return frac((q.xx + q.yz) * q.zy);
            }

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; float2 size : TEXCOORD1; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float fogFactor : TEXCOORD2;
                float4 edge : TEXCOORD3; // distance (metres) to the left, right, bottom and top of the pane
                float4 screenPos : TEXCOORD4;
            };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.fogFactor = ComputeFogFactor(p.positionCS.z);
                float2 size = max(v.size, float2(0.001, 0.001));
                o.edge = float4(v.uv.x * size.x, (1.0 - v.uv.x) * size.x, v.uv.y * size.y, (1.0 - v.uv.y) * size.y);
                o.screenPos = ComputeScreenPos(p.positionCS);
                return o;
            }

            half4 Frag(Varyings i, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
            {
                float3 n = normalize(i.normalWS) * (IS_FRONT_VFACE(face, 1.0, -1.0));
                float3 view = GetWorldSpaceNormalizeViewDir(i.positionWS);
                float ndv = saturate(dot(n, view));
                float fresnel = 0.04 + 0.96 * pow(1.0 - ndv, 5.0);

                half3 reflected = GlossyEnvironmentReflection(reflect(-view, n), 0.02, 1.0) * _Reflect;
                Light sun = GetMainLight();
                float3 halfway = normalize(sun.direction + view);
                half glint = pow(saturate(dot(n, halfway)), 900.0) * 4.0;

                // Premultiplied: the light the glass adds, and how much of what is behind it it hides.
                half3 tint = _Tint.rgb;
                half3 colour = reflected * fresnel + sun.color * glint + (1.0 - tint) * 0.02;
                half alpha = saturate(_Base + fresnel * 0.75 + glint);

                // Thickness: the pane's edge glows the green of real glass seen end on, and a slant
                // view goes through more glass, so it is a little greener. Lit by the room's light.
                float toEdge = min(min(i.edge.x, i.edge.y), min(i.edge.z, i.edge.w));
                float rim = 1.0 - smoothstep(0.0, GLASS_EDGE, toEdge);
                float slant = saturate((1.0 / max(ndv, 0.2) - 1.0) * 0.05);
                half3 glassGreen = half3(0.32, 0.58, 0.5) * (SampleSH(n) * 0.8 + sun.color * 0.15);
                colour += glassGreen * (rim * 0.55 + slant * 0.35);
                alpha = saturate(alpha + rim * 0.45 + slant * 0.3);

                // High detail: near the edges, what is behind is seen shifted a little sideways.
                if (_FrogGlassBend > 0.5)
                {
                    float band = (1.0 - smoothstep(0.0, GLASS_BEND_REACH, toEdge)) * (1.0 - rim * 0.6);
                    if (band > 0.001)
                    {
                        float2 uv = i.screenPos.xy / i.screenPos.w;
                        float3 nView = mul((float3x3)UNITY_MATRIX_V, n);
                        float2 shift = nView.xy * (0.006 + 0.01 * (1.0 - ndv)) * band;
                        half3 behind = SampleSceneColor(saturate(uv + shift));
                        half cover = band * 0.7 * (1.0 - alpha);
                        colour += behind * cover * lerp(half3(1, 1, 1), _Tint.rgb, 0.5);
                        alpha = saturate(alpha + cover);
                    }
                }

                if (_Fog > 0.001)
                {
                    // Along the wall and up it, in metres (one of x and z is fixed on each wall).
                    float2 gp = float2(i.positionWS.x + i.positionWS.z, i.positionWS.y);
                    // Drips: thin columns where a drop runs down, clearing a trail through the fog.
                    float lane = gp.x * 24.0;
                    float laneId = floor(lane), laneRnd = Hash11(laneId);
                    float dripsOn = saturate((_Fog - 0.6) / 0.4) * step(laneRnd, 0.3);
                    float across = 1.0 - saturate(abs(frac(lane) - 0.5) * 6.0);
                    float fall = frac(gp.y * 0.35 + _Time.y * (0.04 + 0.08 * laneRnd) + laneRnd * 7.0);
                    float trail = dripsOn * across * smoothstep(0.0, 0.6, fall);
                    float head = dripsOn * across * smoothstep(0.9, 1.0, fall);
                    // Beads: a scatter of round droplets, more of them the foggier it is.
                    float2 cell = gp * 16.0;
                    float2 id = floor(cell), rnd = Hash22(id);
                    float2 f = frac(cell) - 0.5 - (rnd - 0.5) * 0.5;
                    float radius = 0.1 + 0.15 * rnd.x;
                    float bead = (1.0 - smoothstep(radius * 0.5, radius, length(f))) * step(1.0 - _Fog, rnd.y) * (1.0 - trail);
                    // The misty film itself, lit by the room's ambient light.
                    float film = _Fog * (0.85 + 0.15 * rnd.x) * (1.0 - 0.8 * trail);
                    half3 ambient = SampleSH(n);
                    colour += ambient * (film * 0.22) + (ambient * 0.5 + sun.color * 0.3) * (bead * 0.35 + head * 0.6);
                    alpha = saturate(alpha + film * 0.35 + bead * 0.2 + head * 0.3);
                }
                colour = MixFog(colour, i.fogFactor);
                return half4(colour, alpha);
            }
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}

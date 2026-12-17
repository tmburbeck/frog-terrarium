// The tank's glass walls (Universal Render Pipeline). Clear when you look straight through, and
// more and more mirror-like at a slant (Fresnel), with the room and the lamp reflected in it and
// the faint green of real glass. Both sides are drawn, so the far wall shows through the near one.
// Phase 8 part 2: _Fog (0 clear to 1 streaming) fogs the pane with condensation, scatters beads of
// water on it, and above 0.6 runs drips down it. All procedural maths (no textures), cheap enough for
// the Snapdragon laptop, and nothing at all is added when _Fog is 0.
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

            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                half _Base;
                half _Reflect;
                half _Fog;
            CBUFFER_END

            float Hash11(float p) { p = frac(p * 0.1031); p *= p + 33.33; p *= p + p; return frac(p); }
            float2 Hash22(float2 p)
            {
                float3 q = frac(float3(p.xyx) * float3(0.1031, 0.1030, 0.0973));
                q += dot(q, q.yzx + 33.33);
                return frac((q.xx + q.yz) * q.zy);
            }

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float fogFactor : TEXCOORD2;
            };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.fogFactor = ComputeFogFactor(p.positionCS.z);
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

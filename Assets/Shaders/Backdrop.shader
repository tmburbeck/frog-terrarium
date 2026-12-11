// The room around the tank, used as the sky (Universal Render Pipeline).
// With _RoomOn = 1 it draws a real room (a home or a frog shop, see RoomBackdrop.hlsl), softly out
// of focus, that shifts as the camera orbits and follows the seasons. With _RoomOn = 0 (the
// "Plain" setting) it is the old soft gradient from a lit ceiling to a dark floor.
// Either way it is tinted with the tank style's colours (_Top, _Horizon, _Bottom).
// A tiny bit of noise stops gradients from showing bands.
Shader "FrogTerrarium/Backdrop"
{
    Properties
    {
        _Top ("Top", Color) = (0.2, 0.24, 0.22, 1)
        _Horizon ("Middle", Color) = (0.12, 0.16, 0.14, 1)
        _Bottom ("Bottom", Color) = (0.04, 0.05, 0.045, 1)
        _RoomOn ("Room", Float) = 0
        _Kind ("Home 0, shop 1, classroom 2, lab 3, museum 4, cabin 5, beach house 6, fair tent 7", Float) = 0
        _Season ("Season", Float) = 0
        _Holiday ("Holiday", Float) = 0
        _Daylight ("Daylight", Float) = 1
        _Lamps ("Lamps", Float) = 0.3
        _Busy ("Busy", Float) = 0.3
        _Sky ("Sky", Color) = (0.55, 0.74, 0.95, 1)
        _Ground ("Ground", Color) = (0.3, 0.55, 0.22, 1)
        _Trees ("Trees", Color) = (0.18, 0.42, 0.16, 1)
        _Wall ("Wall", Color) = (0.75, 0.7, 0.62, 1)
        _Accent ("Accent", Color) = (0.6, 0.25, 0.2, 1)
        _Mood ("Style tint", Float) = 0.3
        _RoomBrightness ("Brightness", Float) = 0.42
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" "RenderPipeline" = "UniversalPipeline" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Top;
                half4 _Horizon;
                half4 _Bottom;
                float _RoomOn;
                float _Kind;
                float _Season;
                float _Holiday;
                float _Daylight;
                float _Lamps;
                float _Busy;
                float4 _Sky;
                float4 _Ground;
                float4 _Trees;
                float4 _Wall;
                float4 _Accent;
                float _Mood;
                float _RoomBrightness;
            CBUFFER_END

            // Set by the game: 1 in Simple graphics (skip the falling snow and leaves).
            float _FrogSimple;
            // Seconds, set by the game (kept small so the animation stays smooth on long sessions).
            float _RoomTime;

            #include "RoomBackdrop.hlsl"

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 direction : TEXCOORD0; };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.direction = v.positionOS.xyz;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 d = normalize(i.direction);
                float y = d.y;
                float3 plain = y > 0 ? lerp(_Horizon.rgb, _Top.rgb, smoothstep(0.0, 0.8, y))
                                     : lerp(_Horizon.rgb, _Bottom.rgb, smoothstep(0.0, 0.5, -y));
                float3 c = plain;
                if (_RoomOn > 0.5)
                {
                    float3 room = RoomColour(_WorldSpaceCameraPos, d) * _RoomBrightness;
                    // A little less colourful than the tank, so the eye stays on the frogs.
                    float grey = dot(room, float3(0.3, 0.55, 0.15));
                    room = lerp(float3(grey, grey, grey), room, 0.8);
                    // Tint the room towards the style's colours, so each style keeps its mood.
                    float3 mood = plain / max(dot(plain, float3(0.333, 0.333, 0.333)), 0.02);
                    c = lerp(room, room * lerp(float3(1, 1, 1), mood, 0.5), _Mood);
                }
                float dither = frac(sin(dot(i.positionCS.xy, float2(12.9898, 78.233))) * 43758.5453) - 0.5;
                return half4(c + dither / 255.0, 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}

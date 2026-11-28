// Inlaid light for speed strips and launch pads: fine hairlines set into the road, drawn additively so there is no plate,
// no chevrons, nothing cartoonish. _Mode 0 = speed strip (two edge rules, a column of thin bars, a soft sweep running
// forward); _Mode 1 = launch pad (concentric rules and a ring of short ticks, breathing upward).
Shader "VoidStunts/Inlay"
{
    Properties
    {
        _BaseColor ("Colour", Color) = (1, .78, .55, 1)
        _Intensity ("Intensity", Float) = 1.6
        _Mode ("Mode", Float) = 0
        _Speed ("Sweep speed", Float) = 1
        _Aspect ("Length / width", Float) = 1.8
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-20" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One One ZWrite Off Cull Off Offset -1, -4
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial) float4 _BaseColor; float _Intensity, _Mode, _Speed, _Aspect; CBUFFER_END
            struct A { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct V { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float fog : TEXCOORD1; float dist : TEXCOORD2; };
            V vert(A v) { V o; VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz); o.positionCS = p.positionCS; o.uv = v.uv; o.fog = ComputeFogFactor(p.positionCS.z); o.dist = length(p.positionVS); return o; }

            // an anti-aliased line of width w (in uv units) at distance d
            float rule(float d, float w) { float aa = fwidth(d) * 1.2 + 1e-4; return 1. - smoothstep(w, w + aa, abs(d)); }

            half4 frag(V i) : SV_Target
            {
                float2 uv = i.uv; float t = _Time.y * _Speed; float a = 0;
                if (_Mode < .5)
                {
                    // speed strip: x across (0…1), y along (0…1, forward = +y)
                    float x = uv.x - .5, y = uv.y;
                    a += rule(abs(x) - .47, .006) * .9;                                  // the two edge rules
                    float bars = frac(y * 9. - t * 1.6);                                   // a column of thin bars marching forward
                    a += rule(bars - .5, .035) * (1. - smoothstep(.16, .3, abs(x))) * .55;
                    float sweep = frac(y - t * .55); sweep = smoothstep(0., .25, sweep) * (1. - smoothstep(.25, .32, sweep));
                    a += sweep * (1. - smoothstep(.36, .47, abs(x))) * .22;             // one soft sweep of light
                    a *= smoothstep(0., .06, y) * smoothstep(1., .9, y);                  // fade in and out at the ends
                }
                else if (_Mode > 1.5)
                {
                    // underglow: a soft elliptical pool of light (no lines at all)
                    float2 q = uv * 2. - 1.; float r = length(q * float2(1., 1.)); a = pow(saturate(1. - r), 2.2) * .55;
                }
                else
                {
                    // launch pad: concentric rules and a ring of ticks, a slow pulse travelling outward
                    float2 q = uv * 2. - 1.; float r = length(q), th = atan2(q.y, q.x);
                    a += rule(r - .92, .008) * .9 + rule(r - .66, .005) * .55 + rule(r - .4, .004) * .35;
                    float tick = rule(frac(th / 6.2832 * 24.) - .5, .06) * (1. - smoothstep(.0, .05, abs(r - .8) - .05));
                    a += tick * .7;
                    float pulse = frac(t * .45); a += rule(r - pulse, .02) * (1. - pulse) * .6;
                    a *= 1. - smoothstep(.96, 1., r);
                }
                half3 c = _BaseColor.rgb * a * _Intensity;
                c *= lerp(1.0, 0.4, smoothstep(40.0, 300.0, i.dist));   // thin far lines must not sparkle
                c = MixFogColor(c, half3(0, 0, 0), i.fog);   // additive: fade to nothing, never to the fog colour
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}

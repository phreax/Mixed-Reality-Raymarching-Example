// Copyright (c) 2025 Michael Thomas
//
// This work is licensed under the Creative Commons
// Attribution-NonCommercial 4.0 International License (CC BY-NC 4.0).
//
// You are free to share and adapt this material for non-commercial purposes,
// provided that appropriate credit is given. For details, see:
// https://creativecommons.org/licenses/by-nc/4.0/
//

Shader "Custom/RaymarchingBlob"
{
    Properties
    {
        [MainColor] _BaseColor("Base Color", Color) = (1, 1, 1, 1)
        [MainTexture] _BaseMap("Base Map", 2D) = "white"
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM

            #pragma vertex vert
            #pragma fragment frag


            // Stereo variants
            #pragma multi_compile_instancing
            #pragma multi_compile _ STEREO_INSTANCING_ON STEREO_MULTIVIEW_ON
            

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/UnityInput.hlsl"

            // and the stereo multi_compile you have
            float4x4 GetInvProj()
            {
            #if defined(STEREO_INSTANCING_ON) || defined(STEREO_MULTIVIEW_ON)
                return unity_StereoCameraInvProjection[unity_StereoEyeIndex];
            #else
                return unity_CameraInvProjection;
            #endif
            }

            float4x4 GetCameraToWorld()
            {
            #if defined(STEREO_INSTANCING_ON) || defined(STEREO_MULTIVIEW_ON)
                return unity_StereoMatrixInvV[unity_StereoEyeIndex];
            #else
                return UNITY_MATRIX_I_V;
            #endif
            }

            void buildRay(out float3 rayOriginWS, out float3 rayDirWS, float2 uv01)
            {
                // 0..1 -> -1..1
                float2 ndc = uv01 * 2.0 - 1.0;

                // Compensate platform RT y-flip (Unity sets +1 or -1)
                ndc.y *= _ProjectionParams.x;

                float4x4 invP = GetInvProj();
                float4x4 c2w  = GetCameraToWorld();

                // Robust way: unproject a point on the NEAR plane, then compute direction
                // UNITY_NEAR_CLIP_VALUE is 0 (DX/Vulkan) or -1 (GL) – Unity defines it for you.
                float4 clipNear = float4(ndc, UNITY_NEAR_CLIP_VALUE, 1.0);
                float4 viewNear = mul(invP, clipNear);
                viewNear.xyz /= max(viewNear.w, 1e-6);

                // To world
                float3 worldNear = mul(c2w, float4(viewNear.xyz, 1.0)).xyz;
                float3 camPosWS  = c2w._m03_m13_m23;

                rayOriginWS = camPosWS;
                rayDirWS    = normalize(worldNear - camPosWS);
            }

            struct VSOut {
                float4 posCS : SV_POSITION;
                float2 uv    : TEXCOORD0;   // 0..1
                UNITY_VERTEX_OUTPUT_STEREO
            };

            // Fullscreen triangle (no mesh needed)
            VSOut vert(uint vid : SV_VertexID)
            {
                VSOut o;
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

                float2 uv = float2((vid << 1) & 2, vid & 2); // 0/2 trick
                o.uv    = uv;
                o.posCS = float4(uv * 2.0f - 1.0f, 0, 1);
                return o;
            }

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float4 _BaseMap_ST;
            CBUFFER_END

            float _BassHits;
            float _MidHighHits;
            float _BassTime;
            /*Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                return OUT;
            }
            */

            // ------------------------------------------------------------
            // HLSL helpers for your raymarch scene (no screen UV needed)
            // Entry: RaymarchMain(out float4 fragColor, float3 rayOrigin, float3 rayDirection)
            // ------------------------------------------------------------

            // ==== Macros / small helpers ====
            #define TAU (2.0*PI)
            #define SIN(x) (sin(x)*0.5 + 0.5)
            #define BUMP_EPS 0.004
            // keep sabsk/sabs/S macros; HLSL supports component-wise ops
            #define sabsk(x, k) sqrt((x)*(x) + (k)*(k))
            #define sabs(x) (sabsk(x, 0.1))
            #define S(a, b, x) smoothstep(a, b, x)

            inline float2x2 rot(float a) { // same name
                float c = cos(a), s = sin(a);
                // column-vector convention: v' = mul(rot, v)
                return float2x2(c, -s,
                                s,  c);
            }

            inline float tanh1(float x) {
                float e2x = exp(2.0*x);
                return (e2x - 1.0) / (e2x + 1.0);
            }
            inline float3 tanh3(float3 v) { return float3(tanh1(v.x), tanh1(v.y), tanh1(v.z)); }

            // ==== Globals (as in your GLSL) ====
            static float  tt, g_mat;
            static float3 ro;
            static float3 g_p;

            // ==== Functions (names preserved) ====
            float smin(float a, float b, float k) {
                float h = clamp((a - b) / k * 0.5 + 0.5, 0.0, 1.0);
                return lerp(a, b, h) - h * (1.0 - h) * k;
            }

            float pMod(float p, float size) {
                float halfsize = size * 0.5;
                float c = floor((p + halfsize) / size);
                p = fmod(p + halfsize, size) - halfsize;
                return p;
            }

            float n21(float2 p) {
                return frac(sin(dot(p, float2(524.423, 123.34))) * 3228324.345);
            }

            // smooth noise
            float noise(float2 n) {
                const float2 d = float2(0.0, 1.0);
                float2 b = floor(n);
                float2 f = lerp(float2(0.0, 0.0), float2(1.0, 1.0), frac(n));
                return lerp( lerp(n21(b),         n21(b + d.yx), f.x),
                            lerp(n21(b + d.xy),  n21(b + d.yy), f.x), f.y);
            }

            float smax(float a, float b, float k) {
                float h = max(k - abs(a - b), 0.0);
                return max(a, b) + h*h*0.25 / k;
            }

            float3 fold(float3 p) {
                float c = cos(PI/5.0), s = sqrt(0.75 - c*c);
                float3 n = float3(-0.5, -c, s);

                p = abs(p);
                p -= 2.0 * min(0.0, dot(p, n)) * n;

                p.xy = abs(p.xy);
                p -= 2.0 * min(0.0, dot(p, n)) * n;

                p.xy = abs(p.xy);
                p -= 2.0 * min(0.0, dot(p, n)) * n;

                return p;
            }

            // from https://www.shadertoy.com/view/WdB3Dw
            float4 inverseStereographic(float3 p, out float k) {
                k = 2.0 / (1.0 + dot(p, p));
                return float4(k*p, k - 1.0);
            }

            float fTorus(float4 p4) {
                float d1 = length(p4.xy) / max(length(p4.zw), 1e-6) - 1.0;
                float d2 = length(p4.zw) / max(length(p4.xy), 1e-6) - 1.0;
                float d  = (d1 < 0.0) ? -d1 : d2;
                d /= PI;
                return d;
            }

            float fixDistance(float d, float k) {
                float sn = (d >= 0.0) ? 1.0 : -1.0;
                d = abs(d);
                d = d / max(k, 1e-6) * 1.82;
                d += 1.0;
                d = pow(d, 0.5);
                d -= 1.0;
                d *= 5.0/3.0;
                d *= sn;
                return d;
            }

            float map(float3 p) {
                p.xy = mul(rot(0.1 * tt), p.xy);
                p.xz = mul(rot(0.3 * tt), p.xz);

                float3 bp0 = p;

                p = fold(p);

                float3 bp = p;
                float k;

                p = bp0;
                p.x = sabsk(p.x, 1.2) - 2.0;
                p.xy = mul(rot(p.z * 0.3 + tt), p.xy);

                float4 p4 = inverseStereographic(p, k);

                p4.y  -= SIN(0.3 * tt);
                p4.zy  = mul(rot(tt * 0.5), p4.zy);
                p4.xw  = mul(rot(tt * 0.5), p4.xw);

                float d = fTorus(p4);
                d = abs(d);
                d -= 0.2;

                d = fixDistance(d, k);

                p = bp;

                p.xy = mul(rot(1.0 * p.z * 0.5 + tt), p.xy);
                p.xz = mul(rot(0.5 * p.y + 0.5 * tt), p.xz);

                p.xy -= sin(p.z * lerp(2.0, 15.0, SIN(0.7 * tt)) + tt) * 0.2;
                bp = p;

                p.x  -= 0.3;
                p.xz  = sabsk(p.xz, 0.4) - 0.5 * SIN(tt);
                p.xz  = mul(rot(tt), p.xz);

                p.xz -= float2(sin(0.4 * tt) * 0.3, cos(0.3 * tt) * 0.4);
                float d1 = length(p) - 1.4;

                p = bp;

                p.x  += 0.8;
                p.xy  = sabsk(p.xy, 0.4) + 1.0 * SIN(0.5 * tt);
                p.xz += float2(sin(tt) * 0.4, cos(tt) * 1.5);

                float d2 = smax(d1, -(length(p) - 1.4), 1.0);

                d = smax(d, (d2)-.5, .5);

                return d * 0.8;
            }

            float3 pal(float x) {
                return 0.5 + 0.5 * cos( 6.28318 * (float3(1.0,1.0,1.0) * x + float3(0.0, 0.3, 0.5)));
            }

            // ==== Main: takes ray origin & direction, returns float4 ====
            float4 mainVR(float3 rayOrigin, float3 rayDir)
            {
                tt = _Time.y + 0.1*_BassTime;;

                ro = rayOrigin;
                float3 rd = normalize(rayDir);

                float  mat = 0.0;
                float  t   = 0.0;
                float  d   = 0.0;
                float  alpha = 0.0;

                float  MAX_DIST = 15.0;

                float3 col = 0.0.xxx;
                float3 p   = ro;
                float3 c   = 0.0.xxx;

                // Raymarch
                [loop]
                for (int i = 0; i < 100; i++) {


                    t += max(lerp(0.02, 0.005, _BassHits), abs(d));
                    p  = ro + rd * t;

                    float scale = lerp(.3, .5, _BassHits);
                    p.y -= 1.5; 

                    p.z += 1.;
                    d  = map(p/scale)*scale;

                    c = max(0.0, 0.02 - abs(d)).xxx;

                    c += float3(0.271, 0.094, 0.306) * lerp(0.002, .02, _BassHits);
                    c *= S(20.0, 0.4, t);            // was smoothstep(20., .4, length(t)) — t is scalar distance
                    float l = S(MAX_DIST, 0.1, t);

                    c *= pal(l * 8.0 - 0.9 + .2*_MidHighHits);

                    col += c;

                    if (t > MAX_DIST) break;
                }

                // Tonemapping and gamma
                col = tanh3(col);

                alpha = dot(col, float3(.3, .3, .3));
                return float4(col, alpha);
            }
    


            half4 frag(VSOut IN) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(IN); // <-- REQUIRED
                half2 uv = IN.uv;
                float3 rayOrigin, rayDir;

                buildRay(rayOrigin, rayDir, uv); // your existing per-eye ray builde

                half4 color = mainVR(rayOrigin, rayDir);

                /*
                #if defined(STEREO_INSTANCING_ON) || defined(STEREO_MULTIVIEW_ON)
                    color *= unity_StereoEyeIndex==0 ? float4(,0,0,1) : float4(0,1,0,1);
                #endif
                */
                return color;
            }
            ENDHLSL
        }
    }
}

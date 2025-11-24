// Copyright (c) 2025 Michael Thomas
//
// This work is licensed under the Creative Commons
// Attribution-NonCommercial 4.0 International License (CC BY-NC 4.0).
//
// You are free to share and adapt this material for non-commercial purposes,
// provided that appropriate credit is given. For details, see:
// https://creativecommons.org/licenses/by-nc/4.0/
//

Shader "Custom/Raymarching"
{
    Properties
    {
        [MainColor] _BaseColor("Base Color", Color) = (1, 1, 1, 1)
        [MainTexture] _BaseMap("Base Map", 2D) = "white"
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }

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

            #define SIN(x) (sin(x)*0.5 + 0.5)
            #define PHI 1.618033988749895

            static float tt;      // animated time
            static float g_mat;   // (kept from your original; not used here but preserved)
            static float g_gl = 0.0;
            static float3 g_p; // keeps closest position (as in your original)

            // ----------------- small utilities -----------------
            inline float2x2 rot(float a)
            {
                float c = cos(a), s = sin(a);
                return float2x2(c, s, -s, c);
            }


            // by Nusan (ported)
            inline float curve(float t, float d)
            {
                t /= d;
                return lerp(floor(t), floor(t) + 1.0, pow(smoothstep(0.0, 1.0, frac(t)), 10.0));
            }

            inline float boxSDF(float3 p, float3 r)
            {
                float3 d = abs(p) - r;
                return min(max(d.x, max(d.y, d.z)), 0.0) + length(max(d, 0.0));
            } 

            // capped cylinder: height=h (on xz), radius=r (y)
            inline float cylc(float3 p, float h, float r)
            {
                float2 d = abs(float2(length(p.xz), p.y)) - float2(h, r);
                return min(max(d.x, d.y), 0.0) + length(max(d, 0.0));
            }

            // ----------------- scene pieces -----------------
            float ring(inout float3 p, float r, float off)
            {
                off = lerp(0.0, off, SIN(1.0 * tt));

                // rotate around different axes
                p.xz = mul(rot(0.5 * tt + off), p.xz);
                p.yz = mul(rot(tt + off),      p.yz);

                float3 pc = p;
                pc.yz = mul(rot(PI * 0.5), pc.yz);

                float c  = cylc(pc, r, 0.05);
                float ci = cylc(pc, r - 0.22, 0.20);
                c = max(c, -ci);

                return c;
            }


            float rings(float3 p)
            {
                // p.y *= 1.5;
                // p.xz = abs(p.xz) - 0.5;
                // p.y  = abs(p.y)  - 0.5;
                // p.z  = abs(p.z)  - 0.5;

                p.yz = mul(rot(0.5 * PI), p.yz);

                float3 bp = p;
                float d = 1e6;

                g_p = p;
                float dt = ring(p, 1.7, 0.0);
                g_p = (dt < d) ? p : g_p;
                d = dt;

                p = bp;
                dt = ring(p, 1.2, 1.0 * PI / 3.0);
                g_p = (dt < d) ? p : g_p;
                d = min(d, dt);

                p = bp;
                dt = ring(p, 0.7, 2.0 * PI / 3.0);
                g_p = (dt < d) ? p : g_p;
                d = min(d, dt);

                return d;
            }

            float rect( float2 p, float2 b, float r ) {
                float2 d = abs(p) - (b - r);
                return length(max(d, 0.)) + min(max(d.x, d.y), 0.) - r;
            }

            float3 transform(float3 p) {
                p.yz = mul(rot(PI*.25 + tt), p.yz);
                p.yx = mul(rot(PI*.25 + tt), p.yx);
                return p;
            }

            float moebius(float3 p) {   
            
                float3 bp = p;
                float edge = 0.01;
            
                p = transform(p);

                float r = 1.4;
                float2 cp = float2(length(p.xz)-r, p.y);

                float rev = .5;
                float a = atan2(p.z, p.x);
                
                cp = mul(rot(rev*a), cp);
                cp = abs(cp) - .8*SIN(tt);
                
                float dr = rect(cp.xy, float2(.3, .3), edge);

                float d= dr;
                return .3*d;
            }

            float map(float3 p)
            {
                float scale = .2;
                p.y -= 1.5;

                p /= scale;

                float d = moebius(p);
                return d*scale*.8;
            }

            // ----------------- MAIN ENTRY -----------------
            // Call this from your fragment after you compute (rayOrigin, rayDirection)
            float4 raymarchMain(float3 rayOrigin, float3 rayDirection)
            {
                // time
                tt = _Time.y; // Unity seconds

                float3 ro = rayOrigin;
                float3 rd = normalize(rayDirection);
                float3 lp = float3(-1.0, 4.0, -10.0); // light position

                float3 p  = ro;
                float3 col = 0.0.xxx;

                float t = 0.0;
                float d = 0.1;

                g_mat = 0.0;
                g_gl  = 0.0;

                // Raymarch
                [loop]
                for (int i = 0; i < 100; i++)
                {
                    d = map(p);

                    if (d < 0.0001 || t > 100.0) break;

                    t += d;
                    p += rd * d;
                }

                // shading
                float alpha = 0.0;
                if (d < 0.001)
                {
                    // normal via tetrahedral offsets
                    float2 e2 = float2(0.0035, -0.0035);
                    float3 n = normalize(
                        e2.xyy * map(p + e2.xyy) +
                        e2.yyx * map(p + e2.yyx) +
                        e2.yxy * map(p + e2.yxy) +
                        e2.xxx * map(p + e2.xxx)
                    );

                    float3 l = normalize(lp - p);
                    float dif = max(dot(n, l), 0.0);
                    float spe = pow(max(dot(reflect(-rd, n), -l), 0.0), 40.0);

                    float sss = smoothstep(0.0, 1.0, map(p + l * 0.4)) / 0.4;

                    float3 al = float3(0.761, 0.996, 1.000);
                    col += al * lerp(1.0, dif, 0.8) + 0.1 * spe + 0.3 * al * sss;

                    alpha = 1.0; // opaque hit; set <1.0 if you want passthrough
                }
                else
                {
                    alpha = 0.0; // miss = transparent (good for passthrough)
                }

                return float4(col, alpha);
            }


            half4 frag(VSOut IN) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(IN); // <-- REQUIRED
                half2 uv = IN.uv;
                float3 rayOrigin, rayDir;

                buildRay(rayOrigin, rayDir, uv); // your existing per-eye ray builde

                half4 color = raymarchMain(rayOrigin, rayDir);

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

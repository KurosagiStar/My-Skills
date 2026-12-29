// Raymarched 3D flame. The mesh is one triangle whose corners follow three bones (base, middle, tip);
// the geometry shader builds the fire volume around them, so the flame bends with the bones.
Shader "VRCFX/Fire Volume"
{
    Properties
    {
        [NoScaleOffset] _Volume ("Fire Volume (8x8 frames)", 3D) = "black" {}
        _Base ("Base Offset", Range(0, 0.5)) = 0.14
        _Density ("Density", Float) = 3.9
        _Erosion ("Tip Erosion", Range(0, 1)) = 0.45
        _Brightness ("Brightness", Range(0.2, 5)) = 1.9
        _Opacity ("Opacity", Range(0, 1)) = 0.45
        [HDR] _Tint ("Tint", Color) = (1, 1, 1, 1)
        _FPS ("Speed (frames per second)", Float) = 30
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" "DisableBatching" = "True" "VRCFallback" = "Hidden" }
        Pass
        {
            Blend One OneMinusSrcAlpha
            Cull Front
            ZWrite Off
            CGPROGRAM
            #pragma vertex vert
            #pragma geometry geom
            #pragma fragment frag
            #pragma target 4.0
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"

            #define STEPS 40
            #define SEGMENT 0.65 // bone length / flame width, set by the mesh
            Texture3D<float> _Volume; SamplerState sampler_linear_clamp;
            float _Base, _Density, _Erosion, _Brightness, _Opacity, _FPS; float4 _Tint;

            struct appdata { float4 vertex : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2g { float4 world : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct g2f
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                nointerpolation float4 base : TEXCOORD1;  // xyz base point, w flame width
                nointerpolation float4 axis : TEXCOORD2;  // xyz flame axis, w length factor
                nointerpolation float3 right : TEXCOORD3;
                nointerpolation float2 bend : TEXCOORD4;  // sideways offset at the tip bone, in widths
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2g vert(appdata v)
            {
                v2g o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2g, o);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                o.world = mul(unity_ObjectToWorld, v.vertex);
                return o;
            }

            float2 Bend(float y, float2 bend) { float k = max(0, y * 2 / (2 * SEGMENT)); return bend * k * k; }

            [maxvertexcount(14)]
            void geom(triangle v2g v[3], inout TriangleStream<g2f> stream)
            {
                UNITY_SETUP_INSTANCE_ID(v[0]);
                g2f o;
                UNITY_INITIALIZE_OUTPUT(g2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

                float3 p0 = v[0].world.xyz, up = v[1].world.xyz - p0, tip = v[2].world.xyz - p0;
                float seg = length(up);
                if (seg < 1e-5) return;
                float w = seg / SEGMENT; up /= seg;
                float q = 1 / max(1 + up.y, 1e-3);
                float3 right = normalize(float3(1 - up.x * up.x * q, -up.x, -up.x * up.z * q));
                right = normalize(right - up * dot(right, up));
                float3 fwd = cross(right, up);
                float along = clamp(dot(tip, up) / (2 * seg), 0.5, 1);
                o.base = float4(p0, w); o.axis = float4(up, along); o.right = right;
                o.bend = float2(dot(tip, right), dot(tip, fwd)) / w;

                float2 top = Bend(1 - _Base, o.bend);
                float3 lo = float3(min(0, top.x) - 0.5, -_Base, min(0, top.y) - 0.5);
                float3 hi = float3(max(0, top.x) + 0.5, 1 - _Base, max(0, top.y) + 0.5);
                for (uint i = 0; i < 14; i++)
                {
                    uint b = 1u << i;
                    float3 c = lerp(lo, hi, float3((0x287a & b) != 0, (0x02af & b) != 0, (0x31e3 & b) != 0));
                    o.world = p0 + (right * c.x + up * c.y * 2 * along + fwd * c.z) * w;
                    o.pos = UnityWorldToClipPos(o.world);
                    stream.Append(o);
                }
            }

            float Frame(float3 p, float f)
            {
                float2 tile = float2(fmod(f, 8), floor(f / 8));
                p = clamp(p, 0.5 / float3(48, 96, 48), 1 - 0.5 / float3(48, 96, 48));
                return _Volume.SampleLevel(sampler_linear_clamp, float3((p.xy + tile) / 8, p.z), 0);
            }

            float4 frag(g2f i, out float depth : SV_Depth) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float w = i.base.w; float3 up = i.axis.xyz, fwd = cross(i.right, up);
                float3 ray = i.world - _WorldSpaceCameraPos, eye = _WorldSpaceCameraPos - i.base.xyz;
                float3 scale = 1 / float3(w, 2 * w * i.axis.w, w);
                float3 ro = float3(dot(eye, i.right), dot(eye, up), dot(eye, fwd)) * scale;
                float3 rd = float3(dot(ray, i.right), dot(ray, up), dot(ray, fwd)) * scale;
                float2 top = Bend(1 - _Base, i.bend);
                float3 safe = abs(rd) < 1e-6 ? 1e-6 : rd;
                float3 a = (float3(min(0, top.x) - 0.5, -_Base, min(0, top.y) - 0.5) - ro) / safe;
                float3 b = (float3(max(0, top.x) + 0.5, 1 - _Base, max(0, top.y) + 0.5) - ro) / safe;
                float3 near = min(a, b), far = max(a, b);
                float t0 = max(0, max(near.x, max(near.y, near.z))), t1 = min(far.x, min(far.y, far.z));
                float dt = (t1 - t0) / STEPS;
                clip(dt);

                float time = frac(_Time.y * _FPS / 64) * 64, f0 = floor(time), f1 = fmod(f0 + 1, 64), blend = time - f0;
                float t = t0 + dt * frac(52.9829189 * frac(dot(i.pos.xy, float2(0.06711056, 0.00583715))));
                float sum = 0, height = 0, where_ = 0;
                [loop] for (int s = 0; s < STEPS; s++, t += dt)
                {
                    float3 p = ro + rd * t;
                    p.xz -= Bend(p.y, i.bend);
                    p += float3(0.5, _Base, 0.5);
                    if (any(p.xz < 0) || any(p.xz > 1)) continue;
                    float d = lerp(Frame(p, f0), Frame(p, f1), blend);
                    sum += d; height += d * p.y; where_ += d * t;
                }
                clip(sum - 0.001);
                height /= sum; where_ /= sum;

                float heat = sum * dt * length(ray) / w * _Density;
                heat = max(0, heat - _Erosion * pow(saturate((height - 0.2) / 0.75), 1.3));
                float3 c = 1 - exp(-pow(heat, 1.8) * float3(2.6, 0.55, 0.06) * _Brightness);

                // Depth at the middle of the fire, so the torch hides only what is really behind it.
                float4 clipPos = UnityWorldToClipPos(_WorldSpaceCameraPos + ray * where_);
                depth = clipPos.z / clipPos.w;
                return float4(c * _Tint.rgb, saturate(c.r * _Opacity)) * _Tint.a;
            }
            ENDCG
        }
    }
}

Shader "Astral Planes/RingUnlit"
{
    Properties
    {
        _BaseColor ("Color", Color) = (1, 1, 1, 1)
        [HideInInspector] _Color ("Color (Legacy)", Color) = (1, 1, 1, 1)
        // Defaults reproduce the previously-hardcoded "Blend SrcAlpha OneMinusSrcAlpha" exactly,
        // so any material that doesn't set these (e.g. RingLine.mat) is visually unchanged.
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Src Blend", Float) = 5   // SrcAlpha
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Dst Blend", Float) = 6   // OneMinusSrcAlpha
        // LineRenderer-only: fades alpha across the strip's width (UV.y) for a soft/glowing edge.
        // 0 = off (default); MeshRenderer Fill rings never opt in, so they're unaffected.
        _EdgeSoftness ("Edge Softness (LineRenderer only)", Range(0, 1)) = 0
        // Shapes the fade: 1 = the plain smoothstep ramp, higher = a thin bright core with a long faint glow.
        // LineRenderer-only: fraction of the line's length over which alpha fades to 0 at one end, so that end
        // is soft instead of cut off. Positive = fade the end (UV.x = 1), negative = fade the start (UV.x = 0),
        // 0 = off. Set per line via a property block.
        _TipFade ("Tip Fade (LineRenderer only)", Range(-1, 1)) = 0
        // Particle quads: 1 = fade alpha radially (soft round dot) instead of across the strip width.
        [Toggle] _Radial ("Radial Fade (particles)", Float) = 0
        _EdgePower ("Edge Power (LineRenderer only)", Range(1, 8)) = 1
        // Max + premultiplied output: overlapping parts of one line (a contour folding over itself at
        // a tight note dip, LineRenderer joints) take the brighter value instead of adding up, so they
        // can't flare. Blend factors are ignored under Max, so alpha (edge softness) is folded into
        // rgb instead. Defaults (Add, off) leave every existing material unchanged.
        [Enum(UnityEngine.Rendering.BlendOp)] _BlendOp ("Blend Op", Float) = 0          // Add
        [Toggle] _PremultiplyOut ("Premultiply Output (use with Max)", Float) = 0
        // Beat glow (the trapped in-game record lighting up on each drum beat): 0..1 pushes the colour
        // to full brightness and lifts alpha toward _BeatGlowAlphaFloor. Set per renderer via a
        // property block (MotifRingGlyphApplicator.Beat.cs). Default 0 leaves every material unchanged.
        [HideInInspector] _BeatGlow ("Beat Glow", Range(0, 1)) = 0
        [HideInInspector] _BeatGlowAlphaFloor ("Beat Glow Alpha Floor", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "Queue"          = "Transparent"
            "RenderType"     = "Transparent"
        }

        Blend [_SrcBlend] [_DstBlend]
        BlendOp [_BlendOp]
        ZWrite Off
        Cull Off

        Pass
        {
            // Universal2D is the LightMode the URP 2D Renderer's draw pass looks for.
            // Without it, a custom mesh shader falls back to SRPDefaultUnlit, which the
            // 2D render-graph path draws unreliably (renders in Scene view, not Game view).
            Tags { "LightMode" = "Universal2D" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float4 _Color;
                float  _EdgeSoftness;
                float  _EdgePower;
                float  _Radial;
                float  _TipFade;
                float  _BlendOp;
                float  _PremultiplyOut;
                float  _BeatGlow;
                float  _BeatGlowAlphaFloor;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4  color      : COLOR;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                half4  color       : TEXCOORD0;
                float2 uv          : TEXCOORD1;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                // Vertex color (default white) × _BaseColor drives the final pixel.
                // MeshRenderer rings have no vertex color → white → output equals _BaseColor.
                // LineRenderer contours receive lr.startColor/endColor as vertex color → tints output.
                OUT.color = IN.color * _BaseColor;
                // LineRenderer auto-generates UVs: U along the line's length, V across its width
                // (0→1). MeshRenderer Fill meshes have their own UVs but never set _EdgeSoftness
                // above 0, so this is unused for them.
                OUT.uv = IN.uv;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half4 col = IN.color;
                if (_BeatGlow > 0.0001)
                {
                    // Same hue, value pushed to 1 (a grey placeholder goes white).
                    half peak = max(max(col.r, col.g), max(col.b, 0.001));
                    col.rgb = lerp(col.rgb, col.rgb / peak, _BeatGlow);
                    col.a   = lerp(col.a, max(col.a, _BeatGlowAlphaFloor), _BeatGlow);
                }
                if (_Radial > 0.5)
                {
                    half r = saturate(1.0 - length(IN.uv * 2.0 - 1.0));
                    col.a *= smoothstep(0.0, 1.0, r);
                    if (_PremultiplyOut > 0.5) col.rgb *= col.a;
                    return col;
                }
                if (_EdgeSoftness > 0.0001)
                {
                    // Distance from the strip's center line: 1 at center, 0 at either edge.
                    half centerDist = 1.0 - abs(IN.uv.y * 2.0 - 1.0);
                    col.a *= pow(smoothstep(0.0, _EdgeSoftness, centerDist), _EdgePower);
                }
                if (abs(_TipFade) > 0.0001)
                {
                    half along = _TipFade > 0.0 ? 1.0 - IN.uv.x : IN.uv.x;
                    col.a *= smoothstep(0.0, 1.0, saturate(along / abs(_TipFade)));
                }
                if (_PremultiplyOut > 0.5) col.rgb *= col.a;
                return col;
            }
            ENDHLSL
        }
    }
}

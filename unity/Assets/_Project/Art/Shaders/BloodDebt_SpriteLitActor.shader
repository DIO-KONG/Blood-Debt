Shader "BloodDebt/2D/Sprite-Lit-Actor"
{
    Properties
    {
        _MainTex("Diffuse", 2D) = "white" {}
        _MaskTex("Mask", 2D) = "white" {}
        _NormalMap("Normal Map", 2D) = "bump" {}
        [MaterialToggle] _ZWrite("ZWrite", Float) = 0

        _OutlineColor("Blood Scent Outline Color", Color) = (1.45, 0.12, 0.22, 1)
        [PerRendererData] _FlashAmount("Flash Amount", Float) = 0
        [PerRendererData] _FlashColor("Flash Color", Color) = (1.3, 1.3, 1.3, 1)
        [PerRendererData] _BloodScentTarget("Blood Scent Target", Float) = 0
        [PerRendererData] _BloodScentOutline("Blood Scent Explicit", Float) = 0

        [HideInInspector] _Color("Tint", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor("RendererColor", Color) = (1,1,1,1)
        [HideInInspector] _AlphaTex("External Alpha", 2D) = "white" {}
        [HideInInspector] _EnableExternalAlpha("Enable External Alpha", Float) = 0
    }

    SubShader
    {
        Tags {"Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }

        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite [_ZWrite]

        Pass
        {
            Tags { "LightMode" = "Universal2D" }

            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

            #pragma vertex LitVertex
            #pragma fragment LitFragment

            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/ShapeLightShared.hlsl"

            #pragma multi_compile_instancing
            #pragma multi_compile _ DEBUG_DISPLAY
            #pragma multi_compile _ SKINNED_SPRITE

            struct Attributes
            {
                COMMON_2D_INPUTS
                half4 color : COLOR;
                UNITY_SKINNED_VERTEX_INPUTS
            };

            struct Varyings
            {
                COMMON_2D_LIT_OUTPUTS
                half4 color : COLOR;
            };

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Lit2DCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half4 _OutlineColor;
            CBUFFER_END

            float4 _MainTex_TexelSize;
            half _FlashAmount;
            half4 _FlashColor;
            half _BloodScentTarget;
            half _BloodScentOutline;
            half _GlobalBloodScent;

            Varyings LitVertex(Attributes input)
            {
                UNITY_SKINNED_VERTEX_COMPUTE(input);
                SetUpSpriteInstanceProperties();
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);

                Varyings o = CommonLitVertex(input);
                o.color = input.color * _Color * unity_SpriteColor;
                return o;
            }

            half4 LitFragment(Varyings input) : SV_Target
            {
                half4 rawTex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                half4 lit = CommonLitFragment(input, input.color);

                half outlineAmt = saturate(max(_BloodScentOutline, _BloodScentTarget * _GlobalBloodScent));
                if (outlineAmt > 0.01h)
                {
                    float2 texel = _MainTex_TexelSize.xy;
                    half aL = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv - float2(texel.x, 0.0)).a;
                    half aR = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv + float2(texel.x, 0.0)).a;
                    half aU = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv + float2(0.0, texel.y)).a;
                    half aD = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv - float2(0.0, texel.y)).a;

                    half neighborMax = max(max(aL, aR), max(aU, aD));
                    half neighborMin = min(min(aL, aR), min(aU, aD));
                    bool onRectBorder = input.uv.x < texel.x * 1.5 || input.uv.x > (1.0 - texel.x * 1.5) ||
                                        input.uv.y < texel.y * 1.5 || input.uv.y > (1.0 - texel.y * 1.5);

                    if (rawTex.a < 0.1h && neighborMax > 0.25h)
                    {
                        return half4(_OutlineColor.rgb * outlineAmt, outlineAmt * input.color.a);
                    }
                    if (rawTex.a >= 0.1h && (neighborMin < 0.1h || onRectBorder))
                    {
                        lit.rgb = lerp(lit.rgb, _OutlineColor.rgb, outlineAmt * 0.55h);
                    }
                }

                if (rawTex.a >= 0.05h && _FlashAmount > 0.001h)
                {
                    lit.rgb = lerp(lit.rgb, _FlashColor.rgb, saturate(_FlashAmount));
                }

                return lit;
            }
            ENDHLSL
        }

        Pass
        {
            Tags { "LightMode" = "NormalsRendering" }

            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

            #pragma vertex NormalsRenderingVertex
            #pragma fragment NormalsRenderingFragment

            #pragma multi_compile_instancing
            #pragma multi_compile _ SKINNED_SPRITE

            struct Attributes
            {
                COMMON_2D_NORMALS_INPUTS
                float4 color : COLOR;
                UNITY_SKINNED_VERTEX_INPUTS
            };

            struct Varyings
            {
                COMMON_2D_NORMALS_OUTPUTS
                half4 color : COLOR;
            };

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Normals2DCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half4 _OutlineColor;
            CBUFFER_END

            Varyings NormalsRenderingVertex(Attributes input)
            {
                UNITY_SKINNED_VERTEX_COMPUTE(input);
                SetUpSpriteInstanceProperties();
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);

                Varyings o = CommonNormalsVertex(input);
                o.color = input.color * _Color * unity_SpriteColor;
                return o;
            }

            half4 NormalsRenderingFragment(Varyings input) : SV_Target
            {
                SetUpSpriteInstanceProperties();
                return CommonNormalsFragment(input, input.color);
            }
            ENDHLSL
        }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" "Queue" = "Transparent" "RenderType" = "Transparent" }

            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

            #pragma vertex UnlitVertex
            #pragma fragment UnlitFragment

            struct Attributes
            {
                COMMON_2D_INPUTS
                half4 color : COLOR;
                UNITY_SKINNED_VERTEX_INPUTS
            };

            struct Varyings
            {
                COMMON_2D_OUTPUTS
                half4 color : COLOR;
            };

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/2DCommon.hlsl"

            #pragma multi_compile_instancing
            #pragma multi_compile _ DEBUG_DISPLAY SKINNED_SPRITE

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half4 _OutlineColor;
            CBUFFER_END

            half _FlashAmount;
            half4 _FlashColor;

            Varyings UnlitVertex(Attributes input)
            {
                UNITY_SKINNED_VERTEX_COMPUTE(input);
                SetUpSpriteInstanceProperties();
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);

                Varyings o = CommonUnlitVertex(input);
                o.color = input.color * _Color * unity_SpriteColor;
                return o;
            }

            half4 UnlitFragment(Varyings input) : SV_Target
            {
                half4 col = CommonUnlitFragment(input, input.color);
                if (col.a >= 0.05h && _FlashAmount > 0.001h)
                {
                    col.rgb = lerp(col.rgb, _FlashColor.rgb, saturate(_FlashAmount));
                }
                return col;
            }
            ENDHLSL
        }
    }
}

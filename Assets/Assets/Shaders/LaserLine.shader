Shader "Custom/LaserLine"
{
    Properties
    {
        [HDR] _Color ("Color", Color) = (1, 0.1, 0.1, 1)
        _Softness ("Edge Softness", Range(0, 8)) = 0
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Source Blend", Float) = 5
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Destination Blend", Float) = 10
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }

        Pass
        {
            Name "LaserLine"
            Blend [_SrcBlend] [_DstBlend]
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Softness;
                half _SrcBlend;
                half _DstBlend;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.color = input.color;
                output.uv = input.uv;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                // v runs across the width of the line from 0 to 1 so this is 0 in the middle and 1 at the edges
                half fromCenter = abs(input.uv.y * 2.0 - 1.0);

                // 1 in the middle and fading to 0 at the edges and raising it to the softness power gives a tighter glow
                // a softness of 0 leaves it at 1 everywhere so the edge is hard
                half falloff = pow(max(saturate(1.0 - fromCenter), 0.0001), _Softness);

                // the hdr color can go above 1 and that is what lets bloom pick it up
                half4 color = _Color * input.color;
                color.a *= falloff;
                return color;
            }
            ENDHLSL
        }
    }
}

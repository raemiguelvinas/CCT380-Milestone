Shader "Custom/ParticleGlow"
{
    Properties
    {
        [HDR] _Color ("Color", Color) = (2, 2, 2, 1)
        _Softness ("Edge Softness", Range(0.1, 8)) = 2
        _Star ("Star Shape", Range(0, 1)) = 0
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Source Blend", Float) = 5
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Destination Blend", Float) = 1
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }

        Pass
        {
            Name "ParticleGlow"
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
                half _Star;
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
                // the quad's uv goes 0 to 1 so this puts 0 in the middle and 1 at the edge in every direction
                half2 p = input.uv * 2.0 - 1.0;
                half r = length(p);

                // a soft round glow that is 1 in the middle and fades to 0 at the edge and a higher softness makes it tighter
                half radial = pow(max(saturate(1.0 - r), 0.0001), _Softness);

                // four thin arms along the horizontal and vertical lines through the middle that fade out toward the edge
                half arm = saturate(1.0 - min(abs(p.x), abs(p.y)) * 12.0);
                half star = saturate(arm * saturate(1.0 - r) + radial * 0.4);

                half shape = lerp(radial, star, _Star);

                // the particle's own color multiplies the material color and the hdr color can go above 1 so bloom picks it up
                half4 color = _Color * input.color;
                color.a *= shape;
                return color;
            }
            ENDHLSL
        }
    }
}

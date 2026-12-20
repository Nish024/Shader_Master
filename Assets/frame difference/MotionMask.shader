Shader "Custom/MotionMaskBlit"
{
    Properties
    {
        _MainTex ("Current Frame", 2D) = "black" {}
        _PrevTex ("Previous Frame", 2D) = "black" {}
        _Threshold ("Threshold", Range(0, 1)) = 0.1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            sampler2D _PrevTex;
            float _Threshold;

            fixed4 frag(v2f_img i) : SV_Target
            {
                float3 curr = tex2D(_MainTex, i.uv).rgb;
                float3 prev = tex2D(_PrevTex, i.uv).rgb;

                float diff = dot(abs(curr - prev), float3(0.299, 0.587, 0.114));
                float mask = step(_Threshold, diff);

                return fixed4(mask, mask, mask, 1.0); // Alpha = 1.0 so it's never transparent
            }
            ENDCG
        }
    }
}
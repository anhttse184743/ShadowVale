Shader "Hidden/ShadowVale/PauseBlur"
{
    Properties
    {
        _MainTex ("Source", 2D) = "white" {}
        [HideInInspector] _BlurDirection ("Direction", Vector) = (0, 0, 0, 0)
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment Blur
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _BlurDirection;

            half4 Blur(v2f_img input) : SV_Target
            {
                float2 direction = _BlurDirection.xy;
                half3 color = tex2D(_MainTex, input.uv).rgb * 0.227027;
                color += tex2D(_MainTex, input.uv + direction * 1.384615).rgb * 0.316216;
                color += tex2D(_MainTex, input.uv - direction * 1.384615).rgb * 0.316216;
                color += tex2D(_MainTex, input.uv + direction * 3.230769).rgb * 0.070270;
                color += tex2D(_MainTex, input.uv - direction * 3.230769).rgb * 0.070270;
                return half4(color, 1);
            }
            ENDCG
        }
    }
}

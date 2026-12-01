Shader "Hidden/ShadowVale/WordmarkTint"
{
    Properties
    {
        _MainTex ("Wordmark", 2D) = "white" {}
        _Bronze ("Bronze", Color) = (0.70, 0.55, 0.29, 1)
        _Gold ("Gold", Color) = (0.91, 0.76, 0.48, 1)
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment TintWordmark
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            half4 _Bronze;
            half4 _Gold;

            half4 TintWordmark(v2f_img input) : SV_Target
            {
                half coverage = tex2D(_MainTex, input.uv).a;
                half height = smoothstep(0.29, 0.77, input.uv.y);
                return half4(lerp(_Bronze.rgb, _Gold.rgb, height), coverage);
            }
            ENDCG
        }
    }
}

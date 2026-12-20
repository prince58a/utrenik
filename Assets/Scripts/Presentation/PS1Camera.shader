Shader "Hidden/Utrennik/PS1Camera"
{
    Properties { _MainTex ("Source", 2D) = "white" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float _PixelSize, _Steps;

            float4 frag(v2f_img input) : SV_Target
            {
                float2 size = _MainTex_TexelSize.zw;
                float2 start = floor(input.uv * size / _PixelSize) * _PixelSize;
                float2 center = (start + min(start + _PixelSize, size)) * 0.5;
                float4 color = tex2D(_MainTex, center / size);
                if (_Steps > 0) color.rgb = floor(color.rgb * _Steps + 0.5) / _Steps;
                return color;
            }
            ENDCG
        }
    }
}

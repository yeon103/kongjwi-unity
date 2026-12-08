Shader "Kongjwi/SoftBackdrop"
{
    Properties
    {
        _MainTex ("Original illustration", 2D) = "white" {}
        _Cached ("Softened illustration", 2D) = "white" {}
        _UseCached ("Use cached image", Float) = 0
        _Radius ("Background softness", Float) = 1.8
        _Direction ("Blur direction", Vector) = (1,0,0,0)
        _ApplyTone ("Subtle background wash", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex, _Cached;
            float4 _MainTex_TexelSize;
            float _UseCached, _Radius, _ApplyTone;
            float4 _Direction;
            struct appdata { float4 vertex:POSITION; float2 uv:TEXCOORD0; float4 color:COLOR; };
            struct v2f { float4 vertex:SV_POSITION; float2 uv:TEXCOORD0; float4 color:COLOR; };
            v2f vert(appdata v)
            {
                v2f o;o.vertex=UnityObjectToClipPos(v.vertex);o.uv=v.uv;o.color=v.color;return o;
            }
            fixed4 frag(v2f i):SV_Target
            {
                if(_UseCached>.5) return tex2D(_Cached,i.uv)*i.color;
                float2 d=_MainTex_TexelSize.xy*_Radius*_Direction.xy;
                fixed4 c=tex2D(_MainTex,i.uv)*.227027;
                c+=(tex2D(_MainTex,i.uv+d*1.384615)+tex2D(_MainTex,i.uv-d*1.384615))*.316216;
                c+=(tex2D(_MainTex,i.uv+d*3.230769)+tex2D(_MainTex,i.uv-d*3.230769))*.070270;
                float grey=dot(c.rgb,float3(.299,.587,.114));
                c.rgb=lerp(c.rgb,lerp(grey.xxx,c.rgb,.86),_ApplyTone);
                c.rgb=lerp(c.rgb,float3(1,.96,.87),.13*_ApplyTone);
                return c;
            }
            ENDCG
        }
    }
}

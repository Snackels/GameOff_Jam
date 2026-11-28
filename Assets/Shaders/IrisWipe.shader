Shader "UI/IrisWipe" {
    Properties {
        [PerRendererData] _MainTex ("Texture", 2D) = "white" {}
        _Color ("Color", Color) = (0, 0, 0, 1)
        _Center ("Center", Vector) = (0.5, 0.5, 0, 0)
        _Radius ("Radius", Float) = 2
        _Aspect ("Aspect", Float) = 1.7778
        _Soft ("Edge Softness", Float) = 0.004
    }
    SubShader {
        Tags { "Queue" = "Overlay" "RenderType" = "Transparent" "IgnoreProjector" = "True" "PreviewType" = "Plane" }
        Cull Off
        ZWrite Off
        ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            fixed4 _Color;
            float4 _Center;
            float _Radius;
            float _Aspect;
            float _Soft;
            v2f vert (appdata v) {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }
            fixed4 frag (v2f i) : SV_Target {
                float2 d = i.uv - _Center.xy;
                d.x *= _Aspect;
                float a = smoothstep(_Radius - _Soft, _Radius, length(d));
                return fixed4(_Color.rgb, _Color.a * a);
            }
            ENDCG
        }
    }
}

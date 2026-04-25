Shader "Screenbound/Default"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Phase ("Phase", float) = 0
        [HideInInspector] _ScaleX ("Scale X", float) = 1
        [HideInInspector] _ScaleY ("Scale Y", float) = 1
        [HideInInspector] _Alpha ("Alpha", float) = 1
        [HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
        [PerRendererData] _AlphaTex ("External Alpha", 2D) = "white" {}
        [PerRendererData] _EnableExternalAlpha ("Enable External Alpha", Float) = 0
    }

    SubShader
    {
        Tags
        { 
            "Queue"="Transparent" 
            "IgnoreProjector"="True" 
            "RenderType"="Transparent" 
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="True"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        Fog { Mode Off }
        Blend One OneMinusSrcAlpha

        Pass
        {
        CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata_t
            {
                float4 vertex   : POSITION;
                float4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex   : SV_POSITION;
                fixed4 color    : COLOR;
                half2 texcoord  : TEXCOORD0;
            };

            fixed4 _Color;
            float _OffsetX, _OffsetY;
            int _FlipX, _FlipY;
            uniform float _Angle;
            uniform float _ScaleX, _ScaleY;

            float4 TransformVertexPivRotScale(float4 vertex, float2 pivot, float2 offset, float degrees, float2 scale)
            {
                // Offset and scale
                float2 v = vertex.xy - pivot + (offset - float2(0.4f, 0.4f));
                v *= scale;
            
                float radians = degrees * UNITY_PI / 180.0;
                float sina = sin(radians);
                float cosa = cos(radians);
            
                // Rotate
                float2 r;
                r.x = v.x * cosa - v.y * sina;
                r.y = v.x * sina + v.y * cosa;

                return float4(r + pivot, vertex.z, vertex.w);
            }

            v2f vert(appdata_t IN)
            {
                v2f OUT;
                float2 pivot = float2(0.5f, 0.5f);
                float2 offset = float2(_OffsetX * _FlipX, _OffsetY * _FlipY);
                float2 scale = float2(_ScaleX, _ScaleY);
                IN.vertex = TransformVertexPivRotScale(IN.vertex, pivot, offset + float2(-0.1f * _FlipX, -0.1f * _FlipY), _Angle, scale);
                OUT.texcoord = IN.texcoord;
                OUT.vertex = UnityObjectToClipPos(IN.vertex);
                OUT.color = IN.color * _Color;
                return OUT;
            }

            sampler2D _MainTex;
            
            float4 _OriginalColors[32];
            float4 _ReplaceColors[32];
            int _ColorCount;
            float _Phase;
            float _Alpha;

            fixed4 frag(v2f IN) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, IN.texcoord);
                c.a *= _Alpha;
                c.rgb *= c.a;

                for (int i = 0; i < _ColorCount; i++)
                {
                    // Needs to be compared to a small-but-not-zero tolerance value, fixes an error where certain colors refuse to comply
                    if (length(c - _OriginalColors[i]) < 0.0000001 && c.a == 1)
                        return fixed4(lerp(_OriginalColors[i].rgb, _ReplaceColors[i].rgb, _ReplaceColors[i].a * _Phase), c.a) * IN.color;
                }

                return c * IN.color;
            }
        ENDCG
        }
    }
}

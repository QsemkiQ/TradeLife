Shader "Custom/SpriteOutline2D"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _OutlineEnabled ("Outline Enabled", Float) = 0
        [HDR] _OutlineColor ("Outline Color", Color) = (1, 0.85, 0.1, 1)
        _OutlineSize ("Outline Size (Pixels)", Range(0, 10)) = 1
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="False"
            "DisableBatching"="True"
        }


        Cull Off
        Lighting Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            fixed4 _Color;
            float _OutlineEnabled;
            fixed4 _OutlineColor;
            float _OutlineSize;

            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color * _Color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, i.uv) * i.color;

                if (_OutlineEnabled > 0.5 && _OutlineSize > 0.0)
                {
                    float outlineAlpha = 0.0;
                    const int directions = 16;

                    for (int d = 0; d < directions; d++)
                    {
                        float angle = d * (6.2831853 / directions);
                        float2 dir = float2(cos(angle), sin(angle));
                        float2 sampleUV = i.uv + dir * _MainTex_TexelSize.xy * _OutlineSize;

                        if (sampleUV.x >= 0.0 && sampleUV.x <= 1.0 && sampleUV.y >= 0.0 && sampleUV.y <= 1.0)
                        {
                            float sampleA = tex2D(_MainTex, sampleUV).a;
                            outlineAlpha = max(outlineAlpha, sampleA);
                        }
                    }

                    // Если пиксель самого спрайта прозрачный, но рядом есть непрозрачный — красим в цвет обводки
                    float isOutline = saturate(outlineAlpha) * (1.0 - step(0.1, c.a));
                    c = lerp(c, _OutlineColor, isOutline);
                }

                return c;
            }
            ENDHLSL
        }
    }
}

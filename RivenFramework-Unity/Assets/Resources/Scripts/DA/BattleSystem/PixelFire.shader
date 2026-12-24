Shader "Custom/PixelFire"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Height ("Flame height (pixels)", Range(1,24)) = 12
        _Flicker ("Raggedness", Range(0,1)) = 0.8
        _NoiseSize ("Flame blob size (pixels)", Range(1,12)) = 4
        _Speed ("Rise speed (pixels per second)", Float) = 20
        _FPS ("Animation frames per second", Float) = 12
        _Inner ("Inner color", Color) = (1, 0.9, 0.35, 1)
        _Middle ("Middle color", Color) = (1, 0.45, 0.05, 1)
        _Outer ("Outer color", Color) = (0.55, 0.08, 0.02, 1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "PreviewType"="Plane" }
        Cull Off ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float _Height, _Flicker, _NoiseSize, _Speed, _FPS;
            fixed4 _Inner, _Middle, _Outer;

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            fixed4 Pixel (float2 p)
            {
                float2 uv = (p + 0.5) * _MainTex_TexelSize.xy;
                if (any(uv < 0) || any(uv > 1)) return 0;
                return tex2Dlod(_MainTex, float4(uv, 0, 0));
            }

            float Hash (float2 p)
            {
                return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453);
            }

            float Noise (float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1,0)), f.x),
                            lerp(Hash(i + float2(0,1)), Hash(i + float2(1,1)), f.x), f.y);
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float2 p = floor(i.uv * _MainTex_TexelSize.zw);

                fixed4 sprite = Pixel(p) * i.color;
                if (sprite.a > 0.5) return sprite;

                float t = fmod(floor(_Time.y * _FPS) / _FPS, 100.0);
                float2 scroll = float2(0, t * _Speed);
                float wobble = round((Noise((p - scroll) / 6) - 0.5) * 4);

                float heat = 0;
                for (int k = 1; k <= 24; k++)
                {
                    if (k > _Height) break;
                    float sway = round(wobble * k / _Height);
                    float fall = 1 - (k - 1) / _Height;
                    heat = max(heat, step(0.5, Pixel(p + float2(sway, -k)).a) * fall);
                }
                for (int x = -3; x <= 3; x++)
                for (int y = -3; y <= 3; y++)
                {
                    float fall = saturate(1 - (length(float2(x, y)) - 1) / 3);
                    heat = max(heat, step(0.5, Pixel(p + float2(x, y)).a) * fall);
                }

                heat -= Noise((p - scroll) / _NoiseSize) * _Flicker;

                fixed4 col = 0;
                if (heat > 0.55) col = _Inner;
                else if (heat > 0.3) col = _Middle;
                else if (heat > 0.05) col = _Outer;
                col.a *= i.color.a;
                return col;
            }
            ENDCG
        }
    }
}
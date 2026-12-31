Shader "Custom/ScorchBar"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)

        [Header(Set by code)]
        _Fill ("Fill", Range(0,1)) = 0.5
        _Vertical ("Vertical", Float) = 0
        _FromEnd ("From End", Float) = 1
        _Rect ("Bar Rect (x y w h)", Vector) = (0,0,100,10)
        _Heat ("Heat (1 = just ignited)", Range(0,1)) = 0
        _Cinder ("Cinder Color", Color) = (0.72,0.2,1,1)

        [Header(Look)]
        _PixelSize ("Pixel Size", Float) = 3
        _AshDark ("Ash Dark", Color) = (0.07,0.05,0.09,1)
        _AshLight ("Ash Light", Color) = (0.2,0.17,0.24,1)
        _FlameCore ("Flame Core", Color) = (1,0.9,1,1)
        _FlameEdge ("Flame Edge", Color) = (0.55,0.1,0.9,1)
        _FlameReach ("Flame Reach (px)", Float) = 14
        _FlameSpeed ("Flame Speed", Float) = 6
        _CinderDensity ("Cinder Density", Range(0,0.3)) = 0.05
        _CinderSpeed ("Cinder Hop Speed", Float) = 2

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }

        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            fixed4 _Color;
            float _Fill, _Vertical, _FromEnd, _Heat;
            float4 _Rect;
            fixed4 _Cinder, _AshDark, _AshLight, _FlameCore, _FlameEdge;
            float _PixelSize, _FlameReach, _FlameSpeed, _CinderDensity, _CinderSpeed;

            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; float2 local : TEXCOORD1; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color * _Color;
                o.local = v.vertex.xy; // canvas space, the same space _Rect is given in
                return o;
            }

            float hash(float2 p)
            {
                return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453);
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 tex = tex2D(_MainTex, i.uv);

                // Everything works on a chunky pixel grid anchored to the bar
                float2 pos = i.local - _Rect.xy;
                float2 cell = floor(pos / _PixelSize);

                // Distance (in pixels) from the burn edge, going into the burnt area
                float2 size = _Rect.zw;
                float along = _Vertical > 0.5 ? pos.y / size.y : pos.x / size.x;
                float length = _Vertical > 0.5 ? size.y : size.x;
                float edge = _FromEnd > 0.5 ? (1 - _Fill) : _Fill;
                float d = (_FromEnd > 0.5 ? (along - edge) : (edge - along)) * length;

                // Ash: dark speckled grain
                float grain = hash(cell);
                fixed3 col = lerp(_AshDark.rgb, _AshLight.rgb, grain * grain);

                // Cinders: sparse pixels that glow and hop upward
                float hop = floor(_Time.y * _CinderSpeed);
                float2 cc = float2(cell.x, cell.y - hop);
                float spark = hash(cc + 17.0);
                float density = _CinderDensity + _Heat * 0.1;
                if (spark > 1.0 - density)
                {
                    float glow = 0.5 + 0.5 * sin(_Time.y * 4.0 + spark * 40.0);
                    col = lerp(col, _Cinder.rgb, 0.4 + 0.6 * glow);
                }

                // Flames: only while hot, licking in from the burn edge
                if (_Heat > 0.001)
                {
                    float n = hash(float2(cell.x, cell.y - floor(_Time.y * _FlameSpeed)));
                    float reach = _FlameReach * _Heat * (0.4 + 0.6 * n);
                    if (d < reach)
                    {
                        float t = saturate(d / max(reach, 0.001));
                        col = t < 0.4 ? _FlameCore.rgb : _FlameEdge.rgb;
                    }
                }

                return fixed4(col, tex.a * i.color.a);
            }
            ENDCG
        }
    }
}
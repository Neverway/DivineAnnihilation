Shader "Custom/ScorchBar"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _PixelSize ("Pixel size (UI units)", Float) = 3
        _Reach ("Flame reach from the burn edge (pixels)", Range(1, 24)) = 7
        _Flicker ("Raggedness", Range(0, 1)) = 0.6
        _NoiseSize ("Flame blob size (pixels)", Range(1, 12)) = 3
        _Speed ("Rise speed (pixels per second)", Float) = 18
        _FPS ("Animation frames per second", Float) = 12
        _Embers ("Ember density", Range(0, 0.5)) = 0.08

        // The colours below are overwritten from the battle manager's Scorch Color
        _Base ("Burnt colour", Color) = (0.08, 0.02, 0.1, 1)
        _Inner ("Inner colour", Color) = (0.97, 0.73, 1, 1)
        _Middle ("Middle colour", Color) = (0.7, 0.2, 1, 1)
        _Outer ("Outer colour", Color) = (0.25, 0.07, 0.35, 1)

        // Set from code by WB_Battle_PartyShelf
        _Fill ("Fill", Range(0, 1)) = 1
        [Toggle] _Vertical ("Bar fills vertically", Float) = 0
        [Toggle] _FromEnd ("Bar fills from the right / top", Float) = 1
        _Rect ("Bar rect in canvas space (xy = min, zw = size)", Vector) = (0, 0, 100, 10)

        [HideInInspector] _StencilComp ("Stencil Comparison", Float) = 8
        [HideInInspector] _Stencil ("Stencil ID", Float) = 0
        [HideInInspector] _StencilOp ("Stencil Operation", Float) = 0
        [HideInInspector] _StencilWriteMask ("Stencil Write Mask", Float) = 255
        [HideInInspector] _StencilReadMask ("Stencil Read Mask", Float) = 255
        [HideInInspector] _ColorMask ("Color Mask", Float) = 15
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

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float2 local : TEXCOORD1; fixed4 color : COLOR; };

            sampler2D _MainTex;
            float _PixelSize, _Reach, _Flicker, _NoiseSize, _Speed, _FPS, _Embers;
            float _Fill, _Vertical, _FromEnd;
            float4 _Rect;
            fixed4 _Base, _Inner, _Middle, _Outer;

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.local = v.vertex.xy;
                o.color = v.color;
                return o;
            }

            float Hash (float2 p)
            {
                return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453);
            }

            float Noise (float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x),
                            lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), f.x), f.y);
            }

            fixed4 frag (v2f i) : SV_Target
            {
                // Snap to a chunky pixel grid anchored to the bar
                float2 size = max(_Rect.zw, 0.0001);
                float2 cell = floor((i.local - _Rect.xy) / _PixelSize);
                float2 n = (cell + 0.5) * _PixelSize / size;

                // How many pixels into the burnt area this is, measured from the burn edge
                float along = _Vertical > 0.5 ? n.y : n.x;
                float barLength = _Vertical > 0.5 ? size.y : size.x;
                float edge = _FromEnd > 0.5 ? 1 - _Fill : _Fill;
                float dist = (_FromEnd > 0.5 ? along - edge : edge - along) * barLength / _PixelSize;
                dist = max(dist, 0);

                float t = fmod(floor(_Time.y * _FPS) / _FPS, 100.0);
                float2 scroll = float2(0, t * _Speed);

                // Flames lick in from the burn edge
                float blob = Noise((cell - scroll) / _NoiseSize);
                float heat = saturate(1 - dist / _Reach) * 1.2 - blob * _Flicker;

                // Embers drift up through the burnt area
                float ember = step(1 - _Embers, Hash(cell - float2(0, floor(t * _Speed * 0.25))));

                fixed4 col = _Base;
                if (ember > 0.5) col = _Middle;
                if (heat > 0.6) col = _Inner;
                else if (heat > 0.3) col = _Middle;
                else if (heat > 0.08) col = _Outer;

                col.a *= tex2D(_MainTex, i.uv).a * i.color.a;
                return col;
            }
            ENDCG
        }
    }
}
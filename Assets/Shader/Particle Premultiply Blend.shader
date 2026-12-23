// Restored premultiplied-alpha particle shader from the legacy export.
Shader "LegacyPort/Particles/Premultiplied" {
Properties {
 _TintColor ("Tint Color", Color) = (1,1,1,1)
 _Color ("Color", Color) = (1,1,1,1)
 _MainTex ("Particle Texture", 2D) = "white" { }
 _InvFade ("Soft Particles Factor", Range(0.01,3)) = 1
}
	SubShader{
		Tags { "Queue" = "Transparent" "IgnoreProjector" = "True" "RenderType" = "Transparent" "PreviewType" = "Plane" }
		Lighting Off
		Cull Off
		ZWrite Off
		Blend One OneMinusSrcAlpha
		ColorMask RGB
		Pass {
		CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "UnityCG.cginc"
		sampler2D _MainTex;
		float4 _MainTex_ST;
		fixed4 _TintColor;
		fixed4 _Color;
		struct appdata_t
		{
			float4 vertex : POSITION;
			fixed4 color : COLOR;
			float2 texcoord : TEXCOORD0;
		};
		struct v2f
		{
			float4 vertex : SV_POSITION;
			fixed4 color : COLOR;
			float2 texcoord : TEXCOORD0;
		};
		v2f vert(appdata_t v)
		{
			v2f o;
			o.vertex = UnityObjectToClipPos(v.vertex);
			o.texcoord = TRANSFORM_TEX(v.texcoord, _MainTex);
			o.color = v.color * _TintColor * _Color;
			return o;
		}
		fixed4 frag(v2f i) : SV_Target
		{
			fixed4 c = tex2D(_MainTex, i.texcoord) * i.color;
			// Premultiply so the additive One / OneMinusSrcAlpha blend is correct.
			c.rgb *= c.a;
			return c;
		}
		ENDCG
		}
	}
	FallBack "Legacy Shaders/Particles/Alpha Blended Premultiply"
}

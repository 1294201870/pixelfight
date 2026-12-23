// Restored additive particle shader. The exported placeholder was opaque
// Lambert, turning every spark/ghost sprite into a solid rectangle.
Shader "LegacyPort/Particles/Additive" {
Properties {
 _TintColor ("Tint Color", Color) = (0.5,0.5,0.5,0.5)
 _Color ("Color", Color) = (1,1,1,1)
 _MainTex ("Particle Texture", 2D) = "white" { }
 _InvFade ("Soft Particles Factor", Range(0.01,3)) = 1
}
	SubShader{
		Tags { "Queue" = "Transparent" "IgnoreProjector" = "True" "RenderType" = "Transparent" "PreviewType" = "Plane" }
		Lighting Off
		Cull Off
		ZWrite Off
		Blend SrcAlpha One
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
			return tex2D(_MainTex, i.texcoord) * i.color;
		}
		ENDCG
		}
	}
	FallBack "Legacy Shaders/Particles/Additive"
}

// Restored mobile additive particle shader (texture multiplied by vertex colour).
Shader "LegacyPort/Mobile/Particles/Additive" {
Properties {
 _MainTex ("Particle Texture", 2D) = "white" { }
 _TintColor ("Tint Color (unused)", Color) = (0.5,0.5,0.5,0.5)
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
			o.color = v.color;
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

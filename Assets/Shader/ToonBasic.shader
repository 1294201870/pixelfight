// Restored legacy toon-coloured material used by the hit/blood particles.
// Particle prefabs recolour this material at runtime via material.color.
Shader "LegacyPort/ToonBasic" {
Properties {
 _Color ("Main Color", Color) = (0.5,0.5,0.5,1)
 _MainTex ("Base (RGB)", 2D) = "white" { }
 _ToonShade ("ToonShader Cubemap(RGB)", CUBE) = "" { }
}
	SubShader{
		Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "IgnoreProjector" = "True" }
		LOD 200
		Cull Off
		Lighting Off
		ZWrite Off
		Blend SrcAlpha OneMinusSrcAlpha
		Pass {
		CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "UnityCG.cginc"
		sampler2D _MainTex;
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
			o.texcoord = v.texcoord;
			o.color = v.color * _Color;
			return o;
		}
		fixed4 frag(v2f i) : SV_Target
		{
			return tex2D(_MainTex, i.texcoord) * i.color;
		}
		ENDCG
		}
	}
}

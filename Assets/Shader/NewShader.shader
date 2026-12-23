// Restored pixel-sprite shader used by Sprite_LF.mat (main sprite overlay and
// ghosting effects).  A SpriteRenderer supplies the texture and tint through
// the vertex colour, so both must be used here.
Shader "LegacyPort/SpriteLF" {
Properties {
 _MainTex ("MainTex", 2D) = "white" { }
 _TintColor ("Tint Color", Color) = (1,1,1,1)
 [HideInInspector]  _Cutoff ("Alpha cutoff", Range(0,1)) = 0.0
}
	SubShader{
		Tags { "Queue" = "Transparent+1" "RenderType" = "Transparent" "IgnoreProjector" = "True" "PreviewType" = "Plane" "CanUseSpriteAtlas" = "True" }
		Cull Off
		Lighting Off
		ZWrite Off
		// Sprite2 is an additive highlight duplicate drawn over the tinted main
		// sprite. Alpha-blending it as an opaque copy washed out the colour tint.
		Blend SrcAlpha One
		Pass {
		CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "UnityCG.cginc"
		sampler2D _MainTex;
		fixed4 _TintColor;
		float _Cutoff;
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
			// Sprite_LF.mat contains a leftover black _Color property from the
			// shader export. The original sprite shader only exposed _TintColor;
			// the per-renderer SpriteRenderer.color arrives through vertex colour.
			o.color = v.color * _TintColor;
			return o;
		}
		fixed4 frag(v2f i) : SV_Target
		{
			fixed4 c = tex2D(_MainTex, i.texcoord) * i.color;
			clip(c.a - _Cutoff);
			return c;
		}
		ENDCG
		}
	}
}

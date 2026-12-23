// Restored shader for the legacy "Standard" material export.
// The AssetRipper placeholder ignored vertex colours and transparency, which
// broke the transparent red "New Material" and the scene's default material.
Shader "LegacyPort/Standard" {
Properties {
 _Color ("Color", Color) = (1,1,1,1)
 _MainTex ("Albedo", 2D) = "white" { }
 _Cutoff ("Alpha Cutoff", Range(0,1)) = 0.5
 _Glossiness ("Smoothness", Range(0,1)) = 0.5
 _Metallic ("Metallic", Range(0,1)) = 0
 _EmissionColor ("Emission", Color) = (0,0,0,1)
 _EmissionMap ("Emission", 2D) = "white" { }
}
	SubShader{
		Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "IgnoreProjector" = "True" }
		LOD 200
		CGPROGRAM
#pragma surface surf Lambert alpha:fade
#pragma target 3.0
		sampler2D _MainTex;
		fixed4 _Color;
		fixed4 _EmissionColor;
		struct Input
		{
			float2 uv_MainTex;
			fixed4 color : COLOR;
		};
		void surf(Input IN, inout SurfaceOutput o)
		{
			fixed4 c = tex2D(_MainTex, IN.uv_MainTex) * _Color * IN.color;
			o.Albedo = c.rgb;
			o.Emission = _EmissionColor.rgb * c.rgb;
			o.Alpha = c.a;
		}
		ENDCG
	}
	FallBack "Diffuse"
}

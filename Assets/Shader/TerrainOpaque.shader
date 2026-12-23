// Opaque legacy Standard-surface replacement for the white/grey blockout
// materials used by the terrain cubes.  The old exported Standard shader was
// forced through alpha:fade for every material, so the vertex-colour alpha of
// the terrain meshes made the mountains translucent and tinted over the sky.
Shader "LegacyPort/StandardOpaque" {
Properties {
 _Color ("Color", Color) = (1,1,1,1)
 _MainTex ("Albedo", 2D) = "white" { }
 _EmissionColor ("Emission", Color) = (0,0,0,1)
 _EmissionMap ("Emission", 2D) = "white" { }
}
	SubShader{
		Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
		LOD 200
		CGPROGRAM
#pragma surface surf Lambert
#pragma target 3.0
		sampler2D _MainTex;
		sampler2D _EmissionMap;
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
			o.Emission = _EmissionColor.rgb * tex2D(_EmissionMap, IN.uv_MainTex).rgb;
			o.Alpha = 1.0;
		}
		ENDCG
	}
	FallBack "Diffuse"
}

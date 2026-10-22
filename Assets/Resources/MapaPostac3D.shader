Shader "MojOgrodek/Mapa Postac3D"
{
 // Postać 3D na mapie (21.10.2026, Tools/Postacie3D): kolor z 4 widoków konceptu (atlas 2×2) według UV rzutów
 // i wag widoków z wierzchołka (kolor RGBA = przód, lewy, tył, prawy), łagodne światło z lewej u góry (rysunek ma już
 // swoje cieniowanie), kontur #5c3d2e odwróconą bryłą (po postaci, odsunięty w głąb: nie przebija w zagłębieniach)
 // i ton mapy jak MojOgrodek/Mapa Ton (_MapaOdbarwienie, _MapaPogoda).
 // Kolejka Transparent: sortuje się z obiektami mapy (SortingGroup), a ZWrite tylko na potrzeby własnej bryły.
 // Kontur tylko poza sylwetką (stencil, bit 128 ustawiany przez bryłę, 22.10.2026): odwrócona bryła przebijała przez
 // drobne fałdy siatki (ciemne kreski na sukience, fartuchu i kapeluszu) i kładła gruby pas pod rondem na oczy.
 Properties {
  _MainTex ("Atlas widoków", 2D) = "white" {}
  _Kontur ("Grubość konturu (j. modelu)", Float) = 0.009
  _KolorKonturu ("Kolor konturu", Color) = (0.361, 0.239, 0.18, 1)
  _Swiatlo ("Siła światła", Range(0,1)) = 0.28
 }
 SubShader {
  Tags {"Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Opaque"}
  CGINCLUDE
  #include "UnityCG.cginc"
  float4 _MapaPogoda;
  float _MapaOdbarwienie;
  fixed3 ton(fixed3 c)
  {
   float3 pogoda = dot(_MapaPogoda.rgb, 1.0) > 0.0 ? _MapaPogoda.rgb : float3(1.0, 1.0, 1.0);
   c *= pogoda;
   return lerp(c, dot(c, fixed3(0.299, 0.587, 0.114)).xxx, _MapaOdbarwienie);
  }
  ENDCG
  Pass {
   Name "POSTAC"
   Cull Back ZWrite On ZTest LEqual
   Stencil { Ref 128 WriteMask 128 Comp Always Pass Replace }
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   sampler2D _MainTex; float _Swiatlo;
   struct a2v { float4 vertex:POSITION; float3 normal:NORMAL; float4 color:COLOR;
                float2 uv0:TEXCOORD0; float2 uv1:TEXCOORD1; float2 uv2:TEXCOORD2; float2 uv3:TEXCOORD3; };
   struct v2f { float4 pos:SV_POSITION; float4 w:COLOR; float4 uvA:TEXCOORD0; float4 uvB:TEXCOORD1; float3 n:TEXCOORD2; };
   v2f vert(a2v v)
   {
    v2f o; o.pos = UnityObjectToClipPos(v.vertex);
    o.w = v.color; o.uvA = float4(v.uv0, v.uv1); o.uvB = float4(v.uv2, v.uv3);
    o.n = UnityObjectToWorldNormal(v.normal);
    return o;
   }
   fixed4 frag(v2f i) : SV_Target
   {
    float4 w = i.w / max(1e-4, dot(i.w, 1.0));
    fixed3 c = tex2D(_MainTex, i.uvA.xy).rgb * w.x + tex2D(_MainTex, i.uvA.zw).rgb * w.y
             + tex2D(_MainTex, i.uvB.xy).rgb * w.z + tex2D(_MainTex, i.uvB.zw).rgb * w.w;
    // Światło z lewej u góry, od strony kamery (jak na zdjęciu mapy); rysunek ma własne cienie, więc tylko lekko.
    float3 L = normalize(float3(-0.55, 0.7, -0.45));
    float d = saturate(dot(normalize(i.n), L));
    c *= lerp(1.0, 0.82 + 0.3 * d, _Swiatlo);
    return fixed4(ton(c), 1);
   }
   ENDCG
  }
  Pass {
   Name "KONTUR"
   Cull Front ZWrite On ZTest LEqual Offset 1, 2
   Stencil { Ref 128 ReadMask 128 Comp NotEqual }
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   float _Kontur; fixed4 _KolorKonturu;
   struct a2v { float4 vertex:POSITION; float3 normal:NORMAL; };
   struct v2f { float4 pos:SV_POSITION; };
   v2f vert(a2v v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex + float4(normalize(v.normal) * _Kontur, 0)); return o; }
   fixed4 frag(v2f i) : SV_Target { return fixed4(ton(_KolorKonturu.rgb), 1); }
   ENDCG
  }
 }
}

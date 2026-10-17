Shader "MojOgrodek/Mapa Ton"
{
 // Zwykły sprite mapy (podłoże, runo lasu, ziemia i rośliny rabat, postacie, efekty) z tym samym
 // tonem co wycinki zdjęcia (MojOgrodek/Mapa Wiatr): odbarwienie _MapaOdbarwienie i pogoda _MapaPogoda.
 // Kolor SpriteRenderer.color działa jak w Sprites/Default. Nieustawione globalne = bez zmian.
 Properties { [PerRendererData] _MainTex ("Sprite",2D)="white" {} }
 SubShader {
  Tags {"Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True"}
  Cull Off Lighting Off ZWrite Off Blend One OneMinusSrcAlpha
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 2.0
   #include "UnityCG.cginc"
   sampler2D _MainTex;
   float4 _MapaPogoda;
   float _MapaOdbarwienie;
   struct appdata { float4 vertex:POSITION; float4 color:COLOR; float2 uv:TEXCOORD0; };
   struct v2f { float4 pos:SV_POSITION; fixed4 color:COLOR; float2 uv:TEXCOORD0; };
   v2f vert(appdata v)
   {
    v2f o;
    o.pos = UnityObjectToClipPos(v.vertex);
    // Pogoda nieustawiona (0) = bez przyciemnienia.
    float3 pogoda = dot(_MapaPogoda.rgb, 1.0) > 0.0 ? _MapaPogoda.rgb : float3(1.0, 1.0, 1.0);
    o.color = fixed4(v.color.rgb * pogoda, v.color.a);
    o.uv = v.uv;
    return o;
   }
   fixed4 frag(v2f i) : SV_Target
   {
    fixed4 c = tex2D(_MainTex, i.uv) * i.color;
    c.rgb = lerp(c.rgb, dot(c.rgb, fixed3(0.299, 0.587, 0.114)).xxx, _MapaOdbarwienie);
    c.rgb *= c.a;
    return c;
   }
   ENDCG
  }
 }
}

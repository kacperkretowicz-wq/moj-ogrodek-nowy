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
   float4 _MapaEfektyCzasQA;
   float _MapaChmurySila;
   struct appdata { float4 vertex:POSITION; float4 color:COLOR; float2 uv:TEXCOORD0; };
   struct v2f { float4 pos:SV_POSITION; fixed4 color:COLOR; float2 uv:TEXCOORD0; float4 oblok:TEXCOORD1; };
   // Affine world-to-ellipse coordinates interpolate exactly across separate sprite quads.
   // Only dot/saturate/cubic run per fragment; drift and wrapping run per vertex.
   float4 chmury(float2 w)
   {
    float czas = lerp(_Time.y, _MapaEfektyCzasQA.y, _MapaEfektyCzasQA.x);
    float x0 = frac(czas / 520.0 + 0.42) * 30.0 - 15.0;
    float x1 = frac(czas / 670.0 + 0.62) * 32.0 - 16.0;
    return float4((w - float2(x0, 3.2 + x0 * 0.18)) / float2(4.6, 2.9),
                  (w - float2(x1, -4.0 - x1 * 0.14)) / float2(4.1, 2.5));
   }
   float cien(float4 p)
   {
    float a = saturate(1.0 - dot(p.xy, p.xy));
    float b = saturate(1.0 - dot(p.zw, p.zw));
    a = a * a * (3.0 - 2.0 * a);
    b = b * b * (3.0 - 2.0 * b);
    return 1.0 - min(_MapaChmurySila, 0.08) * max(a, b);
   }

   v2f vert(appdata v)
   {
    v2f o;
    o.pos = UnityObjectToClipPos(v.vertex);
    // Pogoda nieustawiona (0) = bez przyciemnienia.
    float3 pogoda = dot(_MapaPogoda.rgb, 1.0) > 0.0 ? _MapaPogoda.rgb : float3(1.0, 1.0, 1.0);
    o.color = fixed4(v.color.rgb * pogoda, v.color.a);
    o.uv = v.uv;
    o.oblok = chmury(mul(unity_ObjectToWorld, v.vertex).xy);
    return o;
   }
   fixed4 frag(v2f i) : SV_Target
   {
    fixed4 c = tex2D(_MainTex, i.uv) * i.color;
    c.rgb = lerp(c.rgb, dot(c.rgb, fixed3(0.299, 0.587, 0.114)).xxx, _MapaOdbarwienie);
    c.rgb *= cien(i.oblok);
    c.rgb *= c.a;
    return c;
   }
   ENDCG
  }
 }
}

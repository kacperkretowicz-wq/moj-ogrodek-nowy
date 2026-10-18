Shader "MojOgrodek/Mapa Wiatr"
{
 // Sprite'y mapy z jedną afiniczną deformacją całej kępy od wspólnej podstawy pnia.
 // Batching sprite'ów przelicza wierzchołki do świata, więc „object space” nie przeżywa
 // łączenia. Dlatego wspólne parametry kępy przekazuje kolor wierzchołka
 // (SpriteRenderer.color), ustawiany w C# przez MapaWiatr.Koduj:
 //   R,G = Y podstawy (12 bit, -20..20) + wysokość korony (4 bit, 0,2..3,2),
 //   B = jasność, A = faza (5 bit) + amplituda (3 bit; 0 = bez wiatru).
 // Wspolny material bazowy; tylko trzy oszklone budowle maja wariant z maska szyby.
 Properties {
  [PerRendererData] _MainTex ("Sprite",2D)="white" {}
  _MapaDotykBlask ("Cieply blask dotyku", Range(0,0.2))=0
  _MapaSzkloRect ("Atlas szyby",Vector)=(0,0,1,1)
  _MapaSzkloOkno ("Wnetrze szyby",Vector)=(0.5,0.5,1,1)
  _MapaSzkloCykl ("Cykl szyby",Vector)=(14,0,0,0)
 }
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
   // Globalne (Shader.SetGlobal*): siła wiatru w jednostkach świata na wysokości odniesienia,
   // porywy i pogoda (przyciemnienie podczas deszczu).
   float4 _MapaCzasQA; // x=1: deterministyczny czas y dla renderow QA (domyslnie 0).
   float _MapaWiatrSila;
   float _MapaWiatrWysokosc;
   float4 _MapaPogoda;
   // Stonowanie kolorów mapy (0 = kolory zdjęcia, 0,25 = o 25% mniej nasycone); MapaWiatr.odbarwienie.
   float _MapaOdbarwienie;
   float _MapaDotykBlask;
   float4 _MapaSzkloRect, _MapaSzkloOkno, _MapaSzkloCykl;
   float4 _MapaEfektyCzasQA; // independent of the wind comparison clock
   float _MapaSzkloCzas; // shared with CPU material selection in Camera.onPreCull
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
    float3 w = mul(unity_ObjectToWorld, v.vertex).xyz;
    float hi = floor(v.color.r * 255.0 + 0.5);
    float lo = floor(v.color.g * 255.0 + 0.5);
    float rg = hi * 256.0 + lo;
    float podstawa = floor(rg / 16.0) / 4095.0 * 40.0 - 20.0;
    float wysokosc = (fmod(rg, 16.0) + 1.0) * 0.2;
    float a = floor(v.color.a * 255.0 + 0.5);
    float faza = floor(a / 8.0) / 32.0 * 6.2831853;
    float amplituda = fmod(a, 8.0) * 0.25;
    float czas = lerp(_Time.y, _MapaCzasQA.y, _MapaCzasQA.x);
    float poryw = 0.65 + 0.35 * sin(czas * 0.37 + faza);
    float s = sin(czas * 1.6 + faza) + 0.35 * sin(czas * 2.9 + faza * 2.0);
    // Przesunięcie jest liniowe w worldY, a oscylacja wspólna dla całej kępy.
    // Każdy quad interpoluje zatem identyczne przemieszczenie na granicach wycinków.
    // Kwadrat, clamp wysokości lub sin(worldX) dałyby różne wyniki interpolacji
    // dla różnych prostokątów sprite'ów, nawet ze wspólną podstawą i fazą.
    w.x += s * poryw * _MapaWiatrSila * amplituda * (w.y - podstawa) / wysokosc;
    o.pos = mul(UNITY_MATRIX_VP, float4(w, 1.0));
    float jasnosc = v.color.b;
    o.color = fixed4(jasnosc * _MapaPogoda.rgb, 1.0);
    o.uv = v.uv;
    o.oblok = chmury(w.xy);
    return o;
   }
   fixed4 frag(v2f i) : SV_Target
   {
    fixed4 zrodlo = tex2D(_MainTex, i.uv);
    fixed4 c = zrodlo;
    c.rgb *= i.color.rgb;
    c.rgb = lerp(c.rgb, dot(c.rgb, fixed3(0.299, 0.587, 0.114)).xxx, _MapaOdbarwienie);
    c.rgb *= cien(i.oblok);
    if (_MapaSzkloCykl.z > 0.0)
    {
     float2 lokalne = (i.uv - _MapaSzkloRect.xy) * _MapaSzkloRect.zw;
     float2 q = (lokalne - _MapaSzkloOkno.xy) * _MapaSzkloOkno.zw;
     float maska = saturate(1.0 - dot(q, q));
     float faza = (frac((_MapaSzkloCzas + _MapaSzkloCykl.y) / _MapaSzkloCykl.x) - 0.5) * _MapaSzkloCykl.x;
     float puls = saturate(1.0 - abs(faza) / 0.32);
     float pas = saturate(1.0 - abs(q.x * 0.55 + q.y * 0.45 - faza * 3.0) * 3.5);
     // White/grey frame pixels and warm wooden frames cannot receive the highlight.
     float szklo = saturate((zrodlo.b - zrodlo.r - 0.02) * 30.0);
     float slonce = saturate((_MapaPogoda.r - 0.82) / 0.18);
     float blask = maska * maska * puls * puls * pas * szklo * slonce * _MapaSzkloCykl.z;
     c.rgb += fixed3(0.13, 0.15, 0.17) * blask;
    }
    c.rgb *= 1.0 + clamp(_MapaDotykBlask, 0.0, 0.2) * fixed3(1.0, 0.74, 0.38);
    c.rgb *= c.a;
    return c;
   }
   ENDCG
  }
 }
}

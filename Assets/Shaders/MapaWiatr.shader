Shader "MojOgrodek/Mapa Wiatr"
{
 // Sprite'y mapy (wycinki zdjęcia) z kołysaniem od pivota (podstawy pnia).
 // Batching sprite'ów przelicza wierzchołki do świata, więc „object space” nie przeżywa
 // łączenia. Dlatego wysokość podstawy obiektu i jego fazę przekazuje kolor wierzchołka
 // (SpriteRenderer.color), ustawiany w C# przez MapaWiatr.Koduj:
 //   R,G = Y podstawy w świecie (16 bit, zakres -20..20), B = jasność (ton/przygaszenie),
 //   A = faza wiatru (0 = obiekt nie kołysze się: domy, płoty, tabliczki).
 // Jeden materiał dla wszystkich obiektów mapy = te same paczki rysowania co przed zmianą.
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
   // Globalne (Shader.SetGlobal*): siła wiatru w jednostkach świata na wysokości odniesienia,
   // porywy i pogoda (przyciemnienie podczas deszczu).
   float _MapaWiatrSila;
   float _MapaWiatrWysokosc;
   float4 _MapaPogoda;
   // Stonowanie kolorów mapy (0 = kolory zdjęcia, 0,25 = o 25% mniej nasycone); MapaWiatr.odbarwienie.
   float _MapaOdbarwienie;
   struct appdata { float4 vertex:POSITION; float4 color:COLOR; float2 uv:TEXCOORD0; };
   struct v2f { float4 pos:SV_POSITION; fixed4 color:COLOR; float2 uv:TEXCOORD0; };
   v2f vert(appdata v)
   {
    v2f o;
    float3 w = mul(unity_ObjectToWorld, v.vertex).xyz;
    float hi = floor(v.color.r * 255.0 + 0.5);
    float lo = floor(v.color.g * 255.0 + 0.5);
    float podstawa = (hi * 256.0 + lo) / 65535.0 * 40.0 - 20.0;
    float faza = v.color.a;
    float h = max(0.0, w.y - podstawa);
    float k = saturate(h / max(0.05, _MapaWiatrWysokosc));
    // Pień stoi, korona się kołysze: przesunięcie rośnie z kwadratem wysokości nad pivotem.
    float poryw = 0.65 + 0.35 * sin(_Time.y * 0.37 + podstawa * 0.21 + w.x * 0.05);
    float s = sin(_Time.y * 1.6 + faza * 6.2832 + podstawa * 1.7) + 0.35 * sin(_Time.y * 2.9 + faza * 11.0);
    float waga = step(0.001, faza);
    w.x += s * poryw * _MapaWiatrSila * k * k * waga;
    o.pos = mul(UNITY_MATRIX_VP, float4(w, 1.0));
    float jasnosc = v.color.b;
    o.color = fixed4(jasnosc * _MapaPogoda.rgb, 1.0);
    o.uv = v.uv;
    return o;
   }
   fixed4 frag(v2f i) : SV_Target
   {
    fixed4 c = tex2D(_MainTex, i.uv);
    c.rgb *= i.color.rgb;
    c.rgb = lerp(c.rgb, dot(c.rgb, fixed3(0.299, 0.587, 0.114)).xxx, _MapaOdbarwienie);
    c.rgb *= c.a;
    return c;
   }
   ENDCG
  }
 }
}

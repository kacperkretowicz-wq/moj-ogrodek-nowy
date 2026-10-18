Shader "MojOgrodek/Mapa Strumien"
{
 // Płynący strumień i staw na mapie: nakładka nad podłożem ze zdjęcia.
 // _MainTex (Tools/Mapa/zycie.py → Assets/Art/Mapa/Zycie/strumien.png):
 //   A = maska widocznej wody, R,G = kierunek nurtu w świecie (x, y) * 0,5 + 0,5.
 // Jasne smugi i zmarszczki przesuwają się wzdłuż nurtu (dwie fazy mapy przepływu, bez skoków).
 // Sprite ma siatkę „Tight”, więc fragmenty liczą się tylko nad wodą.
 Properties { [PerRendererData] _MainTex ("Maska wody",2D)="white" {} _Sila("Siła połysku",Float)=0.42 _Tempo("Tempo",Float)=0.22 }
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
   float _Sila, _Tempo;
   float4 _MapaPogoda;
   float _MapaOdbarwienie;
   float4 _MapaEfektyCzasQA;
   float _MapaChmurySila;
   struct appdata { float4 vertex:POSITION; float2 uv:TEXCOORD0; };
   struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float2 w:TEXCOORD1; float4 oblok:TEXCOORD2; };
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

   v2f vert(appdata v) { v2f o; float4 w = mul(unity_ObjectToWorld, v.vertex); o.pos = mul(UNITY_MATRIX_VP, w); o.uv = v.uv; o.w = w.xy; o.oblok = chmury(w.xy); return o; }
   float hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
   float szum(float2 p)
   {
    float2 i = floor(p), f = frac(p);
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(hash(i), hash(i + float2(1, 0)), f.x), lerp(hash(i + float2(0, 1)), hash(i + float2(1, 1)), f.x), f.y);
   }
   float fale(float2 w, float2 d, float przes)
   {
    float2 n = float2(-d.y, d.x);
    // Współrzędne wzdłuż i w poprzek nurtu: smugi wydłużone z prądem.
    float2 q = float2(dot(w, d) * 7.0, dot(w, n) * 22.0);
    q.x -= przes;
    return szum(q) * 0.65 + szum(q * 2.13 + 3.1) * 0.35;
   }
   fixed4 frag(v2f i) : SV_Target
   {
    fixed4 m = tex2D(_MainTex, i.uv);
    if (m.a < 0.02) return 0;
    float2 d = m.rg * 2.0 - 1.0;
    float dl = length(d);
    d = dl > 0.01 ? d / dl : float2(0, -1);
    float t = _Time.y * _Tempo;
    float f0 = frac(t), f1 = frac(t + 0.5);
    float a0 = fale(i.w, d, f0 * 6.0);
    float a1 = fale(i.w + 0.37, d, f1 * 6.0);
    float wg = abs(1.0 - 2.0 * f0);
    float n = lerp(a0, a1, wg);
    float jasne = smoothstep(0.58, 0.82, n);
    float ciemne = 1.0 - smoothstep(0.12, 0.34, n);
    float3 kolor = lerp(float3(0.18, 0.42, 0.72), float3(1.0, 1.0, 1.0), jasne);
    float alfa = (jasne * _Sila + ciemne * 0.12) * m.a;
    kolor = lerp(kolor, dot(kolor, float3(0.299, 0.587, 0.114)).xxx, _MapaOdbarwienie);
    kolor *= _MapaPogoda.rgb * cien(i.oblok);
    return fixed4(kolor * alfa, alfa);
   }
   ENDCG
  }
 }
}

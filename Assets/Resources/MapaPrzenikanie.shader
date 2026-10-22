Shader "MojOgrodek/Mapa Przenikanie"
{
 Properties { _MainTex ("Nowa faza",2D)="white" {} _PreviousTex ("Poprzednia faza",2D)="white" {} }
 SubShader {
  Tags {"Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane"}
  Cull Off Lighting Off ZWrite Off Blend One OneMinusSrcAlpha
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 2.0
   #include "UnityCG.cginc"
   sampler2D _MainTex, _PreviousTex;
   float _Blend, _Glint, _GlintPosition;
   float4 _MapaPogoda, _MapaEfektyCzasQA;
   float _MapaOdbarwienie, _MapaChmurySila;
   struct appdata { float4 vertex:POSITION; float4 color:COLOR; float2 uv:TEXCOORD0; float2 oldUv:TEXCOORD1; float2 mask:TEXCOORD2; float2 oldMask:TEXCOORD3; };
   struct v2f { float4 pos:SV_POSITION; fixed4 color:COLOR; float2 uv:TEXCOORD0; float2 oldUv:TEXCOORD1; float2 mask:TEXCOORD2; float2 oldMask:TEXCOORD3; float4 oblok:TEXCOORD4; };
   float4 chmury(float2 w)
   {
    float czas = lerp(_Time.y, _MapaEfektyCzasQA.y, _MapaEfektyCzasQA.x);
    float x0 = frac(czas / 520.0 + 0.42) * 30.0 - 15.0;
    float x1 = frac(czas / 670.0 + 0.62) * 32.0 - 16.0;
    return float4((w - float2(x0, 3.2 + x0 * 0.18)) / float2(4.6, 2.9), (w - float2(x1, -4.0 - x1 * 0.14)) / float2(4.1, 2.5));
   }
   float cien(float4 p)
   {
    float a = saturate(1.0 - dot(p.xy,p.xy)), b = saturate(1.0 - dot(p.zw,p.zw));
    a = a*a*(3.0-2.0*a); b = b*b*(3.0-2.0*b);
    return 1.0 - min(_MapaChmurySila,0.08)*max(a,b);
   }
   v2f vert(appdata v)
   {
    v2f o; o.pos = UnityObjectToClipPos(v.vertex);
    float3 pogoda = dot(_MapaPogoda.rgb,1.0)>0.0 ? _MapaPogoda.rgb : float3(1,1,1);
    o.color = fixed4(v.color.rgb*pogoda,v.color.a);
    o.uv=v.uv; o.oldUv=v.oldUv; o.mask=v.mask; o.oldMask=v.oldMask;
    o.oblok=chmury(mul(unity_ObjectToWorld,v.vertex).xy); return o;
   }
   float wewnatrz(float2 p) { return step(0,p.x)*step(p.x,1)*step(0,p.y)*step(p.y,1); }
   fixed4 frag(v2f i):SV_Target
   {
    fixed4 a=tex2D(_PreviousTex,i.oldUv), b=tex2D(_MainTex,i.uv);
    a.a*=wewnatrz(i.oldMask); b.a*=wewnatrz(i.mask);
    // Mieszanie premultiplied: na brzegu faz nie powstaje ciemna obwodka.
    a.rgb*=a.a; b.rgb*=b.a;
    fixed4 c=lerp(a,b,_Blend);
    // Krotki, cieply blik jedynie w jasnych czesciach. Ciemny kontur pozostaje.
    float jasnosc=dot(c.rgb/max(c.a,0.001),float3(0.299,0.587,0.114));
    float pas=saturate(1.0-abs(i.mask.x+i.mask.y*0.3-_GlintPosition)*12.0);
    float blik=_Glint*pas*smoothstep(0.45,0.75,jasnosc)*smoothstep(0.25,0.6,i.mask.y);
    c.rgb=lerp(c.rgb,float3(1.0,0.96,0.82)*c.a,blik*0.18);
    c.rgb*=i.color.rgb;
    c.rgb=lerp(c.rgb,dot(c.rgb,float3(0.299,0.587,0.114)).xxx,_MapaOdbarwienie);
    c.rgb*=cien(i.oblok)*i.color.a; c.a*=i.color.a;
    return c;
   }
   ENDCG
  }
 }
}

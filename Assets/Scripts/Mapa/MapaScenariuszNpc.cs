#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace Ember.Mapa
{
    public sealed partial class MapaScenariusz
    {
        IEnumerator SprawdzSzkieletyNpc(MapaKamera kam,Camera cam)
        {
            var postacie=FindObjectsByType<MapaNpc>(FindObjectsSortMode.None);
            Array.Sort(postacie,(a,b)=>string.CompareOrdinal(a.wzor,b.wzor));
            Sprawdz(postacie.Length==3,"Trzej autonomiczni mieszkańcy mają osobny odbiór szkieletu");
            bool gotowe=postacie.Length==3;
            foreach(var n in postacie)
            {
                bool ma=n.Szkielet&&n.Szkielet.Gotowy&&n.Szkielet.LiczbaKosci==15&&n.Szkielet.LiczbaSkor==6;
                Sprawdz(ma,n.wzor+": rzeczywiste 15 kości i 6 SpriteSkin, bez zastąpienia starym chodem");
                gotowe &= ma;
            }
            if(!gotowe)yield break;
            int liczba=postacie.Length;
            var probki=new int[liczba];var podpory=new int[liczba];
            var minK=new float[liczba];var maxK=new float[liczba];var kotwica=new float[liczba];
            var rozciagniecie=new float[liczba];var zgiecie=new float[liczba];var skok=new float[liczba];
            for(int i=0;i<liczba;i++){minK[i]=float.PositiveInfinity;maxK[i]=float.NegativeInfinity;rozciagniecie[i]=1f;}
            float koniec=Time.realtimeSinceStartup+12f;
            while(Time.realtimeSinceStartup<koniec)
            {
                yield return null;
                for(int i=0;i<liczba;i++)
                {
                    var n=postacie[i];var s=n.Szkielet;
                    if(!n.Idzie||n.Obraca||s.UdzialChodu<.99f)continue;
                    probki[i]++;
                    minK[i]=Mathf.Min(minK[i],s.ZgiecieLewegoKolana);maxK[i]=Mathf.Max(maxK[i],s.ZgiecieLewegoKolana);
                    zgiecie[i]=Mathf.Max(zgiecie[i],Mathf.Max(s.ZgiecieLewegoKolana,s.ZgieciePrawegoKolana));
                    rozciagniecie[i]=Mathf.Max(rozciagniecie[i],Mathf.Max(s.RozciagniecieLewegoUda,
                        Mathf.Max(s.RozciagniecieLewegoPodudzia,Mathf.Max(s.RozciagnieciePrawegoUda,s.RozciagnieciePrawegoPodudzia))));
                    skok[i]=Mathf.Max(skok[i],Mathf.Max(s.PrzesuniecieLewejStopy,s.PrzesunieciePrawejStopy));
                    if(s.LewaStopaPodparta){podpory[i]++;kotwica[i]=Mathf.Max(kotwica[i],s.BladLewejKotwicy);}
                    if(s.PrawaStopaPodparta){podpory[i]++;kotwica[i]=Mathf.Max(kotwica[i],s.BladPrawejKotwicy);}
                }
            }
            for(int i=0;i<liczba;i++)
            {
                string opis=postacie[i].wzor;
                Sprawdz(probki[i]>=10&&maxK[i]-minK[i]>4f,opis+": poruszają się prawdziwe kolana, próbek "+probki[i]+", zakres "+(maxK[i]-minK[i]));
                Sprawdz(podpory[i]>0&&kotwica[i]<.0001f,opis+": nieruchomy kontakt stopy, podpór "+podpory[i]+", błąd "+kotwica[i]);
                Sprawdz(rozciagniecie[i]<1.0001f&&zgiecie[i]<=115.1f,opis+": stałe długości nóg i ograniczony kąt kolana");
                raport.AppendLine(opis+": największy krok stopy między próbkami "+skok[i]);
            }
            foreach(var n in postacie)
            {
                kam.PokazPunkt(n.PozycjaPodstawy+Vector2.up*n.wysokosc*.5f,kam.najblizej);
                yield return new WaitForSeconds(.5f);
                Kadr(cam,"npc-"+n.wzor+"-widok-gry");
#if UNITY_EDITOR
                yield return NeutralnySzkieletGpu(n,kam,cam);
#endif
            }
        }

#if UNITY_EDITOR
        IEnumerator NeutralnySzkieletGpu(MapaNpc npc,MapaKamera kam,Camera cam)
        {
            var s=npc.Szkielet;var obrazy=npc.Postac.GetComponentsInChildren<SpriteRenderer>(true);
            var warstwy=new int[obrazy.Length];for(int i=0;i<obrazy.Length;i++)warstwy[i]=obrazy[i].gameObject.layer;
            var anim=npc.Postac.GetComponent<Animator>();
            int stan=0;float czasStanu=0f;
            if(anim){var info=anim.GetCurrentAnimatorStateInfo(0);stan=info.fullPathHash;czasStanu=info.normalizedTime;}
            bool npcWl=npc.enabled,rigWl=s.enabled,kameraWl=kam.enabled;
            float czas=Time.timeScale,tempo=anim?anim.speed:1f,rozmiar=cam.orthographicSize;
            Vector3 pozycja=cam.transform.position;int maska=cam.cullingMask;
            Color tlo=cam.backgroundColor;var clear=cam.clearFlags;
            try
            {
                npc.enabled=false;
                yield return null;
                Sprawdz(!npc.Idzie&&s.UdzialChodu<.001f,npc.wzor+": wyłączenie kontrolera zatrzymuje i neutralizuje szkielet");
                s.enabled=false;kam.enabled=false;
                // A/B porównuje pozę Idle: gest (np. bukiet Basi) wyłącza skórowaną rękę i nie byłaby porównana.
                // Idle kluczuje m_Enabled rąk, a Wstrzymaj kopiuje jego pozę do kości.
                if(anim)
                {
                    foreach(var p in anim.parameters)if(p.type==AnimatorControllerParameterType.Trigger)anim.ResetTrigger(p.nameHash);
                    anim.Play("Idle",0,0f);anim.Update(0f);anim.speed=0f;
                }
                s.Wstrzymaj();
                Time.timeScale=0f;
                Bounds bounds=obrazy[0].bounds;
                foreach(var r in obrazy)if(r&&r.enabled&&r.sprite)bounds.Encapsulate(r.bounds);
                cam.orthographicSize=Mathf.Max(bounds.size.y*.65f,bounds.size.x*.65f/cam.aspect);
                cam.transform.position=new Vector3(bounds.center.x,bounds.center.y,pozycja.z);
                cam.cullingMask=1<<30;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Color.clear;
                foreach(var r in obrazy)r.gameObject.layer=30;
                s.WidokZrodlowyDoOdbioru(true);yield return null;
                var a=KadrNpcRgba(cam,"npc-"+npc.wzor+"-neutral-source");
                var b=KadrNpcRgba(cam,"npc-"+npc.wzor+"-neutral-control");
                s.WidokZrodlowyDoOdbioru(false);yield return null;yield return null;
                var c=KadrNpcRgba(cam,"npc-"+npc.wzor+"-neutral-skin");
                int pokrycie=0,kontrola=0,roznice=0;
                for(int i=0;i<a.Length;i++)
                {
                    if(a[i].a<=16&&c[i].a<=16)continue;
                    pokrycie++;
                    if(RoznicaNpc(a[i],b[i])>12)kontrola++;
                    if(RoznicaNpc(a[i],c[i])>12)roznice++;
                }
                float blad=(roznice-kontrola)/(float)Mathf.Max(1,pokrycie);
                Sprawdz(kontrola/(float)Mathf.Max(1,pokrycie)<=.0001f,npc.wzor+": kontrolny render źródła jest stabilny przed porównaniem skóry");
                Sprawdz(pokrycie>1000&&blad<=.002f,npc.wzor+": neutralny render GPU źródło/skóra, pikseli "+pokrycie+", kontrola "+kontrola+", różnic "+roznice);
                Sprawdz(s.BladPozyZrodlowej()<.00001f,npc.wzor+": bindpose bez podwójnego nałożenia pozy Animatora");
            }
            finally
            {
                s.WidokZrodlowyDoOdbioru(false);
                for(int i=0;i<obrazy.Length;i++)if(obrazy[i])obrazy[i].gameObject.layer=warstwy[i];
                cam.cullingMask=maska;cam.clearFlags=clear;cam.backgroundColor=tlo;
                cam.orthographicSize=rozmiar;cam.transform.position=pozycja;
                Time.timeScale=czas;
                if(anim){anim.speed=tempo;anim.Play(stan,0,czasStanu);anim.Update(0f);}
                s.enabled=rigWl;npc.enabled=npcWl;kam.enabled=kameraWl;
            }
        }

        static int RoznicaNpc(Color32 a,Color32 b)=>Mathf.Abs(a.r-b.r)+Mathf.Abs(a.g-b.g)+Mathf.Abs(a.b-b.b)+Mathf.Abs(a.a-b.a);

        Color32[] KadrNpcRgba(Camera cam,string nazwa)
        {
            var tex=new Texture2D(szerokosc,wysokosc,TextureFormat.RGBA32,false);
            try{OdczytajKadr(cam,tex);File.WriteAllBytes(Path.Combine(katalog,nazwa+".png"),tex.EncodeToPNG());return tex.GetPixels32();}
            finally{Destroy(tex);}
        }
#endif
    }
}
#endif

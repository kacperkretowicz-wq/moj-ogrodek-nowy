#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Profiling;
using UnityEngine;

namespace Ember.Mapa
{
    // Separate real PlayMode scenario. No synthetic progression or Claimed event calls.
    public sealed partial class MapaScenariusz
    {
        void PrzygotujAwansNagrody(MapaGra gra,NativeGarden g,string zapis)
        {
            gra.Nagroda.Przerwij();g.CloseSheet();gra.Stragan?.Zamknij();gra.GetComponent<MapaRoot>()?.Pokaz(null);
            g.state=JsonUtility.FromJson<UnityGardenSave>(zapis);
            g.state.wisdom=29;g.state.carePoints=0;g.state.progression.celebrated=1;g.state.coins=1000;
            g.state.plants[0].planted=false;g.state.plants[1].planted=false;
            foreach(var stock in g.state.stock)if(stock.species=="basil")stock.seeds=0;
            g.SelectBed(0);g.RefreshState();gra.Nagroda.Przerwij();
        }
        IEnumerator CzekajNaNagrode(MapaNagroda panel)
        {
            float limit=Time.realtimeSinceStartup+8f;
            while(!panel.Widoczna&&Time.realtimeSinceStartup<limit)yield return null;
            Sprawdz(panel.Widoczna,"Potwierdzona nagroda doczekała 1,1 s spokoju i otworzyła modal");
        }
        IEnumerator ZamknijNagrode(MapaNagroda panel)
        {
            panel.Zamknij();float limit=Time.realtimeSinceStartup+2f;
            while(panel.Widoczna&&Time.realtimeSinceStartup<limit)yield return null;
            Sprawdz(!panel.BlokujeDotyk,"Zakończenie animacji nagrody przywraca dotyk ogrodu");
        }
        bool RaycastNagrody(UnityEngine.UI.Button button)
        {
            if(!button||!UnityEngine.EventSystems.EventSystem.current)return false;
            Canvas.ForceUpdateCanvases();
            var canvas=button.GetComponentInParent<Canvas>();
            var cam=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;
            Vector2 point=RectTransformUtility.WorldToScreenPoint(cam,button.transform.position);
            var pointer=new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current)
                {position=point,button=UnityEngine.EventSystems.PointerEventData.InputButton.Left};
            var hits=new List<UnityEngine.EventSystems.RaycastResult>();
            UnityEngine.EventSystems.EventSystem.current.RaycastAll(pointer,hits);
            bool hit=hits.Count>0&&(hits[0].gameObject==button.gameObject||hits[0].gameObject.transform.IsChildOf(button.transform));
            if(hit)UnityEngine.EventSystems.ExecuteEvents.Execute(button.gameObject,pointer,UnityEngine.EventSystems.ExecuteEvents.pointerClickHandler);
            return hit;
        }
        IEnumerator SprawdzNagrodyP1(MapaGra gra,NativeGarden g,Camera cam)
        {
            var panel=gra.Nagroda;Sprawdz(panel,"A6/A7: panel nagród jest podłączony");if(!panel)yield break;
            string zapis=JsonUtility.ToJson(g.state);int wybrana=g.SelectedBed;
            var ksiega=g.story.book;GardenStoryBook ksiegaTestu=null;
            bool wlaczony=panel.enabled,kameraWlaczona=gra.kamera.enabled;
            var hudGroup=g.hud.GetComponent<CanvasGroup>();bool stareInterakcje=hudGroup.interactable,stareRaycasty=hudGroup.blocksRaycasts;
            try
            {
                panel.enabled=true;panel.Przerwij();PrzygotujAwansNagrody(gra,g,zapis);
                int pokazow=panel.Pokazane;g.AddCarePoints(1);
                int monety=g.state.coins,nasiona=g.OwnedSeedCount("basil");
                // Waiting for coin flights is separate from the 1.1-second quiet window.
                while(g.ActiveRewardFlights>0)yield return null;
                float spokoj=Time.realtimeSinceStartup;
                while(!panel.Widoczna&&Time.realtimeSinceStartup-spokoj<8f)yield return null;
                Sprawdz(panel.Widoczna&&panel.OstatniStopien==2&&panel.Pokazane==pokazow+1,"Awans 1→2 ma jeden pokaz potwierdzonej nagrody");
                Sprawdz(Time.realtimeSinceStartup-spokoj>=1f,"Pokaz nagrody czeka na spokojny ogród po monetach");
                yield return new WaitForSecondsRealtime(.85f);
                Sprawdz(panel.MaSadzenie&&panel.PrzyciskAkcji.interactable&&g.state.coins==monety&&g.OwnedSeedCount("basil")==nasiona,
                    "Pokaz niczego nie nalicza; rzeczywisty prezent pozwala posadzić");
                g.RefreshState();
                Sprawdz(g.waterButton.gameObject.activeInHierarchy&&g.harvestButton.gameObject.activeInHierarchy
                    &&g.waterButton.GetComponent<CanvasGroup>().alpha==0&&g.harvestButton.GetComponent<CanvasGroup>().alpha==0,
                    "HUD odświeża aktywne dzieci przycisków, a ich grupy pozostają ukryte pod modalem");
                int akcje=gra.WykonaneAkcje;Vector2 empty=gra.Rabata(1).logika.position;
                Sprawdz(panel.BlokujeDotyk&&!hudGroup.interactable&&!hudGroup.blocksRaycasts&&!gra.kamera.enabled,
                    "Modal blokuje HUD i kamerę");
                Sprawdz(gra.ObsluzDotyk(empty)&&gra.CzyPriorytetDotyku(empty)&&gra.WykonaneAkcje==akcje&&!g.state.plants[1].planted,
                    "Obie ścieżki dotyku nie wykonują czynności przez modal");
                Kadr(cam,"A6-awans-z-nasionami");
                int zdarzenia=0;Action<int> sadzenie=_=>zdarzenia++;g.Planted+=sadzenie;
                int komendy=panel.WykonaneSadzenia;
                try
                {
                    Sprawdz(RaycastNagrody(panel.PrzyciskAkcji),"Posadź teraz otrzymuje rzeczywisty raycast nad osłoną");
                    for(int i=0;i<9;i++)panel.PrzyciskAkcji.onClick.Invoke();
                    float limit=Time.realtimeSinceStartup+2f;while(panel.Widoczna&&Time.realtimeSinceStartup<limit)yield return null;
                    Sprawdz(!panel.Widoczna&&panel.WykonaneSadzenia==komendy+1&&zdarzenia==1&&g.state.plants[0].planted
                        &&g.state.plants[0].species=="basil"&&g.OwnedSeedCount("basil")==nasiona-1&&g.state.coins==monety,
                        "Dziesięć tapów CTA: jedna bazylia, jedno nasiono, jeden Planted i bez zakupu");
                }
                finally{g.Planted-=sadzenie;}
                Sprawdz(hudGroup.interactable==stareInterakcje&&hudGroup.blocksRaycasts==stareRaycasty&&gra.kamera.enabled==kameraWlaczona,
                    "Wyjście z nagrody przywraca wcześniejsze stany HUD i kamery");

                ksiegaTestu=ScriptableObject.CreateInstance<GardenStoryBook>();
                ksiegaTestu.chapters=new[]{new GardenStoryChapter{id="p1-test-rozdzial",title="Kwiaty dla sąsiadki",tasks=new[]{
                    new GardenStoryTask{kind="plant",text="Posadź 1 roślinę",count=1}},reward=new GardenStoryReward{coins=60,wisdom=75}}};
                g.story.book=ksiegaTestu;g.state.story=new GardenStoryState();g.story.Ensure();g.story.Record("plant",1);
                Sprawdz(g.story.Claim(),"A7: rzeczywisty Claim kończy rozdział i księguje nagrodę");
                int poRozdziale=g.state.coins;string claimed=string.Join("|",g.state.story.claimed);
                var zapisany=new GardenSaveRepository(g.SaveProfilePath).Load();
                Sprawdz(zapisany!=null&&Array.IndexOf(zapisany.story.claimed,"p1-test-rozdzial")>=0&&zapisany.coins==poRozdziale,
                    "Claim zapisuje odebrany rozdział i wypłatę przed pokazem");
                yield return CzekajNaNagrode(panel);
                Sprawdz(panel.OstatniRozdzial=="p1-test-rozdzial","Rozdział pojawia się przed awansem z tej samej nagrody");
                yield return new WaitForSecondsRealtime(.85f);Kadr(cam,"A7-rozdzial-pieczec");
                Sprawdz(!g.story.Claim()&&g.state.coins==poRozdziale,"Powtórny Claim nie płaci ponownie");
                yield return ZamknijNagrode(panel);yield return CzekajNaNagrode(panel);
                Sprawdz(string.IsNullOrEmpty(panel.OstatniRozdzial)&&panel.OstatniStopien==3,"Po rozdziale kolejka pokazuje jego potwierdzony awans");
                panel.Przerwij();Sprawdz(!panel.BlokujeDotyk&&g.state.coins==poRozdziale&&string.Join("|",g.state.story.claimed)==claimed,
                    "Przerwanie pokazu usuwa tylko UI: nagroda i claimed pozostają jednokrotne");
                g.story.book=ksiega;
                yield return SprawdzNegatywyNagrody(gra,g,zapis);
                yield return SprawdzProporcjeNagrody(gra,g,cam,zapis);
                yield return SprawdzBudzetNagrody(gra,g,cam,zapis);
            }
            finally
            {
                panel.Przerwij();panel.enabled=wlaczony;g.story.book=ksiega;
                g.state=JsonUtility.FromJson<UnityGardenSave>(zapis);g.RefreshState();g.SelectBed(wybrana);panel.Przerwij();
                hudGroup.interactable=stareInterakcje;hudGroup.blocksRaycasts=stareRaycasty;gra.kamera.enabled=kameraWlaczona;
                if(ksiegaTestu)Destroy(ksiegaTestu);
            }
        }

        IEnumerator SprawdzNegatywyNagrody(MapaGra gra,NativeGarden g,string zapis)
        {
            var panel=gra.Nagroda;
            // Closing/reloading never replays a previously granted level.
            PrzygotujAwansNagrody(gra,g,zapis);g.AddCarePoints(1);yield return CzekajNaNagrode(panel);
            int poAwansie=g.state.coins;
            yield return new WaitForSecondsRealtime(.85f);
            int sadzenia=panel.WykonaneSadzenia;panel.Akcja();
            foreach(var stock in g.state.stock)if(stock.species=="basil")stock.seeds=0;
            float limit=Time.realtimeSinceStartup+2f;while(panel.Widoczna&&Time.realtimeSinceStartup<limit)yield return null;
            Sprawdz(!g.state.plants[0].planted&&panel.WykonaneSadzenia==sadzenia&&g.state.coins==poAwansie,
                "Nasiona zużyte podczas zamknięcia: CTA nie kupuje paczki i nie sadzi");
            Sprawdz(!g.PlantOwnedSeed(1,"basil")&&g.state.coins==poAwansie&&!g.state.plants[1].planted,
                "Bezpośrednie polecenie bez zapasu odrzuca zakup zastępczy");
            Sprawdz(!g.PlantOwnedSeed(-1,"basil")&&!g.PlantOwnedSeed(g.beds.Length,"basil")&&!g.PlantOwnedSeed(1,"nieznany"),
                "Nieprawidłowa rabata lub gatunek nie uruchamia sadzenia");

            // Actual disable is tested, while app pause is explicitly a callback simulation.
            foreach(var test in new[]{(phase:.05f,kind:0),(phase:.30f,kind:1),(phase:.58f,kind:2),(phase:.86f,kind:3)})
            {
                PrzygotujAwansNagrody(gra,g,zapis);g.AddCarePoints(1);yield return CzekajNaNagrode(panel);
                float phaseLimit=Time.realtimeSinceStartup+2f;
                while(panel.Widoczna&&panel.WiekPokazu<test.phase&&Time.realtimeSinceStartup<phaseLimit)yield return null;
                int coins=g.state.coins,seeds=g.OwnedSeedCount("basil");int count=panel.WykonaneSadzenia;
                if(test.kind==0){Sprawdz(RaycastNagrody(panel.PrzyciskZamkniecia),"X ma raycast w fazie wejścia");yield return ZamknijNagrode(panel);}
                else if(test.kind==1){panel.enabled=false;yield return null;panel.enabled=true;}
                else if(test.kind==2){panel.SendMessage("OnApplicationPause",true,SendMessageOptions.RequireReceiver);yield return null;panel.SendMessage("OnApplicationPause",false,SendMessageOptions.RequireReceiver);}
                else{panel.Akcja();panel.enabled=false;yield return null;panel.enabled=true;}
                Sprawdz(!panel.Widoczna&&!panel.BlokujeDotyk&&g.state.coins==coins&&g.OwnedSeedCount("basil")==seeds&&panel.WykonaneSadzenia==count,
                    $"Przerwanie fazy {test.phase:F2} ({test.kind}): brak sadzenia, brak wypłaty i odblokowany HUD");
                Sprawdz(gra.kamera.enabled&&g.hud.GetComponent<CanvasGroup>().interactable,"Po przerwaniu nagrody kamera i HUD wracają");
            }
            PrzygotujAwansNagrody(gra,g,zapis);g.AddCarePoints(1);yield return CzekajNaNagrode(panel);
            int shown=panel.Pokazane;string paid=JsonUtility.ToJson(g.state);
            g.state=JsonUtility.FromJson<UnityGardenSave>(paid);g.RefreshState();yield return null;
            Sprawdz(!panel.Widoczna&&panel.Oczekujace==0,"Zmiana referencji profilu usuwa nieaktualny modal i kolejkę");
            yield return new WaitForSecondsRealtime(1.3f);
            Sprawdz(panel.Pokazane==shown&&!panel.Widoczna&&g.state.coins==poAwansie,"Odczyt już nagrodzonego profilu nie odtwarza pokazu ani wypłaty");

            // Full beds keep owned seeds; the CTA becomes a clear return action.
            PrzygotujAwansNagrody(gra,g,zapis);g.AddCarePoints(1);
            foreach(var plant in g.state.plants)plant.planted=true;
            g.RefreshState();yield return CzekajNaNagrode(panel);yield return new WaitForSecondsRealtime(.85f);
            Sprawdz(!panel.MaSadzenie&&panel.NapisAkcji=="Do ogrodu","Pełny ogród pokazuje Do ogrodu zamiast pustego sadzenia");
            int owned=g.OwnedSeedCount("basil"),coinsFull=g.state.coins;panel.Akcja();yield return ZamknijNagrode(panel);
            Sprawdz(g.OwnedSeedCount("basil")==owned&&g.state.coins==coinsFull,"Powrót przy pełnych rabatach zostawia nasiona i monety");
        }

        IEnumerator SprawdzProporcjeNagrody(MapaGra gra,NativeGarden g,Camera cam,string zapis)
        {
            var panel=gra.Nagroda;var oldScreen=ekran;int oldW=szerokosc,oldH=wysokosc;
            var oldSafe=NativeGarden.SafeAreaOverride;var root=gra.GetComponent<MapaRoot>();
            try
            {
                PrzygotujAwansNagrody(gra,g,zapis);
                // One real jump grants three gifts. Longer names remain text from the source catalog.
                g.AddCarePoints(300);yield return CzekajNaNagrode(panel);yield return new WaitForSecondsRealtime(.9f);
                Sprawdz(panel.PaczkiWidoczne==3,"Skok przez kilka stopni odsłania trzy paczki, resztę opisuje liczbą");
                foreach(var cfg in new[]{(w:1080,h:2340),(w:1080,h:1920),(w:720,h:1600)})
                {
                    var rt=new RenderTexture(cfg.w,cfg.h,24,RenderTextureFormat.ARGB32);ekran=rt;szerokosc=cfg.w;wysokosc=cfg.h;cam.targetTexture=rt;
                    foreach(var safe in new[]{new Rect(0,0,1,1),new Rect(.025f,.05f,.95f,.87f)})
                    {
                        NativeGarden.SafeAreaOverride=safe;root.UstawBezpiecznyObszar(safe);
                        yield return null;yield return null;Canvas.ForceUpdateCanvases();panel.OdswiezUklad();
                        var area=new Rect(safe.x*cfg.w,safe.y*cfg.h,safe.width*cfg.w,safe.height*cfg.h);
                        var errors=new List<string>();var corners=new Vector3[4];float minDp=float.MaxValue;
                        float pxNaDp=Mathf.Min(cfg.w,cfg.h)/360f;
                        foreach(var button in new[]{panel.PrzyciskAkcji,panel.PrzyciskZamkniecia})
                        {
                            var touch=button.transform.Find("Strefa dotyku") as RectTransform;
                            if(touch&&touch.TryGetComponent<MapaStrefaDotyku>(out var hitZone))hitZone.Odswiez();
                            (touch?touch:(RectTransform)button.transform).GetWorldCorners(corners);
                            var canvas=button.GetComponentInParent<Canvas>();var uiCam=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;
                            var a=RectTransformUtility.WorldToScreenPoint(uiCam,corners[0]);var b=RectTransformUtility.WorldToScreenPoint(uiCam,corners[2]);
                            var rect=Rect.MinMaxRect(Mathf.Min(a.x,b.x),Mathf.Min(a.y,b.y),Mathf.Max(a.x,b.x),Mathf.Max(a.y,b.y));
                            if(rect.xMin<area.xMin-1||rect.yMin<area.yMin-1||rect.xMax>area.xMax+1||rect.yMax>area.yMax+1)errors.Add(button.name+" outside safe area");
                            minDp=Mathf.Min(minDp,Mathf.Min(rect.width,rect.height)/pxNaDp);
                        }
                        Sprawdz(errors.Count==0&&minDp>=47.5f,$"Nagroda {cfg.w}x{cfg.h}, safe={safe}: oba cele w safe area i >=48 dp ({minDp:F1}); "+string.Join(";",errors));
                        Sprawdz(panel.BezpiecznyObszar.anchorMin==safe.min&&panel.BezpiecznyObszar.anchorMax==safe.max,"Widoczny modal reaguje na zmianę SafeAreaOverride");
                        Kadr(cam,$"A6-{cfg.w}x{cfg.h}-safe-{safe.x:F3}");
                    }
                    cam.targetTexture=oldScreen;rt.Release();Destroy(rt);
                }
            }
            finally
            {
                panel.Przerwij();ekran=oldScreen;szerokosc=oldW;wysokosc=oldH;cam.targetTexture=oldScreen;
                NativeGarden.SafeAreaOverride=oldSafe;root.UstawBezpiecznyObszar(oldSafe);
            }
        }
        IEnumerator SprawdzBudzetNagrody(MapaGra gra,NativeGarden g,Camera cam,string zapis)
        {
            var panel=gra.Nagroda;int fps=Application.targetFrameRate,vsync=QualitySettings.vSyncCount;
            Application.targetFrameRate=-1;QualitySettings.vSyncCount=0;
            try
            {
                foreach(bool garden in new[]{true,false})
                {
                    panel.Przerwij();if(garden)gra.kamera.UstawOgrod(true);else gra.kamera.UstawMape(true);
                    PrzygotujAwansNagrody(gra,g,zapis);g.AddCarePoints(300);
                    yield return CzekajNaNagrode(panel);
                    using(var draw=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Draw Calls Count"))
                    {
                        long max=0,min=long.MaxValue;int active=0;float start=Time.realtimeSinceStartup;
                        for(int i=0;i<180;i++){yield return null;max=Math.Max(max,draw.LastValue);min=Math.Min(min,draw.LastValue);if(panel.Widoczna)active++;}
                        float ms=(Time.realtimeSinceStartup-start)*1000/180;
                        Sprawdz(active==180&&min>0&&max<=(garden?69d:121d)*1.15d,$"Budżet nagrody {(garden?"Ogród":"Mapa")}: aktywna 180 klatek, max {max} draw calls, progi bez zmian");
                        Sprawdz(ms>0&&ms<=(garden?15.04:20.99)*1.15d,$"Budżet nagrody {(garden?"Ogród":"Mapa")}: {ms:F3} ms/klatkę bez limitu FPS");
                    }
                    Kadr(cam,garden?"A6-budzet-ogrod":"A6-budzet-mapa");
                }
            }
            finally{panel.Przerwij();Application.targetFrameRate=fps;QualitySettings.vSyncCount=vsync;gra.kamera.UstawOgrod(true);}
        }
    }
}
#endif

using System;
using System.Text;
using UnityEngine;

namespace Ember.Mapa
{
    // A6/A7. Tylko prezentacja potwierdzeń; sadzenie jest jednym poleceniem NativeGarden.PlantOwnedSeed.
    // Obrazy są razem pod Grafiką, krótkie teksty Baloo razem pod Napisami: nie przeplatamy materiałów UI.
    public sealed class MapaNagroda : MonoBehaviour
    {
        const int Platki=10;
        const float Wejscie=.26f,Wyjscie=.16f,Spokoj=1.1f;
        public bool Widoczna=>oslona&&oslona.gameObject.activeSelf;
        public bool BlokujeDotyk=>Widoczna;
        public bool PokazujePrezent=>Widoczna&&teraz!=null&&teraz.Prezent;
        public bool MaSadzenie=>!string.IsNullOrEmpty(gatunekCta);
        public int Pokazane {get;private set;}
        public int WykonaneSadzenia {get;private set;}
        public int Oczekujace=>kolejka.Liczba;
        public UnityEngine.UI.Button PrzyciskAkcji=>akcja;
        public string NapisAkcji=>przyciskTekst?przyciskTekst.text:"";
        public UnityEngine.UI.Button PrzyciskZamkniecia=>zamknij;
        public RectTransform BezpiecznyObszar=>safeArea;
        public RectTransform Karta=>karta;
        public UnityEngine.UI.Image Oslona=>przyciemnienie;
        public int PaczkiWidoczne {get;private set;}
        public string OstatniRozdzial {get;private set;}
        public int OstatniStopien {get;private set;}
        public float WiekPokazu=>wiek;

        readonly MapaKolejkaNagrod kolejka=new MapaKolejkaNagrod();
        readonly UnityEngine.UI.Image[] platki=new UnityEngine.UI.Image[Platki];
        readonly UnityEngine.UI.Image[] paczki=new UnityEngine.UI.Image[3];
        readonly Vector2[] startPlatkow=new Vector2[Platki];
        readonly StringBuilder opisBufor=new StringBuilder(256);
        readonly CanvasGroup[] schowane=new CanvasGroup[3];
        readonly float[] schowaneAlfy=new float[3];
        readonly bool[] schowaneInterakcje=new bool[3],schowaneRaycasty=new bool[3];
        MapaGra gra;MapaRoot korzen;NativeGarden ogrod;GardenStory historia;GardenHudFocus fokus;UnityGardenSave profil;
        Func<bool> dodatkoweEfekty;
        MapaNagrodaDane teraz;
        Canvas kanwa;CanvasGroup grupa,hudGrupa;RectTransform oslona,safeArea,karta,grafika,napisy;
        UnityEngine.UI.Image przyciemnienie,rozeta,znak;
        UnityEngine.UI.Text tytul,opis,przyciskTekst,stopien,wskazowka;
        UnityEngine.UI.Button akcja,zamknij;
        bool podpiety,zamykanie,przyjetaAkcja,blokada,stareInterakcje,stareRaycasty,stronaNagrody,staraKamera,staryModal,wTle;
        float wiek,postep,spokoj,nastepneCta,skalaKarty=1;
        Rect ostatniaSafe=new Rect(-1,-1,-1,-1);
        Vector2 rozmiarKanwy;
        int ostatnieAkcje;
        int ostatniaKlatka=-1;
        string gatunekCta,doPosadzenia,pelnyOpis;

        // Dodatkowy predicate podpina A5/animację narzędzi bez szukania obiektów w Update.
        public void Zbuduj(MapaGra gra,NativeGarden ogrod,Func<bool> efekty=null)
        {
            if(this.ogrod==ogrod&&oslona){dodatkoweEfekty=efekty;Podepnij();return;}
            Odepnij();Przerwij();if(kanwa)Destroy(kanwa.gameObject);this.gra=gra;this.ogrod=ogrod;historia=ogrod?ogrod.story:null;profil=ogrod?ogrod.state:null;dodatkoweEfekty=efekty;
            if(!gra||!ogrod||!ogrod.hud||!gra.Ui("arkusz"))return;
            korzen=gra.GetComponent<MapaRoot>();fokus=ogrod.GetComponent<GardenHudFocus>();
            var root=new GameObject("Mapa · nagrody",typeof(RectTransform),typeof(Canvas),typeof(UnityEngine.UI.CanvasScaler),typeof(UnityEngine.UI.GraphicRaycaster));
            root.transform.SetParent(gra.transform,false);kanwa=root.GetComponent<Canvas>();kanwa.renderMode=ogrod.hud.renderMode;kanwa.worldCamera=ogrod.hud.worldCamera;
            var skala=root.GetComponent<UnityEngine.UI.CanvasScaler>();skala.uiScaleMode=UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;skala.referenceResolution=new Vector2(1080,2340);skala.matchWidthOrHeight=.5f;
            oslona=MapaUi.Wezel("Nagroda · osłona",root.transform);MapaUi.Wypelnij(oslona);
            grupa=oslona.gameObject.AddComponent<CanvasGroup>();
            przyciemnienie=MapaUi.Obraz("Ciepłe tło",oslona,null,MapaPaleta.Przyciemnienie);MapaUi.Wypelnij(przyciemnienie.rectTransform);przyciemnienie.raycastTarget=true;
            // The blocker covers the complete viewport, including the space outside safe area.
            safeArea=MapaUi.Wezel("Bezpieczny obszar",oslona);MapaUi.Wypelnij(safeArea);
            karta=MapaUi.Wezel("Karta nagrody",safeArea);MapaUi.Miejsce(karta,Vector2.one*.5f,Vector2.one*.5f,Vector2.zero,new Vector2(920,920));
            grafika=MapaUi.Wezel("Grafika · wspólny atlas",karta);MapaUi.Wypelnij(grafika);
            napisy=MapaUi.Wezel("Napisy · Baloo",karta);MapaUi.Wypelnij(napisy);
            Obraz("Arkusz","arkusz",grafika,Vector2.zero,new Vector2(920,920));
            Obraz("Wstęga","wstega",grafika,new Vector2(0,360),new Vector2(870,266));
            var konce=Obraz("Końce wstęgi","wstega_konce",grafika,new Vector2(0,360),new Vector2(870,266));konce.color=MapaPaleta.Glowny(MapaSprawa.Kronika);
            rozeta=Obraz("Rozeta","rozeta_zlota",grafika,new Vector2(0,150),new Vector2(260,260));
            for(int i=0;i<paczki.Length;i++)paczki[i]=Obraz("Paczka "+(i+1),"ikona_nasiona",grafika,new Vector2(0,150),new Vector2(230,230));
            znak=Obraz("Pieczęć","znak_odblokowane",grafika,new Vector2(0,150),new Vector2(120,120));
            for(int i=0;i<Platki;i++)
            {
                platki[i]=Obraz("Płatek "+i,"kropka",grafika,Vector2.zero,new Vector2(18,9));
                startPlatkow[i]=new Vector2((i%2==0?-1:1)*(55+25*(i/2)),130+18*(i%3));
                platki[i].color=Color.Lerp(MapaPaleta.Jasny(MapaSprawa.Kronika),MapaPaleta.Wskazowka,i/(float)Platki);
            }
            akcja=Przycisk("Dalej","przycisk_zielony",new Vector2(0,-342),new Vector2(620,120));akcja.onClick.AddListener(Akcja);
            zamknij=Przycisk("Zamknij","zamknij",new Vector2(440,430),new Vector2(112,112));zamknij.onClick.AddListener(Zamknij);
            tytul=Napis("Tytuł",new Vector2(0,372),new Vector2(640,100),48);
            stopien=Napis("Stopień",new Vector2(0,144),new Vector2(150,100),64);
            opis=Napis("Treść",new Vector2(0,-105),new Vector2(790,260),38);opis.horizontalOverflow=UnityEngine.HorizontalWrapMode.Wrap;
            wskazowka=Napis("Podpowiedź",new Vector2(0,-249),new Vector2(790,65),27);wskazowka.color=MapaPaleta.TekstDrugi;
            przyciskTekst=Napis("Dalej · napis",new Vector2(0,-342),new Vector2(580,90),43);przyciskTekst.color=Color.white;
            var obrys=przyciskTekst.gameObject.AddComponent<UnityEngine.UI.Outline>();obrys.effectColor=MapaWyglad.ObwodkaZielona;obrys.effectDistance=new Vector2(1.5f,-1.5f);
            hudGrupa=ogrod.hud.GetComponent<CanvasGroup>();if(!hudGrupa)hudGrupa=ogrod.hud.gameObject.AddComponent<CanvasGroup>();
            schowane[0]=GrupaAkcji(ogrod.waterButton);schowane[1]=GrupaAkcji(ogrod.harvestButton);schowane[2]=GrupaAkcji(ogrod.changeSpeciesButton);
            ostatnieAkcje=ogrod.CompletedActions;OdswiezUklad();oslona.gameObject.SetActive(false);Podepnij();
        }
        UnityEngine.UI.Image Obraz(string nazwa,string id,Transform parent,Vector2 p,Vector2 size)
        {var img=MapaUi.Obraz(nazwa,parent,gra.Ui(id),Color.white);MapaUi.Miejsce(img.rectTransform,Vector2.one*.5f,Vector2.one*.5f,p,size);return img;}
        UnityEngine.UI.Text Napis(string nazwa,Vector2 p,Vector2 size,int font)
        {var t=MapaUi.Napis(nazwa,napisy,MapaCzcionki.Tytul(gra),font,MapaPaleta.Tekst,TextAnchor.MiddleCenter);MapaUi.Miejsce(t.rectTransform,Vector2.one*.5f,Vector2.one*.5f,p,size);return t;}
        UnityEngine.UI.Button Przycisk(string nazwa,string sprite,Vector2 p,Vector2 size)
        {var img=Obraz(nazwa,sprite,grafika,p,size);img.raycastTarget=true;var b=img.gameObject.AddComponent<UnityEngine.UI.Button>();b.targetGraphic=img;if(gra.Ui(sprite+"_wcisniety")){var stany=b.spriteState;stany.pressedSprite=gra.Ui(sprite+"_wcisniety");stany.disabledSprite=gra.Ui("przycisk_nieaktywny");b.spriteState=stany;b.transition=UnityEngine.UI.Selectable.Transition.SpriteSwap;}img.gameObject.AddComponent<GardenButtonPress>();MapaStrefaDotyku.Dodaj(img.rectTransform);return b;}
        static CanvasGroup GrupaAkcji(UnityEngine.UI.Button button)
        {if(!button)return null;var group=button.GetComponent<CanvasGroup>();return group?group:button.gameObject.AddComponent<CanvasGroup>();}

        void OnEnable()=>Podepnij();
        void Podepnij(){if(podpiety||!isActiveAndEnabled||!ogrod)return;ogrod.ProgressionChanged+=Postep;ogrod.DailyGiftClaimed+=Prezent;if(historia)historia.Claimed+=Rozdzial;podpiety=true;}
        void Odepnij(){if(!podpiety)return;if(ogrod){ogrod.ProgressionChanged-=Postep;ogrod.DailyGiftClaimed-=Prezent;}if(historia)historia.Claimed-=Rozdzial;podpiety=false;}
        void OnDisable(){Odepnij();Przerwij();}
        void OnDestroy(){Odepnij();Przerwij();if(kanwa)Destroy(kanwa.gameObject);}
        void OnApplicationPause(bool pause){wTle=pause;if(pause)Przerwij();}
        void ZgodnoscProfilu(){if(ogrod&&!ReferenceEquals(profil,ogrod.state)){Przerwij();profil=ogrod.state;}}
        void Postep(GardenProgressionChange dane){ZgodnoscProfilu();if(!wTle&&kolejka.Dodaj(MapaNagrodaDane.Postep(dane))){ostatniaKlatka=Time.frameCount;spokoj=0;}}
        void Rozdzial(GardenStoryClaimReceipt dane){ZgodnoscProfilu();if(!wTle&&kolejka.Dodaj(MapaNagrodaDane.Kronika(dane))){ostatniaKlatka=Time.frameCount;spokoj=0;}}
        void Prezent(GardenDailyGiftReceipt dane){ZgodnoscProfilu();if(!wTle&&kolejka.Dodaj(MapaNagrodaDane.PrezentDnia(dane))){ostatniaKlatka=Time.frameCount;spokoj=0;}}
        // „Poranny” tylko w tekście: prezent liczy 20 h od odbioru, nie godzinę zegara.
        static string Powitanie(int godzina)=>godzina<11?"Dzień dobry!":godzina<18?"Miło, że wpadasz!":"Dobry wieczór!";
        bool TrwaAkcja()
        {
            if(wTle||!gra||!ogrod||ogrod.IsWorking||ogrod.ActiveRewardFlights>0||gra.StraganOtwarty||ogrod.sheet&&ogrod.sheet.activeSelf||korzen&&korzen.Wybrane)return true;
            if(Input.touchCount>0||Input.GetMouseButton(0)||gra.kamera&&gra.kamera.PredkoscBezwladnosci.sqrMagnitude>.0004f)return true;
            return dodatkoweEfekty!=null&&dodatkoweEfekty();
        }
        void Update()
        {
            ZgodnoscProfilu();if(!oslona||!ogrod)return;
            if(ostatnieAkcje!=ogrod.CompletedActions){ostatnieAkcje=ogrod.CompletedActions;spokoj=0;}
            if(!Widoczna)
            {
                if(kolejka.Liczba==0)return;
                spokoj=TrwaAkcja()?0:spokoj+Time.unscaledDeltaTime;
                if(spokoj>=Spokoj&&Time.frameCount>ostatniaKlatka)Pokaz(kolejka.Wez());return;
            }
            wiek+=Time.unscaledDeltaTime;
            if(Input.GetKeyDown(KeyCode.Escape))Zamknij();
            postep=Mathf.MoveTowards(postep,zamykanie?0:1,Time.unscaledDeltaTime/(zamykanie?Wyjscie:Wejscie));
            float ease=1-(1-postep)*(1-postep);karta.localScale=Vector3.one*(skalaKarty*Mathf.Lerp(.88f,1,ease));grupa.alpha=postep;
            if(!zamykanie)
            {
                float pop=Mathf.Clamp01(wiek/.42f);rozeta.rectTransform.localScale=Vector3.one*(1+.12f*Mathf.Sin(pop*Mathf.PI));
                for(int i=0;i<PaczkiWidoczne;i++){float seed=Mathf.Clamp01((wiek-.25f-i*.06f)/.3f);paczki[i].rectTransform.localScale=Vector3.one*Mathf.Lerp(.25f,1,1-(1-seed)*(1-seed));}
                if(teraz.Rozdzial)
                {
                    float st=Mathf.Clamp01((wiek-.18f)/.28f);znak.rectTransform.localScale=Vector3.one*Mathf.Lerp(1.55f,1,st);znak.color=new Color(1,1,1,st);
                    float strona=Mathf.Clamp01((wiek-.45f)/.28f);opis.rectTransform.localScale=new Vector3(Mathf.Abs(1-2*strona),1,1);
                    if(strona>=.5f&&!stronaNagrody){stronaNagrody=true;opis.text=pelnyOpis;}
                }
                else for(int i=0;i<Platki;i++)
                {float t=Mathf.Clamp01((wiek-.18f)/.8f);platki[i].rectTransform.anchoredPosition=startPlatkow[i]+new Vector2((i%2==0?-1:1)*60*t,-(55*t+180*t*t));platki[i].rectTransform.localRotation=Quaternion.Euler(0,0,(i%2==0?-1:1)*110*t);var c=platki[i].color;c.a=(1-t)*.8f;platki[i].color=c;}
                if(wiek>=.65f&&Time.unscaledTime>=nastepneCta){nastepneCta=Time.unscaledTime+.15f;OdswiezCta();}
            }
            if(zamykanie&&postep<=0)Zakoncz();
        }
        void LateUpdate(){if(Widoczna)OdswiezUklad();}

        public static Rect PoprawnyBezpiecznyObszar(Rect area)
        {
            if(float.IsNaN(area.x)||float.IsNaN(area.y)||float.IsNaN(area.width)||float.IsNaN(area.height)
                ||float.IsInfinity(area.x)||float.IsInfinity(area.y)||float.IsInfinity(area.width)||float.IsInfinity(area.height))return new Rect(0,0,1,1);
            float x0=Mathf.Clamp01(area.xMin),y0=Mathf.Clamp01(area.yMin),x1=Mathf.Clamp01(area.xMax),y1=Mathf.Clamp01(area.yMax);
            return x1>x0&&y1>y0?Rect.MinMaxRect(x0,y0,x1,y1):new Rect(0,0,1,1);
        }
        // Includes the close button's expanded touch zone, not just the painted sheet.
        public static float SkalaDlaObszaru(Vector2 size)=>Mathf.Min(1,Mathf.Max(.01f,Mathf.Min(size.x,size.y)/1048f));
        public void OdswiezUklad()
        {
            if(!kanwa||!safeArea||!karta)return;
            Vector2 pixels=new Vector2(Mathf.Max(1,Screen.width),Mathf.Max(1,Screen.height));
            Rect area=NativeGarden.SafeAreaOverride??new Rect(Screen.safeArea.position/pixels,Screen.safeArea.size/pixels);
            area=PoprawnyBezpiecznyObszar(area);
            Vector2 size=((RectTransform)kanwa.transform).rect.size;
            if(area==ostatniaSafe&&size==rozmiarKanwy)return;
            ostatniaSafe=area;rozmiarKanwy=size;
            safeArea.anchorMin=area.min;safeArea.anchorMax=area.max;safeArea.offsetMin=safeArea.offsetMax=Vector2.zero;
            skalaKarty=SkalaDlaObszaru(new Vector2(size.x*area.width,size.y*area.height));
            float ease=1-(1-postep)*(1-postep);karta.localScale=Vector3.one*(skalaKarty*Mathf.Lerp(.88f,1,ease));
        }
        void Pokaz(MapaNagrodaDane dane)
        {
            if(dane==null)return;teraz=dane;wiek=postep=spokoj=0;zamykanie=przyjetaAkcja=stronaNagrody=false;doPosadzenia=null;Pokazane++;zamknij.interactable=true;przyciskTekst.text="Do ogrodu";opis.rectTransform.localScale=Vector3.one;
            OstatniRozdzial=dane.RozdzialId;OstatniStopien=dane.Stopien;
            int order=ogrod.hud.sortingOrder;foreach(var c in FindObjectsByType<Canvas>(FindObjectsSortMode.None))if(c!=kanwa&&c.isRootCanvas&&c.isActiveAndEnabled)order=Mathf.Max(order,c.sortingOrder);
            kanwa.sortingOrder=order+1;kanwa.sortingLayerID=ogrod.hud.sortingLayerID;
            tytul.text=dane.Prezent?"Prezent na dziś":dane.Rozdzial?"Rozdział zakończony":dane.Awans?"Ogród nabiera mądrości":"Nowe odkrycie";
            MapaUi.Zmiesc(tytul,tytul.text,48,38,640);
            rozeta.sprite=gra.Ui(dane.Rozdzial?"rozeta_fioletowa":"rozeta_zlota");rozeta.gameObject.SetActive(dane.Rozdzial||dane.Awans);
            stopien.text=dane.Rozdzial?"":dane.Awans?dane.Stopien.ToString():"";stopien.gameObject.SetActive(dane.Awans);
            PaczkiWidoczne=dane.Rozdzial?0:Math.Min(paczki.Length,dane.Nasiona>0?dane.Nasiona:dane.Gatunki);
            znak.gameObject.SetActive(dane.Rozdzial);
            float x=dane.Awans&&PaczkiWidoczne>0?-260:0;
            rozeta.rectTransform.anchoredPosition=new Vector2(x,150);stopien.rectTransform.anchoredPosition=new Vector2(x,144);
            for(int i=0;i<paczki.Length;i++)
            {
                paczki[i].gameObject.SetActive(i<PaczkiWidoczne);if(i>=PaczkiWidoczne)continue;
                string packet=dane.Nasiona>0?dane.Nasiono(i):dane.Gatunek(i);
                var sprite=gra.Ui("paczka_"+packet);paczki[i].sprite=sprite?sprite:gra.Ui("ikona_nasiona");
                float spacing=dane.Awans?155:220,center=dane.Awans?140:0;
                paczki[i].rectTransform.anchoredPosition=new Vector2(center+(i-(PaczkiWidoczne-1)*.5f)*spacing,150);
                paczki[i].rectTransform.sizeDelta=Vector2.one*(dane.Awans?150:190);
                paczki[i].rectTransform.localScale=Vector3.one*.25f;
            }
            for(int i=0;i<Platki;i++){platki[i].gameObject.SetActive(!dane.Rozdzial);var c=platki[i].color;c.a=0;platki[i].color=c;}
            opisBufor.Clear();if(dane.Prezent)opisBufor.Append(Powitanie(DateTime.Now.Hour)).Append(" Halina zostawiła koszyczek.\n");else if(dane.Rozdzial)opisBufor.Append(dane.Tytul).Append('\n');else if(dane.Awans)opisBufor.Append(dane.OdStopnia+1<dane.Stopien?"Stopnie "+(dane.OdStopnia+1)+"–"+dane.Stopien:"Stopień "+dane.Stopien).Append('\n');
            if(dane.Monety>0)opisBufor.Append('+').Append(dane.Monety).Append(" monet  ");if(dane.Madrosc>0)opisBufor.Append('+').Append(dane.Madrosc).Append(" Mądrości  ");if(dane.Rosa>0)opisBufor.Append('+').Append(dane.Rosa).Append(" Rosy");
            if(dane.Prezent&&dane.Nasiona>0)opisBufor.Append("\nNasiona: ").Append(ogrod.SpeciesName(dane.Nasiono(0))).Append(" ×").Append(dane.Nasiona);
            else if(dane.Nasiona>0){opisBufor.Append("\nOtrzymane nasiona: ");for(int i=0;i<Math.Min(3,dane.Nasiona);i++){if(i>0)opisBufor.Append(", ");opisBufor.Append(ogrod.SpeciesName(dane.Nasiono(i)));}if(dane.Nasiona>3)opisBufor.Append("\nPozostałe paczki: ").Append(dane.Nasiona-3);}
            else if(dane.Gatunki>0){opisBufor.Append("\nOdkryto: ").Append(ogrod.SpeciesName(dane.Gatunek(0)));if(dane.Gatunki>1)opisBufor.Append(" i ").Append(dane.Gatunki-1).Append(" kolejne.");}
            pelnyOpis=opisBufor.ToString();opis.text=pelnyOpis;opis.fontSize=38;
            while(opis.fontSize>27&&opis.preferredHeight>opis.rectTransform.rect.height)opis.fontSize--;
            if(dane.Rozdzial)opis.text=dane.Tytul;
            grupa.alpha=0;akcja.interactable=false;oslona.gameObject.SetActive(true);OdswiezUklad();UstawBlokade(true);OdswiezCta();
        }
        string NasionoDoPosadzenia()
        {
            if(teraz==null||teraz.Rozdzial||ogrod.IsWorking)return null;
            for(int i=0;i<teraz.Nasiona;i++){string id=teraz.Nasiono(i);if(ogrod.OwnedSeedCount(id)>0&&ogrod.CanGrowSpecies(id))return id;}
            for(int i=0;i<teraz.Gatunki;i++){string id=teraz.Gatunek(i);if(ogrod.OwnedSeedCount(id)>0&&ogrod.CanGrowSpecies(id))return id;}
            return null;
        }
        int PustaRabata()
        {
            var plants=ogrod.state?.plants;if(plants==null)return -1;int wybrana=ogrod.SelectedBed;
            int count=Math.Min(plants.Length,ogrod.beds?.Length??0);
            if(wybrana>=0&&wybrana<count&&plants[wybrana]!=null&&!plants[wybrana].planted&&wybrana!=ogrod.WorkingBed)return wybrana;
            for(int i=0;i<count;i++)if(plants[i]!=null&&!plants[i].planted&&i!=ogrod.WorkingBed)return i;return -1;
        }
        void OdswiezCta()
        {
            string owned=NasionoDoPosadzenia();int bed=PustaRabata();string id=bed>=0?owned:null;
            if(gatunekCta!=id){gatunekCta=id;przyciskTekst.text=id==null?"Do ogrodu":"Posadź teraz";}
            wskazowka.text=teraz.Rozdzial?"":owned!=null&&bed<0?"Nasiona czekają w Spiżarni na wolną rabatkę.":id!=null?ogrod.SpeciesName(id):teraz.Prezent?"Kolejny prezent jutro.":teraz.Nasiona>0?"Te nasiona zostały już wykorzystane.":"";
            akcja.interactable=!zamykanie&&!przyjetaAkcja&&wiek>=(teraz.Rozdzial?0.8f:0.65f);
        }
        public void Akcja()
        {
            if(!Widoczna||zamykanie||przyjetaAkcja||wiek<(teraz.Rozdzial?0.8f:0.65f))return;przyjetaAkcja=true;
            // Zapas i wolną rabatę sprawdzamy ponownie po animacji zamknięcia.
            doPosadzenia=PustaRabata()>=0?NasionoDoPosadzenia():null;Zamknij();
        }
        public void Zamknij(){if(!Widoczna||zamykanie)return;zamykanie=true;akcja.interactable=false;zamknij.interactable=false;}
        void Zakoncz()
        {
            string id=doPosadzenia;doPosadzenia=null;oslona.gameObject.SetActive(false);teraz=null;gatunekCta=null;UstawBlokade(false);spokoj=0;
            if(id==null||!ogrod||!ReferenceEquals(profil,ogrod.state))return;
            int indeks=PustaRabata();if(indeks>=0&&ogrod.OwnedSeedCount(id)>0&&ogrod.CanGrowSpecies(id)&&ogrod.PlantOwnedSeed(indeks,id)){WykonaneSadzenia++;gra.ZglosAktywnosc();}
            else ogrod.Status("Nasiona zostają w Spiżarni. Posadzisz je w wolnej rabatce.");
        }
        void UstawBlokade(bool wlacz)
        {
            if(blokada==wlacz)return;blokada=wlacz;
            if(wlacz)
            {
                stareInterakcje=hudGrupa.interactable;stareRaycasty=hudGrupa.blocksRaycasts;hudGrupa.interactable=false;hudGrupa.blocksRaycasts=false;
                if(fokus){staryModal=fokus.PresentationModalOpen;fokus.PresentationModalOpen=true;}
                staraKamera=gra.kamera&&gra.kamera.enabled;if(gra.kamera)gra.kamera.enabled=false;
                // NativeGarden still refreshes active Text/Image children while the modal is visible.
                for(int i=0;i<schowane.Length;i++)if(schowane[i])
                {
                    schowaneAlfy[i]=schowane[i].alpha;schowaneInterakcje[i]=schowane[i].interactable;schowaneRaycasty[i]=schowane[i].blocksRaycasts;
                    schowane[i].alpha=0;schowane[i].interactable=false;schowane[i].blocksRaycasts=false;
                }
            }
            else
            {
                if(hudGrupa){hudGrupa.interactable=stareInterakcje;hudGrupa.blocksRaycasts=stareRaycasty;}
                if(fokus)fokus.PresentationModalOpen=staryModal;
                if(gra&&gra.kamera)gra.kamera.enabled=staraKamera;
                for(int i=0;i<schowane.Length;i++)if(schowane[i])
                {schowane[i].alpha=schowaneAlfy[i];schowane[i].interactable=schowaneInterakcje[i];schowane[i].blocksRaycasts=schowaneRaycasty[i];}
            }
        }
        public void Przerwij()
        {kolejka.Wyczysc();if(oslona)oslona.gameObject.SetActive(false);UstawBlokade(false);teraz=null;gatunekCta=doPosadzenia=null;zamykanie=przyjetaAkcja=false;wiek=postep=spokoj=0;}
    }
}

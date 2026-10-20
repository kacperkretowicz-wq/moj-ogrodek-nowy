using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

// Pure copy/queue rules, followed by a separate generated-hierarchy LayoutValidator.
public class MapaNagrodyTests
{
    static Type Typ(string name)=>AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType(name)).First(t=>t!=null);
    static object Pole(object o,string n)=>o.GetType().GetField(n).GetValue(o);
    static void Pole(object o,string n,object v)=>o.GetType().GetField(n).SetValue(o,v);
    static object Metoda(object o,string n,params object[] a)=>o.GetType().GetMethod(n).Invoke(o,a);
    static object Wlasciwosc(object o,string n)=>o.GetType().GetProperty(n).GetValue(o);
    static object Nowy(string n,params object[] a)=>Activator.CreateInstance(Typ(n),a);
    static object Postep(int from,int to,int coins,string[] species=null,string[] seeds=null)
    {
        var c=Nowy("GardenProgressionChange");Pole(c,"fromLevel",from);Pole(c,"level",to);Pole(c,"coins",coins);
        Pole(c,"species",species??Array.Empty<string>());Pole(c,"giftSpecies",seeds??Array.Empty<string>());
        return Typ("Ember.Mapa.MapaNagrodaDane").GetMethod("Postep").Invoke(null,new[]{c});
    }
    static object Rozdzial(string id,string title="Kwiaty dla sąsiadki")
    {
        var r=Nowy("GardenStoryClaimReceipt",id,title,60,20,1);
        return Typ("Ember.Mapa.MapaNagrodaDane").GetMethod("Kronika").Invoke(null,new[]{r});
    }
    static object Kolejka()=>Nowy("Ember.Mapa.MapaKolejkaNagrod");

    [Test]
    public void WynikPokazuJestKopiaRzeczywistegoWyniku()
    {
        var c=Nowy("GardenProgressionChange");var species=new[]{"basil"};var seeds=new[]{"basil","basil"};
        Pole(c,"fromLevel",1);Pole(c,"level",4);Pole(c,"coins",45);Pole(c,"species",species);Pole(c,"giftSpecies",seeds);
        var dane=Typ("Ember.Mapa.MapaNagrodaDane").GetMethod("Postep").Invoke(null,new[]{c});
        species[0]="zmiana";seeds[0]="zmiana";Pole(c,"coins",999);
        Assert.That(Pole(dane,"Monety"),Is.EqualTo(45));Assert.That(Metoda(dane,"Gatunek",0),Is.EqualTo("basil"));
        Assert.That(Metoda(dane,"Nasiono",0),Is.EqualTo("basil"));Assert.That(Wlasciwosc(dane,"Nasiona"),Is.EqualTo(2));
    }
    [Test]
    public void RozdzialPoprzedzaAwansTejSamejNagrody()
    {
        var q=Kolejka();Metoda(q,"Dodaj",Postep(1,2,10,seeds:new[]{"basil"}));Metoda(q,"Dodaj",Rozdzial("first_spring"));
        Assert.That(Pole(Metoda(q,"Wez"),"RozdzialId"),Is.EqualTo("first_spring"));
        var level=Metoda(q,"Wez");Assert.That(Pole(level,"Stopien"),Is.EqualTo(2));Assert.That(Pole(level,"Monety"),Is.EqualTo(10));
    }
    [Test]
    public void LaczenieAwansowZachowujePaczkiIOdkryciaBezPowtorek()
    {
        var q=Kolejka();Metoda(q,"Dodaj",Postep(1,2,10,new[]{"basil"},new[]{"basil"}));
        Metoda(q,"Dodaj",Postep(2,4,35,new[]{"basil","zinnia"},new[]{"basil"}));
        Assert.That(Wlasciwosc(q,"Liczba"),Is.EqualTo(1));var dane=Metoda(q,"Wez");
        Assert.That(Pole(dane,"OdStopnia"),Is.EqualTo(1));Assert.That(Pole(dane,"Stopien"),Is.EqualTo(4));Assert.That(Pole(dane,"Monety"),Is.EqualTo(45));
        Assert.That(Wlasciwosc(dane,"Gatunki"),Is.EqualTo(2));Assert.That(Wlasciwosc(dane,"Nasiona"),Is.EqualTo(2));
    }
    [Test]
    public void PowtorzonyWynikNieTworzyDrugiegoPokazu()
    {
        var q=Kolejka();var dane=Postep(1,2,10,seeds:new[]{"basil"});
        Assert.That(Metoda(q,"Dodaj",dane),Is.True);Metoda(q,"Wez");Assert.That(Metoda(q,"Dodaj",dane),Is.False);
        Assert.That(Wlasciwosc(q,"Liczba"),Is.EqualTo(0));
    }
    [Test]
    public void KolejkaJestOgraniczonaIKolejnoscRozdzialowPozostajeStala()
    {
        var q=Kolejka();for(int i=0;i<17;i++)Metoda(q,"Dodaj",Rozdzial("chapter-"+i));
        Assert.That(Wlasciwosc(q,"Liczba"),Is.EqualTo(16));Assert.That(Wlasciwosc(q,"Pominiete"),Is.EqualTo(1));
        for(int i=0;i<16;i++)Assert.That(Pole(Metoda(q,"Wez"),"RozdzialId"),Is.EqualTo("chapter-"+i));
        Assert.That(Metoda(q,"Wez"),Is.Null);
    }
    [Test]
    public void NowyProfilResetujeKolejkeIZapamietanePokazy()
    {
        var q=Kolejka();var dane=Postep(1,2,10);Metoda(q,"Dodaj",dane);Metoda(q,"Wyczysc");
        Assert.That(Wlasciwosc(q,"Liczba"),Is.EqualTo(0));Assert.That(Metoda(q,"Dodaj",dane),Is.True);
    }
    [Test]
    public void ReceiptRozdzialuJestNiemutowalny()
    {
        var r=Nowy("GardenStoryClaimReceipt","first_spring","Pierwsza wiosna",60,20,1);
        Assert.That(r.GetType().GetFields(BindingFlags.Public|BindingFlags.Instance).All(f=>f.IsInitOnly),Is.True);
        var d=Typ("Ember.Mapa.MapaNagrodaDane").GetMethod("Kronika").Invoke(null,new[]{r});
        Assert.That(Pole(d,"Tytul"),Is.EqualTo("Pierwsza wiosna"));Assert.That(Pole(d,"Monety"),Is.EqualTo(60));
    }
    [Test]
    public void BrakZmianyNieDodajePokazuAGatunekBezAwansuJestOdkryciem()
    {
        var q=Kolejka();Assert.That(Metoda(q,"Dodaj",Postep(2,2,0)),Is.False);
        var odkrycie=Postep(2,2,0,new[]{"basil"});Assert.That(Metoda(q,"Dodaj",odkrycie),Is.True);
        Assert.That(Wlasciwosc(Metoda(q,"Wez"),"Awans"),Is.False);
    }
    [Test]
    public void WynikWieluAwansowLaczyNagrodyBezPrzepelnieniaLiczbyMonet()
    {
        var q=Kolejka();Metoda(q,"Dodaj",Postep(1,3,int.MaxValue));Metoda(q,"Dodaj",Postep(3,4,20));
        Assert.That(Pole(Metoda(q,"Wez"),"Monety"),Is.EqualTo(int.MaxValue));
    }
    [Test]
    public void ReceiptNiePokazujeUjemnejNagrody()
    {
        var r=Nowy("GardenStoryClaimReceipt","id","tytuł",-1,-2,-3);
        Assert.That(Pole(r,"coins"),Is.EqualTo(0));Assert.That(Pole(r,"wisdom"),Is.EqualTo(0));Assert.That(Pole(r,"dew"),Is.EqualTo(0));
    }
    [TestCase(-.2f,-.1f,1.4f,1.3f)]
    [TestCase(0f,0f,0f,0f)]
    public void SafeAreaJestNormalizowana(float x,float y,float w,float h)
    {
        var area=(Rect)Typ("Ember.Mapa.MapaNagroda").GetMethod("PoprawnyBezpiecznyObszar").Invoke(null,new object[]{new Rect(x,y,w,h)});
        Assert.That(area,Is.EqualTo(new Rect(0,0,1,1)));
    }

    // LayoutValidator A6/A7 checks the actual generated hierarchy with the actual atlas and font.
    // It does not assert draw calls or visual quality; those require the separate PlayMode capture.
    [TestCase(1080f,2340f)]
    [TestCase(1080f,1920f)]
    [TestCase(720f,1600f)]
    public void UkladNagrodySpelniaWalidator(float width,float height)
    {
        var ui=AssetDatabase.LoadAllAssetsAtPath("Assets/Art/Mapa/UI/ui_atlas.png").OfType<Sprite>().ToArray();
        var font=AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/Baloo2-ExtraBold.ttf");
        Assert.That(font&&ui.Length>0,Is.True,"production atlas and Baloo font are present");
        var entryType=Typ("Ember.Mapa.MapaUiSprite");var entries=Array.CreateInstance(entryType,ui.Length);
        for(int i=0;i<ui.Length;i++){var e=Activator.CreateInstance(entryType);Pole(e,"nazwa",ui[i].name);Pole(e,"sprite",ui[i]);entries.SetValue(e,i);}
        var root=new GameObject("Reward layout fixture");root.SetActive(false);
        var gardenRoot=new GameObject("Reward NativeGarden fixture");gardenRoot.SetActive(false);
        var overrideField=Typ("NativeGarden").GetField("SafeAreaOverride");var oldOverride=overrideField.GetValue(null);
        try
        {
            var gra=root.AddComponent(Typ("Ember.Mapa.MapaGra"));Pole(gra,"bezOgrodu",true);Pole(gra,"wyglad",entries);Pole(gra,"czcionkaTytul",font);
            var garden=gardenRoot.AddComponent(Typ("NativeGarden"));
            var save=Nowy("UnityGardenSave");Pole(save,"plants",Array.CreateInstance(Typ("GardenPlantState"),0));Pole(garden,"state",save);
            Pole(garden,"beds",Array.CreateInstance(Typ("GardenBed"),0));
            var hudGo=new GameObject("HUD",typeof(RectTransform),typeof(Canvas),typeof(CanvasGroup));hudGo.transform.SetParent(gardenRoot.transform,false);
            var hud=hudGo.GetComponent<Canvas>();hud.renderMode=RenderMode.WorldSpace;Pole(garden,"hud",hud);
            var hudGroup=hudGo.GetComponent<CanvasGroup>();hudGroup.interactable=false;hudGroup.blocksRaycasts=true;
            var panel=root.AddComponent(Typ("Ember.Mapa.MapaNagroda"));Metoda(panel,"Zbuduj",gra,garden,null);
            var overlay=root.GetComponentsInChildren<Canvas>(true).Single();overlay.renderMode=RenderMode.WorldSpace;
            overlay.GetComponent<UnityEngine.UI.CanvasScaler>().enabled=false;
            var canvasRect=(RectTransform)overlay.transform;
            float scale=Mathf.Sqrt(width/1080f*(height/2340f));
            canvasRect.sizeDelta=new Vector2(width/scale,height/scale);
            var show=panel.GetType().GetMethod("Pokaz",BindingFlags.Instance|BindingFlags.NonPublic);
            var progress=panel.GetType().GetField("postep",BindingFlags.Instance|BindingFlags.NonPublic);
            foreach(bool chapter in new[]{false,true})
            {
                var data=chapter?Rozdzial("layout-chapter","Najdłuższy pachnący bukiet dla serdecznej sąsiadki z przeciwległego końca wioski"):
                    Postep(1,8,2147483647,new[]{"silver_edelweiss","sapphire_iris","lucky_bamboo"},new[]{"silver_edelweiss","sapphire_iris","lucky_bamboo","basil"});
                string before=JsonUtility.ToJson(save);
                show.Invoke(panel,new[]{data});progress.SetValue(panel,1f);
                Assert.That(JsonUtility.ToJson(save),Is.EqualTo(before),"showing a discovery without owned seeds does not create stock or pay rewards");
                Assert.That(Wlasciwosc(panel,"MaSadzenie"),Is.False);
                Assert.That(Wlasciwosc(panel,"NapisAkcji"),Is.EqualTo("Do ogrodu"));
                foreach(var normalized in new[]{new Rect(.025f,.04f,.95f,.92f),new Rect(.07f,.07f,.86f,.84f)})
                {
                    overrideField.SetValue(null,normalized);Metoda(panel,"OdswiezUklad");
                    var safe=(RectTransform)Wlasciwosc(panel,"BezpiecznyObszar");
                    Assert.That(safe.anchorMin,Is.EqualTo(normalized.min));Assert.That(safe.anchorMax,Is.EqualTo(normalized.max));
                    safe.ForceUpdateRectTransforms();
                    foreach(var graphic in overlay.GetComponentsInChildren<UnityEngine.UI.Graphic>(true))
                    {
                        if(!graphic.gameObject.activeSelf||graphic.name=="Ciepłe tło"||graphic.name=="Strefa dotyku")continue;
                        var corners=new Vector3[4];graphic.rectTransform.GetWorldCorners(corners);
                        foreach(var c in corners)
                        {
                            Vector2 p=safe.InverseTransformPoint(c);
                            Assert.That(p.x,Is.InRange(safe.rect.xMin-.5f,safe.rect.xMax+.5f),graphic.name+" fits horizontal safe area");
                            Assert.That(p.y,Is.InRange(safe.rect.yMin-.5f,safe.rect.yMax+.5f),graphic.name+" fits vertical safe area");
                        }
                    }
                    var body=overlay.GetComponentsInChildren<UnityEngine.UI.Text>(true).Single(t=>t.name=="Treść");
                    Assert.That(body.preferredHeight,Is.LessThanOrEqualTo(body.rectTransform.rect.height+.5f),"long Polish reward text fits its box");
                    var atlasImages=overlay.GetComponentsInChildren<UnityEngine.UI.Image>(true).Where(i=>i.sprite).Select(i=>i.sprite.texture).Distinct().ToArray();
                    Assert.That(atlasImages.Length,Is.EqualTo(1),"all reward art uses the existing single atlas");
                    Assert.That(Wlasciwosc(panel,"PaczkiWidoczne"),Is.EqualTo(chapter?0:3));
                }
                Metoda(panel,"Przerwij");Assert.That(hudGroup.interactable,Is.False);Assert.That(hudGroup.blocksRaycasts,Is.True);
            }
        }
        finally{overrideField.SetValue(null,oldOverride);UnityEngine.Object.DestroyImmediate(root);UnityEngine.Object.DestroyImmediate(gardenRoot);}
    }
}

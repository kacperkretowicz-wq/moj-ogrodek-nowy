using System;
using System.IO;
using System.Linq;
using Ember.SceneBuild;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ember.W2Farm
{
    // W2 r17: mapa wg zdjęcia właściciela (17.10.2026). Polany w lesie, strumień z mostem,
    // plac targowy przy drodze ze wsi, miejsca z katalogu odblokowań z numerami poziomów.
    public static class W2R17
    {
        public const string Contract="W2-r17-wg-zdjecia";
        public static readonly string[] SignRoles={"tabliczka_lock_sign","tabliczka_targu","tabliczka_pary","tabliczka_budynku"};
        public static bool Is(JObject plan)=>(string)plan?["w2_budowa"]?["kontrakt"]==Contract;
        public static bool IsBuilt(W2Build built)=>built!=null&&Is(built.Plan);
        public static bool HasLevel(JToken o)=>o?["poziom_tabliczki"]!=null&&o["poziom_tabliczki"].Type==JTokenType.Integer;
        public static string LevelKey(JToken o)=>(string)o["tekst_tabliczki"]=="Wkrótce"?"wkrotce":((int)o["poziom_tabliczki"]).ToString();
        public static string LevelAsset(JToken o)=>W2FarmGenerator.Generated+"level-"+LevelKey(o)+".png";
        // Dla testów bez referencji do Newtonsoft: (id tabliczki, oczekiwany sprite numeru).
        public static (string id,string asset)[] ExpectedSignNumbers(W2Build built)=>
            ((JArray)built.Plan["layout_ogrodu"]["obiekty"]).Where(o=>SignRoles.Contains((string)o["rola_slotu"])&&HasLevel(o))
                .Select(o=>((string)o["id"],LevelAsset(o))).ToArray();
    }

    // Kontrakt r17 zastępuje szczegółowe reguły r12–r16 (20 działek X7, 50 przeszkód, zachodni stragan),
    // których układ wg zdjęcia świadomie nie ma. Zostaje rdzeń W1, harmonogram r8 i logika planu.
    public static class W2R17Contract
    {
        public static LogicReport Validate(JObject p,AssetRegistry registry)
        {
            var report=new LogicReport();
            void Check(string id,bool ok,string message)=>report.Findings.Add(new LogicFinding { Rule="W2-r17",Id=id,Pass=ok,Message=message,State="start" });
            var objects=(JArray)p["layout_ogrodu"]["obiekty"];
            JToken ById(string id)=>id==null?null:objects.FirstOrDefault(o=>(string)o["id"]==id);
            var source=JObject.Parse(File.ReadAllText("Tools/SceneLoop/W2/Source/r8/PLAN-r8.json"));
            var schedule=JObject.Parse(File.ReadAllText("Tools/SceneLoop/W2/Source/r8/harmonogram-r8.json"));
            var beds=objects.Where(o=>(string)o["typ"]=="grzadka").ToArray();
            Check("24 miejsca rabat",beds.Length==24&&beds.Count(o=>(bool?)o["chroniony"]==true)==6&&beds.Count(o=>(string)o["stan"]=="rezerwa")==18,
                "6 aktywnych i 18 ram rezerw jak w W1");
            Check("36 kwiatów",objects.Count(o=>(string)o["typ"]=="roslina")==36,"zachowane 36 kwiatów rabat");
            var house=ById("G01");
            Check("dom",house!=null&&(double)house["x"]==8&&(double)house["y"]==8&&(double)house["w"]==4&&(double)house["h"]==4,"dom W1 w miejscu z planu v3");
            Check("stół Basi",(bool?)ById("T")?["chroniony"]==true,"stół Basi chroniony");
            Check("katalog rabat",JToken.DeepEquals(p["rabaty_katalog"],source["rabaty_katalog"]),"pary rabat bez zmian progów i cen");
            Check("harmonogram r8",JToken.DeepEquals(p["harmonogram_odblokowan"],schedule),"terminy, pojedynczy cel i wykluczenia r8 bez zmian");
            var catalogue=p["katalog_odblokowan"]?["wpisy"] as JArray??new JArray();
            foreach(var lot in objects.Where(o=>(string)o["typ"]=="odblokowanie"))
            {
                string id=(string)lot["id"];
                var sign=ById((string)lot["tabliczka"]?["id"]);
                int level=(int?)lot["poziom_propozycja_W7"]??-1;
                Check(id+" tabliczka",sign!=null&&(string)sign["parent"]==id&&(string)sign["rola_slotu"]=="tabliczka_lock_sign"&&
                    (bool?)sign["zablokowany"]==true&&W2R17.HasLevel(sign)&&(int)sign["poziom_tabliczki"]==level,
                    "jedna zamknięta tabliczka z poziomem tej działki");
                string kid=(string)lot["katalog_id"];
                var entry=catalogue.FirstOrDefault(w=>(string)w["id"]==kid);
                bool levelOk=kid=="zwierzeta"?level==0&&(string)sign?["tekst_tabliczki"]=="Wkrótce":entry!=null&&(int?)entry["stopien"]==level;
                Check(id+" poziom z katalogu",levelOk,"liczba na tabliczce = stopień z katalogu odblokowań ("+kid+")");
                Check(id+" zamknięta",(string)lot["stan_odblokowania"]=="Soon"&&(bool?)lot["zakup_dozwolony"]==false&&(bool?)lot["zablokowany"]==true&&
                    new[]{"produkcja","zbiory","ruch_npc"}.All(k=>(bool?)lot["aktywnosc_przed_odblokowaniem"]?[k]==false),
                    "zamknięte miejsce bez produkcji, zbiorów i ruchu NPC");
                Check(id+" poza rdzeniem",(double)lot["x"]>=20||(double)lot["y"]>=20||(double)lot["x"]+(double)lot["w"]<=0||(double)lot["y"]+(double)lot["h"]<=0,
                    "miejsce poza chronionym rdzeniem 20×20");
                var slots=(lot["sloty"] as JArray)?.Select(x=>(string)x).ToArray()??Array.Empty<string>();
                Check(id+" sloty",slots.Length>0&&slots.All(s=>ById(s)!=null)&&sign!=null&&slots.Contains((string)sign["id"]),
                    "sloty działki to jej płot i tabliczka (rysowane)");
            }
            foreach(var sign in objects.Where(o=>W2R17.SignRoles.Contains((string)o["rola_slotu"])))
                Check((string)sign["id"]+" numer",W2R17.HasLevel(sign)&&File.Exists(W2R17.LevelAsset(sign)),"numer poziomu wypalony na desce tabliczki");
            var stall=ById("S");var market=p["strefa_targu"];
            Check("plac targowy",stall!=null&&(string)stall["asset"]=="Assets/ImportedEmber/Inbox/Buildings/w4-stall-l1.png"&&(bool?)stall["zablokowany"]==true&&
                (bool?)market?["zablokowana_od_startu"]==true&&(int?)market?["poziom"]==1&&market?["wielokat"] is JArray plaza&&plaza.Count>=4,
                "osobny zamknięty plac targowy W4 (bez beczek), poziom 1, przy drodze ze wsi");
            var frame=(JArray)p["definicja_kadru"]["granice_rzutowane_XY_u"];
            foreach(var o in objects.Where(o=>W2R17.SignRoles.Contains((string)o["rola_slotu"])||(string)o["rola_slotu"]=="drogowskaz"))
            {
                double x=(double)o["x"]+(double)o["w"]/2,y=(double)o["y"]+(double)o["h"]/2,wx=(x-y)/2,wy=-(x+y)/4;
                Check((string)o["id"]+" kadr",wx>=(double)frame[0]&&wx<=(double)frame[2]&&-wy>=(double)frame[1]&&-wy<=(double)frame[3],
                    "tabliczka/drogowskaz w kadrze całej mapy");
            }
            return report;
        }

        public static LogicReport Layout(W2Build built)
        {
            var report=Validate(built.Plan,built.Registry);
            void Check(string id,bool ok,string message)=>report.Findings.Add(new LogicFinding { Rule="LayoutValidator-W2-r17",Id=id,Pass=ok,Message=message,State="start" });
            var items=built.Items.ToArray();var plan=(JArray)built.Plan["layout_ogrodu"]["obiekty"];
            var worldOrders=W2FarmGenerator.WorldSortingOrders(built.Root);
            Check("sortowanie swiata",worldOrders.All(e=>e.Key is SortingGroup group
                ?group.sortingLayerID==0&&group.sortingOrder==e.Value
                :((Renderer)e.Key).sortingLayerID==0&&((Renderer)e.Key).sortingOrder==e.Value),
                "unikalny order grup: głębia, Y, stałe ID");
            Check("izolacja",built.Root.gameObject.scene==built.Scene&&built.Root.transform.parent==null&&built.Root.geometryPreview,"osobna scena W2, bez runtime ekonomii");
            Check("identyfikatory",items.Select(i=>i.id).Distinct().Count()==items.Length,"unikalne ID");
            Check("rabaty",items.Count(i=>i.kind=="grzadka")==24&&items.Count(i=>i.kind=="grzadka"&&i.protectedObject)==6,"24 miejsca rabat, w tym 6 chronionych");
            Check("ziemia rabat",items.Where(i=>i.kind=="grzadka").All(i=>(bool)i.transform.Find("Soil")?.GetComponent<SpriteRenderer>()==i.protectedObject),
                "ziemia wyłącznie w 6 aktywnych; 18 rezerw to ramy");
            var flowers=items.Where(i=>i.kind=="roslina").ToArray();
            Check("kwiaty",flowers.Length==36&&flowers.All(i=>i.protectedObject&&!i.gameObject.activeSelf&&i.transform.parent.GetComponent<W2SceneItem>()?.kind=="grzadka"),
                "36 zachowanych nieaktywnych dzieci właściwych rabat");
            Check("stol",items.Single(i=>i.id=="T").protectedObject,"stół Basi zachowany");
            foreach(var o in plan.Where(o=>(string)o["typ"]!="granica"))
            {
                string id=(string)o["id"];var item=items.SingleOrDefault(i=>i.id==id);
                if((string)o["typ"]=="odblokowanie")
                {
                    Check(id+" polana",item&&item.locked&&item.GetComponentsInChildren<MeshRenderer>(true).Length==0,"zamknięte miejsce bez wypełnionego rombu");
                    continue;
                }
                bool drawn=(bool?)o["rysuj"]!=false&&(string)o["stan"]!="zamkniete";
                if(!drawn||(string)o["typ"]=="roslina") continue;
                var e=built.Registry.Get((string)o["rejestr"]);
                var p=e?.Anchor=="stopy"&&o["stopy"]!=null?o["stopy"]:new JArray((double)o["x"]+(double)o["w"]/2,(double)o["y"]+(double)o["h"]/2);
                var expected=W2FarmGenerator.Project((double)p[0],(double)p[1]);
                Check(id+" kotwica",item&&Vector2.Distance(item.transform.position,expected)<1e-4f,"pozycja z planu, pivot tylko na instancji");
                if(!item) continue;
                Check(id+" cien",item.contactShadow&&item.contactShadow.gameObject.activeInHierarchy&&
                    item.contactShadow.sharedMaterial.shader.name=="Ember/W2/MultiplyShadow","cień kontaktowy multiply przy podstawie");
                var group=item.GetComponent<SortingGroup>();
                Check(id+" sortowanie",group&&worldOrders.TryGetValue(group,out int order)&&group.sortingOrder==order,"Y podstawy i stałe ID, unikalny order");
                if(W2R17.SignRoles.Contains((string)o["rola_slotu"]))
                {
                    var n=item.levelNumber;
                    Check(id+" numer",W2R17.HasLevel(o)&&n&&n.enabled&&n.sprite&&n.transform.parent==item.transform&&
                        AssetDatabase.GetAssetPath(n.sprite)==W2R17.LevelAsset(o),"numer poziomu z katalogu na desce tabliczki");
                }
            }
            Check("bez etykiet",built.Root.GetComponentsInChildren<TextMesh>(true).Length==0,"brak tekstowych etykiet świata");
            Check("plot rdzenia z przesel",items.Count(i=>i.kind=="plot_rdzenia")==0&&plan.Count(o=>(string)o["rola_slotu"]=="plot_rdzenia")>=40,
                "płot rdzenia z przęseł-sprite'ów z cieniem (bez linii proceduralnych)");
            var camera=built.Root.phoneCamera;
            Check("kamera",camera.orthographic&&camera.transparencySortMode==TransparencySortMode.CustomAxis&&
                camera.transparencySortAxis==Vector3.up&&Math.Abs(camera.aspect-1080f/2340)<1e-5,"telefon 1080×2340, cała mapa, izometria 2:1");
            Check("brak skryptow gry",built.Root.GetComponentsInChildren<MonoBehaviour>(true).All(m=>m is W2SceneItem||m is W2FarmRoot),
                "brak systemów zapisu, awatara i aktywnej gospodarki");
            return report;
        }
    }
}

using System;
using System.Linq;
using Ember.SceneBuild;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ember.W2Farm
{
    public static class W2LayoutValidator
    {
        // Validate a restored hierarchy against the same source contract without
        // exposing JSON types to the Unity test assembly.
        public static LogicReport Check(W2Build source,W2FarmRoot restored)=>Check(new W2Build {
            Scene=restored.gameObject.scene,Root=restored,Plan=source.Plan,Manifest=source.Manifest,Registry=source.Registry
        });
        public static LogicReport Check(W2Build built)
        {
            if(W2R17.Is(built.Plan)) return W2R17Contract.Layout(built);
            var report=W2PlanContract.Validate(built.Plan.ToString(),built.Registry);
            void Check(string id,bool ok,string message)=>report.Findings.Add(new LogicFinding { Rule="LayoutValidator-W2",Id=id,Pass=ok,Message=message,State="start" });
            var items=built.Items.ToArray();var plan=(JArray)built.Plan["layout_ogrodu"]["obiekty"];
            var worldOrders=W2FarmGenerator.WorldSortingOrders(built.Root);
            Check("sortowanie swiata",worldOrders.All(e=>e.Key is SortingGroup group
                ?group.sortingLayerID==0&&group.sortingOrder==e.Value
                :((Renderer)e.Key).sortingLayerID==0&&((Renderer)e.Key).sortingOrder==e.Value),
                "unikalny order grup i geometrii płotu: głębia, Y, stałe ID; bez remisów zależnych od instanceID");
            Check("izolacja",built.Root.gameObject.scene==built.Scene&&built.Root.transform.parent==null&&built.Root.geometryPreview,"osobna scena W2, bez runtime ekonomii");
            Check("identyfikatory",items.Select(i=>i.id).Distinct().Count()==items.Length,"unikalne ID");
            Check("rabaty",items.Count(i=>i.kind=="grzadka")==24&&items.Count(i=>i.kind=="grzadka"&&i.protectedObject)==6,"24 miejsca rabat, w tym 6 chronionych");
            Check("ziemia rabat",items.Where(i=>i.kind=="grzadka").All(i=>
                (bool)i.transform.Find("Soil")?.GetComponent<SpriteRenderer>()==i.protectedObject),"ziemia wyłącznie w 6 aktywnych; 18 rezerw to ramy");
            var flowers=items.Where(i=>i.kind=="roslina").ToArray();
            Check("kwiaty",flowers.Length==36&&flowers.All(i=>i.protectedObject&&!i.gameObject.activeSelf&&i.transform.parent.GetComponent<W2SceneItem>()?.kind=="grzadka"),"36 zachowanych nieaktywnych dzieci właściwych rabat");
            Check("stol",items.Single(i=>i.id=="T").protectedObject,"stół Basi zachowany");
            foreach(var o in plan.Where(o=>(string)o["typ"]!="granica"))
            {
                string id=(string)o["id"];var item=items.SingleOrDefault(i=>i.id==id);
                var e=built.Registry.Get((string)o["rejestr"]);
                var p=e?.Anchor=="stopy"&&o["stopy"]!=null?o["stopy"]:new JArray((double)o["x"]+(double)o["w"]/2,(double)o["y"]+(double)o["h"]/2);
                var expected=W2FarmGenerator.Project((double)p[0],(double)p[1]);
                Check(id+" kotwica",item&&Vector2.Distance(item.transform.position,expected)<1e-4f,"pozycja z planu, pivot tylko na instancji");
                if(!item||item.kind=="odblokowanie") continue;
                Check(id+" cien",item.contactShadow&&Mathf.Abs(item.shadowDarkening-.38f)<.0001f&&item.shadowCast.x>0&&item.shadowCast.y<0&&item.contactShadow.sharedMaterial.shader.name=="Ember/W2/MultiplyShadow","miękki cień multiply zielenią, prawo–dół, V −38%");
                var shadowSpec=built.Manifest["shadows"]?[item.registryId];
                if(shadowSpec!=null&&item.visual)
                {
                    var expectedContact=(Vector2)item.transform.position+new Vector2((float)shadowSpec["contact"][0],(float)shadowSpec["contact"][1]);
                    var expectedCenter=(Vector2)item.transform.position+new Vector2((float)shadowSpec["center"][0],(float)shadowSpec["center"][1]);
                    var entry=built.Registry.Get(item.registryId);var sprite=item.visual.sprite;
                    // Read the actual rendered transform, so moving Visuals alone
                    // cannot leave a valid-looking metadata contact underneath it.
                    float baseY=item.visual.transform.TransformPoint(new Vector3(0,
                        (sprite.rect.height-entry.AlphaY1-1-sprite.pivot.y)/sprite.pixelsPerUnit,0)).y;
                    var expectedSize=new Vector2((float)shadowSpec["size_u"][0],(float)shadowSpec["size_u"][1]);
                    Check(id+" kontakt z ziemia",item.contactShadow&&item.contactShadow.enabled&&
                        (item.kind=="roslina"||item.contactShadow.gameObject.activeInHierarchy)&&
                        Vector2.Distance(item.shadowContact,expectedContact)<.001f&&
                        Vector2.Distance(item.contactShadow.bounds.center,expectedCenter)<.001f&&
                        Vector2.Distance(item.contactShadow.bounds.size,expectedSize)<.001f&&
                        Mathf.Abs(item.shadowContact.y-baseY)<=.035f,
                        "cień przy rzeczywistej dolnej alfie; offset ≤0,035 u, brak przesunięcia instancji");
                }
                var group=item.GetComponent<SortingGroup>();
                Check(id+" sortowanie",group&&worldOrders.TryGetValue(group,out int order)&&group.sortingOrder==order,"Y podstawy/stóp i stałe ID, unikalny order W2");
            }
            var lots=items.Where(i=>i.kind=="odblokowanie").ToArray();
            Check("poziomy sceny",lots.All(l=>l.proposedLevel==(int)plan.Single(o=>(string)o["id"]==l.id)["poziom_propozycja_W7"]),"proponowany poziom zachowany w scenie/prefabie");
            var orderedLots=lots.OrderBy(l=>(l.footprint.center-new Vector2(10,10)).sqrMagnitude).ThenBy(l=>l.id,StringComparer.Ordinal).ToArray();
            Check("monotonicznosc poziomow",orderedLots.Zip(orderedLots.Skip(1),(a,b)=>a.proposedLevel<b.proposedLevel).All(v=>v),
                "poziomy ściśle rosną z odległością w kratkach od środka rdzenia");
            var fence=items.Where(i=>i.kind=="plot_rdzenia").ToArray();
            Check("plot rdzenia cienie",fence.Length>=60&&fence.All(i=>i.contactShadow&&i.shadowCast.x>0&&i.shadowCast.y<0&&Mathf.Abs(i.shadowDarkening-.38f)<.0001f&&i.contactShadow.sharedMaterial.shader.name=="Ember/W2/MultiplyShadow"),"każde proceduralne przęsło ma kontaktowy cień multiply");
            // Every lock sprite, including unreferenced/inactive ones, needs a parcel.
            var signPlans=plan.Where(o=>(string)o["rola_slotu"]=="tabliczka_lock_sign").ToArray();
            Check("dzialki",lots.Length==20&&lots.All(i=>i.locked&&i.GetComponentsInChildren<MeshRenderer>().Length==5),"20 zamkniętych, ciągłych obrysów i wypełnień łąki");
            Check("tabliczki",signPlans.Length==lots.Length&&signPlans.All(o=>lots.Any(l=>l.id==(string)o["parent"]))&&
                lots.All(l=>signPlans.Count(o=>(string)o["parent"]==l.id)==1)&&
                signPlans.All(o=>items.Count(i=>i.id==(string)o["id"]&&i.locked&&i.visual&&
                    i.sourceAsset?.EndsWith("/lock-sign.png",StringComparison.Ordinal)==true&&
                    ValidLevelNumber(i,(int)plan.Single(l=>(string)l["id"]==(string)o["parent"])["poziom_propozycja_W7"]))==1),
                "jedna tabliczka W4 i mała liczba na desce, we wspólnej skali assetu, na działkę");
            Check("klodki z dzialka i numerem",AllLockSignsHaveParcelAndNumber(built),
                "każdy rzeczywisty sprite kłódki ma numer poziomu i powiązaną widoczną działkę");
            Check("bez etykiet",built.Root.GetComponentsInChildren<TextMesh>(true).Length==0&&
                items.Count(i=>i.levelNumber)==lots.Length+1,"brak tekstowych etykiet świata; tylko 20 liczb działek i poziom 2 targu");
            foreach(var lot in plan.Where(o=>(string)o["typ"]=="odblokowanie"))
                Check((string)lot["id"]+" bez aktywnosci",new[]{"produkcja","zbiory","ruch_npc"}.All(k=>(bool?)lot["aktywnosc_przed_odblokowaniem"]?[k]==false),"zamknięta działka bez produkcji, zbiorów i ruchu NPC");
            var house=items.Single(i=>i.id=="G01");var stall=items.Single(i=>i.id=="S");
            Check("stragan zachod",stall.transform.position.x<house.transform.position.x-built.Registry.HouseWidth/2&&stall.footprint.xMax<house.footprint.xMin,"zachodnia droga, poza osią domu");
            Check("stragan od domu",Vector2.Distance(stall.transform.position,house.transform.position)>=2*built.Registry.HouseWidth,"co najmniej 2 szerokości domu od środka domu");
            var stallPlan=plan.Single(o=>(string)o["id"]=="S");var client=stallPlan["klient"];
            var clientPosition=(Vector2)stall.transform.position+W2FarmGenerator.Project((double)client[0],(double)client[1])-
                W2FarmGenerator.Project((double)stallPlan["x"]+(double)stallPlan["w"]/2,(double)stallPlan["y"]+(double)stallPlan["h"]/2);
            var westRoad=built.Plan["layout_ogrodu"]["sciezki"].Single(p=>(string)p["id"]=="P7-zachod-laka")["punkty"]
                .Select(q=>W2FarmGenerator.Project((double)q[0],(double)q[1])).ToArray();
            Check("stragan przy drodze",westRoad.Zip(westRoad.Skip(1),(a,b)=>SegmentDistance(clientPosition,a,b)).Min()<=built.Registry.HouseWidth/4,
                "punkt klienta najwyżej 0,25 D od zachodniej drogi");
            var camera=built.Root.phoneCamera;
            foreach(var item in items.Where(i=>i.kind=="odblokowanie"||
                i.sourceAsset?.EndsWith("/lock-sign.png",StringComparison.Ordinal)==true||
                plan.Any(o=>(string)o["id"]==i.id&&(string)o["rola_slotu"]=="plot_dzialki")))
            {
                var bounds=item.kind=="odblokowanie"?item.GetComponentsInChildren<MeshRenderer>().Select(r=>r.bounds).Aggregate((a,b)=>{a.Encapsulate(b);return a;}):Visible(item,built.Registry);
                Check(item.id+" telefon",InFrame(camera,bounds,W2PlanContract.PhoneMarginPixels),"cała działka/płot/tabliczka, 18 px od krawędzi telefonu");
            }
            var obstacles=plan.Where(o=>o["oczyszczanie"]!=null).ToArray();
            Check("przeszkody sceny",obstacles.Length==50&&obstacles.All(o=> {
                var item=items.Single(i=>i.id==(string)o["id"]);var r=o["oczyszczanie"];
                return item.visual&&item.contactShadow&&
                    item.removalCost==(int)r["koszt"]["monety"]&&item.removalSeconds==(int)r["czas_s"]&&
                    item.removalDay==8&&item.removalXp==(int)r["nagroda"]["xp"]&&
                    item.removalKind==(string)o["rodzaj_przeszkody"]&&
                    item.removalMaterial==((JObject)r["nagroda"]["materialy"]).Properties().Single().Name;
            }),"50 sprite'ów świata z cieniem; koszt wyłącznie w danych, kontrakt r8 bez aktywnej ekonomii");
            Check("bez etykiet kosztu",NoCostLabels(built.Root),"zero oznaczeń kosztu, również nieaktywnych i bez referencji w metadanych");
            Check("kamera",camera.orthographic&&camera.transparencySortMode==TransparencySortMode.CustomAxis&&
                camera.transparencySortAxis==Vector3.up&&Math.Abs(camera.aspect-1080f/2340)<1e-5,"stały telefon 1080×2340 i izometria 2:1");
            Check("dom w telefonie",InFrame(camera,Visible(house,built.Registry)),"rzeczywista alfa domu w stałym kadrze");
            Check("stragan w telefonie",InFrame(camera,Visible(stall,built.Registry)),"rzeczywista alfa straganu w stałym kadrze");
            foreach(var o in plan.Where(W2LandscapeContract.IsPhoneEquipment))
            {
                var item=items.SingleOrDefault(i=>i.id==(string)o["id"]);
                Check((string)o["id"]+" widoczne wyposazenie",item&&item.visual&&item.visual.enabled&&
                    item.visual.gameObject.activeInHierarchy&&InFrame(camera,Visible(item,built.Registry),24),
                    "rzeczywisty sprite wyposażenia aktywny, pełna alfa z marginesem 24 px");
            }
            Check("brak skryptow gry",built.Root.GetComponentsInChildren<MonoBehaviour>(true).All(m=>m is W2SceneItem||m is W2FarmRoot),"brak systemów zapisu, awatara i aktywnej gospodarki");
            return report;
        }
        public static bool AllLockSignsHaveParcelAndNumber(W2Build built)
        {
            var items=built.Items.ToArray();var plan=(JArray)built.Plan["layout_ogrodu"]["obiekty"];
            var lots=items.Where(i=>i.kind=="odblokowanie").ToArray();
            var sprites=built.Root.GetComponentsInChildren<SpriteRenderer>(true).Where(r=>
                AssetDatabase.GetAssetPath(r.sprite).EndsWith("/lock-sign.png",StringComparison.Ordinal)).ToArray();
            return sprites.Length==lots.Length+1&&items.Count(i=>
                i.sourceAsset?.EndsWith("/lock-sign.png",StringComparison.Ordinal)==true)==sprites.Length&&
                sprites.All(r=> {
                    var sign=r.GetComponentInParent<W2SceneItem>(true);
                    if(!sign||sign.visual!=r||!r.enabled||!r.gameObject.activeInHierarchy||!sign.locked)return false;
                    var record=plan.SingleOrDefault(o=>(string)o["id"]==sign.id);
                    if((string)record?["rola_slotu"]=="tabliczka_targu")
                        return sign.id=="TARG-lock"&&(string)record["parent"]=="S"&&items.Single(i=>i.id=="S").locked&&ValidLevelNumber(sign,2);
                    if((string)record?["rola_slotu"]!="tabliczka_lock_sign")return false;
                    var lot=lots.SingleOrDefault(l=>l.id==(string)record["parent"]);
                    return lot&&lot.locked&&lot.gameObject.activeInHierarchy&&lot.proposedLevel>0&&
                        sign.proposedLevel==lot.proposedLevel&&
                        lot.GetComponentsInChildren<MeshRenderer>().Count(m=>m.enabled&&m.gameObject.activeInHierarchy)==5&&
                        ValidLevelNumber(sign,lot.proposedLevel);
                });
        }
        public static bool NoCostLabels(W2FarmRoot root)=>
            root.GetComponentsInChildren<W2SceneItem>(true).All(i=>!i.removalBadge)&&
            root.GetComponentsInChildren<SpriteRenderer>(true).All(r=>
                !AssetDatabase.GetAssetPath(r.sprite).StartsWith(W2FarmGenerator.Generated+"cost-",StringComparison.Ordinal)&&
                !r.name.StartsWith("Oczyszczanie −",StringComparison.Ordinal));
        static float SegmentDistance(Vector2 p,Vector2 a,Vector2 b)
        { var v=b-a;return Vector2.Distance(p,a+v*(v.sqrMagnitude==0?0:Mathf.Clamp01(Vector2.Dot(p-a,v)/v.sqrMagnitude))); }
        static bool ValidLevelNumber(W2SceneItem sign,int level)
        {
            var number=sign.levelNumber;var visual=sign.visual;
            return number&&number.enabled&&number.gameObject.activeInHierarchy&&number.sprite&&
                AssetDatabase.GetAssetPath(number.sprite)==W2FarmGenerator.Generated+"level-"+level+".png"&&
                number.sprite.rect.size==visual.sprite.rect.size&&number.sprite.pivot==visual.sprite.pivot&&
                number.transform.parent==sign.transform&&number.sortingOrder==2&&
                number.transform.localPosition==visual.transform.localPosition&&
                number.transform.localScale==visual.transform.localScale&&
                number.transform.localRotation==visual.transform.localRotation;
        }
        public static Bounds Visible(W2SceneItem item,AssetRegistry registry)=>PlanSceneBuilder.AlphaBounds(registry,registry.Get(item.registryId),item.transform.position);
        static bool InFrame(Camera camera,Bounds b,int marginPixels=0)
        {
            var a=camera.WorldToViewportPoint(b.min);var z=camera.WorldToViewportPoint(b.max);
            float mx=marginPixels/1080f,my=marginPixels/2340f;
            return a.x>=mx&&a.y>=my&&z.x<=1-mx&&z.y<=1-my;
        }
    }
}

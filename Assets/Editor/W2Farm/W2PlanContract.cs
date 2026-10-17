using System;
using System.IO;
using System.Linq;
using Ember.SceneBuild;
using Newtonsoft.Json.Linq;

namespace Ember.W2Farm
{
    // Pure data checks: shared by EditMode and the offline C# runner.
    public static class W2PlanContract
    {
        public const int PhoneMarginPixels=18;
        public static LogicReport Validate(string text,AssetRegistry registry)
        {
            var p=JObject.Parse(text);
            if(W2R17.Is(p)) return W2R17Contract.Validate(p,registry);
            var objects=(JArray)p["layout_ogrodu"]["obiekty"];
            var source=JObject.Parse(File.ReadAllText("Tools/SceneLoop/W2/Source/r8/PLAN-r8.json"));
            var schedule=JObject.Parse(File.ReadAllText("Tools/SceneLoop/W2/Source/r8/harmonogram-r8.json"));
            var catalogue=JObject.Parse(File.ReadAllText("Tools/SceneLoop/W2/Source/r8/katalog-odblokowan-r8.json"));
            var report=new LogicReport();
            void Check(string id,bool ok,string message)=>report.Findings.Add(new LogicFinding {
                Rule="W2-r12",Id=id,Pass=ok,Message=message,State="start" });
            var lots=objects.Where(o=>(string)o["typ"]=="odblokowanie").ToArray();
            var house=objects.Single(o=>(string)o["id"]=="G01");var h=Position(house);
            double Distance(JToken o) { return Math.Sqrt(Math.Pow((double)o["x"]+(double)o["w"]/2-10,2)+Math.Pow((double)o["y"]+(double)o["h"]/2-10,2)); }
            var ordered=lots.OrderBy(Distance).ThenBy(o=>(string)o["id"],StringComparer.Ordinal).ToArray();
            var levels=ordered.Select(o=>(int)o["poziom_propozycja_W7"]).ToArray();
            Check("dzialki poza rdzeniem",lots.All(o=>(double)o["x"]>=20||(double)o["y"]>=20||
                (double)o["x"]+(double)o["w"]<=0||(double)o["y"]+(double)o["h"]<=0),"rezerwacje nie wchodzą w chroniony rdzeń 20×20");
            Check("poziomy",lots.Length==20&&levels.Distinct().Count()==20&&levels.Zip(levels.Skip(1),(a,b)=>b>a).All(v=>v),
                "20 unikalnych poziomów, ściśle rosnących z odległością w kratkach od środka rdzenia (10,10)");
            var lockSigns=objects.Where(o=>(string)o["rola_slotu"]!="tabliczka_targu"&&((string)o["asset"])?.EndsWith("/lock-sign.png",StringComparison.Ordinal)==true).ToArray();
            Check("klodki z dzialka i numerem",lockSigns.Length==lots.Length&&
                lots.All(l=>lockSigns.Count(s=>(string)s["parent"]==(string)l["id"])==1)&&
                lockSigns.All(s=> {
                    var lot=lots.SingleOrDefault(l=>(string)l["id"]==(string)s["parent"]);
                    return lot!=null&&(string)s["rola_slotu"]=="tabliczka_lock_sign"&&
                        (bool?)s["zablokowany"]==true&&(int?)lot["poziom_propozycja_W7"]>0&&
                        (string)lot["tabliczka"]?["id"]==(string)s["id"]&&
                        (int?)lot["tabliczka"]?["poziom"]==(int?)lot["poziom_propozycja_W7"]&&
                        lot["wielokat"] is JArray polygon&&polygon.Count>=4&&
                        (bool?)lot["w2_obrys"]?["ciagly"]==true&&
                        objects.Any(f=>(string)f["parent"]==(string)lot["id"]&&(string)f["rola_slotu"]=="plot_dzialki");
                }),
                "każda tabliczka kłódki ma numer i powiązaną działkę/ślad");
            var currentCatalogue=p["katalog_odblokowan"]["wpisy"].ToArray();
            int previous=0;
            Check("kolejne poziomy r8",ordered.All(o=> {
                int minimum=(int)catalogue["wpisy"].Single(e=>(string)e["w2"]==(string)o["id"])["stopien"];
                previous=Math.Max(minimum,previous+1);
                return (int)o["poziom_propozycja_W7"]==previous;
            }),"kolejny poziom ponad poprzednim i nie niższy niż minimum r8");
            Check("katalog r8",lots.All(o=> {
                var original=catalogue["wpisy"].Single(e=>(string)e["w2"]==(string)o["id"]);
                var entry=currentCatalogue.Single(e=>(string)e["w2"]==(string)o["id"]);
                int level=(int)o["poziom_propozycja_W7"];
                return level>=(int)original["stopien"]&&(int)entry["stopien"]==level&&
                    (int)o["tabliczka"]["poziom"]==level&&(int)o["cena"]["monety"]==(int)original["monety"]&&
                    (string)o["stan_odblokowania"]=="Soon"&&(bool?)o["zakup_dozwolony"]==false&&
                    schedule["wykluczone_z_zakupu"].Any(id=>(string)id==(string)o["katalog_id"]);
            }),"próg nie niższy od r8, spójny indeks/tabliczka; cena i blokada Soon zachowane");
            Check("harmonogram r8",JToken.DeepEquals(p["harmonogram_odblokowan"],schedule),
                "niezmienione terminy, pojedynczy cel, odstęp i wykluczenia r8");
            var beds=objects.Where(o=>(string)o["typ"]=="grzadka").ToArray();
            Check("24 miejsca r8",beds.Length==24&&beds.Count(o=>(bool?)o["chroniony"]==true)==6&&
                beds.Count(o=>(string)o["stan"]=="rezerwa")==18&&JToken.DeepEquals(p["rabaty_katalog"],source["rabaty_katalog"]),
                "6 aktywnych i 18 ram rezerw; dziewięć par r8 bez zmiany progów/cen");
            var obstacles=objects.Where(o=>o["oczyszczanie"]!=null).ToArray();
            var originalObjects=source["layout_ogrodu"]["obiekty"].ToArray();
            Check("50 przeszkod r8",obstacles.Length==50&&obstacles.Count(o=>(string)o["rodzaj_przeszkody"]=="drzewo")==10&&
                obstacles.Count(o=>(string)o["rodzaj_przeszkody"]=="krzak")==20&&obstacles.Count(o=>(string)o["rodzaj_przeszkody"]=="kamien")==20&&
                obstacles.All(o=> {
                    var original=originalObjects.SingleOrDefault(e=>(string)e["id"]==(string)o["id"]);
                    return original!=null&&JToken.DeepEquals(o["oczyszczanie"],original["oczyszczanie"])&&
                        (string)o["asset"]==(string)original["asset"]&&
                        (string)o["oznaczenie_kosztu"]==((int)o["oczyszczanie"]["koszt"]["monety"]).ToString();
                }),"10 drzew/20 krzaków/20 kamieni; ID, asset, koszt, czas, dzień 8 i nagroda r8");
            var stall=objects.Single(o=>(string)o["id"]=="S");
            Check("stragan wczesna blokada",(int)stall["od_poziomu"]==2&&!(bool)stall["dostepny_w_starcie"]&&
                (string)stall["stan_odblokowania"]=="Locked"&&(bool?)stall["zablokowany"]==true&&
                (string)stall["asset"]=="Assets/ImportedEmber/Inbox/Buildings/w4-stall-l1.png",
                "oryginał W4; zablokowany od startu, poziom 2 przed działkami");
            Check("plac targowy",p["strefa_targu"] is JObject market&&
                (bool?)market["zablokowana_od_startu"]==true&&(int?)market["poziom"]==2&&
                (string)market["dojscie"]=="P-stall"&&market["wielokat"] is JArray plaza&&plaza.Count>=4&&
                objects.Count(o=>(string)o["rola_slotu"]=="tabliczka_targu"&&(string)o["parent"]=="S"&&(bool?)o["zablokowany"]==true)==1&&
                p["layout_ogrodu"]["sciezki"].Any(path=>(string)path["id"]=="P-stall"),
                "osobny plac targowy z dojściem, kłódką i najwcześniejszym poziomem");
            Check("bez wozu w rdzeniu",!objects.Any(o=>(string)o["id"]=="GH")&&
                p["w2_odlozone"].Any(o=>(string)o["id"]=="GH"),"GH odłożona z kopią; brak mylącej sylwetki w rdzeniu");
            int mirrored=lots.Count(a=>lots.Any(b=>a!=b&&Math.Abs(Position(a)[0]-Position(b)[0])<.75&&
                Math.Abs(Position(a)[1]+Position(b)[1]-2*h[1])<.75));
            Check("asymetria dzialek",mirrored<=2,"maksymalnie jedna para lustrzana w tolerancji 0,75 u względem rdzenia");
            var frame=(JArray)p["definicja_kadru"]["granice_rzutowane_XY_u"];
            double pad=((double)frame[2]-(double)frame[0])*PhoneMarginPixels/1080;
            bool Inside(double x,double y)=>x>=(double)frame[0]+pad&&x<=(double)frame[2]-pad&&
                y>=-(double)frame[3]+pad&&y<=-(double)frame[1]-pad;
            foreach(var o in objects.Where(o=>(string)o["typ"]=="odblokowanie"||
                ((string)o["asset"])?.EndsWith("/lock-sign.png",StringComparison.Ordinal)==true||(string)o["rola_slotu"]=="plot_dzialki"))
            {
                bool fits;
                if((string)o["typ"]=="odblokowanie") fits=o["wielokat"].All(q=>Inside(((double)q[0]-(double)q[1])/2,-((double)q[0]+(double)q[1])/4));
                else {
                    var e=registry.Get((string)o["rejestr"]);double u=registry.UnitsPerPixel(e);var q=Position(o);
                    fits=Inside(q[0]+(e.AlphaX0-e.PivotX*e.PixelW)*u,q[1]+(e.PixelH-e.AlphaY1-1-e.PivotY*e.PixelH)*u)&&
                         Inside(q[0]+(e.AlphaX1+1-e.PivotX*e.PixelW)*u,q[1]+(e.PixelH-e.AlphaY0-e.PivotY*e.PixelH)*u);
                }
                Check((string)o["id"]+" kadr",fits,"pełny obrys/alfa w telefonie 1080×2340, margines 18 px");
            }
            report.Findings.AddRange(W2ContactGeometry.Validate(p,registry).Findings);
            report.Findings.AddRange(W2ZoneContract.Validate(p,registry).Findings);
            report.Findings.AddRange(W2NaturalContract.Validate(p,registry).Findings);
            report.Findings.AddRange(W2LandscapeContract.Validate(p,registry).Findings);
            return report;
        }
        static double[] Position(JToken o)
        {
            double x=(double)o["x"]+(double)o["w"]/2,y=(double)o["y"]+(double)o["h"]/2;
            if(o["stopy"] is JArray feet) { x=(double)feet[0];y=(double)feet[1]; }
            return new[]{(x-y)/2,-(x+y)/4};
        }
    }
}

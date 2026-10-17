using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Ember.SceneBuild
{
    public sealed class LogicFinding
    {
        public string Rule, Id, Message, State;
        public bool Pass;
        public double X=double.NaN, Y=double.NaN;
    }

    public sealed class LogicReport
    {
        public List<LogicFinding> Findings=new List<LogicFinding>();
        public List<string> Warnings=new List<string>();
        public IEnumerable<LogicFinding> Fails => Findings.Where(f=>!f.Pass);
        public bool Pass => Findings.All(f=>f.Pass);
        static string F(double v)=>v.ToString("0.##",CultureInfo.InvariantCulture);
        public string ToText(bool includePasses=false)
        {
            var sb=new StringBuilder();
            sb.AppendLine($"Walidator logiki planu: {Findings.Count(f=>f.Pass)} PASS, {Fails.Count()} FAIL");
            foreach(var f in Findings.Where(f=>includePasses||!f.Pass).OrderBy(f=>f.Pass).ThenBy(f=>f.Rule,StringComparer.Ordinal))
                sb.AppendLine($"{(f.Pass?"PASS":"FAIL")} {f.Rule} [{f.State}] {f.Id}: {f.Message}"+(double.IsNaN(f.X)?"":$" (kratka x={F(f.X)}, y={F(f.Y)})"));
            foreach(var w in Warnings) sb.AppendLine("UWAGA "+w);
            return sb.ToString();
        }
        public string ToJson()=>JsonConvert.SerializeObject(new { pass=Pass, fails=Fails.Count(), findings=Findings, warnings=Warnings },Formatting.Indented);
    }

    // Plan-only logic checks L1-L13 in seconds, before Unity (ARCHITEKTURA §4/§5/§14, LOGIKA L1-L13).
    // Geometry is in plan tiles; L thresholds in u are measured after the registry grid projection (1 u = 1 tile width).
    public static class PlanLogicValidator
    {
        public const double JoinU=.08, EndU=.18, ReachU=.30;
        sealed class Ctx
        {
            public ScenePlan Plan; public AssetRegistry Registry; public LogicReport Report; public string State; public JObject Root;
            public List<Body> Bodies=new List<Body>();
            public List<Ribbon> Ribbons=new List<Ribbon>();
            public PlanObject Boundary;
        }
        // Drawn ground base of an object in plan space (axis-aligned in plan coordinates).
        sealed class Body
        {
            public PlanObject Obj; public RegistryEntry Entry; public double X0,Y0,X1,Y1; public bool Blocks;
            public double Cx=>(X0+X1)/2; public double Cy=>(Y0+Y1)/2;
            public bool Contains(double x,double y,double margin=0)=>x>X0-margin&&x<X1+margin&&y>Y0-margin&&y<Y1+margin;
            public bool Overlaps(double x0,double y0,double x1,double y1,double eps=1e-6)=>x0<X1-eps&&x1>X0+eps&&y0<Y1-eps&&y1>Y0+eps;
        }
        sealed class Ribbon { public Segment Edge; public double X0,Y0,X1,Y1; }

        public static LogicReport Validate(string planJson,AssetRegistry registry)
        {
            var report=new LogicReport();
            var root=JObject.Parse(planJson);
            int maxPurchases=(root["layout_ogrodu"]?["zakupy_par"] as JArray)?.Count??0;
            for(int stage=0;stage<=maxPurchases;stage++)
                Run(ScenePlan.Parse(planJson,stage),registry,report,stage==0?"start":"po "+stage+" zakupach",root);
            RegistryScale(registry,report);
            foreach(var e in registry.Entries.Where(e=>e.Metadata?["kontakt_r8"] is JObject))
                foreach(var error in GroundContactContract.Errors(e))
                    report.Findings.Add(new LogicFinding { Rule="Lewitacja",Id=e.Id,Pass=false,Message=error,State="rejestr" });
            return report;
        }

        static void Add(Ctx c,string rule,string id,bool pass,string message,double x=double.NaN,double y=double.NaN)
            =>c.Report.Findings.Add(new LogicFinding { Rule=rule,Id=id,Pass=pass,Message=message,State=c.State,X=x,Y=y });

        static void Run(ScenePlan plan,AssetRegistry registry,LogicReport report,string state,JObject root)
        {
            var c=new Ctx { Plan=plan,Registry=registry,Report=report,State=state,Root=root };
            c.Boundary=plan.Objects.FirstOrDefault(o=>o.Type=="granica");
            Assets(c); BuildBodies(c); Reservations(c); BuildRibbons(c);
            Grounding(c); Graph(c); PathCollisions(c); Access(c); Feet(c); Furniture(c); FenceAndGates(c); Grids(c); Stall(c); Overlaps(c); Routes(c);
        }

        static void Grounding(Ctx c)
        {
            if(c.Root["zmiany_W1_r8"]==null)return;
            var flowers=new List<Body>();
            foreach(var body in c.Bodies.Where(b=>b.Entry?.IsSprite==true))
            {
                var e=body.Entry;var errors=GroundContactContract.Errors(e).ToArray();
                double bottom=(int?)e.Metadata?["kontakt_r8"]?["dol_px"]??0;
                double foot=(bottom-e.PivotY*e.PixelH)*c.Registry.UnitsPerPixel(e);
                double expected=e.Anchor=="stopy"?0:-(e.BaseW+e.BaseH)/4*c.Registry.TileHeight;
                Add(c,"Lewitacja",body.Obj.Id,errors.Length==0&&e.Shadow!=null&&e.YSort&&foot-expected<=.12&&foot-expected>=-.2,
                    errors.Length>0?string.Join(", ",errors):"profil kontaktu i pivot przy podstawie; Y-sort aktywny",body.Cx,body.Cy);
                if((string)e.Metadata?["rodzina"]=="kwietna")flowers.Add(body);
            }
            for(int i=0;i<flowers.Count;i++)for(int j=i+1;j<flowers.Count;j++)
            {
                var a=flowers[i];var b=flowers[j];double distance=Math.Sqrt(Math.Pow(a.Cx-b.Cx,2)+Math.Pow(a.Cy-b.Cy,2));
                if(distance<=2.6||U(c,a.Cx,a.Cy,b.Cx,b.Cy)<=(c.Registry.VisibleWidth(a.Entry)+c.Registry.VisibleWidth(b.Entry))/2+.6)Add(c,"Roznorodnosc",a.Obj.Id+"/"+b.Obj.Id,a.Entry.Sprite!=b.Entry.Sprite,"Sąsiednie nasadzenia mają różne oryginalne gatunki/kształty",a.Cx,a.Cy);
            }
        }

        // ---------- L7/L10: every drawn object resolves to an allowed asset ----------
        static void Assets(Ctx c)
        {
            foreach(var o in c.Plan.Objects.Where(o=>o.Draw))
            {
                var r=c.Registry.Resolve(o,AssetGate.GeometryW1);
                if(r.Warning!=null&&c.State=="start"&&!c.Report.Warnings.Contains(r.Warning)) c.Report.Warnings.Add(r.Warning);
                Add(c,r.Ok?"L10":"L10",o.Id,r.Ok,r.Ok?"asset z rejestru: "+r.Entry.Id+" ("+r.Entry.Status+")":r.Error,o.BaseCenter.X,o.BaseCenter.Y);
                if(r.Entry!=null)
                {
                    string metadata=(r.Entry.Metadata?.ToString(Formatting.None)??r.Entry.Notes??"").ToLowerInvariant();
                    bool barrels=metadata.Contains("beczk")||metadata.Contains("barrel");
                    Add(c,"L7",o.Id+" rejestr-beczki",!barrels,barrels?"rejestr użytego assetu opisuje beczki — wymagany wariant bez bocznych dodatków":"metadane użytego assetu bez beczek",o.BaseCenter.X,o.BaseCenter.Y);
                }
            }
            var start=c.Root["layout_ogrodu"]?["rysowanie_startu"];
            foreach(string forbidden in new[]{"zwierzeta","album","ikona_pogody","beczka_osobno"})
                if((bool?)start?[forbidden]==true) Add(c,"L7","rysowanie_startu",false,"start nie może mieć: "+forbidden);
            foreach(var o in c.Plan.Objects.Where(o=>o.Draw&&(o.Type=="zwierze"||o.Type=="gracz"||o.Type=="pies")))
                Add(c,"L7",o.Id,false,"obiekt zakazany na starcie (zwierzę/postać gracza)");
        }

        // Drawn base = registry base around the registry anchor; procedural/closed places use the plan footprint.
        static void BuildBodies(Ctx c)
        {
            foreach(var o in c.Plan.Objects)
            {
                if(o.Type=="granica"||o.Type=="rezerwa"||o.Type=="podobszar") continue;
                bool closedSpot=PlanSceneRules.ShowsClosedSpot(c.Plan,o);
                if(!o.Draw&&!closedSpot) continue;
                var r=o.Draw?c.Registry.Resolve(o,AssetGate.GeometryW1):null;
                var e=r?.Entry;
                var b=new Body { Obj=o,Entry=e,Blocks=o.Type!="npc"&&o.Type!="brama" };
                if(e!=null&&e.IsSprite&&e.BaseW>0)
                {
                    var anchor=e.Anchor=="stopy"?o.Feet:o.BaseCenter;
                    b.X0=anchor.X-e.BaseW/2; b.X1=anchor.X+e.BaseW/2; b.Y0=anchor.Y-e.BaseH/2; b.Y1=anchor.Y+e.BaseH/2;
                    if(o.Type!="npc"&&o.Type!="brama")
                    {
                        // PR #49 corpus: oversized reservations can hide wrong approaches just as undersized ones hide collisions.
                        bool matches=Math.Abs(e.BaseW-o.W)<=.25+1e-9&&Math.Abs(e.BaseH-o.H)<=.25+1e-9;
                        bool contains=b.X0>=o.X-.001&&b.Y0>=o.Y-.001&&b.X1<=o.X+o.W+.001&&b.Y1<=o.Y+o.H+.001;
                        Add(c,"L9",o.Id+" footprint",matches&&contains,$"obrys planu {o.W:0.##}x{o.H:0.##}, podstawa rejestru {e.BaseW:0.##}x{e.BaseH:0.##}; tolerancja 0,25 kratki; podstawa "+(contains?"wewnątrz":"poza rezerwacją"),o.BaseCenter.X,o.BaseCenter.Y);
                    }
                }
                else { b.X0=o.X; b.X1=o.X+o.W; b.Y0=o.Y; b.Y1=o.Y+o.H; }
                c.Bodies.Add(b);
            }
        }

        static void BuildRibbons(Ctx c)
        {
            var degree=Degrees(c.Plan.Paths);
            foreach(var s in c.Plan.Paths)
            {
                double hw=s.Width/2;
                // Junctions and corners get a shared square; dead ends stop at the endpoint (ARCHITEKTURA §4: clip to target).
                double ea=degree[s.A]>1?hw:0, eb=degree[s.B]>1?hw:0;
                double dx=s.B.X-s.A.X,dy=s.B.Y-s.A.Y,len=Math.Sqrt(dx*dx+dy*dy),ux=dx/len,uy=dy/len;
                var a=new Point(s.A.X-ux*ea,s.A.Y-uy*ea); var b=new Point(s.B.X+ux*eb,s.B.Y+uy*eb);
                c.Ribbons.Add(new Ribbon { Edge=s,X0=Math.Min(a.X,b.X)-Math.Abs(uy)*hw,X1=Math.Max(a.X,b.X)+Math.Abs(uy)*hw,Y0=Math.Min(a.Y,b.Y)-Math.Abs(ux)*hw,Y1=Math.Max(a.Y,b.Y)+Math.Abs(ux)*hw });
                if(Math.Abs(ux)>1e-9&&Math.Abs(uy)>1e-9) Add(c,"L4",s.Id,false,"odcinek ścieżki po skosie siatki (nie da się poprowadzić wstęgi izometrycznej równo z kratkami)",s.A.X,s.A.Y);
            }
        }
        static Dictionary<Point,int> Degrees(List<Segment> edges)
        {
            var d=new Dictionary<Point,int>();
            foreach(var s in edges) { d[s.A]=d.TryGetValue(s.A,out var a)?a+1:1; d[s.B]=d.TryGetValue(s.B,out var b)?b+1:1; }
            return d;
        }

        // Screen distance in u between plan points (registry projection).
        static double U(Ctx c,double x1,double y1,double x2,double y2)
        {
            double dx=((x1-y1)-(x2-y2))*c.Registry.TileWidth/2, dy=((x1+y1)-(x2+y2))*c.Registry.TileHeight/2;
            return Math.Sqrt(dx*dx+dy*dy);
        }
        static double UToRect(Ctx c,double x,double y,double x0,double y0,double x1,double y1)
        {
            double cx=Math.Max(x0,Math.Min(x,x1)),cy=Math.Max(y0,Math.Min(y,y1));
            return U(c,x,y,cx,cy);
        }
        static double UToPaths(Ctx c,double x,double y)=>c.Ribbons.Count==0?double.PositiveInfinity:c.Ribbons.Min(r=>UToRect(c,x,y,r.X0,r.Y0,r.X1,r.Y1));

        static IEnumerable<(string id,Point p,string what)> Targets(Ctx c)
        {
            foreach(var o in c.Plan.Objects)
            {
                if(!(o.Draw||PlanSceneRules.ShowsClosedSpot(c.Plan,o))) continue;
                foreach(var key in new[]{"wejscie","podejscie","prog","stopy","klient"})
                    if(o.Raw?[key] is JArray a&&a.Count==2) yield return (o.Id,new Point((double)a[0],(double)a[1]),key);
            }
            foreach(var n in c.Root["layout_ogrodu"]?["nakladki"]??new JArray())
                if(n["kotwica"] is JArray a&&a.Count==2) yield return ((string)n["id"],new Point((double)a[0],(double)a[1]),"etykieta");
        }

        // ---------- L4: one connected graph, no dead ends without a goal, no near-miss gaps ----------
        static void Graph(Ctx c)
        {
            var edges=c.Plan.Paths;
            if(edges.Count==0) { Add(c,"L4","sciezki",false,"brak ścieżek"); return; }
            var nodes=edges.SelectMany(e=>new[]{e.A,e.B}).Distinct().ToList();
            var parent=nodes.ToDictionary(n=>n,n=>n);
            Point Find(Point p){ while(!parent[p].Equals(p)) p=parent[p]; return p; }
            foreach(var e in edges) { var a=Find(e.A); var b=Find(e.B); if(!a.Equals(b)) parent[a]=b; }
            var groups=nodes.GroupBy(Find).ToList();
            Add(c,"L4","graf",groups.Count==1,groups.Count==1?$"jeden spójny graf ({edges.Count} krawędzi)":$"{groups.Count} rozłączne części grafu: "+string.Join(" | ",groups.Select(g=>string.Join(",",edges.Where(e=>g.Contains(e.A)).Select(e=>e.Id.Split('/')[0]).Distinct()))));
            var degree=Degrees(edges); var targets=Targets(c).ToList();
            foreach(var p in nodes.Where(n=>degree[n]==1))
            {
                string ids=string.Join(",",edges.Where(e=>e.A.Equals(p)||e.B.Equals(p)).Select(e=>e.Id.Split('/')[0]).Distinct());
                var best=targets.Select(t=>(t.id,t.what,d:U(c,p.X,p.Y,t.p.X,t.p.Y))).OrderBy(t=>t.d).FirstOrDefault();
                bool atBoundary=c.Boundary!=null&&(Math.Abs(p.X-c.Boundary.X)<1e-6||Math.Abs(p.Y-c.Boundary.Y)<1e-6||Math.Abs(p.X-(c.Boundary.X+c.Boundary.W))<1e-6||Math.Abs(p.Y-(c.Boundary.Y+c.Boundary.H))<1e-6);
                bool ok=best.id!=null&&best.d<=EndU;
                bool gate=atBoundary&&c.Plan.Objects.Any(o=>o.Type=="brama"&&o.Feet.Distance(p)<.5);
                Add(c,"L4","koniec "+ids,ok||gate,ok?$"koniec przy celu {best.id} ({best.what}), {best.d:0.###} u":gate?"koniec na progu bramy":$"ślepy koniec w trawie; najbliższy cel {best.id} ({best.what}) {best.d:0.##} u > {EndU} u",p.X,p.Y);
                // Near-miss: a free end that almost touches another edge is a broken path, not a goal.
                foreach(var r in c.Ribbons.Where(r=>!(r.Edge.A.Equals(p)||r.Edge.B.Equals(p))))
                {
                    double d=UToRect(c,p.X,p.Y,r.X0,r.Y0,r.X1,r.Y1);
                    if(d>JoinU&&d<.45&&!ok&&!gate) { Add(c,"L4","przerwa "+ids,false,$"koniec ścieżki {d:0.##} u od {r.Edge.Id.Split('/')[0]} bez połączenia",p.X,p.Y); break; }
                }
            }
        }

        // ---------- L4/L1: paths never run under buildings, furniture, beds or closed places ----------
        static void PathCollisions(Ctx c)
        {
            var degree=Degrees(c.Plan.Paths);
            foreach(var r in c.Ribbons)
                foreach(var b in c.Bodies.Where(b=>b.Blocks))
                {
                    if(!b.Overlaps(r.X0,r.Y0,r.X1,r.Y1,.02)) continue;
                    // A dead end may stop on the edge of its own goal (porch, stall front, greenhouse entry).
                    bool goalEnd=(degree[r.Edge.A]==1&&b.Contains(r.Edge.A.X,r.Edge.A.Y,.05))||(degree[r.Edge.B]==1&&b.Contains(r.Edge.B.X,r.Edge.B.Y,.05));
                    double ox=Math.Min(r.X1,b.X1)-Math.Max(r.X0,b.X0),oy=Math.Min(r.Y1,b.Y1)-Math.Max(r.Y0,b.Y0);
                    if(goalEnd&&Math.Min(ox,oy)<=.55) continue;
                    Add(c,"L4","kolizja "+r.Edge.Id.Split('/')[0],false,$"ścieżka wchodzi pod {b.Obj.Id} ({b.Obj.Name}) na {Math.Min(ox,oy):0.##} kratki",(Math.Max(r.X0,b.X0)+Math.Min(r.X1,b.X1))/2,(Math.Max(r.Y0,b.Y0)+Math.Min(r.Y1,b.Y1))/2);
                }
        }

        // ---------- L8: every interactive object reachable from a path; approach on the ground next to the object ----------
        static void Access(Ctx c)
        {
            foreach(var b in c.Bodies.Where(b=>b.Obj.Type=="grzadka"||b.Obj.Type=="budynek"||b.Obj.Type=="mebel"||b.Obj.Type=="odblokowanie"||b.Obj.Type=="obrys"||b.Obj.Type=="brama"))
            {
                var o=b.Obj; var points=new List<(Point p,string key)>();
                foreach(var key in new[]{"podejscie","wejscie","klient","prog"}) if(o.Raw?[key] is JArray a&&a.Count==2) points.Add((new Point((double)a[0],(double)a[1]),key));
                if(points.Count==0) { Add(c,"L8",o.Id,false,"brak punktu podejścia/wejścia w planie",o.BaseCenter.X,o.BaseCenter.Y); continue; }
                var best=points.Select(p=>(p.p,p.key,path:UToPaths(c,p.p.X,p.p.Y),near:UToRect(c,p.p.X,p.p.Y,b.X0,b.Y0,b.X1,b.Y1),
                    inside:c.Bodies.FirstOrDefault(x=>x!=b&&x.Blocks&&x.Contains(p.p.X,p.p.Y,-.02)))).OrderBy(p=>p.path).First();
                bool ok=best.path<=ReachU&&best.near<=.55&&best.inside==null;
                string why=best.inside!=null?$"punkt {best.key} leży w {best.inside.Obj.Id}":best.path>ReachU?$"punkt {best.key} {best.path:0.##} u od ścieżki (> {ReachU} u)":best.near>.55?$"punkt {best.key} {best.near:0.##} u od obiektu":"";
                Add(c,"L8",o.Id,ok,ok?$"dojście ze ścieżki ({best.key}, {best.path:0.##} u od brzegu drogi)":why,best.p.X,best.p.Y);
            }
        }

        // ---------- L1/L2: characters stand on the ground, outside furniture; Basia at (not on) her table ----------
        static void Feet(Ctx c)
        {
            foreach(var n in c.Bodies.Where(b=>b.Obj.Type=="npc"))
            {
                var f=n.Obj.Feet;
                var under=c.Bodies.FirstOrDefault(b=>b.Blocks&&b.Contains(f.X,f.Y,.12));
                bool inPlot=c.Boundary==null||(f.X>c.Boundary.X&&f.Y>c.Boundary.Y&&f.X<c.Boundary.X+c.Boundary.W&&f.Y<c.Boundary.Y+c.Boundary.H);
                Add(c,"L1",n.Obj.Id,under==null&&inPlot,under!=null?$"stopy na/obok podstawy {under.Obj.Id} ({under.Obj.Name}) — postać stałaby na meblu/w obiekcie":!inPlot?"stopy poza działką":"stopy na ziemi, poza meblami i dachem",f.X,f.Y);
                double path=UToPaths(c,f.X,f.Y);
                Add(c,"L8",n.Obj.Id+" stopy",path<=ReachU,$"stopy {path:0.##} u od brzegu ścieżki"+(path<=ReachU?"":$" (> {ReachU} u)"),f.X,f.Y);
                // Draw order follows feet: an object the figure overlaps on screen must be clearly in front or behind (L2).
                foreach(var b in c.Bodies.Where(b=>b.Blocks&&(b.Obj.Type=="mebel"||b.Obj.Type=="budynek")))
                {
                    double front=b.X1+b.Y1, back=b.X0+b.Y0, feet=f.X+f.Y;
                    bool between=feet>back+.05&&feet<front-.05&&ScreenOverlapX(c,b,f);
                    if(between&&b.Contains(f.X,f.Y,.35)) Add(c,"L2",n.Obj.Id+"/"+b.Obj.Id,false,$"stopy w pasie głębokości {b.Obj.Id} — kolejność rysowania niejednoznaczna (postać częściowo przed, częściowo za meblem)",f.X,f.Y);
                }
            }
            var basia=c.Bodies.FirstOrDefault(b=>b.Obj.Type=="npc"&&(b.Obj.Name??"").Contains("Basia"));
            var table=c.Bodies.FirstOrDefault(b=>b.Entry?.FurnitureRole=="stol");
            if(basia!=null&&table!=null)
            {
                var f=basia.Obj.Feet; double reach=Math.Sqrt(Math.Pow(Math.Max(0,Math.Max(table.X0-f.X,f.X-table.X1)),2)+Math.Pow(Math.Max(0,Math.Max(table.Y0-f.Y,f.Y-table.Y1)),2));
                Add(c,"L1","Basia/stół",reach>=.1&&reach<=.6,reach<.1?"Basia wchodzi w stół (stopy < 0,1 kratki od blatu)":reach>.6?$"Basia {reach:0.##} kratki od stołu — ręka nie sięgnie blatu":$"Basia stoi na ziemi przy stole, {reach:0.##} kratki od blatu",f.X,f.Y);
            }
            foreach(var bay in c.Root["layout_ogrodu"]?["zatoki_npc"]??new JArray())
            {
                if(!(bay["stopy"] is JArray a)||a.Count!=2) continue;
                double x=(double)a[0],y=(double)a[1]; var under=c.Bodies.FirstOrDefault(b=>b.Blocks&&b.Contains(x,y,.12));
                Add(c,"L1",(string)bay["id"],under==null,under==null?"zatoka NPC na ziemi":$"zatoka NPC w obiekcie {under.Obj.Id}",x,y);
            }
        }
        static bool ScreenOverlapX(Ctx c,Body b,Point f)
        {
            double fx=(f.X-f.Y)/2, x0=new[]{b.X0-b.Y0,b.X1-b.Y0,b.X0-b.Y1,b.X1-b.Y1}.Min()/2, x1=new[]{b.X0-b.Y0,b.X1-b.Y0,b.X0-b.Y1,b.X1-b.Y1}.Max()/2;
            return fx>x0-.3&&fx<x1+.3;
        }

        // ---------- L13: chair and bench at the table, seat facing the table top ----------
        static void Furniture(Ctx c)
        {
            var tables=c.Bodies.Where(b=>b.Entry?.FurnitureRole=="stol").ToList();
            foreach(var s in c.Bodies.Where(b=>b.Entry?.FurnitureRole=="siedzisko"))
            {
                string assetDir=s.Entry.SeatDirection, planDir=(string)s.Obj.Raw?["kierunek_siedziska"];
                if(planDir!=null&&planDir!=assetDir) Add(c,"L13",s.Obj.Id,false,$"plan wymaga siedziska w {planDir}, a sprite '{s.Entry.Id}' patrzy w {assetDir} (brak wariantu; nie odbijać — światło z lewej)",s.Cx,s.Cy);
                if(tables.Count==0) { Add(c,"L13",s.Obj.Id,false,"siedzisko bez stołu"); continue; }
                var t=tables.OrderBy(x=>Math.Abs(x.Cx-s.Cx)+Math.Abs(x.Cy-s.Cy)).First();
                double gap,lateral,minSide; bool facing;
                switch(assetDir)
                {
                    case "+x": facing=t.Cx>s.Cx; gap=t.X0-s.X1; lateral=Math.Min(s.Y1,t.Y1)-Math.Max(s.Y0,t.Y0); minSide=Math.Min(s.Y1-s.Y0,t.Y1-t.Y0); break;
                    case "-x": facing=t.Cx<s.Cx; gap=s.X0-t.X1; lateral=Math.Min(s.Y1,t.Y1)-Math.Max(s.Y0,t.Y0); minSide=Math.Min(s.Y1-s.Y0,t.Y1-t.Y0); break;
                    case "+y": facing=t.Cy>s.Cy; gap=t.Y0-s.Y1; lateral=Math.Min(s.X1,t.X1)-Math.Max(s.X0,t.X0); minSide=Math.Min(s.X1-s.X0,t.X1-t.X0); break;
                    case "-y": facing=t.Cy<s.Cy; gap=s.Y0-t.Y1; lateral=Math.Min(s.X1,t.X1)-Math.Max(s.X0,t.X0); minSide=Math.Min(s.X1-s.X0,t.X1-t.X0); break;
                    default: Add(c,"L13",s.Obj.Id,false,"siedzisko bez kierunku w rejestrze"); continue;
                }
                bool ok=facing&&gap>=-.02&&gap<=.45&&lateral>=.5*minSide;
                Add(c,"L13",s.Obj.Id,ok,!facing?$"siedzisko ({assetDir}) odwrócone od stołu {t.Obj.Id}":gap>.45?$"siedzisko {gap:0.##} kratki od stołu (nie dosunięte)":gap<-.02?"siedzisko wchodzi w stół":lateral<.5*minSide?"siedzisko obok stołu, nie naprzeciw blatu":$"siedziskiem do blatu {t.Obj.Id}, odstęp {gap:0.##} kratki",s.Cx,s.Cy);
            }
        }

        // ---------- L5: one fence around the plot, gaps only at gates standing on the fence line ----------
        static void FenceAndGates(Ctx c)
        {
            var b=c.Boundary; if(b==null) { Add(c,"L5","plot",false,"brak granicy działki"); return; }
            var gates=c.Plan.Objects.Where(o=>o.Type=="brama"&&o.Draw).ToList();
            double perimeter=2*(b.W+b.H), covered=c.Plan.Fence.Sum(s=>s.A.Distance(s.B));
            double gaps=perimeter-covered, expected=gates.Sum(g=>1.0);
            Add(c,"L5","plot",Math.Abs(gaps-expected)<.3,$"obwód {perimeter:0.#} kratek, przęsła {covered:0.#}, otwory {gaps:0.#} (bram {gates.Count})");
            foreach(var g in gates)
            {
                var p=g.Feet;
                bool onLine=Math.Abs(p.X-b.X)<1e-6||Math.Abs(p.Y-b.Y)<1e-6||Math.Abs(p.X-(b.X+b.W))<1e-6||Math.Abs(p.Y-(b.Y+b.H))<1e-6;
                Add(c,"L5",g.Id,onLine,onLine?"brama na linii płotu (na gruncie)":"próg bramy poza linią płotu (brama wisi w trawie)",p.X,p.Y);
                var ge=c.Registry.Resolve(g,AssetGate.GeometryW1).Entry;
                if(ge?.Orientation!=null)
                {
                    string line=Math.Abs(p.Y-b.Y)<1e-6||Math.Abs(p.Y-(b.Y+b.H))<1e-6?"x":"y";
                    Add(c,"L12",g.Id,ge.Orientation==line,ge.Orientation==line?"skrzydło bramy wzdłuż płotu":$"sprite bramy biegnie wzdłuż osi {ge.Orientation}, a płot w tym miejscu wzdłuż {line} (brama w poprzek płotu)",p.X,p.Y);
                }
                double d=c.Plan.Paths.Count==0?double.PositiveInfinity:c.Plan.Paths.SelectMany(e=>new[]{e.A,e.B}).Min(q=>U(c,q.X,q.Y,p.X,p.Y));
                Add(c,"L4",g.Id+" droga",d<=EndU,d<=EndU?"ścieżka dochodzi do progu bramy":$"brak ścieżki do bramy ({d:0.##} u)",p.X,p.Y);
            }
        }

        // ---------- L6: start beds form an even grid of equal 2x2 slots ----------
        static void Grids(Ctx c)
        {
            var beds=c.Bodies.Where(b=>b.Obj.Type=="grzadka").Select(b=>b.Obj).ToList();
            if(beds.Count==0) return;
            bool same=beds.All(o=>Math.Abs(o.W-beds[0].W)<1e-6&&Math.Abs(o.H-beds[0].H)<1e-6);
            Add(c,"L6","grzadki-rozmiar",same,same?$"{beds.Count} grządek {beds[0].W}x{beds[0].H}":"grządki różnej wielkości");
            foreach(var block in beds.GroupBy(o=>o.Id.Substring(0,1)))
            {
                var xs=block.Select(o=>o.X).Distinct().OrderBy(v=>v).ToList(); var ys=block.Select(o=>o.Y).Distinct().OrderBy(v=>v).ToList();
                bool even(List<double> v)=>v.Count<3||v.Zip(v.Skip(1),(a,b2)=>b2-a).Distinct().Count()==1;
                // Bought pairs may form a partial outer row; A is always complete, later blocks fill to six.
                bool full=(block.Key!="A"&&block.Count()<6)||block.Count()==xs.Count*ys.Count;
                Add(c,"L6","blok "+block.Key,even(xs)&&even(ys)&&full,even(xs)&&even(ys)&&full?$"blok {block.Key}: {xs.Count}x{ys.Count} równa siatka":$"blok {block.Key}: nierówne odstępy lub dziura w siatce");
            }
        }

        // ---------- Roadside selling bay: retained NE rule; W1-r7 explicitly selects west/NW ----------
        static void Stall(Ctx c)
        {
            // W2 is a separate scene: coordinator r7 explicitly requires the west road.
            // Keep the W1 NE contract and all its thresholds unchanged for every other plan.
            if((string)c.Root["w2_budowa"]?["kontrakt"]=="W2-r7-zachod") { WestStall(c); return; }
            // W2 r17 (mapa wg zdjęcia właściciela 17.10): plac targowy przy drodze ze wsi, z dala od domu.
            if((string)c.Root["w2_budowa"]?["kontrakt"]=="W2-r17-wg-zdjecia") { VillageMarket(c); return; }
            var stall=c.Bodies.FirstOrDefault(b=>(b.Obj.Name??"").StartsWith("Stragan")); var house=c.Bodies.FirstOrDefault(b=>b.Obj.Id=="G01");
            if(stall==null||house==null) { if(c.State=="start") Add(c,"Stragan","G03",false,"brak straganu albo domu w planie"); return; }
            if(stall.Obj.Type=="odblokowanie")
            {
                var raw=stall.Obj.Raw;
                bool locked=stall.Obj.State=="zamkniete"&&stall.Obj.W>=4&&stall.Obj.W*stall.Obj.H>=7&&stall.Obj.Asset==null
                    &&(string)raw?["asset_po_otwarciu"]!=null&&(string)raw?["odblokowanie"]?["etap"]=="wczesny_samouczek"
                    &&(string)raw?["odblokowanie"]?["stan_start"]=="Locked";
                bool sign=c.Bodies.Any(b=>b.Obj.Registry=="r8-klodka"&&(string)b.Obj.Raw?["w_rezerwacji"]==stall.Obj.Id&&b.Obj.Draw);
                Add(c,"Targ","G03 zamkniety plac",locked&&sign,"Duży zamknięty plac, kłódka od startu i wczesny samouczek; przyszły asset osobno",stall.Cx,stall.Cy);
            }
            double gx=Math.Max(0,Math.Max(house.X0-stall.X1,stall.X0-house.X1)), gy=Math.Max(0,Math.Max(house.Y0-stall.Y1,stall.Y0-house.Y1));
            double gap=Math.Max(gx,gy);
            double distance=U(c,stall.Cx,stall.Cy,house.Cx,house.Cy);
            Add(c,"Stragan","G03 przy domu",gap>=.5&&distance<=1.4*c.Registry.HouseWidth,$"odstęp od domu {gap:0.##} kratki, dystans {distance/c.Registry.HouseWidth:0.##} szerokości domu (maks. 1,4)",stall.Cx,stall.Cy);
            bool west=(string)c.Root["layout_ogrodu"]?["stragan_strona"]=="zachod";
            double axis=Math.Abs((stall.Cx-stall.Cy)-(house.Cx-house.Cy))*c.Registry.TileWidth/2;
            // West is a projected side bay: an axis-aligned +y strip also includes
            // ground beside the isometric porch. The full-sprite render checks occlusion.
            bool front=stall.X0<house.X1&&stall.X1>house.X0&&stall.Y0>=house.Y1&&(!west||axis<c.Registry.HouseWidth/2);
            Add(c,"Stragan","G03 poza osia domu",!front&&axis>=c.Registry.HouseWidth/2,"stragan ma stać poza frontem i rzutowaną osią domu",stall.Cx,stall.Cy);
            var boundary=c.Boundary;
            double edge=boundary==null?double.PositiveInfinity:Math.Min(Math.Min(stall.X0-boundary.X,stall.Y0-boundary.Y),Math.Min(boundary.X+boundary.W-stall.X1,boundary.Y+boundary.H-stall.Y1));
            Add(c,"Stragan","G03 skraj farmy",west?edge>=0&&stall.Cx-stall.Cy<house.Cx-house.Cy:edge>=0&&edge<=4,west?"zachodnia strona domu, podstawa wewnątrz działki":$"odstęp od skraju {edge:0.##} kratki (0–4)",stall.Cx,stall.Cy);
            var reservation=stall.Obj.Raw?["rezerwacja_W4"];
            var footprint=reservation?["footprint"] as JArray;
            bool reserved=footprint?.Count==2&&Math.Abs((double)footprint[0]-(stall.X1-stall.X0))<1e-6&&Math.Abs((double)footprint[1]-(stall.Y1-stall.Y0))<1e-6&&(string)reservation["front"]=="+y";
            Add(c,"Stragan","G03 rezerwacja W4",reserved,"W4 wymaga jawnej rezerwacji o wymiarach podstawy i froncie +y",stall.Cx,stall.Cy);
            var cl=stall.Obj.Raw?["klient"] as JArray;
            if(cl==null) { Add(c,"Stragan","G03 klient",false,"brak punktu klienta"); return; }
            double kx=(double)cl[0],ky=(double)cl[1];
            bool customerFront=ky>=stall.Y1-.05;  // counter faces +y
            double path=UToPaths(c,kx,ky);
            Add(c,"Stragan","G03 klient",customerFront&&path<=ReachU,!customerFront?"klient nie stoi przed ladą (strona +y)":path>ReachU?$"klient {path:0.##} u od ścieżki":"klient przed ladą, na ścieżce połączonej z drogą główną",kx,ky);
            string road=(string)reservation?["droga"],approach=(string)reservation?["dojscie"];
            var roads=c.Ribbons.Where(r=>road!=null&&r.Edge.Id.StartsWith(road+"/")).ToList();
            double roadDistance=roads.Count==0?double.PositiveInfinity:roads.Min(r=>UToRect(c,kx,ky,r.X0,r.Y0,r.X1,r.Y1));
            bool approachExists=approach!=null&&c.Ribbons.Any(r=>r.Edge.Id.StartsWith(approach+"/")&&UToRect(c,kx,ky,r.X0,r.Y0,r.X1,r.Y1)<=ReachU);
            var gate=c.Plan.Objects.FirstOrDefault(o=>o.Id==(west?"G12":"G11")&&o.Type=="brama");
            // Western gate is farther from the fixed core: use the same 1.4 D
            // interaction radius as the house, with P01 + NW required explicitly.
            bool customerSide=(string)reservation?["brama_klientow"]==(west?"NW":"NE")&&gate!=null&&U(c,stall.Cx,stall.Cy,gate.Feet.X,gate.Feet.Y)<=(west?1.4:1)*c.Registry.HouseWidth
                &&(!west||road=="P01"&&stall.Cx-stall.Cy<house.Cx-house.Cy);
            Add(c,"Stragan","G03 widoczny z drogi",roadDistance<=c.Registry.HouseWidth/4&&approachExists&&customerSide,$"dojście od drogi {road}: {roadDistance:0.##} u; wymagana odnoga i bliskość bramy klientów {(west?"NW (zachód)":"NE")}",stall.Cx,stall.Cy);
        }

        static void WestStall(Ctx c)
        {
            var s=c.Bodies.FirstOrDefault(b=>b.Obj.Id=="S"); var h=c.Bodies.FirstOrDefault(b=>b.Obj.Id=="G01");
            if(s==null||h==null) { Add(c,"Stragan","W2 S/G01",false,"brak straganu lub domu"); return; }
            var reservation=s.Obj.Raw?["rezerwacja_W4"];
            var footprint=reservation?["footprint"] as JArray;
            Add(c,"Stragan","W2 rezerwacja W4",footprint?.Count==2&&Math.Abs((double)footprint[0]-s.Obj.W)<1e-6&&Math.Abs((double)footprint[1]-s.Obj.H)<1e-6&&(string)reservation["front"]=="+y",
                "podstawa W4 i front +y muszą być zapisane jawnie",s.Cx,s.Cy);
            double dx=((s.Cx-s.Cy)-(h.Cx-h.Cy))*c.Registry.TileWidth/2;
            bool r10=(int?)c.Root["w2_budowa"]?["runda"]>=10;
            double houseDistance=U(c,s.Cx,s.Cy,h.Cx,h.Cy);
            Add(c,"Stragan","W2 zachod i os domu",s.X1<h.X0&&dx<=-c.Registry.HouseWidth/2&&
                (r10?houseDistance>=2*c.Registry.HouseWidth:houseDistance<=1.4*c.Registry.HouseWidth),
                r10?"zachodnie pobocze, co najmniej 2 D od domu":"stragan po zachodniej stronie, poza osią domu, w promieniu 1,4 D",s.Cx,s.Cy);
            var cl=s.Obj.Raw?["klient"] as JArray;
            double kx=cl==null?double.NaN:(double)cl[0],ky=cl==null?double.NaN:(double)cl[1];
            string roadId=r10?"P7-zachod-laka":"P01";
            var road=c.Ribbons.Where(r=>r.Edge.Id.StartsWith(roadId+"/",StringComparison.Ordinal)).ToArray();
            bool branch=c.Ribbons.Any(r=>r.Edge.Id.StartsWith("P-stall/",StringComparison.Ordinal)&&UToRect(c,kx,ky,r.X0,r.Y0,r.X1,r.Y1)<=ReachU);
            var gate=c.Plan.Objects.FirstOrDefault(o=>o.Id=="G-SW"&&o.Type=="brama");
            bool contract=(string)reservation?["droga"]==roadId&&(string)reservation?["dojscie"]=="P-stall"&&(string)reservation?["brama_klientow"]=="G-SW";
            Add(c,"Stragan","W2 zachodnia droga",contract&&gate!=null&&branch&&cl!=null&&ky>=s.Y1-.05&&road.Length>0&&road.Min(r=>UToRect(c,kx,ky,r.X0,r.Y0,r.X1,r.Y1))<=c.Registry.HouseWidth/4&&
                (r10||U(c,s.Cx,s.Cy,gate.Feet.X,gate.Feet.Y)<=c.Registry.HouseWidth),
                "klient przed ladą, odnoga P-stall przy zapisanej zachodniej drodze",s.Cx,s.Cy);
        }

        // W2 r17: duży plac targowy przy drodze do wsi (most), z dala od domu; klient przed ladą na ścieżce.
        static void VillageMarket(Ctx c)
        {
            var s=c.Bodies.FirstOrDefault(b=>b.Obj.Id=="S"); var h=c.Bodies.FirstOrDefault(b=>b.Obj.Id=="G01");
            if(s==null||h==null) { Add(c,"Stragan","r17 S/G01",false,"brak straganu lub domu"); return; }
            var reservation=s.Obj.Raw?["rezerwacja_W4"];
            var footprint=reservation?["footprint"] as JArray;
            Add(c,"Stragan","r17 rezerwacja W4",footprint!=null&&footprint.Count==2&&Math.Abs((double)footprint[0]-s.Obj.W)<1e-6&&Math.Abs((double)footprint[1]-s.Obj.H)<1e-6&&(string)reservation["front"]=="+y",
                "podstawa W4 i front +y muszą być zapisane jawnie",s.Cx,s.Cy);
            double houseDistance=U(c,s.Cx,s.Cy,h.Cx,h.Cy);
            Add(c,"Stragan","r17 z dala od domu",houseDistance>=2*c.Registry.HouseWidth,
                "plac targowy co najmniej 2 D od domu (stragan z dala od domu, 16.10 22:36)",s.Cx,s.Cy);
            var cl=s.Obj.Raw?["klient"] as JArray;
            if(cl==null||cl.Count!=2) { Add(c,"Stragan","r17 klient",false,"brak punktu klienta"); return; }
            double kx=(double)cl[0],ky=(double)cl[1];
            double path=UToPaths(c,kx,ky);
            Add(c,"Stragan","r17 klient",ky>=s.Y1-.05&&path<=ReachU,ky<s.Y1-.05?"klient nie stoi przed ladą (strona +y)":$"klient {path:0.##} u od ścieżki",kx,ky);
            string roadId=(string)reservation?["droga"];
            var road=c.Ribbons.Where(r=>roadId!=null&&r.Edge.Id.StartsWith(roadId+"/",StringComparison.Ordinal)).ToArray();
            double roadDistance=road.Length==0?double.PositiveInfinity:road.Min(r=>UToRect(c,s.Cx,s.Cy,r.X0,r.Y0,r.X1,r.Y1));
            Add(c,"Stragan","r17 droga do wsi",roadDistance<=1.5*c.Registry.HouseWidth,
                $"stragan przy drodze {roadId} ({roadDistance:0.##} u), którą przychodzą klienci ze wsi",s.Cx,s.Cy);
            var market=c.Root["strefa_targu"];
            bool locked=(bool?)market?["zablokowana_od_startu"]==true&&(int?)market?["poziom"]==1&&
                c.Plan.Objects.Any(o=>o.Draw&&(string)o.Raw?["rola_slotu"]=="tabliczka_targu"&&(string)o.Raw?["parent"]=="S");
            Add(c,"Targ","r17 zamkniety plac",locked,"plac zamknięty od startu, tabliczka z poziomem 1 (10 monet, decyzja 16.10 23:40)",s.Cx,s.Cy);
        }

        // ---------- L3/L7: no two standing objects share ground ----------
        static bool ReservedDecoration(Body child,Body parent)
            =>child.Obj.Type=="dekoracja"&&(string)child.Obj.Raw?["w_rezerwacji"]==parent.Obj.Id&&parent.Obj.State=="zamkniete"
              &&(parent.Obj.Type=="odblokowanie"||parent.Obj.Type=="obrys")
              &&child.X0>=parent.X0-1e-6&&child.Y0>=parent.Y0-1e-6&&child.X1<=parent.X1+1e-6&&child.Y1<=parent.Y1+1e-6;

        static void Reservations(Ctx c)
        {
            foreach(var child in c.Bodies.Where(b=>b.Obj.Raw?["w_rezerwacji"]!=null))
            {
                var parent=c.Bodies.FirstOrDefault(b=>b.Obj.Id==(string)child.Obj.Raw["w_rezerwacji"]);
                Add(c,"L3",child.Obj.Id+" rezerwacja",parent!=null&&ReservedDecoration(child,parent),"ozdoba musi mieścić się w swoim zamkniętym miejscu i zniknąć przed jego zajęciem",child.Cx,child.Cy);
            }
        }

        static void Overlaps(Ctx c)
        {
            var solid=c.Bodies.Where(b=>b.Blocks||b.Obj.Type=="npc").ToList();
            for(int i=0;i<solid.Count;i++) for(int j=i+1;j<solid.Count;j++)
            {
                var a=solid[i]; var b=solid[j];
                if(ReservedDecoration(a,b)||ReservedDecoration(b,a)) continue;
                if(a.Overlaps(b.X0,b.Y0,b.X1,b.Y1,.02)) Add(c,"L3",a.Obj.Id+"/"+b.Obj.Id,false,$"podstawy {a.Obj.Id} i {b.Obj.Id} nachodzą na siebie (obiekt wbity w obiekt)",(Math.Max(a.X0,b.X0)+Math.Min(a.X1,b.X1))/2,(Math.Max(a.Y0,b.Y0)+Math.Min(a.Y1,b.Y1))/2);
            }
        }

        // NPC routes must name existing path ids (graph is the single source for drawing, NPC and validation).
        static void Routes(Ctx c)
        {
            if(c.State!="start") return;
            var ids=new HashSet<string>(c.Plan.Paths.Select(e=>e.Id.Split('/')[0]));
            foreach(var s in c.Root["layout_ogrodu"]?["sciezki"]??new JArray()) ids.Add((string)s["id"]);
            foreach(var t in c.Root["layout_ogrodu"]?["ruch_npc"]?["trasy"]??new JArray())
                foreach(var prop in ((JObject)t).Properties())
                    if(prop.Value is JArray list) foreach(var step in list.OfType<JValue>().Select(v=>v.Value as string).Where(v=>v!=null&&v.Length>=3&&v[0]=='P'&&char.IsDigit(v[1])))
                        if(!ids.Contains(step)) Add(c,"L4","trasa "+(string)t["id"],false,$"trasa '{prop.Name}' używa nieistniejącej ścieżki {step}");
        }

        // ---------- L9: registry proportions match v3 ----------
        static void RegistryScale(AssetRegistry r,LogicReport report)
        {
            void Check(string id,Func<RegistryEntry,double> value,double expected,double tol,string what)
            {
                var e=r.Get(id); if(e==null) return;
                double v=value(e);
                report.Findings.Add(new LogicFinding { Rule="L9",Id=id,State="rejestr",Pass=Math.Abs(v-expected)<=tol,Message=$"{what} {v:0.###} (v3: {expected})" });
            }
            Check("stragan",e=>r.VisibleWidth(e)/r.HouseWidth,.41,.012,"szerokość/dom");
            Check("basia",e=>r.VisibleHeight(e)/r.HouseHeight,.38,.012,"wysokość/dom");
            Check("grzadka-rama",e=>r.HouseWidth/r.VisibleWidth(e),2.2,.08,"dom/grządka");
        }
    }
}

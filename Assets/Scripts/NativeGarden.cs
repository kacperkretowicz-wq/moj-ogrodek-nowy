using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[Serializable] public class PlantRule { public string id,name,product,sun,family,rarity,group; public float growMinutes,dryRate,moistureMin,moistureMax,tolerance; public int seedPrice,productPrice,yieldMin,yieldMax,unlockHarvests,reqLevel=1,dewPrice; public bool needsGreenhouse,storyOnly; }
[Serializable] public class RuleCollection { public PlantRule[] rules; }
[Serializable] public class GardenPlantState { public string species; public bool planted=true; public float growth=1,moisture=40; public int inventory,cycles,seeds,watered; public long cycleId; public double plantedAtMs,stress,stressTotal,rainMm,readyAtMs; public string stressKind,color; public bool careTracked,weak,nibbled,hardened,gift; }
[Serializable] public class UnityGardenSave { public int schema=5,coins=120,water=24,harvests,wellTotalDrawn,carePoints,wisdom,dew,tutorialGifts; public uint seed=31051987; public long rainRewardWindow=-1,nextPlantCycleId=1; public double wellReadyAtMs,lastGuestAtMs; public bool halinaRoseWatered,tutorialGift; public GardenPlantState[] plants; public GardenStock[] stock; public string[] unlockedSpecies; public GardenStoryState story; public GardenNeighborOrderState neighborOrders; public GardenBouquetState bouquets; public GardenClockState clock; public GardenWeatherHistory weatherHistory; public GardenProgressionState progression; public string[] mapUnlocks; public GardenStallState stall; public double lastDailyGiftAtMs; public int dailyGifts; }
[Serializable] public class GardenBed { public Transform root; public SpriteRenderer soil; public SpriteRenderer[] flowers; public Sprite[] phases; public PlantRule rule; }

public class NativeGarden : MonoBehaviour
{
    public GardenBed[] beds;
    public Transform halina,visitor,well;
    public Animator halinaAnimator;
    public Transform wateringCan,wateringSpout;
    public Camera gardenCamera;
    public Canvas hud;
    public RectTransform safeArea,coinDestination;
    public Text coinsLabel,waterLabel,statusLabel,bedLabel,actionLabel,dialogue;
    public GameObject sheet;
    public Image sheetPortrait;
    public Sprite coinSprite,dropSprite;
    public Sprite drySoil,wetSoil,normalSoil;
    public Button waterButton,harvestButton,sellButton,weatherButton;
    public Button[] tabs;
    public ParticleSystem rain;
    public float simulationSpeed=1;
    public UnityGardenSave state;
    public int SelectedBed {get; private set;}
    public bool IsRaining {get;private set;}
    public int ActiveRewardFlights {get;private set;}
    public string SaveProfilePath=>savePath;
    public bool LoadedProfile {get;private set;}
    public int CompletedActions {get;private set;}
    public event Action<int> Planted,Watered,Drained;
    public event Action<int,int> Harvested;
    public GardenHarvestReceipt LastHarvest {get;private set;}
    public string LastHarvestQuality=>LastHarvest.quality??"plain";
    public bool IsWorking => busy;
    public int WorkingBed {get;private set;}=-1;
    public GardenCareEffects careEffects;
    public GardenStory story;
    public GardenNeighborOrders neighborOrders;
    public GardenJournalView journal;
    public GardenExpansion expansion;
    public GardenSpeciesCatalog speciesCatalog;
    public GardenBouquets bouquetService;
    public GardenWorkshopView workshop;
    public Button changeSpeciesButton;
    public Text dewLabel;
    public Sprite carePointSprite,drainIcon,waterIcon;
    public int TotalWisdomPoints=>GardenProgressionRules.TotalPoints(state);
    public int WisdomLevel=>GardenProgressionRules.Wisdom(TotalWisdomPoints).level;
    public string WisdomTitle=>GardenProgressionRules.Wisdom(TotalWisdomPoints).title;
    public float WisdomProgress=>GardenProgressionRules.Wisdom(TotalWisdomPoints).progress;
    public int NextWisdomPoints=>GardenProgressionRules.Wisdom(TotalWisdomPoints).nextLevelPoints;
    public GardenProgressionChange LastProgression {get;private set;}
    public event Action<GardenProgressionChange> ProgressionChanged;
    string progressionNotice;
    public void AddCarePoints(int points){GardenProgressionRules.Ensure(state);state.carePoints=(int)Math.Min(int.MaxValue,(long)state.carePoints+Math.Max(0,points));CheckProgression();}
    public void CheckProgression(bool announce=true)
    {
        EnsureStock();var changed=GardenProgressionRules.AdvanceWithAvailableGifts(state,CanGrowSpecies);if(!changed.Changed)return;LastProgression=changed;
        if(changed.coins>0){Save();PlayRewardFlights(halina?halina.position:transform.position,changed.coins);}
        if(announce){var text=new List<string>();if(changed.LeveledUp)text.Add("Awans: stopień "+WisdomLevel+" · +"+changed.coins+" monet");if(changed.giftSpecies.Length>0)text.Add(changed.giftSpecies.Length==1?"Prezent: "+SpeciesName(changed.giftSpecies[0])+" · 1 sadzonka":"Prezenty: "+changed.giftSpecies.Length+(changed.giftSpecies.Length<=4?" sadzonki w Spiżarni":" sadzonek w Spiżarni"));else if(changed.species.Length>0)text.Add("Odkryto: "+SpeciesName(changed.species[0])+(changed.species.Length>1?" (+"+(changed.species.Length-1)+")":""));progressionNotice=string.Join("\n",text);}
        ProgressionChanged?.Invoke(changed);
    }
    GardenSaveRepository saveRepository;
    Predicate<string> plantingAllowed;
    GardenCameraGesture cameraGesture;
    Vector3 halinaHome,halinaScale;
    GardenNavigation navigation;GardenSelection selection;GardenCounterPulse counterPulse;GardenWaterImpact waterImpact;GardenChronicle chronicle;GardenSeedShop seedShop;
    bool busy,visitorClaimed,visitorLeaving; float tick,guestTime,nextHudCare; int displayedCoins;
    Vector3[] flowerScale; Vector3 visitorOrigin; string savePath;
    CozyProceduralAnimator cozyVisitor;
    public CozyPlayerWork cozyPlayerWork;
    readonly List<Coroutine> rewards=new();
    SpriteRenderer[] weatherSprites;Color[] weatherBaseColors;float weatherBlend;
    UnityGardenSave observedSave;
    double observedAtMs;
    bool cultivationSuspended;
    GardenStallVisit stallVisit;
    GardenHarvestPresentation harvestPresentation;
    public GardenHarvestPresentation HarvestPresentation=>harvestPresentation;
    public int ActiveHarvestFlights=>harvestPresentation?harvestPresentation.ActiveCount:0;

    void Awake()
    {
        GardenPresentationSettings.ApplyFrameRate();halinaHome=halina.position;halinaScale=halina.localScale;navigation=GetComponent<GardenNavigation>();selection=GetComponent<GardenSelection>();counterPulse=coinsLabel.GetComponent<GardenCounterPulse>();waterImpact=GetComponent<GardenWaterImpact>();chronicle=sheet.GetComponent<GardenChronicle>();seedShop=sheet.GetComponent<GardenSeedShop>();
        expansion=GetComponent<GardenExpansion>();bouquetService=GetComponent<GardenBouquets>();cameraGesture=gardenCamera.GetComponent<GardenCameraGesture>();
        savePath=GardenSaveRepository.ResolvePath(Path.Combine(Application.persistentDataPath,"moj-ogrodek-unity-prototype-v1.json"));saveRepository=new GardenSaveRepository(savePath,id=>speciesCatalog&&speciesCatalog.Find(id)!=null);
        // An unusable save (even a newer schema) never stops the garden; its files are copied before the first write.
        UnityGardenSave loaded=null;try{loaded=saveRepository.Load();}catch(Exception e){Debug.LogException(e);saveRepository.MarkUnreadable();}
        LoadedProfile=loaded!=null;if(loaded!=null)state=loaded;
        if(state?.plants==null)ResetState();
        // Map startup creates its empty profile before the first disk write. Loaded gardens
        // and the authored protected scene retain their plants; NativeGarden owns the save.
        // The authored clock (0, 0) is not a real absence: a new map profile starts its clock now,
        // so the first message is not "the garden waited for you" after 72 invented hours.
        if(!LoadedProfile && Ember.Mapa.MapaGra.Instancja)
            GardenPlantingRules.PrepareMapStart(state);
        // A new player profile gets its own crop and request seed; validation runs keep the authored 31051987.
        if(!LoadedProfile&&!GardenSaveRepository.ValidationRun)state.seed=NewProfileSeed();
        if(!ReconcilePlotObjects(state.plants.Length))throw new InvalidOperationException("Cannot restore the saved garden layout.");
        EnsureStock();BindSavedSpecies();cameraGesture?.FitGarden(beds.Length);
        displayedCoins=state.coins;
        harvestPresentation=GetComponent<GardenHarvestPresentation>();if(!harvestPresentation)harvestPresentation=gameObject.AddComponent<GardenHarvestPresentation>();harvestPresentation.Configure(this);
        CheckProgression(false);
        RefreshWeatherSprites();
        story=GetComponent<GardenStory>();neighborOrders=GetComponent<GardenNeighborOrders>();story?.Ensure();neighborOrders?.Ensure();
        waterButton.onClick.AddListener(WaterFromHud);
        harvestButton.onClick.AddListener(HarvestFromHud);
        sellButton.onClick.AddListener(SellInventory);
        weatherButton.onClick.AddListener(ToggleWeather);
        for(int i=0;i<tabs.Length;i++){int tab=i;tabs[i].onClick.AddListener(()=>ShowPage(tab));}
        if(changeSpeciesButton)changeSpeciesButton.onClick.AddListener(()=>ShowTab(5));
        visitorOrigin=visitor.position;cozyVisitor=visitor.GetComponent<CozyProceduralAnimator>();visitor.gameObject.SetActive(false);rain.Stop();
        flowerScale=new Vector3[beds.Length]; for(int i=0;i<beds.Length;i++){flowerScale[i]=beds[i].flowers[0].transform.localScale;UpdateBed(i);}
        SetMobileSafeArea(); SelectBed(0); UpdateHud();
        var returnGrowth=SettleCultivation(false);Save();
        if(saveRepository.FoundUnreadable)Status(saveRepository.PreservedCopy==null?"Nie udało się wczytać ogrodu. Zapis zostaje nietknięty.":LoadedProfile?"Wczytano zapasowy zapis ogrodu — kopia nieczytelnego zapisu zachowana.":"Nie udało się wczytać ogrodu — kopia zapisu zachowana.");
        else if(saveRepository.MigratedPlots>0)Status(saveRepository.MigratedPlots==1?"Jednej rośliny z zapisu nie ma w tej wersji gry. Jej rabatka czeka pusta na stokrotki.":"Niektórych roślin z zapisu nie ma w tej wersji gry. Ich rabatki czekają puste na stokrotki.");
        else if(returnGrowth.clockRepaired)Status("Zegar się przestawił. Ogród liczy czas od teraz i nic nie przepadło.");
        else if(returnGrowth.newlyReady>0)Status("Witaj z powrotem! Gotowe do zbioru: "+Beds(returnGrowth.newlyReady)+".");
        else if(returnGrowth.skippedMs>0)Status("Ogród spokojnie na Ciebie czekał. Rośliny są na swoich rabatkach.");
    }
    static uint NewProfileSeed(){int seed=Guid.NewGuid().GetHashCode()&int.MaxValue;return (uint)(seed==0?1:seed);}
    public void ResetState()
    {
        progressionNotice=null;LastProgression=null;stallVisit=null;
        state=new UnityGardenSave{plants=new GardenPlantState[beds.Length]};
        for(int i=0;i<beds.Length;i++) state.plants[i]=new GardenPlantState{species=beds[i].rule.id,planted=i<6,growth=i<3?1:i<6?.68f:0,moisture=i%2==0?24:42};
        EnsureStock();
        GardenCultivationClock.Ensure(state,NowMs());observedSave=state;observedAtMs=state.clock.lastSeenAtMs;
        displayedCoins=state.coins;
    }
    void Update()
    {
        if(!cameraGesture)gardenCamera.orthographicSize=5.9f/gardenCamera.aspect;
        SetMobileSafeArea();
        float t=Time.time;
        weatherBlend=Mathf.MoveTowards(weatherBlend,IsRaining?1:0,Time.deltaTime*.7f);for(int i=0;i<weatherSprites.Length;i++){if(!weatherSprites[i])continue;var c=weatherBaseColors[i];weatherSprites[i].color=Color.Lerp(c,new Color(c.r*.86f,c.g*.92f,c.b,c.a),weatherBlend);}
        for(int b=0;b<beds.Length;b++) for(int p=0;p<beds[b].flowers.Length;p++){
            var f=beds[b].flowers[p].transform; f.localRotation=Quaternion.Euler(0,0,Mathf.Sin(t*1.4f+b*.77f+p*.61f)*(IsRaining?1.8f:1.0f));
        }
        if(visitor.gameObject.activeSelf&&!visitorLeaving){guestTime+=Time.deltaTime;float cycle=guestTime%2.8f;float jump=cycle<.75f?Mathf.Sin(cycle/.75f*Mathf.PI):0;
            if(cozyVisitor){visitor.position=visitorOrigin;visitor.localScale=Vector3.one;}
            else{visitor.position=visitorOrigin+Vector3.up*jump*.58f;visitor.localScale=Vector3.one*(cycle>.75f&&cycle<.95f?.92f:1f);}
            if(guestTime>24)visitor.gameObject.SetActive(false);
        }
        // A rendered/captured frame is not elapsed garden time. The saved wall clock
        // settles the same whole steps during play, after suspension and after reload.
        tick+=Time.unscaledDeltaTime;
        if(tick>=5&&!cultivationSuspended){tick%=5;SettleCultivation(true);RefreshGuest();Save();}
        if(Input.GetMouseButtonUp(0)&&!(cameraGesture&&cameraGesture.SuppressWorldTap)&&!(EventSystem.current&&EventSystem.current.IsPointerOverGameObject())){
            var pos=gardenCamera.ScreenToWorldPoint(Input.mousePosition);var hits=Physics2D.OverlapPointAll(pos);
            if(visitor.gameObject.activeSelf&&Array.Exists(hits,h=>h.transform.IsChildOf(visitor))){ClaimGuest();return;}
            if(well&&Array.Exists(hits,h=>h.transform.IsChildOf(well))){DrawWell();return;}
            if(workshop&&workshop.display&&Array.Exists(hits,h=>workshop.display.OwnsHit(h.transform))){ShowTab(7);return;}
            int nearest=-1;float nearestDistance=float.PositiveInfinity;
            for(int i=0;i<beds.Length;i++)if(Array.Exists(hits,h=>h.transform.IsChildOf(beds[i].root))){float distance=((Vector2)(beds[i].root.position+Vector3.up*.35f-pos)).sqrMagnitude;if(distance<nearestDistance){nearest=i;nearestDistance=distance;}}
            if(nearest>=0){SelectBed(nearest);return;}
            if(Array.Exists(hits,h=>h.transform.IsChildOf(halina))){halinaAnimator?.SetTrigger("Greet");ShowTab(4);return;}
            var neighbour=NeighbourAnimator(hits);
            if(neighbour){neighbour.SetTrigger("Greet");Status(neighbour.gameObject.name.StartsWith("Basia")?"Basia uchyla głowę na powitanie.":"Pan Zdzisław kiwa głową.");return;}
        }
    }
    public void Simulate(float seconds)
    {
        // Explicit developer preview API. Runtime never invokes this artificial time
        // advance; it uses SettleCultivation's saved UTC clock instead.
        if(!float.IsFinite(seconds)||seconds<=0)return;
        GardenCultivationClock.Ensure(state,NowMs());
        double until=state.clock.lastSimAtMs+seconds*1000.0;
        GardenCultivationClock.Observe(state,state.clock.lastSimAtMs,until,CurrentPlotWeather());
        GardenCultivationClock.Advance(state,RuleForSpecies,until);
        observedSave=state;observedAtMs=until;
        RefreshCultivationPresentation();Save();
    }
    static double NowMs()=>DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
    GardenAdvanceResult SettleCultivation(bool observeCurrent)
    {
        double now=NowMs();GardenCultivationClock.Ensure(state,now);
        bool sameProfile=ReferenceEquals(observedSave,state);
        if(observeCurrent&&sameProfile&&!cultivationSuspended)GardenCultivationClock.Observe(state,observedAtMs,now,CurrentPlotWeather());
        var result=GardenCultivationClock.Advance(state,RuleForSpecies,now);
        observedSave=state;observedAtMs=now;
        CheckProgression();RefreshCultivationPresentation();return result;
    }
    void RefreshCultivationPresentation(){for(int i=0;i<beds.Length;i++)UpdateBed(i);UpdateHud();}
    void SettleBeforeAction(){if(isActiveAndEnabled&&!cultivationSuspended)SettleCultivation(true);}
    GardenCultivationRules.Weather CurrentPlotWeather()
    {
        // Locally observed demo weather. Missing offline observations use the source
        // fallback in GardenCultivationClock, not the current toggle retrospectively.
        if(!IsRaining)return new GardenCultivationRules.Weather(18,0,8,45);
        return new GardenCultivationRules.Weather(16,1,14,82);
    }
    public const string TutorialGiftSpecies="daisy";
    // Jedna reguła „czy podlać” (podpowiedzi mapy i punkty Mądrości): sucha ziemia albo bliski minimum
    // zapas, który pełna dawka +30 nie przeleje ponad maksimum gatunku.
    public static bool NeedsWater(float moisture,PlantRule rule)=>rule!=null&&(moisture<rule.moistureMin||moisture<rule.moistureMin+(float)GardenCultivationRules.StressMargin&&moisture+(float)GardenCultivationRules.WaterDose<=rule.moistureMax);
    public void SelectBed(int i){SelectedBed=Mathf.Clamp(i,0,beds.Length-1);selection?.Select(SelectedBed);UpdateHud();}
    // Share a short input guard across HUD care buttons: draining must not turn a
    // second rapid click into watering after the first click changes the button action.
    bool AcceptHudCare(){if(busy||Time.unscaledTime<nextHudCare)return false;nextHudCare=Time.unscaledTime+.18f;return true;}
    void WaterFromHud(){if(AcceptHudCare())WaterSelected();}
    void HarvestFromHud(){if(AcceptHudCare())HarvestSelected();}
    public void WaterSelected(){SettleBeforeAction();if(busy||!state.plants[SelectedBed].planted)return;if(state.plants[SelectedBed].growth>=1){Status(MatureWaterStatus);return;}if(state.plants[SelectedBed].moisture>beds[SelectedBed].rule.moistureMax){DrainSelected();return;}StartCoroutine(Water(SelectedBed));}
    const string MatureWaterStatus="Roślina jest gotowa do zbioru — zbierz ją.";
    public void DrainSelected(){SettleBeforeAction();if(busy||!state.plants[SelectedBed].planted)return;var p=state.plants[SelectedBed];if(p.growth>=1){Status(MatureWaterStatus);return;}var rule=beds[SelectedBed].rule;if(p.moisture<=rule.moistureMax)return;p.moisture=rule.moistureMax-5;p.stress=0;story?.Record("drain",1);CompletedActions++;UpdateBed(SelectedBed);UpdateHud();Save();Status("Odsączono mokrą ziemię. Wilgotność wróciła do bezpiecznego zakresu.");Drained?.Invoke(SelectedBed);}
    public Vector3 WateringPosition(int index)=>GardenNavigation.World(GardenNavigation.Ground(beds[index].root.position)+new Vector2(-1.64f,-.27f));
    Animator NeighbourAnimator(Collider2D[] hits)
    {
        foreach(var hit in hits){
            var animator=hit.GetComponentInParent<Animator>();
            if(!animator||animator==halinaAnimator)continue;
            string name=animator.gameObject.name;
            if(name.StartsWith("Basia")||name.StartsWith("Pan Zdzisław"))return animator;
        }
        return null;
    }
    IEnumerator MoveHalina(Vector3 destination)
    {
        var path=navigation?navigation.FindPath(halina.position,destination):new List<Vector3>{destination};
        if(path==null)yield break;
        halinaAnimator?.SetBool("Walking",true);
        foreach(var waypoint in path){
            Vector3 start=halina.position;float duration=Mathf.Max(.08f,Vector3.Distance(start,waypoint)/2.5f);
            var scale=halinaScale;scale.x=Mathf.Abs(scale.x)*(waypoint.x<start.x?-1:1);halina.localScale=scale;
            for(float elapsed=0;elapsed<duration;elapsed+=Time.deltaTime){halina.position=Vector3.Lerp(start,waypoint,Mathf.Clamp01(elapsed/duration));yield return null;}
            halina.position=waypoint;
        }
        halinaAnimator?.SetBool("Walking",false);
    }
    IEnumerator Water(int index)
    {
        if(!state.plants[index].planted||state.plants[index].growth>=1){Status(MatureWaterStatus);yield break;}
        busy=true;WorkingBed=index;
        if(cozyPlayerWork){Status("Idziesz podlać: "+beds[index].rule.name+".");yield return cozyPlayerWork.Water(index);if(!cozyPlayerWork.Succeeded){busy=false;WorkingBed=-1;Status("Nie można dojść do rabatki.");yield break;}}
        SettleBeforeAction();
        if(!state.plants[index].planted||state.plants[index].growth>=1){busy=false;WorkingBed=-1;Status(MatureWaterStatus);UpdateHud();yield break;}
        float before=state.plants[index].moisture;
        state.plants[index].moisture=Mathf.Min(100,state.plants[index].moisture+30);
        state.plants[index].watered++;
        // Mądrość tylko za potrzebne podlanie: pętla podlej→odsącz nie daje już punktów bez końca.
        if(NeedsWater(before,beds[index].rule))AddCarePoints(2);story?.Record("water",1);UpdateHud();Save();
        Status("Podlewasz: "+beds[index].rule.name+".");
        if(!cozyPlayerWork){if(careEffects)yield return careEffects.Water(index);else yield return new WaitForSeconds(.8f);}
        UpdateBed(index);Status("Rabatka podlana. Wilgotność +30.");
        CompletedActions++;busy=false;WorkingBed=-1;UpdateHud();Save();Watered?.Invoke(index);
    }
    IEnumerator WaterDroplet(Vector3 from,Vector3 to,float delay,int impactOrder){yield return new WaitForSeconds(delay);var o=new GameObject("Kropla z konewki");var sr=o.AddComponent<SpriteRenderer>();sr.sprite=dropSprite;sr.sortingOrder=30000;o.transform.localScale=Vector3.one*.09f;
        for(float t=0;t<.48f;t+=Time.deltaTime){float k=t/.48f;o.transform.position=Vector3.Lerp(from,to,k)+Vector3.up*Mathf.Sin(k*Mathf.PI)*.45f;yield return null;}waterImpact?.Emit(to,impactOrder);Destroy(o);}
    public bool BuySeeds(int index)
    {
        if(index<0||index>=beds.Length)return false;return BuySeedsForSpecies(state.plants[index].species);
    }
    public bool BuySeedsForSpecies(string species){var rule=RuleForSpecies(species);if(rule==null||!CanGrowSpecies(species)||SeedCount(species)==int.MaxValue||state.coins<rule.seedPrice)return false;state.coins-=rule.seedPrice;displayedCoins=Mathf.Max(0,Mathf.Min(state.coins,displayedCoins-rule.seedPrice));AddSeeds(species,1);UpdateHud();Save();Status("Kupiono nasiona: "+rule.name+".");return true;}
    public string PlantingSpecies(int index){if(state?.plants==null||index<0||index>=state.plants.Length)return null;if(state.stock==null||state.progression?.initialized!=true)EnsureStock();plantingAllowed??=CanGrowSpecies;return GardenPlantingRules.Species(state,state.plants[index].species,plantingAllowed);}
    public int PlantingCost(int index){string species=PlantingSpecies(index);if(species==null)return -1;var rule=RuleForSpecies(species);return rule==null||state.nextPlantCycleId==long.MaxValue?-1:SeedCount(species)>0?0:rule.seedPrice;}
    // Jawne polecenie dla otrzymanych nasion. Nigdy nie kupuje paczki, nawet gdy zapas zniknie.
    public bool PlantOwnedSeed(int index,string species)
    {
        if(state?.plants==null||beds==null)return false;SettleBeforeAction();
        if(busy||state?.plants==null||index<0||index>=state.plants.Length||index>=beds.Length||state.plants[index]==null||beds[index]==null||state.plants[index].planted||index==WorkingBed||OwnedSeedCount(species)<=0||!CanGrowSpecies(species))return false;
        SelectBed(index);return PlantSelectedSpecies(species,true);
    }
    bool PlantSelectedSpecies(string species,bool ownedOnly)
    {
        if(state?.plants==null||beds==null||SelectedBed<0||SelectedBed>=state.plants.Length||SelectedBed>=beds.Length)return false;
        var p=state.plants[SelectedBed];if(p==null||p.planted||SelectedBed==WorkingBed)return false;
        var visual=speciesCatalog?speciesCatalog.Find(species):null;
        if(visual==null||!CanGrowSpecies(species)){Status(SpeciesUnlockHint(p.species));return false;}
        if(state.nextPlantCycleId==long.MaxValue){Status("Nie można rozpocząć kolejnego cyklu uprawy.");return false;}
        int cost=SeedCount(species)>0?0:visual.rule.seedPrice;
        if(ownedOnly&&SeedCount(species)<=0)return false;
        if(state.coins<cost){Status("Brakuje monet na nasiona.");return false;}
        if(!ConsumeSeed(species)){if(ownedOnly)return false;state.coins-=cost;displayedCoins=Mathf.Max(0,Mathf.Min(state.coins,displayedCoins-cost));}
        p.species=species;beds[SelectedBed].rule=visual.rule;beds[SelectedBed].phases=visual.phases;
        GardenHarvestState.Begin(state,p,NowMs());p.planted=true;p.growth=0;p.moisture=(float)GardenCultivationRules.DefaultPlantMoisture;
        // T13: stokrotki nowego profilu przed pierwszym zbiorem (dwie, GardenPlantingRules.TutorialGiftCount) to prezent
        // (25 s zamiast 15 min); licznik i flaga zapisane od razu.
        p.gift=GardenPlantingRules.IsTutorialGift(state,p.species);if(p.gift)GardenPlantingRules.UseTutorialGift(state);
        AddCarePoints(2);story?.Record("plant",1);UpdateBed(SelectedBed);UpdateHud();Save();Status(p.gift?"Posadzono: "+beds[SelectedBed].rule.name+" — prezent od Haliny, zakwitnie za chwilę. Podlej ją!":"Posadzono: "+beds[SelectedBed].rule.name+".");Planted?.Invoke(SelectedBed);return true;
    }
    public void HarvestSelected()
    {
        SettleBeforeAction();if(SelectedBed==WorkingBed)return;var p=state.plants[SelectedBed];
        if(!p.planted){PlantSelectedSpecies(PlantingSpecies(SelectedBed),false);return;}
        if(p.growth<1){Status("Ta roślina jeszcze rośnie. Podlej ją i wróć później.");return;}
        var rule=beds[SelectedBed].rule;
        if(rule.tolerance<=0){Status("Brakuje reguł pielęgnacji tego gatunku.");return;}
        if(rule.family=="perennial"&&state.nextPlantCycleId==long.MaxValue){Status("Nie można rozpocząć kolejnego cyklu uprawy.");return;}
        // Unobserved care in an existing pre-quality cycle is not fabricated as perfect care.
        double stress=p.careTracked?p.stressTotal:Math.Max(p.stressTotal,rule.tolerance/2.0+1);
        var crop=GardenCultivationRules.RollHarvest(state.seed,p.cycleId,rule.yieldMin,rule.yieldMax,rule.tolerance,stress,p.weak,p.nibbled,false,p.hardened);
        double harvestedAt=NowMs();
        // Świeży plon: zbiór do 2 h po dojrzeniu (uprawy od 60 min) o stopień lepszy; prezent samouczka bez premii.
        bool fresh=!p.gift&&GardenCultivationRules.FreshHarvest(p.readyAtMs,harvestedAt,rule.growMinutes);
        string quality=fresh?GardenCultivationRules.HigherQuality(crop.quality):crop.quality;
        if(!GardenCropInventory.Add(StockFor(p.species),crop.count,quality,p.color,harvestedAt)){Status("Koszyk tego gatunku jest pełny.");return;}
        LastHarvest=new GardenHarvestReceipt(p.species,quality,p.color,crop.count,harvestedAt);LastHarvestFresh=fresh;
        p.cycles++;p.gift=false;p.readyAtMs=0;p.growth=rule.family=="perennial"?.45f:0;p.planted=rule.family=="perennial";
        if(p.planted)GardenHarvestState.Begin(state,p,harvestedAt,true);
        state.harvests++;GardenProgressionRules.RecordHarvest(state,p.species);AddCarePoints(GardenProgressionRules.HarvestPoints(rule.rarity));CompletedActions++;story?.Record("harvest",1);UpdateBed(SelectedBed);
        int unit=(int)GardenCultivationRules.ItemUnitPrice(rule.productPrice,quality);
        Status("Zebrano: "+rule.name+" ×"+crop.count+(fresh?" · świeży plon":"")+" · "+GardenCropInventory.QualityName(quality)+" plon · "+unit+" monet/szt.");
        UpdateHud();Save();Harvested?.Invoke(SelectedBed,crop.count);
    }
    public bool LastHarvestFresh {get;private set;}
    // Ile jeszcze trwa świeży plon dojrzałej rośliny (karta rabatki); -1 — nie dotyczy (rośnie, krótka uprawa, stary zapis).
    public double FreshHarvestRemainingMs(int index)
    {
        if(state?.plants==null||index<0||index>=state.plants.Length||index>=beds.Length)return -1;
        var p=state.plants[index];var rule=RuleForSpecies(p.species)??beds[index].rule;
        if(!p.planted||p.growth<1||p.gift||rule==null)return -1;
        double now=NowMs();if(!GardenCultivationRules.FreshHarvest(p.readyAtMs,now,rule.growMinutes))return -1;
        return Math.Max(0,p.readyAtMs+GardenCultivationRules.FreshWindowMs-now);
    }
    // Rytm dnia: prezent przy powrocie do ogrodu (GardenDailyGift, od rozdziału 1 Kroniki, co 20 h). Monety i nasiona
    // są w zapisie przed zdarzeniem; MapaNagroda tylko pokazuje kartę.
    public event Action<GardenDailyGiftReceipt> DailyGiftClaimed;
    public GardenDailyGiftReceipt ClaimDailyGift(){SettleBeforeAction();return TryClaimDailyGift(NowMs());}
    public GardenDailyGiftReceipt TryClaimDailyGift(double nowMs)
    {
        if(state?.plants==null||busy)return null;EnsureStock();
        var receipt=GardenDailyGift.Claim(state,nowMs,WisdomLevel,CanGrowSpecies,RuleForSpecies);if(receipt==null)return null;
        Save();PlayRewardFlights(halina?halina.position:transform.position,receipt.coins);UpdateHud();
        Status("Prezent na dziś: +"+receipt.coins+" monet"+(receipt.seeds>0?" i nasiona: "+SpeciesName(receipt.species)+" ×"+receipt.seeds:"")+".");
        DailyGiftClaimed?.Invoke(receipt);return receipt;
    }
    public long InventoryValue(string species=null)
    {
        EnsureStock();long total=0;
        foreach(var stock in state.stock){if(species!=null&&stock.species!=species)continue;var rule=RuleForSpecies(stock.species);if(rule==null)continue;foreach(var lot in stock.lots)total+=(long)GardenCropInventory.UnitPrice(rule,lot)*lot.count;}
        return total;
    }
    public void SellInventory(){long total=InventoryValue();if(total==0){Status("Koszyk jest pusty. Najpierw zbierz dojrzałe kwiaty.");return;}if(total>int.MaxValue-state.coins){Status("Ten koszyk przekracza limit sprzedaży.");return;}foreach(var stock in state.stock)if(RuleForSpecies(stock.species)!=null){stock.lots=Array.Empty<GardenCropLot>();GardenCropInventory.Sync(stock);}story?.Record("sell",(int)total);Reward(beds[SelectedBed].root.position,(int)total);CompletedActions++;Status("Sprzedano plony za "+total+" monet.");UpdateHud();Save();}
    // T14: sprzedaż wybranej partii na straganie. Oferta pokazuje kwotę przed potwierdzeniem; przyjęta
    // oferta zużywa plony i płaci dokładnie raz (GardenStall), potem zapis. flightSource==null: monety
    // pokazuje wywołujący panel (licznik od razu zgodny ze stanem).
    public event Action<GardenStallReceipt> Sold;
    // A panel visit belongs to NativeGarden, never to the saved economy or a UI transaction.
    public void BeginStallVisit(string customer=GardenStall.FirstCustomer){stallVisit??=new GardenStallVisit(customer);}
    public void EndStallVisit(){stallVisit=null;}
    public GardenStallOffer StallOffer(GardenCropSelection selection,int count,string customer=GardenStall.FirstCustomer){EnsureStock();return GardenStall.Quote(state,RuleForSpecies,selection,count,customer);}
    public bool SellAtStall(GardenStallOffer offer,Vector3? flightSource,out GardenStallReceipt receipt)
    {
        EnsureStock();
        if(!GardenStall.Sell(state,RuleForSpecies,offer,out receipt,stallVisit)){Status(receipt.message);return false;}
        int total=(int)receipt.total;story?.Record("sell",total);if(receipt.servedCustomer)story?.Record("serve",1);CompletedActions++;Save();
        if(flightSource is Vector3 from)PlayRewardFlights(from,total);
        else{if(ActiveRewardFlights==0)displayedCoins=state.coins;else displayedCoins=Mathf.Min(displayedCoins,state.coins);counterPulse?.Arrive();}
        Status(receipt.message);UpdateHud();Sold?.Invoke(receipt);return true;
    }
    public void Reward(Vector3 source,int amount)
    {
        if(amount<=0||amount>int.MaxValue-state.coins)return;
        state.coins+=amount;Save();PlayRewardFlights(source,amount);
    }
    void PlayRewardFlights(Vector3 source,int amount)
    {
        int count=Mathf.Min(8,amount);
        for(int i=0;i<count;i++){int value=amount/count+(i<amount%count?1:0);StartCoroutine(CoinFlight(source,i*.04f,value,i,count));}
    }
    IEnumerator CoinFlight(Vector3 from,float delay,int value,int index,int count)
    {
        ActiveRewardFlights++;yield return new WaitForSeconds(delay);
        var o=new GameObject("Moneta do licznika",typeof(RectTransform),typeof(Image));o.transform.SetParent(hud.transform,false);
        var rt=(RectTransform)o.transform;var img=o.GetComponent<Image>();img.sprite=coinSprite;img.raycastTarget=false;rt.sizeDelta=new Vector2(44,44);
        var canvasRect=(RectTransform)hud.transform;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect,gardenCamera.WorldToScreenPoint(from),hud.worldCamera,out var start);
        float angle=(35+index*110f/Mathf.Max(1,count-1))*Mathf.Deg2Rad;
        Vector2 burst=start+new Vector2(Mathf.Cos(angle)*54,Mathf.Sin(angle)*70);
        for(float t=0;t<.2f;t+=Time.deltaTime){float k=Mathf.Clamp01(t/.2f),e=1-(1-k)*(1-k);rt.anchoredPosition=Vector2.Lerp(start,burst,e);rt.localScale=Vector3.one*Mathf.Lerp(.35f,1,e);yield return null;}
        for(float t=0;t<.7f;t+=Time.deltaTime){
            float k=Mathf.Clamp01(t/.7f),e=k*k;
            Vector2 end=canvasRect.InverseTransformPoint(coinDestination.position);
            Vector2 control=(burst+end)*.5f+new Vector2(-65,100);
            rt.anchoredPosition=(1-e)*(1-e)*burst+2*(1-e)*e*control+e*e*end;
            rt.localScale=Vector3.one*Mathf.Lerp(1,.45f,e);rt.localRotation=Quaternion.Euler(0,0,Mathf.Sin(k*Mathf.PI)*20);
            yield return null;
        }
        // Purchases may happen before every visual coin arrives. Never show more than the ledger.
        displayedCoins=Mathf.Min(state.coins,displayedCoins+value);ActiveRewardFlights--;
        if(ActiveRewardFlights==0)displayedCoins=state.coins;
        coinsLabel.text=displayedCoins.ToString();counterPulse?.Arrive();Destroy(o);
    }
    public bool DrawWell(){SettleBeforeAction();return TryDrawWell(NowMs());}
    public bool TryDrawWell(double nowMs)
    {
        if(nowMs<state.wellReadyAtMs){Status("Studnia odnawia wodę. Wróć za "+Math.Ceiling((state.wellReadyAtMs-nowMs)/1000)+" s.");return false;}
        // Actual source action: core/water +5, then game/finishActions wrapper +2.
        state.wellReadyAtMs=nowMs+60000;state.wellTotalDrawn+=100;AddCarePoints(7);
        UpdateHud();Save();Status("Zaczerpnięto 100 litrów ze studni. +7 punktów Mądrości.");
        if(well)for(int i=0;i<5;i++)StartCoroutine(WellWaterFlight(i*.07f));return true;
    }
    IEnumerator WellWaterFlight(float delay)
    {
        yield return new WaitForSeconds(delay);var o=new GameObject("Woda ze studni do licznika",typeof(RectTransform),typeof(Image));o.transform.SetParent(hud.transform,false);
        var rect=(RectTransform)o.transform;var image=o.GetComponent<Image>();image.sprite=carePointSprite?carePointSprite:dropSprite;image.raycastTarget=false;rect.sizeDelta=new Vector2(26,30);
        var canvasRect=(RectTransform)hud.transform;RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect,gardenCamera.WorldToScreenPoint(well.position+Vector3.up*1.2f),hud.worldCamera,out var start);
        for(float t=0;t<.65f;t+=Time.deltaTime){float k=Mathf.Clamp01(t/.65f);Vector2 end=canvasRect.InverseTransformPoint(waterLabel.transform.position);Vector2 bend=(start+end)*.5f+Vector2.up*80;rect.anchoredPosition=(1-k)*(1-k)*start+2*(1-k)*k*bend+k*k*end;rect.localScale=Vector3.one*Mathf.Lerp(1,.5f,k);yield return null;}
        waterLabel.GetComponent<GardenCounterPulse>()?.Arrive();Destroy(o);
    }
    public void ToggleWeather(){SettleBeforeAction();IsRaining=!IsRaining;if(IsRaining){rain.Play();guestTime=0;visitorClaimed=!GardenCultivationRules.GuestAvailable(state.lastGuestAtMs,NowMs());visitorLeaving=false;visitor.position=visitorOrigin;visitor.gameObject.SetActive(!visitorClaimed);Status(visitorClaimed?"Deszcz podlewa ogród. Gość odebrał już swój prezent.":"Pada. Do ogrodu wskoczył królik — dotknij go!");}else{rain.Stop();visitor.gameObject.SetActive(false);Status("Chmury odpływają. Kwiaty wciąż się kołyszą.");}UpdateHud();Save();}
    public void ClaimGuest(){SettleBeforeAction();double now=NowMs();if(!IsRaining||visitorClaimed||!visitor.gameObject.activeSelf||!GardenCultivationRules.GuestAvailable(state.lastGuestAtMs,now)||state.coins>int.MaxValue-12)return;visitorClaimed=true;state.lastGuestAtMs=now;story?.Record("observe",1);Reward(visitor.position,12);CompletedActions++;Status("Królik zostawił prezent: 12 monet.");StartCoroutine(GuestLeave());}
    void RefreshGuest(){if(!IsRaining||!visitorClaimed||visitorLeaving||!GardenCultivationRules.GuestAvailable(state.lastGuestAtMs,NowMs()))return;visitorClaimed=false;guestTime=0;visitor.position=visitorOrigin;visitor.gameObject.SetActive(true);}
    IEnumerator GuestLeave(){visitorLeaving=true;Vector3 p=visitor.position;var layout=GetComponent<CozyWorldLayout>();float distance=1.8f*(layout?layout.sourceToWorldScale:1);for(float t=0;t<.7f;t+=Time.deltaTime){float k=t/.7f;visitor.position=p+new Vector3(k*distance,cozyVisitor?0:Mathf.Sin(k*Mathf.PI)*.8f,0);yield return null;}visitor.gameObject.SetActive(false);visitorLeaving=false;}
    public void ShowTab(int tab){sheet.SetActive(true);sheetPortrait.enabled=tab==4;
        if(tab==4)dialogue.text="Pani Halina\n\nDzień dobry, sąsiadzie!\nOgród kwitnie w oczach.\nCzy możesz podlać róże?";
        else if(tab==1){EnsureStock();string text="Koszyk\n\n";bool any=false;foreach(var stock in state.stock){if(stock.inventory==0&&stock.seeds==0)continue;any=true;var rule=RuleForSpecies(stock.species);text+=(rule?.name??stock.species)+": "+GardenCropInventory.Summary(stock)+(stock.seeds>0?" · nasiona ×"+stock.seeds:"")+"\n";}long total=InventoryValue();dialogue.text=text+(!any?"Koszyk jest pusty.":total==0?"\nNie ma plonów do sprzedaży.":"\nPlony: "+total+" monet\nSprzedaj opróżni koszyk plonów.");}
        else if(tab==0)dialogue.text="Nasiona\n\n"+beds[SelectedBed].rule.name+"\nCena: "+beds[SelectedBed].rule.seedPrice+" monet\n\nWybierz pustą rabatkę i naciśnij Posadź, aby kupić i posadzić nasiona.";
        else if(tab==3)dialogue.text="Kronika ogrodu";
        else dialogue.text="Narzędzia\n\nDotknij rabatki, potem wybierz Podlej lub Zbierz.\n\nPodlewaj suche rabatki. Dojrzałe kwiaty możesz zebrać i sprzedać.";
        chronicle?.Apply(tab);seedShop?.Apply(tab);journal?.Apply(tab);workshop?.Apply(tab);
    }
    public void ShowPage(int page){if(page==0)CloseSheet();else ShowTab(page==1?3:page==2?4:0);}
    public void CloseSheet(){sheet.SetActive(false);}
    void UpdateBed(int i){var p=state.plants[i];int phase=p.growth>=1?3:p.growth>=.62f?2:p.growth>=.25f?1:0;foreach(var f in beds[i].flowers){f.enabled=p.planted;f.sprite=beds[i].phases[phase];}beds[i].soil.sprite=p.moisture< beds[i].rule.moistureMin?drySoil:p.moisture>beds[i].rule.moistureMax?wetSoil:normalSoil;}
    // Polish plural for bed counts: 1 rabatka, 2–4 rabatki, 5+ (and 12–14) rabatek.
    static string Beds(int n){int t=n%10,h=n%100;return n+(n==1?" rabatka":t>=2&&t<=4&&(h<12||h>14)?" rabatki":" rabatek");}
    public void RefreshBedVisual(int index){if(index>=0&&index<beds.Length)UpdateBed(index);}
    void UpdateHud()
    {
        if(!coinsLabel)return;
        coinsLabel.text=displayedCoins.ToString();waterLabel.text=WisdomLevel.ToString();if(dewLabel)dewLabel.text=state.dew.ToString();
        var p=state.plants[SelectedBed];string species=p.planted?p.species:PlantingSpecies(SelectedBed)??p.species;
        var rule=RuleForSpecies(species)??beds[SelectedBed].rule;int seeds=SeedCount(species),cost=p.planted?0:PlantingCost(SelectedBed);
        bedLabel.text=rule.name+"   ·   "+(p.planted?Mathf.RoundToInt(p.growth*100)+"%":"Pusta rabatka");
        string care=p.growth>=1?"Gotowa do zbioru":p.moisture<rule.moistureMin?"Sucha ziemia · podlej":p.moisture>rule.moistureMax?"Mokra ziemia · odsącz":"Rośnie · w sam raz";
        actionLabel.text="Wilgotność "+Mathf.RoundToInt(p.moisture)+"%  ·  "+(!p.planted?(cost<0?SpeciesUnlockHint(p.species):seeds>0?"Nasiona w Spiżarni: "+seeds:"Nasiona: "+cost+" monet"):care);
        harvestButton.GetComponentInChildren<Text>().text=p.planted?"Zbierz":"Posadź";
        harvestButton.interactable=(p.planted?p.growth>=1:cost>=0&&state.coins>=cost)&&SelectedBed!=WorkingBed;
        waterButton.interactable=!busy&&p.planted&&p.growth<1;
        bool wet=p.planted&&p.growth<1&&p.moisture>rule.moistureMax;
        waterButton.GetComponentInChildren<Text>().text=wet?"Odsącz":"Podlej";
        foreach(var image in waterButton.GetComponentsInChildren<Image>())if(image.gameObject!=waterButton.gameObject&&image.sprite!=null)image.sprite=wet&&drainIcon?drainIcon:waterIcon?waterIcon:image.sprite;
        if(changeSpeciesButton)changeSpeciesButton.interactable=!p.planted&&SelectedBed!=WorkingBed;
        harvestButton.GetComponentInChildren<Text>().SetAllDirty();seedShop?.Refresh();journal?.Refresh();workshop?.Refresh();
    }
    public void Status(string message){statusLabel.text=message+(string.IsNullOrEmpty(progressionNotice)?"":"\n"+progressionNotice);progressionNotice=null;}
    public PlantRule RuleForSpecies(string species){var entry=speciesCatalog?speciesCatalog.Find(species):null;if(entry!=null)return entry.rule;foreach(var b in beds)if(b.rule.id==species)return b.rule;return null;}
    void EnsureStock()
    {
        state.unlockedSpecies??=new[]{"rose","daisy","sunflower","lavender","pansy","tulip"};
        state.schema=GardenCultivationClock.SaveSchema;
        GardenCropInventory.Ensure(state);GardenHarvestState.Ensure(state,NowMs());
        GardenProgressionRules.Ensure(state);GardenStall.Ensure(state);
    }
    GardenStock StockFor(string species)
    {
        EnsureStock();foreach(var s in state.stock)if(s.species==species)return s;
        var created=new GardenStock{species=species};Array.Resize(ref state.stock,state.stock.Length+1);state.stock[^1]=created;return created;
    }
    public int InventoryCount(string species)=>StockFor(species).inventory;
    public int SeedCount(string species)=>StockFor(species).seeds;
    // Presentation queries must not create empty stock entries while showing an unlocked crop.
    public int OwnedSeedCount(string species){foreach(var stock in state?.stock??Array.Empty<GardenStock>())if(stock!=null&&stock.species==species)return Math.Max(0,stock.seeds);return 0;}
    public void AddProducts(string species,int count){if(!GardenCropInventory.Add(StockFor(species),count))throw new InvalidOperationException("Crop stock is full.");}
    public bool AddProducts(string species,int count,string quality,string color=null,double harvestedAtMs=-1)=>GardenCropInventory.Add(StockFor(species),count,quality,color,harvestedAtMs);
    public string InventoryQualitySummary(string species)=>GardenCropInventory.Summary(StockFor(species));
    public GardenCropSelection[] ProductChoices(string species){EnsureStock();var rule=RuleForSpecies(species);return rule==null?Array.Empty<GardenCropSelection>():GardenCropInventory.Choices(state,rule);}
    public int ProductCount(GardenCropSelection selection){EnsureStock();return GardenCropInventory.Count(state,selection);}
    public void AddSeeds(string species,int count){if(count<0)throw new ArgumentOutOfRangeException(nameof(count));var s=StockFor(species);s.seeds=(int)Math.Min(int.MaxValue,(long)s.seeds+count);}
    public bool ConsumeProducts(string species,int count)=>GardenCropInventory.ConsumeCheapest(StockFor(species),RuleForSpecies(species),count);
    public bool ConsumeSeed(string species){var s=StockFor(species);if(s.seeds<1)return false;s.seeds--;return true;}
    void BindSavedSpecies(){for(int i=0;i<beds.Length;i++){var visual=speciesCatalog?speciesCatalog.Find(state.plants[i].species):null;if(visual!=null){beds[i].rule=visual.rule;beds[i].phases=visual.phases;}}}
    public bool ChangeSelectedSpecies(string species)
    {
        SettleBeforeAction();
        if(state.plants[SelectedBed].planted||SelectedBed==WorkingBed||!CanGrowSpecies(species))return false;
        var visual=speciesCatalog?speciesCatalog.Find(species):null;if(visual==null)return false;
        state.plants[SelectedBed].species=species;beds[SelectedBed].rule=visual.rule;beds[SelectedBed].phases=visual.phases;
        UpdateBed(SelectedBed);UpdateHud();Save();Status("Wybrano: "+visual.rule.name+". Posadź w tej rabatce.");return true;
    }
    GardenBed CreatePlotObject(GardenPlotSlot slot,int index)
    {
        var template=beds[1];var root=Instantiate(template.root.gameObject,template.root.parent).transform;
        try{
        root.name="Rabatka "+(index+1)+" · nowa";root.position=template.root.parent.TransformPoint(GardenNavigation.World(new Vector2(slot.x,slot.z)));
        int shift=5000-Mathf.RoundToInt(root.position.y/Mathf.Sin(.72f)*100)-template.soil.sortingOrder;
        foreach(var sr in root.GetComponentsInChildren<SpriteRenderer>(true))sr.sortingOrder+=shift;
        var soil=root.Find(template.soil.transform.name).GetComponent<SpriteRenderer>();var flowers=new SpriteRenderer[template.flowers.Length];for(int i=0;i<flowers.Length;i++){flowers[i]=root.Find(template.flowers[i].transform.name).GetComponent<SpriteRenderer>();flowers[i].enabled=false;}
        var visual=speciesCatalog?speciesCatalog.Find("daisy"):null;
        return new GardenBed{root=root,soil=soil,flowers=flowers,phases=visual!=null?visual.phases:template.phases,rule=visual!=null?visual.rule:template.rule};
        }catch{RemovePlotObject(root);throw;}
    }
    void RemovePlotObject(Transform root)
    {
        if(!root)return;
        // Destroy is deferred until the frame ends. Detach first so weather discovery
        // cannot retain renderers from a plot that has already left the saved garden.
        root.SetParent(null,true);root.gameObject.SetActive(false);Destroy(root.gameObject);
    }
    public bool AddPlotPair(GardenPlotSlot[] slots)
    {
        SettleBeforeAction();
        if(slots?.Length!=2||state.plants.Length!=beds.Length||beds.Length+2>24)return false;
        for(int i=0;i<2;i++)if(slots[i]?.index!=beds.Length+i||!float.IsFinite(slots[i].x)||!float.IsFinite(slots[i].z))return false;
        var created=new List<GardenBed>();try{for(int i=0;i<2;i++)created.Add(CreatePlotObject(slots[i],beds.Length+i));}
        catch(Exception e){foreach(var b in created)RemovePlotObject(b.root);Debug.LogException(e);return false;}
        int before=beds.Length;Array.Resize(ref beds,before+2);Array.Resize(ref state.plants,before+2);
        for(int i=0;i<2;i++){beds[before+i]=created[i];state.plants[before+i]=new GardenPlantState{species="daisy",planted=false,growth=0,moisture=(float)GardenCultivationRules.DefaultPlantMoisture};created[i].root.gameObject.AddComponent<GardenPlotArrival>();}
        RefreshWeatherSprites();cameraGesture?.FitGarden(beds.Length);return true;
    }
    public bool IsSpeciesUnlocked(string species){if(state==null)return false;GardenProgressionRules.Ensure(state);return Array.IndexOf(state.unlockedSpecies,species)>=0;}
    public bool CanGrowSpecies(string species){var rule=GardenProgressionRules.Species(species);return rule!=null&&rule.supportedGround&&speciesCatalog&&speciesCatalog.Find(species)!=null&&IsSpeciesUnlocked(species);}
    public bool IsBouquetSpecies(string species)=>GardenProgressionRules.Species(species)?.group=="flower";
    public string SpeciesName(string species)=>GardenProgressionRules.Species(species)?.name??species??"Nieznany gatunek";
    public GardenSpeciesVisual[] SupportedGroundSpecies(){var list=new List<GardenSpeciesVisual>();foreach(var entry in speciesCatalog?.entries??Array.Empty<GardenSpeciesVisual>())if(entry?.rule!=null&&GardenProgressionRules.Species(entry.rule.id)?.supportedGround==true)list.Add(entry);return list.ToArray();}
    public string[] StockSpeciesIds(){EnsureStock();var ids=new List<string>();foreach(var entry in speciesCatalog?.entries??Array.Empty<GardenSpeciesVisual>())if(entry?.rule!=null&&!ids.Contains(entry.rule.id))ids.Add(entry.rule.id);foreach(var stock in state.stock)if(!ids.Contains(stock.species))ids.Add(stock.species);return ids.ToArray();}
    public string SpeciesUnlockHint(string species)
    {
        var rule=GardenProgressionRules.Species(species);if(rule!=null&&rule.greenhouse)return "Szklarnia będzie w kolejnej wersji. Nasiona zostają w Spiżarni.";if(rule==null||!speciesCatalog||speciesCatalog.Find(species)==null)return "Brak grafiki tego gatunku w tej wersji. Nasiona zostają w Spiżarni.";
        if(rule.storyOnly)return "Ten gatunek odkryjesz w opowieści ogrodu.";
        if(rule.dewPrice>0)return "Ta uprawa wymaga Rosy · dostępna w dalszym rozwoju ogrodu.";
        if(IsSpeciesUnlocked(species))return "Gatunek odkryty · można sadzić w gruncie.";
        int remaining=Math.Max(0,rule.harvests-state.harvests);string text="Jeszcze "+remaining+" "+(remaining==1?"zbiór":remaining>=2&&remaining<=4?"zbiory":"zbiorów");return text+(rule.level>1?" lub stopień "+rule.level+" Mądrości":"")+".";
    }
    bool ReconcilePlotObjects(int target)
    {
        if(target<6||target>24||(target-6)%2!=0)return false;
        if(target==beds.Length)return true;
        if(target<beds.Length){for(int i=target;i<beds.Length;i++)RemovePlotObject(beds[i].root);Array.Resize(ref beds,target);}
        else{if(!expansion||!expansion.sourceSlots||!expansion.sourceSlots.IsValid)return false;var list=new List<GardenBed>(beds);try{for(int i=beds.Length;i<target;i++)list.Add(CreatePlotObject(expansion.sourceSlots.slots[i],i));}catch(Exception e){for(int i=beds.Length;i<list.Count;i++)RemovePlotObject(list[i].root);Debug.LogException(e);return false;}beds=list.ToArray();}
        RefreshWeatherSprites();cameraGesture?.FitGarden(beds.Length);return true;
    }
    void RefreshWeatherSprites()
    {
        var previous=weatherSprites;var colors=weatherBaseColors;weatherSprites=halina.parent.GetComponentsInChildren<SpriteRenderer>(true);weatherBaseColors=new Color[weatherSprites.Length];
        for(int i=0;i<weatherSprites.Length;i++){int index=previous==null?-1:Array.IndexOf(previous,weatherSprites[i]);weatherBaseColors[i]=index>=0?colors[index]:weatherSprites[i].color;}
    }
    // Test proporcji (MapaScenariusz): znormalizowana symulowana safe area zamiast Screen.safeArea; null = urządzenie.
    public static Rect? SafeAreaOverride;
    void SetMobileSafeArea(){if(!safeArea||Screen.width<1)return;if(SafeAreaOverride is Rect o){safeArea.anchorMin=o.min;safeArea.anchorMax=o.max;safeArea.offsetMin=safeArea.offsetMax=Vector2.zero;return;}Rect area=Screen.safeArea;safeArea.anchorMin=area.position/new Vector2(Screen.width,Screen.height);safeArea.anchorMax=(area.position+area.size)/new Vector2(Screen.width,Screen.height);safeArea.offsetMin=safeArea.offsetMax=Vector2.zero;}
    void Save(){if(saveRepository!=null)saveRepository.Write(state);}
    public void RefreshState(){if(!ReferenceEquals(observedSave,state))progressionNotice=null;if(!ReconcilePlotObjects(state.plants.Length))throw new InvalidOperationException("Cannot restore plot objects.");EnsureStock();BindSavedSpecies();if(ActiveRewardFlights==0)displayedCoins=state.coins;else displayedCoins=Mathf.Min(displayedCoins,state.coins);story?.Ensure();neighborOrders?.Ensure();bouquetService?.Ensure();CheckProgression();SelectedBed=Mathf.Clamp(SelectedBed,0,beds.Length-1);selection?.Select(SelectedBed);for(int i=0;i<beds.Length;i++)UpdateBed(i);UpdateHud();workshop?.display?.Refresh();if(isActiveAndEnabled)SettleCultivation(ReferenceEquals(observedSave,state));Save();}
    void OnApplicationPause(bool pause)
    {
        if(state?.plants==null)return;
        if(pause){SettleCultivation(true);cultivationSuspended=true;Save();}
        else{cultivationSuspended=false;var result=SettleCultivation(false);Save();if(result.newlyReady>0)Status("Gotowe do zbioru: "+Beds(result.newlyReady)+".");}
    }
    void OnApplicationQuit(){if(state?.plants!=null){SettleCultivation(!cultivationSuspended);Save();}}
}

#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Explicit real-viewport pointer evidence. All economic fixture actions require an isolated QA profile.</summary>
public sealed class GardenDrawerTouchEvidence : MonoBehaviour
{
    [Serializable] public sealed class HitEvidence {public string name,firstHit;public Rect bounds,viewport;public Vector2 pointer;public bool interactable;}
    [Serializable] public sealed class Result {public bool passed;public int checks,screenWidth,screenHeight,runtimeErrors;public string validationProfile,normalBefore,normalAfter;public string[] evidence,errors;public HitEvidence[] touches;}
    public NativeGarden garden;
    public bool Finished{get;private set;}
    public bool Passed{get;private set;}
    public string Report{get;private set;}
    public string Failure{get;private set;}
    GardenDrawerTouchLayout layout;GardenWorkshopView view;GardenSeedShop shop;
    readonly List<string> evidence=new(),errors=new();readonly List<HitEvidence> touches=new();readonly List<RaycastResult> rays=new();
    readonly Vector3[] corners=new Vector3[4];
    string profile,output,backup,normal,normalHash;int width,height,originalSelection,runtimeErrors,normalSound;bool running,restored;
    bool sound;Vector3[] bedPositions;Transform[] sourceFlowers,sourceParents;Vector3[] flowerPositions,flowerScales;

    public void Begin(string validationProfilePath,string evidenceDirectory,int viewportWidth,int viewportHeight)
    {
        if(running)throw new InvalidOperationException("Drawer touch evidence is already running.");
        if(!garden)garden=GetComponent<NativeGarden>();
        GardenVisualFocusEvidence.RequireIsolatedProfile(garden,validationProfilePath);
        if(!Path.IsPathRooted(evidenceDirectory)||viewportWidth<1||viewportHeight<viewportWidth)throw new ArgumentException("Use an absolute evidence directory and actual portrait dimensions.");
        var normalDirectory=Path.GetFullPath(Application.persistentDataPath).TrimEnd(Path.DirectorySeparatorChar)+Path.DirectorySeparatorChar;
        if(Path.GetFullPath(evidenceDirectory).StartsWith(normalDirectory,StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("Evidence cannot be written to the player profile directory.");
        if(!EventSystem.current||garden.beds.Length<8||garden.IsWorking||garden.ActiveRewardFlights>0)throw new InvalidOperationException("Use eight prepared QA beds, an idle garden and EventSystem.");
        layout=garden.GetComponent<GardenDrawerTouchLayout>();view=garden.workshop;shop=garden.sheet.GetComponent<GardenSeedShop>();
        if(!layout||!view||!shop||!layout.soundButton||!garden.GetComponent<GardenAudioFeedback>())throw new InvalidOperationException("Install the complete drawer/audio UI first.");
        profile=Path.GetFullPath(validationProfilePath);output=Path.GetFullPath(evidenceDirectory);width=viewportWidth;height=viewportHeight;
        normal=Path.Combine(Application.persistentDataPath,"moj-ogrodek-unity-prototype-v1.json");normalHash=Hash(normal);normalSound=PlayerPrefs.GetInt("MojOgrodek.AudioEnabled",1);
        backup=JsonUtility.ToJson(garden.state);originalSelection=garden.SelectedBed;sound=garden.GetComponent<GardenAudioFeedback>().SoundEnabled;
        var fs=new List<Transform>();var ps=new List<Transform>();var pos=new List<Vector3>();var scales=new List<Vector3>();bedPositions=new Vector3[6];
        for(int i=0;i<6;i++){bedPositions[i]=garden.beds[i].root.position;foreach(var flower in garden.beds[i].flowers){fs.Add(flower.transform);ps.Add(flower.transform.parent);pos.Add(flower.transform.localPosition);scales.Add(flower.transform.localScale);}}
        sourceFlowers=fs.ToArray();sourceParents=ps.ToArray();flowerPositions=pos.ToArray();flowerScales=scales.ToArray();
        Finished=Passed=restored=false;Report=Failure=null;runtimeErrors=0;evidence.Clear();errors.Clear();touches.Clear();Directory.CreateDirectory(output);
        running=true;Application.logMessageReceived+=ObserveLog;StartCoroutine(GuardedRun());
    }
    void ObserveLog(string text,string stack,LogType type){if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)runtimeErrors++;}
    IEnumerator GuardedRun()
    {
        var flow=Run();
        while(true){bool next;object wait=null;try{next=flow.MoveNext();if(next)wait=flow.Current;}catch(Exception e){errors.Add(e.ToString());Failure=e.Message;break;}if(!next)break;yield return wait;}
        try{Restore();}catch(Exception e){errors.Add("Restore: "+e.Message);Failure=e.Message;}
        string after=Hash(normal);if(after!=normalHash)errors.Add("Normal player profile family changed.");else evidence.Add("PASS normal primary/.bak/.tmp hashes remain unchanged.");
        if(PlayerPrefs.GetInt("MojOgrodek.AudioEnabled",1)!=normalSound)errors.Add("Normal audio preference changed.");else evidence.Add("PASS normal audio preference remains unchanged.");
        if(runtimeErrors!=0)errors.Add("Runtime errors: "+runtimeErrors);
        Application.logMessageReceived-=ObserveLog;running=false;Finished=true;Passed=errors.Count==0;
        Report=JsonUtility.ToJson(new Result{passed=Passed,checks=evidence.Count,screenWidth=Screen.width,screenHeight=Screen.height,runtimeErrors=runtimeErrors,validationProfile=profile,normalBefore=normalHash,normalAfter=after,evidence=evidence.ToArray(),errors=errors.ToArray(),touches=touches.ToArray()},true);
        File.WriteAllText(Path.Combine(output,"drawer-touch-validation.json"),Report);
        Debug.Log((Passed?"GARDEN_DRAWER_TOUCH_PASS ":"GARDEN_DRAWER_TOUCH_FAIL ")+evidence.Count+" actual "+Screen.width+"x"+Screen.height);
    }
    void Check(bool ok,string description){evidence.Add((ok?"PASS ":"FAIL ")+description);if(!ok)throw new InvalidOperationException(description);}
    IEnumerator Open(int tab){garden.ShowTab(tab);layout.LayoutNow();yield return new WaitForSecondsRealtime(.24f);Canvas.ForceUpdateCanvases();}
    IEnumerator Run()
    {
        yield return new WaitForEndOfFrame();
        Check(Screen.width==width&&Screen.height==height&&!garden.gardenCamera.targetTexture,"Actual portrait Screen and camera match requested "+width+"x"+height+", without a substitute render texture.");
        Check(GardenAudioFeedback.SoundPreferenceKey=="MojOgrodek.Validation.AudioEnabled","Sound changes are isolated from normal PlayerPrefs.");
        bool rejected=false;try{GardenVisualFocusEvidence.RequireIsolatedProfile(garden,normal);}catch(InvalidOperationException){rejected=true;}Check(rejected,"Normal player path is rejected before fixture actions.");
        Check(shop.speciesIds.Length==30&&view.plantSpeciesIds.Length==30,"All30 supported ground species have planting and shop consumers.");
        Check(view.composeSpeciesIds.Length>6,"Source flower composition cards extend beyond the original six.");
        foreach(string id in view.composeSpeciesIds)Check(garden.IsBouquetSpecies(id),"Composition retains source flower group: "+id);
        // Fixture preparation is deliberately separate from measured actions and never touches the normal profile.
        garden.state=JsonUtility.FromJson<UnityGardenSave>(backup);garden.state.coins=20000;garden.state.harvests=200;
        garden.state.unlockedSpecies=(string[])view.plantSpeciesIds.Clone();garden.state.bouquets=new GardenBouquetState();
        garden.state.plants[6].planted=false;garden.state.plants[6].growth=0;
        foreach(var stock in garden.state.stock){stock.inventory=0;stock.lots=Array.Empty<GardenCropLot>();stock.lotsInitialized=true;stock.seeds=0;}
        Stock("rose").seeds=3;GardenCropInventory.Add(Stock("rose"),999,"plain");GardenCropInventory.Add(Stock("rose"),12,"grand");
        GardenCropInventory.Add(Stock("hydrangea"),12,"fine");GardenCropInventory.Add(Stock("daisy"),12,"plain");garden.RefreshState();garden.SelectBed(6);
        view.RebindCards();view.RebindCards();shop.RebindCards();shop.RebindCards();
        yield return Open(0);
        foreach(var card in shop.cards){Reveal(layout.shopScroll,card.transform as RectTransform);Hit(card,layout.shopScroll);}
        foreach(var text in shop.nameLabels)LabelFits(text);foreach(var text in shop.stockLabels)LabelFits(text);
        Hit(view.expandButton);Hit(layout.soundButton.GetComponent<Button>());Check(!Overlap(Bounds(view.expandButton.transform as RectTransform),Bounds(layout.soundButton)),"Expansion and audio touch rows do not overlap.");
        LabelFits(layout.wisdomLabel);Check(layout.wisdomLabel.text.Contains(garden.WisdomTitle)&&layout.wisdomLabel.text.Contains(garden.TotalWisdomPoints.ToString()),"Wisdom presents the exact source title and points.");
        bool enabled=garden.GetComponent<GardenAudioFeedback>().SoundEnabled;Click(layout.soundButton.GetComponent<Button>());
        Check(garden.GetComponent<GardenAudioFeedback>().SoundEnabled!=enabled,"One real sound pointer toggles exactly once after repeated view binding.");Click(layout.soundButton.GetComponent<Button>());
        Check(garden.GetComponent<GardenAudioFeedback>().SoundEnabled==enabled,"Second real sound pointer restores the QA sound state.");
        int last=shop.cards.Length-1;string newId=shop.speciesIds[last];Reveal(layout.shopScroll,shop.cards[last].transform as RectTransform);
        int beforeCoins=garden.state.coins,beforeSeeds=garden.SeedCount(newId),price=garden.RuleForSpecies(newId).seedPrice;
        Click(shop.cards[last]);Check(garden.SeedCount(newId)==beforeSeeds+1&&garden.state.coins==beforeCoins-price,"The last unlocked catalog card buys one seed and charges its exact source price once.");
        yield return new WaitForEndOfFrame();Capture("Sklep_koniec.png");layout.shopScroll.verticalNormalizedPosition=1;Canvas.ForceUpdateCanvases();yield return new WaitForEndOfFrame();Capture("Sklep.png");
        yield return Open(5);
        foreach(var card in view.plantCards){Reveal(layout.plantingScroll,card.transform as RectTransform);Hit(card,layout.plantingScroll);}
        foreach(var text in view.plantNames)LabelFits(text);Hit(layout.plantBack.GetComponent<Button>());
        int newIndex=Array.IndexOf(view.plantSpeciesIds,newId);Reveal(layout.plantingScroll,view.plantCards[newIndex].transform as RectTransform);Click(view.plantCards[newIndex]);
        Check(!garden.sheet.activeInHierarchy&&garden.state.plants[6].species==newId&&garden.beds[6].rule.id==newId,"The new catalog card changes only the selected added empty bed and closes the drawer.");
        yield return Open(1);int rowsBefore=view.stockSpeciesIds.Length;
        int missingGiftRows=(Array.IndexOf(view.stockSpeciesIds,"fig")<0?1:0)+(Array.IndexOf(view.stockSpeciesIds,"tree_of_life")<0?1:0);
        Stock("fig").seeds=1;Stock("tree_of_life").seeds=1;view.Refresh();Canvas.ForceUpdateCanvases();
        Check(view.stockSpeciesIds.Length>=rowsBefore+missingGiftRows,"Previously absent gifted species without catalog artwork are added after the initial basket binding; existing rows are reused.");
        foreach(string gift in new[]{"fig","tree_of_life"}){int i=Array.IndexOf(view.stockSpeciesIds,gift);Check(i>=0&&view.stockNames[i].transform.parent.gameObject.activeInHierarchy&&view.stockNames[i].text==garden.SpeciesName(gift)&&view.stockTexts[i].text.Contains("Nasiona: 1")&&view.stockTexts[i].text.Contains(gift=="fig"?"kolejnej wersji":"Brak grafiki"),"Gift stays readable without invented cultivation/art: "+gift);Reveal(layout.basketScroll,view.stockNames[i].transform.parent as RectTransform);LabelFits(view.stockTexts[i]);}
        foreach(var text in view.stockTexts)if(text.gameObject.activeInHierarchy)LabelFits(text);
        Hit(layout.basketCompose.GetComponent<Button>());Hit(layout.basketOwned.GetComponent<Button>());Hit(layout.basketBack.GetComponent<Button>());Hit(garden.sellButton);
        yield return new WaitForEndOfFrame();Capture("Koszyk_prezenty.png");layout.basketScroll.verticalNormalizedPosition=1;Canvas.ForceUpdateCanvases();yield return new WaitForEndOfFrame();Capture("Koszyk.png");
        Click(layout.basketCompose.GetComponent<Button>());yield return new WaitForSecondsRealtime(.24f);layout.LayoutNow();
        foreach(var card in view.composeCards){Reveal(layout.composeScroll,card.transform.parent as RectTransform);Hit(card,layout.composeScroll);int i=Array.IndexOf(view.composeCards,card);Hit(view.QualityButtons[i],layout.composeScroll);Check(!Overlap(Bounds(card.transform as RectTransform),Bounds(view.QualityButtons[i].transform as RectTransform)),"Stem and quality hit areas are separate for "+view.composeSpeciesIds[i]);Check(!Overlap(Bounds(view.composeNames[i].rectTransform),Bounds(view.QualityButtons[i].transform as RectTransform)),"Quality does not cover the species caption for "+view.composeSpeciesIds[i]);LabelFits(view.composeNames[i]);LabelFits(view.QualityButtons[i].GetComponentInChildren<Text>());}
        int rose=Array.IndexOf(view.composeSpeciesIds,"rose");Reveal(layout.composeScroll,view.composeCards[rose].transform.parent as RectTransform);Check(view.PreferredQuality(rose)=="plain","Fixture first selects plain roses before the quality pointer.");
        Click(view.QualityButtons[rose]);Check(view.PreferredQuality(rose)=="grand"&&view.DraftCount==0,"Quality pointer cycles exactly once to grand without adding a stem.");
        yield return new WaitForEndOfFrame();Capture("Jakosc_okazala.png");
        Click(view.composeCards[rose]);Check(view.DraftCount==1,"First real stem pointer adds exactly one selected stem.");yield return new WaitForEndOfFrame();Capture("Jedna_lodyga.png");
        Click(view.composeCards[rose]);Check(view.DraftCount==2,"Second real stem pointer adds exactly one selected stem.");
        Click(layout.undo.GetComponent<Button>());Check(view.DraftCount==1,"Undo pointer removes exactly one stem.");Click(view.composeCards[rose]);
        string oldVessel=view.SelectedVessel,oldShape=view.SelectedShape;Click(layout.vessel.GetComponent<Button>());Click(layout.shape.GetComponent<Button>());
        Check(view.SelectedVessel!=oldVessel&&view.SelectedShape!=oldShape&&view.DraftCount==2,"Separate vessel and shape pointers toggle exactly once without affecting stems.");
        Check(view.priceText.text.Contains("89 monet"),"Actual preview preserves source price89 for two grand roses in a round jar.");
        yield return new WaitForEndOfFrame();Capture("Dwie_lodygi.png");
        int stemsBefore=view.DraftCount,stockBefore=garden.InventoryCount("rose");float scrollBefore=layout.composeScroll.verticalNormalizedPosition;
        Drag(layout.composeScroll,view.composeCards[rose]);yield return null;
        Check(view.DraftCount==stemsBefore&&garden.InventoryCount("rose")==stockBefore&&layout.composeScroll.verticalNormalizedPosition<scrollBefore-.01f,"Actual ScrollRect drag scrolls the catalog without adding/consuming stems.");
        Reveal(layout.composeScroll,view.composeCards[rose].transform.parent as RectTransform);Click(view.composeCards[rose]);Check(view.DraftCount==3,"Third real stem pointer reaches the source three-stem limit.");
        Click(view.composeCards[rose],false);Check(view.DraftCount==3,"Disabled fourth-stem pointer cannot exceed the limit.");
        yield return new WaitForEndOfFrame();Capture("Trzy_lodygi.png");Hit(view.composeButton);
        beforeCoins=garden.state.coins;Click(view.composeButton);yield return new WaitForSecondsRealtime(.25f);layout.LayoutNow();Canvas.ForceUpdateCanvases();
        Check(garden.bouquetService.Owned.Length==1&&garden.InventoryCount("rose")==stockBefore-3&&garden.state.coins==beforeCoins,"Real Compose consumes exactly three selected stems, creates one owned bouquet and charges no coins.");
        Check(garden.bouquetService.Owned[0].stems[0].quality=="grand"&&garden.bouquetService.Owned[0].stems.Length==3,"Owned bouquet preserves measured grand quality and stem count.");
        // Additional owned entries are fixture setup for three independent source action buttons.
        Check(garden.bouquetService.Create(new[]{"daisy","daisy"}).ok&&garden.bouquetService.Create(new[]{"daisy","daisy"}).ok,"Fixture has three real owned bouquets for independent action rows.");view.Refresh();Canvas.ForceUpdateCanvases();
        for(int i=0;i<3;i++){Reveal(layout.ownedScroll,view.ownedCards[i].transform as RectTransform);yield return new WaitForEndOfFrame();Hit(view.sellBouquetButtons[i],layout.ownedScroll);Hit(view.giftBouquetButtons[i],layout.ownedScroll);Hit(view.displayBouquetButtons[i],layout.ownedScroll);LabelFits(view.ownedNames[i]);}
        Hit(layout.ownedBack.GetComponent<Button>());Hit(layout.takeBack.GetComponent<Button>());
        Reveal(layout.ownedScroll,view.ownedCards[0].transform as RectTransform);yield return new WaitForEndOfFrame();Capture("Wlasne_bukiety.png");
        int value=garden.bouquetService.Owned[0].value;beforeCoins=garden.state.coins;Click(view.sellBouquetButtons[0]);
        Check(garden.state.coins==beforeCoins+value&&garden.bouquetService.Owned.Length==2,"Owned sell pointer pays the exact value and removes one bouquet once.");yield return new WaitForSecondsRealtime(1.3f);
        int gifts=garden.state.bouquets.halinaGifts,bond=garden.state.bouquets.halinaBond;Reveal(layout.ownedScroll,view.ownedCards[0].transform as RectTransform);Click(view.giftBouquetButtons[0]);
        Check(garden.bouquetService.Owned.Length==1&&garden.state.bouquets.halinaGifts==gifts+1&&garden.state.bouquets.halinaBond==Math.Min(5,bond+1),"Owned gift pointer transfers one bouquet and one source bond increment.");yield return new WaitForSecondsRealtime(1.1f);
        yield return Open(7);Reveal(layout.ownedScroll,view.ownedCards[0].transform as RectTransform);Click(view.displayBouquetButtons[0]);
        Check(garden.bouquetService.Owned.Length==0&&garden.bouquetService.DisplayPending.Length==1,"Owned display pointer transfers one bouquet to the source table.");
        yield return Open(7);Click(layout.takeBack.GetComponent<Button>());Check(garden.bouquetService.Owned.Length==1&&garden.bouquetService.DisplayPending.Length==0,"Fixed return-from-table pointer restores one bouquet without refunding crop lots.");
        var saved=new GardenSaveRepository(garden.SaveProfilePath).Load();Check(saved!=null&&saved.bouquets.owned.Length==1&&saved.bouquets.halinaGifts==gifts+1&&Array.Exists(saved.stock,s=>s.species==newId&&s.seeds==beforeSeeds+1)&&Array.Exists(saved.stock,s=>s.species=="fig"&&s.seeds==1),"Actual isolated disk roundtrip retains purchased seeds, gift-only rows and bouquet action results.");
        garden.state=JsonUtility.FromJson<UnityGardenSave>(JsonUtility.ToJson(saved));garden.RefreshState();yield return Open(1);Check(view.stockTexts[Array.IndexOf(view.stockSpeciesIds,"fig")].text.Contains("Nasiona: 1"),"Reopening the reloaded basket retains the missing-art gift row.");
        for(int i=0;i<6;i++)Check(garden.beds[i].root.position==bedPositions[i],"Source bed position preserved: "+i);
        for(int i=0;i<sourceFlowers.Length;i++)Check(sourceFlowers[i]&&sourceFlowers[i].parent==sourceParents[i]&&sourceFlowers[i].localPosition==flowerPositions[i]&&sourceFlowers[i].localScale==flowerScales[i],"Accepted source flower identity/parent/position/scale preserved: "+i);
        Check(runtimeErrors==0,"No runtime errors during real inner-control pointer evidence.");
    }
    GardenStock Stock(string id){foreach(var s in garden.state.stock)if(s.species==id)return s;var next=new GardenStock{species=id,lots=Array.Empty<GardenCropLot>(),lotsInitialized=true};Array.Resize(ref garden.state.stock,garden.state.stock.Length+1);garden.state.stock[^1]=next;return next;}
    Camera UiCamera=>garden.hud.renderMode==RenderMode.ScreenSpaceOverlay?null:garden.hud.worldCamera;
    Rect Bounds(RectTransform rect){rect.GetWorldCorners(corners);Vector2 min=Vector2.positiveInfinity,max=Vector2.negativeInfinity;foreach(var corner in corners){var p=RectTransformUtility.WorldToScreenPoint(UiCamera,corner);min=Vector2.Min(min,p);max=Vector2.Max(max,p);}return Rect.MinMaxRect(min.x,min.y,max.x,max.y);}
    static bool Overlap(Rect a,Rect b)=>Mathf.Min(a.xMax,b.xMax)-Mathf.Max(a.xMin,b.xMin)>.5f&&Mathf.Min(a.yMax,b.yMax)-Mathf.Max(a.yMin,b.yMin)>.5f;
    Button At(Vector2 point){rays.Clear();EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current){position=point,button=PointerEventData.InputButton.Left},rays);return rays.Count==0?null:rays[0].gameObject.GetComponentInParent<Button>();}
    void Hit(Button button,ScrollRect scroll=null)
    {
        Check(button&&button.gameObject.activeInHierarchy,"Source button is visible: "+(button?button.name:"missing"));var rect=Bounds(button.transform as RectTransform);var safe=Screen.safeArea;var point=rect.center;
        var first=At(point);touches.Add(new HitEvidence{name=button.name,bounds=rect,viewport=scroll?Bounds(scroll.viewport):safe,pointer=point,firstHit=rays.Count==0?"none":rays[0].gameObject.name,interactable=button.IsInteractable()});
        Check(rect.width>=44&&rect.height>=44,"Actual touch width/height>=44px for "+button.name+": "+rect);
        Check(rect.xMin>=safe.xMin-1&&rect.xMax<=safe.xMax+1&&rect.yMin>=safe.yMin-1&&rect.yMax<=safe.yMax+1,"Touch rect remains in Screen.safeArea: "+button.name);
        if(scroll){var clip=Bounds(scroll.viewport);Check(rect.xMin>=clip.xMin-1&&rect.xMax<=clip.xMax+1&&rect.yMin>=clip.yMin-1&&rect.yMax<=clip.yMax+1,"The whole target is reachable within the actual scroll viewport: "+button.name);}
        Check(first==button,"EventSystem first real-screen hit resolves "+button.name);
    }
    void Click(Button button,bool requireEnabled=true)
    {
        Hit(button);Check(!requireEnabled||button.IsInteractable(),"Pointer action is enabled: "+button.name);var point=Bounds(button.transform as RectTransform).center;At(point);var hit=rays[0];
        var p=new PointerEventData(EventSystem.current){position=point,pressPosition=point,button=PointerEventData.InputButton.Left,pointerId=-1,pointerCurrentRaycast=hit,pointerPressRaycast=hit,eligibleForClick=true,clickCount=1,clickTime=Time.unscaledTime};
        var pressed=ExecuteEvents.ExecuteHierarchy(hit.gameObject,p,ExecuteEvents.pointerDownHandler);if(!pressed)pressed=ExecuteEvents.GetEventHandler<IPointerClickHandler>(hit.gameObject);p.pointerPress=pressed;p.rawPointerPress=hit.gameObject;
        ExecuteEvents.Execute(pressed,p,ExecuteEvents.pointerUpHandler);var clicked=ExecuteEvents.GetEventHandler<IPointerClickHandler>(hit.gameObject);Check(clicked==button.gameObject&&clicked==pressed,"Pointer down/up/click share source Button: "+button.name);ExecuteEvents.Execute(clicked,p,ExecuteEvents.pointerClickHandler);
    }
    void Reveal(ScrollRect scroll,RectTransform target)
    {
        scroll.StopMovement();LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);Canvas.ForceUpdateCanvases();
        var bound=RectTransformUtility.CalculateRelativeRectTransformBounds(scroll.content,target);float extent=Mathf.Max(0,scroll.content.rect.height-scroll.viewport.rect.height),offset=Mathf.Clamp(-bound.center.y-scroll.viewport.rect.height*.5f,0,extent);
        scroll.verticalNormalizedPosition=extent>0?1-offset/extent:1;Canvas.ForceUpdateCanvases();
    }
    void Drag(ScrollRect scroll,Button card)
    {
        Reveal(scroll,card.transform.parent as RectTransform);Vector2 start=Bounds(card.transform as RectTransform).center;At(start);var hit=rays[0];
        var p=new PointerEventData(EventSystem.current){position=start,pressPosition=start,button=PointerEventData.InputButton.Left,pointerId=-1,pointerCurrentRaycast=hit,pointerPressRaycast=hit,eligibleForClick=true};
        var pressed=ExecuteEvents.ExecuteHierarchy(hit.gameObject,p,ExecuteEvents.pointerDownHandler);p.pointerPress=pressed;p.rawPointerPress=hit.gameObject;p.pointerDrag=ExecuteEvents.GetEventHandler<IDragHandler>(hit.gameObject);
        Check(p.pointerDrag==scroll.gameObject,"Drag resolves the actual enclosing ScrollRect, not a gameplay action.");ExecuteEvents.Execute(p.pointerDrag,p,ExecuteEvents.initializePotentialDrag);ExecuteEvents.Execute(p.pointerDrag,p,ExecuteEvents.beginDragHandler);p.dragging=true;p.position=start+Vector2.up*80;p.delta=Vector2.up*80;ExecuteEvents.Execute(p.pointerDrag,p,ExecuteEvents.dragHandler);
        if(pressed)ExecuteEvents.Execute(pressed,p,ExecuteEvents.pointerUpHandler);p.eligibleForClick=false;ExecuteEvents.Execute(p.pointerDrag,p,ExecuteEvents.endDragHandler);scroll.StopMovement();
    }
    void LabelFits(Text label){Check(label&&!label.resizeTextForBestFit&&label.preferredHeight<=label.rectTransform.rect.height+2,"Source label fits without font shrinking/clipping: "+label.name+" (preferred "+(label?label.preferredHeight:0)+").");}
    void Capture(string name){var texture=ScreenCapture.CaptureScreenshotAsTexture();try{Check(texture&&texture.width==width&&texture.height==height,"Screenshot has actual requested viewport: "+name);File.WriteAllBytes(Path.Combine(output,name),texture.EncodeToPNG());}finally{if(texture)Destroy(texture);}}
    static string Hash(string path){var parts=new List<string>();using(var sha=SHA256.Create())foreach(string suffix in new[]{"",".bak",".tmp"})parts.Add(suffix+":"+(File.Exists(path+suffix)?BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path+suffix))).Replace("-",""):"absent"));return string.Join("|",parts);}
    void Restore(){if(restored||!garden||backup==null)return;restored=true;garden.GetComponent<GardenAudioFeedback>().SetSoundEnabled(sound);garden.CloseSheet();garden.state=JsonUtility.FromJson<UnityGardenSave>(backup);garden.RefreshState();garden.SelectBed(originalSelection);}
    void OnDisable(){if(!running)return;StopAllCoroutines();Restore();Application.logMessageReceived-=ObserveLog;running=false;}
}
#endif

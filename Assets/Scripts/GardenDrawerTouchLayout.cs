using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Presentation only: source paper/controls, separate quality hit rows and scrollable catalog.</summary>
public sealed class GardenDrawerTouchLayout : MonoBehaviour
{
    public NativeGarden garden;
    public GardenWorkshopView workshop;
    public GardenSeedShop shop;
    public RectTransform sheet,stockTemplate;
    public RectTransform[] headers,hints;
    public ScrollRect basketScroll,plantingScroll,composeScroll,ownedScroll,shopScroll;
    public RectTransform[] stemShells;
    public RectTransform basketCompose,basketOwned,sale,basketBack,plantBack,vessel,undo,shape,compose,ownedBack,takeBack;
    public Text[] shopTitles;
    public RectTransform closeButton;
    public RectTransform soundButton;
    public RectTransform hapticsButton; // Optional runtime map preference; protected scene stays unchanged.
    public Text wisdomLabel;
    public RectTransform wisdomTrack,wisdomFill;
    int previousPoints=-1,previousLevel=-1;
    Vector2 previousSafe;
    bool previousExpanded,started;

    void Start()
    {
        started=true;EnsureStockRows();workshop.RebindCards();shop.RebindCards();
        LayoutNow();workshop.Refresh();shop.Refresh();
    }
    void LateUpdate()
    {
        if(!started||!garden.safeArea)return;
        bool expanded=IsExpanded;
        if(previousSafe!=garden.safeArea.rect.size||previousExpanded!=expanded)LayoutNow();
        if(previousPoints!=garden.TotalWisdomPoints||previousLevel!=garden.WisdomLevel){previousPoints=garden.TotalWisdomPoints;previousLevel=garden.WisdomLevel;RefreshWisdom();}
    }
    bool IsExpanded=>shop&&shop.IsOpen||workshop&&(workshop.ActiveTab==1||workshop.ActiveTab==5||workshop.ActiveTab==6||workshop.ActiveTab==7);
    public void LayoutNow()
    {
        if(!garden||!garden.safeArea||!sheet)return;
        previousSafe=garden.safeArea.rect.size;previousExpanded=IsExpanded;
        float width=Mathf.Min(500,Mathf.Max(320,previousSafe.x-28));
        float height=Mathf.Min(760,Mathf.Max(360,previousSafe.y-170));
        sheet.sizeDelta=new Vector2(width,previousExpanded?height:500);
        Place(closeButton,width*.5f-40,(previousExpanded?height:500)*.5f-40,64,64);
        float top=height*.5f,bottom=-height*.5f,inner=width-44;
        if(headers!=null)foreach(var header in headers)Place(header,-26,top-46,Mathf.Min(362,inner-70),60);
        if(hints!=null)foreach(var hint in hints)Place(hint,0,top-98,inner,36);
        if(wisdomLabel)Place(wisdomLabel.rectTransform,0,top-106,inner,64);
        Place(wisdomTrack,0,top-146,inner,6);RefreshWisdom();
        Viewport(basketScroll,inner,top-132,bottom+176);
        Viewport(plantingScroll,inner,top-132,bottom+108);
        Viewport(shopScroll,inner,top-162,bottom+176);
        Viewport(ownedScroll,inner,top-132,bottom+108);
        Place(workshop.draftText.rectTransform,0,top-110,inner,40);
        for(int i=0;i<workshop.draftFlowers.Length;i++)Place(workshop.draftFlowers[i].rectTransform,(i-1)*74,top-165,60,64);
        Place(workshop.priceText.rectTransform,0,top-222,inner,30);
        Viewport(composeScroll,inner,top-252,bottom+192);
        Pair(basketCompose,basketOwned,inner,bottom+132);
        Pair(sale,basketBack,inner,bottom+52);
        Place(plantBack,0,bottom+52,Mathf.Min(350,inner),64);
        Place(workshop.expandButton.transform as RectTransform,0,bottom+132,inner,64);
        if(hapticsButton)Pair(soundButton,hapticsButton,inner,bottom+52);else Place(soundButton,0,bottom+52,inner,64);
        Pair(ownedBack,takeBack,inner,bottom+52);
        float option=(inner-24)/3;
        Place(vessel,-option-12,bottom+148,option,64);Place(undo,0,bottom+148,option,64);Place(shape,option+12,bottom+148,option,64);
        Place(compose,0,bottom+52,Mathf.Min(350,inner),64);
        Grid(plantingScroll,inner,210,2);Grid(shopScroll,inner,222,2);Grid(composeScroll,inner,184,2);Grid(ownedScroll,inner,210,1);
        foreach(var shell in stemShells){float card=(inner-12)/2;Place(shell.GetChild(0) as RectTransform,0,40,card,104);var slot=shell.Find("Pole jakości") as RectTransform;Place(slot,0,-52,card-16,64);
            if(slot){var quality=slot.Find("Wybierz jakość") as RectTransform;if(quality)Place(quality,0,0,card-16,64);}}
        for(int i=0;i<workshop.composeCards.Length;i++){
            float card=(inner-12)/2;Place(workshop.composeNames[i].rectTransform,22,0,card-70,88);
            foreach(var image in workshop.composeCards[i].GetComponentsInChildren<Image>(true))if(image.sprite&&image.gameObject!=workshop.composeCards[i].gameObject)Place(image.rectTransform,-card*.5f+29,0,44,52);
        }
        for(int i=0;i<workshop.plantCards.Length;i++){
            var card=workshop.plantCards[i].transform as RectTransform;float w=(inner-12)/2;
            foreach(var image in card.GetComponentsInChildren<Image>(true))if(image.sprite&&image.transform!=card)Place(image.rectTransform,0,45,90,84);
            Place(workshop.plantNames[i].rectTransform,0,-54,w-16,96);
        }
        for(int i=0;i<shop.cards.Length;i++){
            float w=(inner-12)/2;Place(shop.nameLabels[i].rectTransform,0,82,w-12,48);
            foreach(var image in shop.cards[i].GetComponentsInChildren<Image>(true))if(image.sprite&&image.gameObject!=shop.cards[i].gameObject)Place(image.rectTransform,0,19,90,84);
            Place(shop.priceBadges[i].rectTransform,0,-46,w-18,38);Place(shop.stockLabels[i].rectTransform,0,-84,w-14,48);
        }
        for(int i=0;i<workshop.ownedCards.Length;i++){
            Place(workshop.ownedNames[i].rectTransform,0,80,inner-16,32);
            Place(workshop.ownedIcons[i].rectTransform,-inner*.5f+70,16,98,90);Place(workshop.ownedValues[i].rectTransform,50,22,inner-150,38);
            float action=(inner-24)/3;
            Place(workshop.sellBouquetButtons[i].transform as RectTransform,-action-12,-66,action,64);
            Place(workshop.giftBouquetButtons[i].transform as RectTransform,0,-66,action,64);
            Place(workshop.displayBouquetButtons[i].transform as RectTransform,action+12,-66,action,64);
        }
        Place(workshop.ownedEmpty.rectTransform,0,0,inner-20,100);
        RefreshStockHeights();
    }
    void RefreshWisdom(){if(!wisdomLabel)return;wisdomLabel.text=garden.WisdomTitle+" · stopień "+garden.WisdomLevel+"\n"+garden.TotalWisdomPoints+(garden.NextWisdomPoints<0?" Mądrości · najwyższy stopień":" / "+garden.NextWisdomPoints+" Mądrości");if(wisdomFill){wisdomFill.anchorMin=Vector2.zero;wisdomFill.anchorMax=new Vector2(Mathf.Clamp01(garden.WisdomProgress),1);wisdomFill.offsetMin=wisdomFill.offsetMax=Vector2.zero;}}
    public void EnsureStockRows()
    {
        if(!garden||garden.state==null||!workshop||!stockTemplate||!basketScroll)return;
        var wanted=garden.StockSpeciesIds();
        var current=workshop.stockSpeciesIds??workshop.speciesIds;bool missing=false;
        foreach(string id in wanted)if(Array.IndexOf(current,id)<0){missing=true;break;}
        if(!missing)return;
        var ids=new List<string>(current);
        var names=new List<Text>(workshop.stockNames);var counts=new List<Text>(workshop.stockTexts);
        foreach(string id in wanted){if(ids.Contains(id))continue;
            var row=Instantiate(stockTemplate.gameObject,basketScroll.content,false);row.name="Zasoby · "+id;
            Text title=null,count=null;
            foreach(var text in row.GetComponentsInChildren<Text>(true)){if(text.name==workshop.stockNames[0].name)title=text;if(text.name==workshop.stockTexts[0].name)count=text;}
            if(!title||!count)throw new InvalidOperationException("Source stock card labels are missing.");
            var visual=garden.speciesCatalog.Find(id);
            foreach(var image in row.GetComponentsInChildren<Image>(true))if(image.sprite&&image.gameObject!=row){image.sprite=visual!=null&&visual.phases!=null&&visual.phases.Length>3?visual.phases[3]:null;image.enabled=image.sprite;}
            ids.Add(id);names.Add(title);counts.Add(count);
        }
        workshop.stockSpeciesIds=ids.ToArray();workshop.stockNames=names.ToArray();workshop.stockTexts=counts.ToArray();
    }
    public void RefreshStockHeights()
    {
        if(!workshop||!basketScroll)return;
        float width=sheet?sheet.sizeDelta.x-44:456;
        for(int i=0;i<workshop.stockTexts.Length;i++){
            var row=workshop.stockNames[i].transform.parent as RectTransform;var title=workshop.stockNames[i].rectTransform;var caption=workshop.stockTexts[i].rectTransform;
            Top(title,36,-18,width-108,28);Top(caption,36,-52,width-108,Mathf.Max(62,workshop.stockTexts[i].preferredHeight));
            var element=row.GetComponent<LayoutElement>();if(!element)element=row.gameObject.AddComponent<LayoutElement>();element.preferredHeight=Mathf.Max(140,caption.sizeDelta.y+70);
            foreach(var image in row.GetComponentsInChildren<Image>(true))if(image.sprite&&image.transform!=row)Place(image.rectTransform,-width*.5f+60,-10,64,66);
        }
    }
    static void Grid(ScrollRect scroll,float width,float height,int columns){if(!scroll)return;var grid=scroll.content.GetComponent<GridLayoutGroup>();if(!grid)return;grid.cellSize=new Vector2((width-(columns-1)*12)/columns,height);grid.constraintCount=columns;}
    static void Viewport(ScrollRect scroll,float width,float top,float bottom){if(!scroll)return;Place(scroll.transform as RectTransform,0,(top+bottom)*.5f,width,Mathf.Max(64,top-bottom));}
    static void Pair(RectTransform a,RectTransform b,float width,float y){float w=(width-12)*.5f;Place(a,-(w+12)*.5f,y,w,64);Place(b,(w+12)*.5f,y,w,64);}
    static void Top(RectTransform rect,float x,float y,float width,float height){rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(.5f,1);rect.anchoredPosition=new Vector2(x,y);rect.sizeDelta=new Vector2(width,height);}
    static void Place(RectTransform rect,float x,float y,float width,float height){if(!rect)return;rect.anchorMin=rect.anchorMax=rect.pivot=Vector2.one*.5f;rect.anchoredPosition=new Vector2(x,y);rect.sizeDelta=new Vector2(width,height);var button=rect.GetComponent<Button>();if(button){foreach(var text in rect.GetComponentsInChildren<Text>(true))if(text.transform.parent==rect){var label=text.rectTransform;label.anchorMin=label.anchorMax=label.pivot=Vector2.one*.5f;label.anchoredPosition=Vector2.zero;label.sizeDelta=new Vector2(width-8,height-8);}}}
}

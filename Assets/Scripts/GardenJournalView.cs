using UnityEngine;
using UnityEngine.UI;

// The four main entrances are separate from the basket and direct care actions.
public class GardenJournalView : MonoBehaviour
{
    public NativeGarden garden;
    public GameObject content;
    public Text heading,letter,reward,orderTitle,orderDetail,orderReward,progressHint;
    public Text[] taskTexts;
    public Image[] taskIcons;
    public Button claimButton,fulfillButton,swapButton,basketButton;
    public GameObject tasksRoot,orderRoot;
    public Sprite[] storyIcons;
    public ScrollRect letterScroll;
    public int ActiveTab {get;private set;}=-1;
    Text swapText;
    int swapSeconds=-1;
    public void Apply(int tab)
    {
        ActiveTab=tab;bool visible=tab==3||tab==4;
        content.SetActive(visible);
        if(garden.sheet.GetComponent<GardenChronicle>() is GardenChronicle legacy){legacy.decorations.SetActive(false);legacy.focusButton.gameObject.SetActive(false);}
        garden.sheetPortrait.enabled=false;garden.dialogue.enabled=!visible&&tab!=0;
        tasksRoot.SetActive(tab==3);orderRoot.SetActive(tab==4);
        garden.sellButton.gameObject.SetActive(tab==1);
        Refresh();
        if(letterScroll){Canvas.ForceUpdateCanvases();letterScroll.verticalNormalizedPosition=1;}
    }
    public void Refresh()
    {
        if(garden==null||garden.state==null)return;
        var chapter=garden.story?.Current;
        if(progressHint&&chapter!=null)progressHint.text=garden.story.ProgressHint;
        if(ActiveTab==3){
            heading.text=chapter?.title??"Opowieść ogrodu";
            letter.text=chapter?.letter??"Wszystkie listy zostały przeczytane.";
            for(int i=0;i<taskTexts.Length;i++){
                bool exists=chapter!=null&&i<chapter.tasks.Length;taskTexts[i].transform.parent.gameObject.SetActive(exists);if(!exists)continue;
                int have=garden.story.TaskProgress(i),count=chapter.tasks[i].count;
                taskTexts[i].text=garden.story.TaskText(i)+"   "+(GardenStory.Supported(chapter.tasks[i])||have>=count?have+"/"+count:"wkrótce");
                taskTexts[i].color=have>=count?new Color(.29f,.43f,.20f):new Color(.28f,.17f,.09f);
                int icon=chapter.tasks[i].kind=="water"?1:chapter.tasks[i].kind=="harvest"?2:chapter.tasks[i].kind=="plant"?0:3;
                if(storyIcons!=null&&storyIcons.Length>icon)taskIcons[i].sprite=storyIcons[icon];
            }
            reward.text=chapter?.reward==null?"":"Nagroda: "+chapter.reward.coins+" monet · "+chapter.reward.wisdom+" Mądrości"+(chapter.reward.dew>0?" · "+chapter.reward.dew+" Rosy":"");
            claimButton.interactable=garden.story!=null&&garden.story.CanClaim;
        }
        if(ActiveTab==4&&garden.neighborOrders!=null){
            var order=garden.neighborOrders.Current;
            heading.text="Pani Halina · sąsiadka";
            letter.text="Kwiaty dla sąsiadki.\nWybierz chwilę, która Ci pasuje.\nProśbę możesz wymienić.";
            if(order!=null){
                orderTitle.text=order.count+" × "+garden.neighborOrders.ItemName();
                orderDetail.text=order.wish+"\nW koszyku: "+garden.neighborOrders.Have()+"/"+order.count;
                orderReward.text="Nagroda: "+order.reward+" monet";
                fulfillButton.interactable=garden.neighborOrders.CanFulfill();
            }
            RefreshSwap();
        }
    }
    public void OpenBasket(){garden.ShowTab(1);}
    public void Claim(){if(garden.story.Claim())garden.Status("Halina dziękuje. Otrzymujesz nagrodę za rozdział.");Refresh();}
    public void Fulfill(){if(garden.neighborOrders.Fulfill()){garden.halinaAnimator?.SetTrigger("Greet");garden.Status("Przekazano kwiaty sąsiadce. Dziękuje za pomoc.");}Refresh();}
    void RefreshSwap()
    {
        if(!swapButton||!garden||!garden.neighborOrders)return;
        swapSeconds=Mathf.CeilToInt((float)(garden.neighborOrders.SwapRemainingMs/1000));
        swapButton.interactable=swapSeconds==0;
        if(!swapText)swapText=swapButton.GetComponentInChildren<Text>();
        if(swapText)swapText.text=swapSeconds==0?"Wymień bezpłatnie":"Wymiana za "+swapSeconds/60+":"+(swapSeconds%60).ToString("00");
    }
    void Update(){if(ActiveTab==4&&content&&content.activeInHierarchy&&garden&&garden.neighborOrders&&Mathf.CeilToInt((float)(garden.neighborOrders.SwapRemainingMs/1000))!=swapSeconds)RefreshSwap();}
    public void Swap(){garden.neighborOrders.Swap();Refresh();}
    public void CloseToGarden(){garden.CloseSheet();}
}

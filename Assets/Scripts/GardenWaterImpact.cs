using UnityEngine;

public class GardenWaterImpact : MonoBehaviour
{
    public GardenWaterSplash prefab;
    public int poolSize=12;
    GardenWaterSplash[] pool;int cursor;float rainTime;NativeGarden garden;GardenWaterRingBatch rings;
    public GardenWaterRingBatch Rings=>rings;
    public int ImpactCount {get;private set;}
    public int ActiveCount {get{int count=0;if(pool!=null)foreach(var effect in pool)if(effect.gameObject.activeSelf)count++;return count;}}
    void Awake(){garden=GetComponent<NativeGarden>();pool=new GardenWaterSplash[poolSize];for(int i=0;i<pool.Length;i++){pool[i]=Instantiate(prefab,transform);pool[i].gameObject.SetActive(false);}rings=new GardenWaterRingBatch(transform,pool.Length);}
    public void Emit(Vector3 position,int order){var effect=pool[cursor];cursor=(cursor+1)%pool.Length;effect.Play(position,order);ImpactCount++;}
    void Update(){if(!garden.IsRaining){rainTime=0;return;}rainTime+=Time.deltaTime;if(rainTime<.2f)return;rainTime=0;int index=Random.Range(0,garden.beds.Length);var bed=garden.beds[index];Vector2 center=GardenNavigation.Ground(bed.root.position+Vector3.up*.25f);Emit(GardenNavigation.World(center+new Vector2(Random.Range(-.85f,.85f),Random.Range(-.8f,.8f))),bed.soil.sortingOrder+7);}
    // Kręgi aktywnych odprysków o tym samym order rysowane jedną siatką (GardenWaterRingBatch).
    void LateUpdate(){rings?.Zbierz(pool);}
    void OnDisable(){rings?.Przywroc(pool);}
    void OnDestroy(){rings?.Dispose();rings=null;}
}
